"""Prueft animierte Drehbloecke (Tueren, Luken): ueberstreicht der Knoten "blatt" beim Clip "open" die Nachbarzellen innerhalb der Wanddicke?
Regel (Spieltest 2, BB1 16.12.): in der Wandzone |z| <= 0,5 bleibt alles in x >= -w/2 und x <= w/2 (Toleranz 3 mm).
Aufruf: python pruef_schwenk.py <glb> [<glb> ...]  -> Zeile je Datei, Rueckgabe 1 bei Verstoss."""
import sys, json, struct, math
import numpy as np


def lese(pfad):
    b = open(pfad, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + n]); return g, b[20 + n + 8:]


def acc(g, bn, i):
    a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]; k = {"SCALAR": 1, "VEC3": 3, "VEC4": 4}[a["type"]]
    return np.frombuffer(bn[bv.get("byteOffset", 0):bv.get("byteOffset", 0) + bv["byteLength"]], np.float32).reshape(-1, k)


def pruefe(pfad, tol=0.003):
    g, bn = lese(pfad); w = g["nodes"][0].get("extras", {}).get("block_masse", [1])[0]
    bi = [i for i, nd in enumerate(g["nodes"]) if nd["name"] == "blatt"]
    if not bi: return None
    bi = bi[0]; t = np.array(g["nodes"][bi].get("translation", [0, 0, 0]))
    P = np.vstack([acc(g, bn, pr["attributes"]["POSITION"]) for c in g["nodes"][bi].get("children", []) if "mesh" in g["nodes"][c] for pr in g["meshes"][g["nodes"][c]["mesh"]]["primitives"]])
    an = [a for a in g.get("animations", []) if a["name"] == "open"][0]; ch = an["channels"][0]
    q = acc(g, bn, an["samplers"][ch["sampler"]]["output"])
    lo, hi = 9.0, -9.0
    for k in np.linspace(0, 1, 61):
        x, y, z, ww = q[0] * (1 - k) + q[-1] * k; a = 2 * math.atan2(y, ww)
        R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); W = P @ R.T + t
        m = np.abs(W[:, 2]) <= 0.5
        if m.any(): lo = min(lo, W[m, 0].min()); hi = max(hi, W[m, 0].max())
    ok = lo >= -w / 2 - tol and hi <= w / 2 + tol
    return ok, lo, hi


if __name__ == "__main__":
    fehler = 0
    for p in sys.argv[1:]:
        r = pruefe(p)
        if r is None: continue
        ok, lo, hi = r; fehler += not ok
        print(("OK    " if ok else "FEHLER"), p.rsplit("/", 1)[-1], "x %.3f .. %.3f" % (lo, hi))
    sys.exit(1 if fehler else 0)
