# LP-20: C2PA-Manifest verlustfrei entfernen (PNG-Chunk caBX, JPEG-Segment APP11/JUMBF); IDAT/Scandaten bleiben bit-gleich -- dateien...
import sys,struct
for f in sys.argv[1:]:
    b=open(f,'rb').read(); o=None
    if b[:8]==b'\x89PNG\r\n\x1a\n':
        i=8; o=bytearray(b[:8])
        while i<len(b):
            n=struct.unpack('>I',b[i:i+4])[0]; t=b[i+4:i+8]
            if t not in (b'caBX',b'iCCP',b'cICP',b'eXIf',b'oFFs'): o+=b[i:i+12+n]
            i+=12+n
    elif b[:2]==b'\xff\xd8':
        i=2; o=bytearray(b[:2])
        while i<len(b)-4 and b[i]==0xFF:
            m=b[i+1]; L=int.from_bytes(b[i+2:i+4],'big')
            if m==0xDA: o+=b[i:]; break
            if m not in (0xEB,0xE1,0xE2): o+=b[i:i+2+L]
            i+=2+L
    if o is not None and bytes(o)!=b: open(f,'wb').write(o); print('bereinigt',f.split('/')[-1],len(b)-len(o),'B')
