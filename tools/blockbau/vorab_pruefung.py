"""Vorabpruefung einer Block-Lieferung (Prototyp, Thread "Block-Bau schneller machen", 16.12.; Master v19 Kap. 04d, S21).
Prueft ohne Blender/Godot in Sekunden: Zustaende je Grundform (heil/verwittert/beschaedigt/zerstoert), Lagen _mitte/_vorn/_hinten
vollstaendig, Raster (Ausdehnung <= Zellen aus der ID + Toleranz), zerstoert statisch und in der Zelle, Knotenvertrag (blatt/blatt-col,
Clips open/close), PBR je texturiertem Slot (Albedo + Normal + ORM, Lord 15.12. 22:10), Textur ohne UV, NaN.
Aufruf: python vorab_pruefung.py <glb-ordner> [toleranz_m=0.05]   (rekursiv; Ausgabe: Befund je Art mit Beispiel)
Grenzen: Toleranz fuer gewollten Ueberstand (Pfosten im Boden, Ecken-Ueberlappung) ist noch nicht als Regel festgelegt."""
import sys, os, re, json, struct, glob, collections
import numpy as np
ZU = ("verwittert", "beschaedigt", "zerstoert"); LAGEN = ("mitte", "vorn", "hinten"); TOL = float(sys.argv[2]) if len(sys.argv) > 2 else 0.05
def lade(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20+n]); o = 20+n+8; return g, b[o:]
def acc(g, bn, i):
    a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]
    ct = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]; k = {"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4}[a["type"]]
    return np.frombuffer(bn, ct, a["count"]*k, v.get("byteOffset",0)+a.get("byteOffset",0)).reshape(-1,k)
def qm(q):
    x,y,z,w = q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def welt(g, bn):
    par = {c:i for i,n in enumerate(g["nodes"]) for c in n.get("children",[])}
    def M(i):
        n = g["nodes"][i]; m = np.eye(4); m[:3,:3] = qm(n.get("rotation",[0,0,0,1])) @ np.diag(n.get("scale",[1,1,1])); m[:3,3] = n.get("translation",[0,0,0])
        return M(par[i]) @ m if i in par else m
    pts = []
    for i,n in enumerate(g["nodes"]):
        if "mesh" not in n or n.get("name","").endswith("-col") or "-col" in n.get("name","") : continue
        for pr in g["meshes"][n["mesh"]]["primitives"]:
            P = acc(g,bn,pr["attributes"]["POSITION"]).astype(float); m = M(i); pts.append(P @ m[:3,:3].T + m[:3,3])
    return np.vstack(pts) if pts else np.zeros((1,3))
def zellen(name):
    m = re.search(r"_(\d+)x(\d+)(?:_|$)", name); return (int(m.group(1)), int(m.group(2))) if m else None
fehler = collections.Counter(); beisp = {}; fam = collections.defaultdict(set); n = 0
def bad(k, f):
    fehler[k] += 1; beisp.setdefault(k, os.path.basename(f))
for f in sorted(glob.glob(os.path.join(sys.argv[1], "**", "*.glb"), recursive=True)):
    nm = os.path.basename(f)[:-4]; n += 1
    try: g, bn = lade(f)
    except Exception: bad("GLB kaputt", f); continue
    z = next((s for s in ZU if nm.endswith("_"+s)), "heil"); basis = nm[:-len(z)-1] if z != "heil" else nm
    lage = next((l for l in LAGEN if basis.endswith("_"+l)), None); kern = basis[:-len(lage)-1] if lage else basis
    fam[kern].add((lage, z))
    P = welt(g, bn); ext = P.max(0) - P.min(0)
    if not np.isfinite(P).all(): bad("NaN in Geometrie", f)
    c = zellen(nm)
    if c and (ext[0] > c[0]+TOL or ext[1] > c[1]+TOL or ext[2] > 1+TOL) and z != "zerstoert": bad("ragt aus dem Raster (heil/verw/besch)", f)
    if c and z == "zerstoert" and (ext[0] > c[0]+TOL or ext[2] > 1+TOL): bad("zerstoert ragt aus der Zelle", f)
    names = [x.get("name","") for x in g["nodes"]]; anims = [a.get("name") for a in g.get("animations",[])]
    if z == "zerstoert" and anims: bad("zerstoert hat Clips (soll statisch)", f)
    if "blatt" in names and z != "zerstoert":
        if not {"open","close"} <= set(anims): bad("animiert ohne open/close", f)
        if "blatt-col" not in names: bad("blatt ohne blatt-col", f)
    for mt in g.get("materials", []):
        pb = mt.get("pbrMetallicRoughness", {})
        if "baseColorTexture" in pb and ("normalTexture" not in mt or "metallicRoughnessTexture" not in pb): bad("PBR unvollstaendig (Normal/ORM fehlt)", f); break
    for me in g["meshes"]:
        for pr in me["primitives"]:
            mt = g["materials"][pr["material"]] if "material" in pr else {}
            if "baseColorTexture" in mt.get("pbrMetallicRoughness",{}) and "TEXCOORD_0" not in pr["attributes"]: bad("Textur ohne UV", f)
# Vollstaendigkeit je Familie (Kern ohne Lage/Zustand)
gruppen = collections.defaultdict(list)
for k, s in fam.items():
    zs = {z for _, z in s}; ls = {l for l, _ in s if l}
    if len(zs) < 4: fehler["Zustaende unvollstaendig (<4)"] += 1; beisp.setdefault("Zustaende unvollstaendig (<4)", k + " " + ",".join(sorted(zs)))
    if ls and ls != set(LAGEN): fehler["Lagen unvollstaendig"] += 1; beisp.setdefault("Lagen unvollstaendig", k)
print(f"{n} GLB, {len(fam)} Grundformen")
for k, v in fehler.most_common(): print(f"  {v:5d}  {k}   z.B. {beisp[k]}")
sys.exit(1 if fehler else 0)
