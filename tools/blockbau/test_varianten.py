"""Test Variantenmuster (Master v19 Kap. 13d), ohne Godot/Blender: python test_varianten.py   (UNGETESTET bis zum ersten Lauf auf dem PC)
(a) Variantenwahl deterministisch und alle 4 Varianten >= 15 % ueber ein 32x32-Gitter (Python-Spiegel von WandsetStein.VariantenIndex,
    float32 wie in C#; der C#-Test in NeueBloeckeTest prueft dasselbe im Spiel)
(b) Eintrag ohne "varianten" bleibt beim Einmischen unveraendert; Ergaenzung nur mit "varianten" wird eingemischt; spaetere Zugaenge loeschen das Feld nicht
(c) Indexpruefung (vorab_pruefung.pruefe_varianten) kennt das Feld: fehlende GLB = nur Hinweis (Lauf kippt vor der Erzeugung nicht), falsches Schema = Fehler
(d) zugaenge_varianten.json im Repo passt zu varianten.py und zu vorhandenen IDs in neue_bloecke.json"""
import collections, json, math, os, sys, tempfile
import numpy as np
HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER); sys.path.insert(0, os.path.dirname(HIER))
import varianten as V
import vorab_pruefung as VP
import neue_bloecke_index as NI

F32 = np.float32
def _fr(v): return F32(v - np.floor(v))
def h31(x, y, z):
    x = _fr(F32(x) * F32(0.1031)); y = _fr(F32(y) * F32(0.1030)); z = _fr(F32(z) * F32(0.0973))
    d = F32(x * (y + F32(33.33)) + y * (x + F32(33.33)) + z * (x + F32(33.33)))
    x = F32(x + d); y = F32(y + d); z = F32(z + d)
    return _fr((x + y) * z)
def rd(v): return math.fmod(math.floor(v * 20 + 0.5), 1024)     # Mathf.Round(v*20) % 1024 (C#-Rest behaelt das Vorzeichen)
def wahl(x, y, z, n):
    if n <= 1: return 0
    return min(max(int(h31(rd(x) + 31, rd(y) + 5, rd(z) + 17) * n), 0), n - 1)


def test_wahl():
    for ox, oz in ((0, 0), (100, -50), (-320, 777)):
        c = collections.Counter(wahl(ox + i + 0.5, 0.0, oz + k + 0.5, 4) for i in range(32) for k in range(32))
        assert set(c) == {0, 1, 2, 3}, c
        assert all(c[v] / 1024 >= 0.15 for v in range(4)), ("Variante unter 15 %", ox, oz, dict(c))
    assert all(wahl(5.5, 1.0, 9.5, 4) == wahl(5.5, 1.0, 9.5, 4) for _ in range(5)) and wahl(1, 2, 3, 1) == 0


def test_einmischen():
    with tempfile.TemporaryDirectory() as d:
        for n in ("a", "b"): open(os.path.join(d, "x_%s.glb" % n), "wb").write(b"glTF")
        teile = {"x_a": {"pfad": "res://assets/neue_bloecke/x_a.glb", "masse_m": [1, 1, 1]}, "x_b": {"pfad": "res://assets/neue_bloecke/x_b.glb", "masse_m": [1, 1, 1]}}
        vorher = json.loads(json.dumps(teile["x_a"]))
        json.dump({"teile": {"x_b": {"varianten": ["res://assets/neue_bloecke/x_b_a.glb", "res://assets/neue_bloecke/x_b_b.glb"]}, "fehlt": {"varianten": ["u"]}}}, open(os.path.join(d, "zugaenge_varianten.json"), "w"))
        NI.einmischen(teile, d)
        assert teile["x_a"] == vorher and "varianten" not in teile["x_a"]                # (b) ohne Feld unveraendert
        assert teile["x_b"]["varianten"][1].endswith("x_b_b.glb") and teile["x_b"]["pfad"].endswith("x_b.glb") and "fehlt" not in teile
        json.dump({"teile": {"x_b": {"pfad": "res://assets/neue_bloecke/x_b.glb", "masse_m": [1, 1, 1], "zustand": "heil"}}}, open(os.path.join(d, "zugaenge_aaa.json"), "w"))
        NI.einmischen(teile, d)
        assert len(teile["x_b"]["varianten"]) == 2 and teile["x_b"]["zustand"] == "heil"   # Feld bleibt bei spaeterem Zugang


def test_pruefung():
    with tempfile.TemporaryDirectory() as d:
        gut = "ls_block_wandset_putz_grau_voll_1x1_beschaedigt"
        idx = {gut: {"varianten": V.varianten_pfade(gut)}, "alt": {"pfad": "p"}}
        f, h = collections.defaultdict(list), collections.defaultdict(list)
        VP.pruefe_varianten(idx, d, f, h)
        assert not f and h["varianten: GLB (noch) nicht im Ordner"], (dict(f), dict(h))   # (c) fehlende Dateien: nur Hinweis
        for bad in ({"varianten": ["a.glb"]}, {"varianten": ["x/q_a.glb", "x/z_b.glb"]}, {"varianten": "x"}):
            f = collections.defaultdict(list); VP.pruefe_varianten({"q": bad}, d, f, collections.defaultdict(list)); assert f, bad
        assert VP.VARIANTE.match(gut + "_c").group(1) == gut and not VP.VARIANTE.match(gut)


def test_repo():
    z = json.load(open(os.path.join(HIER, "..", "..", "game", "assets", "neue_bloecke", "zugaenge_varianten.json"), encoding="utf-8"))["teile"]
    assert z == {k: {"varianten": v} for k, v in V.alle_ids().items()}, "zugaenge_varianten.json veraltet: python varianten.py"
    haupt = json.load(open(os.path.join(HIER, "..", "..", "game", "assets", "neue_bloecke", "neue_bloecke.json"), encoding="utf-8"))["teile"]
    assert all(k in haupt for k in z), [k for k in z if k not in haupt]
    assert all(os.path.basename(p) == k + "_" + s + ".glb" for k, v in V.alle_ids().items() for p, s in zip(v, V.VAR_SUFFIXE))


if __name__ == "__main__":
    for t in (test_wahl, test_einmischen, test_pruefung, test_repo): t(); print("OK", t.__name__)
