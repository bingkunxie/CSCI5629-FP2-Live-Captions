"""Optional Unicode source correction over authorized USB. No gateway calls or audio storage."""
import argparse
import json
import subprocess
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlsplit

PACKAGE = 'edu.umn.csci5629.livecaptions'
PAGE = '''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>会议文字编辑 / Meeting text editor</title><style>
body{font:18px system-ui;max-width:760px;margin:40px auto;padding:24px;background:#f4f5ef;color:#193c37}
textarea{box-sizing:border-box;width:100%;min-height:240px;font:inherit;padding:16px;border:1px solid #aac0b6;border-radius:12px}
button{font:inherit;padding:12px 20px;background:#285d50;color:white;border:0;border-radius:8px;margin:16px 10px 0 0}p{line-height:1.6}
</style><h1>修改会议文字 / Edit meeting text</h1>
<p>在头显打开“会议名称”或按 X 纠错，再点“载入草稿”。发送后回到头显按 B 应用。纠错后的译文仍需再次确认。<br>
Open Meeting title or press X to correct source in the headset. Load, edit and send back. Press B in the headset to apply. Corrected translations still require confirmation.</p>
<textarea id="source" maxlength="8000" aria-label="识别原文 / Recognized source"></textarea>
<button id="load">载入草稿 / Load</button><button id="send" disabled>发送到头显 / Send</button>
<p id="status" role="status"></p><script>
let id='';const source=document.getElementById('source'),status=document.getElementById('status'),send=document.getElementById('send');
document.getElementById('load').onclick=async()=>{try{let r=await fetch('/draft');if(!r.ok)throw Error();let d=await r.json();id=d.id;source.value=d.source;send.disabled=false;status.textContent='已载入 / Loaded'}catch{status.textContent='请连接 USB，并在头显按 X 打开纠错 / Connect USB and open correction with X'}};
send.onclick=async()=>{try{let r=await fetch('/draft',{method:'POST',headers:{'Content-Type':'application/json','X-Caption-Editor':'1'},body:JSON.stringify({id,source:source.value})});if(!r.ok)throw Error();status.textContent='已发送。请回到头显检查并按 B 应用。 / Sent. Review in the headset and press B to apply.'}catch{status.textContent='发送失败或草稿已变化，请重新载入 / Draft changed or send failed; reload'}};
</script></html>'''.encode('utf-8')

class Device:
    def __init__(self, adb, serial):
        self.prefix = [adb] + (['-s', serial] if serial else ['-d'])
    def command(self, args, data=None):
        result = subprocess.run(self.prefix + args, input=data, capture_output=True, timeout=10)
        if result.returncode: raise ValueError('Device unavailable')
        return result.stdout
    def read(self):
        self.command(['shell','run-as',PACKAGE,'test','-f','files/caption-source-draft.json'])
        data=json.loads(self.command(['exec-out','run-as',PACKAGE,'cat','files/caption-source-draft.json']))
        if not isinstance(data.get('id'),str) or not isinstance(data.get('source'),str): raise ValueError('Invalid draft')
        return data
    def write(self, value):
        if (not isinstance(value,dict) or not isinstance(value.get('id'),str) or
            not isinstance(value.get('source'),str) or not value['source'].strip() or
            len(value['source'].encode('utf-16-le'))//2>8000): raise ValueError('Invalid correction')
        if self.read()['id'] != value['id']: raise ValueError('Stale draft')
        # Constant shell command only; user text goes through stdin, never shell interpolation.
        self.command(['shell','-T','run-as',PACKAGE,'sh','-c',
            '"cat > files/caption-source-edit.json.tmp && mv files/caption-source-edit.json.tmp files/caption-source-edit.json"'],
            json.dumps(value,ensure_ascii=False).encode('utf-8'))

class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args): pass  # Never log conversation text.
    def permitted(self):
        allowed={f'127.0.0.1:{self.server.server_port}',f'localhost:{self.server.server_port}'}
        origin=self.headers.get('Origin')
        return self.headers.get('Host') in allowed and (not origin or urlsplit(origin).netloc in allowed)
    def reply(self, code, data=b'', mime='application/json'):
        self.send_response(code);self.send_header('Content-Type',mime);self.send_header('Cache-Control','no-store')
        self.send_header('X-Content-Type-Options','nosniff');self.send_header('Content-Length',str(len(data)));self.end_headers();self.wfile.write(data)
    def do_GET(self):
        if not self.permitted(): self.reply(403);return
        try:
            if self.path=='/': self.reply(200,PAGE,'text/html; charset=utf-8')
            elif self.path=='/draft': self.reply(200,json.dumps(self.server.device.read(),ensure_ascii=False).encode('utf-8'))
            else: self.reply(404)
        except (ValueError,OSError,subprocess.TimeoutExpired): self.reply(409)
    def reject_post(self):
        # Windows can reset a connection closed with unread request bytes.
        # Reject before draining. Never parse or apply the rejected body.
        self.close_connection = True
        self.reply(403)
        try:
            size = int(self.headers.get('Content-Length', '0'))
            if 0 < size <= 65536 and not self.headers.get('Transfer-Encoding'):
                self.connection.settimeout(0.5)
                self.rfile.read(size)
        except (OSError, ValueError):
            pass

    def do_POST(self):
        if not self.permitted() or self.path!='/draft' or self.headers.get('X-Caption-Editor')!='1': self.reject_post();return
        try:
            size=int(self.headers.get('Content-Length','0'))
            if not 0<size<=65536: raise ValueError('Invalid size')
            self.server.device.write(json.loads(self.rfile.read(size)));self.reply(200,b'{}')
        except (ValueError,OSError,subprocess.TimeoutExpired): self.reply(409)

def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--adb',default='adb');parser.add_argument('--serial');parser.add_argument('--port',type=int,default=8768)
    args=parser.parse_args();server=HTTPServer(('127.0.0.1',args.port),Handler);server.device=Device(args.adb,args.serial)
    print(f'Caption source editor: http://127.0.0.1:{args.port}',flush=True)
    try: server.serve_forever()
    except KeyboardInterrupt: pass
    finally: server.server_close()
if __name__=='__main__': main()
