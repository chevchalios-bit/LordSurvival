"""Lauf-Stand: die 8 Klinker-Zuschnitte (halb_*, viertel_*, heil) mit den Mustern aus p63 ersetzen (Schwebefehler Abdeckung, Master v19 Kap. 04d/13d).
Gleiche IDs, gleiche Dateinamen; neue_bloecke.json bleibt unveraendert. NUR fuer den lokalen Test-Branch: nicht pushen, nicht einchecken,
bis Lord ueber die Tafel entschieden hat. Auf main bricht das Skript ab.
Aufruf:  python tools/klinker_formen_lauf.py            danach --import und Build
Zurueck: git checkout -- game/assets/neue_bloecke/ls_block_wandset_klinker_*.glb"""
import json, os, re, shutil, struct, subprocess, sys

ZIEL = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
MUSTER = os.path.join(ZIEL, "docs", "qs", "bilder_prio_a", "klinker_formen_muster_glb")
SPIEL = os.path.join(ZIEL, "game", "assets", "neue_bloecke")
FORMEN = ["halb_unten", "halb_oben", "halb_links", "halb_rechts", "viertel_ul", "viertel_ur", "viertel_ol", "viertel_or"]


def lesen(p):
    b = open(p, "rb").read(); n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[20 + n:]


def rollen(j):
    """Bildindex -> Rolle (farbe | normal | orm)."""
    erg = {}
    for m in j.get("materials", []):
        pbr = m.get("pbrMetallicRoughness", {})
        for t, rolle in ((pbr.get("baseColorTexture"), "farbe"), (m.get("normalTexture"), "normal"), (pbr.get("metallicRoughnessTexture"), "orm")):
            if t is not None: erg[j["textures"][t["index"]]["source"]] = rolle
    return erg


def main():
    zweig = subprocess.run(["git", "-C", ZIEL, "branch", "--show-current"], capture_output=True, text=True).stdout.strip()
    if zweig == "main": sys.exit("Abbruch: nur auf einem lokalen Lauf-Branch, nie auf main.")
    for form in FORMEN:
        datei = "ls_block_wandset_klinker_%s_1x1.glb" % form
        alt, _ = lesen(os.path.join(SPIEL, datei)); neu, rest = lesen(os.path.join(MUSTER, datei))
        vorlage = {r: os.path.join(SPIEL, alt["images"][i]["uri"]) + ".import" for i, r in rollen(alt).items()}
        for i, im in enumerate(neu["images"]):
            quelle = os.path.join(MUSTER, im["uri"]); name = "k63_" + os.path.basename(im["uri"])
            ziel = os.path.join(SPIEL, "wandset_tex", name)
            shutil.copyfile(quelle, ziel)
            rolle = rollen(neu).get(i, "farbe")
            if not os.path.exists(ziel + ".import") and os.path.exists(vorlage.get(rolle, "")):       # sonst legt Godot JPG ohne Mipmaps an
                params = open(vorlage[rolle], encoding="utf-8").read().split("[params]", 1)[1]
                params = re.sub(r'roughness/src_normal=".*"', 'roughness/src_normal=""', params)
                open(ziel + ".import", "w", encoding="utf-8", newline="\n").write('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]' + params)
            im["uri"] = "wandset_tex/" + name
        js = json.dumps(neu, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
        open(os.path.join(SPIEL, datei), "wb").write(struct.pack("<4sII", b"glTF", 2, 20 + len(js) + len(rest)) + struct.pack("<I4s", len(js), b"JSON") + js + rest)
        print("ersetzt:", datei)
    print("Lauf-Stand: game/assets/neue_bloecke NICHT einchecken. Jetzt --import und Build.")


if __name__ == "__main__":
    main()
