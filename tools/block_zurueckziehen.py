#!/usr/bin/env python3
"""Zieht Eigenbau-Bloecke, die die AAA-Regel (Lord 15.12.2026) nicht erreichen, aus dem Spiel zurueck: Master-Katalog bekommt status 'zurueckgezogen_nicht_aaa'
(+ ersatz), der Spielindex laesst sie aus, die Projektkopie (game/assets/neue_bloecke) wird entfernt. Die PC-Originale in _neue_bloecke bleiben unveraendert.
Aufruf: python tools/block_zurueckziehen.py --muster fass_,kanister_ --ersatz "fass_rost_stahl" [--ausnahmen id1,id2] [--trocken]"""
import argparse, glob, json, os
ap = argparse.ArgumentParser(); ap.add_argument("--muster", required=True); ap.add_argument("--ersatz", default=""); ap.add_argument("--ausnahmen", default=""); ap.add_argument("--trocken", action="store_true")
ap.add_argument("--katalog", default="I:/LordSurvival/_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json"); ap.add_argument("--projekt", default=os.path.join(os.path.dirname(__file__), "..", "game", "assets", "neue_bloecke"))
ap.add_argument("--nur-paket", default="")
a = ap.parse_args()
muster = [m for m in a.muster.split(",") if m]; aus = set(x for x in a.ausnahmen.split(",") if x)
j = json.load(open(a.katalog, encoding="utf-8")); n = 0; ids = []
for e in j["eintraege"]:
    if a.nur_paket and not e.get("paket", "").startswith(a.nur_paket): continue
    if e["id"] in aus or not any(m in e["id"] for m in muster) or str(e.get("status", "")).startswith("zurueckgezogen"): continue
    ids.append(e["id"])
    if not a.trocken: e["status"] = "zurueckgezogen_nicht_aaa"; e["ersatz"] = a.ersatz or "Fab-Modell noetig"; e["status_datum"] = "2026-12-15"
print(len(ids), "Bloecke:", ", ".join(ids[:60]))
if a.trocken: raise SystemExit
json.dump(j, open(a.katalog, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
for i in ids:
    for f in glob.glob(os.path.join(a.projekt, i + ".glb*")) + glob.glob(os.path.join(a.projekt, i + "_*.jpg")) + glob.glob(os.path.join(a.projekt, i + "_*.jpg.import")):
        os.remove(f); n += 1
print(n, "Projektdateien entfernt (PC-Originale bleiben)")
