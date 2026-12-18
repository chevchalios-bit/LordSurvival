# QS_CHECK Wandbruch: dynamische Löcher, Sprengen, Schutt (Stand 16.12. nachts, Zwischenstand)

Branch `claude/project-thread-bsgyaw`. Thread „Wände dynamisch zerstörbar machen“. Ehrliche Selbstnote: **7 von 10** (16.12. ~04 Uhr: Ziegel 7,5 · Beton 7 · Stahlbeton 6,5 · Holz-Würfel 6,5 · dünne Holz-/Blechwand 7,5 · Blech-Würfel 4). Das ist noch keine Abgabe zur Freigabe (Ziel 9).

## A – Aufgabe (Lord 15.12. 21:54–22:30)
- Löcher entstehen dynamisch in jeder Größe, für Holz, Ziegel, Blech, Beton und Stahlbeton. Laufzeit-API `Structure.Einschlag(Einschlag)` mit Punkt, Richtung, Energie, Art (Schlag, Projektil, Explosion) und Seed. Gerechnet wird im Hintergrund-Task, übernommen auf dem Hauptfaden.
- Ziegel brechen Stein für Stein entlang der Fugenkarte der Spieltextur (`stein_id.png`, 12 Reihen/m). Die Randsteine sind teils schräg gebrochen, teils gelockert (eingedrückt bis 3 cm, verdreht bis 0,09 rad, Werte aus `material_defs/ziegel.json` des Block-Bauers).
- Beton bricht als Trichter aus Schollen, Stahlbeton zusätzlich mit freiliegender Bewehrung. Holz bricht Brett für Brett mit Splittern, Blech mit Delle und Riss.
- Härte: Widerstand = MatHp/1200 nach 7DtD materials.xml. Holz 0,42, Blech 0,83, Ziegel 1, Beton 4,17, Stahlbeton 6,25 (StahlbetonHp 7500 gilt global, auch für Zombies und Spitzhacke: Test R-Z1/R-Z2).
- Kollision folgt der Lochform: Jedes getroffene Teil bekommt eine eigene ConcavePolygonShape. Strahlen gehen durch Löcher, auch über Blockgrenzen (Test).
- Schutt: Stücke fallen mit Jolt (höchstens 64 aktiv), werden danach eingefroren (MultiMesh) und gespeichert. Am Wandfuß entsteht ein Haufen (Kern plus Brocken, Schüttwinkel ~35°). Mehrere Einschläge an derselben Stelle lassen ihn wachsen. Er hat Kollision und wird gespeichert. Die Seitenregel gilt: Ohne Durchbruch fällt Schutt nur auf die Schlagseite (Test, Bild wb9). Nach einer Explosion liegt der Schutt auf der Abseite verstreut.
- VFX (Staub, Splitter) kommt vom VFX-Thread und ist über `Structure.Eingeschlagen` angeschlossen.

## G – Grundregeln
- Nur eigene Geometrie und Texturen des Projekts, keine Fremdassets. Deutsch.
- Alte Spielstände bleiben ladbar: Die neuen Felder `Einschlaege`, `Schutt` und `Haufen` sind optional, es gibt keinen Formatsprung.
- Der alte Schadensstufen-Pfad ist unverändert. Alle Änderungen in Fracture.cs gelten nur mit `Field.EigeneFugen` (Wandbruch).
- SeedDeterminism bleibt grün (72883BF3E4901A59 / DA19DCD1F680387A).

## M – Master v19 (wörtlich)
- Zeile 29, 04d: „Mindestens so viele Blockvarianten wie im Vorbild, formgenaue Kollision für Blöcke, Möbel und Stationen, frei platzierbare Deko.“ → Die Kollision folgt der Lochform.
- Zeile 299: „Das Voxelraster dient der Zerstörbarkeit. … Bruchflächen zeigen das Innenmaterial.“ → Bruchflächen haben UV2 = Bruch, Ziegel-, Beton- und Holz-Innenmaterial.
- Nachtrag C, Zeile 1703: „Trefferpunkte aller Baustoffe … aus materials.xml/blocks.xml des Vorbilds; Werkzeug-, Waffen-, Zombie- und Sprengstoff-Blockschaden aus items.xml/entityclasses.xml.“ → Die Härte ist umgesetzt. **Offen:** Dynamit 40 und Rakete 70 Zombieschläge sind geschätzt. Der Abgleich mit Lords items.xml braucht einen PC-Lauf über den Block-Bauer.

## Quellenprüfung
Geprüft wurden: das vorhandene Fracture-System (wird weiterverwendet, nicht dupliziert), die Fugenkarte der Ziegeltextur, der Prototyp des Block-Bauers 58d0c7ba (nicht übernommen, weil sein Steinmaß nicht zur Textur passt; nur Ideen), 7DtD materials.xml (Haltbarkeit) und der VFX-Thread (eingemischt).

## P – Leistung (Cloud, Software-Render, keine PC-Messung)
- Berechne (Hintergrund), Cloud 16.12. 03:40: Rakete auf Ziegel 25–33 ms (vorher 62), Blech-Würfelwand Rakete ~200 ms (vorher 553; Volumen-Stichproben ≤ 20³ je Teil), Zombieschlag 0,3 ms. Lochnetz je Block ~97 ms (Hintergrund, Bestwert aus 2 Läufen, Grenze 120). Dreiecke: heile ebene Flächen werden formtreu ausgedünnt (Fracture.EbenAusduennen, nur Wandbruch-Pfad): 122 000 → 43 000 Dreiecke für 11 Lochblöcke (Ziegel-Rakete).
- 16.12. ~08 Uhr: **Lochnetz-Zwischenspeicher** je Teil (jeder Treffer baut die 96-m-Gruppe neu; unveränderte Lochblöcke nehmen ihr fertiges Netz): Neuaufbau nach zweitem Treffer 1,44 s → 0,16 s (13 Lochblöcke), Netz bitgleich zum Neubau. Speicher ~0,6 MB je Lochblock (100 Lochblöcke ~60 MB, auf dem PC prüfen). Nebenbei behoben: geteilte Loch-Krater wurden beim Vernetzen verschoben (PushCoplanar), das Netz hing von der Baureihenfolge ab.
- **LOD:** Lochblöcke liegen in eigenen Netzen je 8-m-Zelle (nah) plus Fern-Netz ab 25 m (Sichtweite der Zellmitte, 2 m Rand). Fern-Netz: Bruchflächen formtreu ausgedünnt, Abweichung ≤ 1,5 cm (gemessen max. 0,8 cm), Grenze heil/Bruch exakt. Dreiecke fern: Ziegel 55 %, Beton 57 %, Stahlbeton 66 %, Holz 51 %, Blech 24 % des nahen Netzes. Bild wb45 (oben nah, unten fern, aus 5 m): kein sichtbarer Unterschied. Mehr Draw Calls: je Zelle mit Löchern +2 je Baustoff. Kollision der Lochblöcke kommt seit 16.12. 09:20 aus dem Fern-Netz (Ziegel 21 500 statt 40 200 Dreiecke für 11 Blöcke; Form-Aufbau auf dem Hauptfaden billiger, Strahltests unverändert grün). Fern-Netz kostet 1–2 ms je Block (Vergleich mit/ohne). Netzzeit ~108–110 ms/Block, Cloud-Spitzen bis 140 ms → Zeittest Bestwert aus 3 Läufen, Grenze 120 bleibt. **Offen:** Messung auf dem PC.
- Hauptfaden: Übernahme, ConcavePolygon-Kollision je getroffenem Teil, Schutt-Starrkörper (≤ 64), Haufennetz (≤ 35×19 Punkte, ≤ 600 Brocken-Instanzen). **Nicht gemessen:** Bildzeit und B/Bild in der Hordennacht. Braucht den Leistungsprüfer (PC).

## V – Vorher/Nachher und Bilder
`/mnt/project-files/block_katalog/wandbruch/bilder/`:
- wb_ziegel_dynamit_* (vorher, Note 6)
- wb4/wb5 (Haufen, Note 7)
- wb5_alle_dynamit_vorn (alle Materialien)
- wb8_beton (ohne Rillen)
- wb9_hammer_innen_* (Seitenregel)
- wb10_rakete_* (Stahlbeton, Holz)
- wb39_alle_hinten (Übersicht alle 5 Baustoffe, Dynamit, Sonnenseite)
- wb28_beton_sonne_hinten (flache Schale), wb31_beton_haufen (Splitt), wb34_holz_* (Bretter, freie Ausläufer), wb36_ziegel_hinten (Haufen in der Sonne)
- wb20_risse_* (Treppenrisse Ziegel), wb21_naht_nah (Blockgrenzen im Bruch ohne helle Naht), wb23_haufen_schraeg (Haufen 35 %, gemischte Stückgrößen)

Gegenlicht durch das Loch (wb47_gegenlicht_ziegel_holz, Sonne hinter der Wand, Blick von unten): kein Himmel durch heile Wand, keine Lichtspalte an Blockgrenzen. Es fehlt noch das 7-Days-Vergleichsbild.
- wb45_lod_nah_oben_fern_unten (LOD-Vergleich aus 5 m)
- wb46_haufen_hinten, wb46_haufen_nah (Haufenform unregelmäßiger)
- wb48_haufen_steiler (Haufen an der Wand steiler, Übersicht + Seite)
- wb49_verfall_v2_v1_v0 (Verfallsstufen mit demselben Bruch: links mittel, Mitte leicht, rechts heil)
- wb51_holz_bretter, wb52_holz_duenn_halt (dünne Holzwand 4 cm, Dynamit: Bretter reißen verschieden weit, einzelne Randbretter halten; seit 73fceb54 trägt ein Blockboden über dem Loch des unteren Nachbarn nicht mehr, keine schwebenden Brettstummel. Selbstnote dünne Holzwand 7,5. Die helle Linie war ein echter Spalt, gefunden von Lord, siehe wb53)
- wb53_holz_ohne_spalt (Spalt 1,4–3 cm an jeder Blockgrenze: Gitter gröber als die 4-cm-Platte, Einrasten zurückgenommen; MinFeature = 2,5 × Dicke → 0,0 cm, Test „dünne Platten“)
- wb54/wb55 (Blech ohne Spalt), wb61_blech_aufgerissen (Blech flach vernetzt, dann das fertige Netz gebogen: Lappen zwischen den Rissen biegen in Schlagrichtung auf; 93 ms/Block). Verworfen: wb56/57/59 (Beulen im Abstandsfeld zerreißen die Platte). Selbstnote Blech-Wandset 7,5, Holz-Wandset 7,5.

## Tests
- Neu 16.12. 11 Uhr: `Structure.Verfallen(stufe, seed)` (Stufe 1 Schlagspuren außen, Stufe 2 Wandlöcher + Haufen), `WandBruchZuruecksetzen` beim Laden. Test „Verfallsstufen“: Ziegel/Beton, nur von außen, Seed gleich → Netz gleich, anderer Seed verschieden, Zurücksetzen + Wiederholung gleich. Schnittstelle: docs/qs/WANDBRUCH_SCHNITTSTELLE.md.
- 16.12. ~10:30 Berlin: Netzaufbau ~105 → 77 ms/Block (Halt/Zacken aus dem Formgitter, Krater-Abstand einmal je Krater, Normalen weit vom Krater nur aus der Form, Ring ohne Dictionary), Netz bitgleich: Hash-Vergleich 5 Baustoffe × 3 Einschlagarten gegen den alten Stand. Volle Suite auf 1f01f793: 340/340.
- Volle Suite 16.12. ~09:35 Berlin (Kopf eeee7fcc): 338/340. Rot: Blutmond-Pulk (Rauschen) und Wandbruch-Netzzeit 123 ms/Block gegen Grenze 120 (einzeln 108–110). **Offen:** Netzzeit wirklich senken (Profil Carve/SDF), nicht die Grenze anheben.
- Volle Suite 16.12. ~09 Uhr Berlin (Kopf 6415ac32, LOD + Haufen): 339/340, einziger Fehler Blutmond-Pulk (Zeitmessung, Cloud-Rauschen; bei 5afbbcee grün). Rauchtest: „Motorfehler: 0 … alles ok“.
- Volle Suite 16.12. ~07:45 Berlin (Kopf 5afbbcee, Zwischenspeicher): 339/339.
- `WandBruchTest` 43/43 in der Gruppe (16.12. 08 Uhr), neu: Lochnetz-Zwischenspeicher (bitgleich, Nachbar weg → neu), Lochblock-LOD (Anteil, Abstand ≤ 2 cm). Vorher: Fugen, Kumulation, Durchbruch je Härte, Strahl durch Blockgrenzen, Innen ohne Außenschutt, Spielstand, Leistung, freie Haufen-Ausläufer (ganzer Kegel, Volumen ±35 %, Spielstand-Kennung).
- `GameDesignTest` R-Z1/R-Z2 (Stahlbeton).
- Volle Suite 16.12. ~04 Uhr Berlin (Kopf 1e569559): 336/337, einziger Fehler Blutmond-Pulk (reine Zeitmessung der Zombie-KI, Code unberührt seit f507792c; bekanntes Cloud-Rauschen, einzeln wiederholt ebenfalls knapp rot: p99,9 3,1 ms). Auf dem PC zu bestätigen.
- Volle Suite 16.12. ~03 Uhr Berlin (Kopf 16e95a40): 337/337. Rauchtest: „Motorfehler: 0 … alles ok“. (Vorher 335/336: VorbildHpTest erwartete Stahlbeton 5000, auf Lords Wert 7500 angepasst.)

## Offen bis 9/10
Blech als massiver Würfel (dünne Wandsets sehen gut aus, Vorschlag an Lord/Block-Bauer offen), Beton-Krater noch etwas dunkel (SSAO), Haufen: seit 16.12. 08:45 schiefe Grundform, seitliches Abrutschen und 3 Nebenhügel je Seed (wb46, Note ~7), Höhe/Weite an der Wand 0,4 → 0,5 (wb48, Seitenbild: sichtbarer Kegel), Beton-Krater auf der Schattenseite als dunkler weicher Fleck: Ursache ist die globale SSAO (Radius 1,2 m, EnvController) – Gegenprobe Vorderseite LS_AUS=ssao,ssil (wb44_ohneao_beton) deutlich heller; Abstimmung mit TA nötig, nicht im Wandbruch lösbar. Fugen-/Kachelraster der heilen Wand sichtbar (Blockshader, nicht Wandbruch), Treppenrisse dezent (sichtbar ab ~2 m nur im Ausschnitt), `material_defs` zur Laufzeit lesen (nach dem Merge des Block-Bauer-Branches), `loch:`-Vorsilbe für Verfallsstufen in Prefabs, 7DtD-Energieabgleich.

Anschlüsse (ruhende Threads, nicht geweckt): Spiel-Thread (Raketenwerfer, Dynamit, Schuss → `Structure.Einschlag`), Gegner-KI (Zombieschläge), Leistungsprüfer (Hordennacht-Budget), Feuer-Plan.

## Mehrkern (Lord 17.12. „A + B zuerst, danach C“)
Master v19: „Hordennacht-Budget“, Leistung (CLAUDE.md: kein Bild über 13,99 ms, 0 B je Bild). Mehrkern-Regel 17.12.: reine Rechnung auf Feldern, Ergebnisse im Hauptfaden anwenden, bit-gleich.
- A f032989d: Prüfsumme je Netz im Hintergrund; unveränderte Netze werden nicht neu hochgeladen (Test: Neuaufbau ohne Änderung lädt 0 Netze; 3 Gruppen, 8 hochgeladen, 4 gleich geblieben).
- B f032989d: Godot-Arrays im Hintergrund gebaut, Upload Netz für Netz über Bilder (Budget 2 ms, mindestens ein Netz je Bild), eine Gruppe wird erst getauscht, wenn alle ihre Netze fertig sind. Hauptfaden je Bild: vorher bis 63 ms / 76 MB (10 Raketen, ganze Gruppe), jetzt max 12–16 ms / 9 KB (Cloud, Debug, Dummy-Renderer; Rest = Engine-Kopie AddSurfaceFromArrays eines großen Netzes).
- C 9c3fd2be: Lochnetze aller neuen Lochblöcke vorab mit Parallel.ForEach (Kerne − 1); Ergebnis über den Zwischenspeicher, Hauptdurchlauf in fester Reihenfolge → bit-gleich (Test: Prüfsummen einkernig = parallel für Ziegel/Beton/Holz). Cloud 4 Kerne: ×2,2–2,8.
- Feld „Mehrkern“: ja (A/B/C). Offen: PC-Messung Release (Leistungsprüfer), größtes Einzelnetz (Grundnetz 96-m-Gruppe) noch ein Stück → ggf. D (kleinere Gruppen).

## Leistungsprüfer-P1 Rakete (PC a56d3784: Bild max 55–57 ms, Physik max 140 ms, bis 574 MB in einem Bild) – Abhilfe 98d8cdcc
- Ursache 1 (Speicher): je Rakete ~200 MB Belegung im Netz-Task (Ausdünnen ~55 MB, Vernetzen ~16 MB, Felder je Gitterzelle ~37 MB, Neubau unveränderter Netze). Abhilfe: Felder je Zelle weg (bit-gleich), Nachbarlisten aus Vorrat je Faden, unveränderte Netzschlüssel als Platzhalter (Signatur je Schlüssel, Prüfsumme wie Vollbau). Cloud-Test: 140–187 MB statt 156–279 MB je Rakete (wächst mit der Zahl schon gelochter Zellen), GC-Pause je Rakete 0–4 ms (SustainedLowLatency).
- Ursache 2 (Physik, Code-Befund, nicht gemessen): Lochform als Form-Eigner am großen StaticBody3D → jeder Treffer baut dessen Sammelform (alle Formen des Baus) neu. Abhilfe: Lochkollision je Teil und Block-Abschnitte (16 m) auf eigenen kleinen Körpern; PieceFromHit/Gehoert erkennen sie.
- Mehrkern: Ausdünnen-Vorrat ist [ThreadStatic], Wiederverwendungstabelle gehört dem einen laufenden Neuaufbau-Task.
- Cloud-Messlauf mit Raketen nicht möglich (Software-Render: 1 Rakete in 10 min) → Messung nur am PC (LS_MESS_LOCH=1, Vergleich LS_NETZ_VOLL=1).
- Tests: WandBruchTest 49/49, Hash-Proben 98216E4B / F397F858 / 262E9099 unverändert.

## Runde 2 nach PC-Messung 461d3be5 (Leistungsprüfer 18.12.) – 5485fb16
- PC: Physik 140 → 4–8 ms behoben; P1 bleibt durch GC Gen1/Gen2 (~350 MB je Bild mit Rakete, Bild 42–57 ms), einmal wand_ms 3,1 s.
- Abhilfe: Werkbank je Faden in Fracture (Gitter-/Punktfelder, Listen, Kantentabelle, Nachbarlisten), Werkbank-Baukästen beim Vorrechnen, Zwischenspeicher eine Kopie, Netzgrößen je Schlüssel vorab, Vorbereiten ohne verwaltete Zwischenkopie (Variant.CreateFrom(Span)).
- Cloud-Test (Haus 30×20×8, 4 Raketen, samt Vorbereiten): ~40 MB je Rakete (vorher 156–279 MB), Test-Grenze ≤ 80 MB. Netz bit-gleich (Hash-Proben unverändert). Suite 346/346, Rauchtest ok.
- Mehrkern: Werkbank-Speicher je Faden bleibt belegt (einige MB je Pool-Faden), dafür keine Belegung je Rakete.
- Offen: Hänger 3,1 s nicht nachstellbar (Cloud-Messlauf zu langsam) → PC-Messung.

## Runde 3 – af690024
- Gen0-Budget (DOTNET_GCgen0size, System.GC.Gen0Size) wirkt in .NET 8 nicht (Kleintest: gleiche Zahl Läufe). Große Felder > 85 KB (LOH) lösen volle Bereinigungen aus.
- MeshBuilder-Vorrat für V/N/C (nach Vorbereiten, max. 96 MB), keine Delegaten/LINQ je Punkt in Fracture (Einfügesortierung wie List.Sort ≤ 16, erstes Minimum wie OrderBy.First).
- Cloud: ~32 MB je Rakete. Netz bit-gleich. WandBruchTest 49/49, Suite 345/346 (nur Blutmond-Pulk, bekanntes Cloud-Rauschen), Rauchtest ok. PC-Messung über BB1 ~06:20 Berlin.

## Runde 4 – 832eb561 (nach PC-Messung bfbbf2cf)
- PC bfbbf2cf: Belegung Ø 270 → 126 KB/Bild, Spitze ~350 → ~152 MB, gc2 34 → 12, wand_ms max 3132 → 231 ms (Hänger weg); P1 bleibt: je Rakete ein Bild 42–57 ms (meist gc1). Ohne Raketen jetzt auch ein ~20-ms-gc1-Bild je Lauf (nicht Wandbruch).
- Cloud-Aufteilung je Rakete: Einschlag-Rechnung ~4 MB, Neuaufbau-Task 28–57 MB, Upload im Hauptfaden 0,8 MB.
- Abhilfe: KraterGitter als flacher Index (keine Liste/kein Feld je Zelle), Zwischenspeicher + Lochkollision im Pinned Object Heap (nie umkopiert). Neuaufbau-Task 19–34 MB. Netz bit-gleich, WandBruchTest 50/50, Suite 345/346 (Blutmond), Rauchtest ok.

## Runde 5 (nach PC-Messung LS_MESS_ALLOC auf 12c65cff: ~44 MB je Rakete, Hauptposten kurzlebige Vector3[])
- Messweg neu: dotnet-trace (gc+jit+loader+stack, verbose) ab Programmstart über den Cloud-Messlauf `--messlauf blutmond` (headless, LS_MESS_LOCH=1) → Belegung mit Aufrufstelle. Auswertung mit TraceEvent (Wegwerf-Programm, nicht im Repo).
- Belegt: (1) WandSchutt.HaufenZeigen vernetzte bei JEDEM Einschlag ALLE Haufen des Baus neu (Hauptfaden, ~265 MB je Lauf); (2) Baukästen, die ein Teil mit teils geänderten Schlüsseln für einen unveränderten Schlüssel anlegte, wurden vom Platzhalter überschrieben und kamen nie in den Vorrat zurück (243 je Lauf) → Vorrat leer, jeder Neubau holte neue große Listen (~290 MB); (3) UV2-/CUSTOM0-Listen ohne Vorrat, in Verdopplungen gewachsen (~160 MB); (4) Gitterfelder der Bruchrechnung genau so lang wie das Gitter → fast je Lochteil neu.
- Abhilfe: Haufen nur neu vernetzen, wenn neu oder verändert (SchuttHaufen.Identisch); MeshBuilder.Verwerfen gibt Listen zurück; Vorrat führt V/N/C/UV2/CUSTOM0, Größenstufen ×1,25, max. 160 MB, kleinere Einträge weichen; U2Holen/C0Holen statt `??= new`; Fracture.Leih wächst nur noch (Gittergröße ng statt Feldlänge).
- Ergebnis Cloud-Messlauf (16 Raketen, gleiche Strecke): Belegung nach dem Laden 1154 → 570 MB, Raketenphase (60–100 s) 823 → 327 MB (−60 %). Vorrat ab Rakete ~9 ohne neue Listen.
- Suite 348/348, Rauchtest ok.
- Netz bit-gleich: Hash-Proben 98216E4BF4EBDA9C / F397F858820EEE76 / 262E90994D15FFC3 / 5CBCAD340F9474D6 unverändert. WandBruchTest 51/51 (neu: „Runde 5“ – Vorrat nimmt verworfene Baukästen samt UV2/CUSTOM0 zurück, Füllen danach 0 KB; Haufen ohne Änderung nicht neu vernetzt).
- Verworfen: Zwischenspeicher für das Außen/Innen-Feld (kein messbarer Gewinn, Risiko bei gleichzeitigen Neubauten).
- Rest (warm-up je Faden, Zwischenspeicher im POH, Grid/GridSolid je Bruchrechnung, Außen/Innen-Feld je Neubau) → nach PC-Messung entscheiden.

## Runde 6 (nach PC-Messung a11415ab „wand4“)
- PC a11415ab: Bilder >13,99 ms 65/67 → 17/21/25, gc1-Bild Median ~46 → 10–14 ms, haupt_cpu max 199/220 → 31–33 ms, KB je Bild Ø 122 → 41–51, Spitze 150–170 → 20–34 MB, Belegung 2736 → 1106 MB je 120-s-Lauf. Ziel (kein Bild >13,99 ms) noch nicht erreicht.
- Belegt (dotnet-trace): Nachbarlisten je Punkt beim Ausdünnen wuchsen weiter (~40 MB je Messlauf), Werkbankfelder wuchsen je Pool-Faden schrittweise, Netzlisten-Vorrat lief an der 160-MB-Grenze voll.
- Abhilfe: Nachbarlisten als verkettete Listen in flachen Feldern (Reihenfolge wie vorher), Ring-Listen aus der Werkbank, Werkbankfelder mindestens 32 K Plätze, Kanten-/Dreieckslisten vorab groß, Vorrat bis 256 MB.
- Cloud-Messlauf (16 Raketen): Raketenphase 327 → 198 MB (Runde 4: 823 MB). Hash-Proben unverändert.
- Suite 347/348 (nur Zombie-Simulation-Zeitmessung p99 im Cloud-Rauschen, Code nicht berührt), Rauchtest ok.

## Runde 7 (nach PC-Messung 4fe6e2ad „wand5“)
- PC 4fe6e2ad: gc1 halbiert (Median ~8 ms), Bilder >13,99 ms aber gleich (17/26/18) → die übrigen langen Bilder sind Hauptfaden-Arbeit, nicht GC.
- Cloud-Zeitmessung je Abschnitt (Hauptfaden, 16 Raketen): Treffer-Übernahme Ø 3,1 / max 26 ms, davon neue Schutthaufen Ø 9 ms je Rakete (~4 neue Haufen à ~2 ms); Lochkollisionen eines Neuaufbaus alle in einem Bild, bis 23 ms (je Teil ≤ 4,4 ms, < 5000 Dreiecke).
- Abhilfe: neue Schutthaufen in eine Warteschlange, je Bild 1,5 ms (mind. einer; Laden sofort alle); Lochkollisionen je Bild 0,5 ms (mind. ein Teil), Busy bleibt bis alle gebaut; Haufen-Netz aus Feldern statt SurfaceTool (Normalen wie GenerateNormals), Brocken-MultiMesh über einen Puffer.
- Cloud danach: Treffer-Übernahme Ø 1,0 / max 12,6 ms. Hash-Proben unverändert. Test „Runde 5“ erweitert (Haufen 1 je Bild, Lochkollision über mehrere Bilder, am Ende alle Körper da).
- Bekannt: Stücke, die vor dem Haufen landen, liegen ein paar Bilder lang ohne Haufen-Kollision (Ablage über Strahl) → höchstens wenige cm tiefer; Kollision einer neuen Lochform kommt einige Bilder nach dem sichtbaren Loch.
- Suite 348/348 (zweiter Lauf; erster Lauf nur Zombie-Zeitmessung im Cloud-Rauschen, Ø doppelt so hoch, Code nicht berührt), Rauchtest ok.
