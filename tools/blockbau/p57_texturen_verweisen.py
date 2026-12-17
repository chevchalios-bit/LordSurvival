"""Muster-GLBs aus p57: Texturen, die es bytegleich schon im Spiel gibt (p41), dort verweisen statt doppelt ablegen.
Aufruf: python p57_texturen_verweisen.py <erzeugt> <ziel>"""
import filecmp, glob, json, os, shutil, struct, sys

QUELLE, ZIEL = sys.argv[1], sys.argv[2]
SPIEL = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "neue_bloecke", "bb1", "dachrinne", "tex")
os.makedirs(os.path.join(ZIEL, "tex"), exist_ok=True)
for datei in glob.glob(os.path.join(QUELLE, "*.glb")):
    b = open(datei, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); rest = b[20 + n:]
    for im in j.get("images", []):
        name = os.path.basename(im["uri"]); eigen = os.path.join(QUELLE, "tex", name); alt = os.path.join(SPIEL, name)
        if os.path.exists(alt) and filecmp.cmp(eigen, alt, False): im["uri"] = os.path.relpath(alt, ZIEL).replace("\\", "/")
        else: shutil.copyfile(eigen, os.path.join(ZIEL, "tex", name)); im["uri"] = "tex/" + name
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    open(os.path.join(ZIEL, os.path.basename(datei)), "wb").write(struct.pack("<4sII", b"glTF", 2, 20 + len(js) + len(rest)) + struct.pack("<I4s", len(js), b"JSON") + js + rest)
