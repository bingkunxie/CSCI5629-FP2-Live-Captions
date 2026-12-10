"""Optional bounded live comparison using synthetic cases exported by Unity tests.
Uses existing authorized UMN access; never reads meeting notes. Makes up to 32 paid
requests. Run explicitly: python Tools/validate_meeting_terminology.py CASES OUTPUT
Set UMN_GATEWAY_KEY_FILE if the existing private key is outside .secrets/umn-key.txt.
"""
import json, os, statistics, sys, time, urllib.request, urllib.error
from pathlib import Path

def main():
    cases_path, output_path = map(Path, sys.argv[1:])
    evidence = json.loads(cases_path.read_text(encoding='utf-8-sig'))
    assert 0 < len(evidence['cases']) <= 16
    key_path = Path(os.environ.get('UMN_GATEWAY_KEY_FILE', Path(__file__).resolve().parents[1]/'.secrets/umn-key.txt'))
    key = key_path.read_text(encoding='utf-8-sig').strip()
    results = []; failure = None
    for index, case in enumerate(evidence['cases']):
        for variant in (['baseline', 'glossary'] if index % 2 == 0 else ['glossary', 'baseline']):
            prompt = case['baselinePrompt' if variant == 'baseline' else 'prompt']
            body = json.dumps({'model':'gpt-6-luna', 'messages':[{'role':'system','content':prompt},{'role':'user','content':case['source']}]}, ensure_ascii=False).encode('utf-8')
            request = urllib.request.Request('http://127.0.0.1:8765/v1/chat/completions', data=body, headers={'Authorization':'Bearer '+key,'Content-Type':'application/json'})
            start = time.perf_counter()
            try:
                with urllib.request.urlopen(request, timeout=30) as response:
                    data = json.load(response)
                translation = data['choices'][0]['message']['content']
                assert isinstance(translation, str) and translation.strip()
            except Exception as error:
                failure = {'case':index+1,'variant':variant,'type':type(error).__name__,'httpStatus':getattr(error,'code',None)}
                break
            results.append({'case':index+1,'variant':variant,'seconds':round(time.perf_counter()-start,3),'translation':translation})
            print('Completed synthetic case', index+1, variant, flush=True)
        if failure: break
    timing = {}
    for variant in ['baseline', 'glossary']:
        values = [item['seconds'] for item in results if item['variant'] == variant]
        if values: timing[variant] = {'count':len(values),'medianSeconds':round(statistics.median(values),3),'minSeconds':min(values),'maxSeconds':max(values)}
    output = {'scope':'Synthetic text-only, one run, alternating order; not ASR, end-to-end latency, certification or a controlled quality study.', 'termCount':evidence['termCount'],'desktopMatchMilliseconds':evidence['desktopMatchMilliseconds'],'cases':evidence['cases'],'results':results,'timing':timing,'failure':failure}
    output_path.write_text(json.dumps(output,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'requestsCompleted':len(results),'failure':failure,'timing':timing}))

if __name__ == '__main__': main()
