"""P46 MUSTER Fensterfamilie heil = gebraucht (Lord: zu wenig Charakter; Master v19 Kap. 04d/13d). Noch KEIN Ausrollen.
Baut auf p22/p25 auf (gleiche Geometrie, IDs, Masse, Lagen) und ergaenzt nur beim Erzeugen:
- Rahmen/Lack nachgedunkelt und vergilbt, Dreck in den unteren Ecken, Sohlbank mit Schmutzkante
- sichtbare vergilbte Dichtung rund um jede Scheibe, Spinnwebe in einer oberen Laibungsecke (Maske/Scissor)
- Variante _v2: Gardinenrest an der Stange am Fluegel und verblasster Aufkleber
- Glas-UV je Scheibe 0..1 (vorher planar in Metern: der Spiel-Shader hat das Scheibenbild nur am Rand geklemmt gelesen)
- Leerknoten ls_fahnen: das Spiel haengt dann die Schmutzfahnen (Decal) auch auf Klinker unter die Sohlbank
Aufruf: python p46_fenster_muster.py <ausgabeordner>"""
import copy, io, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import p22_fenster as F
import p25_fenster_block as B
import cc0mat as C
from glbbau import Mat, Mesh, write_glb

MUSTER = (("pvc", "einfluegel", 1), ("pvc", "einfluegel", 2), ("holz", "sprossen", 1))
V = {"var": 1, "mat": "pvc"}
_mats0, _fluegel0 = F.mats, F.fluegel
_cache = {}


def png(arr):
    b = io.BytesIO(); Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(b, "PNG", optimize=True); return b.getvalue()


def flachtex(rgb, n=8):
    return F._f(np.ones((n, n, 3), np.float32) * np.array(rgb, np.float32))


def tmat(name, albedo, rough=0.8, maske=False, double=False):
    """Material aus eigener Textur; maske=True: RGBA als PNG mit Alpha-Scissor (keine Blend-Auflage)."""
    alb = png(albedo) if maske else F._f(albedo)
    m = Mat(name, name, custom=(alb, flachtex((128, 128, 255)), flachtex((255, rough * 255, 0))), metal=1.0, rough=1.0, double=double)
    if maske: m.alpha = "mask"
    m.noatlas = True; m.fit = True
    return m


def gebraucht(basis, name, ton):
    """Profiltextur aus p22 nachdunkeln, vergilben, feine Flecken und Laufspuren."""
    key = ("geb", name)
    if key not in _cache:
        a, n, o = (np.asarray(Image.open(io.BytesIO(b)).convert("RGB"), np.float32) for b in basis.custom)
        h = a.shape[0]; rng = np.random.default_rng(sum(map(ord, name)))
        fleck = F._noise(rng, h, 110); wolke = F._noise(rng, h, 7); lauf = F._streif(rng, h, 3, 40)
        if name.endswith("_v"): lauf = lauf.T
        schmutz = np.clip((fleck - 0.66) * 2.0, 0, 1) * 0.30 + np.clip(wolke - 0.40, 0, 1) * 0.55 + np.clip(lauf - 0.6, 0, 1) * 0.5
        a = a * np.array(ton, np.float32)
        a = a * (1 - schmutz[..., None]) + np.array((84, 74, 56), np.float32) * schmutz[..., None]
        if "lack" in name:                                                                             # Holz: abgeplatzter Lack, graues Holz
            chip = np.clip((F._noise(rng, h, 22) * 0.6 + F._noise(rng, h, 90) * 0.4 - 0.66) * 9, 0, 1)[..., None]
            a = a * (1 - chip) + np.array((112, 90, 66), np.float32) * chip
        o = o.copy(); o[..., 1] = np.clip(o[..., 1] + 90 * schmutz, 0, 255)
        m = Mat(name, name, custom=(F._f(a), F._f(n), F._f(o)), metal=1.0, rough=1.0); m.noatlas = True
        _cache[key] = m
    return _cache[key]


def dichtung():
    rng = np.random.default_rng(12); n = 64
    a = np.ones((n, n, 3), np.float32) * np.array((122, 114, 84), np.float32)         # vergilbtes, stumpfes Gummi
    a *= (0.6 + 0.6 * F._noise(rng, n, 9))[..., None]
    m = tmat("ls_fensterdichtung_geb", a, 0.9); m.fit = False; m.uv = 3.0
    return m


def merke(name, fn):
    if name not in _cache: _cache[name] = fn()
    return _cache[name]


def mats(material, zust, seed=0):
    M = _mats0(material, zust, seed)
    if zust != "heil": return M
    praefix, ton = ("ls_pvcprofil_geb", (0.74, 0.71, 0.62)) if material == "pvc" else ("ls_fensterlack_geb", (0.72, 0.68, 0.58))
    M["RAHMEN"] = gebraucht(M["RAHMEN"], praefix + "_h", ton); M["RAHMEN_V"] = gebraucht(M["RAHMEN_V"], praefix + "_v", ton)
    M["DICHT"] = M["FUGE"] = merke("dicht", dichtung)                 # ein Gummi-Material statt zwei schwarzer plus Zusatz
    g = copy.copy(F.glas(0.26, seed=seed)); g.fit = True; g.noatlas = True; M["GLAS"] = g
    return M


def dreck_tex():
    """Ein Schmutzbild fuer alle Stellen: linke Haelfte Keil (Ecke unten links), rechte Haelfte Saum; koernige Maske."""
    n = 128; bilder = []
    for seed, keil in ((1, True), (5, False)):
        rng = np.random.default_rng(900 + seed)
        yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
        d = np.clip(1.0 - (xx * 0.9 + (1 - yy) * 1.5), 0, 1) if keil else np.clip((yy - 0.15) * 0.8, 0, 1) * (0.25 + 1.1 * F._noise(rng, n, 9))
        korn = F._noise(rng, n, 64) * 0.55 + F._noise(rng, n, 17) * 0.45
        farbe = np.array((62, 56, 40), np.float32) * (0.7 + 0.7 * F._noise(rng, n, 24))[..., None]
        bilder.append(np.dstack([farbe, ((korn < d * 1.05) * 255).astype(np.float32)]))
    m = tmat("ls_fensterdreck", np.concatenate(bilder, 1), 0.95, maske=True); m.fit = False
    return m


def viereck(m, mat, p0, p1, p2, p3, hint=(0, 0, 1), u=(0.0, 1.0)):
    """p0 unten links, p1 unten rechts, p2 oben rechts, p3 oben links; u = Ausschnitt quer (Bild steht aufrecht)."""
    uv = [(u[0], 1), (u[1], 1), (u[1], 0), (u[0], 0)]; p = [p0, p1, p2, p3]
    m.tri(mat, p[0], p[1], p[2], hint=hint, uvs=[uv[0], uv[1], uv[2]]); m.tri(mat, p[0], p[2], p[3], hint=hint, uvs=[uv[0], uv[2], uv[3]])


def ecke(m, x, y, z, sx, w, h):
    """Schmutzkeil in einer unteren Ecke, sx = Richtung zur Mitte."""
    viereck(m, merke("dreck", dreck_tex), (x, y, z), (x + sx * w, y, z), (x + sx * w, y + h, z), (x, y + h, z), u=(0.004, 0.496))


def gardine_tex():
    """Links eine noch haengende Bahn mit Falten und Bordure, rechts nur noch Fetzen an der Stange."""
    if "gardine" not in _cache:
        n = 256; rng = np.random.default_rng(41)
        yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
        falte = 0.5 + 0.5 * np.sin(xx * 46 + 2 * np.sin(xx * 9))
        a = np.array((226, 216, 188), np.float32) * (0.56 + 0.46 * falte)[..., None]
        a *= (1.0 - 0.30 * np.clip(yy - 0.45, 0, 1) - 0.45 * np.clip(F._noise(rng, n, 8) - 0.55, 0, 1))[..., None]       # unten vergraut, Stockflecken
        zz = (F._noise(rng, n, 40) - 0.5) * 0.09 + (F._noise(rng, n, 13) - 0.5) * 0.10                                   # ausgefranst
        links = (xx < 0.44 - 0.10 * np.clip((yy - 0.25) * 1.6, 0, 1) + zz * 0.5) & (yy < 0.86 - 0.25 * xx + zz)
        fetzen = (xx > 0.91 + zz * 0.35) & (xx < 0.985) & (yy < 0.30 + zz * 1.6)                                          # rechts nur ein schmaler Rest
        bordure = links & (np.abs(yy - (0.73 - 0.25 * xx)) < 0.035) & ((xx * n + yy * n) % 6 < 2.6) & ((xx * n - yy * n) % 6 < 2.6)
        a = np.where((np.abs(yy - (0.66 - 0.25 * xx)) < 0.008)[..., None], a * 0.72, a)                                     # Saumnaht
        alpha = ((links | fetzen) & ~bordure) * 255.0
        _cache["gardine"] = tmat("ls_gardine_rest", np.dstack([a, alpha]), 0.92, maske=True, double=True)
    return _cache["gardine"]


def gardine(m, stange, x0, x1, y0, y1):
    """Scheibengardine am Fluegel (hinter dem Glas, oeffnet mit): Stange sichtbar unter dem oberen Fluegelholz, Stoff in Falten."""
    nu, nv = 41, 6; u = np.linspace(0, 1, nu); v = np.linspace(0, 1, nv)
    top = y1 - 0.045; hoehe = (y1 - y0) * 0.90
    P = np.zeros((nv, nu, 3)); UV = np.zeros((nv, nu, 2))
    for j, t in enumerate(v):
        for i, s in enumerate(u):
            P[j, i] = (x0 + 0.004 + (x1 - x0 - 0.008) * s, top - hoehe * t - 0.012 * t * math.sin(s * 46), -0.016 + 0.009 * math.sin(s * 46 + 2 * math.sin(s * 9)) * (0.4 + 0.6 * t)); UV[j, i] = (s, t)
    m.gitter(gardine_tex(), P, UV, hint=(0, 0, 1))
    m.tube(stange, (x0, top - 0.004, -0.004), (x1, top - 0.004, -0.004), 0.006, segs=8, caps=False, col=False)


def aufkleber_tex():
    if "aufkleber" not in _cache:
        w, h = 256, 176; im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        d.rounded_rectangle((4, 4, w - 5, h - 5), 18, fill=(184, 160, 80, 255), outline=(62, 50, 34, 255), width=7)
        d.polygon([(128, 20), (90, 84), (166, 84)], fill=(58, 46, 32, 255)); d.rectangle((123, 40, 133, 64), fill=(184, 160, 80, 255)); d.rectangle((123, 70, 133, 78), fill=(184, 160, 80, 255))
        f = ImageFont.truetype("arialbd.ttf", 23); d.text((w / 2, 112), "OBJEKT", font=f, fill=(62, 34, 26, 255), anchor="mm"); d.text((w / 2, 146), "ALARMGESICHERT", font=f, fill=(62, 34, 26, 255), anchor="mm")
        a = np.asarray(im, np.float32).copy(); rng = np.random.default_rng(8)
        bleich = np.clip(F._noise(rng, 256, 10)[:h, :w] - 0.35, 0, 1)[..., None]                                       # ausgeblichen, abgekratzt
        a[..., :3] = a[..., :3] * (1 - bleich * 0.45) + np.array((176, 170, 150), np.float32) * bleich * 0.45
        yy, xx = np.mgrid[0:h, 0:w]
        a[..., 3] *= (xx - yy * 0.9 < w - 52) & (F._noise(rng, 256, 70)[:h, :w] < 0.96)                                # Ecke abgerissen, Kratzer
        _cache["aufkleber"] = tmat("ls_aufkleber_alt", a, 0.55, maske=True)
    return _cache["aufkleber"]


def fluegel(m, M, x0, x1, y0, y1, spr, griff=None, z0=-0.03, z1=0.042, glas_ok=True, kol=True):
    _fluegel0(m, M, x0, x1, y0, y1, spr, griff, z0=z0, z1=z1, glas_ok=glas_ok, kol=kol)
    D = M["DICHT"]; sw = F.SW
    a, b, c, d = x0 + sw, x1 - sw, y0 + sw, y1 - sw                   # lichte Glasflaeche
    br = 0.009
    m.box(D, a - 0.001, a + br, c, d, 0.009, 0.013, ch=0.0, col=False); m.box(D, b - br, b + 0.001, c, d, 0.009, 0.013, ch=0.0, col=False)
    m.box(D, a + br, b - br, c - 0.001, c + br, 0.009, 0.013, ch=0.0, col=False); m.box(D, a + br, b - br, d - br, d + 0.001, 0.009, 0.013, ch=0.0, col=False)
    ecke(m, a, c, 0.0137, 1, 0.20, 0.12); ecke(m, b, c, 0.0137, -1, 0.13, 0.08)                      # Glasecken unten
    ecke(m, x0, y0, z1 + 0.0011, 1, 0.17, 0.075); ecke(m, x1, y0, z1 + 0.0011, -1, 0.11, 0.06)         # Fluegelecken
    if V["var"] == 2:
        gardine(m, M["BESCHLAG_D"], a, b, c, d)
        aw, ah = 0.16, 0.11; ax, ay = b - br - aw - 0.018, c + 0.055
        viereck(m, aufkleber_tex(), (ax, ay, 0.0112), (ax + aw, ay - 0.008, 0.0112), (ax + aw + 0.008, ay + ah - 0.008, 0.0112), (ax + 0.008, ay + ah, 0.0112))


def baenke(m, w, zoff, stein):
    """Wie p25.baenke, aber Sohlbank mit eigener Gebrauchstextur (der Spiel-Austausch von ls_sohlbank_alu greift so nicht) und Schmutz obenauf."""
    YB = B.YB
    Bk = copy.copy(C.mat("Concrete034", 1.0, "heil", (188, 180, 160), name="ls_fensterbank_innen", strength=0.4)); Bk.name = "ls_fensterbank_innen"; Bk.noatlas = True
    zf0, zf1 = zoff - 0.07, zoff + 0.065; x0, x1 = -w / 2, w / 2
    m.box(Bk, x0, x1, YB - 0.032, YB, max(-0.5, min(zf0 - 0.04, -0.47)), zf0 + 0.01, ch=0.005, col=False)
    if stein:
        m.box(B.laibung(False, sturz=True), x0, x1, 0.0, YB, zf1 - 0.01, 0.5495, ch=0.004, col=False)
    else:
        if "bank" not in _cache:
            n = 512; rng = np.random.default_rng(23)
            a = np.ones((n, n, 3), np.float32) * np.array((92, 93, 88), np.float32) * (0.86 + 0.20 * F._noise(rng, n, 30) + 0.12 * F._noise(rng, n, 5))[..., None]
            yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
            s = np.clip((F._noise(rng, n, 6) * 0.65 + F._noise(rng, n, 26) * 0.35 - 0.52) * 2.6, 0, 1) * 0.55               # Wasserflecken mit Rand
            for _ in range(9):                                                                                                    # einzelne Laufspuren vom Rahmen zur Kante
                x = rng.uniform(0.03, 0.97); br = rng.uniform(0.005, 0.022); lang = rng.uniform(0.35, 1.0)
                s += np.clip(1 - np.abs(xx - x - 0.012 * np.sin(yy * rng.uniform(5, 14))) / br, 0, 1) * np.clip((lang - (1 - yy)) / 0.3, 0, 1) * rng.uniform(0.3, 0.65)
            s += np.clip(F._noise(rng, n, 120) - 0.72, 0, 1) * 1.8
            s = np.clip(s, 0, 0.82)[..., None]
            a = a * (1 - s) + np.array((64, 56, 40), np.float32) * s
            A = tmat("ls_sohlbank_geb", a, 0.55); A.fit = False; A.uv = 1.0; _cache["bank"] = A
        A = _cache["bank"]
        m.box(A, x0, x1, YB - 0.012, YB, zf1 - 0.01, 0.5495, ch=0.002, col=False)
        m.box(A, x0, x1, 0.0, YB, 0.537, 0.5492, ch=0.002, col=False)
    y = YB + 0.0012; D = merke("dreck", dreck_tex); saum = (0.504, 0.996)
    za, zb = min(zf1 + 0.17, 0.5495), min(zf1 + 0.11, 0.5495)
    viereck(m, D, (x0, y, za), (x0 + 0.62, y, za), (x0 + 0.62, y, zf1), (x0, y, zf1), hint=(0, 1, 0), u=saum)       # Saum am Blendrahmen
    viereck(m, D, (x1 - 0.30, y, zb), (x1, y, zb), (x1, y, zf1), (x1 - 0.30, y, zf1), hint=(0, 1, 0), u=saum)
    if not stein: viereck(m, D, (x0, 0.0, 0.5498), (x0 + 0.34, 0.0, 0.5498), (x0 + 0.34, YB, 0.5498), (x0, YB, 0.5498), u=saum)


def netz_tex(seed):
    n = 512; rng = np.random.default_rng(seed)
    im = Image.new("RGBA", (n, n), (214, 212, 204, 0)); d = ImageDraw.Draw(im)
    winkel = [0.03, 0.20, 0.42, 0.66, 0.91, 1.14, 1.36, 1.54]
    for a in winkel:        # Speichen aus der Ecke (Bild oben links)
        L = n * rng.uniform(0.74, 1.0); d.line([(0, 0), (L * math.cos(a), L * math.sin(a))], fill=(222, 220, 212, 255), width=3)
    for r in (0.13, 0.20, 0.27, 0.35, 0.43, 0.52, 0.62, 0.72):
        for i in range(len(winkel) - 1):
            if rng.random() < 0.16: continue
            p = [(n * r * rng.uniform(0.93, 1.07) * math.cos(a), n * r * rng.uniform(0.93, 1.07) * math.sin(a)) for a in (winkel[i], winkel[i + 1])]
            mitte = ((p[0][0] + p[1][0]) * 0.46, (p[0][1] + p[1][1]) * 0.46)                                            # Durchhang zur Ecke
            d.line([p[0], mitte, p[1]], fill=(208, 206, 198, 255), width=2)
    for _ in range(900):    # verstaubte, dichte Ecke
        r = abs(rng.normal(0, 0.11)) * n; a = rng.uniform(0, 1.57); x, y = r * math.cos(a), r * math.sin(a); s = rng.uniform(0.8, 3.2)
        d.ellipse((x - s, y - s, x + s, y + s), fill=(186, 180, 166, 255))
    return tmat("ls_spinnwebe", np.asarray(im, np.float32), 0.9, maske=True, double=True)


def spinnwebe(m, zoff, links):
    """Ecke aus Blendrahmen, Laibung (Zellenkante) und Sturz; bleibt in der Zelle."""
    s = -1 if links else 1
    zr = zoff + 0.068; xe = 0.497 * s; L = 0.26
    viereck(m, netz_tex(5 if links else 6), (xe, 0.997 - L, zr + 0.05) if links else (xe - s * L, 0.997 - L, zr), (xe - s * L, 0.997 - L, zr) if links else (xe, 0.997 - L, zr + 0.05),
            (xe - s * L, 0.997, zr + 0.12) if links else (xe, 0.997, zr + 0.16), (xe, 0.997, zr + 0.16) if links else (xe - s * L, 0.997, zr + 0.12))


def bauen(material, stil, variante=1, lage="mitte"):
    """lage "alt" = Name ohne Suffix."""
    F.mats, F.fluegel, B.baenke = mats, fluegel, baenke
    V.update(var=variante, mat=material)
    name, m, blatts, part_t, anims, extras = B.bauen(material, stil, 1, "heil", lage, 1)
    zoff = B.LAGEN[lage]
    if zoff < 0.3:                                     # Lage vorn: keine Laibung vor dem Rahmen, also keine Netzecke
        spinnwebe(m, zoff, variante == 1 and material == "pvc")
    if variante != 1: name = name.replace("_1x1", "_1x1_v%d" % variante)
    extras = dict(extras, textur_quelle="eigene (prozedural), cc0:Concrete034, cc0:Plaster001", muster="p46")
    return name, m, blatts, part_t, anims, extras


def schreiben(out, material, stil, variante, lage="mitte"):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, variante, lage)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    write_glb(os.path.join(out, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras,
              empties=[dict(name="ls_fahnen", parent=name, t=(0, 0, 0))])
    os.environ["LS_COLNAME"] = "-colonly"
    tris = sum(len(d["I"]) // 3 for ms in [m] + list(blatts.values()) for d in ms.prims.values())
    flaechen = sum(len(ms.prims) for ms in [m] + list(blatts.values()))
    print(name, tris, "Dreiecke,", flaechen, "Flaechen")
    assert tris <= 8000


if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    for muster in MUSTER:
        for lage in ("mitte", "vorn", "hinten", "alt"):
            schreiben(sys.argv[1], *muster, lage=lage)
