# LP-20: Chunk-/Markerliste je Bild (PNG-Chunks, JPEG-Marker bis SOS) -- dateien...
import sys,struct
def png(b):
    i=8; r=[]
    while i<len(b):
        n=struct.unpack('>I',b[i:i+4])[0]; t=b[i+4:i+8].decode('latin1'); r.append(t); i+=12+n
    return r
def jpg(b):
    i=2; r=[]
    while i<len(b)-4 and b[i]==0xFF:
        m=b[i+1]; L=int.from_bytes(b[i+2:i+4],'big'); r.append('%02X'%m)
        if m==0xDA: break
        i+=2+L
    return r
for f in sys.argv[1:]:
    b=open(f,'rb').read(); r=png(b) if b[:4]==b'\x89PNG' else jpg(b)
    from collections import Counter
    print(f.split('/')[-1], ' '.join(f'{k}×{v}' if v>1 else k for k,v in Counter(r).items()))
