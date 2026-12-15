# QS_CHECK P12 – Leuchten (Lampenregel), Stromregel, Fab-Props Welle 26/27

Block-Bauer, 15.12.2026. Master v19 S19 (nichts grell, AAA), S21 (Nachtrag Lampenregel, Lord 15.12. 10:04: „Die Lampenschirme sollten aber durchsichtig sein, leicht verschmutzt und im inneren die Birne etc zu sehen sein, bei Lampen, die sollte auch später eine Stromzufuhr benötigen und leuchten“), S23. Stromsystem später nach Undead Legacy (Lord 10:06: bestimmte Türen und Tore nur mit Strom, „alles was aus Stahl ist oder sehr dick und schwer“).

## A – Aufgabe
1. **Lampen neu gebaut (Eigenbau, 9 Blöcke):** Hallenleuchte (intakt/abgehängt/zerbrochen), Wandleuchte außen (intakt/zerbrochen), Vordach-Einbauleuchte (intakt/zerbrochen), Hängelaterne (intakt/zerbrochen). Abdeckung ist ein durchsichtiges Glas-/Acrylnetz (alpha 0,30, Schmutzmaske aus dem Set „acrylglas_klar_verblasst“), innen sichtbar Glühbirne mit Messingfassung bzw. zwei Leuchtstoffröhren in Fassungen. Zerbrochen: Glasreste, Birne fehlt (Fassung bleibt).
2. **Leucht-Marker und Stromregel in 71+ Blöcken** (`tools/blockbau/strom_marker.py`): jede Lampe bekommt im GLB einen Knoten `ls_light` (Extras: typ, farbe, reichweite_m, braucht_strom) und Wurzel-Extras `braucht_strom`, `licht_zustand`. Katalog und Index (`neue_bloecke.json`) führen `braucht_strom`, `licht{typ,farbe,reichweite_m}`, `licht_zustand`. Marker sind nur Daten; keine Echtzeit-Lichter im Katalog erzwungen (Leistung).
3. **Tore/Türen:** 47 Stahl-/Schwerteile bekommen `braucht_strom` und `strom_fallback` (`handkurbel` bei Rolltoren, Hallen-/Schiebetoren, Bunkertor, Zugbrücke; sonst `nein`): Rolltore und -kästen, Feuerwehr-Hallentore, Sektionaltor, Schiebetore, Hangar, Bunkertore/-türen, Stahl-/Sicherheits-/Zellentüren, Tresortür, Kühlraumtür, Falltür Stahl, Schranken, Zugbrücke, Eisen-/Metalltore, Gitterwand. Holz-/Leichttüren bleiben ohne Strom.
4. **Oberlicht/Lichtband** ist Tageslicht (keine Lampe) und wurde wieder entmarkiert.
5. **Fab-Props Welle 26 (24) und 27 (30)** aus Lords Fab-Bibliothek, umgewandelt, geprüft, nur lokal.

## G – Geprüft
- Kontaktbögen Welle 26/27 und Leuchten Ober-/Unteransicht durchgesehen. Verworfen: Notfunk (Schneefläche, klein), Schild Route 66 (Linie), Dachschild Neon, Deckenleuchte rund, Kochtopf (Deckel verdreht), Schneidebrett (1,5 cm), Kaffeemaschine (Konvertierfehler), Säulenschutz (Fehler), Schubkarre/Holztür verziert/Gasflaschen-Set/Strommast (falsche Größe oder Mesh kaputt). Vier Props mit Maßstabsfaktor neu umgewandelt (Aggregat, Boiler, Werkzeugkasten, Mülltonnen).
- Offen: Die umgewandelten Fremdleuchten (Käfig-, Sicherheits-, Schott-, Warn-, Straßenlampen, Hängeleuchte Diner, Hallenleuchte Emaille, Leuchtstofflampe, Radleuchter) tragen den Marker, ihre Schirme sind aber so, wie das Quellmodell sie hat (nicht alle durchsichtig). Nächste Runde: Radleuchter und Straßenlampen als Eigenbau mit Glas und Birne.

## M – Maßstab
Alle Maße im Index ±0,15 m gegen die GLB (Test). Birne 7–14 cm, Röhre 1,1 m, Hallenleuchte 1,2 m, Laterne 21 cm, Fußpunkt unten Mitte.

## P – Leistung
Eigenbau-Leuchten 248–1148 Dreiecke je Block, ein transparentes Glasnetz je Leuchte (wenige Transparenzflächen), Dreiecksbudget unverändert (vorher 90–600, nachher max. 1148 für die Hallenleuchte wegen Röhren). Marker kosten keinen Laufzeitaufwand. Fab-Props 0,1–3,6 MB, 220–9000 Dreiecke, Textur ≤1K.

## V – Vorher/Nachher
Vorher: Schirm milchig-undurchsichtig, keine Birne. Nachher: `docs/qs/bilder_leuchten/leuchten_oben.jpg` (alle neun von oben), `leuchten_unten.jpg`, `hallenleuchte_unten_nah.jpg` (Röhre unter der Abdeckung). Fab-Bilder liegen nur lokal (`_neue_bloecke/welle26_fab4/bogen`, `welle27_fab5/bogen`).

## Test
`NeueBloeckeTest` neu: jede Lampe hat `braucht_strom` + `licht` im Index und den Knoten `ls_light` im geladenen Modell; Rolltore/Bunkertor/Feuerwehr-Hallentor `braucht_strom`. Läufe mit MusterhausTest.

## Master-Abgleich
S19 (AAA, nichts grell: kein Emissivmaterial, Birne nur Alpha), S21 Lampenregel erfüllt für Eigenbau, S23 Fab-Teile nur lokal, `docs/LIZENZEN.md` ergänzt.

## Nachtrag P13–P15 (15.12. 10:40)
- **P12/P13 Schmutz sichtbar (Nachbesserung Koordinator):** neue Eigentexturen `ls_lampenglas_schmutz` (Staubfilm, Wischspuren, Tropfstreifen, Fliegenpunkte; Schirm weiter alpha 0,38, ein Glasnetz je Leuchte) und `ls_lampengehaeuse_schmutz` (dunkles Metall, Staub, Rostläufer, Punkte). Fremdleuchten ersetzt durch Eigenbau mit Glas, Birne und Fassung: Kirche-Radleuchter 2x2 (12 Gläser, 4 Ketten, +zerbrochen), Peitschenlaterne 1x4 (+zerbrochen), Käfigleuchte Industrie (Röhren, Drahtkorb, +zerbrochen), Sicherheitsleuchte Wand (Glaszylinder, Birne, Schutzkorb, +zerbrochen). Marker `ls_light`/`braucht_strom` bleiben. Bilder: `bilder_leuchten/leuchten_schmutz_1/2.jpg`.
- **P14 Friedhof (AAA-Nachbesserung):** 28 Blöcke = 7 Formen (Kreuz, Stele, Liegestein, Kindergrab, Doppelgrab 2x1, Stele mit Urnenaufsatz, Urnenwand 2x1) × 4 Texturen (hell, dunkel, moosig, zerstört). Eigentexturen mit Inschrift-Relief (Normalmap aus eingemeißeltem Text), Moos, Flechten, Setzrisse, Tropfstreifen; Rundbogen-Stelen, Sockelstufen, Fasen, Bruchform (zerstört: abgebrochener Bogen, fehlender Kreuzarm, herausgebrochene Urnenplatten). Die 5 einfachen Grabsteine aus P11 sind zurückgezogen. Bilder: `bilder_friedhof/`.
- **P15 Handkurbel:** siehe `TOR_KURBEL_SCHNITTSTELLE.md`, 4 Modelle, 14 Tore mit `ls_crank_mount`, Bilder `bilder_kurbel/`.
- **Test:** `NeueBloeckeTest` 29/29 mit MusterhausTest (neu: Lampenmarker, Handkurbel; Maßprüfung rechnet jetzt die Knoten-Transforms ein). Achtung: nach Testcode-Änderung vor dem Lauf `dotnet build`, sonst läuft der alte Stand.
- **Maßangaben:** `katalog_nachpflegen.bbox` addiert Knoten-Translationen (Kurbel-Pivot) und fällt bei Nur-Kollisions-GLBs auf 0 zurück; 11 versehentlich überschriebene Maße der alten Stadtblöcke (Ampelmast usw.) wiederhergestellt.
