import unittest, tempfile, json, asyncio
from pathlib import Path
from meeting_workflow import MeetingWorkflow
from quest_pair_relay import Room,Relay
import test_quest_pair_relay as base

class WorkflowTests(unittest.TestCase):
    def test_prepare_start_review_next_are_explicit_and_persistent(self):
        with tempfile.TemporaryDirectory(dir=Path.cwd()) as d:
            path=Path(d)/'workflow.json';w=MeetingWorkflow(path);first=w.value['id']
            w.change('rename',0,'中英项目会议');w.change('start',1)
            w.record_sequence(12)
            loaded=MeetingWorkflow(path);self.assertEqual(loaded.value['id'],first);self.assertEqual(loaded.value['lastSequence'],12)
            loaded.change('end',2);self.assertTrue(loaded.value['endedUtc'])
            loaded.change('new',3);self.assertNotEqual(loaded.value['id'],first);self.assertEqual(loaded.value['phase'],'preparing')
    def test_invalid_and_busy_transitions_leave_state_intact(self):
        w=MeetingWorkflow();original=dict(w.value)
        for action,revision,busy in [('end',0,False),('start',99,False),('start',0,True),('new',0,False)]:
            with self.assertRaises(ValueError):w.change(action,revision,busy=busy)
            self.assertEqual(w.value,original)
    def test_title_limits_and_live_rename_rejected(self):
        w=MeetingWorkflow()
        for title in ['x'*81,'line\nbreak']:
            with self.assertRaises(ValueError):w.change('rename',0,title)
        w.change('start',0)
        with self.assertRaises(ValueError):w.change('rename',1,'late')
    def test_failed_persistence_does_not_advance_stage(self):
        with tempfile.TemporaryDirectory(dir=Path.cwd()) as d:
            path=Path(d)/'workflow.json';w=MeetingWorkflow(path);path.with_suffix('.tmp').mkdir()
            with self.assertRaises(OSError):w.change('start',0)
            self.assertEqual(w.value['phase'],'preparing')

class WorkflowRoomTests(unittest.TestCase):
    def setUp(self):
        self.room=Room();self.a=object();self.b=object();self.room.join('A',self.a);self.room.join('B',self.b)
        self.send('A',type='availability',busy=False);self.send('B',type='availability',busy=False)
    def send(self,role,**message):return self.room.handle(role,self.a if role=='A' else self.b,message)
    def test_no_capture_before_start_or_after_end(self):
        self.assertFalse(self.send('A',type='acquire',turn='x')['granted'])
        self.assertEqual(self.send('A',type='workflow_change',action='start',revision=0)['workflow']['phase'],'live')
        self.assertEqual(self.send('B',type='workflow_change',action='end',revision=1)['workflow']['phase'],'review')
        self.assertFalse(self.send('A',type='acquire',turn='x')['granted'])
    def test_peer_draft_or_unacknowledged_record_prevents_end(self):
        self.send('A',type='workflow_change',action='start',revision=0)
        self.send('B',type='availability',busy=True)
        self.assertEqual(self.send('A',type='workflow_change',action='end',revision=1)['type'],'notice')
        self.assertEqual(self.room.workflow.value['phase'],'live')
    def test_active_speaker_blocks_end_even_if_availability_is_stale(self):
        self.send('A',type='workflow_change',action='start',revision=0)
        self.send('B',type='acquire',turn='speaking')
        self.send('B',type='availability',busy=False)
        self.assertEqual(self.send('A',type='workflow_change',action='end',revision=1)['type'],'notice')
    def test_new_meeting_resets_agenda_identity_and_records_without_reusing_id(self):
        old=self.room.record_meeting_id
        self.send('A',type='agenda_replace',agendaVersion=0,items=[dict(text='Previous agenda')])
        self.send('A',type='workflow_change',action='start',revision=0)
        self.send('A',type='workflow_change',action='end',revision=1)
        self.send('A',type='workflow_change',action='new',revision=2)
        self.assertNotEqual(self.room.record_meeting_id,old)
        self.assertEqual(self.room.meeting.agenda['meetingId'],self.room.record_meeting_id)
        self.assertEqual(self.room.meeting.agenda['items'],[])
    def test_persisted_sequence_survives_relay_restart(self):
        with tempfile.TemporaryDirectory(dir=Path.cwd()) as d:
            path=Path(d)/'agenda.json';room=Room(agenda_path=path);room.workflow.change('start',0);room.workflow.record_sequence(4)
            reload=Room(agenda_path=path)
            self.assertEqual(reload.record_meeting_id,room.record_meeting_id);self.assertEqual(reload.result_sequence,4)
    def test_finished_agenda_is_read_only(self):
        self.send('A',type='workflow_change',action='start',revision=0);self.send('A',type='workflow_change',action='end',revision=1)
        self.assertEqual(self.send('A',type='agenda_replace',agendaVersion=0,items=[])['type'],'notice')

class WorkflowNetworkTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.relay=Relay('test-room-token-not-a-course-key')
        self.server=await asyncio.start_server(self.relay.connection,'127.0.0.1',0);self.port=self.server.sockets[0].getsockname()[1];self.connections=[]
    asyncTearDown=base.NetworkTests.asyncTearDown
    connect=base.NetworkTests.connect
    receive=base.NetworkTests.receive
    async def test_both_peers_follow_full_lifecycle(self):
        ar,aw=await self.connect('A');br,bw=await self.connect('B')
        a=await self.receive(ar,'workflow');b=await self.receive(br,'workflow');self.assertEqual(a,b)
        async def send(writer,**value):writer.write((json.dumps(value)+'\n').encode());await writer.drain()
        await send(aw,type='availability',busy=False);await send(bw,type='availability',busy=False)
        await self.receive(br,'state')
        await asyncio.sleep(.03)
        await send(aw,type='workflow_change',action='start',revision=0)
        first=await self.receive(ar,'workflow',lambda p:p['workflow']['phase']=='live')
        self.assertEqual(first,await self.receive(br,'workflow',lambda p:p['workflow']['phase']=='live'))
        await send(bw,type='workflow_change',action='end',revision=1)
        self.assertEqual((await self.receive(ar,'workflow'))['workflow']['phase'],'review')
        self.assertEqual((await self.receive(br,'workflow'))['workflow']['phase'],'review')
