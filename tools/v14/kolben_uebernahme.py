import json,struct,re,sys,shutil,os
src=r"I:\LordSurvival\_dot_werkstatt_20261212\game\assets\moebel_muster"
dst=r"I:\LordSurvival\_tankstelle\game\assets\fab_ts"
tr={"ä":"ae","ö":"oe","ü":"ue","Ä":"Ae","Ö":"Oe","Ü":"Ue","ß":"ss"}
def clean(s):
    for a,b in tr.items(): s=s.replace(a,b)
    s=re.sub(r"[^A-Za-z0-9_\-]+","_",s).strip("_")
    return s or "x"
for n in ["kolben_r18_rolltor","kolben_fab_tuerrahmen_r18","kolben_fab_tuerblatt_r18","kolben_r19_tueranschlag"]:
    b=open(os.path.join(src,n+".glb"),"rb").read()
    magic,ver,total=struct.unpack_from("<III",b,0)
    jl,jt=struct.unpack_from("<II",b,12)
    js=json.loads(b[20:20+jl].decode("utf-8"))
    rest=b[20+jl:]
    ch=0
    for key in ["materials","images","textures","meshes","nodes","samplers","animations"]:
        for o in js.get(key,[]):
            if "name" in o:
                c=clean(o["name"])
                if c!=o["name"]: ch+=1; o["name"]=c
            if "uri" in o: print("EXTERNAL URI",n,o["uri"])
    data=json.dumps(js,ensure_ascii=True,separators=(",",":")).encode("ascii")
    while len(data)%4: data+=b" "
    out=struct.pack("<III",magic,ver,12+8+len(data)+len(rest))+struct.pack("<II",len(data),jt)+data+rest
    open(os.path.join(dst,n+".glb"),"wb").write(out)
    print(n,"renamed",ch,"bytes",len(out),"imgs",[i.get("name") for i in js.get("images",[])],"mats",[m.get("name") for m in js.get("materials",[])])
