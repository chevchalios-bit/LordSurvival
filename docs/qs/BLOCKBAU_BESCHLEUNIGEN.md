# Block-Bau beschleunigen – Befund und Vorschlag (16.12.2026)

Auftrag: Lord 16.12. 18:30 „lässt sich das nicht verbessern, mit einem Skill oder sonstiges für die Block-Bauer?“
Nur Vorschlag und Messzahlen; an laufenden Block-Bauer-Threads wurde nichts geändert. Master v19 Kap. 04d, S21.

## 1. Messzahlen

| Messung | Wert | Quelle |
|---|---|---|
| Rechenzeit Generator | 60 Stahltüren (5 Var. × 3 Lagen × 4 Zustände) in **27 s** (4 Kerne, Cloud) | `p32_tuer_stahl.py`, Lauf 16.12. |
| Vorabprüfung | 4.051 Blöcke (BB2 3.508 + BB3 543) in **3,3 s** | `tools/blockbau/vorab_pruefung.py` |
| Tempo heute | BB2 15 Familien in ~5 h (≈3/h), BB3 ~12, BB1 Wände/Fenster in Runden | Commit-Verlauf |
| Nacharbeit | BB2 ≈14 von 27 Commits, BB3 ≈6 von 16 sind Nacharbeit (≈45 %) | Commit-Verlauf |
| Ursachen Nacharbeit | Lord-Regel neu (zerstört in Zelle, umgekippt weg, Griff innen) · Budget hin und zurück (BB2 820→499 MB alle 15 Familien neu, BB3 2K→1K→2K) · Spieltest-Befunde mit 1–2 h Wartezeit (Rost, Lage vorn/hinten, Schwenk 4 cm, Zaunecke) | Commits, Rollendateien |

Rechnen ist **nicht** der Engpass. Zeit geht in Familien-Skripte schreiben (98–527 Zeilen je Familie), Bilder rendern/benoten,
Warten auf den PC-Spieltest und Nacharbeit nach Regeln/Befunden.

## 2. Was der Prototyp der Vorabprüfung heute findet (ehrlich: teils gewollt, Regel fehlt)

- **BB3: 383 Blöcke** mit Lack-Slots ohne Normalmap (`lack_*`, `anthrazit_stahl_*`), Schild-Logo ohne ORM → nach Lords PBR-Regel (15.12. 22:10) keine 9.
- **BB3: 32 Grundformen** ohne alle 4 Zustände (z. B. Hallenleuchte Emaille: nur verwittert/zerstört im Ordner; heil ist evtl. die alte ID im Hauptindex → Prüfung muss den Index mitlesen).
- **BB2: 192 Schranken** mit Name `2x1`, aber `masse_m` 2×2×1; **BB3: 113** IDs, bei denen das Raster im Namen nicht zu `masse_m` passt
  (Namensregel uneinheitlich: Breite×Höhe oder Grundfläche?).
- **BB2: 657 / BB3: 82** heile Blöcke ragen mehr als 5 cm über ihre Zellen (meist Zaunecken/Pfosten – oft gewollt). Es fehlt eine feste
  Toleranzregel; heute entscheidet jede Familie selbst und QS findet es später.

## 3. Vorschlag

1. **Gemeinsamer Familien-Rahmen** `familie.py` (über `glbbau.py`): Familie als Liste (Varianten, Größen, Lagen, Zustände, Funktion
   animiert/Container/Station). Rahmen erledigt Schleifen, ID-Schema, Lagen-Versatz, zerstört → statisch in der Zelle, Clips open/close,
   `extras`, `zugaenge_*.json`. Je Familie bleibt nur Geometrie + Material (heute ~25–35 % jedes Skripts Wiederholung).
   Neue Lord-Regel = eine Stelle ändern, alle Familien neu rechnen (Minuten statt Stunden).
2. **Eine Verfalls-Bibliothek** für alle drei: heute zwei Wege (BB2 `phmat.py` rein Python, BB3 `p30_zustaende.py` per Blender-Bake).
   Ein Befund (z. B. Rost zu fleckig) wird so einmal behoben statt zweimal.
3. **Vorabprüfung vor jeder Lieferung** (`vorab_pruefung.py`, liegt bei) plus `uv_pruefung.py`, `spalt_pruefung.py`, `pruef_schwenk.py`
   in einem Aufruf; Lieferung nur bei 0 Befunden. Vorher festlegen: Toleranz Überstand, Namensregel Raster.
4. **Funktionstest in der Cloud** statt Warteschlange am PC: Godot 4.7.2 mono + dotnet laufen in der Cloud (Beta-Tester seit 6.12.,
   `beta-test-cloud`). BB2/BB3 prüfen open/close, Lage, Kollision, Lader selbst sofort; der PC macht nur noch 1× täglich die Optik mit
   echter GPU. Fab-Texturen sind nur lokal → betrifft nur BB1-Altbestand.
5. **Cloud-Einrichtung im Repo**: Render-Skripte liegen heute in `/tmp` (BB2 `/tmp/rs/render.py`, BB1 `/tmp/fv/render.py`) und gehen beim
   Neustart verloren. Ein `cloud_setup.sh` + gemeinsames Tafel-Skript mit Lords festen Ansichten (5/20/50 m, 400-%-Zoom, Handy einspaltig,
   Echtfoto daneben).
6. **Muster zuerst, dann ausrollen**: eine Variante mit allen Lagen/Zuständen auf 9 (Opus benotet), dann Größen/Farben per Sonnet-Unteragent
   über den Rahmen ausrollen. Gleiches für die 802 alten Blöcke: Remaster-Ablauf (alte Silhouette behalten, UV neu, CC0-PBR, Zustände aus der
   Bibliothek, Tafel alt/neu).

## 4. Parallel möglich

- Erzeugen ist billig → beliebig viele Familien gleichzeitig rechnen.
- Mit Cloud-Godot hängt nichts mehr an einem PC → ein 4. Bauer nur für **Remaster alter Blöcke** wäre möglich (Lords Entscheidung).
- Ausrollen/Prüfen/Listen per Sonnet/Haiku-Unteragent, Noten bei Opus (Lord-Regel 13:33).

## 5. Ersparnis (Schätzung, nicht gemessen)

| Hebel | Wirkung |
|---|---|
| Familien-Rahmen | neue Familie ~30 % schneller, Regeländerung Minuten statt Stunden |
| Vorabprüfung + Regeln | ~⅓ der Spieltest-Rückläufer entfällt |
| Cloud-Funktionstest | 1–2 h Wartezeit je Runde weg |
| Muster zuerst | weniger 8er-Runden über ganze Familien |
| **Gesamt** | **~4 → 6–7 Familien/h**, ~550 Familien von ~140 h auf **~80–90 h** |

Die Note 8 statt 9 löst Tempo nicht: dafür die feste 9er-Checkliste im Skill `ls-blockfamilie-bauen` (Echtfoto daneben, Zoom, 5/20/50 m).

## 6. Nutzung (gebaut 16.12. abends, Branch claude/project-thread-169urd)

Holen auf dem eigenen Branch (nichts wird überschrieben außer diesen Dateien):
`git fetch origin claude/project-thread-169urd && git checkout origin/claude/project-thread-169urd -- tools/blockbau/familie.py tools/blockbau/verfall.py tools/blockbau/vorab_pruefung.py tools/blockbau/vorab_ausnahmen.json tools/blockbau/test_familie.py`
(`phmat.py` = Stand BB2 00534ed0; BB3 hat noch keins, BB1 eine ältere Fassung → bei Bedarf mitnehmen.)

| Datei | Zweck |
|---|---|
| `familie.py` | Baukasten: `Familie(...)`, `@F.bauen def baue(k) -> Teil(rahmen, teile={"blatt": (Mesh, drehpunkt)}, clips=[dreh(...)/schiebe(...)])`. Macht IDs, Lagen, Zufall je Block, Clips, zerstört statisch + in der Zelle, extras mit `schwenkraum_m`/`verfall`, `zugaenge_*.json` (`--zugaenge`), danach Vorabprüfung. `--muster` = nur erste Variante/Größe mit allen Lagen und Zuständen. |
| `verfall.py` | Gemeinsame Zustände: `STUFE` (Werte aus BB3 p30), `LORD_STUFE` leicht/mittel/stark, `lack()` (heil Albedo ±1,3 %, Rost fein + dunkelbraun), `metall()`, `holz()` (vergraut statt Rost), `delle()`, `neigung()`, `in_zelle()`. BB3-p30 (Blender) kann `STUFE` von hier lesen. |
| `vorab_pruefung.py` | Raster/Namen nach Tiefe (BB1), Überstand 0,02/0,05 m, Ausnahmeliste alter IDs, Zustände/Lagen, Knotenvertrag, PBR, UV je Teilnetz, Texeldichte, `--validate N` (gltf-transform), Funktion: Station/Container/Strom (Lord 18:47). |
| `p32_tuer_stahl_baukasten.py` | Probe: BB2-Stahltür über den Baukasten, 25 Zeilen statt ~55 Zeilen Schleifen/Clips/Zerstört-Logik. Ergebnis: 60 gleiche IDs, heil/verwittert bitgleich, beschädigt/zerstört gleiche Bauart mit anderem Zufall, Vorabprüfung 0 Fehler. |
| `test_familie.py` | Test (24 Blöcke, 0 Fehler), läuft ohne Scans. |

Messung: 60 Stahltüren über den Baukasten 25 s (`--jobs 4` bringt kaum etwas, die Texturerzeugung je Prozess dominiert).
