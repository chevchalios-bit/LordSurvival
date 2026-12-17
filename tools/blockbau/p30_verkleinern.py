"""Verkleinert eingebettete Bilder in GLB-Dateien ohne Blender (Netze, Knoten, Clips open/close bleiben bit-gleich).
- Bilder ohne genutzten Alphakanal -> JPEG (Qualitaet 88), mit Alpha (Glas, Lochwand) -> PNG
- Kantenlaenge hoechstens --max (Standard 2048, Lehre LP-20: 1024 an Moebeln aus 1 m zu weich), Lackbilder (fast einfarbig) --lack 512
- schreibt in place; Ausgabe: alte/neue Groesse je Datei
Aufruf: python p30_verkleinern.py [--max 2048] [--lack 512] <datei.glb> ...
Block-Bauer 3, 16.12. (Repo-Budget neue_bloecke ~1 GB)."""
import io, json, struct, sys
from PIL import Image


def lesen(pfad):
    d = open(pfad, "rb").read()
    assert d[:4] == b"glTF"
    off = 12; js = bn = None
    while off < len(d):
        ln, typ = struct.unpack("<I4s", d[off:off + 8])
        if typ == b"JSON": js = json.loads(d[off + 8:off + 8 + ln])
        elif typ == b"BIN\x00": bn = d[off + 8:off + 8 + ln]
        off += 8 + ln
    return js, bn


def schreiben(pfad, js, bn):
    j = json.dumps(js, separators=(",", ":")).encode()
    j += b" " * ((4 - len(j) % 4) % 4)
    bn += b"\x00" * ((4 - len(bn) % 4) % 4)
    ges = 12 + 8 + len(j) + 8 + len(bn)
    with open(pfad, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, ges))
        f.write(struct.pack("<I4s", len(j), b"JSON")); f.write(j)
        f.write(struct.pack("<I4s", len(bn), b"BIN\x00")); f.write(bn)


def bild_neu(daten, name, gmax, glack):
    im = Image.open(io.BytesIO(daten)); im.load()
    alpha = im.mode in ("RGBA", "LA") and im.getchannel("A").getextrema()[0] < 250
    grenze = glack if name.lower().startswith("lack_") else gmax
    if max(im.size) > grenze:
        f = grenze / max(im.size); im = im.resize((max(1, round(im.size[0] * f)), max(1, round(im.size[1] * f))), Image.LANCZOS)
    out = io.BytesIO()
    if alpha:
        im.save(out, "PNG"); return out.getvalue(), "image/png"
    im.convert("RGB").save(out, "JPEG", quality=88, icc_profile=None, exif=b"", subsampling=0 if "nor" in name.lower() or "nrm" in name.lower() else 2)
    return out.getvalue(), "image/jpeg"


def verkleinern(pfad, gmax=2048, glack=2048):   # Lord 16.12. 18:29 kein Limit: Lack nicht mehr 512 (Texeldichte < 200 px/m)
    js, bn = lesen(pfad)
    if not js.get("images"): return len(bn or b""), len(bn or b"")
    views = js["bufferViews"]
    teile = [bn[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in views]
    for im in js["images"]:
        if "bufferView" not in im: continue
        k = im["bufferView"]; neu, mime = bild_neu(teile[k], im.get("name", ""), gmax, glack)
        if len(neu) < len(teile[k]) or mime != im.get("mimeType"):
            teile[k] = neu; im["mimeType"] = mime
    # Puffer neu legen (4-Byte-Ausrichtung), Accessor-Offsets innerhalb der Views bleiben
    neu_bn = bytearray()
    for v, t in zip(views, teile):
        neu_bn += b"\x00" * ((4 - len(neu_bn) % 4) % 4)
        v["byteOffset"] = len(neu_bn); v["byteLength"] = len(t); neu_bn += t
    js["buffers"][0]["byteLength"] = len(neu_bn)
    alt = len(bn); schreiben(pfad, js, bytes(neu_bn))
    return alt, len(neu_bn)


if __name__ == "__main__":
    a = sys.argv[1:]; gmax, glack = 2048, 2048
    if "--max" in a: i = a.index("--max"); gmax = int(a[i + 1]); del a[i:i + 2]
    if "--lack" in a: i = a.index("--lack"); glack = int(a[i + 1]); del a[i:i + 2]
    s0 = s1 = 0
    for p in a:
        x, y = verkleinern(p, gmax, glack); s0 += x; s1 += y
        print(f"{p}: {x // 1024} -> {y // 1024} KB")
    print(f"gesamt {s0 // 1048576} -> {s1 // 1048576} MB")
