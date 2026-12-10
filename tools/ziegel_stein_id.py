# Fugenkarte zum Ziegel-Scan (stein_id.png). Aufruf im Ordner game/assets/materials/blocks/ziegel: python3 tools/ziegel_stein_id.py stein_id.png (braucht numpy, scipy, Pillow)
import numpy as np, sys
from PIL import Image, ImageDraw
from scipy.ndimage import uniform_filter1d, gaussian_filter1d
a=np.asarray(Image.open('albedo.jpg').convert('RGB')).astype(np.float32)/255
nm=np.asarray(Image.open('normal_gl.jpg').convert('RGB').resize((2048,2048))).astype(np.float32)/255
orm=np.asarray(Image.open('orm.jpg').convert('RGB').resize((2048,2048))).astype(np.float32)/255
H,W,_=a.shape; R=19; rh=H/R
nx=nm[...,0]*2-1; nz=nm[...,2]*2-1
slope=-nx/np.maximum(nz,0.3)
mc=np.array([0.506,0.424,0.345])
d=np.sqrt(((a-mc)**2).sum(-1))
mortc=np.clip(1-(d-0.06)/0.1,0,1)
rough=orm[...,1]
res=[]
vis=Image.open('albedo.jpg').convert('RGB'); dr=ImageDraw.Draw(vis)
for k in range(R):
    y0=int(k*rh+rh*0.3); y1=int(k*rh+rh*0.7)
    sl=slope[y0:y1].mean(0)
    h=np.cumsum(sl-sl.mean())
    h=np.concatenate([h,h,h])
    hp=h-uniform_filter1d(h,160)
    hp=hp[W:2*W]
    hp=gaussian_filter1d(hp,3,mode='wrap')
    mc_=gaussian_filter1d(mortc[y0:y1].mean(0),3,mode='wrap')
    rg=gaussian_filter1d(rough[y0:y1].mean(0),3,mode='wrap')
    score=(-hp/ (np.std(hp)+1e-6))*0.5 + (mc_-mc_.mean())/(mc_.std()+1e-6)*0.8 + (rg-rg.mean())/(rg.std()+1e-6)*0.4
    # Spitzen
    cand=[x for x in range(W) if score[x]==score[np.arange(x-30,x+31)%W].max() and score[x]>1.2]
    res.append(cand)
    for c in cand: dr.line([(c,k*rh),(c,(k+1)*rh)],fill=(0,255,255),width=3)
    print(k,len(cand))
vis.resize((1024,1024)).save('/tmp/ziegel_fugen2.png')
np.save('/tmp/fugen.npy',np.array(res,dtype=object),allow_pickle=True)

# --- DP je Reihe: Fugen aus Kandidaten so wählen, dass Steinlängen plausibel sind (Binder ~0,1 m, Läufer ~0,22 m)
def seg_cost(L):
    m=L/W*2.0
    best=min(abs(m-0.105)/0.03, abs(m-0.225)/0.05)
    return best**2
final=[]
vis=Image.open('albedo.jpg').convert('RGB'); dr=ImageDraw.Draw(vis)
for k in range(R):
    y0=int(k*rh+rh*0.3); y1=int(k*rh+rh*0.7)
    sl=slope[y0:y1].mean(0); h=np.cumsum(sl-sl.mean()); h=np.concatenate([h,h,h])
    hp=(h-uniform_filter1d(h,160))[W:2*W]; hp=gaussian_filter1d(hp,3,mode='wrap')
    mc_=gaussian_filter1d(mortc[y0:y1].mean(0),3,mode='wrap'); rg=gaussian_filter1d(rough[y0:y1].mean(0),3,mode='wrap')
    score=(-hp/(np.std(hp)+1e-6))*0.5+(mc_-mc_.mean())/(mc_.std()+1e-6)*0.8+(rg-rg.mean())/(rg.std()+1e-6)*0.4
    cand=[x for x in range(W) if score[x]==score[np.arange(x-12,x+13)%W].max() and score[x]>0.2]
    best=None
    # Start an stärkstem Kandidaten (zyklisch)
    s0=max(cand,key=lambda x:score[x])
    cs=sorted(((c-s0)%W) for c in cand)  # relativ, 0 = Start
    n=len(cs); INF=1e9
    dp=[INF]*n; prev=[-1]*n; dp[0]=-score[s0]*1.0
    for i in range(1,n):
        for j in range(i):
            L=cs[i]-cs[j]
            if L<60 or L>560: continue
            v=dp[j]+seg_cost(L)-score[(cs[i]+s0)%W]
            if v<dp[i]: dp[i]=v; prev[i]=j
    # schließen: letzter -> W (Start wieder)
    bi=None;bv=INF
    for i in range(n):
        L=W-cs[i]
        if L<60 or L>560 or dp[i]>=INF: continue
        v=dp[i]+seg_cost(L)
        if v<bv: bv=v;bi=i
    path=[];i=bi
    while i!=-1: path.append((cs[i]+s0)%W); i=prev[i]
    path=sorted(path); final.append(path)
    for c in path: dr.line([(c,k*rh),(c,(k+1)*rh)],fill=(0,255,255),width=4)
vis.resize((1024,1024)).save('/tmp/ziegel_fugen3.png')
import json; json.dump([[int(c) for c in p] for p in final],open('/tmp/fugen.json','w'))

# --- Karte schreiben: 1024 x 19, R = ID je Stein, G/B = Abstand linke/rechte Fuge (Anteil von 0,5 m), A = 255
OUTW=1024
out=np.zeros((R,OUTW,4),np.uint8)
rng=np.random.default_rng(7)
for k,path in enumerate(final):
    m=len(path)
    for q in range(m):
        L=path[q]; Rr=path[(q+1)%m]+(W if q==m-1 else 0)
        idv=int(rng.integers(0,256))
        for ox in range(OUTW):
            px=(ox+0.5)*W/OUTW
            for p in (px,px+W):
                if L<=p<Rr:
                    out[k,ox]=(idv,min(255,round((p-L)/W*2.0/0.5*255)),min(255,round((Rr-p)/W*2.0/0.5*255)),255)
Image.fromarray(out,'RGBA').save(sys.argv[1] if len(sys.argv)>1 else '/tmp/stein_id.png')
