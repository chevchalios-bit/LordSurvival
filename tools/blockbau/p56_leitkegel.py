"""P56 (Block-Bauer 3): Leitkegel und Leitbake (BlenderKit-Zuteilung 17.12. Nr 132 Worn Taped Traffic Cone / Nr 29 Damaged Traffic Cone
nur als Formvorlage; Eigenbau). Tankstelle, Werkstatt-Hof, Strasse, Baustelle. Statisch, kein Container.
Vorbild echte Leitkegel (DIN EN 13422): Kegel aus PVC orange-rot, 2 weisse retroreflektierende Manschetten, quadratischer schwarzer
Gummifuss mit Wulst; Leitbake: rot-weiss schraeg gestreifte Tafel auf Rohr in Recycling-Fussplatte.
Charakter (Lord 18:35/20:08): ausgeblichen, Abrieb an der Spitze, Klebeband-Flicken, abgerissene Reflexfolie, Stapelkegel.
Raster: alle 1x1, liegend B x T (Hoehe < 1 Zelle, Leitbake 1x2). Aufruf: python p56_leitkegel.py -- [nur=<id>]"""
import bpy, bmesh, os, sys, json, math, random
from mathutils import Vector
from PIL import Image, ImageDraw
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


def bake_mat(name):
    """Leitbake-Tafel: rot-weiss schraeg gestreift (45 Grad, nach unten zur Fahrbahn), Folie bestossen, Rand schwarz verschmutzt."""
    p = os.path.join(WB.AUS, name + "_tafel.png"); w, h = 256, 1024
    im = Image.new("RGB", (w, h), (226, 222, 210)); d = ImageDraw.Draw(im); st = 128
    for k in range(-12, 20):
        o = k * 2 * st
        d.polygon([(0, o), (w, o - w), (w, o - w + st), (0, o + st)], fill=(168, 28, 22))
    r = random.Random(name)
    for _ in range(140):   # Abrieb, Kratzer, abgeplatzte Folie
        x, y = r.randrange(w), r.randrange(h)
        d.line((x, y, x + r.randint(-25, 25), y + r.randint(-4, 4)), fill=(150, 146, 136), width=1)
    for _ in range(6):
        x, y = r.randrange(w), r.randrange(h); s = r.randint(8, 26)
        d.ellipse((x, y, x + s, y + s * 0.7), fill=(120, 118, 112))
    px = im.load()
    for y in range(h - 220, h):   # Spritzwasserdreck unten, nach oben auslaufend und fleckig
        t = (y - (h - 220)) / 220.0
        for x in range(w):
            a = min(1.0, max(0.0, t * t * (0.75 + 0.5 * r.random())))
            c = px[x, y]; px[x, y] = tuple(int(c[i] * (1 - a * 0.7) + (88, 78, 62)[i] * a * 0.7) for i in range(3))
    im.save(p)
    m = bpy.data.materials.new("schild_bake_" + name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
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


def zerstoeren(B, art, H, fb, Ht, W, D):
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
    teile = [o for o in B.obs if zmin(o) > 0.02 and not (art == "stapel" and zmin(o) < 0.20 + 0.04)]
    if art == "stapel": teile = [o for o in B.obs if zmin(o) >= 0.20 + 0.025]
    for o in list(teile):
        if zmin(o) > (0.20 if art == "stapel" else 0.0) + H * 0.80:   # Spitze abgerissen
            B.obs.remove(o); bpy.data.objects.remove(o); teile.remove(o)
    for o in teile:   # plattgefahren (Reifenspur): in y gestaucht, mittig eingeknickt; umgekippt liegend auf der Seite
        for v in o.data.vertices:
            v.co.y *= 0.55; v.co.z -= 0.0
        o.data.transform(Matrix.Translation((0.0, 0.0, 0.0)))
    z_unten = min(zmin(o) for o in teile)
    m = Matrix.Translation((-0.08 if art != "stapel" else 0.05, 0.10 if art != "stapel" else -0.31, 0.0)) @ Matrix.Rotation(math.radians(90), 4, "Y") @ Matrix.Translation((0, 0, -z_unten))
    for o in teile: o.data.transform(m)
    lo = min(min(v.co.x for v in o.data.vertices) for o in teile); hi = max(max(v.co.x for v in o.data.vertices) for o in teile)
    dz = -min(zmin(o) for o in teile) + 0.0
    sx = 0.0
    if hi > 0.48: sx = 0.48 - hi
    if lo + sx < -0.48: sx = -0.48 - lo
    for o in teile: o.data.transform(Matrix.Translation((sx, 0, dz)))
    vs = [v.co for o in B.obs for v in o.data.vertices]
    W2 = max(v.x for v in vs) - min(v.x for v in vs); D2 = max(v.y for v in vs) - min(v.y for v in vs)
    return max(v.z for v in vs), W2, D2


def leitkegel(name, H, fb, nman, art, seed, schaden=False):
    WB.reset(); B = WB.Bau(name); rnd = random.Random(seed)
    bleich = 0.80 if art == "geflickt" else 1.0   # PVC-Ton nach Foto 17.12. gemessen sRGB ~(207-215, 50-70, 30)
    r = {"pvc": WB.mat_einfach("pvc_leitkegel_orange" + ("_bleich" if bleich < 1 else ""), (0.72 * bleich + 0.10 * (1 - bleich), 0.068 * bleich + 0.06 * (1 - bleich), 0.013 + 0.03 * (1 - bleich)), 0.55, 0.0),
         "weiss": WB.mat_einfach("folie_reflex_weiss", (0.62, 0.62, 0.60), 0.35, 0.0),
         "gummi": WB.mat_einfach("gummi_recycling_schwarz", (0.011, 0.011, 0.010), 0.85, 0.0),
         "tape": WB.mat_einfach("gewebeband_grau", (0.22, 0.22, 0.21), 0.7, 0.0)}
    if art == "bake":
        F = 0.40; T = 0.40; Hb = 1.0
        gummi = r["gummi"]; stahl = WB.mat_einfach("stahl_verzinkt_beschlag", (0.48, 0.49, 0.50), 0.4, 1.0)
        B.box(gummi, -F / 2, F / 2, -T / 2, T / 2, 0.0, 0.06, fase=0.015)                                # Fussplatte
        B.box(gummi, -0.05, 0.05, -0.05, 0.05, 0.06, 0.11, fase=0.01)
        z0 = 0.07; Hb = 1.0
        tm = bake_mat(name[9:]); o = B.box(tm, -0.125, 0.125, -0.026, -0.0255, z0 + 0.04, z0 + Hb, fase=0.0); K.flaeche_uv(o, 0, 2)
        o2 = B.box(tm, -0.125, 0.125, 0.0255, 0.026, z0 + 0.04, z0 + Hb, fase=0.0); K.flaeche_uv(o2, 0, 2)
        tr = WB.mat_einfach("kunststoff_bake_rahmen", (0.55, 0.53, 0.50), 0.5, 0.0)
        B.box(tr, -0.13, 0.13, -0.025, 0.025, z0, z0 + Hb + 0.01, fase=0.008)                       # Hohlkammer-Brett 5 cm
        B.box(gummi, -0.15, 0.15, -0.06, 0.06, 0.06, 0.14, fase=0.01)                               # Steckaufnahme im Fuss
        Ht, W, D = z0 + Hb + 0.01, F, T
    elif art == "stapel":
        for k in range(3):   # unten groesser: Fussplatten und Kegelkragen stufen sich sichtbar ab (Pruefstelle 17.12.)
            kegel_bauen(B, r, H, fb, name, z=k * 0.10, manschetten=nman, dr=0.008 * (2 - k))
        Ht, W, D = H + 0.20 + 0.006, fb, fb
    else:
        kegel_bauen(B, r, H, fb, name, manschetten=nman, flicken=(art == "geflickt"))
        Ht, W, D = H + 0.006, fb, fb
    if schaden: Ht, W, D = zerstoeren(B, art, H, fb, Ht, W, D)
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
    json.dump(erg, open(os.path.join(WB.AUS, "leitkegel_ergebnis.json"), "w"), indent=1)
