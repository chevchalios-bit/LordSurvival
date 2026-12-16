"""P46 (Block-Bauer 3): Knoten "strom_in" in Geraete-GLBs (Lord 16.12. 18:47: Geraete laufen spaeter mit Strom; Knotenliste
Planer FEHLLISTE_MASTER §12: strom_in, an/aus, anzeige_n). Reines Python, ohne Blender.
Lage (glTF, y hoch, Front +z): Decken-/Haengeleuchten oben Mitte, Wandleuchten hinten Mitte, alles andere hinten unten
(Kabelabgang ueber Boden). Der Knoten hat kein Netz; der Spiel-Thread haengt dort Kabel/Stecker an.
Aufruf: python p46_strom_knoten.py <repo>   (liest zugaenge_bb3.json, alle Eintraege mit braucht_strom)"""
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from p45_pbr_ergaenzen import glb_lesen, glb_schreiben

OBEN = ("hallenleuchte", "kaefigleuchte_haengend", "tankdach_feld_leuchte")
WAND = ("wand", "sicherheitsleuchte", "kaefigleuchte_industrie", "schild_tankstelle_dach")


def punkte(g, rest):
    pts = []
    bn = rest[8:]
    for n in g["nodes"]:
        if "mesh" not in n or "col" in n.get("name", ""): continue
        t = np.array(n.get("translation", [0, 0, 0]))
        for pr in g["meshes"][n["mesh"]]["primitives"]:
            a = g["accessors"][pr["attributes"]["POSITION"]]
            pts.append(np.array([a["min"], a["max"]]) + t)
    return np.vstack(pts)


def setzen(pfad, bid):
    g, rest = glb_lesen(pfad)
    if any(n.get("name") == "strom_in" for n in g["nodes"]): return False
    p = punkte(g, rest); lo, hi = p.min(0), p.max(0); m = (lo + hi) / 2
    if any(k in bid for k in OBEN): pos = [float(m[0]), float(hi[1]), float(m[2])]
    elif any(k in bid for k in WAND): pos = [float(m[0]), float(m[1]), float(lo[2])]
    else: pos = [float(m[0]), float(lo[1] + 0.05), float(lo[2])]
    wurzel = g["scenes"][g.get("scene", 0)]["nodes"][0]
    g["nodes"].append({"name": "strom_in", "translation": [round(v, 4) for v in pos]})
    g["nodes"][wurzel].setdefault("children", []).append(len(g["nodes"]) - 1)
    glb_schreiben(pfad, g, rest); return True


def main(repo):
    nb = os.path.join(repo, "game/assets/neue_bloecke"); ip = os.path.join(nb, "zugaenge_bb3.json")
    idx = json.load(open(ip, encoding="utf-8")); n = 0
    for bid, t in idx["teile"].items():
        if not t.get("braucht_strom"): continue
        p = os.path.join(repo, "game", t["pfad"][len("res://"):])
        if setzen(p, bid): n += 1
        t["strom_knoten"] = "strom_in"
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("strom_in gesetzt", n)


if __name__ == "__main__":
    main(sys.argv[1])
