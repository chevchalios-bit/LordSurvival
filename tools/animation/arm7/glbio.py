import json,struct,numpy as np
CT={5126:np.float32,5123:np.uint16,5121:np.uint8,5125:np.uint32}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def lies(p):
    f=open(p,'rb').read(); L=struct.unpack('<I',f[12:16])[0]; j=json.loads(f[20:20+L])
    o=20+L; BL=struct.unpack('<I',f[o:o+4])[0]; bin_=f[o+8:o+8+BL]
    def acc(i):
        a=j['accessors'][i]; bv=j['bufferViews'][a['bufferView']]
        dt=CT[a['componentType']]; n=NC[a['type']]
        st=bv.get('byteStride',0); off=bv.get('byteOffset',0)+a.get('byteOffset',0)
        if st and st!=n*np.dtype(dt).itemsize:
            raw=np.frombuffer(bin_,np.uint8,count=st*a['count'],offset=off).reshape(a['count'],st)[:,:n*np.dtype(dt).itemsize]
            return np.frombuffer(raw.tobytes(),dt).reshape(a['count'],n)
        return np.frombuffer(bin_,dt,count=a['count']*n,offset=off).reshape(a['count'],n) if n>1 else np.frombuffer(bin_,dt,count=a['count'],offset=off)
    return j,acc
