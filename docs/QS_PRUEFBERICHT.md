# QS-Prüfbericht (Ober-QS) – aktueller Stand

Archiv (wörtlich): bis 7.12. 05:45 Berlin `docs/archiv/QS_PRUEFBERICHT_bis_7-12-0545.md`, 05:45–13:50 `docs/archiv/QS_PRUEFBERICHT_7-12-0545_bis_1350.md`, 7.12. 13:50–8.12. 10:00 `docs/archiv/QS_PRUEFBERICHT_7-12-1350_bis_8-12-1000.md`. Schnitt, sobald diese Datei 15 KB übersteigt. Gültige Prüfregeln: `docs/QS_PRUEFLISTEN.md` (Abschnitte 0a, A–H, M, P). Maßstab: `docs/MASSSTAB.md` (PR #19).

## Grundregeln (Lord + Ober-QS, gelten weiter)
- Masterdokument v18 hat Vorrang; Abweichung nur nach Lords ausdrücklicher Entscheidung.
- Ober-QS gibt als Einzige ENDFREIGABE (an Lord, main, Discord). Fach-QS: Bild (A, B, D, F, Waffen), Bau/Welt (C, E, POI, Möbel, Kollision), Code (G), Maßstab (M), Leistungsprüfer (P). Widerspruch → strengere Sicht gilt.
- Nur Bilder aus dem Spiel (Godot, Spiel-Licht/-Kamera) zählen. Jede Abgabe mit QS_CHECK.md; ein widerlegter Haken → nächste Abgabe nur mit Belegbild je Haken.
- Pflicht: Durchsicht/Löcher, Maßstab (Liste M), Schatten ≥35 % (dunkler Naturboden ≥30 % nur mit Graukarte ≥35 %), Gegenlicht Waffen ≥0,6 Bildbreite.
- Waffen 1:1; Faktor aus 3 unabhängigen Maßen, danach alle Pflichtmaße ±5 %; abweichende Baugruppe als Mod-Teil benennen, nie einzeln skalieren. Anbauteile nur mit Einzelbild. ROT-Lizenz = nur privat, markiert.
- Animation: kein Finger durch die Waffe, Zeigefinger am Abzug; Handgelenk Ruhe/Halten ≤25°, Einhand ≤30°, Zweihand-Schwung ≤50° mit Foto, Rückstoß ≤2 Bilder bis 30°. Eine Spielerfigur: v2.1.
- Merge: PR-Stand nur mit Endfreigabe auf genau diesem Commit; jeder main-Merge wird geprüft. Bekannte P1 ohne Rückschritt dürfen in die nächste Version, wenn in BOARD + UEBERGABE.
- Entscheidungen 7.12.: Ziegel brennt die Schmiede (kein Brennofen ohne Lord); Amboss als Station Bahn 0,75–0,80 m; Werkbänke 2 Felder; Nickel ≠ Stahlregel (m1897 „vernickelt“); Fremdwappen W1867 als ROT zulässig; Sockel ohne Stufe vor Tür >0,35 m = P1; Pkw-Garagentor 3 × 3 Blöcke (Lord 8.12. 07:05, ersetzt „≥2,20 × ≥2,50“); Ziegelbruch auf Fugenraster der Textur.
- Lord 7.12.: Dauerregel Leistung (Liste P), Referenz 7 Days je Optik-Abgabe (Liste A, Ziele R1–R8, Fremdspielbilder nur intern, nie Discord); Blutmond nur Hordenzombies, reguläre ruhen. Übergang: Folgerunden, vor der Regel begonnen → fehlende P/Referenz = P2. Master-Nachträge (Leistung, 10g, 10g Änd. 2, Referenz/R1–R8, POI-Gestaltung) in docs/nachtraege/, Einbau v18 durch Spiel-Thread auf spiel-0.42.

- Lord 8.12.: Grundgerüst zuerst, QS nicht vernachlässigen; Master strenger einhalten (Liste 0a Master-Abgleich, Abweichung nur auf Lords Wunsch, Nachtrag am selben Tag: docs/nachtraege/MASTER_v18_NACHTRAG_8-12.md A–M). Rangfolge Mechanik: Lord > Undead Legacy > 7 Days > übriges Master. Kein roter Test auf main (Sperrklinke statt Abschalten). AliveMax 150 bis LP-9. Hordennacht: übrige Zombies vollständig abgeschaltet.

## Offen (Stand 9.12. 11:35 Berlin)
- Nachtrag S8 (Lord 11:22): Merge nach ENDFREIGABE Ober-QS ohne Push-Ja; jeder main-Merge weiter per merge-tree. main zuletzt geprüft fd2d8543.
- Auflagen Nachtlauf 10.12. 3 Uhr: erstes Öffnen Kiste/Rucksack ≤13,99 ms, keine Gen1-Pause >13,99 ms Stadt, sonst Revert.
- Musterhaus R1i 7aedcdf6 GESPERRT → R1j (Brennraum-Helligkeit, Holzkohle, Fahrbahn-Schleier, Acker-Fläche, Figur, Hof-Draufsicht/Innenbilder; P2 Kaminöffnung 0,94×0,97, Gartenweg Weltmaske). Danach Endfreigabe für Lords Abnahme + Discord.
- S-Straße gs9sol 3cf9d89b GESPERRT → R3b (freie Betonkanten PoiBlocksTest, Tankstellen-Ecke, Wohnhaus-Plattenweg, Fahrbahnflecken).
- PR #73 Wege-Variation 3f2b005e: Code FREI, Bild-QS P1 gerade Ränder.
- #70 bae613b9: Auflage 3 untere Faust, Bild-QS + Code-QS offen.
- Weltrand ls-gen-3.2 (Welt) beauftragt. RaumSpiegelung später eigener PR. Spiegel (Bad) schwarz. Liste-V-Umbau nach Grundgerüst (Board).
- Discord nächste Nummer 394.

## Verlauf ab 9.12. 11:00 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_9-12-0725_bis_1100.md, 05:50–07:25: docs/archiv/QS_PRUEFBERICHT_9-12-0550_bis_0725.md)
- 9.12. 11:02 Berlin: v2.1-Arme R2 (lb6ok1 d8f5acf7, ROT): Bild-QS + Maßstab FREI → Übergabe an Waffen-Designer frei; Endfreigabe erst eingebaut (#70) mit Code-QS, Spielbild, Lizenz ROT.
- 9.12. 11:06 Berlin: Weltrand-Wall P1 (Bau/Welt, Kerbe Jagdhütte, Landzunge): jetzt Abstandsfilter Platzwahl (kein POI mit Wall in Sicht, ≥~150 m, Test); neue Formversion (weicher Rand, Talausgänge, Randsteilheit ≤1,2) nach Grundgerüst. P1 offen bis Formversion.
- 9.12. 11:06 Berlin: Weltrand-Wall: Welt meldet Distanzfilter nicht klein machbar → ls-gen-3.2 auf 3.1 freigegeben (nur Randfunktion; 2.5–3.1 bit-gleich, Randsteilheit ≤1,2/64 m über 20 Seeds, 2 Forward+-Bilder vorher/nachher, QS_CHECK mit V). Endfreigabe nach Bau/Welt, Code-QS, Bild-QS.
- 9.12. 11:06 Berlin: #70 Auflage 1 erledigt (Waffen 5c577cae): hand_glatt auch auf spieler_arme.glb (164 Ecken, ≤4,7 mm), Handlänge 202,9 mm l/r unverändert, Tests Waffen 26/26, Maßstab 9/9. Offen Auflagen 2–4 nach Regie-R2-Clips.
- 9.12. 11:08 Berlin: [Maßstab] spieler_arme.glb hand_glatt (#70 5c577cae) FREI: 140 Punkte ≤5,3 mm nur Handfläche/Fingergrund, Hüllquader unverändert, Handlänge 0,203. (Abweichung Zählung 164/4,7 Waffen vs. 140/5,3 Maßstab: Messmethode, unkritisch, beide innerhalb Auflage.)
- 9.12. 11:09 Berlin: S-Straße R3 (gs9sol 3cf9d89b) eingegangen → Bild-QS + Code-QS. Code-QS prüft 3.0-Ortswert E72750182FC17E92 (Behauptung: kommt aus main) auf reinem main-Worktree; Hash30 Landschaft unverändert.
- 9.12. 11:09 Berlin: Bau/Welt R64c S-Straße R3 FREI (S-Straße, V); P1 Tankstelle Lindendorf Platte Ecke rechts vorn ~0,3 m hohl → Stadtplaner schüttet bis an Ecken an. Weltrand separat (3.2).
- 9.12. 11:10 Berlin: Bild-QS S-Straße R3 GESPERRT: P1 Wohnhaus-Plattenweg im Bild nicht erkennbar; P2 Aufkleber-Flecken Fahrbahn huette_tuer; V Tankstelle Platzhalter (POI-Bauer 2). → R3b beim Stadtplaner.
- 9.12. 11:20 Berlin: PR #73 Wege-Variation (TA grj5i0 3f2b005e) eingegangen: netto nur terrain.gdshader (+24/−6) gegen main geprüft, konfliktfrei; RaumSpiegelung zurückgenommen. Warte auf Code-QS + Bild-QS (TA fragt an); Bild-QS-Schwerpunkt Wege-Regel 09:27 + Liste V.
- 9.12. 11:20 Berlin: PR #73 GESPERRT (Bild-QS): P1 gerade/harte Ränder wv2_wiese_k2, wv2_wald_k2; P2 Kies/Laub/Pfützen nicht sichtbar, Wald zeigt Ödland. An TA.
- 9.12. 11:23 Berlin: Lord 11:22 „2 und 3 bitte“: Merge nach ENDFREIGABE Ober-QS ohne Push-Ja (Nachtrag S8). Merge-Prüfung jedes main-Merges bleibt; Musterhaus weiter erst nach Lords Abnahme.
- 9.12. 11:26 Berlin: Musterhaus R1i (g9tovz 7aedcdf6) eingegangen, konfliktfrei gegen main, Hash30 unverändert → Bild-QS, Bau/Welt, Code-QS, Maßstab.
- 9.12. 11:27 Berlin: Bau/Welt R59i Musterhaus R1i FREI (V erfüllt). P2: Gartenweg schwach lesbar und als Decal statt Weltmaske (Auflage Welteinbau: Weltmaske), Betonleiste unter Zaun, Torpfosten. Warte Bild-QS, Code-QS, Maßstab.
- 9.12. 11:27 Berlin: Musterhaus R1i GESPERRT (Bild-QS 4 P1: Brennraum Median 13 <18, Holzkohle Kunststoff-Zylinder, Fahrbahn 04 Nebelschleier, Acker-Erdfläche vor Zaun; UNGEPRÜFT Zaunecken hinten, S-Stellung, S12 innen). → POI R1j.
- 9.12. 11:27 Berlin: Maßstab R1i GESPERRT (Bildnachweis): P1 keine 1,80-Figur in 01/02/04 (+ Maßstab im Lageplan); Maße per Code ok (Einfahrt 2,9, Gartenweg 1,0, Brennzelle frei). P2 Kaminöffnung licht 0,94×0,97 (Laibung 3 cm innen) – in R1j mit beheben (S5). Maßstab meldet direkt an POI.
- 9.12. 11:28 Berlin: Code-QS S-Straße R3 GESPERRT: P1 PoiBlocksTest rot (227 freie Betonkanten 0,32 m, 19 Gebäude, F6 Tankstelle ohne Regal/Theke). 3.0-Ortswert E72750182FC17E92 bestätigt (kam mit #18-Merge 66370444), kein P1.
- 9.12. 11:28 Berlin: Code-QS PR #73 FREI (Gewichte summieren auf dirt_m, RaumSpiegelung zurück, konfliktfrei); P2 Liste-P-Messwert beim nächsten PC-Lauf, Merge-Nachricht klärt Überschrift 980a3c42. PR #73 bleibt GESPERRT (Bild-QS P1 Ränder).
- 9.12. 11:31 Berlin: #70 bae613b9 (Regie-Arme R1 eingebaut): Auflagen 1,2,4 erledigt, Suite 218/218. Auflage 3 (untere Faust) bleibt Endfreigabe-Bedingung (S6), Waffen nannte P2 → zurückgewiesen. clip_stiel_dreh 60 Axt/Hammer: Regie bestätigt + Bild-QS Schneide. Warte Bild-QS, Code-QS.
- 9.12. 11:32 Berlin: #70 bae613b9 GESPERRT (Bild-QS Axt: P1 untere Hand seitlich aufgerissen, P1 Daumenzacken – R2-Glättung fehlt im Spielnetz). Regel: HK +0,7 nur Ruhe/Halten, Schlag ≤+0,3 (gemessen 0,25/0,22 ok). Regie bestätigt clip_stiel_dreh 60.
- 9.12. 11:35 Berlin: Regie R2b Beidhänder-Ruhe (lb6ok1 73a28e40) Bild-QS FREI (beide Fäuste voll im Bild, HG ≤20,7°). Maßstab-Prüfung Ansicht 42,6° offen; Axt-P1 aus #70 (Riss, Daumenzacken) weiter offen bei Regie/Waffen.
- 9.12. 11:35 Berlin: Maßstab R2b FREI, Auflage P1 vor Einbau: tafel_blick_nach_unten −65° Axt/Hammer-Ruhe. Ober-QS: Übergang Ruhe→Schlag (7,5°) als geblendet belegen.
- 9.12. 11:37 Berlin: PR #73 R2 24a8beb7 (konfliktfrei; Delta Shader + SpielVorschau weg_test-Uniform) → Bild-QS (TA), Code-QS Delta.
- 9.12. 11:37 Berlin: Regie R2b: tafel_blick_nach_unten_r2b geliefert (→ Maßstab bestätigen), Axt-Seitenphasen Clip pur ohne Riss → Riss vermutlich Spiel-IK linke Hand (Waffen prüft, Linke aus ego_7d-Beidhändern nehmen). Übergang Ruhe→Schlag: Spielbeleg vom Waffen-Designer.
- 9.12. 11:37 Berlin: R2b Maßstab-Auflage erfüllt (Blick −65° ok) → R2b Bild+Maßstab FREI. #70 nächste Runde braucht: Einbau-Bild Glättung, Seitenbilder 0,7/0,85 Axt+Hammer ganze untere Hand, Übergang Ruhe→Schlag, R2b-Datei.
- 9.12. 11:38 Berlin: PR #73 R2 GESPERRT (Bild-QS: P1 Pfützen matte Platten, P1 Neurender k2-Bilder fehlt; P2 Kies hell, Laub, Regentropfen-Stäbe VFX).
- 9.12. 11:39 Berlin: Code-QS PR #73 R2 24a8beb7 FREI (weg_test Standard 0, nur Vorschau setzt ihn, keine Mehrkosten). Bleibt gesperrt durch Bild-QS.
- 9.12. 11:39 Berlin: Bild-QS Regie-Seitenbilder untere Hand (Clip pur) FREI: Regie-Stand an beiden Axt-P1 sauber. #70 bleibt gesperrt bis Einbau-Bild (Spiel-IK + geglättetes glb).
- 9.12. 11:46 Berlin: PR #74 ls-gen-3.2 Weltrand (b96db1c0, konfliktfrei, 5 Dateien): Bau/Welt R66 FREI (Randsteilheit 0,92 statt 10,72). Kein Abstandsfilter für 3.1 (Entwicklungsstand), neue Welten 3.2 Standard. → Code-QS, Bild-QS.
- 9.12. 11:47 Berlin: PR #74 GESPERRT (Bild-QS P1 Landzunge Zahnmuster Steilküste). Altfehler P1 grauer Hangfleck (Welt/TA, eigener Punkt). P2 Wasserlinie, Gegenküste.
- 9.12. 11:53 Berlin: Weltrand-Strahlung (Spiel, claude/weltrand-strahlung aff0598d, 3 Dateien +74, konfliktfrei): Nachtrag S9 eingetragen (Quelle Lord 10:15Z „Klingt gut“ auf Welt-Plan). Warte Code-QS + Leistungsprüfer. QS_CHECK ohne eigenen Abschnitt V → nachreichen.
- 9.12. 11:53 Berlin: Weltrand-Strahlung neuer Kopf ca1448b0 (nur QS_CHECK V ergänzt), Leistungsprüfer Liste P FREI. Warte Code-QS.
- 9.12. 11:55 Berlin: Fassaden-Helfer Musterhaus außen A1 (om6r0o 9c3f4976, auf g9tovz, 3 Dateien): Acker-Fläche R1i-P1, Torpfosten, S-Vielfalt außen; Haustechnik nur Anker. Bau/Welt + Bild-QS (vom Helfer), Code-QS von mir angefragt.
- 9.12. 11:56 Berlin: Bau/Welt R67 Musterhaus außen A1 FREI (P2 Betonleiste, Liste P Bewuchs, Drahtbild, Trittplatten Hang, Haustechnik, Zaunarten A/B ähnlich). Warte Bild-QS, Code-QS.
- 9.12. 11:56 Berlin: Musterhaus außen A1 GESPERRT (Bild-QS 4 P1: Zaunsockel weiß/übersteht, blauer Platzhalter-Zylinder, weiße Striche Fahrspur, nackte Erde Vorgarten/Acker; UNGEPRÜFT Draufsicht + Liste A).
- 9.12. 11:58 Berlin: #70 b4ee31c2: Riss behoben (Stiel verlängert Axt 0,85/Hammer 0,95 → Maßstab), Überblendung 0,12 s (vorher Sprung 212–228 mm), Ruhe R2b getauscht, Suite 219/219. Offen P1 Regie: Daumenzacken R4b, Handfläche Ausholen +0,64 >0,3. An Bild-QS, Maßstab, Code-QS.
- 9.12. 11:58 Berlin: Code-QS Musterhaus R1i GESPERRT: P1 Formbausatz-Test, R-H1 Grundwert, LIZENZEN 9 glb, Beifang 2 .uid (von Ober-QS auf P1 gehoben); P2 GD.Load synchron (Auflage Welteinbau), haengeleuchte 21,6k Dreiecke. Konflikt g9tovz×gs9sol WorldGen.cs: Zweiter Merge fährt Tests neu.
- 9.12. 11:58 Berlin: Maßstab #70 b4ee31c2 Stiele FREI (Axt 0,88, Hammer 0,97 m; P2 Endmodelle Hammer ≤1,0 m, Griffpunkt ~0,40 m).
- 9.12. 11:58 Berlin: Fassaden-Helfer A2 in Arbeit (532e49ff, ~45 min). Blauer Zylinder = Ersatzkörper „Flasche“ ohne #63 → Auflage: #63 im Stand oder vorher auf main, Render-Stand im QS_CHECK.
- 9.12. 11:58 Berlin: #70 b4ee31c2 GESPERRT (Bild-QS: P1 obere Hand öffnet in Überblendung 0,133–0,233 s, Waffe verlässt Hand; P1 untere Hand im Einbau offen bei 0,5/0,7/0,85). Ruhe FREI, Schwung ok.
- 9.12. 11:59 Berlin: S-Straße R3b Zwischenstand d3476e1d: freie Kanten 227→70 (2 Tankstellen, Fahrbahnkante 0,20–0,24 m offen), F6 weg, Tests grün. Wohnhaus-Plattenweg hängt an TA-Belag über Welt PR #75 (Straßenart-Karte) – bleibt P1 bis dahin.
- 9.12. 11:59 Berlin: Code-QS #70 b4ee31c2 FREI. Lizenz-Auflage (Ober-QS): ROT-Zeile richtig einsortieren, Schlusssatz LIZENZEN.md „Kein Inhalt aus 7DtD“ um ROT-Ausnahme berichtigen (Fehler auf main).
- 9.12. 11:59 Berlin: Regie-Frage Handfläche Ausholen (7DtD-Original HK 0,6–0,98): Entscheidung Weg A – Ausnahme für 7DtD-Clips (Lord 1:1 hat Vorrang vor meiner +0,3-Regel), Liste D „D-Ausholen 7DtD“ + S6-Ergänzung. Gespreizte Finger/Waffe verlässt Hand bleibt P1.
- 9.12. 12:00 Berlin: Vollgas Ende (Lord) → wieder sparsam, QS vollständig.
- 9.12. 12:06 Berlin: Code-QS #74 + Strahlung FREI. Entscheidung: Standard bleibt ls-gen-3.0 bis 3.1-Freigabe (Wall in 3.0 = bekannter P1 BOARD). Strahlung P1: Test über Spielweg, Schub per Bewegung mit Kollision (von P2 gehoben), kein Schub im Tod. #74 P2: RimSteep-Grenze 0,92, Ladezeit Fernkulisse. Konflikt #74×#75 TestRunner.
- 9.12. 12:07 Berlin: PR #75 Straßenart-Karte 42662124 Code-QS FREI; Ober-QS P1 Beifang 17 .uid, Liste P Speicher nachtragen. Merge-Reihenfolge #75 vor #74.
- 9.12. 12:11 Berlin: Strahlung ec7e5fdb: Schub MoveAndCollide, kein Schub im Tod, Spielweg-Test + Rauchtestschritt (Wand hält 0,47 m). Warte Code-QS-Delta.
- 9.12. 12:12 Berlin: PR #73 R3 e0e3d387 (Pfützen, Kantenbeleg, Kies/Laub, NEU Asphaltstruktur alle Straßen) → Bild-QS, Code-QS Delta.
- 9.12. 12:12 Berlin: Code-QS Fassade 532e49ff FREI; Ober-QS P1 Außendeko Quader-Kollision (Lord-Regel Formkollision) → Zylinder/Teile.
- 9.12. 12:12 Berlin: Code-QS #73 R3 GESPERRT bis Liste-P-Messwert (Straßenpixel +8 Rauschen, Gelände +1) → Leistungsprüfer PC vorher/nachher angefragt. P2 Vorschau-Argument strasse.
- 9.12. 12:13 Berlin: Bild-QS #73 R3: Wege FREI, Asphalt GESPERRT (Rissmuster, Aufkleber-Flicken, Streifen; Liste A + Fernsicht ungeprüft). Vorschlag an TA: Asphalt in eigenen PR.
- 9.12. 12:13 Berlin: ENDFREIGABE PR #75 Straßenart-Karte 58f9bfa9 (Code-QS FREI 42662124, Delta nur 19 .uid entfernt, 3 Dateien +32, konfliktfrei, P 2,36 MB). Merge per S8 durch Spiel-Thread, #75 vor #74. #74 neu 7b8086c9 (Landzunge, Inneres = 3.1), RimSteep-Grenze 0,95 ok.
- 9.12. 12:14 Berlin: main ac0133af = merge-tree(fd2d8543, #75 58f9bfa9) TREE_OK. ENDFREIGABE Weltrand-Strahlung ec7e5fdb (Code-QS + P frei, S9 ergänzt: gilt in allen Weltversionen). #74 7b8086c9 GESPERRT (Bild-QS: Wasserstreifen, See bei Hütte, Felsband; Bau/Welt: Inneres ≠ 3.1 belegen). Altfehler P1 Felswand Straßeneinschnitt (Welt).
- 9.12. 12:15 Berlin: #70 b9f0d093: Physik-Interpolation am WeaponRig aus (Ursache Hand/Stiel-Versatz), Normalen aus Regie-Netz, LIZENZEN berichtigt → Bild-QS + Code-QS. Offen Regie: Daumen R4b.
- 9.12. 12:15 Berlin: main d71955a0 = merge-tree(ac0133af, Strahlung ec7e5fdb) TREE_OK.
- 9.12. 12:15 Berlin: Bild-QS #70 b9f0d093 FREI (beide P1 behoben). Offen: Daumen R4b (Regie, P1 für Endfreigabe), Code-QS-Delta.
- 9.12. 12:16 Berlin: #73 fa792fde: Asphalt ausgelagert (eigener PR später mit _roadKind), #73 nur Wege/Pfützen (Bild-QS R3 FREI). Code-QS: Straßenzweig = main? Liste P Messwert weiter beim Leistungsprüfer eingeplant.
- 9.12. 12:17 Berlin: PR #76 Dachrinnen/Fallrohre (Block-Designer bbf821b2, 195/195): eigene Formenbilder + S-Anschluss + QS_CHECK angefordert; Code-QS angefragt durch Lieferant.
- 9.12. 12:17 Berlin: #70 31a35cd2: Daumen R4b über runden Stiel Ø 32 mm → Bild-QS, Maßstab, Code-QS (Delta ab b4ee31c2).
- 9.12. 12:17 Berlin: Musterhaus g9tovz 33bc6615: Code-P1 R1i behoben (Formbausatz-Test über PlayerMats – Lord-Ja 11:15Z auf POI-Karte; Generator-Stoffe aus Inventory; LIZENZEN 9 glb Fab Standard; vfx .uid raus). Code-QS-Nachprüfung mit R1j.
- 9.12. 12:18 Berlin: Code-QS #74 91f97633 FREI (FlattenRim nach Erosion/Seen/Flüssen, nur Randzone, 23/23). Standard 3.0 bleibt (meine Entscheidung). Offen #74: Bild-QS/Bau/Welt-P1 von 7b8086c9 (Wasserstreifen, See Hütte, Felsband, Inneres-Nachweis) auf neuem Kopf, TestRunner-Konflikt mit main (#75).
- 9.12. 12:18 Berlin: #70 31a35cd2 GESPERRT (Bild-QS P1 Hautkeil Daumenansatz Ego 0,7; Ruhe rund ungeprüft). Maßstab Stiele FREI.
- 9.12. 12:19 Berlin: ENDFREIGABE PR #73 Wege-Variation fa792fde (Bild-QS R3 Wege FREI, Code-QS FREI, Straßenzweig = main; Auflage P-Messwert nächster PC-Lauf, >0,05 ms → Nachbesserung). Discord 394–399 (wege73) wird gesendet. Nächste Nummer 400.
- 9.12. 12:19 Berlin: Discord #73 394–399 gesendet (1 Nachricht).
- 9.12. 12:19 Berlin: main 0a296260 = merge-tree(d71955a0, #73 fa792fde) TREE_OK.
- 9.12. 12:19 Berlin: Code-QS #70 31a35cd2 FREI (Physik-Interpolation im Spiel ohne Wirkung, Normalen, LIZENZEN berichtigt). #70 wartet nur noch auf Bild-QS-P1 Hautkeil Ego 0,7 + Ruhe rund.
- 9.12. 12:20 Berlin: Bild-QS #70 Ruhe rund FREI. #70 einziger offener P1: Daumenkeil Ego 0,7 s (im Regie-Clip, Regie baut nach, dann nur Clip-Tausch).
- 9.12. 12:27 Berlin: Code-QS PR #76 bbf821b2 FREI (Katalogende 2336→2357, 20/20). Endfreigabe wartet auf Formenbilder (Bild-QS/Bau/Welt/Maßstab). Altfehler P1 main: Bewehrung ru_w_b_1/ru_w_d_7 außerhalb Form, RebarTest nur Stichprobe → Spiel-Thread (alle Ruinenformen testen).
