"""7DtD-Ego-Arme 1:1 (ROT, nur privat): FP_ARM_M auf baseRigFP-Clips (Weltdrehung+Position je Knochen), Kamera = CameraNode."""
import sys, json, struct, numpy as np
import os as _os; _HIER = _os.path.dirname(_os.path.abspath(__file__)); _TOOLS = _os.path.dirname(_HIER)
# Windows/PC 12.12.: Pfade relativ zum Repo, 7DtD-Auszug aus LS_7DTD_EGO (Standard I:\LordSurvival\_quellen\7dtd_ego, ROT, nur privat)
Q = _os.path.join(_os.environ.get('LS_7DTD_EGO', r'I:\LordSurvival\_quellen\7dtd_ego'), '')
sys.path.insert(0, _os.path.join(_TOOLS, 'sieben')); sys.path.insert(0, _HIER)
import unity, glbio
from scipy.spatial.transform import Rotation as Rot
SK=json.load(open(_os.path.join(_HIER, 'arm7_skel.json'))); BONES=SK['bones']; ASK=SK['skel']
B=unity.skelett(Q+'rig/baseRigFP.prefab')
FPS=60
def M(p,q):
    m=np.eye(4); m[:3,:3]=Rot.from_quat(q).as_matrix(); m[:3,3]=p; return m
# Zuordnung A <- B
MAP={}
for s in ('Left','Right'):
    for n in ('Shoulder','Arm','ForeArm','ForeArmRoll1','ForeArmRoll2','ForeArmRoll3','ForeArmRoll4','Hand'):
        MAP[s+n]=s+n
    for f in ('Index','Middle','Ring','Pinky'):
        for a,b in ((1,0),(2,1),(4,2),(5,3),(6,4)): MAP[f'{s}Hand{f}{a}']=f'{s}Hand{f}{b}'
    for i in range(1,5): MAP[f'{s}HandThumb{i}']=f'{s}HandThumb{i}'
MAP['Origin']='Origin'; MAP['CameraNode']='CameraNode'
def bwelt(cl,t):
    W={}
    def f(n):
        if n in W: return W[n]
        k=B[n]; kv=cl['kurven'].get(k['pfad'],{}) if k['eltern'] else {}
        p=unity._herm(kv['pos'],t,None) if 'pos' in kv else k['pos']
        q=unity._herm(kv['rot'],t,None) if 'rot' in kv else k['rot']
        q=q/np.linalg.norm(q)
        L=M(p,q); W[n]=L if k['eltern'] is None else f(k['eltern'])@L
        return W[n]
    for n in B: f(n)
    return W
S=np.diag([-1.,1,1,1]); T=np.diag([-1.,1,-1,1])
def apose(WB):
    WA={}
    def f(n):
        if n in WA: return WA[n]
        if n in MAP: WA[n]=WB[MAP[n]].copy()
        else:
            k=ASK[n]; WA[n]=(np.eye(4) if k['eltern'] is None else f(k['eltern']))@M(np.array(k['pos']),np.array(k['rot']))
        return WA[n]
    for n in BONES: f(n)
    for n in ASK: f(n)
    return WA
def conv(W,cam): return T@S@np.linalg.inv(cam)@W@S
CLIPS=sys.argv[2:]; AUS=sys.argv[1]
# Knotenliste: Wurzel 'Arme7', dann Knochen (Eltern vor Kindern), Waffe7 unter RightHand
names=[n for n in ASK]  # alle A-Knochen (inkl. Gunjoint/Propjoint/CameraNode)
order=[]
def add(n):
    if n in order: return
    if ASK[n]['eltern'] and ASK[n]['eltern'] in ASK: add(ASK[n]['eltern'])
    order.append(n)
for n in names: add(n)
order+= ['Waffe7R','Waffe7L','RightWeapon7','LeftWeapon7']
ELT={n:ASK[n]['eltern'] for n in ASK}; ELT['Waffe7R']='RightHand'; ELT['Waffe7L']='LeftHand'; ELT['RightWeapon7']='RightHand'; ELT['LeftWeapon7']='LeftHand'

from scipy.optimize import least_squares
def faust(WB,S):
    """Stielrahmen aus der 7DtD-Faust (Zylinder durch Fingergelenke): y = Stiel (Daumen-/Zeigefingerseite), -z = Fingerrichtung, Ursprung Faustmitte."""
    p=lambda n: WB[S+n][:3,3]
    W=p('Hand'); F=p('HandMiddle1')-W; F/=np.linalg.norm(F)
    pts=np.array([p(f'Hand{n}{k}') for n in ('Index','Middle','Ring','Pinky') for k in (2,3,4)])
    ax0=p('HandPinky1')-p('HandIndex1'); ax0/=np.linalg.norm(ax0)
    def res(x):
        a=x[3:6]/np.linalg.norm(x[3:6]); v=pts-x[:3]; t=v@a
        return np.r_[np.linalg.norm(v-np.outer(t,a),axis=1)-x[6], np.linalg.norm(x[3:6])-1]
    sx=least_squares(res,np.r_[pts.mean(0)-F*0.02,ax0,0.02]).x; a=sx[3:6]/np.linalg.norm(sx[3:6])
    if a@ax0>0: a=-a
    c=sx[:3]; m=np.array([p(f'Hand{n}1') for n in ('Index','Middle','Ring','Pinky')]).mean(0)
    o=c+a*(a@(m-c))
    z=-(F-a*(a@F)); z/=np.linalg.norm(z); x=np.cross(a,z)
    R=np.eye(4); R[:3,0]=x; R[:3,1]=a; R[:3,2]=z; R[:3,3]=o
    return R

BEID=set(__import__('os').environ.get('BEID','').split(','))
def _rotmin(u,v):
    u=u/np.linalg.norm(u); v=v/np.linalg.norm(v); c=np.cross(u,v); s_=np.linalg.norm(c); d=u@v
    if s_<1e-9: return np.eye(3)
    return Rot.from_rotvec(c/s_*np.arctan2(s_,d)).as_matrix()
def unterbaum(n):
    out=[n]
    for m,k in B.items():
        if k['eltern']==n: out+=unterbaum(m)
    return out
LH_BAUM=None
def beid(WB):
    """Linke Faust auf die Stielachse der rechten ziehen (Fingerpose bleibt), Arm per 2-Knochen-IK nachführen."""
    global LH_BAUM
    if LH_BAUM is None: LH_BAUM=unterbaum('LeftHand')
    R=faust(WB,'Right'); L=faust(WB,'Left'); a=R[:3,1]; c=R[:3,3]
    b=L[:3,1]; sg=1 if a@b>=0 else -1
    Q=_rotmin(b, sg*a)
    o=L[:3,3]; o2=c+a*(a@(o-c))   # Faustmitte auf die Achse
    D=np.eye(4); D[:3,:3]=Q; D[:3,3]=o2-Q@o
    for n in LH_BAUM: WB[n]=D@WB[n]
    # IK: Schulter (LeftArm) fest, Hand-Ziel = neue LeftHand-Position
    S_=WB['LeftArm'][:3,3]; E=WB['LeftForeArm'][:3,3]; H=WB['LeftHand'][:3,3]; Hold=np.linalg.inv(D)@np.r_[H,1]; Hold=Hold[:3]
    la=np.linalg.norm(E-S_); lb=np.linalg.norm(Hold-E)
    t=H-S_; dl=min(np.linalg.norm(t),la+lb-1e-4); tn=t/np.linalg.norm(t)
    pol=E-S_; pol-=tn*(tn@pol); pol/=np.linalg.norm(pol)
    x=(la*la-lb*lb+dl*dl)/(2*dl); y=np.sqrt(max(la*la-x*x,0)); E2=S_+tn*x+pol*y
    Qa=_rotmin(E-S_,E2-S_); Qb=_rotmin(Hold-E,H-E2)
    for n in ('LeftArm','LeftArmRoll'):
        if n in WB: WB[n][:3,:3]=Qa@WB[n][:3,:3]
    for n in ('LeftForeArm','LeftForeArmRoll','LeftForeArmRoll1','LeftForeArmRoll2','LeftForeArmRoll3','LeftForeArmRoll4'):
        if n in WB:
            p=WB[n][:3,3]; f=np.clip(((p-E)@(Hold-E))/(lb*lb),0,1)
            WB[n][:3,:3]=Qb@Qa@WB[n][:3,:3] if False else Qb@WB[n][:3,:3]
            WB[n][:3,3]=E2+(H-E2)*f
    return WB
def lokale(WB):
    WA=apose(WB); cam=WB['CameraNode']
    G={n:conv(WA[n],cam) for n in ASK}
    G['Waffe7R']=conv(faust(WB,'Right'),cam); G['Waffe7L']=conv(faust(WB,'Left'),cam); G['RightWeapon7']=conv(WB['RightWeapon'],cam); G['LeftWeapon7']=conv(WB['LeftWeapon'],cam)
    L={}
    for n in order:
        e=ELT[n]; L[n]=G[n] if (e is None or e not in G) else np.linalg.inv(G[e])@G[n]
    return L,G
import os
ANSICHT=os.environ.get('ANSICHT')=='1'; ELO=float(os.environ.get('ELO','-12')); EHI=float(os.environ.get('EHI','8')); SIG=float(os.environ.get('SIG','6')); EHIB=float(os.environ.get('EHIB','-2'))
VERS=np.array([float(x) for x in os.environ.get('VERS','0,0,0').split(',')])
anims=[]
for cn in CLIPS:
    cl=unity.clip(Q+f'clips/{cn}.anim'); dauer=cl['stop']-cl['start']
    ts=np.arange(0,int(round(dauer*FPS))+1)/FPS+cl['start']
    LG=[lokale(beid(bwelt(cl,t)) if cn in BEID else bwelt(cl,t)) for t in ts]
    fr=[l for l,g in LG]
    if ANSICHT:
        ZMIN=float(os.environ.get('ZMIN','0.32')); AZ=float(os.environ.get('AZ','30'))
        from scipy.ndimage import gaussian_filter1d
        dz=[];th=[];yw=[];el=[]
        for l,g in LG:
            p=g['Waffe7R'][:3,3].copy(); d_=max(0.0,ZMIN-(-p[2])); dz.append(d_)
        dz=gaussian_filter1d(np.array(dz),SIG,mode='nearest')
        for k,(l,g) in enumerate(LG):
            ps=[g['Waffe7R'][:3,3]+[0,0,-dz[k]]]+([g['Waffe7L'][:3,3]+[0,0,-dz[k]]] if cn in BEID else [])
            hs=[np.degrees(np.arctan2(p[1],-p[2])) for p in ps]; r=hs[0]; lo=min(hs); el.append(r)
            eh=EHIB if cn in BEID else EHI
            t_=float(np.clip(r,ELO,eh)-r)
            if lo+t_<ELO: t_=max(t_,min(ELO-lo,eh-r))
            th.append(t_)
            az=np.degrees(np.arctan2(ps[0][0],-ps[0][2])); yw.append(float(np.clip(az,-AZ,AZ)-az))
        el=np.array(el); th=gaussian_filter1d(np.array(th),SIG,mode='nearest'); yw=gaussian_filter1d(np.array(yw),SIG,mode='nearest')
        print(cn,'rechte Hand nachher',(el+th).min().round(1),(el+th).max().round(1),'vor',dz.max().round(2),'Gier',yw.min().round(1),yw.max().round(1))
        wurz=[n for n in order if ELT[n] is None or ELT[n] not in ASK]
        for k,(l,g) in enumerate(LG):
            V=np.eye(4); V[:3,:3]=Rot.from_euler('yx',[-yw[k],th[k]],degrees=True).as_matrix(); V[:3,3]=V[:3,:3]@np.array([0,0,-dz[k]])+VERS
            for n in wurz: l[n]=V@l[n]
    anims.append((cn,ts-ts[0],fr))
    print(cn,len(ts),'Bilder', 'Dauer',round(dauer,3))
if os.environ.get('BIND'):
    bw_={n:np.linalg.inv(S@np.array(m)@S) for n,m in zip(SK['bones'],SK['bindposes'])}
    Lb={}
    for n in order:
        e=ELT[n]; Gn=bw_.get(n,np.eye(4)); Ge=bw_.get(e,np.eye(4)) if e else np.eye(4)
        Lb[n]=Gn if (e is None or e not in ASK) else np.linalg.inv(Ge)@Gn
    anims.append(('FP_Club_Bind',np.array([0,1/60]),[Lb,Lb]))
rest=anims[0][2][0]
# ---- glb schreiben
j0,acc=glbio.lies(Q+'arme/FP_ARM_M.glb')
P=acc(0).astype(np.float32);N=acc(1).astype(np.float32);UV=acc(2).astype(np.float32)
J=acc(3).astype(np.uint16);W=acc(4).astype(np.float32);I=acc(5).astype(np.uint32)
W=W/W.sum(1,keepdims=True)
bin_=bytearray(); bvs=[]; accs=[]
def put(arr,typ,ct,target=None,mm=False):
    global bin_
    while len(bin_)%4: bin_+=b'\0'
    b=arr.tobytes(); bv={'buffer':0,'byteOffset':len(bin_),'byteLength':len(b)}
    if target: bv['target']=target
    bvs.append(bv); bin_+=b
    a={'bufferView':len(bvs)-1,'componentType':ct,'count':int(arr.shape[0]),'type':typ}
    if mm: a['min']=arr.min(0).tolist() if arr.ndim>1 else [float(arr.min())]; a['max']=arr.max(0).tolist() if arr.ndim>1 else [float(arr.max())]
    accs.append(a); return len(accs)-1
HAUT=os.environ.get('HAUT')
if HAUT:
    hz=np.load(HAUT); P=hz['P'];N=hz['N'];UV=hz['UV'];J=hz['J'];W=hz['W'];I=hz['I']
aP=put(P,'VEC3',5126,34962,True); aN=put(N,'VEC3',5126,34962); aUV=put(UV,'VEC2',5126,34962)
aJ=put(J,'VEC4',5123,34962); aW=put(W,'VEC4',5126,34962); aI=put(I,'SCALAR',5125,34963)
bp=[S@np.array(m)@S for m in SK['bindposes']]
aIBM=put(np.array([m.T.reshape(-1) for m in bp],np.float32),'MAT4',5126)
nodes=[{'name':'Arme7','children':[]}]; idx={}
for n in order: idx[n]=len(nodes); nodes.append({'name':n})
for n in order:
    e=ELT[n]; par= idx[e] if (e in idx) else 0
    nodes[par].setdefault('children',[]).append(idx[n])
    m=rest[n]; q=Rot.from_matrix(m[:3,:3]).as_quat()
    nodes[idx[n]]['translation']=m[:3,3].tolist(); nodes[idx[n]]['rotation']=q.tolist()
mesh_node=len(nodes); nodes.append({'name':'FP_ARM_M_rot','mesh':0,'skin':0}); nodes[0]['children'].append(mesh_node)
gl={'asset':{'version':'2.0','generator':'bau7_paket.py (7DtD 1:1, ROT: Vanilla 7 Days to Die, nur privat)'},'scene':0,'scenes':[{'nodes':[0]}],'nodes':nodes,
    'meshes':[{'name':'FP_ARM_M','primitives':[{'attributes':{'POSITION':aP,'NORMAL':aN,'TEXCOORD_0':aUV,'JOINTS_0':aJ,'WEIGHTS_0':aW},'indices':aI,'material':0}]}],
    'materials':[{'name':'haut7','pbrMetallicRoughness':{'baseColorFactor':[0.72,0.55,0.45,1],'metallicFactor':0,'roughnessFactor':0.6}}] if not HAUT else [dict(json.loads(str(hz['mat'])),alphaMode='OPAQUE')],
    'skins':[{'joints':[idx[b] for b in BONES],'inverseBindMatrices':aIBM,'skeleton':idx['Origin']}],'animations':[]}
for cn,ts,fr in anims:
    at=put(ts.astype(np.float32),'SCALAR',5126,mm=True)
    ch=[];sm=[]
    for n in order:
        tr=np.array([f[n][:3,3] for f in fr],np.float32)
        qs=Rot.from_matrix(np.array([f[n][:3,:3] for f in fr])).as_quat()
        for k in range(1,len(qs)):
            if np.dot(qs[k],qs[k-1])<0: qs[k]*=-1
        sm.append({'input':at,'output':put(tr,'VEC3',5126),'interpolation':'LINEAR'}); ch.append({'sampler':len(sm)-1,'target':{'node':idx[n],'path':'translation'}})
        sm.append({'input':at,'output':put(qs.astype(np.float32),'VEC4',5126),'interpolation':'LINEAR'}); ch.append({'sampler':len(sm)-1,'target':{'node':idx[n],'path':'rotation'}})
    gl['animations'].append({'name':cn,'channels':ch,'samplers':sm})
if HAUT:
    mimes=json.loads(str(hz['mimes'])); gl['images']=[]
    for i_,mt in enumerate(mimes):
        while len(bin_)%4: bin_+=b'\0'
        b=hz[f'img{i_}'].tobytes(); bvs.append({'buffer':0,'byteOffset':len(bin_),'byteLength':len(b)}); bin_+=b
        gl['images'].append({'bufferView':len(bvs)-1,'mimeType':mt})
    gl['textures']=json.loads(str(hz['texdefs'])); sm_=json.loads(str(hz['samplers']))
    if sm_: gl['samplers']=sm_
    gl['meshes'][0]['name']='arme_v21_auf_7dtd'; nodes[mesh_node]['name']='Arme_v21'
gl['accessors']=accs; gl['bufferViews']=bvs
while len(bin_)%4: bin_+=b'\0'
gl['buffers']=[{'byteLength':len(bin_)}]
js=json.dumps(gl).encode();
while len(js)%4: js+=b' '
out=struct.pack('<III',0x46546C67,2,12+8+len(js)+8+len(bin_))+struct.pack('<II',len(js),0x4E4F534A)+js+struct.pack('<II',len(bin_),0x004E4942)+bytes(bin_)
open(AUS,'wb').write(out); print('->',AUS,len(out))
# Kontrolle: Rechte Hand / Waffe im Godot-Kameraraum Bild 0 jedes Clips
for cn,ts,fr in anims:
    pass
