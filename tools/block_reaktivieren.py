#!/usr/bin/env python3
"""Nachgebaute Bloecke unter gleicher ID wieder in den Spielindex: Katalogeintrag auf neue GLB (zielpfad_pc, Paket, Masse, Bbox) setzen,
status/ersatz entfernen, Vermerk 'nachbau'. Aufruf: python tools/block_reaktivieren.py <glb-ordner> <paketname>. Neue IDs (nicht im Katalog) macht katalog_nachpflegen.py."""
import sys, os, glob, json, importlib.util, datetime
sp = importlib.util.spec_from_file_location("kn", os.path.join(os.path.dirname(os.path.abspath(__file__)), "katalog_nachpflegen.py")); sys.argv_ = sys.argv; kn = importlib.util.module_from_spec(sp); sp.loader.exec_module(kn)
ordner, paket = sys.argv_[1], sys.argv_[2]
KAT = "I:/LordSurvival/_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json"
j = json.load(open(KAT, encoding="utf-8")); idx = {e["id"]: e for e in j["eintraege"]}; n = 0
for f in sorted(glob.glob(os.path.join(ordner, "*.glb"))):
    i = os.path.basename(f)[:-4]
    if i not in idx: continue
    e = idx[i]; g = kn.glb_json(f); mn, mx = kn.bbox(g); sz = [round(mx[k] - mn[k], 3) for k in range(3)]
    e.pop("status", None); e.pop("ersatz", None); e["paket"] = paket; e["zielpfad_pc"] = os.path.abspath(f).replace("/", "\\")
    e.update(masse_m=f"{sz[0]} x {sz[1]} x {sz[2]} m (B x H x T)", groesse_m={"breite": sz[0], "hoehe": sz[1], "tiefe": sz[2]}, bbox_min=[round(v, 4) for v in mn], bbox_max=[round(v, 4) for v in mx], remaster=True, nachbau="15.12.2026 (AAA-Selbsttor)"); n += 1
json.dump(j, open(KAT, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1); print(n, "reaktiviert")
