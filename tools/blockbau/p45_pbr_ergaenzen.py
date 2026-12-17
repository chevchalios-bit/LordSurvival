"""P45 (Block-Bauer 3): PBR vervollstaendigen (Lord 15.12. 22:10: jeder texturierte Slot Albedo + Normal(GL) + ORM, sonst keine 9).
Vorabpruefung 16.12. (docs/qs/BLOCKBAU_BESCHLEUNIGEN.md): 383 BB3-Bloecke mit Lack-/Verbund-/Schild-Slots ohne Normal bzw. ORM.
Reines Python (ohne Blender): ergaenzt in GLBs mit ausgelagerten Texturen (bb3/tex per uri) fehlende Karten durch zwei gemeinsame,
selbst berechnete Kacheln (keine Fremdquelle):
- lack_nor: feine Lack-Orangenhaut + Mikrokratzer als Normalmap (OpenGL, +Y), nahtlos kachelnd, Staerke ueber normalTexture.scale
- lack_orm: R = Okklusion ~1 mit leichter Wolke, G = Rauheitsvariation 0,82..1 (glTF multipliziert mit roughnessFactor,
  die Materialrauheit bleibt also erhalten), B = 1 (Metallwert kommt weiter aus metallicFactor)
Vorhandene Karten bleiben unangetastet. Aufruf: python p45_pbr_ergaenzen.py <glb-ordner> <tex-ordner>"""
import json, os, struct, sys, glob
import numpy as np
from PIL import Image

N_NAME, O_NAME = "pbr_lack_nor", "pbr_lack_orm"


def _rauschen(n, groesse, seed, oktaven):
    """Nahtloses Rauschen per FFT-Filter (Kachel n x n)."""
    r = np.random.default_rng(seed); f = np.fft.fftfreq(n)
    fx, fy = np.meshgrid(f, f); k = np.sqrt(fx ** 2 + fy ** 2) + 1e-6
    out = np.zeros((n, n))
    for o in range(oktaven):
        w = np.fft.fft2(r.standard_normal((n, n)))
        band = np.exp(-((k * groesse / (2 ** o)) ** 2)) * (1.0 - np.exp(-((k * groesse * 4 / (2 ** o)) ** 2)))
        out += np.real(np.fft.ifft2(w * band)) / (1.6 ** o)
    out -= out.min(); return out / (out.max() or 1)


def kacheln_bauen(tex):
    n = 1024
    pn, po = os.path.join(tex, N_NAME + ".jpg"), os.path.join(tex, O_NAME + ".jpg")
    if not os.path.exists(pn):
        h = _rauschen(n, 180, 11, 3) * 0.6 + _rauschen(n, 40, 12, 2) * 0.4      # Orangenhaut
        r = np.random.default_rng(13)
        for _ in range(140):   # Mikrokratzer (nahtlos ueber modulo)
            x, y = r.integers(n, size=2); ln = r.integers(20, 160); a = r.uniform(0, np.pi)
            t = np.arange(ln); xs = (x + t * np.cos(a)).astype(int) % n; ys = (y + t * np.sin(a)).astype(int) % n
            h[ys, xs] -= 0.25
        gy, gx = np.gradient(np.pad(h, 1, mode="wrap"))
        gx, gy = gx[1:-1, 1:-1] * 3.0, gy[1:-1, 1:-1] * 3.0
        nz = 1.0 / np.sqrt(gx ** 2 + gy ** 2 + 1)
        img = np.stack([-gx * nz, gy * nz, nz], -1) * 0.5 + 0.5     # OpenGL: +Y gruen nach oben
        Image.fromarray((img * 255).astype(np.uint8)).save(pn, quality=92)
    if not os.path.exists(po):
        ao = 1.0 - 0.08 * _rauschen(n, 6, 21, 2)
        ro = 0.82 + 0.18 * _rauschen(n, 30, 22, 3)
        img = np.stack([ao, ro, np.ones((n, n))], -1)
        Image.fromarray((img * 255).astype(np.uint8)).save(po, quality=92)
    return N_NAME + ".jpg", O_NAME + ".jpg"


def glb_lesen(p):
    b = open(p, "rb").read(); n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[20 + n:]


def glb_schreiben(p, g, rest):
    js = json.dumps(g, separators=(",", ":")).encode(); js += b" " * ((4 - len(js) % 4) % 4)
    body = struct.pack("<II", len(js), 0x4E4F534A) + js + rest
    open(p, "wb").write(struct.pack("<III", 0x46546C67, 2, 12 + len(body)) + body)


def ergaenzen(p, tex_rel):
    g, rest = glb_lesen(p); geaendert = False
    def tex_index(datei):
        uri = tex_rel + "/" + datei
        for i, im in enumerate(g.setdefault("images", [])):
            if im.get("uri") == uri:
                for t, tx in enumerate(g.setdefault("textures", [])):
                    if tx.get("source") == i: return t
        g["images"].append({"uri": uri, "name": datei.split(".")[0]})
        if not g.get("samplers"): g["samplers"] = [{"magFilter": 9729, "minFilter": 9987}]
        g.setdefault("textures", []).append({"sampler": 0, "source": len(g["images"]) - 1}); return len(g["textures"]) - 1
    for m in g.get("materials", []):
        pb = m.get("pbrMetallicRoughness", {})
        if "baseColorTexture" not in pb: continue
        tc = pb["baseColorTexture"].get("texCoord", 0)
        if "normalTexture" not in m:
            m["normalTexture"] = {"index": tex_index(N_NAME + ".jpg"), "texCoord": tc, "scale": 0.35}; geaendert = True
        if "metallicRoughnessTexture" not in pb:
            pb["metallicRoughnessTexture"] = {"index": tex_index(O_NAME + ".jpg"), "texCoord": tc}; geaendert = True
            m.setdefault("occlusionTexture", {"index": pb["metallicRoughnessTexture"]["index"], "texCoord": tc})
        m["pbrMetallicRoughness"] = pb
    if geaendert: glb_schreiben(p, g, rest)
    return geaendert


def main(ordner, tex):
    kacheln_bauen(tex); n = 0
    for p in glob.glob(os.path.join(ordner, "**", "*.glb"), recursive=True):
        if os.path.abspath(tex) in os.path.abspath(p): continue
        rel = os.path.relpath(tex, os.path.dirname(p)).replace(os.sep, "/")
        n += ergaenzen(p, rel)
    print("PBR ergaenzt in", n, "GLB")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
