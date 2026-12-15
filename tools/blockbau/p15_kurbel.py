"""P15: Handkurbel fuer Tore (Lord 15.12.): Eigenbau mit Welle, Kurbelarm, Griff (Zylinder parallel zur Welle 0,12 m lang, 3 cm dick), Wandkasten mit Getriebe.
Knoten: ls_crank_pivot (dreht um +Z, Kind: ls_crank_grip), ls_crank_hold (fest, zweite Hand). Clip 'crank_turn' = 360 Grad im Uhrzeigersinn (von +Z gesehen) in 1,0 s.
Standard: Welle horizontal aus der Wand (+Z), Mittelpunkt 1,10 m ueber Boden, Griffkreis-Radius 0,25 m."""
import sys, os, math
sys.argv = [sys.argv[0]]
import numpy as np
from glbbau import Mat, Mesh, write_glb
import p2_ausstattung as p2
import p1_vordach_stuetzen as p1
from p2_ausstattung import LGEH, fertig
OUT = r"I:\LordSurvival\_neue_bloecke\welle31_kurbel\glb"; p2.OUT = OUT
ROST = p1.ST_ROST; ST = p1.ST
H = 1.10; R = 0.25


def rz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def kurbel(name, gross=False, verbogen=False):
    m = Mesh(); pv = Mesh()
    pw, ph, gx, gz = (0.24, 0.50, 0.19, 0.16) if gross else (0.17, 0.40, 0.12, 0.09)
    zt = 0.19 if gross else 0.165
    m.box(LGEH, -pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03, ch=0.006)                                 # Wandplatte
    for sx in (-1, 1):
        for sy in (-1, 1): m.tube(ROST, (sx * (pw - 0.035), H + sy * (ph / 2 - 0.035), 0.03), (sx * (pw - 0.035), H + sy * (ph / 2 - 0.035), 0.045), 0.014, segs=8, col=False)
    ox = 0.02 if verbogen else 0.0
    m.box(LGEH, -gx + ox, gx + ox, H - gx * 0.95, H + gx * 0.95, 0.03, 0.03 + gz, ch=0.012)               # Getriebekasten
    m.tube(ST, (ox, H, 0.03 + gz), (ox, H, zt - 0.02), 0.05, segs=16, col=False)                       # Lagerbuchse
    m.tube(ROST, (ox, H, zt - 0.02), (ox, H, zt), 0.032, segs=14, col=False)                          # Wellenstumpf
    if gross:
        for k in range(14):                                                                          # sichtbares Zahnrad oben links
            a = 2 * math.pi * k / 14; cx, cy = -0.12 + 0.105 * math.cos(a), H + 0.22 + 0.105 * math.sin(a)
            m.box(ST, cx - 0.012, cx + 0.012, cy - 0.012, cy + 0.012, 0.045, 0.075, ch=0.002, col=False)
        m.tube(ST, (-0.12, H + 0.22, 0.045), (-0.12, H + 0.22, 0.075), 0.09, segs=18, col=False)
        for sx in (-1, 1): m.box(LGEH, sx * (pw - 0.03) - 0.012, sx * (pw - 0.03) + 0.012, H - ph / 2, H + ph / 2, 0.03, 0.12, ch=0.004, col=False)
    hx = -(gx + 0.1)
    m.box(LGEH, hx - 0.012, hx + 0.012, H - 0.09, H + 0.09, 0.03, 0.14, ch=0.003, col=False)                # fester Haltegriff
    m.tube(ST, (hx, H - 0.09, 0.14), (hx, H + 0.09, 0.14), 0.014, segs=8, col=False)
    m.cols.append(("box", (-pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03 + gz)))
    # drehender Teil (Ursprung = Wellenmittelpunkt)
    pv.tube(ST, (0, 0, 0.0), (0, 0, 0.05), 0.04, segs=16, col=False)
    mk = pv.mark()
    pv.box(ROST, 0.0, 0.17 if verbogen else R + 0.015, -0.014, 0.014, 0.012, 0.04, ch=0.004, col=False)
    gp = np.array([R, 0.0, 0.08])
    if verbogen:
        mk2 = pv.mark()
        pv.box(ROST, 0.15, 0.27, -0.014, 0.014, 0.012, 0.04, ch=0.004, col=False)
        pv.tube(ST, (0.255, 0, 0.012), (0.255, 0, 0.14), 0.015, segs=10, col=False)
        pv.tube(ST, (0.255, 0, 0.14), (0.255, 0, 0.152), 0.022, segs=10, col=False)
        ang = math.radians(14); p = np.array([0.15, 0, 0]); Rm = rz(ang); pv.xform(mk2, Rm, tuple(p - Rm @ p))
        gp = Rm @ (np.array([0.255, 0, 0.08]) - p) + p
    else:
        pv.tube(ST, (R, 0, 0.012), (R, 0, 0.14), 0.015, segs=10, col=False)                           # Griff 0,12 lang / 3 cm dick, parallel zur Welle
        pv.tube(ST, (R, 0, 0.14), (R, 0, 0.152), 0.022, segs=10, col=False)                           # Endscheibe
    pv.tube(ST, (0, 0, 0.05), (0, 0, 0.06), 0.022, segs=10, col=False)
    kw = []; n = 8
    for i in range(n + 1):
        a = -2 * math.pi * i / n; kw.append([0, 0, math.sin(a / 2), math.cos(a / 2)])          # Uhrzeigersinn von +Z gesehen
    empties = [dict(name="ls_crank_grip", parent="ls_crank_pivot", t=[round(float(v), 4) for v in gp], extras=dict(griff_radius_m=R, griff_laenge_m=0.12, griff_dicke_m=0.03)),
               dict(name="ls_crank_hold", parent="ls_crank_pivot_root", t=[hx, H, 0.14], extras=dict(art="zweite_hand"))]
    # ls_crank_hold haengt an der Wurzel (fest), nicht am Pivot
    empties[1]["parent"] = name
    anims = [dict(name="crank_turn", node="ls_crank_pivot", path="rotation", times=[i / n for i in range(n + 1)], values=kw)]
    extras = dict(art="tor_handkurbel", wellen_achse="+Z", mittelpunkt_hoehe_m=H, griff_radius_m=R, drehrichtung_auf="uhrzeigersinn", zustand="verbogen" if verbogen else "intakt",
                  clip="crank_turn", clip_dauer_s=1.0, braucht_strom=False)
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts={"ls_crank_pivot": pv}, part_t={"ls_crank_pivot": (ox, H, zt)}, anims=anims, empties=empties, extras=extras)
    p2.log.append(r); print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)


for g in (False, True):
    for v in (False, True):
        kurbel("ls_block_tor_handkurbel_%s%s_1x1" % ("gross" if g else "klein", "_verbogen" if v else ""), g, v)
