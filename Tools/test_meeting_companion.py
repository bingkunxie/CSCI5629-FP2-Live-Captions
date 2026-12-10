import json,tempfile,unittest,threading,urllib.request,urllib.error
from pathlib import Path
from unittest.mock import Mock
from http.server import ThreadingHTTPServer
from meeting_companion import Companion,CompanionHandler
NAME='Conversation-20261210-150000-001.md'
class CompanionTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(dir=Path.cwd());self.service=Companion('adb','quest',self.temp.name);self.device=Mock();self.service.device=lambda:self.device
    def tearDown(self):self.temp.cleanup()
    def test_report_name_traversal_rejected_before_device_read(self):
        for name in ['../../secret','notes.html','Conversation-20261210-150000-001.md/../x']:
            with self.assertRaises(ValueError):self.service.read_report(name)
        self.device.command.assert_not_called()
    def test_copy_is_idempotent_and_does_not_overwrite_different_content(self):
        self.service.names=lambda:[NAME];self.service.read_report=lambda n:'中文会议'.encode()
        self.assertEqual(self.service.copy_reports()['copied'],1);self.assertEqual(self.service.copy_reports()['copied'],0)
        self.service.read_report=lambda n:b'different'
        with self.assertRaises(ValueError):self.service.copy_reports()
        self.assertEqual((Path(self.temp.name)/NAME).read_text(encoding='utf-8'),'中文会议')
    def test_draft_utf16_limit_and_title_newline(self):
        self.service.read_draft=lambda:dict(id='x',kind='title',maxLength=80)
        for value in ['a'*81,'a\nb','😀'*41]:
            with self.assertRaises(ValueError):self.service.write_draft(dict(id='x',source=value))
        self.service.write_draft(dict(id='x',source='中文标题'));self.device.write.assert_called_once()
    def test_status_does_not_return_key_or_route_content(self):
        self.service.devices=lambda:[dict(serial='quest',state='device')];self.service.exists=lambda d,n:True
        self.device.prefix=['adb','-s','quest'];self.device.command=lambda args:b'http://127.0.0.1:8765' if args[-1]=='files/gateway-url.txt' else b'tcp:8765 tcp:8765'
        value=self.service.status();self.assertTrue(value['configured']);self.assertTrue(value['usbRoute']);self.assertTrue(value['usbForwarded']);self.assertNotIn('http',json.dumps(value))
    def test_select_requires_authorized_device(self):
        self.service.devices=lambda:[dict(serial='blocked',state='unauthorized'),dict(serial='ok',state='device')]
        with self.assertRaises(ValueError):self.service.select('blocked')
        self.service.select('ok');self.assertEqual(self.service.serial,'ok')
    def test_usb_restore_does_not_change_non_usb_configuration(self):
        self.service.status=lambda:dict(usbRoute=False)
        with self.assertRaises(ValueError):self.service.restore_usb()
        self.device.command.assert_not_called()
class CompanionHttpTests(unittest.TestCase):
    def setUp(self):
        self.server=ThreadingHTTPServer(('127.0.0.1',0),CompanionHandler);self.server.service=Mock();self.server.service.lock=threading.RLock();self.server.service.status.return_value=dict(connected=True)
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start();self.url=f'http://127.0.0.1:{self.server.server_port}'
    def tearDown(self):self.server.shutdown();self.server.server_close();self.thread.join()
    def test_local_status_and_html(self):
        self.assertTrue(json.load(urllib.request.urlopen(self.url+'/status'))['connected'])
        self.assertIn('会议助手',urllib.request.urlopen(self.url+'/').read().decode('utf-8-sig'))
    def test_automatic_handoff_status_and_local_saved_report_endpoint(self):
        self.server.service.handoff_status.return_value=dict(connected=True,reports=[dict(state='saved')],folder='output')
        self.assertEqual(json.load(urllib.request.urlopen(self.url+'/handoff'))['reports'][0]['state'],'saved')
        self.server.service.read_saved_report.return_value=b'local report'
        self.assertEqual(urllib.request.urlopen(self.url+'/saved-report?name='+NAME).read(),b'local report')
    def test_cross_origin_write_rejected(self):
        req=urllib.request.Request(self.url+'/copy',data=b'{}',headers={'Origin':'https://example.org','X-Caption-Editor':'1'})
        with self.assertRaises(urllib.error.HTTPError) as e:urllib.request.urlopen(req)
        self.assertEqual(e.exception.code,403);self.server.service.copy_reports.assert_not_called()
    def test_write_requires_explicit_header(self):
        with self.assertRaises(urllib.error.HTTPError) as e:urllib.request.urlopen(self.url+'/copy',data=b'{}')
        self.assertEqual(e.exception.code,403)
    def test_copy_and_title_error_are_reported(self):
        self.server.service.copy_reports.return_value=dict(copied=1,folder='output')
        req=urllib.request.Request(self.url+'/copy',data=b'{}',headers={'X-Caption-Editor':'1'})
        self.assertEqual(json.load(urllib.request.urlopen(req))['copied'],1)
        self.server.service.write_draft.side_effect=ValueError('stale')
        req=urllib.request.Request(self.url+'/draft',data=b'{}',headers={'X-Caption-Editor':'1'})
        with self.assertRaises(urllib.error.HTTPError) as e:urllib.request.urlopen(req)
        self.assertEqual(e.exception.code,409)
if __name__=='__main__':unittest.main()
