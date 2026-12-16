"""P47 (Block-Bauer 3): an/aus-Zustand fuer Strom-Geraete vorbereiten (Lord 16.12. 18:47). Reines Python.
Leuchtflaechen (Displays, Leuchtkaesten, Preisziffern) bekommen im GLB emissiveTexture = eigene Albedo, emissiveFactor 0 (= aus,
Ruhelage) und extras.an_emissive_factor (Wert fuer "an"). Der Spiel-Thread schaltet nur den Faktor um, kein Materialtausch.
Index: "an_aus": {"standard": "aus"|"an", "materialien": [...], "defekt": bool}.
Aufruf: python p47_an_aus.py <repo>"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from p45_pbr_ergaenzen import glb_lesen, glb_schreiben

# (Schluessel in der ID, Materialpraefixe der Leuchtflaechen, Staerke "an", Standard)
LEUCHT = [
    ("zapfsaeule", ("schild_zs_display", "schild_zs_topper"), 1.6, "an"),
    ("preismast", ("schild_preis", "schild_info", "schild_service", "schild_logo"), 2.0, "an"),
    ("preisstele", ("schild_preis", "schild_info", "schild_logo"), 2.0, "an"),
    ("schild_tankstelle_dach", ("schild_logo",), 2.5, "an"),
]


def setzen(pfad, praefixe, staerke):
    g, rest = glb_lesen(pfad); treffer = []
    for m in g.get("materials", []):
        if not m.get("name", "").startswith(praefixe): continue
        bc = m.get("pbrMetallicRoughness", {}).get("baseColorTexture")
        if not bc: continue
        m["emissiveTexture"] = dict(bc); m["emissiveFactor"] = [0.0, 0.0, 0.0]
        m.setdefault("extras", {})["an_emissive_factor"] = [staerke] * 3
        treffer.append(m["name"])
    if treffer: glb_schreiben(pfad, g, rest)
    return treffer


def main(repo):
    ip = os.path.join(repo, "game/assets/neue_bloecke/zugaenge_bb3.json"); idx = json.load(open(ip, encoding="utf-8")); n = 0
    for bid, t in idx["teile"].items():
        for k, pr, st, std in LEUCHT:
            if k not in bid: continue
            tr = setzen(os.path.join(repo, "game", t["pfad"][len("res://"):]), pr, st)
            tot = t.get("zustand") == "zerstoert"
            t["an_aus"] = {"standard": "aus" if tot else std, "materialien": sorted({x.rsplit("_", 1)[0] if x.endswith(("_verwittert", "_beschaedigt", "_zerstoert")) else x for x in tr}), "defekt": tot}
            n += bool(tr); break
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("an/aus-Leuchtflaechen in", n, "GLB")


if __name__ == "__main__":
    main(sys.argv[1])
