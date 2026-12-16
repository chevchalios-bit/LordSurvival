"""Test Familien-Baukasten + Verfalls-Bibliothek + Vorabpruefung (ohne Scans, nur Farbmaterialien): python test_familie.py
Erwartet: 2 Varianten x 3 Lagen x 4 Zustaende = 24 GLB, Vorabpruefung 0 Fehler, zerstoert statisch, animiert mit schwenkraum_m."""
import os, sys, json, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glbbau import Mesh
import phmat as PH
from familie import Familie, Teil, dreh
import vorab_pruefung as VP

F = Familie("ls_block_testtuer", varianten=["rot", "blau"], groessen=["1x2"], tiefe=0.1, liefer="test/testtuer", quellen=["Test"])


@F.bauen
def baue(k):
    farbe = PH.farbe("ls_test_" + k.variante, (150, 30, 30) if k.variante == "rot" else (30, 30, 150))
    R = Mesh(); B = Mesh()
    for (a, b) in ((-0.5, -0.45), (0.45, 0.5)): R.box(farbe, a, b, 0.0, 2.0, k.zc - 0.05, k.zc + 0.05)
    R.box(farbe, -0.45, 0.45, 1.95, 2.0, k.zc - 0.05, k.zc + 0.05)
    B.box(farbe, 0.0, 0.88, 0.01, 1.94, -0.02, 0.02)
    auf = 1 if k.lage == "vorn" else -1
    return Teil(R, teile={"blatt": (B, (-0.44, 0.0, k.zc))}, clips=[dreh("blatt", -90 * auf)])


def main():
    out = tempfile.mkdtemp(prefix="familie_test_")
    zu = os.path.join(out, "zugaenge_test.json")
    rc = F.main([out, "--zugaenge", zu])
    glbs = [f for f in os.listdir(out) if f.endswith(".glb")]
    assert len(glbs) == 24, len(glbs)
    assert rc == 0, "Vorabpruefung meldet Fehler"
    z = json.load(open(zu))["teile"]
    assert len(z) == 24 and z["ls_block_testtuer_rot_1x2_vorn"]["animiert"]["clips"] == ["open", "close"]
    g, bn = VP.lade(os.path.join(out, "ls_block_testtuer_rot_1x2_mitte_zerstoert.glb"))
    assert not g.get("animations") and g["nodes"][0]["extras"]["funktion"] == "statisch"
    g, bn = VP.lade(os.path.join(out, "ls_block_testtuer_blau_1x2_hinten.glb"))
    assert "schwenkraum_m" in g["nodes"][0]["extras"]
    print("OK test_familie: 24 Bloecke, 0 Fehler")


if __name__ == "__main__":
    main()
