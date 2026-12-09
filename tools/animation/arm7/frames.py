import sys; sys.path.insert(0,'/home/user/anim/7dtd'); sys.path.insert(0,'/home/user/anim/arm7')
import unity,numpy as np
from vergl import welt
A=unity.skelett('/mnt/user-data/uploads/7dtd_ego/arme/maleArmsHD.prefab')
B=unity.skelett('/mnt/user-data/uploads/7dtd_ego/rig/baseRigFP.prefab')
WA=welt(A);WB=welt(B)
def loc(W,base,n): return (np.linalg.inv(W[base])@W[n])[:3,3].round(3)
for side in ['Right','Left']:
  print(side)
  print(' hand A', [ (f,loc(WA,side+'Hand',side+'Hand'+f)) for f in ['Index2','Pinky2','Thumb2']])
  print(' hand B', [ (f,loc(WB,side+'Hand',side+'Hand'+f)) for f in ['Index1','Pinky1','Thumb2']])
  print(' fore A', loc(WA,side+'ForeArm',side+'Hand'), ' B', loc(WB,side+'ForeArm',side+'Hand'))
  print(' arm A', loc(WA,side+'Arm',side+'ForeArm'), ' B', loc(WB,side+'Arm',side+'ForeArm'))
  print(' idx2 A', loc(WA,side+'HandIndex2',side+'HandIndex4'), loc(WA,side+'HandIndex4',side+'HandIndex5'),' B', loc(WB,side+'HandIndex1',side+'HandIndex2'),loc(WB,side+'HandIndex2',side+'HandIndex3'))
  print(' th A', loc(WA,side+'HandThumb2',side+'HandThumb3'),' B', loc(WB,side+'HandThumb2',side+'HandThumb3'))
  print(' weapon B in hand', loc(WB,side+'Hand',side+'Weapon'), 'gun A', loc(WA,'RightHand','Gunjoint'))
