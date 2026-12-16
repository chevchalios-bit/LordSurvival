"""Gebrochene Aussenkanten an Beton-/Stahlbeton-Kantenbloecken (Ecke, Krone): 8-mm-Fase plus unregelmaessige Abplatzer als echte Geometrie.
Nachbearbeitung der fertigen GLB (Aufruf: python p29_betonkanten.py <assets/neue_bloecke>); die Verschiebung haengt nur vom Ort ab, ein zweiter Lauf aendert praktisch nichts."""
import glob, json, math, os, random, re, struct, sys, zlib

FASE, NAH = 0.011, 0.085
QUER = (0.008, 0.02, 0.038, 0.085)
EY = lambda x, z: ((0, x, 0.5), (2, z, 0.5))


def kanten(form):
    """Kanten als (Achse1, Seite1, Achse2, Seite2, Laengsachse): Ebenen Achse = Seite * 0,5 bzw. y = 1."""
    senk = [(0, 1, 2, 1, 1)]
    oben = [(1, 1, 2, 1, 0), (1, 1, 2, -1, 0)]
    return senk if form == "ecke" else oben if form == "krone" else senk + oben + [(1, 1, 0, 1, 2)]


def abplatzer(seed):
    """Hoechstens ein Abplatzer je Kante und Block (im Mittel alle ~1,5 m), 2 bis 4,5 cm tief, je Blockdatei anders."""
    r = random.Random(seed)
    if r.random() > 0.65: return []
    halb = r.uniform(0.04, 0.11)
    return [(r.uniform(halb + 0.05, 0.95 - halb), halb, r.uniform(0.022, 0.048), r.random() * 6.3)]


def schnitt(t, liste):
    c = FASE
    for m, halb, tief, ph in liste:
        d = abs(t - m) / halb
        if d < 1.0: c = max(c, FASE + tief * (1 - d * d) * (0.88 + 0.12 * math.sin(t * 90 + ph)))
    return c


def verschiebe(p, ks, chips, kern):
    p = list(p)
    for i, (a, sa, b, sb, l) in enumerate(ks):
        va = 1.0 if a == 1 else 0.5 * sa; vb = 0.5 * sb
        da, db = sa * (va - p[a]), sb * (vb - p[b])
        t = p[l] + (0.0 if l == 1 else 0.5)
        c = schnitt(t, chips[i]) + (0.006 if kern else 0.0)
        if da < NAH and db < NAH and da + db < c:
            d = (c - da - db) / 2; p[a] -= sa * d; p[b] -= sb * d
    return p


def nah_dran(p, ks):
    for nr, (a, sa, b, sb, l) in enumerate(ks):
        va = 1.0 if a == 1 else 0.5 * sa
        if abs(va - p[a]) < NAH and abs(0.5 * sb - p[b]) < NAH: return True
    return False


def schneiden(verts, tris, ks, chips):
    """Dreiecke in der Kantenzone an festen Ebenen zerschneiden (quer zur Kante fein, laengs alle 2 cm). Gemeinsame Kanten werden an denselben Punkten
    getrennt, Attribute linear mitgefuehrt; ausserhalb der Zone bleibt alles unveraendert."""
    neu = {}
    def punkt(i, j, ax, w):
        k = (min(i, j), max(i, j), ax, round(w, 5))
        if k not in neu:
            a, b = verts[k[0]], verts[k[1]]; f = (w - a[ax]) / (b[ax] - a[ax])
            v = [x + (y - x) * f for x, y in zip(a, b)]; v[ax] = w
            neu[k] = len(verts); verts.append(v)
        return neu[k]

    def schnitt_ebene(liste, ax, w, zone):
        aus = []
        for t in liste:            # konvexe Vielecke: erst am Ende in Dreiecke (sonst wachsen die Faecher quadratisch)
            vs = [verts[i] for i in t]
            d = [v[ax] - w for v in vs]
            if not (min(d) < -1e-5 and max(d) > 1e-5) or not zone(vs): aus.append(t); continue
            unten, oben = [], []
            for n in range(len(t)):
                i, j, di, dj = t[n], t[(n + 1) % len(t)], d[n], d[(n + 1) % len(t)]
                if di <= 1e-5: unten.append(i)
                if di >= -1e-5: oben.append(i)
                if (di < -1e-5 and dj > 1e-5) or (di > 1e-5 and dj < -1e-5):
                    m = punkt(i, j, ax, w); unten.append(m); oben.append(m)
            aus += [q for q in (unten, oben) if len(q) > 2]
        return aus

    for nr, (a, sa, b, sb, l) in enumerate(ks):
        va = 1.0 if a == 1 else 0.5 * sa; vb = 0.5 * sb
        def zone(vs, a=a, sa=sa, va=va, b=b, sb=sb, vb=vb):
            return min(sa * (va - v[a]) for v in vs) < NAH and min(sb * (vb - v[b]) for v in vs) < NAH
        def streifen(vs, a=a, sa=sa, va=va, b=b, sb=sb, vb=vb):      # laengs nur die schmalen Streifen an der Kante selbst
            return max(sa * (va - v[a]) for v in vs) < NAH + 0.011 and max(sb * (vb - v[b]) for v in vs) < NAH + 0.011
        for d in QUER:
            tris = schnitt_ebene(tris, a, va - sa * d, zone); tris = schnitt_ebene(tris, b, vb - sb * d, zone)
        for m, halb, _, _ in chips[nr]:                     # fein nur dort, wo ein Abplatzer sitzt
            for n in range(11):
                tris = schnitt_ebene(tris, l, m - halb + n * halb / 5 - (0.0 if l == 1 else 0.5), streifen)
    return [(q[0], q[n], q[n + 1]) for q in tris for n in range(1, len(q) - 1)]


def bearbeite(pfad, form):
    b = open(pfad, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); blob = bytearray(b[28 + n:])
    if j.get("extras", {}).get("ls_kanten"): return False
    ks = kanten(form); basis = zlib.crc32(os.path.basename(pfad).split("_1x1")[0].encode())
    chips = [abplatzer(basis + i) for i in range(len(ks))]

    def lies(i):
        a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]
        fmt = {5126: "f", 5123: "H", 5125: "I"}[a["componentType"]]; k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        gr = struct.calcsize(fmt) * k; schritt = v.get("byteStride", gr); o = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return [list(struct.unpack_from("<%d%s" % (k, fmt), blob, o + i * schritt)) for i in range(a["count"])]

    def neu(daten, ct, typ, grenzen=False):
        while len(blob) % 4: blob.append(0)
        o = len(blob); fmt = {5126: "f", 5125: "I"}[ct]
        for d in daten: blob.extend(struct.pack("<%d%s" % (len(d), fmt), *d))
        j["bufferViews"].append({"buffer": 0, "byteOffset": o, "byteLength": len(blob) - o})
        acc = {"bufferView": len(j["bufferViews"]) - 1, "componentType": ct, "count": len(daten), "type": typ}
        if grenzen: acc["min"] = [min(c) for c in zip(*daten)]; acc["max"] = [max(c) for c in zip(*daten)]
        j["accessors"].append(acc); return len(j["accessors"]) - 1

    for m in j["meshes"]:
        for p in m["primitives"]:
            name = j["materials"][p["material"]]["name"] if "material" in p else ""
            if not re.search("beton|mauergrund|wandset|bruch", name): continue
            attr = list(p["attributes"]); spalten = [lies(p["attributes"][a]) for a in attr]
            spalten.insert(0, spalten.pop(attr.index("POSITION"))); attr.insert(0, attr.pop(attr.index("POSITION")))
            breiten = [len(s[0]) for s in spalten]
            verts = [sum((s[i] for s in spalten), []) for i in range(len(spalten[0]))]
            idx = [x[0] for x in lies(p["indices"])] if "indices" in p else list(range(len(verts)))
            tris = schneiden(verts, [tuple(idx[i:i + 3]) for i in range(0, len(idx), 3)], ks, chips)
            kern = "mauergrund" in name or "bruch" in name
            bewegt = set()
            for i, v in enumerate(verts):
                q = verschiebe(v[:3], ks, chips, kern)
                if math.dist(q, v[:3]) > 1e-6: bewegt.add(i); v[:3] = q
            if "NORMAL" in attr:                      # verschobene Dreiecke bekommen ihre Flaechennormale (flach: Bruchflaeche)
                on = sum(breiten[:attr.index("NORMAL")]); fertig_t = []
                for t in tris:
                    if not bewegt.intersection(t): fertig_t.append(t); continue
                    a0, b0, c0 = (verts[i][:3] for i in t)
                    u = [b0[k] - a0[k] for k in range(3)]; w = [c0[k] - a0[k] for k in range(3)]
                    n3 = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]]
                    l = math.sqrt(sum(x * x for x in n3))
                    if l < 1e-10: continue
                    neu_t = []
                    for i in t:
                        v = list(verts[i]); v[on:on + 3] = [x / l for x in n3]; neu_t.append(len(verts)); verts.append(v)
                    fertig_t.append(tuple(neu_t))
                nutz = sorted({i for t in fertig_t for i in t}); um = {a_: k_ for k_, a_ in enumerate(nutz)}
                verts = [verts[i] for i in nutz]; tris = [tuple(um[i] for i in t) for t in fertig_t]
            o = 0
            for a, k in zip(attr, breiten):
                p["attributes"][a] = neu([v[o:o + k] for v in verts], 5126, "VEC%d" % k, a == "POSITION"); o += k
            p["indices"] = neu([[i] for t in tris for i in t], 5125, "SCALAR")
    # unbenutzte Accessoren/Views bleiben nicht zurueck: Puffer neu packen
    benutzt = set()
    for m in j["meshes"]:
        for p in m["primitives"]:
            benutzt.update(p["attributes"].values())
            if "indices" in p: benutzt.add(p["indices"])
    for an in j.get("animations", []):
        for s in an["samplers"]: benutzt.update((s["input"], s["output"]))
    acc_neu, views, puffer, karte, vkarte = [], [], bytearray(), {}, {}
    for i in sorted(benutzt):
        a = dict(j["accessors"][i]); vi = a["bufferView"]
        if vi not in vkarte:
            v = dict(j["bufferViews"][vi])
            while len(puffer) % 4: puffer.append(0)
            d = blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]; v["byteOffset"] = len(puffer); puffer.extend(d)
            vkarte[vi] = len(views); views.append(v)
        a["bufferView"] = vkarte[vi]; karte[i] = len(acc_neu); acc_neu.append(a)
    for im in j.get("images", []):
        if "bufferView" in im:
            v = dict(j["bufferViews"][im["bufferView"]])
            while len(puffer) % 4: puffer.append(0)
            d = blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]; v["byteOffset"] = len(puffer); puffer.extend(d)
            im["bufferView"] = len(views); views.append(v)
    for m in j["meshes"]:
        for p in m["primitives"]:
            p["attributes"] = {k: karte[v] for k, v in p["attributes"].items()}
            if "indices" in p: p["indices"] = karte[p["indices"]]
    for an in j.get("animations", []):
        for s in an["samplers"]: s["input"], s["output"] = karte[s["input"]], karte[s["output"]]
    j["accessors"], j["bufferViews"] = acc_neu, views
    while len(puffer) % 4: puffer.append(0)
    j["buffers"] = [{"byteLength": len(puffer)}]; j.setdefault("extras", {})["ls_kanten"] = 1
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    with open(pfad, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(puffer)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(puffer), b"BIN\0") + puffer)
    return True


if __name__ == "__main__":
    zahl = 0
    for f in sorted(glob.glob(sys.argv[1] + "/ls_block_wandset_*beton_*.glb")):
        t = re.search(r"beton_(krone_ecke|krone|ecke)(?:_v\d)?_1x1(?:_verwittert|_beschaedigt|_zerstoert)?(?:_v\d)?\.glb$", f.replace("\\", "/"))
        if t: zahl += bearbeite(f, t.group(1))
    print(zahl, "GLB mit gebrochenen Kanten")
