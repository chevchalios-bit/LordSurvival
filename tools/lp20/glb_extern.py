# LP-20: eingebettete Bilder aus glb auslagern (jpg/png neben der glb), Größe begrenzen, glb ohne Bilddaten neu packen.
# Aufruf: python3 glb_extern.py <ordner> [--gross 1.5]  -> Albedo immer ≤2048; Normal/ORM: groß (max. Kante >= 1,5 m) 2048 px, sonst 1024 px
import sys,os,io,json,struct,hashlib
from PIL import Image
d=sys.argv[1]; GR=float(sys.argv[sys.argv.index('--gross')+1]) if '--gross' in sys.argv else 1.5
rep=[]
for fn in sorted(os.listdir(d)):
    if not fn.endswith('.glb'): continue
    k=fn[:-4]; p=os.path.join(d,fn); b=open(p,'rb').read()
    n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); bin_=b[20+n+8:20+n+8+struct.unpack('<I',b[20+n:24+n])[0]]
    if not j.get('images') or all('uri' in i for i in j['images']): rep.append((k,'keine eingebetteten Bilder')); continue
    # EXT_texture_webp (Deko): Quelle steckt in der Erweiterung -> normale source, Erweiterung entfernen (Bilder werden png/jpg)
    for t in j.get('textures',[]):
        ex=t.get('extensions',{}).pop('EXT_texture_webp',None)
        if ex is not None and 'source' not in t: t['source']=ex['source']
        if 'extensions' in t and not t['extensions']: del t['extensions']
    for key in ('extensionsUsed','extensionsRequired'):
        if key in j:
            j[key]=[e for e in j[key] if e!='EXT_texture_webp']
            if not j[key]: del j[key]
    # Größe aus POSITION-Akzessoren
    mx=[-1e9]*3; mn=[1e9]*3
    for m in j['meshes']:
        for pr in m['primitives']:
            a=j['accessors'][pr['attributes']['POSITION']]
            if 'max' in a: mx=[max(x,y) for x,y in zip(mx,a['max'])]; mn=[min(x,y) for x,y in zip(mn,a['min'])]
    gross=max(x-y for x,y in zip(mx,mn))>=GR; lim=2048 if gross else 1024
    # Rolle je Bild
    rolle={}
    def tex2img(t): return j['textures'][t['index']]['source']
    for m in j.get('materials',[]):
        pm=m.get('pbrMetallicRoughness',{})
        if 'baseColorTexture' in pm: rolle.setdefault(tex2img(pm['baseColorTexture']),'albedo')
        if 'metallicRoughnessTexture' in pm: rolle.setdefault(tex2img(pm['metallicRoughnessTexture']),'orm')
        if 'occlusionTexture' in m: rolle.setdefault(tex2img(m['occlusionTexture']),'orm')
        if 'normalTexture' in m: rolle[tex2img(m['normalTexture'])]='normal'
        if 'emissiveTexture' in m: rolle.setdefault(tex2img(m['emissiveTexture']),'emission')
    weg=set(); namen={}
    for i,im in enumerate(j['images']):
        if 'bufferView' not in im: continue
        bv=j['bufferViews'][im['bufferView']]; o=bv.get('byteOffset',0); data=bin_[o:o+bv['byteLength']]
        img=Image.open(io.BytesIO(data)); fmt=img.format; img.load()
        r=rolle.get(i,'bild'); w,h=img.size; s=min(1,(2048 if r=='albedo' else lim)/max(w,h))  # Bild-QS 10.12.: Albedo immer bis 2048 (Ornamente/Nähte)
        hatalpha=img.mode in ('RGBA','LA') or (img.mode=='P' and 'transparency' in img.info)
        if hatalpha:
            img=img.convert('RGBA'); A=img.getchannel('A')
            if A.getextrema()==(255,255): hatalpha=False
        img=img.convert('RGBA' if hatalpha else 'RGB')
        if s<1: img=img.resize((max(1,round(w*s)),max(1,round(h*s))),Image.LANCZOS)
        ext='png' if (hatalpha or r=='normal' or fmt=='PNG') else 'jpg'
        name=f'{k}_{r}' + ('' if list(rolle.values()).count(r)<=1 and r!='bild' else f'_{i}') + '.'+ext
        if name in namen.values(): name=f'{k}_{r}_{i}.{ext}'
        namen[i]=name; out=os.path.join(d,name)
        if ext=='jpg': img.save(out,'JPEG',quality=92,subsampling=0)   # ohne EXIF/ICC
        else: img.info.pop('icc_profile',None); img.save(out,'PNG',optimize=True)  # ohne iCCP; PIL schreibt keine cICP/eXIf/oFFs
        weg.add(im['bufferView']); j['images'][i]={'uri':name,'name':im.get('name',name)}
        rep.append((k,f'{name} {w}x{h}->{img.size[0]}x{img.size[1]} {r}'))
    # Puffer ohne Bild-bufferViews neu packen
    neu=bytearray(); idx={}; bvs=[]
    for bi,bv in enumerate(j['bufferViews']):
        if bi in weg: continue
        o=bv.get('byteOffset',0); data=bin_[o:o+bv['byteLength']]
        while len(neu)%4: neu+=b'\0'
        nb=dict(bv); nb['byteOffset']=len(neu); neu+=data; idx[bi]=len(bvs); bvs.append(nb)
    while len(neu)%4: neu+=b'\0'
    j['bufferViews']=bvs; j['buffers'][0]['byteLength']=len(neu)
    for a in j.get('accessors',[]):
        if 'bufferView' in a: a['bufferView']=idx[a['bufferView']]
        if 'sparse' in a:
            a['sparse']['indices']['bufferView']=idx[a['sparse']['indices']['bufferView']]; a['sparse']['values']['bufferView']=idx[a['sparse']['values']['bufferView']]
    s=json.dumps(j,separators=(',',':'),ensure_ascii=False).encode(); s+=b' '*((4-len(s)%4)%4)
    out=b'glTF'+struct.pack('<II',2,12+8+len(s)+8+len(neu))+struct.pack('<I',len(s))+b'JSON'+s+struct.pack('<I',len(neu))+b'BIN\0'+bytes(neu)
    open(p,'wb').write(out); rep.append((k,f'glb {len(b)//1024} KB -> {len(out)//1024} KB, {"groß 2048" if gross else "klein 1024"}'))
# Nachfilter (Code-QS 10.12.): Metadaten-Chunks/-Marker sicher entfernen (caBX/APP11 C2PA, iCCP/APP2, eXIf/APP1, cICP, oFFs), Pixeldaten bit-gleich
import subprocess,glob as _g
subprocess.run([sys.executable,os.path.join(os.path.dirname(os.path.abspath(__file__)),'c2pa_weg.py')]+_g.glob(os.path.join(d,'*.png'))+_g.glob(os.path.join(d,'*.jpg')))
for r in rep: print(*r)
