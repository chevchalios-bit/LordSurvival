"""P43 (Block-Bauer 3): Aufwertung ls_block_hallenleuchte_haengend_1x1 im ALTEN Look (Lord 16.12. 17:36: alte Bloecke behalten
Look/ID/Masse, nur AAA-Qualitaet). Alt: dunkles rostiges Stahlgehaeuse 1,22 x 0,16 m an zwei Pendeln mit Deckenplatten, 0,42 m hoch.
Neu: gleiche Silhouette und Masse, aber echte Bauteile nach Foto-/Datenblattreferenz Industrie-Langfeldleuchte (Stahlblech-
Wanne, weiss emaillierter Reflektor, 2x T8-Roehren 0,9 m (Zelle 1 m) mit Fassungen, Schutzgitter, Pendelrohre mit Baldachin, Zuleitung).
Materialien: Lack/Rauheit aus Poly-Haven-Scan rusty_metal_02 (CC0, ueber p32), Rost/Zustaende danach mit p30_zustaende.py.
Funktion: Licht ueber Index (licht, hoehe_rel), braucht_strom. Alte Zustands-IDs _abgehaengt/_zerbrochen werden ebenfalls neu
gebaut (in der Zelle, nichts faellt heraus: Lord 14:07).
Aufruf: python p43_hallenleuchte.py -- <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math
from mathutils import Vector, Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W
import p44_kfz_werkbank as KW

ID = "ls_block_hallenleuchte_haengend_1x1"
L2, T2 = 0.49, 0.08          # halbe Laenge/Tiefe Gehaeuse 0,98 x 0,16 (Vorabpruefung 16.12.: alt 1,22 m ragte aus der 1x1-Zelle; 2x T8 0,9 m)


def zyl(B, mat, a, b, r, n=14):
    a, b = Vector(a), Vector(b); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.materials.append(mat)
    bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv[0] if bm.loops.layers.uv else bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x + l.vert.co.y, l.vert.co.z)
    bm.to_mesh(o.data); bm.free(); B.obs.append(o); return o


def kette(B, mat, x, z0, z1):
    """Rundstahlkette (alter Look): Glieder 28 mm, abwechselnd um 90 Grad gedreht."""
    n = max(1, int((z1 - z0) / 0.024))
    for k in range(n):
        z = z0 + k * (z1 - z0) / n
        if k % 2 == 0: B.box(mat, x - 0.009, x + 0.009, -0.0025, 0.0025, z, z + 0.03, fase=0.002)
        else: B.box(mat, x - 0.0025, x + 0.0025, -0.009, 0.009, z, z + 0.03, fase=0.002)


def streuscheibe_mat(alt=False):
    nm = "glas_streuscheibe_leucht" + ("_vergilbt" if alt else "")
    m = bpy.data.materials.get(nm)
    if m: return m
    from PIL import Image, ImageDraw, ImageFilter
    import random
    p = os.path.join(W.AUS, nm + ".png"); r = random.Random(43 + alt)
    grund = (176, 168, 140, 215) if alt else (214, 208, 186, 205)   # alt: Nikotin grau-gelblich (Pruefstelle v7c), nicht butterig
    im = Image.new("RGBA", (1024, 256), grund); d = ImageDraw.Draw(im)
    for v in (69, 187):   # zwei hellere Roehrenbaender (Roehren bei y = +-0,03 scheinen durch)
        for k in range(22):
            a_ = int(60 * (1 - k / 22)); d.rectangle((0, v - k, 1023, v + k), fill=(255, 250, 236, 0) if False else None)
            d.line((0, v - k, 1023, v - k), fill=(min(255, grund[0] + a_), min(255, grund[1] + a_), min(255, grund[2] + a_), grund[3]))
            d.line((0, v + k, 1023, v + k), fill=(min(255, grund[0] + a_), min(255, grund[1] + a_), min(255, grund[2] + a_), grund[3]))
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); do = ImageDraw.Draw(ov)   # Overlay: PIL ersetzt sonst Alpha statt zu mischen (Loecher in der Scheibe!)
    for _ in range(8):   # Staubwolken: schwach, weich
        x, y = r.randrange(1024), r.randint(30, 226); rr = r.randint(60, 140)
        do.ellipse((x - rr, y - rr * 0.3, x + rr, y + rr * 0.3), fill=(150, 135, 105, 22 if alt else 12))
    if alt:   # dunklere fleckige Fliegen-/Schmutzzone an beiden Enden
        for x0 in (0, 1023):
            for _ in range(14):
                x = abs(x0 - int(abs(r.gauss(0, 90)))); y = r.randint(20, 236); rr = r.randint(25, 70)
                do.ellipse((x - rr, y - rr * 0.6, x + rr, y + rr * 0.6), fill=(95, 82, 58, 40))
    for _ in range(55 if alt else 18):   # tote Fliegen innen, gesammelt an den Enden, klein
        x = int(abs(r.gauss(0, 150))); x = x if r.random() < 0.5 else 1023 - x
        y = r.randint(40, 216); s_ = r.randint(3, 6)
        do.ellipse((x + 1, y + 1, x + 1 + s_ * 1.3, y + 1 + s_), fill=(90, 80, 60, 70))
        do.ellipse((x, y, x + s_, y + s_ * 0.7), fill=(34, 30, 22, 220))
    for x in range(0, 1024, 4):   # Staubrand an den Laengsraendern
        do.line((x, 0, x, 10), fill=(140, 125, 95, 120)); do.line((x, 246, x, 255), fill=(140, 125, 95, 120))
    im = Image.alpha_composite(im, ov)
    im = im.filter(ImageFilter.GaussianBlur(1.0)); im.save(p)
    m = bpy.data.materials.new(nm); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); nt.links.new(t.outputs["Alpha"], b.inputs["Alpha"]); b.inputs["Roughness"].default_value = 0.45
    m.surface_render_method = "BLENDED"; m.use_backface_culling = False
    return m


def leuchte(name, art):
    """art: heil | abgehaengt (rechtes Pendel gerissen, Wanne haengt schraeg in der Zelle) | zerbrochen (Roehren gebrochen, Gitter verbogen)."""
    W.reset(); B = W.Bau(name)
    G = W.mat_lack("anthrazit"); Ref = W.mat_einfach("emaille_weiss", (0.62, 0.62, 0.58), 0.35, 0.0)   # Pruefstelle 17.12.: Grundton Anthrazit, Rost nur per p30-Kanten/Laeufer
    Gl = W.mat_einfach("roehre_opal", (0.86, 0.86, 0.84), 0.25, 0.0); Fa = W.mat_einfach("fassung_grau", (0.35, 0.35, 0.34), 0.5, 0.0)
    A = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0); Kd = W.mat_einfach("stahl_kette_dunkel", (0.17, 0.17, 0.165), 0.55, 1.0); K = W.mat_einfach("kabel_schwarz", (0.02, 0.02, 0.02), 0.55, 0.0)
    a0 = len(B.obs)
    # Wanne: Boden oben (Geraetetraeger), Seitenwangen schraeg nach aussen, Stirnkappen
    B.box(G, -L2, L2, -0.05, 0.05, 0.085, 0.10, fase=0.003)                                   # Geraetetraeger
    for s in (-1, 1):
        o = B.box(G, -L2, L2, -0.003, 0.003, 0.055, 0.10, fase=0.0015)                       # Wange oben dunkel (alter Look)
        o.data.transform(Matrix.Translation((0, s * 0.065, 0.05)) @ Matrix.Rotation(math.radians(-s * 18), 4, "X") @ Matrix.Translation((0, 0, -0.05)))
        if art == "zerbrochen" and s > 0: continue                                          # Reflektor/Wange vorn abgerissen
        o = B.box(Ref, -L2 + 0.004, L2 - 0.004, -0.0015, 0.0015, 0.005, 0.095, fase=0.0)     # Reflektor (unten aussen sichtbar, weiss)
        o.data.transform(Matrix.Translation((0, s * 0.060, 0.05)) @ Matrix.Rotation(math.radians(-s * 18), 4, "X") @ Matrix.Translation((0, 0, -0.05)))
        B.box(Ref, -L2, L2, s * (T2 - 0.012) - 0.004, s * (T2 - 0.012) + 0.004, 0.0, 0.008, fase=0.002)   # Boerdelkante unten
    B.box(Ref, -L2 + 0.01, L2 - 0.01, -0.05, 0.05, 0.080, 0.085, fase=0.0)                    # Reflektor oben
    for x in (-L2, L2 - 0.006):
        if art in ("beschaedigt", "zerbrochen") and x > 0: continue                         # rechte Stirnkappe fehlt
        B.box(G, x, x + 0.006, -T2, T2, 0.0, 0.10, fase=0.002)                                # Stirnkappen
    # Roehren T8 mit Fassungen
    for y in (-0.03, 0.03):
        for x in (-L2 + 0.035, L2 - 0.035):
            B.box(Fa, x - 0.018, x + 0.018, y - 0.015, y + 0.015, 0.045, 0.085, fase=0.004)
        if art == "zerbrochen" and y > 0:
            zyl(B, Gl, (-L2 + 0.05, y, 0.055), (-0.10, y, 0.055), 0.013)                     # Rest links
            zyl(B, Gl, (0.18, y, 0.055), (L2 - 0.05, y, 0.055), 0.013)                       # Rest rechts
        elif art == "beschaedigt" and y > 0:
            pass                                                                              # Roehre fehlt (BB1 17.12.: Zustaende unterscheidbar)
        elif not (art == "zerbrochen" and y < 0):
            zyl(B, Gl, (-L2 + 0.05, y, 0.055), (L2 - 0.05, y, 0.055), 0.013)
        else:
            zyl(B, Gl, (-L2 + 0.05, y, 0.055), (-L2 + 0.20, y, 0.055), 0.013)                 # Stummel
    # Streuscheibe (Original-Merkmal, Pruefstelle 17.12.): milchig, vergilbt, Fliegen-/Staubschatten innen; Roehren scheinen durch
    S = streuscheibe_mat(art == "verwittert")
    if art in ("heil", "abgehaengt", "verwittert"):
        B.box(S, -L2 + 0.008, L2 - 0.008, -T2 + 0.012, T2 - 0.012, 0.004, 0.008, fase=0.0)
    elif art == "beschaedigt":   # gesprungen: linke Haelfte im Rahmen, rechte Haelfte halb herausgeklappt (haengt an der Vorderkante)
        B.box(S, -L2 + 0.008, 0.06, -T2 + 0.012, T2 - 0.012, 0.004, 0.008, fase=0.0)
        o = B.box(S, 0.07, L2 - 0.008, -T2 + 0.012, T2 - 0.012, 0.004, 0.008, fase=0.0)
        o.data.transform(Matrix.Translation((0, -T2 + 0.012, 0.006)) @ Matrix.Rotation(math.radians(38), 4, "X") @ Matrix.Translation((0, T2 - 0.012, -0.006)))
    else:                        # zerbrochen: Scheibe fehlt, Scherben-Reste im Rahmen
        for (xa, xb, ya, yb) in ((-L2 + 0.008, -L2 + 0.16, -T2 + 0.012, -T2 + 0.035), (-0.12, 0.05, T2 - 0.03, T2 - 0.012),
                                 (0.25, L2 - 0.01, -T2 + 0.012, -T2 + 0.028), (-L2 + 0.008, -L2 + 0.05, -T2 + 0.012, T2 - 0.012)):
            B.box(S, xa, xb, ya, yb, 0.004, 0.008, fase=0.0)
    for o in B.obs:
        if o.data.materials and o.data.materials[0] == S: KW.flaeche_uv(o, 0, 1)
    for y in (-T2 + 0.010, T2 - 0.014):   # Rahmenleisten der Scheibe
        B.box(G, -L2 + 0.006, L2 - 0.006, y, y + 0.004, 0.0, 0.010, fase=0.001)
    # Typschild-Klebeetikett auf der Stirn (hell)
    B.box(W.mat_einfach("etikett_hell", (0.70, 0.68, 0.60), 0.5, 0.0), L2, L2 + 0.001, -0.03, 0.03, 0.03, 0.07, fase=0.0)
    wanne = B.obs[a0:]
    lift = 0.19 if art == "abgehaengt" else 0.0; sh = 0.0                                              # abgehaengt: Kette links kuerzer, damit die steile Leuchte in der Zelle bleibt
    for o in wanne: o.data.transform(Matrix.Translation((0, 0, lift)))
    # Pendel, Baldachine, Zuleitung
    pend = []
    for s in (-1, 1):
        x = s * (L2 - 0.15)
        p0 = len(B.obs)
        if not (art == "abgehaengt" and s > 0): zyl(B, A, (x, 0, 0.10 + lift), (x, 0, 0.11 + lift), 0.018)                                          # Gewindestutzen
        if not (art == "abgehaengt" and s > 0):
            kette(B, Kd, x, 0.11 + lift, 0.395)                                                       # Kette (alter Look)
        else:
            kette(B, Kd, x, 0.21, 0.395)                                                       # gerissener Kettenrest haengt an der rechten Platte
        pend.append(B.obs[p0:])
        B.box(G, x - 0.075, x + 0.075, -0.032, 0.032, 0.395, 0.42, fase=0.003)               # Deckenplatte rechteckig (Original)
    if art == "zerbrochen":   # Delle: Gehaeuse in der Mitte eingeknickt (von unten sichtbar)
        for o in wanne:
            for v in o.data.vertices:
                v.co.z -= (0.10 * math.exp(-((v.co.x - 0.12) / 0.16) ** 2) + 0.035 * max(0.0, 1 - abs(v.co.x - 0.12) / 0.05)) * (1.0 if v.co.y > -0.02 else 0.6)   # Pruefstelle v7d: tiefer + Knick in der Wannenkante
    if art in ("beschaedigt", "zerbrochen"):   # Wanne leicht verdreht (Pendel verbogen)
        for o in wanne: o.data.transform(Matrix.Rotation(math.radians(4 if art == "zerbrochen" else 2.5), 4, "X"))
    if art == "abgehaengt":   # rechtes Ende sackt ab: Drehung um das linke Pendel, bleibt in der Zelle (z >= 0)
        um = Vector((-(L2 - 0.15), 0, 0.105 + lift))
        m = Matrix.Translation(um) @ Matrix.Rotation(math.radians(80), 4, "Y") @ Matrix.Translation(-um)
        for o in wanne: o.data.transform(m)   # Kettenrest rechts bleibt an der Platte (v7c: schwebte mitgedreht in der Luft)
        st = m @ Vector(((L2 - 0.15), 0, 0.11 + lift))                                                # Stutzen rechts nach dem Absacken
        pass   # Stutzen rechts abgerissen, kein freies Kettenstueck (Pruefstelle 17.12.)
        zmin = min((o.matrix_world @ v.co).z for o in wanne for v in o.data.vertices)
        if zmin < 0:
            for o in B.obs: o.data.transform(Matrix.Translation((0, 0, -zmin)))
            sh = -zmin
    ende = Vector((-L2 + 0.39, 0.02, 0.10 + lift))                                                   # Zuleitung: Decke -> Geraetetraeger, weich durchhaengend
    if art == "abgehaengt": ende = m @ ende + Vector((0, 0, sh))
    anf = Vector((-L2 + 0.30, 0.02, 0.398 + sh))
    B.box(G, anf.x - 0.04, anf.x + 0.04, -0.02, 0.06, 0.398 + sh, 0.42 + sh, fase=0.004)                    # Abzweigdose an der Decke
    kp = [anf.lerp(ende, t) + Vector((0.05 * math.sin(math.pi * t), 0, -0.03 * math.sin(math.pi * t))) for t in [i / 8 for i in range(9)]]
    for qa, qb in zip(kp, kp[1:]): zyl(B, K, qa, qb, 0.004, n=6)
    # wie alt: haengt an der Zellendecke (z 0,58 .. 1,00)
    hoch = 1.0 - max((o.matrix_world @ v.co).z for o in B.obs for v in o.data.vertices)
    for o in B.obs: o.data.transform(Matrix.Translation((0, 0, hoch)))
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.parent = root
    mk = bpy.data.objects.new("ls_light", None); bpy.context.scene.collection.objects.link(mk); mk.location = (0, 0, 0.04 + hoch); mk.parent = root
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * 2 * L2, v.co.y * 2 * T2, 0.05 + hoch + v.co.z * 0.10))
    me = bpy.data.meshes.new(name + "_0-colonly"); bm.to_mesh(me); bm.free()
    co = bpy.data.objects.new(name + "_0-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    W.BW.export_gltf(p, export_image_format="AUTO")
    vs = [o.matrix_world @ v.co for o in bpy.data.objects if o.type == "MESH" and "col" not in o.name for v in o.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    print("FERTIG", name, masse)
    return p, masse


LICHT = {"art": "roehre", "farbe": [0.95, 0.97, 1.0], "energie": 2.0, "reichweite_m": 9.0, "hoehe_rel": 0.62}

if __name__ == "__main__":
    erg = {}
    leuchte(ID + "_alterquelle", "verwittert")   # Quelle fuer _verwittert: vergilbte Scheibe, mehr Fliegen
    p, m = leuchte(ID + "_bauschaden", "beschaedigt")   # Quelle fuer den Zustand _beschaedigt (p30), nicht selbst registriert
    for suff, art, lz in (("", "heil", "an"), ("_abgehaengt", "abgehaengt", "flackert"), ("_zerbrochen", "zerbrochen", "aus")):
        p, m = leuchte(ID + suff, art)
        erg[ID + suff] = {"pfad": p, "masse_m": m, "zustand": "heil" if not suff else suff[1:], "braucht_strom": True, "licht": LICHT, "licht_zustand": lz}
    json.dump(erg, open(os.path.join(W.AUS, "hallenleuchte_ergebnis.json"), "w"), indent=1)
