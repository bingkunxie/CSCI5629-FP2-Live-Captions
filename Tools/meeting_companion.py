"""One local USB companion for connection checks, Unicode editing and exported reports.
No gateway calls, credentials, microphone access or automatic caption confirmation.
"""
import argparse,json,re,subprocess,threading,webbrowser,hashlib,os,tempfile
from pathlib import Path
from http.server import ThreadingHTTPServer
from urllib.parse import urlsplit,parse_qs
from edit_caption_source import Device,Handler,PACKAGE
REPORT=re.compile(r'Conversation-\d{8}-\d{6}-\d{3}\.md')

class Companion:
    def __init__(self,adb,serial,out):
        self.adb=adb;self.serial=serial;self.out=Path(out);self.lock=threading.RLock()
        self.handoff_result=dict(connected=False,reports=[],folder=str(self.out.resolve()))
    def devices(self):
        r=subprocess.run([self.adb,'devices'],capture_output=True,timeout=10)
        if r.returncode:raise ValueError('ADB unavailable')
        return [dict(serial=p[0],state=p[1]) for line in r.stdout.decode().splitlines()[1:] if len(p:=line.split())>=2]
    def device(self):
        available=[d['serial'] for d in self.devices() if d['state']=='device']
        if self.serial and self.serial in available:return Device(self.adb,self.serial)
        if not self.serial and len(available)==1:return Device(self.adb,available[0])
        raise ValueError('Connect, authorize and select one headset')
    def select(self,serial):
        if serial not in [d['serial'] for d in self.devices() if d['state']=='device']:raise ValueError('Device unavailable')
        self.serial=serial
        self.handoff_result=dict(connected=False,reports=[],folder=str(self.out.resolve()))
    def exists(self,device,name):
        try:device.command(['shell','run-as',PACKAGE,'test','-f','files/'+name]);return True
        except ValueError:return False
    def status(self):
        devices=self.devices();result=dict(devices=devices,selected=self.serial,connected=False,configured=False,paired=False,usbRoute=False,usbForwarded=False)
        try:device=self.device()
        except ValueError:return result
        result['connected']=True;result['selected']=device.prefix[-1]
        try:
            device.command(['shell','run-as',PACKAGE,'test','-d','files'])
            result['configured']=self.exists(device,'umn-key.txt');result['paired']=self.exists(device,'pair-session.json')
            if self.exists(device,'gateway-url.txt'):
                route=device.command(['exec-out','run-as',PACKAGE,'cat','files/gateway-url.txt']).decode().strip()
                result['usbRoute']=route=='http://127.0.0.1:8765'
            result['usbForwarded']=b'tcp:8765 tcp:8765' in device.command(['reverse','--list'])
        except ValueError:result['appUnavailable']=True
        return result
    def restore_usb(self):
        if not self.status()['usbRoute']:raise ValueError('This headset is not configured for the USB speech route')
        self.device().command(['reverse','tcp:8765','tcp:8765'])
    def names(self):
        device=self.device()
        try:device.command(['shell','run-as',PACKAGE,'test','-d','files/NotebookExports'])
        except ValueError:return []
        return sorted(n for n in device.command(['exec-out','run-as',PACKAGE,'ls','files/NotebookExports']).decode().splitlines() if REPORT.fullmatch(n))
    def read_report(self,name):
        if not isinstance(name,str) or not REPORT.fullmatch(name) or name not in self.names():raise ValueError('Invalid report')
        return self.device().command(['exec-out','run-as',PACKAGE,'cat','files/NotebookExports/'+name])
    def copy_reports(self):
        self.out.mkdir(parents=True,exist_ok=True);copied=0
        for name in self.names():
            content=self.read_report(name)
            if self._save_report(name,content):copied+=1
        return dict(copied=copied,folder=str(self.out.resolve()))
    def _save_report(self,name,content):
        if not REPORT.fullmatch(name):raise ValueError('Invalid report name')
        self.out.mkdir(parents=True,exist_ok=True);dest=self.out/name
        if dest.exists():
            if dest.read_bytes()!=content:raise ValueError('Existing report differs')
            return False
        # Complete and flush the file before making it visible; hard link never overwrites.
        temp=None
        try:
            with tempfile.NamedTemporaryFile(dir=self.out,prefix='.report-',suffix='.tmp',delete=False) as f:
                temp=Path(f.name);f.write(content);f.flush();os.fsync(f.fileno())
            try:os.link(temp,dest)
            except FileExistsError:
                if dest.read_bytes()!=content:raise ValueError('Existing report differs')
                return False
            if dest.read_bytes()!=content:raise ValueError('Report verification failed')
            return True
        finally:
            if temp is not None:temp.unlink(missing_ok=True)
    def _request_names(self,device):
        try:device.command(['shell','run-as',PACKAGE,'test','-d','files/ReportRequests'])
        except ValueError:return []
        return sorted(n for n in device.command(['exec-out','run-as',PACKAGE,'ls','files/ReportRequests']).decode().splitlines() if re.fullmatch(r'[a-f0-9]{32}\.json',n))
    def _read_json(self,device,path):
        if not re.fullmatch(r'Report(?:Requests|Receipts)/[a-f0-9]{32}\.json',path):raise ValueError('Invalid transfer path')
        if not self.exists(device,path):return None
        raw=device.command(['exec-out','run-as',PACKAGE,'cat','files/'+path])
        if len(raw)>16384:raise ValueError('Transfer metadata too large')
        return json.loads(raw.decode('utf-8-sig'))
    def _read_report_from(self,device,name):
        if not REPORT.fullmatch(name):raise ValueError('Invalid report')
        return device.command(['exec-out','run-as',PACKAGE,'cat','files/NotebookExports/'+name])
    def _write_receipt(self,device,key,value):
        if not re.fullmatch(r'[a-f0-9]{32}',key):raise ValueError('Invalid receipt key')
        path='files/ReportReceipts/'+key+'.json'
        device.command(['shell','run-as',PACKAGE,'mkdir','-p','files/ReportReceipts'])
        device.command(['shell','-T','run-as',PACKAGE,'sh','-c','"cat > '+path+'.tmp && mv '+path+'.tmp '+path+'"'],json.dumps(value,ensure_ascii=False).encode())
    @staticmethod
    def _valid_request(value):
        return (isinstance(value,dict) and type(value.get('version')) is int and value.get('version')==1 and
            isinstance(value.get('id'),str) and re.fullmatch(r'[a-f0-9]{32}',value['id']) and
            isinstance(value.get('file'),str) and REPORT.fullmatch(value['file']) and
            isinstance(value.get('sha256'),str) and re.fullmatch(r'[a-f0-9]{64}',value['sha256']) and
            isinstance(value.get('title'),str) and len(value['title'])<=160 and
            isinstance(value.get('meetingId'),str) and 0<len(value['meetingId'])<=64)
    @staticmethod
    def _same_transfer(a,b):
        return isinstance(a,dict) and isinstance(b,dict) and type(a.get('version')) is int and all(a.get(k)==b.get(k) for k in ('version','id','file','sha256'))
    def process_report_requests(self):
        device=self.device();reports=[]
        for name in self._request_names(device):
            key=name[:-5];request=None;state='error'
            try:
                request=self._read_json(device,'ReportRequests/'+name)
                if not self._valid_request(request):raise ValueError('Invalid transfer request')
                receipt=self._read_json(device,'ReportReceipts/'+name)
                if self._same_transfer(receipt,request) and receipt.get('state')=='saved':state='saved'
                else:
                    content=self._read_report_from(device,request['file'])
                    if hashlib.sha256(content).hexdigest()!=request['sha256']:raise ValueError('Report changed')
                    self._save_report(request['file'],content)
                    # A newer headset snapshot must never receive this older acknowledgement.
                    current=self._read_json(device,'ReportRequests/'+name)
                    if not self._same_transfer(current,request):raise ValueError('Request changed')
                    self._write_receipt(device,key,dict(version=1,id=request['id'],file=request['file'],sha256=request['sha256'],state='saved'))
                    state='saved'
            except (ValueError,OSError,AttributeError,TypeError,subprocess.TimeoutExpired):
                if self._valid_request(request):
                    try:self._write_receipt(device,key,dict(version=1,id=request['id'],file=request['file'],sha256=request['sha256'],state='error'))
                    except (ValueError,OSError,subprocess.TimeoutExpired):pass
            reports.append(dict(title=request.get('title','') if self._valid_request(request) else '',file=request.get('file','') if self._valid_request(request) else '',state=state,local=self._valid_request(request) and (self.out/request['file']).is_file()))
        return dict(connected=True,reports=reports,folder=str(self.out.resolve()))
    def read_saved_report(self,name):
        if not isinstance(name,str) or not REPORT.fullmatch(name):raise ValueError('Invalid report')
        path=self.out/name
        if path.resolve().parent!=self.out.resolve() or not path.is_file():raise ValueError('Saved report unavailable')
        return path.read_bytes()
    def open_folder(self):
        self.out.mkdir(parents=True,exist_ok=True)
        if os.name!='nt':raise ValueError('Open the displayed folder manually')
        os.startfile(str(self.out.resolve()))
    def handoff_status(self):return self.handoff_result
    def run_handoffs(self,stop):
        while not stop.is_set():
            with self.lock:
                try:self.handoff_result=self.process_report_requests()
                except (ValueError,OSError,AttributeError,TypeError,subprocess.TimeoutExpired):
                    self.handoff_result=dict(connected=False,reports=[],folder=str(self.out.resolve()))
            stop.wait(3)
    def read_draft(self):
        draft=self.device().read();limit=draft.get('maxLength',8000)
        draft['maxLength']=limit if type(limit)is int and 1<=limit<=8000 else 8000
        draft['kind']=draft.get('kind','source')
        return draft
    def write_draft(self,value):
        current=self.read_draft()
        if not isinstance(value,dict) or not isinstance(value.get('source'),str):raise ValueError('Invalid text')
        if len(value['source'].encode('utf-16-le'))//2>current['maxLength']:raise ValueError('Text too long')
        if current.get('kind')=='title' and any(c in value['source'] for c in '\r\n'):raise ValueError('Title must be one line')
        self.device().write(value)

class CompanionHandler(Handler):
    def do_GET(self):
        if not self.permitted():self.reply(403);return
        try:
            with self.server.service.lock:
                path=urlsplit(self.path)
                if path.path=='/':self.reply(200,Path(__file__).with_name('meeting_companion.html').read_bytes(),'text/html; charset=utf-8');return
                if path.path=='/status':data=self.server.service.status()
                elif path.path=='/draft':data=self.server.service.read_draft()
                elif path.path=='/reports':data=dict(names=self.server.service.names())
                elif path.path=='/handoff':data=self.server.service.handoff_status()
                elif path.path in ('/report','/saved-report'):
                    name=parse_qs(path.query).get('name',[''])[0]
                    content=self.server.service.read_saved_report(name) if path.path=='/saved-report' else self.server.service.read_report(name)
                    self.send_response(200);self.send_header('Content-Type','text/markdown; charset=utf-8');self.send_header('Content-Disposition','attachment; filename="'+name+'"');self.send_header('Cache-Control','no-store');self.send_header('X-Content-Type-Options','nosniff');self.send_header('Content-Length',str(len(content)));self.end_headers();self.wfile.write(content);return
                else:self.reply(404);return
                self.reply(200,json.dumps(data,ensure_ascii=False).encode())
        except (ValueError,OSError,AttributeError,subprocess.TimeoutExpired):self.reply(409,b'{"error":"Device unavailable or requested content is not ready"}')
    def do_POST(self):
        if not self.permitted() or self.headers.get('X-Caption-Editor')!='1':self.reject_post();return
        try:
            size=int(self.headers.get('Content-Length','0'))
            if not 0<size<=65536:raise ValueError('Invalid size')
            data=json.loads(self.rfile.read(size));result={}
            with self.server.service.lock:
                if self.path=='/draft':self.server.service.write_draft(data)
                elif self.path=='/select':self.server.service.select(data.get('serial'))
                elif self.path=='/usb':self.server.service.restore_usb()
                elif self.path=='/copy':result=self.server.service.copy_reports()
                elif self.path=='/open-folder':self.server.service.open_folder()
                else:self.reply(404);return
            self.reply(200,json.dumps(result,ensure_ascii=False).encode())
        except (ValueError,OSError,AttributeError,subprocess.TimeoutExpired):self.reply(409,b'{"error":"Action failed; reload and check the selected headset"}')

def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--adb',default='adb');parser.add_argument('--serial');parser.add_argument('--port',type=int,default=8768)
    parser.add_argument('--open',action='store_true',help='Open the local page after binding the server')
    parser.add_argument('--out',type=Path,default=Path(__file__).resolve().parents[1]/'NotebookExports')
    args=parser.parse_args();server=ThreadingHTTPServer(('127.0.0.1',args.port),CompanionHandler);server.service=Companion(args.adb,args.serial,args.out)
    print(f'Meeting companion: http://127.0.0.1:{server.server_port}',flush=True)
    print('Export folder: '+str(args.out.resolve()),flush=True)
    stop=threading.Event();worker=threading.Thread(target=server.service.run_handoffs,args=(stop,),daemon=True);worker.start()
    if args.open:webbrowser.open(f'http://127.0.0.1:{server.server_port}')
    try:server.serve_forever()
    except KeyboardInterrupt:pass
    finally:stop.set();server.server_close();worker.join(timeout=12)
if __name__=='__main__':main()
