"""Map display fragments in the installed Ink story. Keep all logic tokens intact."""
import re, json

def lines(src):
    for m in re.finditer(r'"\^((?:[^"\\]|\\.)*)"',src):
        raw=m[1]
        a=src[m.end():m.end()+140]
        b=src[m.start()-20:m.start()]
        if not raw.strip():continue
        kind=''
        if a.startswith(',"\\n"') and raw not in ('set','repeat','KEEP_PREVIOUS'):
            kind='line'
        elif a.startswith(',"#","^id:'):
            kind='table'
        elif a.startswith(',"#","^next'):
            kind='choice'
        elif a.startswith(',"/str",') and b.endswith(',"ev","str",') and (a.startswith((',"/str",{"VAR?":',',"/str",{"CNT?":',',"/str","/ev",{"*":'))):
            if raw!='repeat':kind='choice'
        elif re.match(r'^,"/str","/ev",\{"VAR=":"(dualscreen|scrambledText|nimaThinkingText|glitchText|behindText)"',a):
            if raw not in ('!OFF','KEEP_PREVIOUS'):kind='var'
        elif a.startswith(',{"->":".^'):
            kind='fragment'
        if not kind: continue
        lead=re.match(r'^\s*(?:(?:YOU|MOM|NIMA|\?\?\?|PEARL|ANNABELLE|LIFEGUARD|COACH|TIFFANY|TAMMY|DAD):\s*)?',raw)[0]
        body=raw[len(lead):].rstrip()
        txt=json.loads('"'+body+'"')
        if not re.search('[a-zA-Z]',re.sub(r'<[^>]+>|\{[^}]+\}','',txt)):continue
        tag=re.match('^,"#","\\^id:([^"]+)',a)
        yield m.start(1)+len(lead),body,lead,txt,kind,tag[1].strip() if tag else None
def norm(t):
    return re.sub(r'\s+',' ',t.replace('’',"'").replace('“','"').replace('”','"').replace('…','...')).strip()
def maplines(src,table):
    known={}
    for i,(_,t) in enumerate(table,1):
        known.setdefault(norm(t),i)
    extra={}
    entries=[]
    for pos,raw,lead,txt,kind,tag in lines(src):
        n=known.get(norm(txt))
        if not n:
            extra.setdefault(norm(txt),(len(extra)+1,txt,lead.strip().rstrip(':'),kind))
            n=-extra[norm(txt)][0]
        entries.append((pos,raw,n,tag))
    return entries,list(extra.values())
