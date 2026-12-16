"""P39 (Block-Bauer 3): Schildfamilie Tankstelle/Werkstatt (Fehlliste TK-16 Dachschild, TK-17 Hinweisschilder, WS-15/16; Planer:
"eine Schild-Familie mit austauschbarer Textur"; Master v19 S23 Tankstelle).
Referenz: Leuchtkasten-Blenden an Tankstellen-Vordaechern (Alu-Strangpressprofil ~120-200 mm tief, Acrylfront mit Folienschrift,
Endkappen, Wandkonsolen), Verkehrs-/Sicherheitszeichen nach ISO 7010 / StVO-Bauart (Rauchverbot P002, Feuerloescher F001
als eigene, vereinfachte Zeichnung), Alu-Verbundplatte mit Bordierung, Rohrpfosten Ø 60 mm verzinkt mit Rohrschellen.
Bauarten: Dachschild 2x1/3x1/4x1, 24h-Modul 1x1, Eckmodul 1x1 (TK-16); Hinweis Pfosten, Doppelpfosten, Wand, Wand quer (TK-17).
Einbaulagen _mitte/_vorn/_hinten (Lord 16.12. 07:05: auch Schilder) per Wurzel-Verschiebung im GLB (p39_lagen()).
Aufruf: blender-python p39_schilder.py -- <aus> <texordner> [zustand]"""
import bpy, bmesh, sys, os, json, math, zlib, struct
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W
import p38_preismast as P
from PIL import Image, ImageDraw, ImageFont

PX = P.PX_M


# ---------------------------------------------------------------- Texturen
def dach_bild(marke, b_m, h_m, art):
    """Blendenband: Markenfarbe, Schriftzug (art 'name'), '24 h' (art '24h') oder nur Streifen (art 'ecke')."""
    z1, z2, farbe, schrift, _ = P.MARKEN[marke]
    B, H = int(b_m * PX), int(h_m * PX)
    bg = tuple(int(c * 255) for c in W.RAL[farbe]); fg = tuple(int(c * 255) for c in schrift)
    im = Image.new("RGB", (B, H), bg); hm = Image.new("L", (B, H), 90); d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    st = int(H * 0.10)
    d.rectangle([0, H - 2 * st, B, H - st], fill=fg); dh.rectangle([0, H - 2 * st, B, H - st], fill=140)       # Zierstreifen unten
    if art == "name":
        txt = (z1 + " " + z2).strip()
        f = P._font_passend(txt, P.FONT_B, B * 0.88, H * 0.52)
        P._text(d, (B / 2, H * 0.42), txt, f, fg, h=dh, hw=170)
    elif art == "24h":
        f = P._font_passend("24 h", P.FONT_B, B * 0.80, H * 0.56)
        P._text(d, (B / 2, H * 0.42), "24 h", f, fg, h=dh, hw=170)
    return P._fertig(im, hm, f"dach_{art}_{marke}_{B}x{H}")


def _pfeil(d, cx, cy, l, farbe, dicke):
    d.line([(cx - l / 2, cy), (cx + l / 2 - dicke, cy)], fill=farbe, width=int(dicke))
    d.polygon([(cx + l / 2, cy), (cx + l / 2 - dicke * 2.2, cy - dicke * 1.6), (cx + l / 2 - dicke * 2.2, cy + dicke * 1.6)], fill=farbe)


def hinweis_bild(motiv, b_m, h_m):
    """Hinweisschild-Motive (eigene vereinfachte Zeichnung), weisse Bordierung, Schrift unten."""
    B, H = int(b_m * PX), int(h_m * PX)
    rot, weiss, schwarz, blau, gruen = (190, 30, 32), (242, 242, 236), (20, 20, 22), (16, 70, 150), (0, 125, 70)
    bg = {"hausnummer": blau, "feuerloescher": rot, "einfahrt": blau, "ausfahrt": blau}.get(motiv, weiss)
    im = Image.new("RGB", (B, H), bg); hm = Image.new("L", (B, H), 90); d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    r = int(min(B, H) * 0.035)
    d.rectangle([r, r, B - r, H - r], outline=weiss if bg != weiss else schwarz, width=max(3, r // 2)); dh.rectangle([r, r, B - r, H - r], outline=140, width=max(3, r // 2))
    cx, cy, R = B / 2, H * 0.40, min(B, H * 0.72) * 0.34
    if motiv in ("rauchverbot", "motor_aus"):
        if motiv == "rauchverbot":   # Zigarette mit Rauch
            d.rectangle([cx - R * 0.62, cy - R * 0.10, cx + R * 0.30, cy + R * 0.10], fill=schwarz)
            d.rectangle([cx + R * 0.34, cy - R * 0.10, cx + R * 0.52, cy + R * 0.10], fill=schwarz)
            for k in range(3): d.arc([cx + R * 0.30, cy - R * (0.95 - k * 0.12), cx + R * 0.62, cy - R * (0.25 - k * 0.12)], 200, 340, fill=schwarz, width=max(3, int(R * 0.06)))
        else:   # Zuendschluessel
            d.ellipse([cx - R * 0.55, cy - R * 0.25, cx - R * 0.05, cy + R * 0.25], outline=schwarz, width=max(4, int(R * 0.10)))
            d.rectangle([cx - R * 0.08, cy - R * 0.07, cx + R * 0.55, cy + R * 0.07], fill=schwarz)
            for k in range(3): d.rectangle([cx + R * (0.15 + k * 0.13), cy + R * 0.07, cx + R * (0.22 + k * 0.13), cy + R * 0.20], fill=schwarz)
        d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=rot, width=int(R * 0.18)); dh.ellipse([cx - R, cy - R, cx + R, cy + R], outline=150, width=int(R * 0.18))
        w = math.radians(45); d.line([(cx - R * math.cos(w) * 0.92, cy - R * math.sin(w) * 0.92), (cx + R * math.cos(w) * 0.92, cy + R * math.sin(w) * 0.92)], fill=rot, width=int(R * 0.18))
        txt = "Rauchen verboten" if motiv == "rauchverbot" else "Motor abstellen"
    elif motiv == "feuerloescher":
        d.rounded_rectangle([cx - R * 0.28, cy - R * 0.55, cx + R * 0.28, cy + R * 0.85], radius=R * 0.25, fill=weiss)
        d.rectangle([cx - R * 0.12, cy - R * 0.80, cx + R * 0.12, cy - R * 0.55], fill=weiss)
        d.line([(cx + R * 0.12, cy - R * 0.72), (cx + R * 0.55, cy - R * 0.60), (cx + R * 0.62, cy + R * 0.10)], fill=weiss, width=int(R * 0.10))
        dh.rounded_rectangle([cx - R * 0.28, cy - R * 0.55, cx + R * 0.28, cy + R * 0.85], radius=R * 0.25, fill=150)
        txt = "Feuerlöscher"
    elif motiv in ("einfahrt", "ausfahrt"):
        _pfeil(d, cx, cy, R * 1.7, weiss, R * 0.22); _pfeil(dh, cx, cy, R * 1.7, 150, R * 0.22)
        txt = "Einfahrt" if motiv == "einfahrt" else "Ausfahrt"
    else:   # Hausnummer
        f = P._font_passend("12", P.FONT_B, B * 0.7, H * 0.62)
        P._text(d, (cx, H * 0.48), "12", f, weiss, h=dh, hw=160); txt = None
    if txt:
        f = P._font_passend(txt, P.FONT_B, B * 0.84, H * 0.13)
        P._text(d, (B / 2, H * 0.86), txt, f, schwarz if bg == weiss else weiss, h=dh, hw=140)
    return P._fertig(im, hm, f"hinweis_{motiv}_{B}x{H}", schmutz=0.08)


# ---------------------------------------------------------------- Geometrie (Blender: Front = -y; Zellmitte y=0)
def dachschild(B, marke, laenge, art, alu, lack, L):
    """Leuchtkasten-Blende: Front-Acryl (UV 0..1), Alu-Profil oben/unten, Endkappen, Rueckwand, 2-3 Wandkonsolen hinten."""
    Hs, T = 0.80, 0.20; z0 = 0.10; x0, x1 = -laenge / 2, laenge / 2; yf = -T / 2
    pa, pn = dach_bild(marke, laenge - 0.06, Hs - 0.10, art); ms = P.mat_schild("schild_logo", pa, pn, rau=0.28)
    P.feld(B, ms, x0 + 0.03, x1 - 0.03, z0 + 0.05, z0 + Hs - 0.05, yf + 0.012, -1)
    for za, zb in ((z0, z0 + 0.05), (z0 + Hs - 0.05, z0 + Hs)):   # Rahmenprofil mit Klemmnut
        B.box(alu, x0, x1, yf, T / 2, za, zb, fase=0.006)
        B.box(alu, x0, x1, yf - 0.006, yf + 0.004, za + (0.035 if za == z0 else 0.0), za + (0.05 if za == z0 else 0.015), fase=0.002)
    for x in (x0, x1 - 0.03):
        B.box(alu, x, x + 0.03, yf, T / 2, z0, z0 + Hs, fase=0.006)                          # Endkappen
    B.box(lack, x0 + 0.03, x1 - 0.03, T / 2 - 0.004, T / 2, z0 + 0.05, z0 + Hs - 0.05, fase=0.0)   # Rueckwand
    B.box(lack, x0 + 0.03, x1 - 0.03, yf + 0.016, T / 2 - 0.004, z0 + 0.05, z0 + Hs - 0.05, fase=0.0) if False else None
    n = max(2, int(laenge) + 1) if laenge > 1.5 else 1
    for k in range(n):   # Konsolen (Winkel) + Stuetzrohr nach unten zur Blende
        x = 0 if n == 1 else x0 + 0.25 + k * (laenge - 0.5) / (n - 1)
        B.box(lack, x - 0.03, x + 0.03, T / 2, T / 2 + 0.06, z0 + 0.15, z0 + Hs - 0.15, fase=0.003)
        B.box(lack, x - 0.025, x + 0.025, T / 2 - 0.10, T / 2 + 0.06, 0.0, z0, fase=0.003)
    L.append(Vector((0, 0, z0 + Hs / 2)))
    return [((x0, yf - 0.01, 0), (x1, T / 2 + 0.06, z0 + Hs))]


def eckmodul(B, marke, alu, lack, L):
    """Aussenecke 90 Grad in einer Zelle: Schenkel vorn (Front -y, x -0,5..0,5) und Schenkel rechts (Front +x, y -0,5..0,5),
    Eckpfosten bei (+0,5/-0,5); Kastentiefe 0,20 m nach innen."""
    from mathutils import Matrix
    Hs, T, z0 = 0.80, 0.20, 0.10
    pa, pn = dach_bild(marke, 0.97, Hs - 0.10, "ecke"); ms = P.mat_schild("schild_logo", pa, pn, rau=0.28)
    P.feld(B, ms, -0.5, 0.47, z0 + 0.05, z0 + Hs - 0.05, -0.5 + 0.012, -1)                       # vorn
    f = P.feld(B, ms, -0.5, 0.47, z0 + 0.05, z0 + Hs - 0.05, -0.5 + 0.012, -1)                   # rechts (gedreht)
    f.data.transform(Matrix.Rotation(math.radians(90), 4, "Z"))                                   # Front -y -> +x, x -> y
    for za, zb in ((z0, z0 + 0.05), (z0 + Hs - 0.05, z0 + Hs)):
        B.box(alu, -0.5, 0.5, -0.5, -0.5 + T, za, zb, fase=0.006)
        B.box(alu, 0.5 - T, 0.5, -0.5 + T, 0.5, za, zb, fase=0.006)
    B.box(alu, 0.5 - 0.035, 0.5 + 0.0, -0.5 - 0.0, -0.5 + 0.035, z0, z0 + Hs, fase=0.008)   # Eckpfosten
    B.box(alu, -0.5, -0.47, -0.5, -0.5 + T, z0, z0 + Hs, fase=0.006)                          # Endkappe links
    B.box(alu, 0.5 - T, 0.5, 0.47, 0.5, z0, z0 + Hs, fase=0.006)                              # Endkappe hinten
    B.box(lack, -0.47, 0.5 - T, -0.5 + T - 0.004, -0.5 + T, z0 + 0.05, z0 + Hs - 0.05, fase=0.0)
    B.box(lack, 0.5 - T, 0.5 - T + 0.004, -0.5 + T, 0.47, z0 + 0.05, z0 + Hs - 0.05, fase=0.0)
    L.append(Vector((0.3, -0.3, z0 + Hs / 2)))
    return [((-0.5, -0.5, 0.0), (0.5, -0.5 + T, z0 + Hs)), ((0.5 - T, -0.5 + T, 0.0), (0.5, 0.5, z0 + Hs))]


def pfosten(B, zv, hoehe=2.40, x=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.030, depth=hoehe, location=(x, 0, hoehe / 2))
    o = bpy.context.object; o.data.materials.append(zv); B.obs.append(o)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.034, depth=0.03, location=(x, 0, hoehe + 0.005))   # Kappe
    o = bpy.context.object; o.data.materials.append(W.mat_einfach("kunststoff_schwarz", (0.03, 0.03, 0.03), 0.6, 0.0)); B.obs.append(o)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.045, depth=0.06, location=(x, 0, 0.03))             # Bodenhuelse
    o = bpy.context.object; o.data.materials.append(zv); B.obs.append(o)


def tafel(B, motiv, x0, x1, z0, z1, y, zv, seite=-1, schrauben=False):
    """Alu-Verbundplatte 4 mm mit Kantenbordierung, Rueckseite verzinkt; Schellen/Schrauben."""
    pa, pn = hinweis_bild(motiv, x1 - x0, z1 - z0); ms = P.mat_schild("schild_hinweis_" + motiv, pa, pn, rau=0.40)
    P.feld(B, ms, x0, x1, z0, z1, y, seite, dicke=0.004)
    B.box(zv, x0 + 0.01, x1 - 0.01, y + 0.004 if seite < 0 else y - 0.024, y + 0.024 if seite < 0 else y - 0.004, z0 + 0.01, z1 - 0.01, fase=0.002)   # Rueckenprofil
    if schrauben:
        for sx in (x0 + 0.025, x1 - 0.025):
            for sz in (z0 + 0.025, z1 - 0.025):
                bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.008, depth=0.004, rotation=(math.radians(90), 0, 0), location=(sx, y - 0.002 * -seite, sz))
                o = bpy.context.object; o.data.materials.append(zv); B.obs.append(o)


def schelle(B, zv, z, y_tafel):
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.036, depth=0.03, location=(0, 0, z))
    o = bpy.context.object; o.data.materials.append(zv); B.obs.append(o)
    B.box(zv, -0.02, 0.02, y_tafel, -0.03, z - 0.015, z + 0.015, fase=0.002)


def hinweis_pfosten(B, motiv, zv, doppel=None):
    b, h = 0.50, 0.70
    pfosten(B, zv)
    zt1 = 2.35; zt0 = zt1 - h
    y = -0.06
    tafel(B, motiv, -b / 2, b / 2, zt0, zt1, y, zv)
    for z in (zt0 + 0.10, zt1 - 0.10): schelle(B, zv, z, y + 0.024)
    if doppel:   # zweites Schild darunter (quer)
        tafel(B, doppel, -0.30, 0.30, zt0 - 0.47, zt0 - 0.05, y, zv)
        schelle(B, zv, zt0 - 0.26, y + 0.024)
    return [((-0.05, -0.05, 0), (0.05, 0.05, 2.4)), ((-b / 2, y - 0.01, zt0 - (0.47 if doppel else 0)), (b / 2, -0.03, zt1))]


def hinweis_wand(B, motiv, zv, quer=False):
    """Wandschild: 4 Schrauben, haengt an der Zellrueckseite (Wand), mittig in der Zelle (Zelle in Augenhoehe setzen)."""
    b, h = (0.60, 0.40) if quer else (0.40, 0.56)
    z0 = 0.5 - h / 2
    y = 0.5 - 0.004   # Sichtseite nach vorn (-y), Rueckseite an der Wand y=+0.5
    tafel(B, motiv, -b / 2, b / 2, z0, z0 + h, y - 0.024 - 0.004, zv, schrauben=True)
    return [((-b / 2, 0.44, z0), (b / 2, 0.5, z0 + h))]


VARIANTEN = (
    [(f"ls_block_schild_tankstelle_dach_{n}x1", "dach", n, "name") for n in (2, 3, 4)]
    + [("ls_block_schild_tankstelle_dach_24h_1x1", "dach", 1, "24h"), ("ls_block_schild_tankstelle_dach_ecke_1x1", "ecke", 1, "ecke")]
    + [(f"ls_block_schild_hinweis_{m}_pfosten_1x3", "pfosten", 0, m) for m in ("rauchverbot", "motor_aus", "einfahrt", "ausfahrt", "feuerloescher")]
    + [("ls_block_schild_hinweis_rauchverbot_motor_aus_pfosten_1x3", "doppel", 0, "rauchverbot")]
    + [(f"ls_block_schild_hinweis_{m}_wand_1x1", "wand", 0, m) for m in ("rauchverbot", "motor_aus", "feuerloescher", "hausnummer")]
    + [(f"ls_block_schild_hinweis_{m}_wand_quer_1x1", "wandquer", 0, m) for m in ("einfahrt", "ausfahrt")]
)


def bauen(name, art, n, motiv, marke="landtank"):
    W.reset(); B = W.Bau(name)
    alu = P.mat_alu(); lack = W.mat_lack(P.MARKEN[marke][2]); zv = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.38, 1.0)
    L = []
    if art == "dach": boxen = dachschild(B, marke, float(n), motiv, alu, lack, L)
    elif art == "ecke": boxen = eckmodul(B, marke, alu, lack, L)
    elif art == "pfosten": boxen = hinweis_pfosten(B, motiv, zv)
    elif art == "doppel": boxen = hinweis_pfosten(B, motiv, zv, doppel="motor_aus")
    elif art == "wand": boxen = hinweis_wand(B, motiv, zv)
    else: boxen = hinweis_wand(B, motiv, zv, quer=True)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.select_set(True)
    bpy.context.view_layer.objects.active = B.obs[0]; bpy.ops.object.join()
    ob = bpy.context.object; ob.name = name + "_mesh"; ob.data.name = ob.name; ob.parent = root
    for i, p in enumerate(L):
        mk = bpy.data.objects.new("ls_light", None); bpy.context.scene.collection.objects.link(mk); mk.location = p; mk.parent = root
    P.kollision(root, name, boxen)
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    bpy.ops.export_scene.gltf(filepath=p, use_selection=True, export_format="GLB", export_image_format="AUTO", export_yup=True)
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse, (L[0].z / max(masse[1], 1e-3)) if L else None


def lagen(pfad_glb, aus_dir, basis_id, zustand_suffix=""):
    """Einbaulagen: GLB-Wurzel in glTF-Z verschieben (Front = +Z glTF). _mitte = Original; _vorn: Vorderkante buendig an +0,5;
    _hinten: Rueckkante buendig an -0,5. Wandschilder sitzen schon hinten (Wand) -> _hinten = Original, _vorn/_mitte verschoben."""
    d = open(pfad_glb, "rb").read(); jl = struct.unpack("<I", d[12:16])[0]; j = json.loads(d[20:20 + jl]); rest = d[20 + jl:]
    vs = []   # Ausdehnung in z ueber POSITION-Accessoren (min/max) der Sichtnetze
    for m in j["meshes"]:
        if "col" in m.get("name", ""): continue
        for pr in m["primitives"]:
            a = j["accessors"][pr["attributes"]["POSITION"]]; vs.append((a["min"][2], a["max"][2]))
    zmin = min(v[0] for v in vs); zmax = max(v[1] for v in vs)
    erg = {}
    for lage, dz in (("mitte", -(zmin + zmax) / 2), ("vorn", 0.5 - zmax), ("hinten", -0.5 - zmin)):
        jj = json.loads(json.dumps(j)); root = jj["scenes"][0]["nodes"][0]
        jj["nodes"][root]["translation"] = [0.0, 0.0, round(dz, 4)]
        neu = basis_id + "_" + lage + zustand_suffix
        jj["nodes"][root]["name"] = neu
        js = json.dumps(jj, separators=(",", ":")).encode(); js += b" " * ((4 - len(js) % 4) % 4)
        out = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + len(rest)) + struct.pack("<I4s", len(js), b"JSON") + js + rest
        p = os.path.join(aus_dir, neu + ".glb"); open(p, "wb").write(out); erg[lage] = p
    return erg


if __name__ == "__main__":
    _a = sys.argv[sys.argv.index("--") + 1:]
    if len(_a) > 2 and _a[2] != "heil":
        P.ZUSTAND[0] = _a[2]; W.AUS = os.path.join(W.AUS, _a[2]); os.makedirs(W.AUS, exist_ok=True)
        P.TAUSCH = os.path.join(W.AUS, "tausch"); os.makedirs(P.TAUSCH, exist_ok=True)
        for v in VARIANTEN: bauen(*v)
        sys.exit(0)
    erg = {}
    for name, art, n, motiv in VARIANTEN:
        p, masse, hrel = bauen(name, art, n, motiv)
        e = {"pfad": p, "masse_m": masse, "zustand": "heil"}
        if hrel is not None:
            e.update({"braucht_strom": True, "licht": {"art": "flaeche_innen", "farbe": [1.0, 0.96, 0.9], "energie": 0.8, "reichweite_m": 4.0, "hoehe_rel": round(hrel, 2)},
                      "licht_zustand": "an", "tausch": {"marke": "landtank", "slots": ["schild_logo"]}})
        else:
            e["tausch"] = {"motiv": motiv, "slots": [s for s in ("schild_hinweis_" + motiv, "schild_hinweis_motor_aus") if art != "doppel" and s.endswith(motiv) or art == "doppel"]}
        erg[name] = e
    for m in P.MARKEN:   # Tauschbilder Dachschild je Lore-Name
        dach_bild(m, 2.94, 0.70, "name")
    json.dump(erg, open(os.path.join(W.AUS, "ergebnis.json"), "w"), indent=1, ensure_ascii=False)
