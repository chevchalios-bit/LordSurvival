"""P56 (Block-Bauer 3): Leitkegel und Leitbake (BlenderKit-Zuteilung 17.12. Nr 132 Worn Taped Traffic Cone / Nr 29 Damaged Traffic Cone
nur als Formvorlage; Eigenbau). Tankstelle, Werkstatt-Hof, Strasse, Baustelle. Statisch, kein Container.
Vorbild echte Leitkegel (DIN EN 13422): Kegel aus PVC orange-rot, 2 weisse retroreflektierende Manschetten, quadratischer schwarzer
Gummifuss mit Wulst; Leitbake: rot-weiss schraeg gestreifte Tafel auf Rohr in Recycling-Fussplatte.
Charakter (Lord 18:35/20:08): ausgeblichen, Abrieb an der Spitze, Klebeband-Flicken, abgerissene Reflexfolie, Stapelkegel.
Raster: alle 1x1, liegend B x T (Hoehe < 1 Zelle, Leitbake 1x2). Aufruf: python p56_leitkegel.py -- [nur=<id>]"""
import bpy, bmesh, os, sys, json, math, random
from mathutils import Vector
from PIL import Image, ImageDraw
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB
import p44_kfz_werkbank as K

# id, Hoehe Kegel, Fussbreite, Manschetten, Art
VARIANTEN = [
    ("ls_block_leitkegel_50_1x1", 0.50, 0.30, 1, "kegel"),
    ("ls_block_leitkegel_75_1x1", 0.75, 0.40, 2, "kegel"),
    ("ls_block_leitkegel_geflickt_1x1", 0.70, 0.38, 2, "geflickt"),
    ("ls_block_leitkegel_stapel_1x1", 0.75, 0.40, 2, "stapel"),
    ("ls_block_leitbake_1x2", 1.00, 0.40, 0, "bake"),
    ("ls_block_leitbake_blinker_1x2", 1.00, 0.40, 0, "bake_leuchte"),   # Pruefstelle v4: Warnleuchte als Variante (ID ohne "leuchte": batteriebetrieben, kein Netzstrom-Licht)
]


def kegelstumpf(B, mat, r0, r1, z0, z1, a0=0.0, a1=2 * math.pi, seg=32, dicke=0.0, name=None):
    """Kegelstumpf-Mantel (r0 unten, r1 oben). dicke>0 = geschlossene Schale (Manschette/Band), sonst Vollkoerper mit Deckeln."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")
    voll = abs(a1 - a0 - 2 * math.pi) < 1e-6
    n = seg if voll else max(3, int(seg * (a1 - a0) / (2 * math.pi)))
    winkel = [a0 + (a1 - a0) * i / n for i in range(n + (0 if voll else 1))]
    def ring(r, z): return [bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for a in winkel]
    ua, ub = ring(r0, z0), ring(r1, z1)
    schichten = [(ua, ub)]
    if dicke > 0:
        ia, ib = ring(r0 - dicke, z0), ring(r1 - dicke, z1); schichten.append((ib, ia))
    m = len(winkel); kanten = range(m) if voll else range(m - 1)
    def quad(vs, rr):
        f = bm.faces.new(vs)
        for l in f.loops:
            c = l.vert.co; a = math.atan2(c.y, c.x) % (2 * math.pi)
            l[uv].uv = (a * rr, c.z)
        return f
    for (A, Bv) in schichten:
        for i in kanten:
            j = (i + 1) % m; quad([A[i], A[j], Bv[j], Bv[i]], (r0 + r1) / 2)
    if dicke > 0:
        for i in kanten:
            j = (i + 1) % m
            quad([ia[i], ia[j], ua[j], ua[i]], r0); quad([ub[i], ub[j], ib[j], ib[i]], r1)
        if not voll:
            quad([ua[0], ia[0], ib[0], ub[0]], r0); quad([ia[-1], ua[-1], ub[-1], ib[-1]], r0)
    else:
        bm.faces.new(list(reversed(ua))); bm.faces.new(ub)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name or "kegel"); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name or "kegel", me); bpy.context.scene.collection.objects.link(ob); B.obs.append(ob)
    return ob


def bild_mat(nm, grund, rau, art, seed, bleich=1.0):
    """Gebrauchte Oberflaeche als Bild (UV in Metern, Kachel 1 m): grauer Strassenschmutz unten, Reifenabrieb, Kratzer (Pruefstelle 17.12. v3)."""
    m = bpy.data.materials.get(nm)
    if m: return m
    from PIL import ImageFilter
    r = random.Random(seed); S = 1024
    im = Image.new("RGB", (S, S), grund); d = ImageDraw.Draw(im)
    for _ in range(260):   # leichte Fleckigkeit / UV-Ausbleichen
        x, y, rr = r.randrange(S), r.randrange(S), r.randint(20, 90); k = r.uniform(-0.05, 0.05)
        d.ellipse((x - rr, y - rr, x + rr, y + rr), fill=tuple(max(0, min(255, int(c * (1 + k)))) for c in grund))
    im = im.filter(ImageFilter.GaussianBlur(30)); d = ImageDraw.Draw(im)
    schmutz = (112, 104, 92)
    if art == "pvc":
        ab = Image.new("L", (S, S), 0); da = ImageDraw.Draw(ab)
        for _ in range(9):   # Pruefstelle v5: Reifenabrieb breit und weich (keine Filzstift-Striche)
            x, y = r.randrange(S), r.randint(500, 980); l = r.randint(120, 300); a = r.uniform(-0.35, 0.35)
            da.line((x, y, x + l * math.cos(a), y + l * math.sin(a)), fill=r.randint(70, 130), width=r.randint(28, 55))
        ab = ab.filter(ImageFilter.GaussianBlur(14))
        im = Image.composite(Image.new("RGB", (S, S), (58, 50, 44)), im, ab); d = ImageDraw.Draw(im)
    for _ in range(420 if art != "gummi" else 120):   # Kratzer hell
        x, y = r.randrange(S), r.randrange(S); l = r.randint(8, 70); a = r.uniform(0, 3.14)
        d.line((x, y, x + l * math.cos(a), y + l * math.sin(a)), fill=tuple(min(255, int(c * 0.85 + a_)) for c, a_ in zip(grund, ((44, 34, 8) if art == "pvc" else (60, 60, 60)))), width=1)
    px = im.load(); h0 = 330 if art != "gummi" else S   # Strassenschmutz von unten (v = 0 unten = Bildzeile S)
    for y in range(S - h0, S):
        t = (y - (S - h0)) / h0
        for x in range(0, S):
            a = min(0.85, t ** 1.6 * (0.55 + 0.6 * r.random())) if art != "gummi" else 0.18 + 0.35 * r.random() ** 3
            c = px[x, y]; px[x, y] = tuple(int(c[i] * (1 - a) + schmutz[i] * a) for i in range(3))
    for _ in range(300 if art != "gummi" else 600):   # Spritzer
        x, y = r.randrange(S), S - int(abs(r.gauss(0, 160))) - 1; s_ = r.randint(2, 7)
        d.ellipse((x, y, x + s_, y + s_ * 0.7), fill=(98, 90, 78))
    im = im.filter(ImageFilter.GaussianBlur(0.8))
    pth = os.path.join(WB.AUS, nm + ".png"); im.save(pth)
    m = bpy.data.materials.new(nm); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(pth); nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rau
    if art == "pvc":   # Pruefstelle v4: matter PVC-Kunststoff mit wenig Glanz, sonst hellt der Himmelsglanz das Orange lachsfarben auf
        b.inputs["Specular IOR Level"].default_value = 0.22
    return m


def bild_reifenspur():
    """Reifenspur quer ueber den plattgefahrenen Kegel: dunkler Gummiabrieb mit Profilquerrillen."""
    nm = "pvc_reifenspur"; m = bpy.data.materials.get(nm)
    if m: return m
    S = 512; im = Image.new("RGB", (S, S), (70, 52, 40)); d = ImageDraw.Draw(im); r = random.Random(7)
    for y in range(0, S, 24):
        d.rectangle((0, y, S, y + 11), fill=(30, 27, 25))
    for _ in range(400):
        x, y = r.randrange(S), r.randrange(S); d.point((x, y), fill=(110, 98, 84))
    pth = os.path.join(WB.AUS, nm + ".png"); im.save(pth)
    m = bpy.data.materials.new(nm); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(pth); nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.85
    return m


def bake_mat(name, alt=0.0):
    """Leitbake-Tafel: rot-weiss schraeg gestreift (45 Grad, nach unten zur Fahrbahn), Folie bestossen, Rand schwarz verschmutzt.
    alt 0,5 (verwittert): Weiss vergilbt, Rot blass, mehr Strassenschmutz; alt 1 (beschaedigt): dazu Folie an den Kanten abgeschabt."""
    p = os.path.join(WB.AUS, name + f"_tafel{int(alt * 10)}.png"); w, h = 256, 1024
    weiss_c = (226, 222, 210) if alt < 0.5 else (214, 204, 168); rot_c = (168, 28, 22) if alt < 0.5 else (172, 66, 54)
    im = Image.new("RGB", (w, h), weiss_c); d = ImageDraw.Draw(im); st = 128
    for k in range(-12, 20):
        o = k * 2 * st
        d.polygon([(0, o), (w, o - w), (w, o - w + st), (0, o + st)], fill=rot_c)
    r = random.Random(name)
    for _ in range(140):   # Abrieb, Kratzer, abgeplatzte Folie
        x, y = r.randrange(w), r.randrange(h)
        d.line((x, y, x + r.randint(-25, 25), y + r.randint(-4, 4)), fill=(150, 146, 136), width=1)
    for _ in range(6):
        x, y = r.randrange(w), r.randrange(h); s = r.randint(8, 26)
        d.ellipse((x, y, x + s, y + s * 0.7), fill=(120, 118, 112))
    d.rectangle((0, 0, w - 1, h - 1), outline=weiss_c, width=12)   # Pruefstelle v4: duenner weisser Rand wie Foto
    if alt >= 1:   # Folie an den Kanten abgeschabt: graues Traegerblech schaut durch
        for _ in range(26):
            sx = r.choice((0, w)); y = r.randrange(h); l = r.randint(20, 90)
            d.polygon([(sx, y), (sx + (1 if sx == 0 else -1) * r.randint(8, 30), y + l // 2), (sx, y + l)], fill=(150, 150, 146))
        # Pruefstelle v5: Reifenspur weich in die Folie gerieben (kein dunkles Rechteck): schraeges Band mit Profilrillen, Raender auslaufend
        from PIL import ImageFilter
        ov = Image.new("L", (w, h), 0); od = ImageDraw.Draw(ov); y0s = int(h * 0.70)
        for k in range(0, w + 60, 9):   # Profilrillen quer, leicht schraeg
            od.line((k - 30, y0s + 10, k, y0s + 150), fill=215, width=4)
        od.polygon([(0, y0s + 40), (w, y0s - 10), (w, y0s + 120), (0, y0s + 190)], fill=150)
        ov = ov.filter(ImageFilter.GaussianBlur(5))
        mk = Image.new("L", (w, h), 0); ImageDraw.Draw(mk).polygon([(0, y0s + 30), (w, y0s - 20), (w, y0s + 130), (0, y0s + 200)], fill=255)
        mk = mk.filter(ImageFilter.GaussianBlur(22)); ov = Image.fromarray(((np.asarray(ov, np.uint16) * np.asarray(mk, np.uint16)) // 255).astype(np.uint8))
        im = Image.composite(Image.new("RGB", (w, h), (52, 46, 40)), im, ov); d = ImageDraw.Draw(im)
    px = im.load(); hd = 220 if alt < 0.5 else 380
    for y in range(h - hd, h):   # Spritzwasserdreck unten, nach oben auslaufend und fleckig
        t = (y - (h - hd)) / float(hd)
        for x in range(w):
            a = min(1.0, max(0.0, t * t * (0.75 + 0.5 * r.random())))
            c = px[x, y]; px[x, y] = tuple(int(c[i] * (1 - a * 0.7) + (88, 78, 62)[i] * a * 0.7) for i in range(3))
    im.save(p)
    m = bpy.data.materials.new("schild_bake_" + name + f"_{int(alt * 10)}"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.4
    return m


def kegel_bauen(B, r, H, fb, nm, z=0.0, manschetten=2, flicken=False, dr=0.0):
    pvc, weiss, gummi, tape = r["pvc"], r["weiss"], r["gummi"], r["tape"]
    # Gummifuss: quadratische Platte mit Wulst
    B.box(gummi, -fb / 2, fb / 2, -fb / 2, fb / 2, z, z + 0.025, fase=0.012)
    rf = fb * 0.36 + dr; kegelstumpf(B, gummi, rf + 0.02, rf, z + 0.025, z + 0.045)
    ru, ro = rf - 0.004, 0.022 + dr
    kegelstumpf(B, pvc, ru, ro, z + 0.045, z + H)
    kegelstumpf(B, pvc, ro, ro * 0.8, z + H, z + H + 0.006)                         # Spitze abgerundet
    def rad(zz): return ru + (ro - ru) * (zz - z - 0.045) / (H - 0.045)
    baender = [(0.55, 0.70)] if manschetten == 1 else [(0.38, 0.50), (0.64, 0.76)]
    for i, (a, b) in enumerate(baender):
        za, zb = z + H * a, z + H * b
        if flicken and i == 1:   # Reflexfolie teilweise abgerissen
            kegelstumpf(B, weiss, rad(za) + 0.0025, rad(zb) + 0.0025, za, zb, 0.0, 4.1, dicke=0.0015)
        else:
            kegelstumpf(B, weiss, rad(za) + 0.0025, rad(zb) + 0.0025, za, zb, dicke=0.0015)
    if flicken:              # Klebeband-Flicken quer ueber einen Riss
        for k, (zz, a0) in enumerate(((0.30, 4.4), (0.33, 4.55), (0.86, 1.2))):
            za = z + H * zz
            kegelstumpf(B, tape, rad(za) + 0.0035, rad(za + 0.05) + 0.0035, za, za + 0.05, a0, a0 + 1.1, dicke=0.001)


def zerstoeren(B, art, H, fb, Ht, W, D, r=None):
    """Bauschaden (Quelle fuer _zerstoert, Pruefstelle 17.12.): Kegel plattgefahren, Spitze ab, umgekippt liegend in der Zelle;
    Stapel: oberster Kegel liegt daneben; Bake: Brett gebrochen und schief, Fuss verrutscht."""
    from mathutils import Matrix
    def zmax(o): return max(v.co.z for v in o.data.vertices)
    def zmin(o): return min(v.co.z for v in o.data.vertices)
    if art == "bake":
        brett = [o for o in B.obs if zmax(o) > 0.2]
        for o in brett:   # Brett oberhalb 0,75 m abgebrochen, Rest schief im Fuss
            bm = bmesh.new(); bm.from_mesh(o.data)
            weg = [v for v in bm.verts if v.co.z > 0.80 and v.co.x > -0.02]
            for v in weg: v.co.z = 0.80 - 0.10 * (v.co.x + 0.02)   # gezackte Bruchkante
            bm.to_mesh(o.data); bm.free()
            o.data.transform(Matrix.Translation((0, 0, 0.12)) @ Matrix.Rotation(math.radians(-13), 4, "Y") @ Matrix.Translation((0, 0, -0.12)))
        for o in B.obs: o.data.transform(Matrix.Translation((0.05, 0.04, 0)))
        return max(zmax(o) for o in B.obs), W, D
    # Pruefstelle v3: deutlich plattgefahren (oval, Knickfalten), Spitze abgerissen daneben, Reifenspur quer darueber
    zb = 0.20 if art == "stapel" else 0.0
    teile = [o for o in B.obs if zmin(o) >= zb + 0.024]
    zc = zb + 0.74 * H
    def jag(a): return 0.014 * math.sin(5 * a) + 0.008 * math.sin(11 * a + 1.0)
    spitzen = []
    for o in list(teile):
        bm = bmesh.new(); bm.from_mesh(o.data)
        for k in range(1, 22):   # Ringe einziehen, damit sich der Mantel falten laesst
            zz = zb + 0.024 + (H + 0.01) * k / 22
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, zz), plane_no=(0, 0, 1))
        bm.to_mesh(o.data); bm.free()
        if zmax(o) > zc:
            t = o.copy(); t.data = o.data.copy(); bpy.context.scene.collection.objects.link(t)
            for ob, aussen in ((o, True), (t, False)):
                bm = bmesh.new(); bm.from_mesh(ob.data)
                bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, zc), plane_no=(0, 0, 1), clear_outer=aussen, clear_inner=not aussen)
                for v in bm.verts:   # ausgefranste Rissante
                    if abs(v.co.z - zc) < 1e-4: v.co.z += jag(math.atan2(v.co.y, v.co.x))
                bm.to_mesh(ob.data); bm.free()
            if len(t.data.vertices): spitzen.append(t); B.obs.append(t)
            else: bpy.data.objects.remove(t)
        if not len(o.data.vertices): B.obs.remove(o); bpy.data.objects.remove(o); teile.remove(o)
    R = fb * 0.36 + 0.02
    xt = 0.42 * H   # Reifenspur quer ueber den liegenden Kegel
    for o in teile:
        if r["spur"].name not in o.data.materials: o.data.materials.append(r["spur"])
        si = list(o.data.materials).index(r["spur"].name) if False else len(o.data.materials) - 1
        for v in o.data.vertices:
            x, y, z = v.co.x, v.co.y, v.co.z - zb
            x, z = z, -x                                  # liegend: Kegelachse entlang x
            z = (z + R) * 0.34                            # plattgedrueckt
            fal = math.exp(-((x - xt) / 0.07) ** 2)
            z *= 1.0 - 0.45 * fal                          # Reifen drueckt tiefer ein
            z += 0.006 * math.sin(x * 52 + 0.7) * min(1.0, z / 0.03) + 0.004 * math.sin(y * 70)   # Knickfalten
            y *= 1.32 + 0.1 * fal                          # zur Seite gequetscht
            v.co = Vector((x, y, z))
        for pg in o.data.polygons:
            c = pg.center
            if abs(c.x - xt) < 0.075 and pg.normal.z > 0.3: pg.material_index = si
    for t in spitzen:   # Spitze liegt daneben, leicht gedreht
        for v in t.data.vertices:
            x, y, z = v.co.x, v.co.y, v.co.z - zc
            v.co = Vector((z, y, -x + 0.03))
        t.data.transform(Matrix.Rotation(math.radians(35), 4, "Z"))
    def lage(obs, ziel_x, ziel_y):
        vs = [v.co for o in obs for v in o.data.vertices]
        lo_x, hi_x = min(v.x for v in vs), max(v.x for v in vs); lo_y, hi_y = min(v.y for v in vs), max(v.y for v in vs)
        dz = -min(v.z for v in vs)
        dx = ziel_x - (lo_x + hi_x) / 2; dy = ziel_y - (lo_y + hi_y) / 2
        dx = min(dx, 0.47 - hi_x); dx = max(dx, -0.47 - lo_x); dy = min(dy, 0.47 - hi_y); dy = max(dy, -0.47 - lo_y)
        for o in obs: o.data.transform(Matrix.Translation((dx, dy, dz)))
    if art != "stapel":   # Fuss weggerutscht in die Ecke, leicht verdreht
        fuss = [o for o in B.obs if o not in teile and o not in spitzen]
        for o in fuss: o.data.transform(Matrix.Translation((-0.22, -0.26, 0)) @ Matrix.Rotation(math.radians(17), 4, "Z"))
    lage(teile, 0.0, 0.22 if art != "stapel" else -0.25)
    if spitzen: lage(spitzen, 0.30, -0.27 if art != "stapel" else 0.30)
    vs = [v.co for o in B.obs for v in o.data.vertices]
    W2 = max(v.x for v in vs) - min(v.x for v in vs); D2 = max(v.y for v in vs) - min(v.y for v in vs)
    return max(v.z for v in vs), W2, D2


def tafel_poly(B, mat, pts, y0, y1, z0, Hb, name="tafel"):
    """Tafelstueck aus xz-Umriss (gegen Uhrzeigersinn von vorn), zwischen y0 und y1 extrudiert; UV u=(x+0,125)/0,25, v=(z-z0)/Hb (Bild laeuft ueber Bruch weiter)."""
    bm = bmesh.new(); a = [bm.verts.new((x, y0, z)) for x, z in pts]
    if y1 is None:   # flache Folie: eine Flaeche, zeigt nach aussen (Vorzeichen von y0)
        f = bm.faces.new(a); f.normal_update()
        if (f.normal.y < 0) != (y0 < 0): f.normal_flip()
    else:
        c = [bm.verts.new((x, y1, z)) for x, z in pts]
        bm.faces.new(a); bm.faces.new(list(reversed(c))); n = len(pts)
        for i in range(n): bm.faces.new((a[(i + 1) % n], a[i], c[i], c[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = ((l.vert.co.x + 0.125) / 0.25, (l.vert.co.z - z0) / Hb)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); B.obs.append(o); return o


def bake_bauen(B, r, name, leuchte, schaden, stufe=0.0):
    """Leitbake nach Foto (Duelmen, Pruefstelle v5): flache Kunststofftafel 25 x 100 cm mit duennem weissem Rand und Griffbuegel oben,
    auf kurzem Rohrstiel mit Spalt ueber dem Fuss; Fuss lang und flach (80 cm quer zur Tafel) aus Recycling-Gummi mit schraegen
    Seiten, Griffmulden und Kufen. Variante Warnleuchte: gelbes Kunststoffgehaeuse mit runder oranger Linse.
    stufe 0,5 = verwittert (vergilbt, Schmutz), 1 = beschaedigt (Tafel verbogen, Folie abgeschabt, Reifenspur, Fuss verrutscht).
    Zerstoert: Tafel gezackt abgebrochen, Kopf liegt flach neben dem Fuss in der Zelle."""
    from mathutils import Matrix
    import p50_montiermaschine as MM
    gummi = r["gummi"]; tm = bake_mat(name[9:].split("_bauschaden")[0].split("_stufe")[0], 1.0 if schaden else stufe)
    weiss = WB.mat_einfach("kunststoff_bake_weiss", (0.62, 0.61, 0.57), 0.5, 0.0)
    schwarz = WB.mat_einfach("kunststoff_halter_schwarz", (0.03, 0.03, 0.03), 0.6, 0.0)
    rohr = WB.mat_einfach("stahl_rohr_verzinkt", (0.45, 0.46, 0.46), 0.45, 0.6)
    fuss = []
    # Fuss: Trapezprofil (unten 0,36, oben 0,22 breit, 9 cm hoch) laengs y, Kufen darunter, Griffmulden an den Enden
    pr = MM.profil(B, gummi, -0.40, 0.40, [(-0.18, 0.012), (0.18, 0.012), (0.11, 0.09), (-0.11, 0.09)], fase=0.02); pr.data.transform(Matrix.Rotation(math.radians(90), 4, "Z")); fuss.append(pr)
    for sx in (-0.13, 0.13): fuss.append(B.box(gummi, sx - 0.03, sx + 0.03, -0.39, 0.39, 0.0, 0.014, fase=0.004))      # Kufen
    for sy in (-0.31, 0.31): fuss.append(B.box(schwarz, -0.07, 0.07, sy - 0.045, sy + 0.045, 0.078, 0.0905, fase=0.004))   # Griffmulde (dunkel, vertieft wirkend)
    fuss.append(B.box(gummi, -0.05, 0.05, -0.05, 0.05, 0.09, 0.115, fase=0.008))                                   # Steckdom
    st = MM.zyl(B, rohr, (0, 0, 0.17), 0.021, 0.12, "Z", 16); teile_stiel = [st]                                   # Rohrstiel, Spalt Fuss-Tafel
    z0, Hb, dk = 0.20, 1.0, 0.009
    tafel = []
    if not schaden:
        um = [(-0.125, z0), (0.125, z0), (0.125, z0 + Hb), (-0.125, z0 + Hb)]
        tafel.append(tafel_poly(B, weiss, um, -dk, dk, z0, Hb, "tafel_koerper"))
        for sg in (-1, 1): tafel.append(tafel_poly(B, tm, um, sg * (dk + 0.0006), None, z0, Hb, "tafel_folie"))
        # Griffbuegel oben (schwarz): zwei Stege + Querholm
        for sx in (-0.07, 0.07): tafel.append(B.box(schwarz, sx - 0.012, sx + 0.012, -0.012, 0.012, z0 + Hb - 0.01, z0 + Hb + 0.06, fase=0.003))
        tafel.append(B.box(schwarz, -0.085, 0.085, -0.013, 0.013, z0 + Hb + 0.045, z0 + Hb + 0.07, fase=0.004))
        top = z0 + Hb + 0.07
        if stufe >= 1:   # beschaedigt: Tafel oben verbogen/verdreht, Reifenspur unten, Fuss verrutscht
            for o in tafel:
                for v in o.data.vertices:
                    t = max(0.0, (v.co.z - z0) / Hb); v.co.y += 0.06 * t * t; v.co.x += 0.015 * t * t * (1 if v.co.y > 0 else 1)
            for o in fuss + teile_stiel + tafel:
                o.data.transform(Matrix.Translation((0.04, 0.06, 0)) @ Matrix.Rotation(math.radians(9), 4, "Z"))
    else:
        rr = random.Random(name); xs = [-0.125 + 0.25 * i / 10 for i in range(11)]
        jag = [0.68 + 0.10 * (x + 0.125) + (0.0 if i in (0, 10) else rr.uniform(-0.035, 0.035)) for i, x in enumerate(xs)]
        unten = [(-0.125, z0), (0.125, z0)] + list(reversed(list(zip(xs, jag))))[0:11]
        oben = list(zip(xs, jag)) + [(0.125, z0 + Hb), (-0.125, z0 + Hb)]
        stueck = []
        for um, nm in ((unten, "stumpf"), (oben, "kopf")):
            g = [tafel_poly(B, weiss, um, -dk, dk, z0, Hb, nm + "_koerper")]
            for sg in (-1, 1): g.append(tafel_poly(B, tm, um, sg * (dk + 0.0006), None, z0, Hb, nm + "_folie"))
            stueck.append(g)
        for sx in (-0.07, 0.07): stueck[1].append(B.box(schwarz, sx - 0.012, sx + 0.012, -0.012, 0.012, z0 + Hb - 0.01, z0 + Hb + 0.06, fase=0.003))
        stueck[1].append(B.box(schwarz, -0.085, 0.085, -0.013, 0.013, z0 + Hb + 0.045, z0 + Hb + 0.07, fase=0.004))
        for o in stueck[0] + teile_stiel:   # Stumpf schief im Fuss
            o.data.transform(Matrix.Translation((0, 0, 0.115)) @ Matrix.Rotation(math.radians(-11), 4, "Y") @ Matrix.Translation((0, 0, -0.115)))
        for o in stueck[1]:   # Kopf flach neben dem Fuss
            o.data.transform(Matrix.Translation((0.33, -0.08, 0.0105)) @ Matrix.Rotation(math.radians(8), 4, "Z") @ Matrix.Rotation(math.radians(-90), 4, "X") @ Matrix.Translation((0, 0, -0.70)))
        top = max(v.co.z for o in stueck[0] for v in o.data.vertices)
    if leuchte:   # Warnleuchte nach Foto: gelbes Gehaeuse (Batteriekasten + runder Kopf), orange Linse mit schwarzem Ring
        gelb = WB.mat_einfach("kunststoff_warnleuchte_gelb", (0.86, 0.66, 0.03), 0.45, 0.0)
        linse = WB.mat_einfach("glas_warnleuchte_orange", (0.85, 0.22, 0.005), 0.22, 0.0)
        def lampe(M):
            ob = [B.box(gelb, -0.07, 0.07, -0.05, 0.05, 0.0, 0.09, fase=0.012)]                   # Batteriekasten
            ob.append(MM.zyl(B, gelb, (0, 0, 0.17), 0.105, 0.09, "Y", 32))                        # runder Kopf
            for sg in (-1, 1):
                ob.append(MM.zyl(B, schwarz, (0, sg * 0.047, 0.17), 0.088, 0.006, "Y", 32))
                ob.append(MM.zyl(B, linse, (0, sg * 0.051, 0.17), 0.078, 0.008, "Y", 32))
            for o in ob: o.data.transform(M)
        if not schaden:
            B.box(schwarz, -0.02, 0.02, -0.015, 0.015, z0 + Hb + 0.06, z0 + Hb + 0.10, fase=0.003)
            M = Matrix.Translation((0, 0, z0 + Hb + 0.10))
            if stufe >= 1: M = Matrix.Translation((0.04, 0.06, 0)) @ Matrix.Rotation(math.radians(9), 4, "Z") @ Matrix.Translation((0, 0.06, z0 + Hb + 0.10))
            lampe(M); top = z0 + Hb + 0.10 + 0.28
        else:   # Leuchte abgerissen, liegt vorn links in der Zelle
            lampe(Matrix.Translation((-0.32, -0.28, 0.0)) @ Matrix.Rotation(math.radians(90), 4, "Y") @ Matrix.Translation((0, 0, -0.07)))
    return top + 0.002, 0.40, 0.80


def leitkegel(name, H, fb, nman, art, seed, schaden=False, stufe=0.0):
    WB.reset(); B = WB.Bau(name); rnd = random.Random(seed)
    bleich = 0.80 if art == "geflickt" else 1.0   # PVC-Ton nach Foto 17.12. gemessen sRGB ~(207-215, 50-70, 30)
    # Pruefstelle v3: Heil auf Fotowert (207,50,31) im Bild gemessen -> Albedo sRGB (194,44,22), matt, gebraucht
    pvc_c = (206, 36, 0) if bleich == 1.0 else (206, 72, 18)   # Pruefstelle v4: im Bild lachs (Blau 48) -> Verkehrsorange fast ohne Blau
    r = {"pvc": bild_mat("pvc_leitkegel_orange" + ("_bleich" if bleich < 1 else ""), pvc_c, 0.78, "pvc", seed),
         "weiss": bild_mat("folie_reflex_weiss", (176, 176, 170), 0.55, "folie", seed + 1),
         "gummi": bild_mat("gummi_recycling_schwarz", (24, 24, 23), 0.92, "gummi", seed + 2),
         "tape": WB.mat_einfach("gewebeband_grau", (0.22, 0.22, 0.21), 0.7, 0.0),
         "spur": bild_reifenspur()}
    if art.startswith("bake"):
        Ht, W, D = bake_bauen(B, r, name, art == "bake_leuchte", schaden, stufe)
    elif art == "stapel":
        for k in range(3):   # unten groesser: Fussplatten und Kegelkragen stufen sich sichtbar ab (Pruefstelle 17.12.)
            kegel_bauen(B, r, H, fb, name, z=k * 0.10, manschetten=nman, dr=0.008 * (2 - k))
        Ht, W, D = H + 0.20 + 0.006, fb, fb
    else:
        kegel_bauen(B, r, H, fb, name, manschetten=nman, flicken=(art == "geflickt"))
        Ht, W, D = H + 0.006, fb, fb
    if schaden and not art.startswith("bake"): Ht, W, D = zerstoeren(B, art, H, fb, Ht, W, D, r)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.parent = root
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * min(W, 0.3), v.co.y * min(D, 0.3), (v.co.z + 0.5) * Ht))
    me = bpy.data.meshes.new("col"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(WB.AUS, name + ".glb"); WB.BW.export_gltf(p, export_image_format="AUTO")
    masse = [round(W, 3), round(Ht, 3), round(D, 3)]
    print("FERTIG", name, masse)
    return {name: {"pfad": p, "masse_m": masse, "zustand": "heil", "textur_quelle": "eigen (PVC/Gummi einfarbig, Bake eigene Grafik), Alterung p30 rust_coarse_01 CC0"}}


if __name__ == "__main__":
    opt = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
    erg = {}
    for i, v in enumerate(VARIANTEN):
        if opt.get("nur") and opt["nur"] != v[0]: continue
        erg.update(leitkegel(*v, seed=560 + i))
        leitkegel(v[0] + "_bauschaden", *v[1:], seed=560 + i, schaden=True)   # Quelle fuer _zerstoert, nicht selbst registriert
        if v[4].startswith("bake"):   # Pruefstelle v5: Bake-Stufen eigene Quellen (verwittert / beschaedigt)
            leitkegel(v[0] + "_stufe5", *v[1:], seed=560 + i, stufe=0.5); leitkegel(v[0] + "_stufe10", *v[1:], seed=560 + i, stufe=1.0)
    json.dump(erg, open(os.path.join(WB.AUS, "leitkegel_ergebnis.json"), "w"), indent=1)
