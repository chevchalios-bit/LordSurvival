"""Entfernt Bild-Metadaten verlustfrei (BB1-Lauf 17.12.: Godot-Test meldet PNG cICP/eXIf/oFFs/iCCP und JPEG APP1/APP2).
JPEG: APP1..APP15-Segmente (Exif, XMP, ICC) werden aus dem Datenstrom geschnitten, Bilddaten bleiben bitgleich.
PNG: nur kritische Chunks + tRNS bleiben. Aufruf: python3 p30_metadaten_weg.py <ordner>"""
import glob, os, struct, sys


def jpg(d):
    if d[:2] != b"\xff\xd8": return d
    out = bytearray(d[:2]); i = 2
    while i < len(d) and d[i] == 0xFF:
        m = d[i + 1]
        if m == 0xDA: out += d[i:]; return bytes(out)
        l = struct.unpack(">H", d[i + 2:i + 4])[0]
        if not (0xE1 <= m <= 0xEF): out += d[i:i + 2 + l]
        i += 2 + l
    out += d[i:]; return bytes(out)


def png(d):
    if d[:8] != b"\x89PNG\r\n\x1a\n": return d
    out = bytearray(d[:8]); i = 8
    while i < len(d):
        l = struct.unpack(">I", d[i:i + 4])[0]; t = d[i + 4:i + 8]
        if t in (b"IHDR", b"PLTE", b"tRNS", b"IDAT", b"IEND", b"gAMA"): out += d[i:i + 12 + l]
        i += 12 + l
        if t == b"IEND": break
    return bytes(out)


if __name__ == "__main__":
    n = 0
    for f in glob.glob(os.path.join(sys.argv[1], "**", "*"), recursive=True):
        if not f.lower().endswith((".jpg", ".jpeg", ".png")): continue
        d = open(f, "rb").read(); e = (png if f.lower().endswith(".png") else jpg)(d)
        if e != d: open(f, "wb").write(e); n += 1
    print("bereinigt", n)
