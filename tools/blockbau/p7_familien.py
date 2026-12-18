"""Paket P7 (Block-Bauer 15.12.2026): gebaeudeuebergreifende Familien, einmal gebaut (Fehlliste Batch 2/3):
Reihen-Theken-Modul (Baeckerei/Apotheke/Bank/Metzger/Kasse/Annahme), Diner-Theke + Hocker + Sitznische, Kreide-Aufsteller, Wegweiser,
Kuehlraum (Isotuer/Wand), Vollblock-Wandsets (Fliese/Putz/Klinker/Holz/Beton), Erker/Gaube/Dachfenster, Fachwerk, Dusche/Spind, Lichterkette/Laterne.
Konvention wie P1-P6: Ursprung unten Mitte, Wand/Rueckseite bei z=0 (Theken: Rueckseite z=0, Kundenseite +Z), Front +Z, 1 Einheit = 1 m, keine Emission.
Aufruf: python p7_familien.py [ausgabeordner] [A B C D]"""
import math, sys, os, json
import numpy as np
from glbbau import Mat, Mesh, write_glb
import p1_vordach_stuetzen as p1
import p2_ausstattung as p2
ST, ST_GRAU, DICHT = p1.ST, p1.ST_GRAU, p1.DICHT
flat, rot_x, rot_y, rot_z, alles, anhaengen = None, p2.rot_x, p2.rot_y, p2.rot_z, p2.alles, p2.anhaengen
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle17_p7_familien\glb")
log = []


def fertig(name, m, **kw):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, **kw); log.append(r)
    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)


def farbe(name, rgb, rough=0.8, metal=0.0, seed=1, verw=True):
    return Mat(name, name, custom=p2.flach_textur(tuple(rgb), (), (0, 0, 0), None, W=256, H=256, verwittert=verw, seed=seed), metal=metal, rough=rough)


GLAS = Mat("ls_glas_klar", "acrylglas_klar_verblasst", metal=0.0, alpha=0.4, double=True)
GLAS_PANZER = Mat("ls_glas_panzer", "acrylglas_klar_verblasst", tint=(0.6, 0.75, 0.7), tag="farbe", metal=0.0, alpha=0.5, double=True)
HOLZ = Mat("ls_holz_dunkel", "amt_holzvertaefelung_dunkel", metal=0.0)
BETON = Mat("ls_beton", "jva_sichtbeton_schalung", metal=0.0)
FLIESE = Mat("ls_fliese_weiss", "klinik_wandfliesen_weiss_alt", metal=0.0)
FLIESE_G = Mat("ls_fliese_gruen", "klinik_wandfliesen_weiss_alt", tint=(0.55, 0.75, 0.62), tag="farbe", metal=0.0)
TERRAZZO = Mat("ls_terrazzo", "amt_terrazzo_boden", metal=0.0)
PUTZ_G = Mat("ls_putz_grau", "amt_fassadenputz_hellgrau", metal=0.0)
PUTZ_O = Mat("ls_putz_ocker", "altbau_fassade_putz_ocker", metal=0.0)
PUTZ_L = Mat("ls_putz_laden", "altbau_fassade_putz_grau_laden", metal=0.0)
KLINKER = Mat("ls_klinker", "industrie_klinker_rotbraun", metal=0.0)
KALK = Mat("ls_kalkputz", "kirche_innenputz_kalk", metal=0.0)
DACH = Mat("ls_dachziegel", "dachziegel_ton_verwittert", metal=0.0, double=True)
CHROM = Mat("ls_chrom_matt", "stahl_verzinkt_rostadern", tint=(0.85, 0.87, 0.9), tag="farbe", metal=1.0, rough=0.45)
HELLBLECH = Mat("ls_isopaneel", "amt_fassadenputz_hellgrau", tint=(0.92, 0.94, 0.95), metal=0.0, rough=0.7)
VINYL_ROT = farbe("ls_vinyl_rot", (140, 30, 30), rough=0.55, seed=4)
VINYL_PETROL = farbe("ls_vinyl_petrol", (40, 100, 105), rough=0.55, seed=5)
SPIND_GRUEN = farbe("ls_spind_gruen", (70, 105, 80), rough=0.6, metal=0.4, seed=6)
SPIND_GRAU = farbe("ls_spind_grau", (115, 120, 125), rough=0.6, metal=0.4, seed=7)
BALKEN = farbe("ls_fachwerk_balken", (55, 38, 28), rough=0.9, seed=8)
KABEL = farbe("ls_kabel_schwarz", (25, 25, 25), rough=0.7, seed=9)
GLUEHBIRNE = Mat("ls_gluehbirne", "acrylglas_klar_verblasst", tint=(0.9, 0.85, 0.6), tag="farbe", metal=0.0, alpha=0.7, double=True)


# ===== A: Theken-Modul (Reihenmoebel 1,00 m) =====
STILE = {
    "baeckerei_glas": dict(korpus=PUTZ_L, platte=TERRAZZO, aufsatz="glas", hoehe=1.1),
    "apotheke_hv": dict(korpus=HOLZ, platte=PUTZ_G, aufsatz="glas_niedrig", hoehe=1.0),
    "bank_panzerglas": dict(korpus=PUTZ_G, platte=HOLZ, aufsatz="panzer", hoehe=1.05),
    "metzger_vitrine": dict(korpus=FLIESE, platte=CHROM, aufsatz="glas", hoehe=1.05),
    "kasse": dict(korpus=KLINKER, platte=HOLZ, aufsatz="keiner", hoehe=1.0),
    "annahme": dict(korpus=BETON, platte=ST_GRAU, aufsatz="keiner", hoehe=1.1),
}


def theke(name, stil, form, zust="sauber"):
    s = STILE[stil]; h = s["hoehe"]; m = Mesh(); T = 0.7; gl = GLAS_PANZER if s["aufsatz"] == "panzer" else GLAS
    def gerade(x0, x1, ende_re=False, ende_li=False):
        m.box(s["korpus"], x0, x1, 0.1, h - 0.05, 0.0, T, ch=0.008)
        m.box(DICHT, x0 + 0.01, x1 - 0.01, 0.0, 0.1, 0.0, T - 0.06, ch=0.002)            # zurueckgesetzter Sockel (Fussraum)
        m.box(HOLZ if s["korpus"] is not HOLZ else PUTZ_G, x0, x1, 0.1, 0.13, T - 0.005, T + 0.02, ch=0.004, col=False)   # Sockelleiste
        rahmen = HOLZ if s["korpus"] is not HOLZ else PUTZ_G
        n_f = max(1, int(round((x1 - x0) / 0.5)))
        for k in range(n_f):                                                             # Fuellungen mit aufgesetztem Rahmen, Griffen
            fx0 = x0 + 0.05 + k * (x1 - x0 - 0.1) / n_f; fx1 = x0 + 0.05 + (k + 1) * (x1 - x0 - 0.1) / n_f - 0.02
            for (a0, a1, b0, b1) in ((fx0, fx1, 0.2, 0.235), (fx0, fx1, h - 0.14, h - 0.105), (fx0, fx0 + 0.035, 0.2, h - 0.105), (fx1 - 0.035, fx1, 0.2, h - 0.105)):
                m.box(rahmen, a0, a1, b0, b1, T, T + 0.018, ch=0.003, col=False)
            m.tube(CHROM, ((fx0 + fx1) / 2 - 0.06, h * 0.55, T + 0.03), ((fx0 + fx1) / 2 + 0.06, h * 0.55, T + 0.03), 0.009, segs=8, col=False)
            for gx in ((fx0 + fx1) / 2 - 0.06, (fx0 + fx1) / 2 + 0.06): m.tube(CHROM, (gx, h * 0.55, T + 0.018), (gx, h * 0.55, T + 0.03), 0.007, segs=6, col=False)
        m.box(rahmen, x0 - 0.005, x0 + 0.04, 0.1, h - 0.05, T - 0.005, T + 0.02, ch=0.003, col=False)   # Eckpfosten (Rahmenholz)
        m.box(rahmen, x1 - 0.04, x1 + 0.005, 0.1, h - 0.05, T - 0.005, T + 0.02, ch=0.003, col=False)
        m.box(s["platte"], x0 - 0.01, x1 + 0.01, h - 0.05, h, -0.01, T + 0.06, ch=0.012)  # Arbeitsplatte mit Fase
        m.box(CHROM, x0 - 0.011, x1 + 0.011, h - 0.045, h - 0.03, T + 0.058, T + 0.062, ch=0.001, col=False)   # Kantenschutzleiste
        m.box(DICHT, x0 + 0.02, x1 - 0.02, 0.3, 0.34, 0.0, 0.03, ch=0.0, col=False)
        a = s["aufsatz"]
        if a != "keiner" and zust == "sauber":
            top = {"glas": h + 0.42, "glas_niedrig": h + 0.3, "panzer": h + 0.55}[a]
            m.box(gl, x0 + 0.02, x1 - 0.02, h + 0.1, top, T - 0.05, T - 0.035, ch=0.0, col=(a == "panzer"))
            for x in (x0 + 0.02, x1 - 0.04):
                m.box(CHROM, x, x + 0.02, h, top + 0.02, T - 0.06, T - 0.02, ch=0.003, col=False)
            m.box(CHROM, x0 + 0.02, x1 - 0.02, top, top + 0.02, T - 0.06, T - 0.02, ch=0.003, col=False)
        elif a != "keiner" and zust != "sauber":   # zerbrochen: nur Rahmen und Scherbenrest unten
            m.box(CHROM, x0 + 0.02, x0 + 0.04, h, h + 0.42, T - 0.06, T - 0.02, ch=0.003, col=False)
            m.box(CHROM, x1 - 0.04, x1 - 0.02, h, h + 0.3, T - 0.06, T - 0.02, ch=0.003, col=False)
            m.box(gl, x0 + 0.04, x1 - 0.04, h, h + 0.06, T - 0.05, T - 0.035, ch=0.0, col=False)
            m.box(gl, x0 + 0.1, x0 + 0.25, h + 0.01, h + 0.025, T - 0.2, T - 0.05, ch=0.0, col=False)  # Scherbe auf der Platte
        if ende_re: m.box(s["korpus"], x1 - 0.04, x1, h - 0.05, h + 0.0, 0.0, T, ch=0.002, col=False)
    if form == "gerade":
        gerade(-0.5, 0.5)
    elif form == "ende":
        gerade(-0.5, 0.5, ende_re=True)
        m.box(s["korpus"], 0.5, 0.54, 0.0, h, 0.0, T + 0.04, ch=0.004)           # Stirnwange
    elif form == "ecke":   # Innenwinkel: Schenkel entlang x und Schenkel nach hinten (-z) an der Rueckseite? -> Ecke nach +Z
        gerade(-0.5, 0.5)
        m.box(s["korpus"], -0.5, -0.5 + T, 0.0, h - 0.05, T, 1.0, ch=0.008)
        m.box(s["platte"], -0.51, -0.5 + T + 0.06, h - 0.05, h, T, 1.0, ch=0.006)
    elif form == "klappe":   # Durchgangsklappe: Platte hochgeklappt (offen) an Scharnier hinten
        m.box(s["korpus"], -0.5, -0.4, 0.0, h - 0.05, 0.0, T, ch=0.008); m.box(s["korpus"], 0.4, 0.5, 0.0, h - 0.05, 0.0, T, ch=0.008)
        m.box(s["platte"], -0.51, -0.39, h - 0.05, h, -0.01, T + 0.06, ch=0.006); m.box(s["platte"], 0.39, 0.51, h - 0.05, h, -0.01, T + 0.06, ch=0.006)
        mk = m.mark(); m.box(s["platte"], -0.4, 0.4, 0.0, 0.05, 0.0, T + 0.06, ch=0.004, col=False)
        ang = -1.2 if zust == "sauber" else -0.5
        m.xform(mk, rot_x(ang), (0, h, 0.0))
        for x in (-0.38, 0.38): m.tube(CHROM, (x, h - 0.02, 0.02), (x, h - 0.02, 0.1), 0.012, segs=8, col=False)
    fertig(name, m)


# ===== B: Diner =====
def diner_theke(name, form):
    m = Mesh(); h = 1.0; T = 0.65
    x0, x1 = -0.5, 0.5
    m.box(CHROM, x0, x1, 0.0, 0.08, 0.05, T - 0.05, ch=0.004, col=False)
    m.box(VINYL_ROT, x0, x1, 0.08, h - 0.05, 0.0, T, ch=0.01)
    for y in (0.35, 0.7):
        m.box(CHROM, x0, x1, y, y + 0.025, T, T + 0.012, ch=0.003, col=False)
    m.box(CHROM, x0, x1, h - 0.05, h, -0.01, T + 0.08, ch=0.006)
    m.box(CHROM, x0, x1, 0.18, 0.2, T + 0.1, T + 0.2, ch=0.002, col=False)    # Fussstange
    for x in (x0 + 0.05, x1 - 0.05): m.tube(CHROM, (x, 0.0, T + 0.15), (x, 0.2, T + 0.15), 0.015, segs=8, col=False)
    if form == "ecke":
        m.box(VINYL_ROT, x0, x0 + T, 0.08, h - 0.05, T, 1.0, ch=0.01); m.box(CHROM, x0 - 0.01, x0 + T + 0.08, h - 0.05, h, T, 1.0, ch=0.006)
    if form == "ende": m.box(CHROM, x1, x1 + 0.03, 0.0, h, 0.0, T + 0.08, ch=0.004)
    fertig(name, m)


def hocker(name, zust="drehbar"):
    m = Mesh()
    m.box(CHROM, -0.16, 0.16, 0.0, 0.025, -0.16, 0.16, ch=0.01, col=False)
    m.tube(CHROM, (0, 0.02, 0), (0, 0.6, 0), 0.03, segs=10, col=True)
    m.tube(VINYL_ROT, (0, 0.6, 0), (0, 0.68, 0), 0.19, segs=16, col=True)
    m.tube(CHROM, (0, 0.59, 0), (0, 0.6, 0), 0.2, segs=16, col=False)
    if zust == "umgekippt":
        m.xform(alles(m), rot_x(1.45), (0, 0.2, 0)); m.auf_boden()
    fertig(name, m)


def sitznische(name, zust="intakt"):
    m = Mesh()   # Bank 2 m (x) x 0,6 tief; Rueckenlehne an z=0, Sitz nach +z
    m.box(VINYL_ROT, -1.0, 1.0, 0.0, 0.42, 0.0, 0.55, ch=0.02)
    m.box(VINYL_ROT, -1.0, 1.0, 0.42, 1.05, 0.0, 0.14, ch=0.025)
    for x in (-1.0, 0.98): m.box(CHROM, x, x + 0.02, 0.0, 1.1, 0.0, 0.58, ch=0.004, col=False)
    m.box(CHROM, -1.0, 1.0, 1.04, 1.08, 0.0, 0.14, ch=0.004, col=False)
    if zust == "aufgeschlitzt":
        m.box(KALK, -0.5, -0.1, 0.43, 0.5, 0.1, 0.35, ch=0.02, col=False)   # Schaumstoff
    fertig(name, m)


# ===== C: Aufsteller, Wegweiser =====
def kreide_aufsteller(name, text, zust="steht"):
    tafel = p2.schild_mat("ls_kreidetafel_motiv", (38, 48, 42), text, (225, 225, 215), rand=(120, 85, 50), seed=11, W=420, H=560)
    m = Mesh()
    mk0 = m.mark()
    for sx in (-1, 1):   # Beine
        m.box(HOLZ, sx * 0.27 - 0.02, sx * 0.27 + 0.02, 0.0, 1.0, 0.0, 0.04, ch=0.004, col=False)
    m.box(tafel, -0.28, 0.28, 0.3, 0.95, 0.04, 0.06, ch=0.0, col=False)
    m.box(HOLZ, -0.3, 0.3, 0.28, 0.97, 0.03, 0.04, ch=0.004, col=True)
    m.box(HOLZ, -0.3, 0.3, 0.28, 0.31, 0.04, 0.07, ch=0.003, col=False)
    # hinteres Bein (Stuetze)
    mk = m.mark(); m.box(HOLZ, -0.03, 0.03, 0.0, 0.95, -0.02, 0.01, ch=0.004, col=False)
    m.xform(mk, rot_x(-0.42), (0, 0.0, 0.0))
    m.cols.append(("box", (-0.3, 0.3, 0.0, 1.0, -0.3, 0.1)))
    if zust == "umgefallen":
        m.xform(mk0, rot_x(-1.5), (0, 0.04, 0.0)); m.auf_boden()
    fertig(name, m)


def wegweiser(name, zeilen, zust="intakt"):
    tafel = p2.schild_mat("ls_wegweiser_motiv", (30, 70, 140), zeilen, (240, 240, 235), rand=(240, 240, 235), seed=12, W=768, H=512)
    m = Mesh()
    for x in (-0.9, 0.9): m.box(ST_GRAU, x - 0.05, x + 0.05, 0.0, 3.2, -0.05, 0.05, ch=0.005)
    m.box(ST_GRAU, -1.0, 1.0, 1.1, 3.1, 0.05, 0.085, ch=0.01)
    m.box(tafel, -0.95, 0.95, 1.15, 3.05, 0.085, 0.088, ch=0.0, col=False)
    for x in (-0.9, 0.9):
        for y in (1.3, 2.9): m.tube(ST, (x, y, 0.088), (x, y, 0.1), 0.014, segs=6, col=False)
    if zust == "schief": m.xform(alles(m), rot_z(0.07)); m.auf_boden()
    if zust == "umgeknickt":
        m.xform(alles(m), rot_x(-1.4)); m.auf_boden()
    fertig(name, m)


def wegweiser_pfosten(name):
    m = Mesh(); m.box(ST_GRAU, -0.05, 0.05, 0.0, 3.2, -0.05, 0.05, ch=0.005); m.box(ST_GRAU, -0.15, 0.15, 0.0, 0.03, -0.15, 0.15, ch=0.004, col=False)
    fertig(name, m)


# ===== D: Kuehlraum + Vollblock-Wandsets =====
def kuehlraum_tuer(name, zust="zu"):
    m = Mesh()
    m.box(CHROM, -1.0, -0.9, 0.0, 2.1, -0.06, 0.12, ch=0.004); m.box(CHROM, 0.9, 1.0, 0.0, 2.1, -0.06, 0.12, ch=0.004); m.box(CHROM, -1.0, 1.0, 2.0, 2.1, -0.06, 0.12, ch=0.004)
    blatt = Mesh(); blatt.box(HELLBLECH, -0.9, 0.9, 0.02, 2.0, -0.04, 0.08, ch=0.01)
    blatt.box(DICHT, -0.9, 0.9, 0.0, 0.03, -0.04, 0.08, ch=0.0, col=False)
    blatt.box(CHROM, 0.55, 0.62, 0.9, 1.3, 0.08, 0.14, ch=0.004, col=False); blatt.box(CHROM, 0.55, 0.85, 1.05, 1.15, 0.12, 0.15, ch=0.004, col=False)
    blatt.box(ST_GRAU, 0.65, 0.78, 1.08, 1.1, 0.15, 0.17, ch=0.0, col=False)
    if zust == "zu":
        fertig(name, m, parts={"blatt": blatt}, anims=[dict(name="open", node="blatt", times=[0, 1.0], values=[(0, 0, 0), (1.7, 0, 0)]),
                                                  dict(name="close", node="blatt", times=[0, 1.0], values=[(0, 0, 0), (1.7, 0, 0)][::-1])])   # close = zeitgespiegeltes open (Master v19 13d, Tuerknoten-Entscheidung)
    else:
        mk = blatt.mark(); blatt.xform(({k: 0 for k in blatt.prims}, 0), rot_y(-1.2), (-0.9, 0.0, 0.04) if False else (0, 0, 0))
        anhaengen(m, blatt); fertig(name, m)


def kuehlraum_wand(name, form):
    m = Mesh(); w = 1.0; h = 3.0
    if form == "gerade":
        m.box(HELLBLECH, -0.5, 0.5, 0.0, h, 0.0, 0.1, ch=0.006)
        for x in (-0.5, 0.5): m.box(CHROM, x - 0.005, x + 0.005, 0.0, h, 0.0, 0.1, ch=0.0, col=False)
    elif form == "ecke":
        m.box(HELLBLECH, -0.5, 0.5, 0.0, h, 0.0, 0.1, ch=0.006); m.box(HELLBLECH, -0.5, -0.4, 0.0, h, 0.1, 1.0, ch=0.006)
        m.box(CHROM, -0.52, -0.48, 0.0, h, 0.0, 0.04, ch=0.0, col=False)
    else:   # sockelprofil
        m.box(HELLBLECH, -0.5, 0.5, 0.0, h, 0.0, 0.1, ch=0.006); m.box(CHROM, -0.5, 0.5, 0.0, 0.12, 0.1, 0.13, ch=0.004, col=False)
    fertig(name, m)


VOLLBLOCK = {"fliese_weiss": FLIESE, "fliese_gruen": FLIESE_G, "putz_grau": PUTZ_G, "putz_ocker": PUTZ_O, "klinker": KLINKER, "holz": HOLZ, "beton": BETON, "kalk": KALK}


def vollblock(name, mat, form):
    m = Mesh()
    if form == "voll": m.box(mat, -0.5, 0.5, 0.0, 1.0, -0.5, 0.5, ch=0.0)
    elif form == "ende":   # mit Kante/Abschlussprofil an Oberkante
        m.box(mat, -0.5, 0.5, 0.0, 0.96, -0.5, 0.5, ch=0.0); m.box(CHROM, -0.5, 0.5, 0.96, 1.0, -0.5, 0.5, ch=0.004, col=False)
    elif form == "ecke":   # abgeschrägte Aussenkante
        m.prism_y(mat, [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.3), (0.3, 0.5), (-0.5, 0.5)], 0.0, 1.0)
    elif form == "boden":
        m.box(mat, -0.5, 0.5, 0.0, 0.05, -0.5, 0.5, ch=0.0)
    elif form == "sockel":
        m.box(mat, -0.5, 0.5, 0.0, 1.0, 0.0, 0.5, ch=0.0); m.box(CHROM, -0.5, 0.5, 0.0, 0.1, -0.02, 0.0, ch=0.0, col=False)
    fertig(name, m)


# ===== E: Erker / Gaube / Fachwerk =====
def erker(name, mat, zust="intakt"):
    m = Mesh(); B = 3.0; H = 2.2; D = 0.7
    pts = [(-B / 2, 0.0), (-B / 2 + 0.5, D), (B / 2 - 0.5, D), (B / 2, 0.0)]
    m.prism_y(mat, pts, 0.0, 0.25, ch=0.0)               # Sockel
    for i in range(3):
        a, b = pts[i], pts[i + 1]
        p0 = np.array([a[0], 0, a[1]]); p1 = np.array([b[0], 0, b[1]]); n = np.cross(p1 - p0, [0, 1, 0]); n = n / np.linalg.norm(n) * 0.04
        n = -n if n[2] < 0 else n
        for sy in (0.25, 2.05):
            m.box(HOLZ, min(a[0], b[0]), max(a[0], b[0]), sy, sy + 0.05, min(a[1], b[1]), max(a[1], b[1]) + 0.02, ch=0.003, col=False) if i == 1 else None
        # Glas + Rahmen je Seite
        mid = (p0 + p1) / 2
        if zust == "intakt" or i != 1:
            m.quad(GLAS, p0 + [0, 0.35, 0], p1 + [0, 0.35, 0], p1 + [0, 2.0, 0], p0 + [0, 2.0, 0], hint=np.array([n[0], 0, n[2]]))
        for p in (p0, p1): m.tube(HOLZ, p + [0, 0.25, 0], p + [0, 2.1, 0], 0.035, segs=6, col=(i == 0 and p is p0))
    m.prism_y(DACH, [(-B / 2 - 0.05, -0.0), (-B / 2 + 0.45, D + 0.08), (B / 2 - 0.45, D + 0.08), (B / 2 + 0.05, -0.0)], 2.1, 2.25)
    m.cols.append(("box", (-B / 2, B / 2, 0.0, 2.25, 0.0, D)))
    fertig(name, m)


def gaube(name, form):
    m = Mesh()
    if form == "satteldach":   # Breite 1,4, Tiefe 1,3 (auf Dachflaeche aufgesetzt)
        m.box(PUTZ_L, -0.7, 0.7, 0.0, 1.2, 0.0, 1.3, ch=0.006, col=True)
        m.box(HOLZ, -0.4, 0.4, 0.35, 1.0, 1.3, 1.34, ch=0.003, col=False); m.box(GLAS, -0.36, 0.36, 0.39, 0.96, 1.31, 1.32, ch=0.0, col=False)
        m.poly(DACH, [np.array(p) for p in [(-0.8, 1.2, -0.0), (-0.8, 1.2, 1.4), (0, 1.75, 1.4), (0, 1.75, 0.0)]], hint=np.array([-1, 1, 0.]))
        m.poly(DACH, [np.array(p) for p in [(0.8, 1.2, -0.0), (0.8, 1.2, 1.4), (0, 1.75, 1.4), (0, 1.75, 0.0)]], hint=np.array([1, 1, 0.]))
        m.tri(PUTZ_L, (-0.7, 1.2, 1.3), (0.7, 1.2, 1.3), (0, 1.7, 1.3), hint=np.array([0, 0, 1.]))
    else:   # schleppgaube
        m.box(PUTZ_L, -0.9, 0.9, 0.0, 1.1, 0.0, 1.2, ch=0.006, col=True)
        m.box(HOLZ, -0.7, 0.7, 0.3, 0.95, 1.2, 1.24, ch=0.003, col=False); m.box(GLAS, -0.66, 0.66, 0.34, 0.91, 1.21, 1.22, ch=0.0, col=False)
        m.poly(DACH, [np.array(p) for p in [(-1.0, 1.1, 0.0), (1.0, 1.1, 0.0), (1.0, 1.25, 1.35), (-1.0, 1.25, 1.35)]], hint=np.array([0, 1, 0.5]))
    fertig(name, m)


def dachfenster(name, zust="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.39, 0.39, 0.0, 0.04, -0.58, 0.58, ch=0.004, col=True)
    m.box(ST_GRAU, -0.33, -0.31, 0.04, 0.07, -0.52, 0.52, ch=0.0, col=False); m.box(ST_GRAU, 0.31, 0.33, 0.04, 0.07, -0.52, 0.52, ch=0.0, col=False)
    if zust == "intakt": m.box(GLAS, -0.31, 0.31, 0.05, 0.06, -0.5, 0.5, ch=0.0, col=False)
    else: m.box(GLAS, -0.31, 0.0, 0.05, 0.06, -0.5, -0.1, ch=0.0, col=False)
    fertig(name, m)


def fachwerk(name, form, zust="intakt"):
    m = Mesh(); h = 3.0; T = 0.3
    m.box(PUTZ_L, -0.5, 0.5, 0.0, h, 0.0, T - 0.04, ch=0.004)
    def balken(x0, x1, y0, y1, z=T - 0.04):   # Sichtbalken stehen 4 cm vor
        m.box(BALKEN, x0, x1, y0, y1, z, z + 0.05, ch=0.004, col=False)
    for x in (-0.5, 0.45): balken(x, x + 0.05, 0.0, h)
    for y in (0.0, 1.0, 2.0, 2.95): balken(-0.5, 0.5, y, y + 0.06)
    if form == "gerade":
        for y0 in (0.06, 1.06, 2.06):   # Streben
            m.tube(BALKEN, (-0.45, y0, T + 0.0), (0.45, y0 + 0.9, T + 0.0), 0.028, segs=6, col=False) if y0 != 1.06 else m.tube(BALKEN, (0.45, y0, T), (-0.45, y0 + 0.9, T), 0.028, segs=6, col=False)
    elif form == "ecke":
        m.box(PUTZ_L, -0.5, -0.5 + T - 0.04, 0.0, h, T - 0.04, 1.0, ch=0.004); m.box(BALKEN, -0.55, -0.45, 0.0, h, 0.0, 0.1, ch=0.004, col=False)
        for y in (0.0, 1.0, 2.0, 2.95): m.box(BALKEN, -0.5, -0.45 + 0.05, y, y + 0.06, 0.3, 1.0, ch=0.004, col=False)
    elif form == "ende":
        m.box(BALKEN, 0.5, 0.56, 0.0, h, 0.0, T + 0.05, ch=0.004)
    elif form == "fenster":
        m.box(PUTZ_L, -0.5, 0.5, 0.0, h, 0.0, 0.01, ch=0.0, col=False)
        m.box(HOLZ, -0.35, 0.35, 1.05, 1.06, T - 0.1, T + 0.05, ch=0.0, col=False)
        m.box(GLAS, -0.32, 0.32, 1.1, 1.95, T - 0.05, T - 0.04, ch=0.0, col=False)
        for (a, b, c, d) in ((-0.35, -0.32, 1.05, 2.0), (0.32, 0.35, 1.05, 2.0)): m.box(HOLZ, a, b, c, d, T - 0.1, T + 0.05, ch=0.0, col=False)
        m.box(HOLZ, -0.35, 0.35, 1.95, 2.0, T - 0.1, T + 0.05, ch=0.0, col=False)
    fertig(name, m)


# ===== F: Dusche, Spind, Lichterkette =====
def dusche(name, zust="intakt"):
    m = Mesh()
    m.box(FLIESE, -0.5, 0.5, 0.0, 0.08, -0.5, 0.5, ch=0.004)       # Wanne
    m.box(FLIESE, -0.5, 0.5, 0.08, 2.1, -0.5, -0.46, ch=0.0); m.box(FLIESE, -0.5, -0.46, 0.08, 2.1, -0.5, 0.5, ch=0.0)
    m.tube(CHROM, (0.0, 1.2, -0.44), (0.0, 2.0, -0.44), 0.012, segs=8, col=False); m.tube(CHROM, (0, 2.0, -0.44), (0, 2.0, -0.28), 0.012, segs=8, col=False)
    m.box(CHROM, -0.07, 0.07, 1.9, 1.95, -0.3, -0.2, ch=0.003, col=False)    # Brausekopf
    m.box(CHROM, 0.3, 0.38, 1.0, 1.1, -0.46, -0.42, ch=0.003, col=False)
    if zust == "intakt":
        m.box(GLAS, 0.46, 0.48, 0.1, 2.0, -0.45, 0.45, ch=0.0, col=True)
        m.box(CHROM, 0.44, 0.5, 0.1, 2.02, -0.46, -0.44, ch=0.0, col=False)
    else:
        m.box(CHROM, 0.44, 0.5, 0.1, 2.02, -0.46, -0.44, ch=0.0, col=False); m.box(GLAS, 0.2, 0.46, 0.08, 0.12, 0.0, 0.4, ch=0.0, col=False)
    fertig(name, m)


def spind(name, n, farbe_, zust="intakt"):
    m = Mesh(); w = 0.4; H = 1.8
    for i in range(n):
        x0 = -n * w / 2 + i * w
        m.box(farbe_, x0, x0 + w, 0.0, H, 0.0, 0.5, ch=0.006)
        m.box(ST_GRAU, x0 + 0.03, x0 + w - 0.03, H * 0.62, H * 0.62 + 0.15, 0.5, 0.505, ch=0.0, col=False)   # Lueftungsschlitze
        m.box(ST_GRAU, x0 + 0.03, x0 + w - 0.03, 0.12, 0.28, 0.5, 0.505, ch=0.0, col=False)
        m.box(CHROM, x0 + w - 0.08, x0 + w - 0.05, 1.0, 1.1, 0.505, 0.525, ch=0.002, col=False)
        m.box(DICHT, x0 + 0.005, x0 + 0.01, 0.0, H, 0.5, 0.505, ch=0.0, col=False)
    if zust == "aufgebrochen":   # mittlere Tuer offen
        k = n // 2; x0 = -n * w / 2 + k * w
        mk = m.mark(); m.box(farbe_, x0, x0 + 0.015, 0.0, H - 0.05, 0.0, w - 0.03, ch=0.0, col=False)
        m.xform(mk, None, (0, 0, 0.5))
        m.xform(mk, rot_y(0.0))
    if zust == "umgekippt":
        m.xform(alles(m), rot_x(-1.5), (0, 0.5, 0)); m.auf_boden()
    fertig(name, m)


def lichterkette(name, w, zust="intakt"):
    m = Mesh(); n = int(w * 6); sag = 0.35 * w / 3
    pts = [(-w / 2 + w * i / n, 0.9 - sag * (1 - (2 * i / n - 1) ** 2) * 1.0 - 0.0, 0.0) for i in range(n + 1)]
    pts = [(x, 2.2 - sag * (1 - (2 * i / n - 1) ** 2), 0.0) for i, (x, y, z) in enumerate(pts)]
    for a, b in zip(pts[:-1], pts[1:]): m.tube(KABEL, a, b, 0.006, segs=5, caps=False, col=False)
    for i, p in enumerate(pts[1:-1], 1):
        if i % 2 == 0:
            if zust != "intakt" and i % 4 == 0: continue
            m.tube(GLUEHBIRNE, (p[0], p[1] - 0.02, 0), (p[0], p[1] - 0.1, 0), 0.025, segs=8, col=False, r1=0.04)
    for x in (-w / 2, w / 2): m.tube(ST_GRAU, (x, 2.2, 0.0), (x, 2.2, 0.08), 0.012, segs=6, col=False)
    m.cols.append(("box", (-w / 2, w / 2, 2.1, 2.3, -0.05, 0.1)))
    if zust != "intakt":
        mk = ({k: 0 for k in m.prims}, 0)
    fertig(name, m)


def laterne(name, zust="intakt"):
    """Haengelaterne: Kappe, Eckpfosten, durchsichtiger verschmutzter Glaskorb mit sichtbarer Gluehbirne (Lord 15.12.)."""
    m = Mesh()
    m.tube(KABEL, (0, 2.6, 0), (0, 2.1, 0), 0.01, segs=6, col=False)
    m.box(p2.LGEH, -0.11, 0.11, 2.05, 2.1, -0.11, 0.11, ch=0.004, col=False)
    for sx in (-0.1, 0.1):
        for sz in (-0.1, 0.1): m.tube(p2.LGEH, (sx, 1.82, sz), (sx, 2.05, sz), 0.008, segs=5, col=False)
    if zust == "intakt":
        p2.birne(m, 0.0, 1.84, 0.0, h=0.14, r=0.04)
        m.box(p2.GLAS_LAMPE, -0.1, 0.1, 1.84, 2.05, -0.1, 0.1, ch=0.0, col=False)
    else:
        m.tube(p2.FASSUNG, (0, 1.84, 0), (0, 1.875, 0), 0.017, segs=8, col=False)
        for k, (x, z) in enumerate(((-0.1, -0.1), (0.1, 0.0))): m.box(p2.GLAS_LAMPE, x, x + 0.01, 1.9 + 0.05 * k, 2.0, z, z + 0.1, ch=0.0, col=False)
    m.box(p2.LGEH, -0.11, 0.11, 1.78, 1.84, -0.11, 0.11, ch=0.004, col=False)
    m.cols.append(("box", (-0.12, 0.12, 1.78, 2.6, -0.12, 0.12)))
    fertig(name, m)


def pakete(sel):
    if "A" in sel:
        for stil in STILE:
            for f in ("gerade", "ecke", "ende", "klappe"):
                theke(f"ls_block_theke_{stil}_{f}_1x1", stil, f)
            theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen", stil, "gerade", "zerbrochen")
            theke(f"ls_block_theke_{stil}_klappe_1x1_offen", stil, "klappe", "zerbrochen")
    if "B" in sel:
        for f in ("gerade", "ecke", "ende"): diner_theke(f"ls_block_diner_theke_chrom_{f}_1x1", f)
        hocker("ls_block_diner_hocker_drehbar_1x1"); hocker("ls_block_diner_hocker_drehbar_1x1_umgekippt", "umgekippt")
        sitznische("ls_block_diner_sitznische_bank_2x1"); sitznische("ls_block_diner_sitznische_bank_2x1_aufgeschlitzt", "aufgeschlitzt")
        kreide_aufsteller("ls_block_aufsteller_kreide_1x1", ("HEUTE", "FRISCH", "GEBACKEN"))
        kreide_aufsteller("ls_block_aufsteller_kreide_1x1_leer", ())
        kreide_aufsteller("ls_block_aufsteller_kreide_1x1_umgefallen", ("HEUTE", "FRISCH", "GEBACKEN"), "umgefallen")
        wegweiser("ls_block_wegweiser_gross_b47_2x3", ("B 47", "RABENMARK  14", "RASTHOF  2"))
        wegweiser("ls_block_wegweiser_gross_b47_2x3_schief", ("B 47", "RABENMARK  14", "RASTHOF  2"), "schief")
        wegweiser("ls_block_wegweiser_gross_b47_2x3_umgeknickt", ("B 47", "RABENMARK  14", "RASTHOF  2"), "umgeknickt")
        wegweiser_pfosten("ls_block_wegweiser_gross_b47_pfosten_1x3")
    if "C" in sel:
        kuehlraum_tuer("ls_block_kuehlraum_tuer_2x2"); kuehlraum_tuer("ls_block_kuehlraum_tuer_2x2_offen", "offen")
        for f in ("gerade", "ecke", "sockel"): kuehlraum_wand(f"ls_block_kuehlraum_wand_{f}_1x3", f)
        for nm, mat in VOLLBLOCK.items():
            for f in ("voll", "ende", "ecke"): vollblock(f"ls_block_wand_vollblock_{nm}_{f}_1x1", mat, f)
        for nm in ("fliese_weiss", "fliese_gruen", "beton", "holz"): vollblock(f"ls_block_boden_vollblock_{nm}_1x1", VOLLBLOCK[nm], "boden")
        vollblock("ls_block_fliese_wand_vollblock_sockel_1x1", FLIESE, "sockel")
    if "D" in sel:
        erker("ls_block_erker_fenster_3x1_putz", PUTZ_L); erker("ls_block_erker_fenster_3x1_ziegel", KLINKER); erker("ls_block_erker_fenster_3x1_ziegel_zerbrochen", KLINKER, "zerbrochen")
        gaube("ls_block_gaube_satteldach_1x1", "satteldach"); gaube("ls_block_gaube_schlepp_1x1", "schlepp")
        dachfenster("ls_block_dachfenster_velux_1x1"); dachfenster("ls_block_dachfenster_velux_1x1_zerbrochen", "zerbrochen")
        for f in ("gerade", "ecke", "ende", "fenster"): fachwerk(f"ls_block_fassade_fachwerk_{f}_1x3", f)
        dusche("ls_block_duschkabine_1x1"); dusche("ls_block_duschkabine_1x1_zerbrochen", "zerbrochen")
        spind("ls_block_spind_reihe_gruen_3x2", 3, SPIND_GRUEN); spind("ls_block_spind_reihe_grau_3x2", 3, SPIND_GRAU)
        spind("ls_block_spind_reihe_gruen_3x2_aufgebrochen", 3, SPIND_GRUEN, "aufgebrochen"); spind("ls_block_spind_reihe_grau_3x2_umgekippt", 3, SPIND_GRAU, "umgekippt")
        for w in (3, 5): lichterkette(f"ls_block_lichterkette_girlande_{w}x1", w); lichterkette(f"ls_block_lichterkette_girlande_{w}x1_defekt", w, "defekt")
        laterne("ls_block_laterne_haengend_1x1"); laterne("ls_block_laterne_haengend_1x1_zerbrochen", "zerbrochen")


if __name__ == "__main__":
    sel = [a for a in sys.argv[1:] if len(a) == 1 and a in "ABCD"] or list("ABCD")
    os.makedirs(OUT, exist_ok=True)
    pakete(sel)
    json.dump(log, open(os.path.join(os.path.dirname(OUT), "bauprotokoll_" + "".join(sel) + ".json"), "w", encoding="utf-8"), indent=1)
    print(len(log), "Bloecke,", round(sum(r["bytes"] for r in log) / 1e6, 1), "MB")
