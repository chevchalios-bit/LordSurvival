#!/usr/bin/env python3
"""Audit aller Bloecke im Spielindex: Dreiecke (aus GLB), Texturgroesse, Varianten/Zustaende je Familie. Ausgabe docs/qs/AUDIT_ALLE_BLOECKE_15-12.json (Rohdaten)."""
import json, os, re, struct, statistics, collections, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) + "/..")
import importlib.util
sp = importlib.util.spec_from_file_location("iz", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "blockbau_istzahlen.py")); iz = importlib.util.module_from_spec(sp); sp.loader.exec_module(iz)
ROOT = "I:/LordSurvival/_bloecke_katalog/game/assets/neue_bloecke/"
idx = json.load(open(ROOT + "neue_bloecke.json", encoding="utf-8"))["teile"]
def glbinfo(p):
    with open(p, "rb") as f:
        h = f.read(12); l, t = struct.unpack("<II", f.read(8)); j = json.loads(f.read(l))
    acc = j.get("accessors", []); tris = 0; mats = set()
    for m in j.get("meshes", []):
        for pr in m["primitives"]:
            if "indices" in pr and pr.get("mode", 4) == 4: tris += acc[pr["indices"]]["count"] // 3
            mats.add(pr.get("material"))
    img = len(j.get("images", [])); return tris, len(j.get("nodes", [])), len(mats), img
rows = []
for t in idx:
    i = t["id"] if isinstance(t, dict) else t
    p = ROOT + i + ".glb"
    if not os.path.exists(p): continue
    tr, nodes, nm, img = glbinfo(p)
    stem, z = iz.zerlege(i)
    rows.append(dict(id=i, fam=iz.fam(i), stem=stem, zustand=z, tris=tr, mats=nm, images=img, paket=(t.get("paket", "") if isinstance(t, dict) else "")))
json.dump(rows, open("I:/LordSurvival/_bloecke_katalog/docs/qs/AUDIT_ALLE_BLOECKE_15-12.json", "w", encoding="utf-8"), ensure_ascii=False)
print(len(rows), "Bloecke")
