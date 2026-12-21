"""Assemble the Russian text, validate formatting and generate the offset map."""
from pathlib import Path
import gzip, hashlib, struct, json, re, sys
from story import maplines,lines
from extract import ROOT, OUT
TR=ROOT/'translation'
preview='--preview' in sys.argv
def read(part,total):
    entries={}
    for path in sorted(TR.glob(part+'*.txt')):
        for line in path.read_text(encoding='utf-8-sig').splitlines():
            if not line.strip():continue
            n,s=line.split(' ',1)
            n=int(n)
            assert 0<n<=total and n not in entries and s.strip(), (path,n)
            entries[n]=s.replace('\\n','\n').replace('\\r','\r')
    missing=set(range(1,total+1))-entries.keys()
    print(part,len(entries),'/',total)
    if missing and not preview:raise ValueError((part,sorted(missing)[:10]))
    return entries
def pairs(name):
    for line in (TR/name).read_text(encoding='utf-8-sig').splitlines():
        if line.strip():
            a,b=line.split('|',1)
            yield a.replace('\\n','\n'),b.replace('\\n','\n')
def string(s):
    v=s.encode('utf-8')
    return struct.pack('<i',len(v))+v
def check(original,ru,table,idx):
    def tags(t):return re.findall(r'</?[a-zA-Z][^<>]*>|\{[^{}]*\}',t)
    if tags(original)!=tags(ru):
        print('tags',table,idx,tags(original),tags(ru))
        if not preview:raise ValueError('Check tags')
    if re.match(r'^(YOU|MOM|NIMA|ANNABELLE|\?\?\?): ',ru):raise ValueError(('speaker',idx))
def main():
    source=(OUT/'story.json').read_text(encoding='utf-8')
    assert hashlib.sha256(source.encode()).hexdigest()=='58c2b420dddadaf14ed19784a1e778cde7e24c790a614f2a2532d0ed24869c1d'
    words={}
    data={}
    result=bytearray()
    for tab in ('Ink','Keywords','UI'):
        rows=json.loads((OUT/(tab+'.en.json')).read_text(encoding='utf-8'))
        data[tab]=read(tab,len(rows))
        if tab=='Ink':slots,extra=maplines(source,rows)
        for i,(ident,orig) in enumerate(rows,1):
            ru=data[tab].get(i,orig)
            check(orig,ru,tab,i)
            if tab!='Ink':
                if orig in ('Day:','Time:','Words:'):ru+=' '
                words[orig.strip()]=ru
            result+=struct.pack('<q',ident)+hashlib.sha256(orig.encode()).digest()[:8]+string(ru)
    words.update(pairs('Extra.txt'))
    words.update(pairs('Labels.txt'))
    result=struct.pack('<i',2416)+result+struct.pack('<i',len(words))
    for a,b in words.items():result+=string(a)+string(b)
    print('Labels',len(words))
    ruExtra=read('Story',len(extra))
    for i,txt,prefix,kind in extra:
        if i in ruExtra:check(txt,ruExtra[i],'story',i)
    # These are concatenations in Ink, not text shown to the player.
    commands={2220:extra[2219][1],4172:'SkipToIndexInSequence,9,',6550:'ParasiteLite,'}
    assert commands[2220].startswith('Carrion; Philosophy;')
    for i,value in commands.items():assert extra[i-1][1]==value
    output=[]
    ranges=bytearray()
    cursor=0
    count=0
    for (pos,raw,n,tag),(_,_,prefix,original,_,_) in zip(slots,lines(source),strict=True):
        if -n in commands:continue
        ru=(data['Ink'][n] if n>0 else ruExtra.get(-n,original))
        if not prefix.strip() and 0<ru.find(': ')<10:
            ru=ru.replace(': ',' — ',1)
        if ru=='#N/A':raise ValueError((pos,n))
        escaped=json.dumps(ru,ensure_ascii=False)[1:-1]
        assert source[pos:pos+len(raw)]==raw and cursor<=pos
        output.extend((source[cursor:pos],escaped))
        cursor=pos+len(raw)
        ranges+=struct.pack('<ii',pos,len(raw))+string(escaped)
        count+=1
    output.append(source[cursor:])
    translated=''.join(output)
    assert json.loads(translated)['listDefs']==json.loads(source)['listDefs']
    (OUT/'test-story.json').write_text(translated,encoding='utf-8',newline='')
    result+=hashlib.sha256(source.encode()).digest()+struct.pack('<i',count)+ranges
    (OUT/'ru.gz').write_bytes(gzip.compress(result,compresslevel=9,mtime=0))
    print('Ink fragments',count,'data',len(result))
if __name__=='__main__':main()
