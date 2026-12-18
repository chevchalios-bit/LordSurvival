"""zugaenge_bb4.json aus den GLBs unter game/assets/neue_bloecke/bb4/<familie>/ neu abgleichen (Master v19 Kap. 04d).

Liest die Wurzel-extras jeder GLB (block_masse, funktion, clips, schwenkraum_m ...), behaelt vorhandene Eintraege und ergaenzt sie,
nimmt Eintraege heraus, deren Datei es nicht mehr gibt (z. B. nach Umbenennung). Nur BB4-Familien; BB1 mischt danach mit
neue_bloecke_index.py --nur-zugaenge ein.

Aufruf: python3 tools/blockbau/zugaenge_bb4.py [familie ...]   (ohne Angabe: alle Ordner unter bb4/ ausser tex)
"""
import json, os, struct, sys
import numpy as np

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets")
BB4 = os.path.join(ROOT, "neue_bloecke", "bb4")
ZUG = os.path.join(ROOT, "neue_bloecke", "zugaenge_bb4.json")
WEG = {"seiten", "uv_dichte", "block_masse"}


def extras(path):
    with open(path, "rb") as f:
        f.seek(12); n = struct.unpack("<I", f.read(4))[0]; f.read(4); g = json.loads(f.read(n))
    return g["nodes"][g["scenes"][0]["nodes"][0]].get("extras", {})


def _trs(nd):
    if "matrix" in nd: return np.array(nd["matrix"], float).reshape(4, 4).T
    t = np.array(nd.get("translation", [0, 0, 0]), float); x, y, z, w = nd.get("rotation", [0, 0, 0, 1]); sc = np.array(nd.get("scale", [1, 1, 1]), float)
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    M = np.eye(4); M[:3, :3] = R * sc; M[:3, 3] = t; return M


def modellmass(path):
    """Aussenmass der Ruhelage wie NeueBloeckeTest: AABB aller Netze (Knoten-Transformationen, keine Animation) in Wurzel-Koordinaten.
    Rueckgabe (B, H, T), unterkante y. BB1 17.12.: masse_m = echtes Modellmass (Toleranz Test 0,15 m), Raster nur im Namen."""
    with open(path, "rb") as f:
        f.seek(12); n = struct.unpack("<I", f.read(4))[0]; f.read(4); g = json.loads(f.read(n))
    lo = np.full(3, 1e9); hi = -lo.copy()
    def lauf(i, M, wurzel):
        nd = g["nodes"][i]; M = M @ (np.eye(4) if wurzel else _trs(nd))      # Wurzel-Transformation (Lage-Verschiebung) zaehlt nicht: Test misst in Wurzel-Koordinaten
        if "mesh" in nd and not nd.get("name", "").endswith(("-col", "-colonly")):     # Kollisionshuellen zaehlen nicht (BB1 17.12.: Gelaender zerstoert T 1,0 statt 0,26)
            for pr in g["meshes"][nd["mesh"]]["primitives"]:
                a = g["accessors"][pr["attributes"]["POSITION"]]
                if "min" not in a: continue
                mn, mx = np.array(a["min"]), np.array(a["max"])
                ecken = np.array([[mn[0] if b & 1 else mx[0], mn[1] if b & 2 else mx[1], mn[2] if b & 4 else mx[2], 1.0] for b in range(8)])
                w = (M @ ecken.T).T[:, :3]
                lo[:] = np.minimum(lo, w.min(0)); hi[:] = np.maximum(hi, w.max(0))
        for c in nd.get("children", []): lauf(c, M, False)
    for r in g["scenes"][0]["nodes"]: lauf(r, np.eye(4), True)
    return [round(float(x), 3) for x in (hi - lo)], round(float(lo[1]), 3)


def main(fams):
    d = json.load(open(ZUG, encoding="utf-8")) if os.path.exists(ZUG) else {"quelle": "BB4", "teile": {}}
    teile = d["teile"]; neu = alt = weg = 0
    for fam in fams:
        ordner = os.path.join(BB4, fam); pre = "res://assets/neue_bloecke/bb4/%s/" % fam
        da = {f[:-4] for f in os.listdir(ordner) if f.endswith(".glb")}
        for k in [k for k, v in teile.items() if v.get("pfad", "").startswith(pre) and k not in da]:
            del teile[k]; weg += 1
        for nm in sorted(da):
            ex = extras(os.path.join(ordner, nm + ".glb")); e = teile.get(nm)
            if e is None:
                e = {"pfad": pre + nm + ".glb"}; teile[nm] = e; neu += 1
            else:
                alt += 1
            if "block_masse" in ex: e["raster"] = [int(round(float(x))) for x in ex["block_masse"]]
            e["masse_m"], e["unterkante_y"] = modellmass(os.path.join(ordner, nm + ".glb"))
            for k, v in ex.items():
                if k not in WEG: e[k] = v
    json.dump(d, open(ZUG, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("zugaenge_bb4: %d Teile (neu %d, aktualisiert %d, entfernt %d)" % (len(teile), neu, alt, weg))


if __name__ == "__main__":
    main(sys.argv[1:] or sorted(f for f in os.listdir(BB4) if f != "tex" and os.path.isdir(os.path.join(BB4, f))))
