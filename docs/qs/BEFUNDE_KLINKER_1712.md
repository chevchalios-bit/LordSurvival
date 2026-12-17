# Befund Klinker-Zuschnitte: Mauerabdeckung schwebt (17.12., Master v19 Kap. 04d/13d)

## Befund
Die acht Spielmodelle `ls_block_wandset_klinker_halb_{unten,oben,links,rechts}` und `viertel_{ul,ur,ol,or}` (nur heil im Index) tragen die
Abdeckung in voller Blockbreite auf ihrer Oberkante. Bei `halb_links/rechts` und allen vier Vierteln ragt sie damit über Leerem.
Ursache: `p21_wandsets_v2.py` setzt für `halb_*`/`viertel_*` die Abdeckung immer von x -0,5 bis 0,5.

## Fix (Muster, `p63_klinker_formen_muster.py`)
- Abdeckung nur über gefülltem Teil: `halb_unten` behält sie (Brüstung, y 0,5, volle Breite, Überstand 14 mm wie bisher); die übrigen sieben ohne.
  So ist "halb_oben, halb_links/rechts und Viertel ohne Oberkante keine Abdeckung" ausgelegt. `halb_oben`, `halb_links/rechts`, `viertel_ol/or`
  haben bei y = 1 die bündige Betonfläche wie der Vollblock (kein Überstand).
- `krone_halb_*` und `krone_viertel_*` bleiben als eigene, zusätzliche Muster (neue IDs, nicht im Index). `krone_halb_unten` sieht damit wie `halb_unten` aus.
- Kollision je ID unverändert (nachgemessen), Dateinamen und IDs gleich, `neue_bloecke.json` braucht keine Änderung.

## Tageslauf (nur lokaler Test-Branch, nie pushen/einchecken, bis Lord über die Tafel entschieden hat)
Betroffen sind nur die acht GLB gleicher ID unter `game/assets/neue_bloecke/`; neue GLB liegen in `docs/qs/bilder_prio_a/klinker_formen_muster_glb/`.

    python tools/klinker_formen_lauf.py        # kopiert 8 GLB + Texturen (wandset_tex/k63_*), legt .import mit Mipmaps an; auf main Abbruch
    # danach --import und Build
    git checkout -- "game/assets/neue_bloecke/ls_block_wandset_klinker_*.glb"   # zurück (k63_*-Dateien bleiben ungetrackt liegen)

Skript nur in einer Verzeichniskopie erprobt, nicht mit Godot-Import. Nicht in Godot geprüft (Steinwahl-Shader auf Stirn- und Lagersteinen).

Bild: `bilder_prio_a/klinker_abdeckung.jpg` (Blender-Vorschau, kein Spielbild). `vorab_pruefung.py` auf den Musterordner: 0 Fehler, 33 Hinweise.
Zwei Texturen früherer `_verwittert`-Muster in `.../tex/` werden nicht mehr verwiesen (nicht gelöscht).
