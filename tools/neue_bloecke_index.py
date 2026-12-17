#!/usr/bin/env python3
"""Erzeugt game/assets/neue_bloecke/neue_bloecke.json (Master v19 S21, Deko-Teile 'dm:<id>') aus dem Block-Masterkatalog.

Aufruf: python tools/neue_bloecke_index.py [--quelle I:/LordSurvival/_neue_bloecke] [--ausgabe game/assets/neue_bloecke/neue_bloecke.json]
Nur Typen baublock/zaun/schiene/bunker, deren GLB auf dem PC liegt. Billboards und Embleme bleiben draussen.
Format wie deko_musterhaus.json, aber nur 'teile' (KEIN 'poi_namen'): id -> {pfad, masse_m [B,H,T]}.
Gratis-Quellen, 1 Block = 1 m, Pivot unten Mitte; IDs bleiben stabil (= Dateiname ohne Endung).

ACHTUNG (16.12.): Die neue_bloecke.json enthaelt inzwischen viele direkt angemeldete Eintraege und weicht vom Masterkatalog ab. Ein voller Neulauf
wuerde sie ueberschreiben. Neue Bloecke deshalb als Zugangsliste anmelden und nur diese einmischen:  python tools/neue_bloecke_index.py --nur-zugaenge
Zugangsliste: game/assets/neue_bloecke/zugaenge_*.json, {"teile": {id: {"pfad": ..., "masse_m": [B,H,T], ...}}}; bei gleicher ID gilt die Zugangsliste.
Ausnahme Ersatz-Zugaenge (ersetzt_bestand, remaster_von_alt oder ERSETZEN aus p30_anmelden.py): ein vorhandener Eintrag bleibt stehen, bis Lord
ueber die Tafel entschieden hat. Nur fuer den lokalen Lauf-Stand ersetzt ihn --lauf-ersetzen (alter Pfad in "pfad_alt", Ergebnis NICHT einchecken).
"""
import argparse, collections, glob, json, os, re, subprocess, sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "blockbau"))
from p30_anmelden import ERSETZEN

TYPEN = ("baublock", "zaun", "schiene", "bunker")

def ohne_varianten(e): return {a: b for a, b in e.items() if a != "varianten"}

def einmischen(teile, ziel, ersetzen=False):
    """Zugangslisten einmischen. Optionales Feld "varianten": [Pfade] (Variantenmuster, tools/blockbau/varianten.py) wird mitgefuehrt:
    ein Eintrag NUR mit "varianten" ergaenzt den vorhandenen Eintrag (fehlt die ID, wird er uebersprungen), andere Zugaenge
    ueberschreiben ein vorhandenes Feld "varianten" nicht. Eintraege ohne das Feld bleiben unveraendert."""
    neu, geaendert, ohne, gehalten = 0, 0, [], []
    for liste in sorted(glob.glob(os.path.join(ziel, "zugaenge_*.json"))):
        for k, v in json.load(open(liste, encoding="utf-8"))["teile"].items():
            if set(v) == {"varianten"}:
                if k in teile and teile[k].get("varianten") != v["varianten"]: teile[k] = dict(teile[k], varianten=list(v["varianten"])); geaendert += 1
                elif k not in teile: ohne.append(k)
                continue
            if k in teile and "varianten" in teile[k] and "varianten" not in v: v = dict(v, varianten=teile[k]["varianten"])
            pfad = str(v.get("pfad", ""))
            if len(v.get("masse_m", [])) != 3 or not pfad.startswith("res://assets/neue_bloecke/") or not os.path.isfile(os.path.join(ziel, pfad[len("res://assets/neue_bloecke/"):])):
                ohne.append(k); continue
            if k not in teile: neu += 1
            elif teile[k] != v:      # (Feld "varianten" bleibt erhalten, s.o.)
                if v.get("ersetzt_bestand") or v.get("remaster_von_alt") or k in ERSETZEN:
                    vorher = teile[k].get("pfad_alt") or (teile[k].get("pfad") if teile[k].get("pfad") != pfad else None)
                    if vorher: v = dict(v, pfad_alt=vorher)
                    if teile[k] == v: continue      # schon ersetzt (zweiter Lauf)
                    if not ersetzen: gehalten.append(k); continue
                geaendert += 1
            teile[k] = v
    return neu, geaendert, ohne, gehalten

def schreiben(ausgabe, quelle, teile):
    os.makedirs(os.path.dirname(os.path.abspath(ausgabe)), exist_ok=True)
    with open(ausgabe, "w", encoding="utf-8", newline="\n") as f:
        f.write('{\n "quelle": ' + json.dumps(quelle, ensure_ascii=False) + ',\n "teile": {\n')
        f.write(",\n".join("  " + json.dumps(k) + ": " + json.dumps(v, ensure_ascii=False) for k, v in teile.items()))
        f.write("\n }\n}\n")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--quelle", default="I:/LordSurvival/_neue_bloecke")
    ap.add_argument("--ausgabe", default=os.path.join(os.path.dirname(__file__), "..", "game", "assets", "neue_bloecke", "neue_bloecke.json"))
    ap.add_argument("--nur-zugaenge", action="store_true", help="bestehende Liste behalten, nur zugaenge_*.json einmischen")
    ap.add_argument("--voll", action="store_true", help="vollen Neulauf aus dem Masterkatalog erzwingen (ueberschreibt direkt angemeldete Eintraege)")
    ap.add_argument("--lauf-ersetzen", action="store_true", help="nur Lauf-Stand (lokaler Test-Branch): Ersatz-Zugaenge ueberschreiben vorhandene Eintraege, alter Pfad in pfad_alt")
    a = ap.parse_args()
    ziel = os.path.dirname(os.path.abspath(a.ausgabe))
    if a.lauf_ersetzen:
        zweig = subprocess.run(["git", "-C", ziel, "branch", "--show-current"], capture_output=True, text=True).stdout.strip()
        if not a.nur_zugaenge or zweig == "main":
            print("Abbruch: --lauf-ersetzen nur zusammen mit --nur-zugaenge und nie auf main.")
            return 1
    if a.nur_zugaenge:
        alt = json.load(open(a.ausgabe, encoding="utf-8"))
        neu, geaendert, ohne, gehalten = einmischen(alt["teile"], ziel, a.lauf_ersetzen)
        with open(a.ausgabe, "w", encoding="utf-8", newline="\n") as f:      # Format der bestehenden Datei beibehalten
            json.dump(alt, f, ensure_ascii=False, indent=1); f.write("\n")
        print(f"Zugangslisten: neu {neu}, geaendert {geaendert}, ohne GLB/Mass uebersprungen: {ohne}")
        if gehalten: print(f"Ersatz zurueckgehalten (alter Eintrag bleibt): {len(gehalten)} {gehalten[:20]}")
        if a.lauf_ersetzen: print("Lauf-Stand: neue_bloecke.json NICHT einchecken (zuruecksetzen: git checkout -- game/assets/neue_bloecke/neue_bloecke.json)")
        return 0
    if not a.voll and os.path.exists(a.ausgabe):
        print("Abbruch: voller Neulauf wuerde die bestehende Liste ueberschreiben. --nur-zugaenge benutzen (oder bewusst --voll).")
        return 1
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
    einmischen(teile, ziel)
    schreiben(a.ausgabe, "_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json", teile)
    gb = sum(os.path.getsize(sorted(platte[n])[0]) for n in (v["pfad"].split("/")[-1] for v in teile.values()) if n in platte)
    print(f"{len(teile)} Teile, ohne Datei/Maß: {fehlt}, doppelt: {doppelt}, GLB-Summe {gb/1e6:.0f} MB")
if __name__ == "__main__": sys.exit(main())
