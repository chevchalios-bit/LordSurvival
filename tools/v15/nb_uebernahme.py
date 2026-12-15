import json,struct,re,os
src=r"I:\LordSurvival\_neue_bloecke\welle1_industrie_strasse\glb"
dst=r"I:\LordSurvival\_tankstelle\game\assets\fab_ts"
tr={"ä":"ae","ö":"oe","ü":"ue","Ä":"Ae","Ö":"Oe","Ü":"Ue","ß":"ss"}
def clean(s):
    for a,b in tr.items(): s=s.replace(a,b)
    return re.sub(r"[^A-Za-z0-9_\-]+","_",s).strip("_") or "x"
for n in ["ls_block_lueftung_gerade","ls_block_lueftung_bogen","ls_block_lueftung_ende","ls_block_kragarm_konsole"]:
    b=open(os.path.join(src,n+".glb"),"rb").read()
    magic,ver,total=struct.unpack_from("<III",b,0); jl,jt=struct.unpack_from("<II",b,12)
    js=json.loads(b[20:20+jl].decode("utf-8")); rest=b[20+jl:]; ch=0
    for key in ["materials","images","textures","meshes","nodes","samplers","animations"]:
        for o in js.get(key,[]):
            if "name" in o:
                c=clean(o["name"])
                if c!=o["name"]: ch+=1; o["name"]=c
            if "uri" in o: print("EXTERNAL",o["uri"])
    mn=[1e9]*3; mx=[-1e9]*3
    for m in js.get("meshes",[]):
        for p in m["primitives"]:
            a=js["accessors"][p["attributes"]["POSITION"]]
            for i in range(3): mn[i]=min(mn[i],a["min"][i]); mx[i]=max(mx[i],a["max"][i])
    data=json.dumps(js,ensure_ascii=True,separators=(",",":")).encode("ascii")
    while len(data)%4: data+=b" "
    out=struct.pack("<III",magic,ver,12+8+len(data)+len(rest))+struct.pack("<II",len(data),jt)+data+rest
    open(os.path.join(dst,n+".glb"),"wb").write(out)
    print(n,"ren",ch,"nodes",[(x.get("name"),x.get("translation"),x.get("scale")) for x in js["nodes"]][:4],"bounds",[round(v,3) for v in mn],[round(v,3) for v in mx],"imgs",len(js.get("images",[])))
