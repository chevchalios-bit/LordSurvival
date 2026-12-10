# Stand aller Arbeiter – 10.12.2026, 10:30 Berlin

Übergabe aus den Claude-Projekt-Threads an lokales Claude Code (`I:\LordSurvival`). Lord will, dass du **ohne Rückfragen selbstständig** hier anknüpfst. Fragen nur bei Entscheidungen, die Lords Ziel ändern, oder vor Schritten, die sich nicht zurücknehmen lassen.

## 1. Wo alles liegt

| Was | Wo |
|---|---|
| Masterdokument (verbindlich) | `docs/LordSurvival_Master_v19.txt` (+ `.docx`). v18 bleibt als Vorgänger liegen. Nachträge vom 8./9.12. sind in v19 eingearbeitet (S1–S17). |
| Roadmap | `docs/ROADMAP.md` |
| Bauanleitung Gebäude/POIs | `docs/BAUANLEITUNG.md` (Musterhaus-Muster, §9 Möbelraster, §11 Geschoss) |
| Maßstab, Möbelraster | `docs/MASSSTAB.md`, `docs/MOEBEL_RASTER.md` |
| Leistung (Budgets, Messregeln, Regel R) | `docs/LEISTUNG.md`, `docs/OPTIK_BUDGET.md`, `docs/MESSANLEITUNG.md` |
| Board, Meilensteine | `docs/BOARD.md`, `docs/MEILENSTEINE.md` |
| Testwerkzeuge (Nachtlauf, Fehlerberichte, F10) | `docs/TESTWERKZEUGE.md` |
| Lizenzen | `docs/LIZENZEN.md`, `docs/LIZENZEN_DEKO.md` (rote Lizenzen = nur privat, markieren) |
| QS-Prüflisten und QS-Bericht | Branch `claude/project-thread-eb1oja`: `docs/QS_PRUEFLISTEN.md` (Listen 0a, A–H, M, P mit Regel R, S, V), `docs/QS_PRUEFBERICHT.md` |
| Spielcode | `game/src/` (Godot 4.7.2 .NET, C#), Tests `game/src/Tests/` (`TestRunner.cs`) |
| Gebäude-Code | `game/src/World/Poi/` (`PoiBlocks.cs`, `Musterhaus.cs`, `Arten.cs`, je Art eine Datei) |
| Änderungsliste fürs Spiel | `game/data/aenderungen.md` (Abschnitt „## Nächste Version“) |

## 2. Befehle (Windows, im Ordner `I:\LordSurvival`)

- **Aktualisieren:** `Aktualisieren.bat` = Spielstände sichern → `git pull` (bei Blockade lokale Änderungen in `git stash`, nichts wird gelöscht) → **Godot-Import** (`--headless --path game --import`, bis 3 Versuche) → Release-Export nach `builds\LordSurvival.exe`.
- Godot: `tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe` (unten `%G%`).
- **Nach jedem Branch-Wechsel oder neuen Assets:** `%G% --headless --path game --import` und `dotnet build` in `game\`. Sonst laden neue glb nicht. Beispiel: Das Metallrohr zeigte die alte Griffhaltung, weil der Import der neuen Ego-Clips fehlte.
- **Volle Tests:** `%G% --headless --path game -- --test` → `tests/results/testbericht_M1.md` (zuletzt **250/250 grün**, ~17 min). Einzeltest: Umgebungsvariable `LS_TEST=Name`.
- **Rauchtest:** `%G% --headless --path game -- --smoke` (~10 min). Erfolg = „Motorfehler: 0“ + „alles ok“. FEHLT/FEHLER → Code 1.
- **Messlauf:** `-- --messlauf stadt|dorf|wildnis|regen|blutmond|durchquerung|hordenstart [--sekunden N] [--zombies N]`. Ergebnis in `user://leistung/*.csv`, Zusammenfassung in `user://logs/messlaeufe.txt`. **Leistung nur am Release-Build messen:** `builds\LordSurvival.exe -- --messlauf …`.
- **Nachtlauf (Release):** `builds\LordSurvival.exe -- --nachtlauf --tage 1 --tagesminuten 3`. Täglich 3 Uhr in `I:\LordSurvival\_nachtlauf`.
- Vorschau wie im Spiel: `docs/VORSCHAU.md` (z. B. `LS_POI=Muster`).

## 3. Branch- und Merge-Regeln

- GitHub `main` ist maßgeblich. Neue Arbeit immer auf einem eigenen Branch `claude/<thema>` von aktuellem `main`. **Kein Force-Push**, nie fremde Branches umschreiben.
- Auf `main` kommt nur, was Lord oder die Ober-QS-Prüfung freigegeben hat (S8: freigegebene Stände ohne erneutes Ja mergen und danach kurz melden).
- **Vor jedem Merge auf main:** frischer `--import`, dann **volle Suite grün** (nicht nur Build oder Rauchtest). Bei Welt- oder POI-Änderungen zusätzlich der Rauchtest. Konflikte im Branch lösen, nicht im main-Merge.
- `.import` von Godot-Standard einchecken (mit uid), `.uid`-Dateien nicht. `tests/results/` nicht einchecken.
- Jeder Commit nennt das Master-Kapitel. Jede neue Funktion braucht einen Test.
- Welt-Generator: Alte Seeds müssen bit-gleich bleiben. Hash-Tests `Hash25`/`Hash30` im TestRunner. Änderungen nur in einer neuen Generator-Version (`ls-gen-3.x`).

## 4. QS-Anspruch (Lord: „nichts durchgehen lassen“)

Jede Abgabe hat eine `QS_CHECK.md` mit den Abschnitten **A** (Optik), **G** (Code/Tests), **M** (Maßstab), **P „Leistung“** (was optimiert, Zahlen vorher/nachher), **V** (Bauweise wie Vorbild) und **Master-Abgleich** (Kapitel je Änderung).
- **Nur Spielbilder zählen** (Godot-Vorschau wie im Spiel). Optik und Gebäude immer mit **Vorher/Nachher-Bildern** und einem **Vergleich mit 7-Days-Referenzbildern**: Projektordner `referenz/optik_7days/`, `poi/referenz_7days`; bei Unklarheit selbst 7-Days-Bilder suchen. Platzhalter in Prüfbildern = P1.
- Prüfregel **R**: kein Bild über **13,99 ms** (Ruckler), über 33,3 ms = Freeze. p99,9 ≤ 8,33 ms.
- Leistung: **0 B Speicherbelegung je Bild** im Spieltakt (keine LINQ/Lambdas/Strings/Listen in heißen Pfaden), Budget je System in `LEISTUNG.md`.
- Gebäude: Sperre bei „steril“ (`poi/GEGEN_STERIL.md`, S1–S18), bei Kopie und bei Abweichung vom 7-Days-Aufbau (Liste V).
- Keine Bilder direkt an Lord vor der Freigabe. Discord nur über `tools\discord_senden.ps1`. Ordner `_geheim\` (Webhook) nie lesen, ausgeben oder einchecken.

## 5. Stand main (b84a77fc, 10.12. 09:55 Berlin) – alle 250 Tests grün

Drin sind:
- Grundgerüst 0.42: Welt ls-gen-3.0, Spieler, Nahkampf mit 7DtD-Ego-Clips auf v2.1-Armen, Makarov, Inventar/Gürtel, Zombies + Hordennacht, Beute, Herstellen, Blockbau, Hunger/Durst/Tod/Neustart, Speichern/Laden, Weltrand-Strahlung.
- Fenster-Pool (Kiste/Rucksack/Formenmenü vorgebaut), Gelände im Ladebild vorgeladen (LP-17), Effekte vorgewärmt (LP-19).
- **Musterhaus** (von Lord am 10.12. abgenommen) mit Deko-Satz und Möbeln. **Bauernhaus/Hof R2**. Kamin 1×1-Feuerzelle. Erdwege, Wege-Variation, Straßenart.
- Aktualisieren.bat mit Stash-Sicherung und Import. Feste `.import` der Ego-Clips.

**Offene Auflagen der Ober-QS (PC-Belege):**
- 3-Uhr-Nachtlauf 11.12.: Formenmenü erstes Öffnen und erster Zombietod (`formen_auf`, `zombie_tot`) jeweils ≤ 13,99 ms, kein Shader-Freeze, VRAM ablesen. Sonst wird das Formenmenü-Öffnen revertiert.
- LP-17: kein Startbild über 13,99 ms, keine Physik-Zeitlupe in den ersten 3 s.
- PC-Job: Aktualisieren ohne Stash, keine „LoadSwingClip“-Fehlerzeile im Log (Metallrohr hält den neuen Griff). Alte entpackte Möbeltexturen in `game/assets/moebel_muster/` (*.png, *.jpg, *.png.import, *.jpg.import; *.glb.import bleiben) einmalig löschen.

## 6. Nächste Schritte in Prioritätsreihenfolge

1. **Grundgerüst-Abnahme durch Lord (zuerst):**
   - sauberer PC-Stand: Aktualisieren läuft durch, Release-Exe startet.
   - Checkliste der Grundschleife für Lord: Welt, Häuser plündern, laufen/Nahkampf/Makarov, Inventar/Gürtel, Zombies jagen/angreifen/sterben, Hordennacht, Beute, Herstellen, Blockbau, Hunger/Durst/Gesundheit/Tod/Neustart, Speichern/Laden, flüssig 144 FPS.
   - Die PC-Auflagen aus Abschnitt 5 belegen.
   - Restliche 0.42-Fehler: Ziegel-Ausbruchrand auf ganze/halbe Steine (< 3 %), Blutmond-Schutzzeit nach Wiedereinstieg, neuere Spielstände abweisen, B41-1 Leiter, B41-2 Liegepose, B41-6 Gürtel/CanScrap, B41-7 Werkbank 2 Felder, M-42 Chemiestation 3×1.
2. **Musterhaus-Nacharbeit (POI-Designer, Branch `claude/project-thread-g9tovz`):**
   - Kamin am Rückgiebel korrigieren. Regel: Kamine und Anbauten verdecken nie Fenster oder Türen.
   - Innenwand 1 m zwischen den Schlafzimmern. Der Fix liegt als Patch `docs/patches/c5cf448f_innenwand_holz.patch` (Wand-PR c5cf448f) und schließt die Settle-Lücke OG x4/z2. Das ist ein **P1**; bitte anwenden, testen und über QS auf main bringen.
   - #77 Asphalt R19 (0f32a0e7): Code-QS FREI, offen sind Bild-QS und der Liste-P-Tageslauf. Danach folgt der Gras-Mindestbreite-Patch des Technical Artist (`docs/patches/gras_halm_mindestbreite.patch`).
3. **POI-Bauer nach Musterhaus-Muster** (`docs/BAUANLEITUNG.md`, Geschoss 4 Blöcke, Möbelraster), jeweils mit 7-Days-Vergleich:
   - Bauer 1 ländlich (`claude/project-thread-0scr4k`): Zaunecke angleichen, helle Pfosten, Eckstück wie bei den Feldern; dann Scheune, Stall, Schuppen, Unterstand.
   - Bauer 2 Gewerbe (`claude/project-thread-kpm3wt`): 2–3 Prüftafeln fehlen, dazu eine Asphalt-Bodentextur vom Welt-Thread.
   - Bauer 3 Großbauten (`claude/project-thread-06j43o`, Stand b38ebfe0+): volle Prüfrunde offen.
4. **Welt (nächste Generator-Version):**
   - Eben-Regel: Gebäude, Grundstück und Straßen immer eben, das Gelände passt sich mit Böschungen an.
   - Straßen und Böschungen; Asphalt zu teuer (GPU); Erdflecken im Ortsboden; Felswand am Straßeneinschnitt.
   - Zufallswelten wählbar in 6K/8K/10K/12K/16K.
   - Große Vielfalt je Seed; gleiche Gebäude nie nah beieinander.
5. **Später (Roadmap):**
   - Obstbäume mit Früchten (ernten mit E, fällbar).
   - Regen läuft von Dächern ab, Regentonne unter dem Fallrohr gibt Trinkwasser (abkochen), ohne echte Fluidsimulation.
   - V-Umbau nach dem Grundgerüst (Kirche, Läden, Großbauten, CityBlock, Händlerstand, Automat, Brücken aus Blöcken).
   - Endoptik-Bildrunden, Gore-Feinschliff, Zerstörungsoptik, Sound, Waffenvielfalt, Fahrzeuge (M3).

Weitere offene Branches (nicht auf main, nur bei Bedarf anschauen):
- `grj5i0` (Technical Artist)
- `8u9r6d` (Asset-Katalog)
- `gs9sol` (Stadtbild S-Straße R3b)
- `lb6ok1` (Animations-Regie)
- `bo1k2w` (Deko-Lieferungen)
- `mc69nr` (Roadmap-Seite)
- `eb1oja` (Ober-QS-Ablage)
- `wip-gewaesser` und `wip-fahrzeuge` (geparkt)

## 7. Feste Regeln von Lord (Kurzfassung, Details im Master v19)

- Rangfolge der Vorbilder: **Lord > Undead Legacy > 7 Days to Die > Rest**. Rezepte, Beute, EXP, Skills, Fortschritt und UI wie Undead Legacy (eigene Grafiken), Bauen und Welt wie 7 Days, nur realistischer. Nichts 1:1 kopieren.
- **Gebäude nur aus herstellbaren Blöcken**, auch Brücken und Händler. Straßen sind Geländetextur, kein 3D-Modell.
  - Zustände: gut erhalten (fluchtartig verlassen), zerstört, völlig zerstört.
  - Nicht steril: Zäune und Mauern an allen Ecken verbunden und auf dem Boden.
  - Schränke, Regale, Kamine und Öfen stehen an Wänden. Möbel stehen realistisch, viele Varianten.
- Maßstab wie 7 Days: Block 1 m, Spieler 1,80 m, Geschoss 4 Blöcke (3 licht + 1 Decke), 4–5 je nach Stil. Möbelraster laut `MOEBEL_RASTER.md`, z. B. Doppelbett 2×2. Kamin-Öffnung nimmt eine 1×1-Feuerzelle auf.
- Leistung: **144 echte FPS mit Endgrafik in der Hordennacht mit ≥ 100 nahen Zombies**, mit Zerstörung, Fallen und Geschützen. Keine Nachladeruckler oder Freezes. Frame Generation zählt nicht.
- Alles erdenklich Mögliche einstellbar (Optionen wie 7DtD/UL). Schatten und Effekte einzeln in Stufen.
- **Nur Gratis-Assets**, nichts kaufen. Privatprojekt (kein Verkauf): rote Lizenzen sind erlaubt, müssen aber markiert werden.
- Löschen nur mit Lords Okay. Connectors nur mit Lords Okay. 7 Days to Die selbst nicht anfassen. Keine Windows-Einstellungen ändern.
- Lords PC: Leistungsläufe nur **1× täglich gebündelt** plus 3-Uhr-Nachtlauf. Messläufe nur im Release-Build. Während eines Laufs keine Hintergrundabfragen, und Fensterfokus nicht stören („Minimized“ in der Kopfzeile macht den Lauf ungültig).
- Erst muss alles laufen (Grundgerüst), Schritt-Sounds ganz zum Schluss.
- Lord schreibt Deutsch. Kurz melden: fertig, blockiert oder Frage. Wenn eine Frage von Lord in Arbeit ist, kurz sagen, was gerade geprüft wird.
