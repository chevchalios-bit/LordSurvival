"""UV-/Slot-Pruefung (Lord 15.12. 21:21): python uv_pruefung.py <glb-ordner> [Muster]
Je GLB: Material-Slots mit Seitenkennung (.seite_px/nx/py/ny/pz/nz/bruch), UV-Texeldichte (UV je m) je Slot, UV-Versatz Blockgrenze (Kachelperiode)."""
import sys, os, glob, json, struct
import numpy as np
src = sys.argv[1]; pat = sys.argv[2] if len(sys.argv) > 2 else ""
def lade(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + n]); o = 20 + n + 8; return g, b[o:]
def acc(g, bin_, i):
    a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; ct = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]
    k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]; return np.frombuffer(bin_, ct, a["count"] * k, v.get("byteOffset", 0)).reshape(-1, k)
bad = 0; tot = 0; pbr_ok = 0; fehl = {}
for f in sorted(glob.glob(os.path.join(src, "*.glb"))):
    if pat and pat not in os.path.basename(f): continue
    g, bn = lade(f); tot += 1; mesh = g["meshes"][g["nodes"][1]["mesh"]]; seiten = set(); probs = []
    for pr in mesh["primitives"]:
        mn = g["materials"][pr["material"]]["name"]; sd = mn.split(".seite_")[-1] if ".seite_" in mn else None
        if sd: seiten.add(sd)
        P = acc(g, bn, pr["attributes"]["POSITION"]); T = acc(g, bn, pr["attributes"]["TEXCOORD_0"]); I = acc(g, bn, pr["indices"]).reshape(-1)
        t = I.reshape(-1, 3); e1p = np.linalg.norm(P[t[:, 1]] - P[t[:, 0]], axis=1); e1t = np.linalg.norm(T[t[:, 1]] - T[t[:, 0]], axis=1)
        ok = e1p > 0.02
        if ok.any():
            d = e1t[ok] / e1p[ok]; med = float(np.median(d))
            if med > 6 or med < 0.05: probs.append(f"{mn}: UV-Dichte {med:.2f}/m auffaellig")
    # PBR-Vollstaendigkeit (Lord 15.12. 22:10): je texturiertem Slot Albedo + Normal (normalTexture) + ORM (metallicRoughnessTexture); reine Farbmaterialien (Moertel, Anker) zaehlen als Faktormaterial
    pbr_fehl = []
    for pr in mesh["primitives"]:
        mt = g["materials"][pr["material"]]; pm = mt.get("pbrMetallicRoughness", {})
        if "baseColorTexture" not in pm: continue                      # Faktormaterial
        miss = [k for k, ok in (("Normal", "normalTexture" in mt), ("ORM", "metallicRoughnessTexture" in pm)) if not ok]
        if miss: pbr_fehl.append(mt["name"].split(".seite_")[0] + ":" + "+".join(miss))
    pbr = not pbr_fehl; pbr_ok += pbr
    if pbr_fehl: fehl[os.path.basename(f)] = sorted(set(pbr_fehl))
    flach = [s for s in ("px", "nx", "py", "ny", "pz", "nz") if s not in seiten]
    r = "OK" if not probs else "PROBLEM"
    if probs: bad += 1
    print(os.path.basename(f)[9:-4][:60].ljust(60), "Slots", len(mesh["primitives"]), "Seiten", sorted(seiten), r, "PBR vollstaendig", "ja" if pbr else "NEIN " + ",".join(pbr_fehl[:2]), "; ".join(probs[:2]), flush=True)
print(tot, "geprueft,", bad, "mit UV-Problemen;", "PBR vollstaendig:", pbr_ok, "ja,", tot - pbr_ok, "nein")
if fehl: json.dump(fehl, open(os.path.join(src, "_pbr_fehlend.json"), "w"), indent=1, ensure_ascii=False)
