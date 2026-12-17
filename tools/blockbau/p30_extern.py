"""Eingebettete GLB-Bilder in einen gemeinsamen Texturordner auslagern (wie BB2 glbbau LS_TEXDIR, Absprache BB1 16.12.):
jedes Bild einmal als <tex>/<md5[:16]>.jpg|png, GLB verweist per relativer uri. Gleiche Bilder (Normal-/ARM-Karten der Scans in
allen Zustaenden) liegen nur einmal auf Platte und werden in Godot als eine Ressource geteilt (Platz + VRAM).
Aufruf: python p30_extern.py <texordner> <datei.glb> ...   (in place; Netze, Knoten, Clips unveraendert). Block-Bauer 3."""
import hashlib, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from p30_verkleinern import lesen, schreiben


def ohne_metadaten(daten, fn):
    """EXIF/ICC/XMP entfernen (BB1-Lauf 16.12.: Godot meldet Fremd-Metadaten). Name bleibt md5 der Originaldaten (Dedupe)."""
    import io
    from PIL import Image
    im = Image.open(io.BytesIO(daten)); raw = daten[:300000]
    if not (im.info.get("icc_profile") or im.info.get("exif") or b"Exif\x00" in raw or b"ns.adobe.com/xap" in raw or "XML:com.adobe.xmp" in im.info):
        return daten
    im.load(); sauber = im.copy(); sauber.info = {}; out = io.BytesIO()
    if fn.endswith(".png"): sauber.save(out, "PNG")
    else: sauber.convert("RGB").save(out, "JPEG", quality=92)
    return out.getvalue()


def auslagern(pfad, tex):
    js, bn = lesen(pfad)
    if not js.get("images"): return 0
    views = js["bufferViews"]
    teile = [bn[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in views]
    weg = set()
    for im in js["images"]:
        if "bufferView" not in im: continue
        k = im["bufferView"]; daten = teile[k]
        fn = hashlib.md5(daten).hexdigest()[:16] + (".png" if im.get("mimeType") == "image/png" else ".jpg")
        fp = os.path.join(tex, fn)
        if not os.path.exists(fp):
            os.makedirs(tex, exist_ok=True); open(fp, "wb").write(ohne_metadaten(daten, fn))
        im.clear(); im.update(uri=os.path.relpath(fp, os.path.dirname(os.path.abspath(pfad))).replace(os.sep, "/"), name=fn.split(".")[0])
        weg.add(k)
    # nicht mehr benutzte Views entfernen, Indizes umschreiben
    neu_idx = {}; neu_views = []; neu_bn = bytearray()
    for i, (v, t) in enumerate(zip(views, teile)):
        if i in weg: continue
        neu_bn += b"\x00" * ((4 - len(neu_bn) % 4) % 4)
        v["byteOffset"] = len(neu_bn); v["byteLength"] = len(t); neu_bn += t
        neu_idx[i] = len(neu_views); neu_views.append(v)
    js["bufferViews"] = neu_views
    for a in js.get("accessors", []):
        if "bufferView" in a: a["bufferView"] = neu_idx[a["bufferView"]]
        sp = a.get("sparse")
        if sp:
            sp["indices"]["bufferView"] = neu_idx[sp["indices"]["bufferView"]]; sp["values"]["bufferView"] = neu_idx[sp["values"]["bufferView"]]
    js["buffers"][0]["byteLength"] = len(neu_bn)
    schreiben(pfad, js, bytes(neu_bn))
    return len(weg)


if __name__ == "__main__":
    tex, glbs = sys.argv[1], sys.argv[2:]
    n = sum(auslagern(p, tex) for p in glbs)
    print(f"{len(glbs)} GLB, {n} Bilder ausgelagert, Texturordner {len(os.listdir(tex))} Dateien")
