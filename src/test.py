from prepare import *
from base64 import b64encode
def encode(txt):return b64encode(txt.encode()).decode('ascii')
with (OUT/'tables.test').open('w',encoding='utf-8') as f:
    for t in ('Ink','UI','Keywords'):
        rows=json.loads((OUT/(t+'.en.json')).read_text(encoding="utf-8"))
        ru=read(t,len(rows))
        for i,(ident,text) in enumerate(rows,1):
            value=ru[i]+(' ' if text in ('Day:','Time:','Words:') else '')
            f.write(f'{ident}|{encode(text)}|{encode(value)}\n')
            f.write(f'{ident}|{encode("日本語")}|{encode("日本語")}\n')
