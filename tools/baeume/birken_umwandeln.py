"""Birken aus FC_BirchTreeSample (Fab, Lizenz Fab-Standard, nur privat) für LordSurvival umwandeln (Master v19 Kap. 04a, Stufe 5).

Die eingebetteten 1024er-Bilder der Fab-glb sind kaputte Ausschnitte; die UVs (TEXCOORD_0) zeigen aber direkt auf die
Original-Atlanten (T_BirchLeaves_*, T_BirchTree_01/02_*). Daher: nur Geometrie übernehmen, Bildtransformation verwerfen,
Texturen aus den Atlanten verkleinern.

Ausgabe je Baum eine glb ohne Bilder: Fläche 0 = rinde, Fläche 1 = laub, COLOR_0.a = Abstand von der Stammachse
(0 Stamm .. 1 Kronenrand, für den Wind im Shader). Normalkarten von DirectX (UE) nach OpenGL (Godot): Grün gespiegelt.

Aufruf: python3 -I birken_umwandeln.py <FC_BirchTreeSample/Lowland_TreeModels> <game/assets/baeume/birke>
"""
import json, struct, sys, os
import numpy as np
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
SRC, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)

# Baum -> Rindenatlas laut manifest.json (MI_BrichTrunk je Modell)
BAEUME = {
    "BirchTree_01/SM_BirchTree_01.glb": ("birke_01", 1),
    "BirchTree_02/SM_BirchTree_02.glb": ("birke_02", 2),
    "BirchTree_03/SM_BirchTree_03.glb": ("birke_03", 1),
    "BirchTree_04/SM_BirchTree_04.glb": ("birke_04", 2),
    "BirchTree_05/SM_BirchTree_05.glb": ("birke_05", 2),
    "BirchTree_06/SM_BirchTree_06.glb": ("birke_06", 2),
    "BirchTree_07/SM_BirchTree_07.glb": ("birke_07", 2),
    "BirchTree_08/SM_BirchTree_08.glb": ("birke_08", 2),
    "BirchSapling_03/SM_BirchTree_Sapling_03.glb": ("birke_jung_03", 2),
    "BirchSapling_02/SM_BirchTree_Sapling_02.glb": ("birke_jung_02", 2),
    "BirchSapling_01/SM_BirchTree_Sapling_01.glb": ("birke_jung_01", 2),
}


def lese(f):
    d = open(f, "rb").read()
    l = struct.unpack("<I", d[12:16])[0]
    j = json.loads(d[20:20 + l])
    off = 20 + l + 8

    def acc(i):
        a = j["accessors"][i]; bv = j["bufferViews"][a["bufferView"]]
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]
        s = off + bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        arr = np.frombuffer(d, dtype=dt, count=a["count"] * n, offset=s)
        return arr.reshape(-1, n) if n > 1 else arr

    prims = []
    for p in j["meshes"][0]["primitives"]:
        at = p["attributes"]
        mat = j["materials"][p["material"]]["name"].lower()
        prims.append(dict(
            laub="leaves" in mat,
            pos=acc(at["POSITION"]).astype(np.float32), nor=acc(at["NORMAL"]).astype(np.float32),
            tan=acc(at["TANGENT"]).astype(np.float32), uv=acc(at["TEXCOORD_0"]).astype(np.float32),
            idx=acc(p["indices"]).astype(np.uint32)))
    prims.sort(key=lambda p: p["laub"])  # rinde zuerst
    return prims


def schreibe(f, name, prims):
    allpos = np.concatenate([p["pos"] for p in prims])
    r_max = max(1e-3, float(np.percentile(np.hypot(allpos[:, 0], allpos[:, 2]), 99)))
    blob = bytearray(); views = []; accs = []; gprims = []

    def add(arr, target, typ, comp, minmax=False):
        nonlocal blob
        while len(blob) % 4: blob += b"\0"
        b = arr.tobytes(); views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(b), "target": target})
        blob += b
        a = {"bufferView": len(views) - 1, "componentType": comp, "count": int(arr.shape[0]), "type": typ}
        if minmax: a["min"] = arr.min(0).tolist(); a["max"] = arr.max(0).tolist()
        accs.append(a); return len(accs) - 1

    for k, p in enumerate(prims):
        reach = np.clip(np.hypot(p["pos"][:, 0], p["pos"][:, 2]) / r_max, 0, 1) if p["laub"] else np.zeros(len(p["pos"]))
        col = np.ones((len(p["pos"]), 4), np.float32); col[:, 3] = reach
        gprims.append({"attributes": {
            "POSITION": add(p["pos"], 34962, "VEC3", 5126, True), "NORMAL": add(p["nor"], 34962, "VEC3", 5126),
            "TANGENT": add(p["tan"], 34962, "VEC4", 5126), "TEXCOORD_0": add(p["uv"], 34962, "VEC2", 5126),
            "COLOR_0": add(col, 34962, "VEC4", 5126)},
            "indices": add(p["idx"], 34963, "SCALAR", 5125), "material": 1 if p["laub"] else 0})
    j = {"asset": {"version": "2.0", "generator": "LordSurvival birken_umwandeln.py"},
         "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": name, "mesh": 0}],
         "meshes": [{"name": name, "primitives": gprims}],
         "materials": [{"name": "rinde"}, {"name": "laub", "alphaMode": "MASK", "doubleSided": True}],
         "accessors": accs, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    js = json.dumps(j, separators=(",", ":")).encode()
    while len(js) % 4: js += b" "
    while len(blob) % 4: blob += b"\0"
    total = 12 + 8 + len(js) + 8 + len(blob)
    with open(f, "wb") as o:
        o.write(struct.pack("<III", 0x46546C67, 2, total))
        o.write(struct.pack("<II", len(js), 0x4E4F534A)); o.write(js)
        o.write(struct.pack("<II", len(blob), 0x004E4942)); o.write(blob)
    tris = sum(len(p["idx"]) // 3 for p in prims)
    h = float(allpos[:, 1].max())
    return tris, h, r_max


def bild(src, dst, size, normal=False, alpha=False, q=88):
    im = Image.open(src)
    im = im.convert("RGBA" if alpha else "RGB").resize((size, size), Image.LANCZOS)
    if alpha:
        # Leere Atlasflächen (dunkler Hintergrund) auf die mittlere Blattfarbe setzen, sonst werden
        # die Blätter in kleinen Mips dunkel (Bild-QS R2: dunkle Kronen bei 100–140 m)
        a = np.asarray(im).copy(); m = a[..., 3] >= 128
        a[~m, :3] = a[m, :3].mean(0).astype(np.uint8); im = Image.fromarray(a)
    if normal:
        a = np.asarray(im).copy(); a[..., 1] = 255 - a[..., 1]; im = Image.fromarray(a)
    im.save(dst, "WEBP", quality=q, method=6, exact=alpha)
    print("  ", os.path.basename(dst), size, os.path.getsize(dst) // 1024, "KB")


if __name__ == "__main__":
    info = {}
    for rel, (name, rinde) in BAEUME.items():
        t, h, r = schreibe(os.path.join(OUT, name + ".glb"), name, lese(os.path.join(SRC, rel)))
        info[name] = {"dreiecke": t, "hoehe_m": round(h, 2), "kronenradius_m": round(r, 2), "rinde": rinde}
        print(name, t, "Dreiecke, Höhe %.1f m" % h)
    T = os.path.join(SRC, "Textures")
    bild(os.path.join(T, "T_BirchLeaves_BC.png"), os.path.join(OUT, "laub_albedo.webp"), 2048, alpha=True, q=90)
    bild(os.path.join(T, "T_BirchLeaves_N.png"), os.path.join(OUT, "laub_normal.webp"), 1024, normal=True)
    bild(os.path.join(T, "T_BirchLeaves_SMRA.png"), os.path.join(OUT, "laub_smra.webp"), 1024)
    for k in (1, 2):
        bild(os.path.join(T, "T_BirchTree_0%d_BC.png" % k), os.path.join(OUT, "rinde%d_albedo.webp" % k), 2048)
        bild(os.path.join(T, "T_BirchTree_0%d_N.png" % k), os.path.join(OUT, "rinde%d_normal.webp" % k), 1024, normal=True)
        bild(os.path.join(T, "T_BirchTree_0%d_SMRA.png" % k), os.path.join(OUT, "rinde%d_smra.webp" % k), 1024)
    json.dump(info, open(os.path.join(OUT, "birken.json"), "w"), indent=1, ensure_ascii=False)
