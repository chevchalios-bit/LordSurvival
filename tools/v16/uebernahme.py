import json,struct,re,os,sys
dst=r"I:\LordSurvival\_tankstelle\game\assets\fab_ts"
W=r"I:\LordSurvival\_neue_bloecke\welle1_industrie_strasse\glb"
items=[(W,n) for n in ["ls_block_ablaufrinne_ecke","ls_block_ablaufrinne_gerade","ls_block_ablaufrinne_t","ls_block_kaefigleiter_ausstieg","ls_block_kanaldeckel_rahmen","ls_block_kragarm_konsole","ls_block_leitplanke_bogen","ls_block_leitplanke_ende","ls_block_rohr_bogen","ls_block_rohr_flansch","ls_block_rohr_kappe","ls_block_rohr_t_stueck","ls_block_schranke_sockel","ls_block_stacheldrahtrolle"]]
items+=[(r"I:\LordSurvival\_realistische_props\game\assets\billboards\gestelle_bloecke\bloecke","bb_block_kaefigleiter"),(r"I:\LordSurvival\_billboards\export\werbung","bb_26_landtank_24h"),(r"I:\LordSurvival\_billboards\export\werbung","bb_27_zapfhaus_rasthof"),(r"I:\LordSurvival\_billboards\export\werbung","bb_01_kolben_co")]
tr={"ä":"ae","ö":"oe","ü":"ue","Ä":"Ae","Ö":"Oe","Ü":"Ue","ß":"ss"}
def clean(s):
    for a,b in tr.items(): s=s.replace(a,b)
    return re.sub(r"[^A-Za-z0-9_\-]+","_",s).strip("_") or "x"
for src,n in items:
    b=open(os.path.join(src,n+".glb"),"rb").read()
    magic,ver,total=struct.unpack_from("<III",b,0); jl,jt=struct.unpack_from("<II",b,12)
    js=json.loads(b[20:20+jl].decode("utf-8")); rest=b[20+jl:]; ext=0
    for key in ["materials","images","textures","meshes","nodes","samplers","animations"]:
        for o in js.get(key,[]):
            if "name" in o: o["name"]=clean(o["name"])
            if "uri" in o: ext+=1
    mn=[1e9]*3; mx=[-1e9]*3; tri=0
    for m in js.get("meshes",[]):
        for p in m["primitives"]:
            a=js["accessors"][p["attributes"]["POSITION"]]
            for i in range(3): mn[i]=min(mn[i],a["min"][i]); mx[i]=max(mx[i],a["max"][i])
            if "indices" in p: tri+=js["accessors"][p["indices"]]["count"]//3
    data=json.dumps(js,ensure_ascii=True,separators=(",",":")).encode("ascii")
    while len(data)%4: data+=b" "
    out=struct.pack("<III",magic,ver,12+8+len(data)+len(rest))+struct.pack("<II",len(data),jt)+data+rest
    open(os.path.join(dst,n+".glb"),"wb").write(out)
    nd=[(x.get("translation"),x.get("rotation"),x.get("scale")) for x in js["nodes"] if "mesh" in x][:2]
    print(n,"tri",tri,"img",len(js.get("images",[])),"ext",ext,"min",[round(v,2) for v in mn],"max",[round(v,2) for v in mx],"node",nd)
