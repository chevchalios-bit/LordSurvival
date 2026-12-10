# Testwerkzeuge fürs Grundgerüst (Lord 8.12.)

Code: `game/src/Testwerkzeuge/` (partial `Main` + Knoten `Testwerkzeug`), Tests `game/src/Tests/TestwerkzeugeTests.cs`.
In `Main.cs` stehen nur die Einhängepunkte: `TestwerkzeugeStart(args)` in `_Ready`, `TestweltSetup()` in `StartWorld`,
Ruckler-Merkmale auch bei aktiver Fehlerwache, `NachtlaufMessungFertig` in `FinishMeasure`, „Neu in …“ im Menütext.
Nichts davon belegt im normalen Spiel Speicher je Bild (Master 10d).

## 1. Feste Testwelt

- Menüknopf „Testwelt“ oder `godot --path game -- --testwelt [--horde-nach M]`.
- Immer Seed `LORD-16`, Start auf der Linie Hof → Dorf (Dorf mit den meisten Gebäuden wie die Messstrecke, Hof = nächster Hof), 8 Uhr, klar.
- Nach `M` echten Spielminuten (Standard 5, `0` = aus) beginnt sofort eine Blutmondnacht (`HordennachtJetzt`).
- QS, Beta-Tester, Nachtlauf und Lord testen so dieselbe Szene; Fehlerberichte nennen Seed und Position zum Nachstellen.

## 2. Automatische Fehlerberichte

Ordner `<Projekt>/fehlerberichte/<Zeit>_<Art>/` mit `bericht.md` (+ `bild.jpg`, außer ohne Fenster). Am PC also `I:\LordSurvival\fehlerberichte\`.
Arten:

| Art | Auslöser |
|---|---|
| `ausnahme` / `fehler` | jede C#-Ausnahme und jeder Fehler im Godot-Log (eigener `Logger`, auch aus Hintergrund-Tasks); gleiche Fehler nur einmal, danach gezählt |
| `absturz` | die vorige Sitzung endete nicht sauber (Merkdatei `user://sitzung_laeuft.txt` + Position alle 30 s); Bericht beim nächsten Start mit dem Log der abgestürzten Sitzung |
| `freeze` | ein Bild über `FrameStats.FreezeMs` (33,3 ms), eigener Bericht mit Bild, höchstens einer je 10 s |
| `ruckler` | Bilder über `FrameStats.RucklerMs` (13,99 ms) gezählt, höchstens ein gebündelter Bericht je Minute mit Zeit, Dauer und RF_*-Merkmalen |
| `unter_gelaende`, `ausserhalb`, `position_ungueltig` | auffälliger Zustand (je Welt einmal) |
| `ladezeit` | Weltladen über dem Ziel (L12) |
| `manuell` | F12 oder Debug-Menü |

Inhalt: Version, Seed, Generator, Position, Blick, Gesundheit, Hand, Tageszeit, Blutmond, Zombies, System, Speicher (verwaltet,
Godot statisch mit Spitze, GC-Zähler, Belegung im letzten Bild), Ruckler der Sitzung, letzte 240 Bildzeiten mit den längsten Bildern
und Merkmalen, AllocProbe (wenn gemessen wird), bisherige Fehler, Ende von `godot.log`.

Grenzen: Ladephase und die ersten 10 s nach Weltstart ausgenommen; Ruckler/Freeze nur, wenn das Spiel sonst flüssig läuft
(gleitendes Mittel unter 13,99 ms, nicht ohne Fenster), sonst wäre in der Cloud jedes Bild ein „Freeze“. 30 Berichte je Sitzung,
200 Ordner auf der Platte. Ausschalten: Umgebungsvariable `LS_FEHLERBERICHTE=aus`. Selbstprobe für die QS: `LS_FEHLERPROBE=1`
(nach 12 s ein Fehler im Log und eine Ausnahme → zwei Berichte).

## 3. Nachtlauf (L11, docs/LEISTUNG.md)

- `godot --path game -- --nachtlauf [--tage 3] [--tagesminuten 20]`: Bot in der Testwelt, Figur unverwundbar, läuft die Kisten in Dorf
  und Hof ab (öffnet das Behälterfenster, „Alles nehmen“), kämpft gegen Zombies unter 2,6 m, springt bei Hindernissen, meldet Feststecken
  (Position im Bericht) und springt dann weiter.
- Phasen: je Spieltag ein Messlauf über `StartMeasure`/`FinishMeasure` (Zeilen in `messlaeufe.txt` wie L1–L10), am letzten Tag bis 22 Uhr,
  dann Hordennacht 22–4 Uhr als eigene Phase. Prüfregel R je Phase.
- Bot öffnet je Spieltag 2× und in der Hordennacht 1× den Rucksack (Ereignisse `rucksack_auf`/`rucksack_zu` in der CSV-Spalte `ereignis`), je Spieltag 1× das Formenmenü im Baumodus (`formen_auf`/`formen_zu`); `zombie_tot` markiert das Bild, in dem ein Zombie stirbt.
  Am Ende (nicht headless) Bild mit Leistungsanzeige und Hordennacht-Werten: `nachtlauf_bild.jpg` im Berichtsordner.
- Bericht `tests/results/nachtlauf/<Datum>/NACHTLAUF.md` (nach jeder Phase fortgeschrieben), Code 0 = sauber, 2 = mit Fehlerberichten.
- PC: `tools\nachtlauf.ps1 [-Tage 3] [-Tagesminuten 20] [-Aktualisieren] [-Discord]` mit eigenem Datenordner `_nachtlauf_daten`
  (Lords Spielstände bleiben unberührt), erkennt Absturz/Hänger, schreibt `KURZ.txt`, schickt mit `-Discord` „[Nachtlauf – ungeprüft] …“.
  Gespielt wird der Release-Export `builds\LordSurvival.exe` (Ober-QS P-Release, Debug-Werte nur Vorabhinweise); neu exportiert,
  wenn der Stand neu ist oder die Datei fehlt (`builds\nachtlauf_export_stand.txt`).
  Jede Nacht: `tools\nachtlauf_einrichten.ps1` (geplante Aufgabe, Standard 3 Uhr, weckt den PC).
  Sparregel: Ist der Stand (git HEAD nach dem Pull) derselbe wie beim letzten fertigen Lauf (`tests\results\nachtlauf\letzter_stand.txt`),
  überspringt das Skript den Lauf; `-Immer` erzwingt ihn.
- Cloud: `tools/nachtlauf.sh [TAGE] [MIN]` (ohne Grafik: nur Stabilität und Fehler, FPS nicht aussagekräftig).

## 4. Ladezeiten (L12)

Jeder Weltstart schreibt `user://logs/ladezeiten.csv` (Start bis Menü, Weltaufbau bis spielbar, Gelände fertig). `--ladezeit` lädt die
Testwelt, schreibt `tests/results/ladezeit_*.md` und endet mit Code 0 (im Ziel) oder 1. Ziele (Vorschlag): Menü ≤ 5 s, spielbar ≤ 20 s,
Gelände ≤ 30 s.

## 5. Debug-Menü (F10)

Zeit (+1 h, +6 h, nächster Morgen, 22 Uhr), Hordennacht jetzt, Horde rufen, Zombies im Umkreis entfernen, Wetter, Teleport (Koordinaten,
Start, Testdorf, Testhof, Stadt, Händler), Gegenstände geben (alle Einträge aus `Inventory.Defs`) und Grundausstattung, unverwundbar,
heilen, FPS-Anzeige, Fehlerbericht, Speichern. Für ein späteres Release abschaltbar mit `lordsurvival/debug/menue=false` in `project.godot`.

## 6. Spielstand-Sicherung vor neuer Version

Startet eine neue Version zum ersten Mal (`user://letzte_version.txt`), kopiert das Spiel vorher alle Spielstände nach
`user://sicherung_versionen/<alte Version>_<Zeit>/` (die letzten 5 bleiben). `Aktualisieren.bat` sichert zusätzlich vor jedem Pull nach
`backups\spielstaende\` (die letzten 10 bleiben).

## 7. Änderungsprotokoll

`game/data/aenderungen.md` (eingebettet): Abschnitt `## <Version> · <Datum>` mit kurzen, verständlichen Punkten. Das Menü zeigt ihn beim
ersten Start der Version („Neu in …“), `Aktualisieren.bat` zeigt ihn am Ende und schickt ihn einmal je Version an Discord
(`tools\discord_text.ps1`, Webhook aus `_geheim\`). Pflege: Lieferanten schreiben unter „## Nächste Version“, der Spiel-Thread benennt den
Abschnitt beim Versionswechsel um. Der Test „Änderungsprotokoll“ schlägt fehl, wenn für die laufende Version kein Abschnitt da ist.

## 8. Aktualisieren.bat

Sichert zuerst die Spielstände, zeigt am Ende grün „FERTIG: LordSurvival Version X“ mit Stand und Änderungen oder rot „FEHLER: …“ mit dem
Schritt und dem Protokoll.
