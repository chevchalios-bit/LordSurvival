"""Variantenmuster fuer Zustandsbloecke mit sichtbarer Wiederholung (Master v19 Kap. 13d, Entscheid Koordinator 17.12.).
Eine ID, mehrere GLB (_a bis _d) mit anderem Ausbruchmuster. Index-Feld "varianten": [Pfad, ...]; "pfad" (Hauptdatei) bleibt Pflichtfeld
und ist inhaltlich Variante a. Der Lader (DekoModelle.PfadFuer / WandsetStein.VariantenIndex) waehlt beim Platzieren per Welt-Hash der Zellposition.
Rein (ohne Blender/Godot/numpy), damit Generator, Index-Skript und Tests dieselben Namen benutzen.
Neue Familie mit Varianten: Eintrag in REGELN (Art-Praefix -> Zustaende), sonst nichts."""
import json

VAR_SUFFIXE = ("a", "b", "c", "d")
PFAD_PRAEFIX = "res://assets/neue_bloecke/"
# Wandset-Art -> Zustaende mit Varianten (zerstoert hat festen Durchbruch/Kollision und bleibt eine Datei)
REGELN = {"putz_grau": ("beschaedigt",), "putz_ocker": ("beschaedigt",)}
FORMEN = ("voll", "sockel", "ende", "ecke")      # Fensterform steht nicht im Index (eigene Fensterbloecke), bekommt keine Varianten


def hat_varianten(art, form, zust): return form in FORMEN and zust in REGELN.get(art, ())


def block_id(art, form, zust): return f"ls_block_wandset_{art}_{form}_1x1" + ("" if zust == "heil" else "_" + zust)


def varianten_pfade(bid): return [f"{PFAD_PRAEFIX}{bid}_{v}.glb" for v in VAR_SUFFIXE]


def alle_ids():
    """Alle IDs mit Varianten: {id: [pfade]} (Wandsets nach REGELN)."""
    return {block_id(a, f, z): varianten_pfade(block_id(a, f, z)) for a, zs in REGELN.items() for z in zs for f in FORMEN}


def schreibe_varianten_zugang(pfad):
    """Schreibt zugaenge_varianten.json (nur Feld "varianten" je ID; die GLB entstehen mit dem Generatorlauf, nicht hier).
    tools/neue_bloecke_index.py --nur-zugaenge mischt das Feld in den vorhandenen Eintrag."""
    teile = {k: {"varianten": v} for k, v in alle_ids().items()}
    with open(pfad, "w", encoding="utf-8", newline="\n") as fh:
        json.dump({"teile": teile}, fh, ensure_ascii=False, indent=1); fh.write("\n")
    return len(teile)


if __name__ == "__main__":
    import os, sys
    ziel = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "game", "assets", "neue_bloecke", "zugaenge_varianten.json")
    print(schreibe_varianten_zugang(ziel), "IDs mit Varianten ->", ziel)
