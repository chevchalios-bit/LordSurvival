import sys; sys.path.insert(0,'/home/user/anim/7dtd')
import numpy as np, unity
from scipy.spatial.transform import Rotation as R
def welt(sk):
    W={}
    def f(n):
        if n in W: return W[n]
        k=sk[n]; M=np.eye(4); M[:3,:3]=R.from_quat(k['rot']).as_matrix()*k['scale']; M[:3,3]=k['pos']
        W[n]= M if k['eltern'] is None else f(k['eltern'])@M
        return W[n]
    for n in sk: f(n)
    return W
A=unity.skelett('/mnt/user-data/uploads/7dtd_ego/arme/maleArmsHD.prefab')
B=unity.skelett('/mnt/user-data/uploads/7dtd_ego/rig/baseRigFP.prefab')
WA=welt(A); WB=welt(B)
ca=WA['CameraNode']; cb=WB['CameraNode']
for n in ['RightShoulder','RightArm','RightForeArm','RightHand','RightHandIndex1','RightHandIndex2','RightHandIndex3','RightHandIndex4','RightHandIndex0','RightHandMiddle1','RightHandThumb1','RightWeapon','Gunjoint','LeftHand']:
    pa=(np.linalg.inv(ca)@WA[n])[:3,3] if n in WA else None
    pb=(np.linalg.inv(cb)@WB[n])[:3,3] if n in WB else None
    print(n, None if pa is None else pa.round(3), None if pb is None else pb.round(3))
print('B scale CameraNode', B['CameraNode']['scale'], [ (n,B[n]['scale']) for n in B if not np.allclose(B[n]['scale'],1)][:5])
print('A nonunit', [ (n,A[n]['scale']) for n in A if not np.allclose(A[n]['scale'],1)][:5])
