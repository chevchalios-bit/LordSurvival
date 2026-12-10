# LP-20: Textur-.import auf VRAM-komprimiert + Mips, Normal-Maps als Normal (BC5/RGTC), detect_3d aus -- <ordner>
import sys,os,re
d=sys.argv[1]; n=0
for f in os.listdir(d):
    if not f.endswith(('.png.import','.jpg.import')): continue
    p=os.path.join(d,f); s=open(p).read()
    s=re.sub(r'compress/mode=\d','compress/mode=2',s); s=re.sub(r'mipmaps/generate=\w+','mipmaps/generate=true',s)
    s=re.sub(r'compress/normal_map=\d','compress/normal_map=%d'%(1 if '_normal' in f else 0),s)
    s=re.sub(r'detect_3d/compress_to=\d','detect_3d/compress_to=0',s)
    if '_orm' in f: s=re.sub(r'roughness/mode=\d','roughness/mode=0',s)
    open(p,'w').write(s); n+=1
print('gepatcht',n)
