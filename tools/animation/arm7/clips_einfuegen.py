
import json, struct, sys, numpy as np
def lies(p):
    d=open(p,'rb').read(); assert d[:4]==b'glTF'
    jl=struct.unpack_from('<I',d,12)[0]; j=json.loads(d[20:20+jl]); o=20+jl
    bl=struct.unpack_from('<I',d,o)[0]; b=bytearray(d[o+8:o+8+bl]); return j,b
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def acc(j,b,i):
    a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; assert a['componentType']==5126 and v.get('byteStride',0) in (0,4*NC[a['type']])
    o=v.get('byteOffset',0)+a.get('byteOffset',0); n=a['count']*NC[a['type']]
    return np.frombuffer(bytes(b[o:o+4*n]),dtype='<f4').reshape(a['count'],NC[a['type']])
SRC=sys.argv[1]; PRAEFIX=sys.argv[2]; TGT=sys.argv[3] if len(sys.argv)>3 else r'I:\LordSurvival\_spitzhacke\game\assets\animation\ego7\ego_7d_1zu1_v21.glb'
sj,sb=lies(SRC); tj,tb=lies(TGT)
tn={n.get('name'):i for i,n in enumerate(tj['nodes'])}
def kanal(j,b,anim,node,path):
    for c in anim['channels']:
        if j['nodes'][c['target']['node']].get('name')==node and c['target']['path']==path:
            s=anim['samplers'][c['sampler']]; return acc(j,b,s['input']),acc(j,b,s['output'])
# Prüfung: FP_Axe_Hold neu gebaut == Paket (gleicher Weg)
sa=([a for a in sj['animations'] if a['name']=='FP_Axe_Hold'] or [{'channels':[],'samplers':[]}])[0]; ta=[a for a in tj['animations'] if a['name']=='FP_Axe_Hold'][0]
mx=0; nk=0
for c in sa['channels']:
    nm=sj['nodes'][c['target']['node']].get('name'); r=kanal(tj,tb,ta,nm,c['target']['path'])
    if r is None: continue
    s=sa['samplers'][c['sampler']]; o1=acc(sj,sb,s['output']); o2=r[1]
    if o1.shape==o2.shape: mx=max(mx,float(np.abs(o1-o2).max())); nk+=1
print('Pruefung FP_Axe_Hold: Kanaele', nk, 'von', len(sa['channels']), 'max Abweichung', round(mx,6))
vorh={a['name'] for a in tj['animations']}
neu=0
for a in sj['animations']:
    if not a['name'].startswith(PRAEFIX) or a['name'] in vorh: continue
    na={'name':a['name'],'samplers':[],'channels':[]}
    for s in a['samplers']:
        ids=[]
        for k in ('input','output'):
            arr=acc(sj,sb,s[k]); 
            while len(tb)%4: tb.append(0)
            off=len(tb); tb+=arr.astype('<f4').tobytes()
            tj['bufferViews'].append({'buffer':0,'byteOffset':off,'byteLength':arr.nbytes})
            sa_=sj['accessors'][s[k]]; nacc={'bufferView':len(tj['bufferViews'])-1,'componentType':5126,'count':sa_['count'],'type':sa_['type']}
            if 'min' in sa_: nacc['min']=sa_['min']; nacc['max']=sa_['max']
            tj['accessors'].append(nacc); ids.append(len(tj['accessors'])-1)
        na['samplers'].append({'input':ids[0],'output':ids[1],'interpolation':s.get('interpolation','LINEAR')})
    for c in a['channels']:
        nm=sj['nodes'][c['target']['node']].get('name')
        if nm not in tn: raise SystemExit('Knoten fehlt im Paket: %s' % nm)
        na['channels'].append({'sampler':c['sampler'],'target':{'node':tn[nm],'path':c['target']['path']}})
    tj['animations'].append(na); neu+=1
tj['buffers'][0]['byteLength']=len(tb)
js=json.dumps(tj,separators=(',',':')).encode()
while len(js)%4: js+=b' '
while len(tb)%4: tb.append(0)
out=b'glTF'+struct.pack('<II',2,12+8+len(js)+8+len(tb))+struct.pack('<I',len(js))+b'JSON'+js+struct.pack('<I',len(tb))+b'BIN\x00'+bytes(tb)
open(TGT,'wb').write(out); print('neu', neu, 'Clips gesamt', len(tj['animations']), 'Bytes', len(out))

