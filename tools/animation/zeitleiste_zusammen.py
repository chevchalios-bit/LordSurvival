"""Fasst alle Animationen eines GLB zu EINER zusammen (bumstrum: alles auf einer Cinema-4D-Zeitleiste). Aufruf: python3 -I zeitleiste_zusammen.py <glb> [name]"""
import sys, json, struct
p=sys.argv[1]; name=sys.argv[2] if len(sys.argv)>2 else 'Zeitleiste'
d=open(p,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; j=json.loads(d[20:20+n]); rest=d[20+n:]
ch=[];sa=[]
for a in j.get('animations',[]):
    off=len(sa); sa+=a['samplers']
    for c in a['channels']: c=dict(c); c['sampler']+=off; ch.append(c)
j['animations']=[{'name':name,'channels':ch,'samplers':sa}]
js=json.dumps(j,separators=(',',':')).encode(); js+=b' '*((4-len(js)%4)%4)
out=struct.pack('<III',0x46546C67,2,12+8+len(js)+len(rest))+struct.pack('<II',len(js),0x4E4F534A)+js+rest
open(p,'wb').write(out); print('ANIMATIONEN ->', name, len(ch), 'Kanaele')
