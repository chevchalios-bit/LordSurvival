"""P42 Schranken im Blockraster (Block-Bauer 2, 16.12.; Audit alte Bloecke: Kontrollpunkt-Schranke 6, Bahnuebergang 6,5 = 2,5 x 3,3 m
auf 1x1 -> Neubau im Raster; Lord-Regel 07:05 drei Lagen, 14:07 zerstoert bleibt in der Zelle; Master v19 Kap. 04d, S23).
Aufbau: Antriebsgehaeuse bzw. Lagerbock in der ERSTEN Zelle (x = -w/2 .. -w/2+1), Baum ueber die restlichen Zellen bis 5 cm vor das Ende,
Auflagestuetze in der letzten Zelle (Bahn, Kontrollpunkt). Baumachse quer (z), Baum oeffnet nach oben (85 Grad), Ruhelage zu.
Block = w Zellen breit, 1 Zelle tief, Hoehe 2 (Gehaeuse + Baum ~1,0 m; geoeffnet ragt der Baum bis w m hoch: extras schwenkraum_m).
Arten: schlagbaum (Alu-Rundbaum rot/weiss, Gehaeuse lichtgrau), parkhaus (kurzer Baum weiss mit roten Streifen, Gehaeuse anthrazit),
bahn (Bahnschranke rot/weiss mit 3 roten Leuchten, Auflagestuetze), kontrollpunkt (schwerer Kastenbaum rot/weiss, Gegengewicht, Stuetze),
hand (Handschranke: Lagerbock + Gegengewicht, Rohr rot/weiss, Vorhangschloss).
Groessen 2x1, 3x1, 4x1 (bahn auch 5x1), Name B x H (Baumachse 0,82 m, alles <= 1,02 m hoch). Lagen mitte/vorn/hinten (z = 0 / +0,38 / -0,38). Zustaende heil, _verwittert, _beschaedigt
(Baum angefahren: verbogen), _zerstoert (Baum abgebrochen, Stumpf bleibt, Rest fehlt; Gehaeuse verbeult; statisch).
Strom: braucht_strom=false (Handbetrieb), strom_info fuer den spaeteren Antrieb (Spielvertrag offen).
IDs: ls_block_schranke_<art>_<w>x1_<lage>[_zustand]"""
import zlib, os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p42"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ARTEN = ["schlagbaum", "parkhaus", "bahn", "kontrollpunkt", "hand"]
GROESSEN = {"schlagbaum": [2, 3, 4], "parkhaus": [2, 3, 4], "bahn": [2, 3, 4, 5], "kontrollpunkt": [2, 3, 4], "hand": [2, 3, 4]}
LAGEN = {"mitte": 0.0, "vorn": 0.38, "hinten": -0.38}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
YB = 0.82          # Baumachse ueber Boden


def lack(name, rgb, verw, scan="blue_metal_plate", k=2.5):
    return PH.mat(scan, k, name=name + ("_alt" if verw else ""), tint=rgb, ruhig=0.6 if not verw else 0.15, n=512, metal=0.0, flach=0.35 if not verw else 0.1,
                  rough_add=0.15, rost_von="rusty_metal_02" if verw else None, rost=0.3, rost_fein=4, rost_ton=0.6)


def mats(art, zust):
    v = zust != "heil"
    gh = {"schlagbaum": (196, 198, 194), "parkhaus": (58, 62, 66), "bahn": (190, 188, 180), "kontrollpunkt": (96, 104, 84), "hand": (60, 64, 62)}[art]
    return dict(rot=lack("ls_schranke_rot", (178, 30, 26), v), weiss=lack("ls_schranke_weiss", (232, 232, 226), v), geh=lack("ls_schranke_geh_" + art, gh, v),
                stahl=PH.mat("metal_plate_02", 2.0, name="ls_schranke_stahl" + ("_alt" if v else ""), n=256, grau=0.85, dunkel=0.9,
                             rost_von="rusty_metal_02" if v else None, rost=0.3, rost_fein=4, rost_ton=0.6),
                beton=PH.mat("concrete_wall_006", 2.0, name="ls_schranke_fundament", n=512, metal=0.0),
                lampe=PH.farbe("ls_schranke_lampe", (150, 20, 16), rough=0.3), gummi=PH.farbe("ls_schranke_gummi", (24, 24, 24), rough=0.8))


def baum(B, m, art, L, rng, knick=None, bruch=None):
    """Baum lokal: Achse bei x = 0, y = 0, Baum nach +x bis L; Gegengewicht nach -x. Streifen 0,5 m rot/weiss (Parkhaus: weiss mit kurzen roten Streifen).
    knick = (x, Winkel): ab x um Winkel nach unten/seitlich gebogen (angefahren); bruch = x: Baum endet dort mit Bruchkante."""
    Le = L if bruch is None else bruch
    def P(x):
        if knick is None or x <= knick[0]: return np.array([x, 0.0, 0.0])
        d = x - knick[0]; a = knick[1]
        return np.array([knick[0] + d * math.cos(a), -d * abs(math.sin(a)) * 0.35, d * math.sin(a)])      # angefahren: immer nach unten
    eck = art == "kontrollpunkt"
    r = {"schlagbaum": 0.045, "parkhaus": 0.04, "bahn": 0.05, "kontrollpunkt": 0.06, "hand": 0.038}[art]
    x = 0.12; k = 0
    st = 0.5 if art != "parkhaus" else 0.25
    while x < Le - 1e-3:
        x1 = min(Le, x + st)
        if art == "parkhaus": mat = m["rot"] if k % 4 == 1 else m["weiss"]
        else: mat = m["rot"] if k % 2 == 0 else m["weiss"]
        n = max(1, int((x1 - x) / 0.1))
        for i in range(n):
            a, b = P(x + (x1 - x) * i / n), P(x + (x1 - x) * (i + 1) / n)
            if eck:
                c = (a + b) / 2; mk = B.mark(); ln = float(np.linalg.norm(b - a))
                B.box(mat, -ln / 2, ln / 2, -0.07, 0.07, -0.05, 0.05, ch=0.004, col=False)
                d = (b - a) / max(ln, 1e-9); ang = math.atan2(d[2], d[0]); Ry = np.array([[math.cos(ang), 0, math.sin(ang)], [0, 1, 0], [-math.sin(ang), 0, math.cos(ang)]])
                B.xform(mk, Ry.T, tuple(c))
            else:
                B.tube(mat, a, b, r, segs=14, caps=(i == 0 and x <= 0.13) or (x1 >= Le and i == n - 1), col=False)
        x = x1; k += 1
    if bruch is not None:            # Bruchkante: gezackte Blechfetzen
        e = P(Le)
        for j in range(5):
            ang = 2 * math.pi * j / 5 + rng.uniform(0, 0.6); rr = r * 0.95
            p0 = e + np.array([0, rr * math.sin(ang), rr * math.cos(ang)])
            B.tri(m["weiss"], p0, p0 + np.array([rng.uniform(0.03, 0.08), 0.004, 0.0]), p0 + np.array([0.0, 0.0, 0.02]))
    else:
        e = P(L); B.box(m["gummi"], e[0] - 0.02, e[0] + 0.02, -r - 0.005, r + 0.005, -r - 0.005, r + 0.005, ch=0.004, col=False)     # Endkappe
    # Gegengewicht / Hebel auf der Achsseite
    gw = {"schlagbaum": 0.35, "parkhaus": 0.2, "bahn": 0.4, "kontrollpunkt": 0.55, "hand": 0.45}[art]
    B.box(m["stahl"], -gw, 0.12, -0.04, 0.04, -0.035, 0.035, ch=0.004, col=False)
    if art in ("kontrollpunkt", "hand", "bahn"):
        B.box(m["stahl"] if art != "hand" else m["beton"], -gw, -gw + 0.22, -0.12, 0.08, -0.08, 0.08, ch=0.01, col=False)
    if art == "bahn" and bruch is None:     # 3 rote Leuchten oben auf dem Baum
        for t in (0.3, 0.6, 0.9):
            c = P(L * t)
            B.tube(m["stahl"], c + np.array([0, r, 0]), c + np.array([0, r + 0.05, 0]), 0.012, segs=8, col=False)
            B.tube(m["lampe"], c + np.array([-0.06, r + 0.1, 0]), c + np.array([0.06, r + 0.1, 0]), 0.05, segs=14, col=False)
    B.cols.append(("box", (0.0, Le, -r - 0.02, r + 0.02, -max(r, 0.05) - 0.01, max(r, 0.05) + 0.01)))


def gehaeuse(M, m, art, x0, zf, rng, delle=False):
    """Antrieb in der ersten Zelle, Achse bei (xa, YB, zf). Gibt xa zurueck."""
    xa = x0 + 0.5
    if art == "hand":                                                                      # Lagerbock: Rohrstuetze + Gabel auf Fussplatte
        M.box(m["stahl"], xa - 0.12, xa + 0.12, 0.0, 0.012, zf - 0.12, zf + 0.12, ch=0.002, col=False)
        M.tube(m["geh"], (xa, 0.012, zf), (xa, YB - 0.06, zf), 0.04, segs=14, col=False)
        for s in (1, -1): M.box(m["geh"], xa - 0.05, xa + 0.05, YB - 0.08, YB + 0.06, zf + s * 0.05, zf + s * 0.062, ch=0.002, col=False)
        M.tube(m["stahl"], (xa, YB, zf - 0.075), (xa, YB, zf + 0.075), 0.012, segs=8, col=False)
        M.cols.append(("box", (xa - 0.12, xa + 0.12, 0.0, YB + 0.06, zf - 0.12, zf + 0.12)))
        return xa
    bw, bt = {"schlagbaum": (0.32, 0.30), "parkhaus": (0.3, 0.28), "bahn": (0.4, 0.36), "kontrollpunkt": (0.42, 0.4)}[art]
    hh = YB - 0.1
    M.box(m["beton"], xa - bw / 2 - 0.08, xa + bw / 2 + 0.08, 0.0, 0.06, zf - bt / 2 - 0.08, zf + bt / 2 + 0.08, ch=0.01, col=False)      # Fundament buendig
    mk = M.mark(); M.box(m["geh"], xa - bw / 2, xa + bw / 2, 0.06, hh, zf - bt / 2, zf + bt / 2, ch=0.012, col=False)
    M.box(m["geh"], xa - bw / 2 - 0.01, xa + bw / 2 + 0.01, hh, hh + 0.03, zf - bt / 2 - 0.01, zf + bt / 2 + 0.01, ch=0.006, col=False)    # Deckel
    if delle:                                                                            # verbeult: Gehaeuse leicht schief
        a = math.radians(rng.uniform(2, 4)) * (1 if rng.random() < 0.5 else -1)
        M.xform(mk, None, (-xa, 0, -zf)); M.xform(mk, np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]), (xa, 0, zf))
    for s in (1, -1):                                                                    # Lagerdeckel + Welle durch die Seitenwand
        M.tube(m["stahl"], (xa + 0.08, YB, zf + s * (bt / 2 - 0.01)), (xa + 0.08, YB, zf + s * (bt / 2 + 0.025)), 0.05, segs=16, col=False)
    M.tube(m["stahl"], (xa + 0.08, hh, zf), (xa + 0.08, YB - 0.05, zf), 0.035, segs=12, col=False)
    M.box(m["stahl"], xa - 0.06, xa + 0.06, 0.4, 0.55, zf + bt / 2, zf + bt / 2 + 0.006, ch=0.002, col=False)          # Wartungsklappe
    M.cols.append(("box", (xa - bw / 2 - 0.08, xa + bw / 2 + 0.08, 0.0, hh + 0.03, zf - bt / 2 - 0.08, zf + bt / 2 + 0.08)))
    return xa + 0.08


def stuetze(M, m, x, zf):
    M.box(m["stahl"], x - 0.1, x + 0.1, 0.0, 0.01, zf - 0.1, zf + 0.1, ch=0.002, col=False)
    M.tube(m["weiss"], (x, 0.01, zf), (x, YB - 0.1, zf), 0.035, segs=12, col=False)
    for s in (1, -1): M.box(m["stahl"], x - 0.04, x + 0.04, YB - 0.12, YB - 0.02, zf + s * 0.07, zf + s * 0.08, ch=0.002, col=False)      # Gabel
    M.box(m["gummi"], x - 0.04, x + 0.04, YB - 0.13, YB - 0.11, zf - 0.07, zf + 0.07, ch=0.002, col=False)
    M.cols.append(("box", (x - 0.1, x + 0.1, 0.0, YB - 0.02, zf - 0.1, zf + 0.1)))


HALB = {"hand": 0.12, "schlagbaum": 0.23, "parkhaus": 0.22, "bahn": 0.26, "kontrollpunkt": 0.28}   # halbe Fundamenttiefe je Art


def baue(art, w, lage, zust, out):
    # Lage vorn/hinten = Fundament buendig an der Zellkante (Vorabpruefung: Ueberstand <= 0,02 m)
    zf = 0.0 if lage == "mitte" else (1 if lage == "vorn" else -1) * (0.5 - HALB[art] - 0.005)
    nm = "ls_block_schranke_%s_%dx1_%s%s" % (art, w, lage, "" if zust == "heil" else "_" + zust)   # B x H (flaches Linienelement, BB1 16.12.; Hoehe 1 Zelle)
    rng = np.random.default_rng(zlib.crc32(repr((art, w, lage, zust)).encode()))
    m = mats(art, zust); M = Mesh()
    xa = gehaeuse(M, m, art, -w / 2, zf, rng, delle=zust == "zerstoert")
    L = w / 2 - 0.06 - xa
    if art in ("bahn", "kontrollpunkt"): stuetze(M, m, w / 2 - 0.35, zf)
    B = Mesh()
    knick = (rng.uniform(0.45, 0.7) * L, math.radians(rng.uniform(7, 12)) * (1 if rng.random() < 0.5 else -1)) if zust == "beschaedigt" else None
    bruch = rng.uniform(0.35, 0.55) * L if zust == "zerstoert" else None
    baum(B, m, art, L, rng, knick=knick, bruch=bruch)
    extras = dict(block_masse=[w, 1, 1], lage=lage, zustand=zust, variante=art, form="schranke_%dx1" % w, braucht_strom=art != "hand",
                  strom_fallback="von_hand" if art != "hand" else "keiner", verbrauch_w=250 if art != "hand" else 0, schwenkraum_m=round(YB + L, 2),
                  quellen=["Poly Haven CC0: blue_metal_plate (Lack), metal_plate_02, rusty_metal_02, concrete_wall_006"])
    if zust == "zerstoert":       # Baum abgebrochen: Stumpf haengt leicht durch, Rest fehlt (bleibt in der Zelle)
        a = math.radians(rng.uniform(4, 9)); Rz = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1]])
        B.xform(({}, 0), Rz, (xa, YB, zf))
        for k, d in B.prims.items():
            if k in M.prims:
                o = len(M.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): M.prims[k].setdefault(key, []).extend(d.get(key, []))
                M.prims[k]["I"].extend([i + o for i in d["I"]])
            else: M.prims[k] = d
        M.cols.append(("box", (xa, xa + bruch, YB - 0.2, YB + 0.08, zf - 0.08, zf + 0.08)))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Baum abgebrochen, Stumpf haengt durch, Gehaeuse verbeult"))
    os.environ["LS_COLNAME"] = "-col"
    T = 3.0 if art != "parkhaus" else 1.5; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [math.radians(85) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, 0.0, math.sin(a / 2), math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xa, YB, zf]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen_hoch",
                                 durchfahrt_m=round(L - (0.35 if art in ("bahn", "kontrollpunkt") else 0.0), 2)))


if __name__ == "__main__":
    vs = _arg(2, ARTEN); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE); log = []
    for v in vs:
        ws = [int(x) for x in _arg(3, [str(g) for g in GROESSEN[v]]) if int(x) in GROESSEN[v]]
        for w in ws:
            for l in ls:
                for z in zs:
                    r = baue(v, w, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p42_log.json"), "w"), indent=1)
