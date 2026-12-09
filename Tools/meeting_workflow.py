"""Persist only meeting metadata, never transcript/audio, for an explicit meeting lifecycle."""
import json, os, uuid
from pathlib import Path
from datetime import datetime, timezone

def fresh(revision=0):
    return dict(id=uuid.uuid4().hex,title='',phase='preparing',startedUtc='',endedUtc='',revision=revision,lastSequence=0)

def validate(value):
    if (not isinstance(value,dict) or not isinstance(value.get('id'),str) or not 1<=len(value['id'])<=64 or
        not all(c.isalnum() or c=='-' for c in value['id']) or not isinstance(value.get('title'),str) or
        len(value['title'].encode('utf-16-le'))//2>80 or '\n' in value['title'] or '\r' in value['title'] or
        value.get('phase') not in ('preparing','live','review') or type(value.get('revision')) is not int or value['revision']<0 or
        type(value.get('lastSequence')) is not int or value['lastSequence']<0): raise ValueError('Invalid meeting state.')

class MeetingWorkflow:
    def __init__(self,path=None):
        self.path=Path(path) if path else None
        self.value=json.loads(self.path.read_text(encoding='utf-8')) if self.path and self.path.exists() else fresh()
        validate(self.value)
    def commit(self,value):
        validate(value)
        if self.path:
            self.path.parent.mkdir(parents=True,exist_ok=True)
            tmp=self.path.with_suffix('.tmp')
            with tmp.open('w',encoding='utf-8') as f:
                json.dump(value,f,ensure_ascii=False);f.flush();os.fsync(f.fileno())
            os.replace(tmp,self.path)
        self.value=value
    def packet(self):return dict(type='workflow',workflow=self.value)
    def change(self,action,revision,title=None,busy=False):
        current=self.value
        if revision!=current['revision']: raise ValueError('Meeting stage changed. Please try again.')
        if busy:raise ValueError('Finish or discard the current turn and wait for synchronization.')
        if action=='new':
            if current['phase']!='review':raise ValueError('Finish the current meeting first.')
            value=fresh(current['revision']+1)
        else:
            value=dict(current,revision=current['revision']+1)
            if action=='rename' and current['phase']=='preparing':
                if not isinstance(title,str):raise ValueError('Invalid meeting title.')
                value['title']=title.strip()
            elif action=='start' and current['phase']=='preparing':value.update(phase='live',startedUtc=datetime.now(timezone.utc).isoformat())
            elif action=='end' and current['phase']=='live':value.update(phase='review',endedUtc=datetime.now(timezone.utc).isoformat())
            else:raise ValueError('Meeting stage changed. Please try again.')
        self.commit(value);return self.packet()
    def record_sequence(self,sequence):self.commit(dict(self.value,lastSequence=sequence))
