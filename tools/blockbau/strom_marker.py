#!/usr/bin/env python3
"""Stromregel (Lord 15.12., Master v19 S21 Nachtrag): Lampen und schwere/stahlerne Tore und Tueren brauchen spaeter Strom (Undead-Legacy-Stromsystem).
Setzt im Masterkatalog 'braucht_strom' (+ 'strom_fallback', 'licht') und schreibt in die GLBs (Wurzel-extras) einen Leucht-Marker-Knoten 'ls_light'
(nur Daten: Farbe, Reichweite, Typ; das Spiel entscheidet nach Entfernung ueber echte Lichter). Idempotent.
Aufruf: python strom_marker.py [--trocken]"""
import glob, json, os, re, struct, sys

KAT = "I:/LordSurvival/_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json"
PROJ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "game", "assets", "neue_bloecke")
LAMPE = re.compile(r"leuchte|lampe|laterne|lichterkette|radleuchter|leuchtstoff|strassenlaterne")
LAMPE_NEIN = re.compile(r"schlicht|ampel|lampenschirm_deko|oberlicht")
TOR_STROM = re.compile(r"rolltor|hallentor|hallentor_feuerwehr|feuerwehr_hallentor|schiebetor|schiebetuer_automatik|garagentor_sektional|hangar_schiebetor|bunkertor|bunkertuer|sicherheitstuer_bunker|zugbruecke|schranke|kuehlraum_tuer|tresortuer|falltuer_stahl|jva_sicherheitstuer|stahltuer|zellentuer|hoftor_eisen|zauntor_metall|jva_gitterwand|scherengitter|rollladen_tuer")
FALLBACK = [(r"zugbruecke|bunkertor|hangar|hallentor|feuerwehr_hallentor|rolltor|schiebetor|garagentor", "handkurbel"), (r"schiebetuer_automatik|schranke|kuehlraum", "nein")]

def licht(i):
    if re.search(r"strassen|peitsche", i): return dict(typ="gluehbirne", farbe=[1.0, 0.8, 0.5], reichweite_m=12, hoehe_rel=0.95)
    if re.search(r"halle|kaefig|leuchtstoff|lichtband|deckenleuchte", i): return dict(typ="leuchtstoffroehre", farbe=[0.9, 0.95, 1.0], reichweite_m=9, hoehe_rel=0.3)
    if re.search(r"lichterkette", i): return dict(typ="gluehbirne", farbe=[1.0, 0.85, 0.55], reichweite_m=3, hoehe_rel=0.9)
    if re.search(r"warn|notausgang", i): return dict(typ="gluehbirne", farbe=[1.0, 0.55, 0.2] if "warn" in i else [0.5, 1.0, 0.6], reichweite_m=4, hoehe_rel=0.6)
    if re.search(r"wand|einbau|sicherheits|schott", i): return dict(typ="gluehbirne", farbe=[1.0, 0.85, 0.55], reichweite_m=5, hoehe_rel=0.5)
    return dict(typ="gluehbirne", farbe=[1.0, 0.82, 0.55], reichweite_m=6, hoehe_rel=0.4)

def lies(p):
    b = open(p, "rb").read(); jl, _ = struct.unpack("<II", b[12:20]); js = json.loads(b[20:20 + jl]); rest = b[20 + jl:]
    return js, rest

def schreibe(p, js, rest):
    j = json.dumps(js, separators=(",", ":")).encode()
    while len(j) % 4: j += b" "
    open(p, "wb").write(struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(j) + len(rest)) + struct.pack("<II", len(j), 0x4E4F534A) + j + rest)

def bbox(js):
    lo, hi = [1e9] * 3, [-1e9] * 3
    for n in js["nodes"]:
        if "mesh" in n and not n["name"].endswith("-col") and not n["name"].endswith("-convcolonly"):
            for pr in js["meshes"][n["mesh"]]["primitives"]:
                a = js["accessors"][pr["attributes"]["POSITION"]]
                if "min" in a:
                    lo = [min(x, y) for x, y in zip(lo, a["min"])]; hi = [max(x, y) for x, y in zip(hi, a["max"])]
    return lo, hi

def entmarke(p):
    js, rest = lies(p)
    root = js["scenes"][js.get("scene", 0)]["nodes"][0]; n0 = js["nodes"][root]
    if n0.get("extras", {}).pop("braucht_strom", None) is None: return
    k = [x for x, n in enumerate(js["nodes"]) if n["name"] == "ls_light"]
    if k and k[0] == len(js["nodes"]) - 1: js["nodes"].pop(); n0["children"].remove(k[0])
    if not n0["extras"]: n0.pop("extras")
    schreibe(p, js, rest)

def patche(p, i, extras, lm):
    js, rest = lies(p)
    root = js["scenes"][js.get("scene", 0)]["nodes"][0]
    n0 = js["nodes"][root]
    if n0.get("extras", {}).get("braucht_strom") and (not lm or any(n["name"] == "ls_light" for n in js["nodes"])): return False
    n0.setdefault("extras", {}).update(extras)
    if lm and not any(n["name"] == "ls_light" for n in js["nodes"]):
        lo, hi = bbox(js)
        pos = [round((lo[0] + hi[0]) / 2, 3), round(lo[1] + (hi[1] - lo[1]) * lm["hoehe_rel"], 3), round((lo[2] + hi[2]) / 2, 3)]
        js["nodes"].append(dict(name="ls_light", translation=pos, extras=dict(typ=lm["typ"], farbe=lm["farbe"], reichweite_m=lm["reichweite_m"], braucht_strom=True)))
        n0.setdefault("children", []).append(len(js["nodes"]) - 1)
    schreibe(p, js, rest); return True

def main():
    trocken = "--trocken" in sys.argv
    kat = json.load(open(KAT, encoding="utf-8")); n_l = n_t = n_g = 0
    pfade = {}
    for q in glob.glob("I:/LordSurvival/_neue_bloecke/**/*.glb", recursive=True) + glob.glob(PROJ + "/*.glb"):
        pfade.setdefault(os.path.basename(q)[:-4], []).append(q)
    for e in kat["eintraege"]:
        i = e["id"]
        if str(e.get("status", "")).startswith("zurueckgezogen"): continue
        if re.search(r"oberlicht", i) and e.pop("braucht_strom", None): [e.pop(k, None) for k in ("licht", "licht_zustand")]; [entmarke(q) for q in pfade.get(i, [])]
        ist_l = bool(LAMPE.search(i)) and not LAMPE_NEIN.search(i)
        ist_t = bool(TOR_STROM.search(i)) and not ist_l
        if not (ist_l or ist_t): continue
        ex = dict(braucht_strom=True)
        if ist_l:
            lm = licht(i); e["licht"] = lm
            ex["licht_zustand"] = "zerbrochen" if re.search(r"zerbrochen|defekt|abgehaengt", i) else "intakt"
            e["licht_zustand"] = ex["licht_zustand"]; n_l += 1
        else:
            lm = None; fb = "nein"
            for pat, f in FALLBACK:
                if re.search(pat, i): fb = f; break
            ex["strom_fallback"] = fb; e["strom_fallback"] = fb; n_t += 1
        e["braucht_strom"] = True
        if not trocken:
            for p in pfade.get(i, []):
                if patche(p, i, ex, lm): n_g += 1
    if not trocken: json.dump(kat, open(KAT, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    print(f"Lampen {n_l}, Tore/Tueren {n_t}, GLBs gepatcht {n_g}")
main()
