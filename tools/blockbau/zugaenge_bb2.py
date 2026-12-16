"""zugaenge_bb2.json aus den GLBs unter game/assets/neue_bloecke/bb2/<familie>/ neu abgleichen (Master v19 Kap. 04d).

Liest die Wurzel-extras jeder GLB (block_masse, funktion, clips, schwenkraum_m ...), behaelt vorhandene Eintraege und ergaenzt sie,
nimmt Eintraege heraus, deren Datei es nicht mehr gibt (z. B. nach Umbenennung). Nur BB2-Familien; BB1 mischt danach mit
neue_bloecke_index.py --nur-zugaenge ein.

Aufruf: python3 tools/blockbau/zugaenge_bb2.py [familie ...]   (ohne Angabe: alle Ordner unter bb2/ ausser tex)
"""
import json, os, struct, sys

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets")
BB2 = os.path.join(ROOT, "neue_bloecke", "bb2")
ZUG = os.path.join(ROOT, "neue_bloecke", "zugaenge_bb2.json")
WEG = {"seiten", "uv_dichte", "block_masse"}


def extras(path):
    with open(path, "rb") as f:
        f.seek(12); n = struct.unpack("<I", f.read(4))[0]; f.read(4); g = json.loads(f.read(n))
    return g["nodes"][g["scenes"][0]["nodes"][0]].get("extras", {})


def main(fams):
    d = json.load(open(ZUG, encoding="utf-8")) if os.path.exists(ZUG) else {"quelle": "BB2", "teile": {}}
    teile = d["teile"]; neu = alt = weg = 0
    for fam in fams:
        ordner = os.path.join(BB2, fam); pre = "res://assets/neue_bloecke/bb2/%s/" % fam
        da = {f[:-4] for f in os.listdir(ordner) if f.endswith(".glb")}
        for k in [k for k, v in teile.items() if v.get("pfad", "").startswith(pre) and k not in da]:
            del teile[k]; weg += 1
        for nm in sorted(da):
            ex = extras(os.path.join(ordner, nm + ".glb")); e = teile.get(nm)
            if e is None:
                e = {"pfad": pre + nm + ".glb"}; teile[nm] = e; neu += 1
            else:
                alt += 1
            if "block_masse" in ex: e["masse_m"] = [float(x) for x in ex["block_masse"]]
            for k, v in ex.items():
                if k not in WEG: e[k] = v
    json.dump(d, open(ZUG, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("zugaenge_bb2: %d Teile (neu %d, aktualisiert %d, entfernt %d)" % (len(teile), neu, alt, weg))


if __name__ == "__main__":
    main(sys.argv[1:] or sorted(f for f in os.listdir(BB2) if f != "tex" and os.path.isdir(os.path.join(BB2, f))))
