#!/usr/bin/env python3
"""P16 Theken Nachbau (AAA-Selbsttor): gleiche IDs wie P7, aber neue PBR-Texturen (pbr_tex.py: Fliese mit Fugen/Rissen, Klinker, Holzplanken, Sichtbeton,
Edelstahl, Terrazzo), Schrauben, Typenschild, Kantenschutz; Zustaende heil / verwittert / zerbrochen. Aufruf: python p16_theken.py [ausgabeordner]"""
import sys, os, json
import numpy as np
from glbbau import Mat, Mesh
import p7_familien as p7
import pbr_tex as T
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle32_theken\glb")
p7.OUT = OUT; os.makedirs(OUT, exist_ok=True)
CC0 = "I:/LordSurvival/_quellen/texturen/ambientcg_cc0/entpackt/"
BASIS = "I:/LordSurvival/_projektablage/assets/texturen/materialien_1k/"
import json, io
from PIL import Image
_cache = {}
TEXN = 512
def foto(name, zust, tag, tint=None):
    """Echte Foto-PBR (Megascans/Fab, Lords Bibliothek, metrisch skaliert ueber uv_skala_je_meter). Verwittert = Foto + prozeduraler Overlay (Schmutzlaeufer, Bodendreck, Abdunklung)."""
    key = (name, zust, tint)
    if key in _cache: return _cache[key]
    if name.startswith("cc0:"):   # ambientCG (CC0), lokal entpackt; Name "cc0:<ID>:<Kachelgroesse m>"
        _, mid, msz = name.split(":"); d = CC0 + mid + "/" + mid + "_1K-JPG_"
        al = Image.open(d + "Color.jpg").convert("RGB"); nm = Image.open(d + "NormalGL.jpg").convert("RGB")
        ro = np.asarray(Image.open(d + "Roughness.jpg").convert("L"), np.float32)
        ao = np.asarray(Image.open(d + "AmbientOcclusion.jpg").convert("L"), np.float32) if os.path.exists(d + "AmbientOcclusion.jpg") else np.full_like(ro, 255)
        me = np.asarray(Image.open(d + "Metalness.jpg").convert("L"), np.float32) if os.path.exists(d + "Metalness.jpg") else np.zeros_like(ro)
        orm = Image.fromarray(np.stack([ao, ro, me], -1).astype(np.uint8)); j = {"uv_skala_je_meter": [1.0 / float(msz)]}
    else:
        d = BASIS + name + "/"; j = json.load(open(d + "material.json", encoding="utf-8"))
        al = Image.open(d + "albedo.jpg").convert("RGB"); nm = open(d + "normal_gl.jpg", "rb").read(); orm = Image.open(d + "orm.jpg").convert("RGB")
    if tint:   # Fotomaterial umfaerben: Luminanz bleibt (Fugen, Kratzer, Glasur), Farbe wird die Zielfarbe
        lum = np.asarray(al.convert("L"), np.float32) / 255.0; lum = np.clip((lum - lum.min()) / max(lum.max() - lum.min(), 1e-3), 0, 1) ** 0.8
        al = Image.fromarray(np.clip((0.35 + 0.65 * lum)[..., None] * np.array(tint, np.float32), 0, 255).astype(np.uint8))
    if zust == "verwittert":
        a = np.asarray(al, np.float32); hh, ww = a.shape[:2]; n = max(hh, ww); rng = np.random.default_rng(abs(hash(name)) % 1000)
        dirt = np.clip(T._runs(rng, n, 30) * 0.7 + T._gradient_bottom(n, 2.5) * 0.45, 0, 1)[:hh, :ww]
        rust = (np.clip(T._runs(rng, n, 26) * 1.0, 0, 1) * (T._gradient_bottom(n, 1.2) + 0.2))[:hh, :ww]
        blot = (T._noise(rng, n, 10) * 0.6 + T._noise(rng, n, 40) * 0.4)[:hh, :ww]
        a = a * (0.5 + 0.65 * blot[..., None]) * (1 - dirt[..., None] * 1.0) * 0.8
        a = a * (1 - rust[..., None] * 0.5) + np.array([110, 62, 32], np.float32) * (rust * 0.5)[..., None]
        al = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
        o = np.asarray(orm, np.float32); o[..., 1] = np.clip(o[..., 1] + dirt * 60, 0, 255); orm = Image.fromarray(o.astype(np.uint8))
    def jpg(im):
        if im.size[0] > TEXN: im = im.resize((TEXN, max(1, im.size[1] * TEXN // im.size[0])), Image.LANCZOS)
        b = io.BytesIO(); im.save(b, "JPEG", quality=82); return b.getvalue()
    m = Mat("ls_" + name + ("_t" if tint else "") + ("_v" if zust == "verwittert" else ""), name, custom=(jpg(al), nmj(nm), jpg(orm)), metal=1.0, rough=1.0, uv=float(j["uv_skala_je_meter"][0]))
    _cache[key] = m; return m
def nmj(nm):
    if isinstance(nm, bytes): return nm
    return jpg_(nm)
def jpg_(im):
    if im.size[0] > TEXN: im = im.resize((TEXN, max(1, im.size[1] * TEXN // im.size[0])), Image.LANCZOS)
    b = io.BytesIO(); im.save(b, "JPEG", quality=85); return b.getvalue()
def laminat(rgb, zust, seed=1, n=256):
    """Einfarbiges HPL/Laminat/Lack: Farbe + feine Aufrauhung; verwittert = verblasst, Griffzonen heller, Schmutzlaeufer. Keine Wolken."""
    key = ("laminat", rgb, zust)
    if key in _cache: return _cache[key]
    rng = np.random.default_rng(seed); v = zust == "verwittert"
    a = np.ones((n, n, 3), np.float32) * np.array(rgb, np.float32) * (0.985 + 0.03 * rng.random((n, n)))[..., None]
    if v:
        g = a.mean(axis=2, keepdims=True); a = a * 0.55 + g * 0.45; a = np.clip(a * 1.05 + 6, 0, 255)           # verblasst
        fl = T._noise(rng, n, 30); dirt = np.clip(T._gradient_bottom(n, 3) * 0.7 + (fl - 0.5) * 0.18, 0, 1); a *= (1 - dirt[..., None] * 0.45)
    def jpg(arr): b = io.BytesIO(); Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=92); return b.getvalue()
    nrm = np.zeros((n, n, 3), np.float32); nrm[..., 0] = 128; nrm[..., 1] = 128; nrm[..., 2] = 255
    orm = np.zeros((n, n, 3), np.float32); orm[..., 0] = 255; orm[..., 1] = (0.38 + (0.25 if v else 0.0)) * 255; orm[..., 2] = 0
    m = Mat("ls_laminat_%d_%d_%d%s" % (*rgb, "_v" if v else ""), "laminat", custom=(jpg(a), jpg(nrm), jpg(orm)), metal=1.0, rough=1.0, uv=1.0)
    _cache[key] = m; return m
def satz(zust):
    f = lambda n: foto(n, zust, n)
    return dict(
        l_anthrazit=laminat((64, 66, 70), zust, 1), l_weiss=laminat((226, 228, 226), zust, 2), l_graphit=laminat((78, 80, 84), zust, 3), l_creme=laminat((218, 208, 180), zust, 4), l_grau=laminat((150, 154, 156), zust, 5),
        holz=foto("cc0:Wood089:0.45", zust, "", (176, 112, 66)), holz_hell=foto("cc0:WoodFloor064:1.0", zust, "", (205, 160, 105)),
        kunststein=foto("cc0:Concrete034:2.0", zust, "", (222, 208, 182)),
        granit=foto("cc0:Granite002A:1.0", zust, "", (60, 60, 66)), marmor=foto("cc0:Terrazzo013:1.0", zust, ""),
        edel=foto("cc0:Metal009:0.3", zust, "", (222, 225, 229)), alu=foto("cc0:Metal009:0.3", zust, "", (200, 204, 210)))
def stile(z):
    s = satz(z)
    return {"baeckerei_glas": dict(korpus=s["l_anthrazit"], platte=s["kunststein"], aufsatz="glas", hoehe=1.1),
            "apotheke_hv": dict(korpus=s["holz"], platte=s["holz_hell"], aufsatz="glas_niedrig", hoehe=1.0),
            "bank_panzerglas": dict(korpus=s["l_weiss"], platte=s["granit"], aufsatz="panzer", hoehe=1.05),
            "metzger_vitrine": dict(korpus=s["l_weiss"], platte=s["edel"], aufsatz="glas", hoehe=1.05),
            "kasse": dict(korpus=s["l_graphit"], platte=s["l_grau"], aufsatz="keiner", hoehe=1.0),
            "annahme": dict(korpus=s["l_anthrazit"], platte=s["holz_hell"], aufsatz="keiner", hoehe=1.1)}
SCHR = foto("cc0:Metal009:0.3", "heil", "", (215, 218, 222))

import p2_ausstattung as p2
PREIS = Mat("ls_preisschild", "preis", custom=p2.flach_textur((236, 230, 196), ("1,20",), (30, 30, 30), (60, 60, 60), W=256, H=128, verwittert=True, seed=3), metal=0.0, rough=1.0)
SCHWARZ = Mat("ls_innenraum_dunkel", "innen", custom=p2.flach_textur((22, 22, 24), (), (0, 0, 0), None, W=64, H=64, verwittert=True, seed=5), metal=0.0, rough=1.0)
DMG = {"mode": None}
def _details(name, m, lo, hi, h):
    """Tuerspalt, Scharniere, Preisschilder, Kassenschublade, Abtropfblech; Beschaedigung als Geometrie (fehlende Tuer, Dellen, abgebrochene Ecke)."""
    sty = next((k for k in p7.STILE if k in name), None)
    if sty is None or "klappe" in name or "ecke" in name: return
    T0 = 0.7; zf = T0 + 0.02
    # Tuerspalt (dunkler Streifen in der Mitte) und Scharniere an den Aussenkanten der Tueren
    m.box(SCHWARZ, -0.012, 0.012, 0.2, h - 0.12, T0 + 0.012, T0 + 0.022, ch=0.0, col=False)
    for x, d in ((-0.43, 1), (0.43, -1)):
        for y in (0.28, h - 0.2):
            m.tube(SCHR, (x, y - 0.035, zf + 0.004), (x, y + 0.035, zf + 0.004), 0.009, segs=8, col=False)
            m.box(SCHR, x - 0.006 * d, x + 0.02 * d, y - 0.022, y + 0.022, zf, zf + 0.003, ch=0.001, col=False)
    if sty == "kasse":   # Kassenschublade oben (herausgezogen ein Stueck) mit Griff
        m.box(SCHR, -0.4, 0.4, h - 0.27, h - 0.215, T0 + 0.02, T0 + 0.04, ch=0.003, col=False)
        m.tube(SCHR, (-0.1, h - 0.243, T0 + 0.06), (0.1, h - 0.243, T0 + 0.06), 0.008, segs=8, col=False)
        for gx in (-0.1, 0.1): m.tube(SCHR, (gx, h - 0.243, T0 + 0.04), (gx, h - 0.243, T0 + 0.06), 0.006, segs=6, col=False)
    if sty in ("metzger_vitrine", "baeckerei_glas"):   # Abtropfblech mit Rillen auf der Platte
        m.box(SCHR, -0.42, 0.42, h + 0.001, h + 0.012, 0.15, 0.55, ch=0.003, col=False)
        for z in np.arange(0.18, 0.54, 0.05): m.box(SCHR, -0.4, 0.4, h + 0.012, h + 0.017, z, z + 0.012, ch=0.001, col=False)
    if sty == "apotheke_hv":   # Glasablage unten am Korpus (Handverkauf)
        m.box(SCHR, -0.44, 0.44, h - 0.16, h - 0.15, T0 + 0.02, T0 + 0.1, ch=0.002, col=False)
    if DMG["mode"] == "beschaedigt":
        m.box(SCHWARZ, -0.45, -0.02, 0.17, h - 0.15, zf - 0.005, zf + 0.012, ch=0.0, col=False)    # linke Tuer fehlt, Innenraum dunkel
        m.box(SCHR, -0.44, 0.44, 0.45, 0.47, 0.1, T0, ch=0.002, col=False)                          # Einlegeboden sichtbar
        mk = m.mark(); m.box(p7.HOLZ, 0.0, 0.40, 0.0, h - 0.3, 0.0, 0.022, ch=0.003, col=False)    # rechte Tuer haengt schief an einem Scharnier
        m.xform(mk, p2.rot_z(0.2), (-0.43 + 0.86, 0.2 + 0.4, zf + 0.03)) if False else m.xform(mk, p2.rot_y(-0.5), (0.44, 0.2, zf + 0.02))
        for x, y, w in ((0.2, 0.7, 0.12), (0.32, 0.35, 0.09)):                                       # Dellen als gekippte flache Schalen
            mk = m.mark(); m.box(SCHWARZ, -w / 2, w / 2, 0.0, w * 0.7, 0.0, 0.006, ch=0.002, col=False); m.xform(mk, p2.rot_x(0.25), (x, y, zf + 0.025))
        m.box(SCHWARZ, hi[0] - 0.12, hi[0] + 0.01, h - 0.16, h, T0 - 0.02, T0 + 0.08, ch=0.003, col=False)   # abgebrochene Ecke der Platte (Bruchfleck)
_orig_fertig = p7.fertig
def fertig(name, m, **kw):
    """Detail nachziehen: Schraubenreihen an den Fuellungs-/Plattenkanten, Typenschild, Fusskratzer. Bbox aus den Dreiecken."""
    pts = np.array([p for d in m.prims.values() for p in d["P"]]); lo, hi = pts.min(0), pts.max(0)
    ztop = hi[2] - (0.0 if "ecke" in name else 0.0)
    h = 1.0
    for st, d in p7.STILE.items():
        if st in name: h = d["hoehe"]
    if "klappe" in name: _orig_fertig(name, m, **kw); return
    z0 = 0.72
    # Typenschild (Messing-Optik) rechts unten, Gravur durch Fasen angedeutet
    m.box(SCHR, hi[0] - 0.19, hi[0] - 0.05, 0.22, 0.27, z0 + 0.018, z0 + 0.021, ch=0.001, col=False)
    for dx in (0.01, 0.13):
        m.tube(SCHR, (hi[0] - 0.19 + dx, 0.245, z0 + 0.021), (hi[0] - 0.19 + dx, 0.245, z0 + 0.025), 0.004, segs=6, col=False)
    # Kratzer-/Trittleiste (Edelstahl) am Fuss
    m.box(SCHR, lo[0] + 0.02, hi[0] - 0.02, 0.1, 0.125, 0.69, 0.715, ch=0.002, col=False)
    _details(name, m, lo, hi, h)
    _orig_fertig(name, m, **kw)
p7.fertig = fertig
RAHMEN = {"baeckerei_glas": "alu", "apotheke_hv": "alu", "bank_panzerglas": "alu", "metzger_vitrine": "edel", "kasse": "alu", "annahme": "edel"}
def bauen(zust, suf):
    p7.STILE.clear(); p7.STILE.update(stile(zust)); sat = satz(zust)
    for stil in p7.STILE:
        p7.HOLZ = p7.PUTZ_G = sat[RAHMEN[stil]]
        for f in ("gerade", "ecke", "ende", "klappe"):
            p7.theke(f"ls_block_theke_{stil}_{f}_1x1{suf}", stil, f)
        DMG["mode"] = "beschaedigt"; p7.theke(f"ls_block_theke_{stil}_gerade_1x1_beschaedigt{suf}", stil, "gerade"); DMG["mode"] = None
        if zust == "heil":
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen", stil, "gerade", "zerbrochen")
            p7.theke(f"ls_block_theke_{stil}_klappe_1x1_offen", stil, "klappe", "zerbrochen")
        else:
            p7.theke(f"ls_block_theke_{stil}_gerade_1x1_zerbrochen{suf}", stil, "gerade", "zerbrochen")
if __name__ == "__main__":
    bauen("heil", ""); bauen("verwittert", "_verwittert")
    print(len(p7.log), "Bloecke")
