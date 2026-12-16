"""Probe Familien-Baukasten: P32 Stahltueren 1x2 (BB2) ueber familie.py statt eigener Schleifen/Clips/zerstoert-Logik.
Geometrie und Material kommen unveraendert aus p32_tuer_stahl.py; der Baukasten macht IDs, Lagen, Clips, zerstoert, extras, zugaenge.
Aufruf: python p32_tuer_stahl_baukasten.py <ausgabe> [--muster] [--jobs 4] [--zugaenge ...]"""
import sys
sys.argv, _argv = sys.argv[:1], sys.argv          # p32 liest sys.argv beim Import
import p32_tuer_stahl as P
sys.argv = _argv
from glbbau import Mesh
from familie import Familie, Teil, dreh

F = Familie("ls_block_tuer_stahl", varianten=list(P.VARIANTEN), groessen=["1x2"], tiefe=P.ZT, lage_z=P.LAGEN, liefer="bb2/tuer_stahl",
            quellen=["Poly Haven CC0: blue_metal_plate, rusty_metal_02, rusty_metal_grid/metal_plate_02"])


@F.bauen
def baue(k):
    m = P.mats(k.variante, k.zust); R = Mesh(); B = Mesh()
    P.zarge(R, m, k.zc)
    auf = 1 if k.lage == "vorn" else -1                      # vorn schlaegt nach aussen auf, mitte/hinten nach innen
    P.blatt_bauen(B, m, k.variante, k.zust, k.rng, auf)
    hx = -0.5 + P.ZBL
    return Teil(R, teile={"blatt": (B, (hx, 0.0, k.zc))}, clips=[dreh("blatt", -90 * auf)],
                extras=dict(oeffnung_licht=[round(1 - P.ZB - P.ZBL - P.BT, 3), round(2 - P.ZB, 3)], aufschlag="aussen" if auf > 0 else "innen"))


if __name__ == "__main__":
    sys.exit(F.main())
