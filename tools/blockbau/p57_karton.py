"""P57 (Block-Bauer 3): Wellpappkartons mit Klappen (BlenderKit-Zuteilung 17.12. Nr 18 Cardboard Box 01 nur als Formvorlage;
Eigenbau). Lager, Werkstatt, Laden, Wohnung. Container (Lord 16.12. 11:36): vier Deckelklappen = Knoten tuer_1..4,
p36 legt Kartonklappen an der Aussenkante nach aussen um (Regel "karton"), Ruhelage zu.
Vorbild echte Faltkartons (FEFCO 0201): zwei lange Aussenklappen ueber zwei kurzen Innenklappen, Klebeband ueber der Mittelnaht,
Wellpappe-Kante sichtbar, Griffloecher beim Umzugskarton, Filzstift-Beschriftung, Versandetikett, Feuchte-/Druckstellen.
Textur: eigene Pappe-Grafik (Fasern, Feuchtefleck, Schuhabdruck, Knickfalten), keine Fremdtextur.
Raster liegend B x T. Aufruf: python p57_karton.py -- <aus> <texordner> [nur=<id>]"""
import bpy, bmesh, os, sys, json, random, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

# id, Breite, Tiefe, Hoehe, Aufschrift (Filzstift), Griffloecher, Anzahl gestapelt
VARIANTEN = [
    ("ls_block_karton_klein_1x1", 0.40, 0.30, 0.30, "SCHRAUBEN\nM8", False, 1),
    ("ls_block_karton_mittel_1x1", 0.60, 0.40, 0.40, "KUECHE\nGLAS!", False, 1),
    ("ls_block_karton_umzug_1x1", 0.64, 0.38, 0.40, "BUECHER\nWOHNZ.", True, 1),
    ("ls_block_karton_lang_1x1", 0.95, 0.30, 0.25, "LEISTEN", False, 1),
    ("ls_block_karton_stapel_1x2", 0.60, 0.40, 0.40, "LAGER 3", False, 3),
]
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"


def pappe_bild(name, seed):
    """1 m Pappe: Kraftbraun, Fasern, Wellen-Durchdruck (5 mm), Feuchtefleck, Knickfalten, Kratzer."""
    p = os.path.join(WB.AUS, f"pappe_{name}.png")
    rnd = np.random.default_rng(seed); gr = 1024
    y, x = np.mgrid[0:gr, 0:gr].astype(np.float32)
    basis = np.array([126, 103, 78], np.float32)   # Pruefstelle 18.12. v5: Kraftbraun grau-braun (v4 wirkte cremeweiss wie Papier)
    fein = rnd.normal(0, 1, (gr, gr)).astype(np.float32)
    fein = np.asarray(Image.fromarray(((fein * 30) + 128).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 128 - 1
    grob = np.asarray(Image.fromarray(rnd.integers(0, 255, (48, 48), dtype=np.uint8)).resize((gr, gr), Image.BICUBIC).filter(ImageFilter.GaussianBlur(28)), np.float32) / 128 - 1   # v4: weich, sonst Putzflecken-Raster
    welle = 0.5 + 0.5 * np.sin(x / gr * 200 * 2 * math.pi)            # 5 mm Wellen schwach durchgedrueckt
    h = 1 + 0.08 * fein + 0.05 * grob - 0.02 * welle   # v4: Fasern wie Foto, Wolken schwach
    alb = basis[None, None] * h[..., None]
    im = Image.fromarray(alb.clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(im, "RGBA"); r = random.Random(seed)
    for _ in range(0):   # v4: Feuchteflecken kommen aus dem Backen je Stufe (hell sichtbare Ellipsen auf heil entfernt)
        cx, cy, rr = r.randrange(gr), r.randrange(gr), r.randint(60, 160)
        d.ellipse((cx - rr, cy - rr * 0.7, cx + rr, cy + rr * 0.7), fill=(90, 62, 36, 40), outline=(70, 46, 26, 90), width=4)
    for _ in range(18):  # Knickfalten / Kratzer hell
        x0, y0 = r.randrange(gr), r.randrange(gr)
        d.line((x0, y0, x0 + r.randint(-120, 120), y0 + r.randint(-20, 20)), fill=(190, 160, 120, 90), width=2)
    for _ in range(2):   # Schuhabdruck (Profilstreifen)
        cx, cy = r.randrange(gr), r.randrange(gr)
        for k in range(8):
            d.rectangle((cx, cy + k * 12, cx + 70, cy + k * 12 + 5), fill=(60, 50, 40, 55))
    im.save(p)
    return p


def mat_pappe(name, seed):
    m = bpy.data.materials.new("pappe_" + name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(pappe_bild(name, seed))
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.88
    return m


def filz_mat(name, text):
    """Filzstift auf Pappe: Pappgrund, schwarze schraege Schrift, leicht verwischt."""
    p = os.path.join(WB.AUS, f"filz_{name}.png")
    bg = (126, 103, 78); im = Image.new("RGB", (512, 256), bg); r = random.Random(name)   # v5: Edding direkt auf Kraftpappe, handschriftlich schraeg
    f = ImageFont.truetype("/usr/share/fonts/truetype/freefont/FreeSansBoldOblique.ttf", 62)
    zeilen = text.split("\n")
    for i, z in enumerate(zeilen):
        x = 256 - len(z) * 19 + r.uniform(-20, 20); y = 128 + (i - (len(zeilen) - 1) / 2) * 84
        for ch in z:   # Buchstaben einzeln gekippt/versetzt wie mit der Hand
            g = Image.new("L", (90, 100), 0); ImageDraw.Draw(g).text((45, 50), ch, fill=235, font=f, anchor="mm")
            g = g.rotate(r.uniform(-10, 10), resample=Image.BICUBIC)
            im.paste((30, 26, 24), (int(x) - 45, int(y + r.uniform(-5, 5)) - 50), g); x += f.getlength(ch) * r.uniform(0.95, 1.08)
    im = im.rotate(r.uniform(-7, 7), fillcolor=bg).filter(ImageFilter.GaussianBlur(0.7))
    im.save(p)
    m = bpy.data.materials.new("schild_filz_" + name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.85
    return m


def ein_karton(B, P, tape, kante, W, D, H, z, name, text, griff, oben_offen_knoten, rnd):
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2; w = 0.004; zt = z + H
    for (a, b, c, e) in ((x0, x0 + w, y0, y1), (x1 - w, x1, y0, y1), (x0, x1, y0, y0 + w), (x0, x1, y1 - w, y1)):
        B.box(P, a, b, c, e, z, zt - 0.004, fase=0.0035)   # v5: Knickkanten gerundet
    B.box(P, x0, x1, y0, y1, z, z + w, fase=0.0)
    B.box(kante, x0 + w, x1 - w, y0 + w, y1 - w, z + w, z + w + 0.001, fase=0.0)                     # Innenboden dunkler
    # Deckelklappen: kurze Innenklappen (x-Seiten), lange Aussenklappen (y-Seiten) mit kleinem Spalt in der Mitte
    nm = (lambda k: f"tuer_{k}") if oben_offen_knoten else (lambda k: None)
    B.box(P, x0, x0 + W * 0.30, y0 + 0.01, y1 - 0.01, zt - 0.008, zt - 0.004, fase=0.0, name=nm(3))
    B.box(P, x1 - W * 0.30, x1, y0 + 0.01, y1 - 0.01, zt - 0.008, zt - 0.004, fase=0.0, name=nm(4))
    B.box(P, x0, x1, y0, -0.002, zt - 0.004, zt, fase=0.0018, name=nm(1))
    B.box(P, x0, x1, 0.002, y1, zt - 0.004, zt, fase=0.0018, name=nm(2))
    B.box(kante, x0 + 0.004, x1 - 0.004, -0.0025, 0.0025, zt - 0.0045, zt - 0.0041, fase=0.0)   # v5: Mittelfuge dunkel sichtbar
    # Klebeband ueber die Mittelnaht, vorn/hinten ein Stueck herunter; bei offenem Karton (Container) aufgeschlitzt
    bt = 0.048
    if oben_offen_knoten:
        B.box(tape, x0 - 0.0006, x1 + 0.0006, -bt / 2, -0.0022, zt, zt + 0.0006, fase=0.0, name=nm(1))   # v5: durchgehender Streifen, an der Fuge aufgeschlitzt
        B.box(tape, x0 - 0.0006, x1 + 0.0006, 0.0022, bt / 2, zt, zt + 0.0006, fase=0.0, name=nm(2))
    else:
        B.box(tape, x0 - 0.0006, x1 + 0.0006, -bt / 2, bt / 2, zt + 0.0008, zt + 0.0016, fase=0.0)
    for sx in (x0, x1):
        B.box(tape, sx - 0.0006 if sx < 0 else sx, sx if sx < 0 else sx + 0.0006, -bt / 2, bt / 2, zt - rnd.uniform(0.05, 0.10), zt, fase=0.0)
    # Griffloecher (Umzugskarton): dunkle Schlitze an den Schmalseiten
    if griff:
        for sx in (x0, x1):
            B.box(kante, sx - 0.0008 if sx < 0 else sx, sx if sx < 0 else sx + 0.0008, -0.05, 0.05, zt - 0.09, zt - 0.065, fase=0.0)
    # Filzstift-Beschriftung vorn + Versandetikett seitlich
    if text:
        fm = filz_mat(name[9:] + f"_{int(z * 100)}", text); bw = min(W * 0.6, 0.34)
        o = B.box(fm, -bw / 2 + rnd.uniform(-0.03, 0.03), bw / 2, y0 - 0.0008, y0, z + H * 0.35, z + H * 0.35 + bw / 2, fase=0.0); K.flaeche_uv(o, 0, 2)
    if "klein" not in name: return
    et = K.aufkleber_mat("karton_etikett", "PAKET\nRABENMARK", (232, 230, 222), (40, 40, 44))
    o = B.box(et, x1, x1 + 0.0008, y0 + D * 0.2, y0 + D * 0.2 + 0.10, z + H * 0.45, z + H * 0.45 + 0.05, fase=0.0); K.flaeche_uv(o, 1, 2)


def verbeulen(B, W, D, Ht, st, rnd):
    """Bauschaden (Pruefstelle: Stufen muessen sich unterscheiden): Deckel sackt in der Mitte ein, eine obere Ecke eingedrueckt,
    Seitenwaende leicht ausgebeult. st 0,5 = verwittert (nur durchgesackt), 1 = beschaedigt."""
    ex, ey = rnd.choice((-1, 1)) * W / 2, -D / 2
    for o in B.obs:
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 0.06], cuts=6, use_grid_fill=True)
        for v in bm.verts:
            x, y, z = v.co; zt = Ht
            if z > zt - 0.09:   # Deckel sackt ein (Mitte am tiefsten), Waende oben ziehen mit
                g = math.exp(-((x / (W * 0.38)) ** 2 + (y / (D * 0.42)) ** 2)) * (1 - min(1, (zt - z) / 0.09))
                v.co.z -= 0.045 * st * g
            dk = math.sqrt((x - ex) ** 2 + (y - ey) ** 2 + (z - zt) ** 2)
            if st >= 1 and dk < 0.16:   # Ecke eingedrueckt
                k = (1 - dk / 0.16) ** 2
                v.co.x -= math.copysign(0.05 * k, ex); v.co.y += 0.04 * k; v.co.z -= 0.06 * k
            bx = abs(x) / (W / 2); by = abs(y) / (D / 2)
            if (bx > 0.97 or by > 0.97) and z < zt - 0.03:   # Waende leicht ausgebeult
                b = math.sin(math.pi * min(1, z / zt)) * 0.012 * st
                if by > 0.97: b *= math.cos(math.pi * x / W)
                else: b *= math.cos(math.pi * y / D)
                if bx > 0.97: v.co.x += math.copysign(b, x)
                if by > 0.97: v.co.y += math.copysign(b, y)
        bm.to_mesh(o.data); bm.free()


def karton(name, W, D, H, text, griff, n, seed, schaden=0.0):
    WB.reset(); B = WB.Bau(name); rnd = random.Random(seed)
    P = mat_pappe(name[9:], seed)
    tape = WB.mat_einfach("klebeband_braun", (0.30, 0.22, 0.13), 0.3, 0.0)   # Foto: transparentes Paketband, braungrau
    kante = WB.mat_einfach("pappe_innen_dunkel", (0.12, 0.08, 0.05), 0.9, 0.0)
    for k in range(n):
        ein_karton(B, P, tape, kante, W, D, H, k * H, name, text if k == n - 1 or k == 0 else "", griff, k == n - 1, rnd)
    # v5: heil schon leicht gestaucht/abgegriffen; 0,5 verwittert; 1 beschaedigt; 2 zerstoert (zerdrueckt, Klappe aufgerissen)
    verbeulen(B, W, D, n * H, min(1.0, schaden) if schaden else 0.15, random.Random(seed + 7))
    if schaden >= 2:   # Pruefstelle 18.12.: zerstoert = flach zerdrueckt in der Zelle, nicht gekippt
        Ht0 = n * H; Hz = Ht0 * 0.58; rr = random.Random(seed + 11)
        for o in B.obs:
            for v in o.data.vertices:
                x, y, z = v.co; t = z / Ht0
                bau = math.sin(math.pi * min(1.0, t)) * 0.035          # Waende quellen beim Zerdruecken aus
                v.co.x += math.copysign(min(bau, max(0.0, (0.98 - W) / 2)), x) * min(1.0, abs(x) / (W / 2)) ** 3   # Zelle halten (lang 0,95 m)
                v.co.y += math.copysign(bau, y) * min(1.0, abs(y) / (D / 2)) ** 3
                v.co.z = z * 0.58 - 0.05 * t * math.exp(-((x / (W * 0.4)) ** 2 + (y / (D * 0.45)) ** 2)) * t   # Deckel tief eingesunken
        for o in B.obs:   # vordere Deckelklappe aufgerissen: steht schraeg nach vorn-oben
            if o.name.split(".")[0] != "tuer_1": continue
            a_ = math.radians(rr.uniform(55, 70))
            for v in o.data.vertices:
                dy, dz = v.co.y - (-D / 2), v.co.z - Hz
                v.co.y = -D / 2 + dy * math.cos(a_) - dz * math.sin(a_)
                v.co.z = Hz + dy * math.sin(a_) + dz * math.cos(a_)
        name = name + "_bauschaden2"
    elif schaden: name = name + ("_bauschaden1" if schaden >= 1 else "_bauschaden0")
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    teile = WB.BW.knoten_bilden(B.obs, name, root, fest_name=name + "_korpus")
    WB.BW.animieren(teile, name)
    Ht = n * H
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * W, v.co.y * D, (v.co.z + 0.5) * Ht))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    masse = [round(W + 0.002, 3), round(Ht + 0.001, 3), round(D + 0.002, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": p, "masse_m": masse, "zustand": "heil", "textur_quelle": "eigen (Pappe-Grafik p57, Filzstift, Etikett)"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        erg.update(karton(*v, seed=570 + i))
        karton(*v, seed=570 + i, schaden=0.5); karton(*v, seed=570 + i, schaden=1.0); karton(*v, seed=570 + i, schaden=2.0)   # Quellen verwittert/beschaedigt/zerstoert
    json.dump(erg, open(os.path.join(WB.AUS, "karton_ergebnis.json"), "w"), indent=1)
