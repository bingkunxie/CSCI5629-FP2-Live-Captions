"""Summarize FP2 timing logs from one app launch. Input via stdin, no log text retained."""
import re
import statistics
import sys

def summarize(lines):
    attempts = {}
    for line in lines:
        if '[FP2]' not in line:
            continue
        values = dict(re.findall(r'\b(attempt|capture_to_original_frame_s|capture_to_caption_frame_s|audio_prep_s|stt_s|translation_s)=(\d+(?:[.,]\d+)?)', line))
        key = values.pop('attempt', None)
        if key and values:
            attempts.setdefault(key, {}).update({k: float(v.replace(',', '.')) for k,v in values.items()})
    complete = [v for v in attempts.values() if 'capture_to_caption_frame_s' in v]
    result = {'complete':len(complete), 'original_only_in_log':len(attempts)-len(complete)}
    if complete:
        for field in ['audio_prep_s','stt_s','translation_s','capture_to_caption_frame_s']:
            samples = [v[field] for v in complete if field in v]
            if samples:
                result['median_'+field] = round(statistics.median(samples),3)
        first = [v.get('capture_to_original_frame_s',v['capture_to_caption_frame_s']) for v in complete]
        result['median_first_text_s'] = round(statistics.median(first),3)
        result['separate_original_frames'] = sum('capture_to_original_frame_s' in v for v in complete)
    return result

if __name__ == '__main__':
    print(summarize(sys.stdin))
