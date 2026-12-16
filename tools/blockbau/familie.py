"""Familien-Baukasten fuer Block-Generatoren (Thread "Block-Bau schneller machen", 16.12.; Master v19 Kap. 04d, S21).
Der Baukasten erledigt alles, was bisher jedes pXX-Skript selbst schrieb: Schleifen ueber Varianten/Groessen/Lagen/Zustaende,
ID-Schema, Lagen-Versatz, Zufall je Block, Clips open/close, zerstoert = statisch und in der Zelle, extras (inkl. schwenkraum_m),
zugaenge_<bb>.json und am Ende die Vorabpruefung. Die Familie liefert nur noch Geometrie + Material.

Beispiel (siehe p32_tuer_stahl_baukasten.py):
    from familie import Familie, Teil, dreh
    F = Familie("ls_block_tuer_stahl", varianten=["lager", "wc"], groessen=["1x2"], tiefe=0.11, lage_z={"vorn": 0.44, "hinten": -0.44},
                liefer="bb2/tuer_stahl", quellen=["Poly Haven CC0: blue_metal_plate"])
    @F.bauen
    def baue(k):                      # k: Kontext (k.id, k.variante, k.w, k.h, k.lage, k.zc, k.zust, k.stufe, k.rng, k.lord_stufe)
        R = Mesh(); B = Mesh(); ...   # Rahmen und bewegtes Teil in Lokalkoordinaten (Drehpunkt = 0)
        return Teil(R, teile={"blatt": (B, (hx, 0, k.zc))}, clips=[dreh("blatt", -90)], extras=dict(aufschlag="innen"))
    if __name__ == "__main__": F.main()
Aufruf: python pXX.py <ausgabe> [--varianten a,b] [--groessen 1x2] [--lagen mitte] [--zustaende heil] [--muster] [--jobs 4]
        [--zugaenge game/assets/neue_bloecke/zugaenge_bb2.json] [--ohne-pruefung]
--muster = nur erste Variante und erste Groesse, alle Lagen und Zustaende (Skill ls-blockfamilie-bauen: erst das Muster auf 9)."""
import os, sys, math, json, zlib, argparse
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import verfall as V

LAGEN = ("mitte", "vorn", "hinten")


class Kontext:
    def __init__(self, fam, variante, groesse, lage, zust):
        self.familie = fam; self.variante = variante; self.groesse = groesse; self.lage = lage; self.zust = zust
        self.w, self.h = (int(x) for x in groesse.split("x"))
        self.zc = fam.lage_z.get(lage, 0.0) if lage else 0.0
        self.stufe = V.stufe(zust); self.lord_stufe = V.LORD_STUFE[zust]; self.alt = V.alt(zust)
        self.id = fam.id(variante, groesse, lage, zust)
        self.rng = np.random.default_rng(zlib.crc32(repr((fam.praefix, variante, groesse, lage, zust)).encode()))


class Teil:
    """Ergebnis eines Blocks: rahmen (Mesh, Wurzel), teile {name: (Mesh, drehpunkt_xyz)}, clips [dreh()/schiebe()],
    zerstoert_pose {teilname: (R 3x3, t)} optional (sonst Standard: Teil kippt um den Drehpunkt, sackt ab, bleibt in der Zelle), extras."""
    def __init__(self, rahmen, teile=None, clips=None, extras=None, zerstoert_pose=None, empties=None, extra_col=None):
        self.rahmen = rahmen; self.teile = teile or {}; self.clips = clips or []; self.extras = extras or {}
        self.zerstoert_pose = zerstoert_pose; self.empties = empties; self.extra_col = extra_col


def _sanft(n=5):
    ks = [i / (n - 1) for i in range(n)]; return ks, [(1 - math.cos(math.pi * k)) / 2 for k in ks]


def dreh(knoten, grad, achse="y", dauer=1.1):
    """Drehclip um die Achse des Teil-Drehpunkts, sanft an- und auslaufend (open = 0 -> grad, close zurueck)."""
    return dict(art="dreh", knoten=knoten, grad=grad, achse=achse, dauer=dauer)


def schiebe(knoten, weg, dauer=1.6):
    """Schiebeclip (Translation um weg = (dx, dy, dz) relativ zum Drehpunkt)."""
    return dict(art="schiebe", knoten=knoten, weg=tuple(weg), dauer=dauer)


def _quat(achse, a):
    s, c = math.sin(a / 2), math.cos(a / 2); return {"x": (s, 0.0, 0.0, c), "y": (0.0, s, 0.0, c), "z": (0.0, 0.0, s, c)}[achse]


def _rot(achse, a):
    c, s = math.cos(a), math.sin(a)
    return {"x": np.array([[1, 0, 0], [0, c, -s], [0, s, c]]), "y": np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]),
            "z": np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])}[achse]


def _punkte(ms):
    P = [p for d in ms.prims.values() for p in d["P"]]; return np.array(P, float) if P else np.zeros((0, 3))


def _verschmelzen(R, B):
    """Haengt alle Dreiecke/Kollisionen von B an R (gleiche Materialien teilen einen Slot)."""
    for k, v in B.prims.items():
        if k not in R.prims: R.prims[k] = v; continue
        if R.prims[k] is v: continue
        o = len(R.prims[k]["P"])
        for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(v.get(key, []))
        R.prims[k]["I"].extend([i + o for i in v["I"]])
    R.cols.extend(B.cols)


class Familie:
    def __init__(self, praefix, varianten, groessen=("1x1",), lagen=LAGEN, zustaende=V.ZUSTAENDE, tiefe=0.1, lage_z=None,
                 funktion=None, liefer="", quellen=None, id_muster="{praefix}_{variante}_{groesse}{_lage}{_zust}", container=None):
        self.praefix = praefix; self.varianten = list(varianten); self.groessen = list(groessen); self.lagen = list(lagen) if lagen else [None]
        self.zustaende = list(zustaende); self.tiefe = tiefe; self.liefer = liefer; self.quellen = quellen or []
        self.lage_z = lage_z if lage_z is not None else {"mitte": 0.0, "vorn": 0.5 - tiefe / 2, "hinten": -(0.5 - tiefe / 2)}
        self.funktion = funktion; self.id_muster = id_muster; self.container = container; self._baue = None

    def id(self, variante, groesse, lage, zust):
        return self.id_muster.format(praefix=self.praefix, variante=variante, groesse=groesse, _lage="_" + lage if lage else "",
                                     _zust="" if zust == "heil" else "_" + zust).replace("__", "_")

    def bauen(self, f):
        self._baue = f; return f

    # ------------------------------------------------------------------ ein Block
    def block(self, variante, groesse, lage, zust, out):
        k = Kontext(self, variante, groesse, lage, zust); t = self._baue(k); R = t.rahmen
        tiefe_zelle = max(1, math.ceil(self.tiefe - 1e-6)) if self.tiefe > 1 else 1
        extras = dict(block_masse=[k.w, k.h, tiefe_zelle], lage=lage, zustand=zust, verfall=k.lord_stufe, variante=variante, quellen=self.quellen)
        extras.update(t.extras)
        if zust == "zerstoert" or not t.clips:                                     # statisch: Teile an ihren Platz, in die Zelle, verschmelzen
            for pn, (B, dp) in t.teile.items():
                mk = ({}, 0)
                if zust == "zerstoert":
                    Rm, tt = (t.zerstoert_pose or {}).get(pn, (None, None)) or (None, None)
                    if Rm is None:
                        cl = next((c for c in t.clips if c["knoten"] == pn), None)
                        if cl and cl["art"] == "dreh":                             # halb offen, verkantet, Schlossseite abgesackt
                            a = math.radians(cl["grad"]) * k.rng.uniform(0.2, 0.35)
                            Rm = _rot(cl["achse"], a) @ _rot("z", -math.radians(k.rng.uniform(2.0, 3.5)))
                        else:
                            Rm = _rot("z", V.neigung(k.rng, zust))
                    B.xform(mk, Rm, dp if tt is None else tt)
                    dx, dy, dz = V.in_zelle(_punkte(B), k.w, tiefe_zelle)
                    B.xform(mk, None, (dx, dy, dz))
                else:
                    B.xform(mk, None, dp)
                _verschmelzen(R, B)
            fn = self.funktion or ("statisch" if not t.clips else "statisch")
            extras.update(funktion=fn if zust != "zerstoert" or fn != "animiert" else "statisch", clips=[])
            if self.container and zust != "zerstoert": extras["container"] = self.container
            r = write_glb(os.path.join(out, k.id + ".glb"), k.id, R, extra_col=t.extra_col, empties=t.empties, extras=extras)
            return self._zugang(k, r, R, extras)
        # animiert: Clips bauen, Schwenkraum aus allen Schluesselbildern
        ks, w = _sanft(); anims = []; lo = np.full(3, np.inf); hi = np.full(3, -np.inf); dauer = 0.0
        for cl in t.clips:
            B, dp = t.teile[cl["knoten"]]; P = _punkte(B); dauer = max(dauer, cl["dauer"]); tm = [x * cl["dauer"] for x in ks]
            if cl["art"] == "dreh":
                ang = [math.radians(cl["grad"]) * x for x in w]; q = [_quat(cl["achse"], a) for a in ang]
                anims.append(dict(name="open", node=cl["knoten"], path="rotation", times=tm, values=q))
                anims.append(dict(name="close", node=cl["knoten"], path="rotation", times=tm, values=q[::-1]))
                lagen_ = [P @ _rot(cl["achse"], a).T + dp for a in ang]
            else:
                tr = [tuple(np.asarray(dp) + np.asarray(cl["weg"]) * x) for x in w]
                anims.append(dict(name="open", node=cl["knoten"], path="translation", times=tm, values=tr))
                anims.append(dict(name="close", node=cl["knoten"], path="translation", times=tm, values=tr[::-1]))
                lagen_ = [P + np.asarray(v) for v in tr]
            for Q in lagen_:
                if len(Q): lo = np.minimum(lo, Q.min(0)); hi = np.maximum(hi, Q.max(0))
        anims = _clips_zusammen(anims)
        extras.update(funktion=self.funktion or "animiert", clips=["open", "close"], ruhelage="zu", dauer_s=round(dauer, 2),
                      schwenkraum_m=[[round(float(x), 3) for x in lo], [round(float(x), 3) for x in hi]])
        if self.container: extras["container"] = self.container
        r = write_glb(os.path.join(out, k.id + ".glb"), k.id, R, extra_col=t.extra_col, parts={n: B for n, (B, _) in t.teile.items()},
                      part_t={n: list(dp) for n, (_, dp) in t.teile.items()}, anims=anims, empties=t.empties, extras=extras)
        return self._zugang(k, r, R, extras, knoten=list(t.teile))

    def _zugang(self, k, r, R, extras, knoten=None):
        P = _punkte(R)
        z = dict(pfad="res://assets/neue_bloecke/%s/%s.glb" % (self.liefer.strip("/"), k.id) if self.liefer else None,
                 masse_m=[round(float(x), 3) for x in (P.max(0) - P.min(0))] if len(P) else None, zustand=k.zust, variante=k.variante,
                 funktion=extras.get("funktion"), quelle="; ".join(self.quellen))
        if extras.get("clips"): z["animiert"] = dict(clips=extras["clips"], knoten=knoten or [])
        if extras.get("container"): z["container"] = extras["container"]
        r["zugang"] = (k.id, z); return r

    # ------------------------------------------------------------------ ganze Familie
    def auftraege(self, varianten=None, groessen=None, lagen=None, zustaende=None, muster=False):
        vs = varianten or self.varianten; gs = groessen or self.groessen
        if muster: vs, gs = vs[:1], gs[:1]
        return [(v, g, l, z) for v in vs for g in gs for l in (lagen or self.lagen) for z in (zustaende or self.zustaende)]

    def erzeugen(self, out, auftraege, jobs=1):
        os.makedirs(out, exist_ok=True)
        if jobs > 1:
            import multiprocessing as mp
            with mp.get_context("fork").Pool(jobs) as pool: res = pool.starmap(self.block, [a + (out,) for a in auftraege])
        else:
            res = [self.block(*a, out) for a in auftraege]
        for r in res: print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
        return res

    def main(self, argv=None):
        ap = argparse.ArgumentParser(description=self.praefix)
        ap.add_argument("ausgabe"); ap.add_argument("--varianten"); ap.add_argument("--groessen"); ap.add_argument("--lagen"); ap.add_argument("--zustaende")
        ap.add_argument("--muster", action="store_true"); ap.add_argument("--jobs", type=int, default=1); ap.add_argument("--zugaenge")
        ap.add_argument("--ohne-pruefung", action="store_true")
        a = ap.parse_args(argv); sp = lambda s: s.split(",") if s else None
        res = self.erzeugen(a.ausgabe, self.auftraege(sp(a.varianten), sp(a.groessen), sp(a.lagen), sp(a.zustaende), a.muster), a.jobs)
        json.dump([{k: v for k, v in r.items() if k != "zugang"} for r in res], open(os.path.join(a.ausgabe, "familie_log.json"), "w"), indent=1)
        if a.zugaenge: zugaenge_schreiben(a.zugaenge, [r["zugang"] for r in res])
        if not a.ohne_pruefung:
            import vorab_pruefung as VP
            n, nf, fehler, hinweise = VP.pruefe(a.ausgabe)
            print("Vorabpruefung: %d GLB, %d Fehler, %d Hinweise" % (n, sum(map(len, fehler.values())), sum(map(len, hinweise.values()))))
            for t_, v in fehler.items(): print("  FEHLER %d %s z.B. %s" % (len(v), t_, v[0]))
            return 1 if fehler else 0
        return 0


def _clips_zusammen(anims):
    """Mehrere Teile je Clip (z. B. Doppelfluegel): open/close je Knoten -> ein Clip mit mehreren Kanaelen (glbbau 'kanaele')."""
    out = {}
    for an in anims:
        c = out.setdefault(an["name"], dict(name=an["name"], times=an["times"], kanaele=[]))
        c["kanaele"].append(dict(node=an["node"], path=an["path"], values=an["values"]))
        if len(an["times"]) > len(c["times"]): c["times"] = an["times"]
    return list(out.values())


def zugaenge_schreiben(pfad, eintraege):
    """Mischt (id, eintrag) in zugaenge_<bb>.json {"teile": {...}} (vorhandene IDs werden aktualisiert, andere bleiben)."""
    d = json.load(open(pfad)) if os.path.exists(pfad) else {"teile": {}}
    for i, z in eintraege: d.setdefault("teile", {})[i] = {k: v for k, v in z.items() if v is not None}
    os.makedirs(os.path.dirname(os.path.abspath(pfad)), exist_ok=True)
    json.dump(d, open(pfad, "w"), indent=1, ensure_ascii=False); print("zugaenge:", pfad, len(eintraege), "Eintraege")
