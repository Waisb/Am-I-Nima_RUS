"""Read the supported Unity build. Only used when rebuilding the translation."""
from pathlib import Path
import struct,hashlib,sys,json
from story import maplines
import lz4.block

ROOT=Path(__file__).resolve().parents[1]
DATA=ROOT.parent/'Am I Nima'/'Am I Nima_Data'
OUT=ROOT/'work'
TABLE=Path('StreamingAssets/aa/StandaloneWindows64/localization-string-tables-english(en)_assets_all.bundle')
def blocks(path):
    with path.open('rb') as f:
        header=f.read(64)
        assert header[:8]==b'UnityFS\0' and header[18:28]==b'2022.3.4f1'
        c,u,flags=struct.unpack_from('>III',header,37)
        assert flags==0x243
        h=lz4.block.decompress(f.read(c),u)
        f.seek((64+c+15)&~15)
        for i in range(struct.unpack_from('>I',h,16)[0]):
            u,c,t=struct.unpack_from('>IIH',h,20+10*i)
            block=f.read(c)
            yield (lz4.block.decompress(block,u) if t&63 else block)
def story(data):
    marker=b'AmINimaAlvin'
    carry=b''
    stream=blocks(data/'data.unity3d')
    for block in stream:
        raw=carry+block
        pos=raw.find(b'{"inkVersion":')
        if pos>=16 and raw[pos-16:pos-4]==marker:
            size=struct.unpack_from('<I',raw,pos-4)[0]
            text=bytearray(raw[pos:])
            while len(text)<size:text.extend(next(stream))
            value=text[:size].decode()
            assert json.loads(value)['inkVersion']==21 and size==1994897
            return value
        carry=block[-50:]
    raise ValueError('Ink story not found')
def table(data):
    b=b''.join(blocks(data/TABLE))
    for tab,total in [('Ink',1954),('Keywords',383),('UI',79)]:
        key=(tab+'_en').encode()
        i=b.index(struct.pack('<i',len(key))+key)+4+((len(key)+3)&~3)+24
        n=struct.unpack_from('<i',b,i)[0]
        assert n==total
        i+=4
        rows=[]
        for _ in range(n):
            key_id,l=struct.unpack_from('<qi',b,i)
            v=b[i+12:i+12+l].decode()
            i+=12+((l+3)&~3)
            assert not struct.unpack_from('<i',b,i)[0]
            i+=4
            rows.append([key_id,v])
        yield tab,rows
if __name__=='__main__':
    data=Path(sys.argv[1])/'Am I Nima_Data' if len(sys.argv)>1 else DATA
    OUT.mkdir(exist_ok=True)
    s=story(data)
    for tab,rows in table(data):
        (OUT/(tab+'.en.json')).write_text(json.dumps(rows,ensure_ascii=False),encoding='utf-8')
        (OUT/(tab+'.en.txt')).write_text('\n'.join(str(i)+' '+v.replace('\n','\\n') for i,(_,v) in enumerate(rows,1)),encoding='utf-8')
        if tab=='Ink':
            slots,extra=maplines(s,rows)
            (OUT/'Story.en.txt').write_text('\n'.join(str(i)+' '+(lead+': ' if lead else '')+txt.replace('\n','\\n') for i,txt,lead,k in extra),encoding='utf-8')
    (OUT/'story.json').write_text(s,encoding='utf-8',newline='')
    print('Ink',len(slots),'fragments,',len(extra),'additional ids')
