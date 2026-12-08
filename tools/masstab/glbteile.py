"""Hüllquader je Netzteil eines GLB (Maßstab-Wächter, Baugruppenregel). Aufruf: echo datei.glb | python3 tools/masstab/glbteile.py"""
import sys,json,struct
sys.argv=['x']; exec(open('tools/masstab/glbbox.py').read().split('for p in [a')[0])
def parts(p):
    d=open(p,'rb').read(); l=struct.unpack('<I',d[12:16])[0]; g=json.loads(d[20:20+l])
    out={}
    def walk(i,M):
        n=g['nodes'][i]; W=mul(M,mat(n))
        if 'mesh' in n:
            lo=[1e9]*3;hi=[-1e9]*3
            for pr in g['meshes'][n['mesh']]['primitives']:
                a=g['accessors'][pr['attributes']['POSITION']]
                for cx in (a['min'][0],a['max'][0]):
                  for cy in (a['min'][1],a['max'][1]):
                    for cz in (a['min'][2],a['max'][2]):
                      v=[sum(W[r][k]*[cx,cy,cz,1][k] for k in range(4)) for r in range(3)]
                      for k in range(3): lo[k]=min(lo[k],v[k]); hi[k]=max(hi[k],v[k])
            out[n.get('name')]=(lo,hi)
        for c in n.get('children',[]): walk(c,W)
    I=[[1,0,0,0],[0,1,0,0],[0,0,1,0],[0,0,0,1]]
    for i in g.get('scenes',[{}])[0].get('nodes',[]): walk(i,I)
    return out
import sys as S
for f in S.stdin.read().split():
    print('==',f)
    for k,(lo,hi) in parts(f).items():
        if any(s in k for s in ['Visier_','Vordergriff_','Lampe','Laser']): continue
        print(f"  {k:24s} y {lo[1]:.3f}..{hi[1]:.3f}  z {lo[2]:.3f}..{hi[2]:.3f}  L {hi[2]-lo[2]:.3f} H {hi[1]-lo[1]:.3f}")
