"""arm7 R3: eigene v2.1-Faust: Zylinder durch v2.1-Fingergelenke (wie bau7.faust), Ausgabe Rahmen im Godot-Kameraraum + Hand von Pass 1."""
import json,sys,numpy as np
from scipy.optimize import least_squares
P=json.load(open(sys.argv[1])); out={}
for k,v in P.items():
    q={n:np.array(x) for n,x in v['pkt'].items()}
    W=q['Hand']; F=q['Middle1']-W; F/=np.linalg.norm(F)
    pts=np.array([q[f'{n}{i}'] for n in ('Index','Middle','Ring','Pinky') for i in (2,3,4)])
    ax0=q['Pinky1']-q['Index1']; ax0/=np.linalg.norm(ax0)
    def res(x):
        a=x[3:6]/np.linalg.norm(x[3:6]); d=pts-x[:3]; t=d@a
        return np.r_[np.linalg.norm(d-np.outer(t,a),axis=1)-x[6], np.linalg.norm(x[3:6])-1]
    sx=least_squares(res,np.r_[pts.mean(0)-F*0.02,ax0,0.02]).x; a=sx[3:6]/np.linalg.norm(sx[3:6])
    if a@ax0>0: a=-a
    c=sx[:3]; m=np.array([q[f'{n}1'] for n in ('Index','Middle','Ring','Pinky')]).mean(0); o=c+a*(a@(m-c))
    z=-(F-a*(a@F)); z/=np.linalg.norm(z); x=np.cross(a,z)
    R=np.c_[x,a,z]; r=abs(sx[6])
    rs=np.abs(res(sx)[:-1]); out[k]=dict(o=list(o),R=R.tolist(),hm=v['hm'],radius_mm=round(r*1000,1),rest_mm=round(float(rs.max())*1000,1))
    print(k,'Radius mm',round(r*1000,1),'Restfehler max mm',round(float(rs.max())*1000,1))
json.dump(out,open(sys.argv[2],'w'))
