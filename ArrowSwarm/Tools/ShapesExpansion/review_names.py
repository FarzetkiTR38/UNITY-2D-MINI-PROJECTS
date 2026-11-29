"""Name all 950 review cards in Turkish using CLDR and curated object names."""
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
work = Path(sys.argv[1])
flat = json.loads((work/'fluent-flat.json').read_text(encoding='utf-8'))
chars = {name: ''.join(chr(int(code,16)) for code in key.split('-')).replace('\ufe0f','')
         for key,name in flat['chars'].items()}
words = {}
for name in ('tr-annotations.json','tr-annotations-derived.json'):
    section = next(iter(json.loads((work/name).read_text(encoding='utf-8')).values()))
    words.update({c.replace('\ufe0f',''):value['tts'][0]
                  for c,value in section['annotations'].items() if value.get('tts')})
park = dict(line.split('|',1) for line in (HERE/'extra_names_tr.txt').read_text(encoding='utf-8').splitlines() if line)
levels = json.loads((HERE/'subjects.json').read_text(encoding='utf-8'))['levels']
names = {}
for v in levels:
    source,slug=v['source'].split('/')
    name = park[slug] if source=='icon-park' else words[chars[slug]]
    first = 'İ' if name[0]=='i' else name[0].upper()
    names[v['level']] = first+name[1:]
assert len(names)==950
(HERE/'review_names_tr.json').write_text(json.dumps(names,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
