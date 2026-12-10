import hashlib,json,tempfile,unittest,threading
from pathlib import Path
from unittest.mock import Mock
from meeting_companion import Companion
KEY='a'*32;NAME='Conversation-20261210-150000-001.md'
class ReportTransferTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(dir=Path.cwd());self.service=Companion('adb','quest',self.temp.name);self.service.device=lambda:Mock()
        self.content='Only this meeting / 本场会议'.encode();self.request=dict(version=1,id='b'*32,meetingId='meeting',title='Meeting',file=NAME,sha256=hashlib.sha256(self.content).hexdigest())
        self.receipts={};self.service._request_names=lambda d:[KEY+'.json'];self.service._read_json=lambda d,p:self.request.copy() if p.startswith('ReportRequests/') else self.receipts.get(p)
        self.service._read_report_from=lambda d,n:self.content;self.service._write_receipt=lambda d,k,v:self.receipts.update({'ReportReceipts/'+k+'.json':v})
    def tearDown(self):self.temp.cleanup()
    def test_explicit_request_copies_and_acknowledges_only_verified_bytes(self):
        result=self.service.process_report_requests();self.assertEqual(result['reports'][0]['state'],'saved');self.assertEqual((Path(self.temp.name)/NAME).read_bytes(),self.content)
        self.assertEqual(self.receipts['ReportReceipts/'+KEY+'.json']['id'],self.request['id'])
    def test_copy_is_restart_safe_when_acknowledgement_was_lost(self):
        self.service._write_receipt=Mock(side_effect=ValueError('disconnected'));self.service.process_report_requests();self.assertTrue((Path(self.temp.name)/NAME).exists())
        self.service._write_receipt=lambda d,k,v:self.receipts.update({'ReportReceipts/'+k+'.json':v});self.assertEqual(self.service.process_report_requests()['reports'][0]['state'],'saved')
        self.assertEqual(len(list(Path(self.temp.name).glob('*.md'))),1)
    def test_hash_mismatch_never_produces_saved_receipt(self):
        self.service._read_report_from=lambda d,n:b'wrong report';result=self.service.process_report_requests();self.assertEqual(result['reports'][0]['state'],'error');self.assertFalse((Path(self.temp.name)/NAME).exists())
    def test_conflict_keeps_existing_computer_file_and_headset_request(self):
        (Path(self.temp.name)/NAME).write_bytes(b'existing');self.service.process_report_requests();self.assertEqual((Path(self.temp.name)/NAME).read_bytes(),b'existing');self.assertEqual(self.receipts['ReportReceipts/'+KEY+'.json']['state'],'error')
    def test_matching_saved_receipt_does_not_recopy_completed_request(self):
        self.receipts['ReportReceipts/'+KEY+'.json']=dict(self.request,state='saved');self.service._read_report_from=Mock(side_effect=AssertionError('must not recopy'))
        self.assertEqual(self.service.process_report_requests()['reports'][0]['state'],'saved')
    def test_stale_receipt_cannot_complete_new_request(self):
        self.receipts['ReportReceipts/'+KEY+'.json']=dict(self.request,id='c'*32,state='saved');self.assertEqual(self.service.process_report_requests()['reports'][0]['state'],'saved');self.assertTrue((Path(self.temp.name)/NAME).exists())
    def test_malformed_filename_and_hash_rejected_without_reading_report(self):
        for value in ['../private','Conversation-20261210-150000-001.md/../x']:
            self.request['file']=value;self.service._read_report_from=Mock(side_effect=AssertionError('unsafe read'));self.service.process_report_requests();self.service._read_report_from.assert_not_called()
    def test_changed_request_during_copy_does_not_receive_old_success(self):
        count=[0]
        def read(d,p):
            if p.startswith('ReportReceipts/'):return None
            count[0]+=1;return dict(self.request,id='b'*32 if count[0]==1 else 'c'*32)
        self.service._read_json=read;result=self.service.process_report_requests();self.assertNotEqual(result['reports'][0]['state'],'saved');self.assertNotIn('saved',[v['state'] for v in self.receipts.values()])
    def test_saved_report_remains_readable_after_usb_disconnect(self):
        self.service.process_report_requests();self.service.device=Mock(side_effect=ValueError('disconnected'))
        self.assertEqual(self.service.read_saved_report(NAME),self.content)
        with self.assertRaises(ValueError):self.service.read_saved_report('../private')
    def test_partial_or_invalid_request_does_not_stop_following_valid_request(self):
        self.service._request_names=lambda d:['c'*32+'.json',KEY+'.json'];original=self.service._read_json
        self.service._read_json=lambda d,p:None if p=='ReportRequests/'+'c'*32+'.json' else original(d,p)
        result=self.service.process_report_requests();self.assertEqual([r['state'] for r in result['reports']],['error','saved'])
    def test_background_worker_processes_request_without_browser(self):
        stop=threading.Event();process=self.service.process_report_requests
        def once():
            result=process();stop.set();return result
        self.service.process_report_requests=once;thread=threading.Thread(target=self.service.run_handoffs,args=(stop,));thread.start();thread.join(3)
        self.assertFalse(thread.is_alive());self.assertEqual(self.service.handoff_status()['reports'][0]['state'],'saved')
if __name__=='__main__':unittest.main()
