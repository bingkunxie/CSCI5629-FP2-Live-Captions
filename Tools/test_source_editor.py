import json
import threading
import unittest
import urllib.request
import urllib.error
from http.server import HTTPServer
from edit_caption_source import Handler

class DeviceStub:
    def __init__(self): self.saved=None
    def read(self): return dict(id='current',source='原文')
    def write(self,value):
        if value.get('id')!='current': raise ValueError('stale')
        self.saved=value

class SourceEditorTests(unittest.TestCase):
    def setUp(self):
        self.server=HTTPServer(('127.0.0.1',0),Handler);self.server.device=DeviceStub()
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start()
        self.base=f'http://127.0.0.1:{self.server.server_port}'
        self.opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
    def tearDown(self): self.server.shutdown();self.server.server_close();self.thread.join()
    def request(self,path,body=None,headers=None):
        data=None if body is None else json.dumps(body,ensure_ascii=False).encode('utf-8')
        req=urllib.request.Request(self.base+path,data=data,headers=headers or {})
        return self.opener.open(req,timeout=3)
    def test_unicode_edit_requires_explicit_post_and_matching_draft(self):
        with self.request('/draft') as response: self.assertEqual(json.load(response)['source'],'原文')
        with self.request('/draft',dict(id='current',source='修改后的原文'),{'X-Caption-Editor':'1'}) as response: self.assertEqual(response.status,200)
        self.assertEqual(self.server.device.saved['source'],'修改后的原文')
        with self.assertRaises(urllib.error.HTTPError) as failure: self.request('/draft',dict(id='stale',source='wrong'),{'X-Caption-Editor':'1'})
        self.assertEqual(failure.exception.code,409)
    def test_cross_origin_and_missing_header_cannot_write(self):
        for headers in ({},{'X-Caption-Editor':'1','Origin':'https://unrelated.example'}):
            with self.assertRaises(urllib.error.HTTPError) as failure: self.request('/draft',dict(id='current',source='x'),headers)
            self.assertEqual(failure.exception.code,403)
        self.assertIsNone(self.server.device.saved)
    def test_invalid_host_cannot_read_draft(self):
        with self.assertRaises(urllib.error.HTTPError) as failure: self.request('/draft',headers={'Host':'unrelated.example'})
        self.assertEqual(failure.exception.code,403)
