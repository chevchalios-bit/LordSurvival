import struct,zlib
def load(fn):
    d=open(fn,'rb').read(); ver=struct.unpack('<I',d[23:27])[0]
    def node(p):
        if ver>=7500: end,np,pl,nl=struct.unpack('<QQQB',d[p:p+25]);h=25
        else: end,np,pl,nl=struct.unpack('<IIIB',d[p:p+13]);h=13
        if end==0: return None,p+h
        name=d[p+h:p+h+nl].decode('latin1'); q=p+h+nl; props=[]
        for _ in range(np):
            t=chr(d[q]);q+=1
            if t in 'YCFDLI':
                sz={'Y':2,'C':1,'F':4,'D':8,'L':8,'I':4}[t];fm={'Y':'<h','C':'<B','F':'<f','D':'<d','L':'<q','I':'<i'}[t]
                props.append(struct.unpack(fm,d[q:q+sz])[0]);q+=sz
            elif t in 'fdlib':
                ln,enc,cl=struct.unpack('<III',d[q:q+12]);q+=12
                raw=d[q:q+cl];q+=cl
                if enc: raw=zlib.decompress(raw)
                fm={'f':'f','d':'d','l':'q','i':'i','b':'B'}[t]
                props.append(list(struct.unpack('<%d%s'%(ln,fm),raw)))
            elif t in 'SR':
                ln=struct.unpack('<I',d[q:q+4])[0];q+=4
                v=d[q:q+ln];q+=ln
                props.append(v.decode('latin1') if t=='S' else v)
        ch=[]
        while q<end:
            c,q2=node(q)
            if c is None: q=q2;break
            ch.append(c);q=q2
        return [name,props,ch],end
    pos=27;root=[]
    while pos<len(d)-200:
        n,e=node(pos)
        if n is None: break
        root.append(n);pos=e
    return root
def find(n,name): return [c for c in n[2] if c[0]==name]
