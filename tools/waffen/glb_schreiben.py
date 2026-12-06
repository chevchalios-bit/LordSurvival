"""Kleiner GLB-Schreiber (glTF 2.0): Knotenbaum, Netze, ein PBR-Material mit Texturen, Animationen."""
import json, struct, numpy as np

class GLB:
    def __init__(s):
        s.bin=bytearray(); s.j={"asset":{"version":"2.0","generator":"LordSurvival kit_zu_glb"},"scene":0,"scenes":[{"nodes":[]}],
            "nodes":[],"meshes":[],"accessors":[],"bufferViews":[],"materials":[],"textures":[],"images":[],"samplers":[{"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497}],"animations":[]}
    def _view(s,data,target=None):
        while len(s.bin)%4: s.bin.append(0)
        off=len(s.bin); s.bin+=data
        v={"buffer":0,"byteOffset":off,"byteLength":len(data)}
        if target: v["target"]=target
        s.j["bufferViews"].append(v); return len(s.j["bufferViews"])-1
    def accessor(s,arr,typ,ctype=5126,target=None,minmax=False):
        arr=np.ascontiguousarray(arr,dtype={5126:np.float32,5125:np.uint32}[ctype])
        a={"bufferView":s._view(arr.tobytes(),target),"componentType":ctype,"count":int(arr.shape[0]),"type":typ}
        if minmax: a["min"]=arr.min(0).tolist() if arr.ndim>1 else [float(arr.min())]; a["max"]=arr.max(0).tolist() if arr.ndim>1 else [float(arr.max())]
        s.j["accessors"].append(a); return len(s.j["accessors"])-1
    def bild(s,png_bytes):
        s.j["images"].append({"bufferView":s._view(png_bytes),"mimeType":"image/png"})
        s.j["textures"].append({"source":len(s.j["images"])-1,"sampler":0}); return len(s.j["textures"])-1
    def bild_extern(s,uri):
        s.j["images"].append({"uri":uri}); i=len(s.j["images"])-1
        if uri.endswith('.webp'):
            s.j["images"][-1]["mimeType"]="image/webp"
            s.j["textures"].append({"sampler":0,"extensions":{"EXT_texture_webp":{"source":i}}})
            for k in ("extensionsUsed","extensionsRequired"):
                s.j.setdefault(k,[]); 
                if "EXT_texture_webp" not in s.j[k]: s.j[k].append("EXT_texture_webp")
        else: s.j["textures"].append({"source":i,"sampler":0})
        return len(s.j["textures"])-1
    def material(s,name,albedo=None,normal=None,orm=None,farbe=(1,1,1,1),metall=1.0,rau=1.0):
        pbr={"baseColorFactor":list(farbe),"metallicFactor":metall,"roughnessFactor":rau}
        m={"name":name,"pbrMetallicRoughness":pbr}
        if albedo is not None: pbr["baseColorTexture"]={"index":albedo}
        if orm is not None: pbr["metallicRoughnessTexture"]={"index":orm}; m["occlusionTexture"]={"index":orm}
        if normal is not None: m["normalTexture"]={"index":normal}
        s.j["materials"].append(m); return len(s.j["materials"])-1
    def netz(s,name,pos,nrm,uv,idx,mat):
        prim={"attributes":{"POSITION":s.accessor(pos,"VEC3",target=34962,minmax=True),"NORMAL":s.accessor(nrm,"VEC3",target=34962),
              "TEXCOORD_0":s.accessor(uv,"VEC2",target=34962)},"indices":s.accessor(idx,"SCALAR",5125,target=34963),"material":mat}
        s.j["meshes"].append({"name":name,"primitives":[prim]}); return len(s.j["meshes"])-1
    def knoten(s,name,t=(0,0,0),r=None,mesh=None,eltern=None,extras=None):
        n={"name":name}
        if any(abs(x)>0 for x in t): n["translation"]=[float(x) for x in t]
        if r is not None: n["rotation"]=[float(x) for x in r]
        if mesh is not None: n["mesh"]=mesh
        if extras: n["extras"]=extras
        s.j["nodes"].append(n); i=len(s.j["nodes"])-1
        if eltern is None: s.j["scenes"][0]["nodes"].append(i)
        else: s.j["nodes"][eltern].setdefault("children",[]).append(i)
        return i
    def animation(s,name,spuren):
        """spuren: Liste (knoten, 'translation'|'rotation', zeiten, werte)"""
        an={"name":name,"samplers":[],"channels":[]}
        for k,pfad,t,w in spuren:
            ti=s.accessor(np.array(t),"SCALAR",minmax=True); wi=s.accessor(np.array(w),"VEC3" if pfad=="translation" else "VEC4")
            an["samplers"].append({"input":ti,"output":wi,"interpolation":"LINEAR"})
            an["channels"].append({"sampler":len(an["samplers"])-1,"target":{"node":k,"path":pfad}})
        s.j["animations"].append(an)
    def speichern(s,pfad):
        for k in ("animations","textures","images","materials"):
            if not s.j[k]: s.j.pop(k)
        if "textures" not in s.j: s.j.pop("samplers",None)
        while len(s.bin)%4: s.bin.append(0)
        s.j["buffers"]=[{"byteLength":len(s.bin)}]
        js=json.dumps(s.j,separators=(',',':')).encode()
        while len(js)%4: js+=b' '
        with open(pfad,'wb') as f:
            f.write(struct.pack('<III',0x46546C67,2,12+8+len(js)+8+len(s.bin)))
            f.write(struct.pack('<II',len(js),0x4E4F534A)); f.write(js)
            f.write(struct.pack('<II',len(s.bin),0x004E4942)); f.write(s.bin)

def lesen(pfad):
    b=open(pfad,'rb').read(); jl=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+jl]); rest=b[20+jl:]
    bn=rest[8:8+struct.unpack('<I',rest[:4])[0]] if rest else b''
    return j,bytearray(bn)
def schreiben(pfad,j,bn):
    while len(bn)%4: bn.append(0)
    j["buffers"]=[{"byteLength":len(bn)}]
    js=json.dumps(j,separators=(',',':')).encode()
    while len(js)%4: js+=b' '
    with open(pfad,'wb') as f:
        f.write(struct.pack('<III',0x46546C67,2,12+8+len(js)+8+len(bn)))
        f.write(struct.pack('<II',len(js),0x4E4F534A)); f.write(js)
        f.write(struct.pack('<II',len(bn),0x004E4942)); f.write(bn)
def texturen_extern(pfad,uris,matname):
    """Ersetzt Material/Texturen eines GLB durch ein Material mit externen Bildern (albedo, normal, orm)."""
    j,bn=lesen(pfad)
    j["images"]=[{"uri":u} for u in uris]; j["samplers"]=[{"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497}]
    j["textures"]=[{"source":i,"sampler":0} for i in range(3)]
    j["materials"]=[{"name":matname,"pbrMetallicRoughness":{"baseColorTexture":{"index":0},"metallicRoughnessTexture":{"index":2},"metallicFactor":1.0,"roughnessFactor":1.0},
        "normalTexture":{"index":1},"occlusionTexture":{"index":2}}]
    for m in j.get("meshes",[]):
        for p in m["primitives"]: p["material"]=0
    schreiben(pfad,j,bn)

def materialien_uebernehmen(pfad, quelle):
    """Uebernimmt Materialien/Bilder (externe uris) aus dem Quell-GLB, Zuordnung ueber Materialnamen."""
    j,bn=lesen(pfad); q,_=lesen(quelle)
    for k in ("images","samplers","textures","extensionsUsed","extensionsRequired"):
        if k in q: j[k]=q[k]
        else: j.pop(k,None)
    qn={m["name"]:i for i,m in enumerate(q.get("materials",[]))}
    alt=j.get("materials",[]); neu=[]; abb={}
    for i,m in enumerate(alt):
        n=m.get("name","").split(".")[0]
        if n in qn: abb[i]=qn[n]
    j["materials"]=q.get("materials",[])
    for m in j.get("meshes",[]):
        for p in m["primitives"]:
            if "material" in p: p["material"]=abb.get(p["material"],0)
    schreiben(pfad,j,bn)
