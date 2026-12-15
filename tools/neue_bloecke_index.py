#!/usr/bin/env python3
"""Erzeugt game/assets/neue_bloecke/neue_bloecke.json (Master v19 S21, Deko-Teile 'dm:<id>') aus dem Block-Masterkatalog.

Aufruf: python tools/neue_bloecke_index.py [--quelle I:/LordSurvival/_neue_bloecke] [--ausgabe game/assets/neue_bloecke/neue_bloecke.json]
Nur Typen baublock/zaun/schiene/bunker, deren GLB auf dem PC liegt. Billboards und Embleme bleiben draussen.
Format wie deko_musterhaus.json, aber nur 'teile' (KEIN 'poi_namen'): id -> {pfad, masse_m [B,H,T]}.
Gratis-Quellen, 1 Block = 1 m, Pivot unten Mitte; IDs bleiben stabil (= Dateiname ohne Endung).
"""
import argparse, collections, glob, json, os, re, sys

TYPEN = ("baublock", "zaun", "schiene", "bunker")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--quelle", default="I:/LordSurvival/_neue_bloecke")
    ap.add_argument("--ausgabe", default=os.path.join(os.path.dirname(__file__), "..", "game", "assets", "neue_bloecke", "neue_bloecke.json"))
    a = ap.parse_args()
    kat = json.load(open(os.path.join(a.quelle, "LORDSURVIVAL_BLOCK_MASTERKATALOG.json"), encoding="utf-8"))
    eintraege = []
    def walk(x):
        if isinstance(x, dict):
            if "id" in x and x.get("typ") in TYPEN and not str(x.get("status", "")).startswith("zurueckgezogen"): eintraege.append(x)
            for v in x.values(): walk(v)
        elif isinstance(x, list):
            for v in x: walk(v)
    walk(kat)
    platte = collections.defaultdict(list)
    for p in glob.glob(os.path.join(a.quelle, "**", "*.glb"), recursive=True):
        if "_backup" in p: continue
        platte[os.path.basename(p)].append(p)
    teile, fehlt, doppelt = {}, [], []
    for e in sorted(eintraege, key=lambda e: e["id"]):
        if e["id"] in teile: doppelt.append(e["id"]); continue
        d = e.get("datei") or e["id"] + ".glb"
        if d not in platte: fehlt.append(e["id"]); continue
        z = re.findall(r"\d+(?:\.\d+)?", str(e.get("masse_m", "")).replace(",", "."))
        if len(z) < 3: fehlt.append(e["id"] + " (Maß?)"); continue
        teile[e["id"]] = {"pfad": "res://assets/neue_bloecke/" + d, "masse_m": [round(float(v), 3) for v in z[:3]]}
        if e.get("braucht_strom"):
            teile[e["id"]]["braucht_strom"] = True
            if e.get("licht"): teile[e["id"]]["licht"] = e["licht"]; teile[e["id"]]["licht_zustand"] = e.get("licht_zustand", "intakt")
            if e.get("strom_fallback"): teile[e["id"]]["strom_fallback"] = e["strom_fallback"]
            if e.get("kurbel"): teile[e["id"]]["kurbel"] = e["kurbel"]
    os.makedirs(os.path.dirname(os.path.abspath(a.ausgabe)), exist_ok=True)
    with open(a.ausgabe, "w", encoding="utf-8", newline="\n") as f:
        f.write('{\n "quelle": "_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json",\n "teile": {\n')
        f.write(",\n".join("  " + json.dumps(k) + ": " + json.dumps(v, ensure_ascii=False) for k, v in teile.items()))
        f.write("\n }\n}\n")
    gb = sum(os.path.getsize(sorted(platte[v["pfad"].split("/")[-1]])[0]) for v in teile.values())
    print(f"{len(teile)} Teile, ohne Datei/Maß: {fehlt}, doppelt: {doppelt}, GLB-Summe {gb/1e6:.0f} MB")
if __name__ == "__main__": sys.exit(main())
