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
bad = 0; tot = 0; pbr_ok = 0; fehl = {}; dich_bad = 0; phase_bad = 0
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
    # Texeldichte je Flaeche in U und V (Lord/Koordinator 15.12. 21:51): Fassadenflaechen (x/z-Normale) eines Materials muessen gleiche U- und V-Dichte haben (+-2 %), Seitenflaechen duerfen nicht gestreckt sein
    dprobs = []; dens = {}
    skip_d = any(z in os.path.basename(f) for z in ("schutt", "giebel"))      # Schuttstuecke zufaellig gedreht, Giebel-Rollschicht diagonal: keine Fassadenraster
    for pr in mesh["primitives"]:
        mn = g["materials"][pr["material"]]["name"]; base = mn.split(".seite_")[0]
        P = acc(g, bn, pr["attributes"]["POSITION"]); T = acc(g, bn, pr["attributes"]["TEXCOORD_0"]); I = acc(g, bn, pr["indices"]).reshape(-1, 3)
        for t in I:
            e = [(P[t[(k + 1) % 3]] - P[t[k]], T[t[(k + 1) % 3]] - T[t[k]]) for k in range(3)]
            nrm = np.cross(P[t[1]] - P[t[0]], P[t[2]] - P[t[0]]); ln = np.linalg.norm(nrm)
            if ln < 1e-6 or abs(nrm[1]) / ln > 0.5: continue                 # nur senkrechte Flaechen (Fassade)
            for dp, dt in e:
                if abs(dp[1]) > 0.03 and np.hypot(dp[0], dp[2]) < 1e-4: dens.setdefault((base, "v"), []).append(abs(dt[1]) / abs(dp[1]))
                elif abs(dp[1]) < 1e-5 and np.hypot(dp[0], dp[2]) > 0.03: dens.setdefault((base, "u"), []).append(abs(dt[0]) / np.hypot(dp[0], dp[2]))
    for (base, ax), vals in ({} if skip_d else dens).items():
        if len(vals) < 4: continue
        med = float(np.median(vals)); frac = float(np.mean(np.abs(np.array(vals) - med) > 0.02 * med))
        if frac > 0.02: dprobs.append(f"{base}: {ax}-Dichte schwankt ({frac:.0%} der Kanten ausserhalb +-2 %)")
    if dprobs: dich_bad += 1; probs += dprobs
    # Steinlaenge + Fugenraster-Phase (Klinker): Stein-Sichtflaeche <= 0,26 m, Steinkanten (nicht am Blockrand) auf dem 0,125-Raster +-0,015, damit Nachbarbloecke phasengleich anschliessen
    if "klinker" in os.path.basename(f) and not any(z in os.path.basename(f) for z in ("verwittert", "beschaedigt", "zerstoert", "bruch", "schutt", "halb_", "viertel_", "giebel")):      # nur heile Vollformen: Loecher/Teile haben Schnittkanten
        lang = 0; off = 0; nk = 0
        for pr in mesh["primitives"]:
            mn = g["materials"][pr["material"]]["name"]
            if "klinker2_" not in mn: continue
            P = acc(g, bn, pr["attributes"]["POSITION"]); I = acc(g, bn, pr["indices"]).reshape(-1, 3)
            for t in I:
                q = P[t]; nrm = np.cross(q[1] - q[0], q[2] - q[0]); ln = np.linalg.norm(nrm)
                if ln < 1e-9 or abs(nrm[1]) / ln > 0.5: continue
                ax = 0 if abs(nrm[0]) > abs(nrm[2]) else 2                     # Flaechennormale x -> Laenge in z, sonst in x
                if abs(nrm[ax]) / ln < 0.9: continue
                la = 2 - ax; lo, hi = q[:, la].min(), q[:, la].max()
                if hi - lo < 0.05: continue                                    # Stirn-/Kantenflaechen der Steine (Tiefe) ausser Betracht
                if hi - lo > 0.26: lang += 1
                for e in (lo, hi):
                    if abs(abs(e) - 0.5) < 0.02: continue
                    nk += 1; r = e % 0.125; r = min(r, 0.125 - r)
                    if r > 0.016: off += 1
        if lang or (nk and off / nk > 0.20):
            probs.append(f"Klinker: {lang} Flaechen > 0,26 m (gestreckte Steine), Raster-Abweichung {off}/{nk}"); phase_bad += 1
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
print(tot, "geprueft,", bad, "mit UV-/Dichte-Problemen (davon Dichte:", dich_bad, ", Steinlaenge/Raster:", phase_bad, ");", "PBR vollstaendig:", pbr_ok, "ja,", tot - pbr_ok, "nein")
if fehl: json.dump(fehl, open(os.path.join(src, "_pbr_fehlend.json"), "w"), indent=1, ensure_ascii=False)
