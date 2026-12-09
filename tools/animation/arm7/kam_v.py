"""kamraum_v.json: 7DtD-Gelenke im Godot-Kameraraum wie kamraum.json, aber mit BEID-Korrektur (linke Faust auf Stielachse) und ANSICHT (abgenommene Kipp/Gier/Vorschiebung). ROT, nur privat."""
import sys, os, json
sys.argv=['x','/dev/null']
src=open('/home/user/anim/arm7/bau7.py').read().split('anims=[]')[0]
exec(src)
from scipy.ndimage import gaussian_filter1d
CL=os.environ['CLIPS'].split(','); BE=set(os.environ.get('BEID','').split(','))
ELO=float(os.environ.get('ELO','-12')); EHI=float(os.environ.get('EHI','8')); EHIB=float(os.environ.get('EHIB','-2')); SIG=float(os.environ.get('SIG','4'))
ZMIN=float(os.environ.get('ZMIN','0.32')); AZ=float(os.environ.get('AZ','30'))
S2=np.diag([1.,1,-1,1]); VZ=np.array([float(x) for x in os.environ.get('VZ','0,0,0').split(',')])
out={}; info={}
for cn in CL:
    cl=unity.clip(Q+f'clips/{cn}.anim'); dauer=cl['stop']-cl['start']
    ts=np.arange(0,int(round(dauer*FPS))+1)/FPS+cl['start']
    WBs=[beid(bwelt(cl,t)) if cn in BE else bwelt(cl,t) for t in ts]
    G=[{n:S2@np.linalg.inv(W['CameraNode'])@W[n]@S2 for n in W} for W in WBs]
    FR=[S2@np.linalg.inv(W['CameraNode'])@faust(W,'Right')@S2 for W in WBs]
    FL=[S2@np.linalg.inv(W['CameraNode'])@faust(W,'Left')@S2 for W in WBs]
    if os.environ.get('FR_FEST','1')=='1':
        # 7DtD-Waffe sitzt fest in der Hand (RightWeapon): Faust = Hand_k * (Hand_0^-1 * Faust_0), Zylinderanpassung nur aus Bild 0 (Faust zu)
        _F0=np.linalg.inv(G[0]['RightHand'])@FR[0]; FR=[G[k]['RightHand']@_F0 for k in range(len(FR))]
    if cn in BE and float(os.environ.get('SIGL','3'))>0:
        # linke Faust relativ zur rechten glätten (Zylinderanpassung springt, wenn 7DtD-Finger nachgreifen)
        _rel=[np.linalg.inv(FR[k])@FL[k] for k in range(len(FR))]; _sg=float(os.environ.get('SIGL','3'))
        _tr=gaussian_filter1d(np.array([r[:3,3] for r in _rel]),_sg,axis=0,mode='nearest')
        _qs=np.array([Rot.from_matrix(r[:3,:3]).as_quat() for r in _rel])
        for k in range(1,len(_qs)):
            if _qs[k]@_qs[k-1]<0: _qs[k]=-_qs[k]
        _qs=gaussian_filter1d(_qs,_sg,axis=0,mode='nearest'); _qs/=np.linalg.norm(_qs,axis=1)[:,None]
        for k in range(len(FR)):
            _M=np.eye(4); _M[:3,:3]=Rot.from_quat(_qs[k]).as_matrix(); _M[:3,3]=_tr[k]; FL[k]=FR[k]@_M
    dz=gaussian_filter1d(np.array([max(0.0,ZMIN+f[2,3]) for f in FR]),SIG,mode='nearest')
    th=[];yw=[]
    for k in range(len(ts)):
        ps=[FR[k][:3,3]+[0,0,-dz[k]]]+([FL[k][:3,3]+[0,0,-dz[k]]] if cn in BE else [])
        hs=[np.degrees(np.arctan2(p[1],-p[2])) for p in ps]; r=hs[0]; lo=min(hs)
        eh=EHIB if cn in BE else EHI; t_=float(np.clip(r,ELO,eh)-r)
        _elo=ELO
        if cn in BE and cn.endswith('_Hold') and 'ELO_LRUHE' in os.environ: eh=float(os.environ.get('EHIB_RUHE','8')); _elo=float(os.environ['ELO_LRUHE'])
        if lo+t_<_elo: t_=max(t_,min(_elo-lo,eh-r))
        if os.environ.get('HS_DRUCK') and k%20==0: print(cn,k,round(r,1),round(lo,1),round(t_,1))
        th.append(t_); az=np.degrees(np.arctan2(ps[0][0],-ps[0][2])); yw.append(float(np.clip(az,-AZ,AZ)-az))
    th=gaussian_filter1d(np.array(th),SIG,mode='nearest'); yw=gaussian_filter1d(np.array(yw),SIG,mode='nearest')
    if cn.endswith(('_Unholster','_Holster')):
        # Ziehen/Wegstecken: Ansicht nur am Ruhe-Ende (Ziehen ein-, Wegstecken ausblenden), sonst 7DtD-Bahn von außerhalb des Bildes
        _n=len(ts); _u=np.arange(_n)/max(1,_n-1); _w=_u if cn.endswith('_Unholster') else 1-_u; _w=_w*_w*(3-2*_w)
        th=th*_w; yw=yw*_w; dz=dz*_w
    # Reichweite v2.1: Hand (nach Ansicht) darf höchstens RMAX von der v2.1-Schulter weg sein, sonst ganzes Rig zur Kamera ziehen (+z)
    SVZ=float(os.environ.get('SVZ','0')); SV={'Right':np.array([0.1867,-0.2492,0.1222-SVZ]),'Left':np.array([-0.1867,-0.2492,0.1222-SVZ])}; RMAX=float(os.environ.get('RMAX','0.55'))
    zz=[]
    for k in range(len(ts)):
        V=np.eye(4); V[:3,:3]=Rot.from_euler('yx',[-yw[k],th[k]],degrees=True).as_matrix(); V[:3,3]=V[:3,:3]@np.array([0,0,-dz[k]])+VZ
        need=0.0
        for S in (['Right','Left'] if cn in BE else ['Right']):
            p=(V@G[k][S+'Hand'])[:3,3]; sv=SV[S]
            for z_ in np.arange(0,0.4,0.005):
                if np.linalg.norm(p+[0,0,z_]-sv)<=RMAX: break
            need=max(need,z_)
        zz.append(need)
    zz=np.array(zz); zz=np.maximum(zz,gaussian_filter1d(zz,SIG,mode='nearest')); zz=gaussian_filter1d(np.maximum.accumulate(zz[::-1])[::-1]*0+zz,SIG/2,mode='nearest')
    print(cn,'Reichweite-Zug max',zz.max().round(3))
    frames=[]
    for k in range(len(ts)):
        V=np.eye(4); V[:3,:3]=Rot.from_euler('yx',[-yw[k],th[k]],degrees=True).as_matrix(); V[:3,3]=V[:3,:3]@np.array([0,0,-dz[k]])+VZ+[0,0,zz[k]]
        fr={}
        for n,M_ in G[k].items():
            M2=V@M_; q=Rot.from_matrix(M2[:3,:3]).as_quat()
            fr[n]=[list(np.round(M2[:3,3],6)),list(np.round(q,6))]
        for nm,F in (('FaustR',FR[k]),('FaustL',FL[k])):
            M2=V@F; fr[nm]=[list(np.round(M2[:3,3],6)),list(np.round(Rot.from_matrix(M2[:3,:3]).as_quat(),6))]
        frames.append(fr)
    out[cn]=dict(frames=frames,loop=bool(cl['loop']))
    print(cn,len(frames),'Kipp',th.min().round(1),th.max().round(1),'vor',dz.max().round(2))
json.dump(out,open(os.environ.get('AUS','/home/user/anim/arm7/kamraum_v.json'),'w'))
