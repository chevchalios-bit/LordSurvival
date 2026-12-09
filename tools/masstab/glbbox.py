"""Hüllquader von GLB-Dateien in Metern (Maßstab-Wächter, docs/MASSSTAB.md).
Aufruf: python3 glbbox.py [--grund] datei.glb ...  (--grund blendet Waffen-Anbauteile aus)"""
import sys,json,struct,re
GRUND='--grund' in sys.argv
EX=r'(?i)schalld|kompens|bremse|lampe|optik|visier_(?!kimme|korn)|verlaeng|bajonett|griff_vorn|zweibein|schiene|hand_|laser|trommel|_lang'
def mat(n):
    if 'matrix' in n: m=n['matrix']; return [[m[c*4+r] for c in range(4)] for r in range(4)]
    t=n.get('translation',[0,0,0]); r=n.get('rotation',[0,0,0,1]); s=n.get('scale',[1,1,1])
    x,y,z,w=r
    R=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
    return [[R[i][0]*s[0],R[i][1]*s[1],R[i][2]*s[2],t[i]] for i in range(3)]+[[0,0,0,1]]
def mul(a,b): return [[sum(a[i][k]*b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]
def bbox(p):
    d=open(p,'rb').read(); l=struct.unpack('<I',d[12:16])[0]; g=json.loads(d[20:20+l])
    lo=[1e9]*3; hi=[-1e9]*3
    sc=g.get('scenes',[{}])[g.get('scene',0)].get('nodes',range(len(g['nodes'])))
    def walk(i,M):
        n=g['nodes'][i]
        if GRUND and re.search(EX,n.get('name','')): return
        W=mul(M,mat(n))
        if 'mesh' in n:
            for pr in g['meshes'][n['mesh']]['primitives']:
                a=g['accessors'][pr['attributes']['POSITION']]
                mn,mx=a['min'],a['max']
                for cx in (mn[0],mx[0]):
                    for cy in (mn[1],mx[1]):
                        for cz in (mn[2],mx[2]):
                            v=[sum(W[r][k]*[cx,cy,cz,1][k] for k in range(4)) for r in range(3)]
                            for k in range(3): lo[k]=min(lo[k],v[k]); hi[k]=max(hi[k],v[k])
        for c in n.get('children',[]): walk(c,W)
    I=[[1,0,0,0],[0,1,0,0],[0,0,1,0],[0,0,0,1]]
    for i in sc: walk(i,I)
    return [hi[k]-lo[k] for k in range(3)], lo
for p in [a for a in sys.argv[1:] if not a.startswith('--')]:
    try:
        s,lo=bbox(p); print(f"{p}\tB {s[0]:.2f}\tH {s[1]:.2f}\tT {s[2]:.2f}\tyMin {lo[1]:.3f}")
    except Exception as e: print(p,'FEHLER',e)
