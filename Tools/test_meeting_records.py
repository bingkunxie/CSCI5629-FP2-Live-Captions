import unittest
import test_quest_pair_relay as base
import json
import asyncio

class RecordRoomTests(unittest.TestCase):
    setUp = base.RoomTests.setUp
    send = base.RoomTests.send
    def test_confirmed_result_has_stable_identity_order_and_correction_audit(self):
        self.send('A',type='acquire',turn='lease1')
        result=self.send('A',type='result',turn='lease1',eventId='record1',source='四点',originalSource='三点',translation='Four',sourceLanguage='zh',reviewed=True)
        self.assertEqual(result['sequence'],1)
        self.assertEqual(result['originalSource'],'三点')
        self.assertTrue(result['reviewed'])
        self.assertEqual(result['meetingId'],self.room.state()['meetingId'])
        self.send('A',type='acquire',turn='lease2')
        replay=self.send('A',type='result',turn='lease2',eventId='record1',source='四点',originalSource='三点',translation='Four',sourceLanguage='zh',reviewed=True)
        self.assertEqual(replay,result)
        self.assertEqual(len(self.room.results),1)
        self.assertEqual(self.room.owner,'')
    def test_relay_cache_is_bounded(self):
        for i in range(505):
            self.send('A',type='acquire',turn=str(i))
            self.send('A',type='result',turn=str(i),eventId=str(i),source='hi',translation='你好',sourceLanguage='en')
        self.assertEqual(len(self.room.results),500)
        self.assertEqual(self.room.results[0]['sequence'],6)

class RecordNetworkTests(unittest.IsolatedAsyncioTestCase):
    asyncSetUp = base.NetworkTests.asyncSetUp
    asyncTearDown = base.NetworkTests.asyncTearDown
    connect = base.NetworkTests.connect
    receive = base.NetworkTests.receive
    async def test_reconnect_replays_confirmed_record_and_cursor_excludes_duplicates(self):
        ar,aw=await self.connect('A');br,bw=await self.connect('B')
        await self.receive(ar,'state',lambda x:x['paired'])
        aw.write(b'{"type":"acquire","turn":"one"}\n');await aw.drain();await self.receive(ar,'grant')
        payload=dict(type='result',turn='one',eventId='stable1',source='Hello',translation='你好',sourceLanguage='en',reviewed=True)
        aw.write((json.dumps(payload)+'\n').encode());await aw.drain()
        result=await self.receive(ar,'result');await self.receive(br,'result')
        bw.close();await bw.wait_closed();await self.receive(ar,'state',lambda x:not x['paired'])
        cr,cw=await self.connect('B');again=await self.receive(cr,'result')
        self.assertEqual(again,result)
        cw.close();await cw.wait_closed();await self.receive(ar,'state',lambda x:not x['paired'])
        r,w=await asyncio.open_connection('127.0.0.1',self.port);self.connections.append((r,w))
        w.write((json.dumps(dict(type='join',role='B',token='test-room-token-not-a-course-key',afterMeeting=result['meetingId'],afterSequence=1))+'\n').encode());await w.drain()
        await self.receive(r,'agenda')
        w.write(b'{"type":"ping"}\n');await w.drain()
        next_packet=json.loads(await asyncio.wait_for(r.readline(),2))
        self.assertEqual(next_packet['type'],'state')
