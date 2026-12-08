"""Liest ein Waffen-Kit aus Lords 7DtD-Mods (Teile als OBJ, parts.json, refs.json, Izayo-Clips) und
rechnet alles in den Godot-Raum um: Meter, Y oben, Lauf nach -Z, rechts = +X.
Unity-Handle-Raum (ux,uy,uz) -> OBJ (-ux,uy,uz) -> Godot (ux,uy,-uz)."""
import json, math, numpy as np

def obj_lesen(pfad):
    V=[];VT=[];VN=[];F=[]
    for z in open(pfad):
        if z.startswith('v '): V.append([float(a) for a in z.split()[1:4]])
        elif z.startswith('vt '): VT.append([float(a) for a in z.split()[1:3]])
        elif z.startswith('vn '): VN.append([float(a) for a in z.split()[1:4]])
        elif z.startswith('f '):
            F.append([[int(b)-1 if b else -1 for b in (a.split('/')+['',''])[:3]] for a in z.split()[1:4]])
    V=np.array(V);VT=np.array(VT) if VT else np.zeros((1,2));VN=np.array(VN)
    F=np.array(F)  # (n,3,3) idx v/vt/vn
    pos=V[F[:,:,0]].reshape(-1,3); uv=VT[F[:,:,1]].reshape(-1,2); nrm=VN[F[:,:,2]].reshape(-1,3)
    return pos,nrm,uv

def obj_zu_godot(p):  # OBJ (-ux,uy,uz) -> Godot (ux,uy,-uz) = (-ox, oy, -oz)
    p=np.array(p,dtype=float); return p*np.array([-1,1,-1])

def unity_zu_godot(p):
    p=np.array(p,dtype=float); return p*np.array([1,1,-1])

def quat_unity_zu_godot(q):  # (x,y,z,w) linkshaendig -> rechtshaendig (z gespiegelt)
    x,y,z,w=q; return np.array([-x,-y,z,w])

def entdoppeln(pos,nrm,uv):
    k=np.round(np.hstack([pos,nrm,uv]),6)
    _,idx,inv=np.unique(k,axis=0,return_index=True,return_inverse=True)
    return pos[idx],nrm[idx],uv[idx],inv.reshape(-1).astype(np.uint32)

def mat4(m): return np.array(m,dtype=float).reshape(4,4)
def trs(p,q,s):
    x,y,z,w=q
    R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    M=np.eye(4); M[:3,:3]=R*np.array(s if hasattr(s,'__len__') else [s]*3); M[:3,3]=p; return M
def quat_aus_matrix(R):
    R=R/np.cbrt(np.linalg.det(R))
    w=math.sqrt(max(0,1+R[0,0]+R[1,1]+R[2,2]))/2
    x=math.copysign(math.sqrt(max(0,1+R[0,0]-R[1,1]-R[2,2]))/2,R[2,1]-R[1,2])
    y=math.copysign(math.sqrt(max(0,1-R[0,0]+R[1,1]-R[2,2]))/2,R[0,2]-R[2,0])
    z=math.copysign(math.sqrt(max(0,1-R[0,0]-R[1,1]+R[2,2]))/2,R[1,0]-R[0,1])
    return np.array([x,y,z,w])
