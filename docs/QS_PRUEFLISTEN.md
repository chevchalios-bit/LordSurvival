# QS-Prüflisten (Selbstprüfung vor Abgabe)

Stand: 6.12.2026, 18:05 Uhr, ergänzt 18:08 (Bild-QS), 18:40 (H Audio), 19:15 (Abschnitt 0 QS-Aufbau), 21:10 (M Maßstab), 7.12. 05:56 (P Leistung), 07:34 (A Referenz 7 Days). Gilt für alle Rollen.

**Regel:**
- Jede Abgabe enthält diese Liste, abgehakt als `[x]` oder mit Begründung als `[–]`.
- Die Liste liegt als `QS_CHECK.md` neben den Bildern.
- Fehlt die Liste oder ist sie unvollständig, geht die Abgabe ohne Prüfung zurück.
- P1 heißt: gesperrt. P2 heißt: nachliefern.

Alle Zeilenangaben beziehen sich auf Master v18.

## 0. QS-Aufbau und Spielregeln (Lord 6.12. 19:13: mehr QS plus Ober-QS)

**Rollen**
| QS | Thread | Prüft im Detail |
|---|---|---|
| Ober-QS | „Einhaltung des Masterdokuments überwachen“ | Einheitlichkeit aller QS, Master v18, Lizenzen, Audio (H). **Einzige Endfreigabe** an Lord und main. |
| Bild-QS | „Bilder und Animationen streng prüfen“ | A Vorschau, B Modell-Optik, D Animation und Griffe, F VFX, Waffen (Visierlinie, Ego-Texturschärfe) |
| Bau-/Welt-QS | „Bauen und Welt streng prüfen“ | C Blöcke und Zerstörung, E Welt, POIs, Möbel und Stationen (Form, Kollision nach Form, 04d) |
| Code-QS | „Code und Spielablauf streng prüfen“ | G Code, PRs, Tests, Spielstände, Leistung (10d/10e, 143 FPS), Beta-Befunde |
| Maßstab-Wächter | „Maßstab“ (Lord 6.12. 20:56) | M Maßstab nach v18 04f und docs/MASSSTAB.md |
| Leistungsprüfer | „Bildrate am Referenz-PC messen und sichern“ (7.12.) | P Leistung, Budget je System (docs/LEISTUNG.md), Messläufe am Referenz-PC |

**Ablauf**
1. Der Lieferant gibt mit QS_CHECK.md ab. Ohne die Datei geht die Abgabe ungeprüft zurück, das gilt für jede QS gleich.
2. Die Fach-QS prüft ihren Bereich und schickt den Befund an den Lieferanten **und** an die Ober-QS.
3. Berührt eine Abgabe mehrere Bereiche, etwa Kamin = Bau plus Bild, prüft jede zuständige QS ihren Teil. **Die strengere Sicht gilt.**
4. Bei Widerspruch zwischen Fach-QS entscheidet die Ober-QS, und die Entscheidung wird hier als Regel nachgetragen.
5. „FREI“ von einer Fach-QS heißt nur „Fachprüfung bestanden“. An Lord oder main geht etwas erst mit „ENDFREIGABE Ober-QS“.
6. Lord bekommt Befunde und Freigaben nur von der Ober-QS, kurz und ohne Fachsprache.

**Einheitliche Befundform** (für jede QS, eine Zeile je Punkt)
`[QS-Bereich] <Gegenstand> (<Commit/Ordner>): FREI | GESPERRT | UNGEPRÜFT (QS_CHECK fehlt)`
`P0/P1/P2 <Befund> – <Bild/Datei, Stelle> – <Messwert> – <Soll laut Liste/Master-Zeile>`
- P0: kaputt oder gefährlich (Absturz, Datenverlust, Lizenzbruch). P1: gesperrt. P2: nachliefern, sperrt nicht.
- Jeder Befund nennt die Prüflistenzeile oder Master-Zeile. Geschmacksurteile ohne Maßstab gibt es nicht.
- Messwerte immer gleich erheben: Helligkeit als Mittel-RGB im Ausschnitt, Farbe R/G und B/G, Lautheit ebur128.

**Gemeinsame Maßstäbe (verbindlich für alle QS)**
- Schattenseite ≥ 35 % der Lichtseite, gemessen als Mittel-RGB im Ausschnitt. Seit TA-Licht v2 (6479f17, 19:51) gilt das wieder ohne Ausnahme. Wer 6479f17 nicht hat, rendert neu. Dunkler Naturboden (Lichtseite Median < 60, z. B. Buchenlaub, Ober-QS 7.12. 00:03): Dort darf die Fläche selbst ≥ 30 % haben, wenn eine neutrale Graufläche (18 %-Graukarte oder heller Stein) im selben Licht ≥ 35 % zeigt. Beide Werte gehören in den QS_CHECK. Ohne Graukarten-Wert gilt weiter ≥ 35 % auf der Fläche.
- Neutralgrau ±8 % (R/G, B/G). Farben nach docs/OPTIK_BUDGET.md.
  - Ober-QS-Regel 21:36: Metallflächen, die zum Himmel zeigen, dürfen bis B/G 1,20 haben, weil sie den Himmel spiegeln. Seiten, Unterseiten und alle Nichtmetalle bleiben bei ±8 %.
  - Ober-QS 23:16: Die Farbmessung gilt in den Standardansichten (seite, vorn, nah, ich). Im Gegenlicht sind Schattenseiten vom Himmel beleuchtet, und unter 50 sRGB kippt das Verhältnis leicht. Deshalb gilt dort B/G bis 1,35 nur als P2.
- Ego-Waffe ≤ 100k Dreiecke (montierte Teile). Weltwaffe LOD1 50 %, LOD2 15 %. Reduzieren nur als letztes Mittel.
- Platzhalter dürfen rein, wenn sie im Board und im Katalog „Platzhalter“ heißen. Ihr Material darf trotzdem nicht wie Plastik oder ohne Struktur aussehen.
- Rote Lizenzteile nur privat und in LIZENZ_ROT.txt. Fehlt Herkunft, ist die Abgabe gesperrt.

## 0a. Master-Abgleich (Lord 8.12. 09:33) – Pflicht für jede Abgabe
- [ ] QS_CHECK hat den Abschnitt „Master-Abgleich“: je Änderung die Master-Stelle (Kapitel, z. B. 04d) oder der Nachtrag (docs/nachtraege/…), und „entspricht“ oder „Abweichung auf Lords Wunsch vom …“.
- [ ] (Nachtrag K) Mechanik-Abgaben nennen die Undead-Legacy-Entsprechung (Datei/Eintrag) oder „kein UL-Vorbild“; Abweichung von UL ohne Lords Wunsch = P1.
- [ ] (Nachtrag L) Neue Spielregel-Werte sind Daten mit Standard aus dem Vorbild und als Option einstellbar, wo das Vorbild es erlaubt; fest im Code = P2, fehlende Option für Hordenzombies je Spieler = P1.
- Fehlt der Abschnitt: UNGEPRÜFT zurück. Abweichung ohne Lords Wunsch: P1. Lords neuer Wunsch ohne Nachtrag: P1 an Ober-QS (Nachtrag am selben Tag).

## A. Jede Vorschau (Lord 17:57)

- [ ] **DURCHSICHT/LÖCHER (Lord 6.12. 19:33, Pflicht bei JEDEM Modell und Bild):** Bild gezielt absuchen, ob dort Himmel, Boden oder Hintergrund durchscheint, wo Körper, Kleidung, Wand oder Teil sein müsste. Besonders prüfen: Ärmel- und Hosenöffnungen, Stümpfe, Schnittkanten, Kragen, Fugen, Blockränder, Fenster und Türen. Pflichtbilder: Gegenlicht, Rückseite und schräg von unten in die Öffnungen. Die TA-Vorschau-Szene (6479f17, docs/VORSCHAU.md) rendert dafür „gegenlicht“ und „seite“ automatisch. Fehlen diese Bilder, ist das P1, jede Durchsicht ebenfalls P1. **Ausnahme (Ober-QS 21:36):** Gewollte Öffnungen, die das echte Vorbild genauso hat (Kühllöcher, Gitter, Lochbleche, Fenster), sind keine Durchsicht. Dafür müssen die Ränder sichtbare Wandstärke haben und von beiden Seiten geschlossen sein, dahinterliegende Teile müssen vorhanden sein, und ein Foto des Vorbilds muss beiliegen.
- [ ] **Kein Bild an Lord vor der Endfreigabe der Ober-QS.** Auch keine „Zwischenstände“ und keine „zur Info“-Bilder. Lord bekommt Bilder nur über die Ober-QS.
- [ ] Entstanden im **Spiel** (Godot) mit Spiel-Shadern, Spiel-Licht und Spielkamera bzw. der Vorschau-Szene des TA. Kein Blender-, Studio- oder Fremd-Render, keine reine Farbtextur.
- [ ] 1600×900 oder größer.
- [ ] Gesamtbild **und** Nahaufnahmen der kritischen Stellen.
- [ ] Bildfüllend, nichts angeschnitten, hell genug.
- [ ] Es gibt ein Referenzfoto, verlinkt (echte Vorlage), und wir haben es daneben verglichen.
- [ ] **Referenz 7 Days to Die (Lord 7.12. 08:32 Berlin, Pflicht bei jeder Optik-Abgabe):** QS_CHECK nennt die Referenz (Pfad zu Lords Referenzbildern referenz/optik_7days/ mit Ziel R1–R8 aus der LIESMICH, bzw. konzeptgrafiken/referenz_lord, oder selbst gesuchte 7-Days-Bilder/Videos mit Quelle). Ist unklar, wie etwas aussehen soll, sucht der Lieferant selbst nach 7-Days-Referenzen. Ziel: „in diese Richtung, nur noch realistischer“. Nur Vergleich, nichts übernehmen (keine 7-Days-Texturen, Modelle oder Gebäudeformen). Fremde Spielbilder bleiben projektintern: nie an Discord, nie in Abgabebilder oder Dokumente einbetten, nur Pfad nennen (P1, wenn doch). Fehlt die Referenz: UNGEPRÜFT zurück (gilt für neue Abgaben ab 7.12. 07:34; Folgerunden, die vorher begonnen haben, liefern sie als P2 nach).
- [ ] Nichts ist zu dunkel: Schattenseiten nicht schwarz, Himmelslicht vorhanden.
- [ ] Schattenseite hat mindestens etwa 35 % der Helligkeit der Lichtseite (gemessen).
- [ ] Gleiche Teile zeigen in allen Ansichten dieselbe Farbe und dasselbe Material.
- [ ] Beschriftungen und Marker sind lesbar und nicht gestapelt.
- [ ] Keine Fremdlogos und keine Herstellernamen, oder sie sind in LIZENZ_ROT.txt eingetragen.
- [ ] Keine englischen Texte im Bild (Schilder werden deutsch und eigen).
- [ ] Optik aus einem Guss: Farben nach docs/OPTIK_BUDGET.md, kein Neon, Türkis oder Glühen ohne Grund.

- [ ] (Lord 8.12. 09:51) Optik-Zielbild referenz/optik_ziel/zielbild_01_dorf_abend.jpg mit Zielen Z1–Z8 (LIESMICH daneben) ergänzt R1–R8: QS_CHECK jeder Optik-Abgabe nennt die betroffenen Z-/R-Ziele und den Abgleich. Nur Stimmung/Richtung, keine Maße (MASSSTAB gilt), projektintern (nur Pfad nennen, nie einbetten, nie Discord). Pflicht für Optik-Abgaben ab Ende Grundgerüst.
- [ ] (Ober-QS 9.12. 02:45, Vorschlag Bild-QS+TA) Öffnungen, Brennräume, tiefe Hohlräume statt 30-%-Schattenregel: Median Tageslicht 18–30 (Standardkamera), höchstens +5 über umgebendem Rahmen im Frontalbild (Schrägbilder Toleranz +1, Ober-QS 9.12. 05:50), Ruß neutral R/B ≤1,5, Albedo linear ≥0,06 (im QS_CHECK), Struktur bei 2× Belichtung erkennbar, 5-%-Wert ≥8 (kein Schwarzloch), keine Emission, kein Zusatzlicht außer HohlraumFuelllicht (Ober-QS 9.12. 05:10: schattenlos, specular 0, Energie an Spiel-Ambient gekoppelt, Reichweite ≤ Öffnungstiefe, Abschaltdistanz ≤15 m, höchstens 16 gleichzeitig aktiv, in jeder Qualitätsstufe abschaltbar), kein zusätzlicher Draw Call; Nacht- und Dämmerungsbild Pflicht; vor erstem Einsatz Liste-P-Beleg Stadtszene mit vielen Öffnungen (Leistungsprüfer). Verstoß = P1. Beleuchtete Flächen: 30-/35-%-Regel bleibt.

## B. Modelle und Assets

- [ ] Netz geschlossen: keine fehlenden Innenflächen unter abgerissener Kleidung oder an Stümpfen, keine einseitigen Flächen, durch die man von hinten hindurchsieht (Backface-Test: Bild mit Rückseiten-Culling an).
- [ ] Herkunft, Urheber und Lizenz stehen in LIZENZEN.md bzw. info.json. Rote Teile stehen in LIZENZ_ROT.txt.
- [ ] Dreiecke je LOD in dreiecke.txt. Budget nach OPTIK_BUDGET.md: Ego-Waffen höchstens 100k für montierte Teile, Zombie LOD0 höchstens 15k, LOD1 höchstens 4k. Reduzieren nur ohne Qualitätsverlust (Lord).
- [ ] Keine Restdreiecke, keine Löcher, keine durchstechende Haut oder Kleidung, keine Hilfsflächen.
- [ ] Keine Hilfs- oder Leuchtflächen, keine Emission ohne Grund.
- [ ] Keine Platzhalternetze (UE-Mannequin, Manny, PSX).
- [ ] Teile sitzen richtig: nichts schwebt, nichts steckt ineinander. Anbauteile einzeln montiert zeigen.
- [ ] Marker (Hand, Abzug, Mündung …) sitzen am richtigen Bauteil, keine Reste wie Ref_*.
- [ ] Ruhelage stimmt: Waffe nicht in einem Animationsbild, Magazin eingesetzt, Hahn sichtbar.

## C. Texturen, Blöcke und Zerstörung (04d, Z.395–397, Z.459)

- [ ] Nahtlos über mehrere Blöcke: Fugen und Bretter laufen an den Kanten durch. Wand 4×3 nah, fern und schräg zeigen.
- [ ] Kein Kachel- oder Spiegelmuster und keine wiederholten Flecken je Block.
- [ ] Kein Moiré in der Ferne, und das Material bleibt in der Ferne erkennbar (Ziegel bleibt Ziegel).
- [ ] Die Ferne zeigt keinen Streifen- oder Bürsteneffekt (Anisotropie).
- [ ] Innenraum-Bild aus dem Spiel (Bunker/Haus, Tageslicht): kein Blaustich (Boden/Wand neutral, R≈G≈B ±8 %), keine gestreckten Texturen an Wänden/Säulen (Lords PC-Fund 0.40).
- [ ] Das Kraterinnere hat Materialstruktur (Steine und Fugen, Fasern, Bewehrung), keine glatte Knetmasse.
- [ ] Zerstörungsstufen 0–4 je Material: Bruch passend zum Material. Holz splittert entlang der Bretter, Ziegel brechen je Stein, Blech beult und reißt, Beton bricht eben aus, Stahlbeton zeigt Bewehrung.
- [ ] Bruchkanten nicht weich wie Wachs, keine hängenden Laschen, keine schwebenden Brocken, Netz geschlossen (Test).

- [ ] (Bau/Welt, 19:20) Blockformen mit Zähltabelle gegen das Vorbild: Formen × Materialien, Stand gegen Ziel „mindestens 7DtD“.
- [ ] (Bau/Welt) Offene Kanten = 0 über alle Formen, alle 48 Lagen und die Zerstörungsstufen 0–4 (Test plus Bild).
- [ ] (Bau/Welt) Kollision nach Form mit Test: Abweichung ≤ 2 cm, dazu ein Debug-Bild mit eingeblendeter Kollision. Konvexe Hülle bei Tischen und Möbeln mit Hohlraum = P1.
- [ ] (Bau/Welt, Lord 8.12. 07:05) Formenkatalog deckt alle Vorbild-Öffnungen als ganze Blöcke ab (Tür, Doppeltür, Fenster, Luke, Garagen- und Rolltor, Maße Liste M); POIs setzen Öffnungen nur aus diesen Formen.
- [ ] (Bau/Welt) POIs: 3 Zustände (intakt-verlassen, zerstört, völlig zerstört) je innen und außen, Statik hält, nur herstellbare Blöcke.

- C-Deko (8.12., Bau/Welt + Ober-QS, Deko-/Müll-Sets): (a) Teile < 30 cm ohne physische Kollision; Beute/aufhebbar → eigene Interaktionsform. (b) Größere Teile Kollision ≤ 2 cm am 95-%-Wert, ≤ 5 cm überall; Anbauteile < 3 cm Stärke ohne; Steh-/Abstellflächen (Tischplatte, Kistendeckel) ≤ 1 cm. (c) Hohlraum nur schließen, wenn nicht nutzbar (Eimer, Tonne); Begehbares/Unterkriechbares/Ablagen bleiben offen, konvexe Hülle darüber = P1. Nachweis je Abgabe: Debugbild, Messtabelle aller Teile (Durchfaller namentlich), Liste P mit Hüllen je Teil und ms für 200 Stück. Lord-Regel „Kollision nach Form“ (Blöcke/Möbel/Stationen) bleibt unberührt.

## D. Animationen und Figuren (Lord 15:25, 15:33)

- [ ] Je Clip Bilder aus mehreren Phasen (Anfang, Mitte, Ende) plus Seitenansicht.
- [ ] Dieselbe Phase zeigt aus allen Ansichten dieselbe Haltung.
- [ ] Messwerte liegen bei: Fingerlücke unter 0,5 cm, Fingerspitze zum Abzug unter 0,5 cm, Handgelenkwinkel in Grad.
- [ ] Finger umschließen den Griff dicht, Spitzen hinter der Stielachse, kein Schweben, nichts durchdringt.
- [ ] Daumen über Zeige- und Mittelfinger, Handgelenk in Linie mit dem Unterarm, keine Knicke über 30°.
  - Ober-QS-Regel 21:31: Ruhe und Halten ≤25°. Nur im Schwung von Zweihand-Nahkampfwaffen sind bis 50° erlaubt, und nur mit Fotobeleg der Phase. Einhandwaffen ≤30°. Eine Waffe, die im Schwung die Hand verlässt, ist immer P1. Rückstoß bei Schusswaffen (Ober-QS 7.12. 02:04): höchstens 2 Bilder bis ≤30° erlaubt, danach zurück auf ≤25°.
- [ ] **Schusswaffen:** Zeigefinger immer am Abzug, beim Sichern gestreckt am Rahmen.
- [ ] Gelenke natürlich, keine T- oder A-Pose, Füße flach am Boden (auch beim Kriechen: Hände und Knie am Boden).
- [ ] Größe im Verhältnis zur Ich-Kamera stimmt (echte Spielkamera).
- [ ] Haut nach Palette, Hände mit Detail, kein Plastikglanz.

- [ ] (Ober-QS 9.12. 06:40, nur Grundgerüst/Nachtrag Q) Handfläche beim Ausholen bis +0,3 hinnehmbar, wenn Faust geschlossen und nichts sichtbar vom Griff absteht; in Ruhe Liste D streng; Finale: Liste D in jeder Phase.
- [ ] **D-Zielbild (Ober-QS 9.12. 08:55, Lord 9.12. „Griff/Handposition geht gar nicht“, Zielbilder referenz/griffe_ziel_lord_8-12/ + nahkampf_griff_lord_8-12/; Rangfolge Lord vor Prüfregel):** Nahkampf in Ruhe/Halten wie Lords Zielbild: Greifhand voll im Bild (mittig rechts, etwa 35–45 % über dem unteren Rand), Unterarm von rechts unten, Stiel diagonal, Fingerkuppen sichtbar am Stiel. Handfläche zur Kamera (HK) bis +0,7 erlaubt, wenn die Faust geschlossen ist: keine Lücke >2 mm, kein abstehender Finger, nichts durchdringt den Stiel, keine gestreckten Hautdreiecke, Daumen über dem Zeigefinger. Handgelenk Ruhe ≤25° bleibt. Pflicht: Tafel Ruhe neben dem Zielbild; Hand nur am Bildrand = P1. Gilt ab sofort, ersetzt für Nahkampf-Ruhe die Regel HK < 0. Lord 9.12. 08:53Z: mehr Hände/Arme im Bild als in 7 Days (wie Pistole KI-Zielbilder), auch beim Ausholen; Axt/Vorschlaghammer beidhändig; Griffe/Bahnen 7DtD 1:1.
- [ ] **D-7DtD-1:1 (Lord 10.12. 15:01, Nachtrag S19, Rangfolge Lord vor Prüfregel):** Nahkampf-Clips 7DtD 1:1 (Fingerkurven, Waffe am Handknochen mit Prefab-Versatz, 7DtD-Kamerapunkt/FOV, keine IK/Drehung/Bahnrechnung). Handgelenk-Grenzen 25/30/45° gelten hierfür NICHT. Prüfung: Tafel Ich-Sicht Spiel neben 7DtD-Original gleicher Kamera + Lords Zielbilder referenz/griffe_ziel_lord_10-12/; sichtbare Abweichung (Daumen über Zeige-/Mittelfinger, Fingerschluss, Handform/-größe, Lage im Bild) = P1; offene Faust/Waffe neben Hand/Durchdringung = P1; PC-Release-Bild Pflicht; LIZENZEN-Zeile ROT Pflicht.
- [ ] **D-Ausholen 7DtD (Ober-QS 9.12. 12:00, folgt Lord 09:53 „Griffe/Bahnen 7DtD 1:1“, Rangfolge Lord vor Prüfregel):** Beim Ausholen über Schulter/Kopf ist die Innenseite der Faust zur Kamera erlaubt (HK bis 1,0), wenn sie aus dem 7DtD-Originalclip stammt (Messung Clip pur im QS_CHECK) und die Faust geschlossen ist: keine Lücke >2 mm, kein abstehender/gespreizter Finger, nichts durchdringt den Stiel, keine Hautdreiecke/Risse, Waffe bleibt in der Hand. Ersetzt für 7DtD-Nahkampfclips die Grenze +0,3 und „Finale <0“. Offene Hand, Finger gespreizt oder Waffe neben der Hand bleibt P1.


## V. Bauweise wie Vorbild (Lord 9.12. 09:18/09:19 Berlin, Pflicht jeder Abgabe, P1)
Lord: Straßen „keine extra 3D-Version, sondern aus dem Gelände mit Textur generiert, so wie es 7 Days macht“; „Sowas muss jemand von euch sehen, kontrollieren und gegebenenfalls anpassen, ganz nach dem Masterdokument und dem 7-Days-Vorbild“.
- [ ] Jede Abgabe nennt im QS_CHECK unter „V“, wie 7 Days das technisch baut (Gelände/Splat, Blöcke, Prefab aus Blöcken, Modell, Effekt) und wie wir es bauen. Abweichung ohne Lord-Wunsch = P1; Lord-Wunsch mit Datum nennen.
- [ ] Nicht nur die Optik: Aufbau, Kollision, Zerstörbarkeit, Abbaubarkeit wie im Vorbild (z. B. Straße = Geländetextur, Gebäude/Brücken/Händler = Prefab aus Blöcken, Wasser wie Vorbild).
- [ ] Vorschau-/Prüfbilder zeigen den echten Spielaufbau (echtes Gelände mit Straßenmaske). Platzhalter, die es im Spiel nicht gibt (z. B. Kasten-Fahrbahn), sind im Prüfbild verboten = P1.
- [ ] Fach-QS prüft V in jeder Runde; Ober-QS prüft V vor jeder Endfreigabe.

## E. Welt (01e, Z.203–231)

- [ ] Prüfung über 20 Seeds plus Weltbericht, alle stimmig.
- [ ] Gebirge mit Graten, Karen und verzweigten Tälern. Keine Kegel oder Pyramiden und keine radialen Rippen.
- [ ] Einzelberge haben keinen Vulkankrater und keinen dunklen Gipfelpunkt, außer es ist ausdrücklich gewollt.
- [ ] Quellen im Gelände, keine Bäche vom Kartenrand. Flüsse ohne Stufen, mit Böschung.
- [ ] Biomkarte stimmt mit dem Spielbild überein (Farbe, Dichte). Buchenwald dicht und grün mit Laubboden.
- [ ] Luftbild mit voller Sichtweite: nichts steht auf grauem Nichts.
- [ ] Gras und Pflanzen ohne sichtbares Raster.

- [ ] (Bau/Welt, 19:55) Gipfel nicht als glatte Kuppe: Ringstreuung der Höhe um den Gipfel ≥ 30 m (P2-Richtwert). Keine senkrechten Messerwände und keine Sägezahnstufen in Tälern. Rasterrinnen höchstens 2 %.

## F. VFX, Blut und Gore

- [ ] Blut sitzt örtlich, läuft nach unten, trocknet an (dunkler, matt), ist nicht rosa und nicht lackartig.
- [ ] Stumpf mit konzentrischen Schichten (Haut, Fett, Muskel, Knochen), mit Tiefe, Rand ohne Zacken.
- [ ] Spritzer gerichtet mit Satellitentropfen, keine Stempel und keine Umrisslinien.
- [ ] Platzhalter sind standardmäßig aus.

## G. Code und Version (Bau, TA, UI)

- [ ] Kapitel und Zeile aus Master v18 im Commit genannt.
- [ ] Tests grün, neuer Test für die neue Funktion.
- [ ] Optimierung nur mit Beleg (10e, Z.727). Unbelegte Optimierungen standardmäßig aus. Seit 7.12.: jede Abgabe sucht aktiv nach qualitätsneutralen Optimierungen und belegt sie (Liste P).
- [ ] Board-Eintrag mit Status.
- [ ] Keine gesperrten Teile in main (QS-Status im Katalog bzw. Bericht prüfen).
- [ ] M3 erst nach PC-Abnahme. PC-Läufe nur mit Lords Freigabe.

## P. Leistung (Lord 7.12. 05:54) – Pflicht für jede Abgabe
- **Token sparen (Lord 9.12. 14:41 „Ja alle“):** keine regelmäßigen Prüfrunden mehr, Fach-QS prüfen nur auf gemeldete Abgabe/Merge (Ober-QS-Sicherheitsnetz höchstens alle 3 h). Je Abgabe höchstens 2–3 Prüfbilder; Pflichtansichten (Ecken, Seitenbild Fuß, Fern-/Schrägbild, Figur, Vorher/Nachher) als TAFEL in diese 2–3 Bilder zusammenfassen. Neue Bildrunden erst, wenn mehrere Änderungen gebündelt sind. Prüftiefe bleibt vollständig.
- [ ] **PC-Läufe (Lord 9.12. 13:41 „Warum laufen immer noch so viele Leistungstests?“):** PC-Leistungsläufe nur noch 1× täglich gebündelt + 3-Uhr-Nachtlauf; Einzelmessung nur bei echtem P1-Notfall. Fach-QS/Ober-QS fordern keine Einzelläufe an. Abgaben mit PC-Pflicht (z. B. Shader auf allen Straßen) warten auf den Tageslauf; reicht eine Cloud-Schätzung in R1-Größenordnung, Endfreigabe mit Auflage „Tageslauf, über Grenze → Revert/Nachbesserung“.
Lord: „weiterhin alles möglichst gut optimieren was nur geht, solange es keine Qualität kostet“ – „Immer mit maximaler Performance im Hinterkopf“. Gilt für alle Rollen und jede Arbeit (Code, Modelle, Texturen, Shader, Licht, VFX, Animation, Audio, Welt, POI, UI).
- [ ] QS_CHECK hat einen Abschnitt „Leistung“: Was ist optimiert (LOD, Culling, Instancing/MultiMesh, Draw Calls, Atlas/Texturgröße, Shader-Varianten, Speicher, Zuweisungen pro Bild, Streaming/Laden), mit Zahlen vorher/nachher oder Begründung, warum nichts nötig ist.
- [ ] Kosten im Budget nach docs/LEISTUNG.md bzw. OPTIK_BUDGET.md (143 echte FPS, ≈6,99 ms); Anteil des eigenen Systems genannt.
- [ ] Keine Optimierung mit sichtbarem Qualitätsverlust: Vorher/Nachher-Spielbild bei jeder Optik-Optimierung. Polygone reduzieren bleibt letztes Mittel (Lord 6.12. 16:28).
- [ ] Code: keine Zuweisungen pro Bild im Spielablauf (GC-Spitzen, LP-1), teure Arbeit gestaffelt oder im Hintergrund, Messwert aus dem Messlauf oder Test.
- Gilt für Abgaben ab 7.12. 06:00 Uhr; laufende Runden liefern den Abschnitt als P2 nach.
- Fehlt der Abschnitt „Leistung“: UNGEPRÜFT zurück. Budget überschritten ohne Freigabe des Leistungsprüfers: P1. Offensichtliche, qualitätsneutrale Optimierung ausgelassen: P2.

- [ ] (Lord 8.12. 09:40, Prüfregel R, docs/LEISTUNG.md) Keine Nachladeruckler und Freezes in jedem Messlauf L1–L10: p99,9 ≤ 8,33 ms, kein Bild > 13,99 ms (P1 „Ruckler“), kein Bild > 33,3 ms (P1 „Freeze“); Ursache je langsamem Bild ausgewiesen; Kaltstart getrennt. L8 bleibt strenger (längstes Bild ≤ 6,94 ms).

- P-Release (8.12., LP-13): Leistungsabnahmen am PC nur im Release-Export (wie Aktualisieren.bat / Lords Spielstand). Debug-Werte nur als Vorabhinweis; ältere Debug-Freigaben bleiben gültig (Release ist nicht langsamer).
- P-Ganz (8.12., nach LP-12): Jede Abgabe mit Code, der je Bild läuft, nennt die Belegung des GANZEN Spiels je Bild (Rauchtest/Messstrecke, vorher/nachher), nicht nur des eigenen Teilsystems. Anstieg über 0,6 KB/Bild = P1.

## M. Maßstab (Lord 6.12. 20:56, v18 04f, docs/MASSSTAB.md) – Pflicht
- **M-Raster (Nachtrag S11, Lord 9.12. 14:30, P1):** Jedes Möbel/jede Station hat die Blockstellfläche des 7-Days-Vorbilds (z.B. Doppelbett 2×2 laut Vorbild, Stuhl 1×1, Tisch 1×1/1×3); Modell füllt die Zellen stimmig, Kollision/Lage rasten aufs Blockraster; Katalog nennt Stellfläche in Blöcken mit Vorbildbeleg. Abweichung = P1, auch bei schon freigegebenen Möbeln vor Einbau.
- **S-Grundriss (Nachtrag S12, Lord 9.12. 14:28):** Räume passen zur Hausgröße (BAUANLEITUNG §8): OG-Einraum, Durchgangs-Schlafzimmer/-Bad, Wohn-/Schlafraum ohne Fenster = P1; Mindestgrößen P2; Grundriss je Geschoss Pflicht, sonst UNGEPRÜFT.
- **S-Richtwerte (Lord 9.12. 16:14, BAUANLEITUNG §10):** Zahlen aus poi/referenz_7days/AUSWERTUNG_7DAYS_POIS.md sind Richtwerte, mehr/weniger ist kein Sperrgrund. Prüfmaßstab ist, ob die Gestaltung stark dem 7-Days-Vorbild folgt (Bild neben Vorbild); sichtbare Abweichung in der Gestaltung = P1.
Gilt für jede Abgabe mit Modell, Möbel, Station, Fahrzeug, Lampe, Block, POI, Figur, Waffe oder Ego-Animation.
- [ ] QS_CHECK nennt „Maßstab: gemessen nach docs/MASSSTAB.md“ mit B×H×T in m (Soll/Ist, Abweichung in %).
- [ ] Vorschaubild zeigt eine Maßstabsfigur: 1,80-m-Spieler oder 1-m-Block daneben.
  - Maßstabsbild mit FOV ≤50°, Figur oder Latte in der Objektebene, nicht am Bildrand. Waffen in reiner Seitenansicht, Kamera senkrecht zur Laufachse (Ober-QS 22:48).
- [ ] Modelle 1 : 1 in Metern, nicht ungleichmäßig gestreckt; Waffen ±5 % zur echten Waffe, nicht für das Sichtfeld verkleinert.
  - Ober-QS 22:26: Der Echtmaß-Faktor wird aus mindestens drei Maßen bestimmt (Gesamtlänge, Höhe mit Magazin, Lauflänge), und die Modellvariante wird genannt. Weicht ein Maß um mehr als 5 % ab, wird die Variante geklärt statt skaliert. Eine Waffe außerhalb von ±5 % ist P1, weil sie im Spiel in der Hand sichtbar ist.
- [ ] Türen lichte Breite ≥0,80 m und lichte Höhe ≥1,875 m, Fensterbrüstung 0,9–1,0 m, Arbeitshöhe 0,85–0,95 m, Sitzhöhe 0,42–0,48 m, Geschoss 3 Blöcke.
- [ ] Figuren: Zombies 0,9–1,2 × Spieler, Spieler geduckt ≤0,95 m.
- [ ] (Lord 8.12. 07:05) Blöcke und Öffnungen nach 7 Days, MASSSTAB 3.2: jede Öffnung aus ganzen Blöcken – Tür 1 × 2, Doppeltür 2 × 2, Fenster 1 × 1 (Brüstung 1, Sturz 2), Luke 1 × 1, Garagentor Pkw 3 × 3, Werkstatt/Lkw 4 × 3 bis 5 × 3, Rolltor 3 × 3 bis 7 × 4. Kein Teilblock-Sturz, keine halbe Öffnung als Durchgang (to_4 nur Deko). Abweichung an Tür/Tor/Fenster = P1, weil im Spiel sichtbar.
- Fehlt die Maßangabe oder die Figur: UNGEPRÜFT zurück. Abweichung außerhalb der Soll-Spanne: P1, wenn man sie im Spiel sieht (Tür, Sitz, Werkbank, Figur), sonst P2.

- G-Wirkung (8.12., nach Makarov ohne Schaden): Jede Waffe und jedes Werkzeug braucht einen Wirkungstest über den echten Spielweg (Eingabe → Treffer → Hp sinkt → Kill bei genug Treffern; Fernkampf und Nahkampf). Gilt auch für neue Gegner, Fallen und Geschütze. Ohne diesen Test keine ENDFREIGABE; Trefferreaktion allein zählt nicht.

- G-Rauch (8.12.): Rauchtest-Ausgaben mit FEHLT, FEHLER, FAIL oder Ausnahme gelten als rot; der Rauchtest muss sie selbst als Fehlschlag werten (kein Lesen per Auge). Anlass: „Schlafplatz FEHLT“ seit B41-7 unbemerkt.
  Ergänzung 8.12. 19:05: Engine-Ausnahmen/-Fehler aus allen Knoten zählen rot. Fehlende Importdateien (Cloud ohne Import) zählen getrennt als „Umgebung“ und werden ausgegeben, aber nur dort nicht rot, wo der Import fehlen darf; im Lauf auf Lords PC (Import vorhanden) zählt „Umgebung“ rot.

## S. Gegen sterile Gebäude (Lord 8.12. 19:27, Nachtrag P) – Pflicht für jede POI-Abgabe ab ls-gen-3.1
- S1–S18 (S13–S18 Innenräume, Lord 19:46) nach docs/GEGEN_STERIL.md im QS_CHECK abhaken, je Punkt Messwert (Teilezahl Umfeldring, Zaunanteil, Baustoffe, Fensteranteile …).
- Bau/Welt misst S1–S11 im Spielbild und Code, Bild-QS beurteilt S12 (Vergleichsbild neben 7-Days-Ref + Zielbild, „bewohnt-verlassen?“).
- Fehlender Punkt ohne Begründung = P1. Wirkt das Bild trotz erfüllter Zahlen steril = P1 (Bild-QS, Lords Urteil zählt).

- S-Treppe (Lord 8.12. 20:26/20:27, Nachtrag R): jede Treppe endet auf dem Boden (Spalt ≤ 2 cm, auch am Hang und in jedem Zustand), liegt an Wand/Veranda/Sockel an, Unterbau bis Boden, Stufenmaß wie Vorbild-Blockraster (Schrittmaß 59–65 cm nur Richtwert P2), ragt nicht unnatürlich ab (Hang: Podest/Sockel); Code-Test je Art + Seitenbild auf Bodenhöhe; Verstoß = P1.
- S-Anschluss (Lord 9.12. 05:50, Nachtrag S): Zäune, Geländer, Brüstungen, Mauern und Leisten sind an jeder Ecke, jedem Richtungswechsel, Tor/Pforte und Wandanschluss geschlossen verbunden (Eckpfosten/Eckstück, Spalt ≤ 2 cm, keine überstehenden oder offenen Enden). Ergänzung Lord 9.12. 05:50: Zäune und alle Außenobjekte (Pfosten, Briefkasten, Wäscheleine, Schuppen, Deko) stehen auf dem Boden, Spalt ≤ 2 cm, auch am Hang (Pfosten folgen dem Gelände, nie schwebend). Pflichtbild: Draufsicht oder Rundumbild aller Ecken + Nahbild je Eckart + Seitenbild Zaunfuß auf Bodenhöhe. Bau/Welt misst, Bild-QS sieht. Verstoß = P1.
- S-Stellung (Lord 9.12. 05:54, Nachtrag S2): Schränke, Regale, Kommoden, Kamine, Öfen, Betten (Kopfteil), Waschtische und andere Wandmöbel stehen an einer Wand (Abstand Rückseite ≤ 5 cm, Kamin bündig mit Wand/Schornstein), nie frei mitten im Raum. Frei stehender Schrank nur als erkennbarer Raumteiler (zwischen zwei Zonen, im QS_CHECK begründet). Gilt für POIs, Generator und Asset-Vorschaubilder (Vorschau zeigt das Möbel an der Wand). Verstoß = P1. Ergänzung Lord 05:55 „Möbel nur sinnvoll verteilen, wie es realistisch ist“: jedes Möbel passt zur Raumfunktion (Küche/Bad/Schlafen/Wohnen/Flur), Laufweg ≥ 0,8 m von Tür zu Tür frei, Türen/Fenster/Schubladen nicht verstellt, Gruppen sinnvoll (Sofa zum Couchtisch/Kamin, Stuhl am Tisch, Nachttisch am Bett, Lampe an Sitz/Tisch). QS_CHECK zeigt Grundriss-Draufsicht je Geschoss mit Möbeln.
- S-Vielfalt (Lord 9.12. 06:00, Nachtrag S3): Varianten derselben Art (Bilder, Bücher, Pflanzen, Deko, Möbel; Lord 06:01: auch Lampen, Teppiche, Tapeten, Wand-/Bodenbeläge usw.) sind erwünscht, ein Varianten-Modell ist kein Sperrgrund. Wiederholung hier und da ok, aber nicht in jedem Haus dieselben Teile: Prüfung je Abgabe mit 2 Häusern gleicher Art (verschiedene Seeds) nebeneinander; gleiche Auswahl/Anordnung von Deko oder Möbeln = P1. Generator wählt je Haus aus Varianten-Pools (eigener Zufallsstrom).
- S-Straße (Lord 9.12. 06:03, Nachtrag S4): Gebäude sind zur Straße ausgerichtet: Haustür/Haupteingang, Einfahrt, Garage/Tor und Parkplätze liegen an der Straßenseite und sind über einen Weg/eine Zufahrt mit der Straße verbunden. Rück-/Nebeneingänge zusätzlich erlaubt. Code-Test je Art über mehrere Seeds (Eingangsseite = Straßenseite) + Lageplan-Draufsicht im QS_CHECK. Verstoß = P1.
- S-Feuerstelle (Lord 9.12. 06:06, Nachtrag S5): Kamine, Öfen und Feuerstellen haben einen hohlen Brennraum in Geometrie UND Kollision (keine Füllbox über der Öffnung), Lord 06:06: Feuer = 1×1-Block wie im Vorbild → der Brennraum nimmt eine ganze, freie Blockzelle (1 × 1 × 1 m, im Blockraster ausgerichtet) auf, Boden eben auf Zellenboden, keine Kollision in der Zelle; Kamin = Rahmen/Mantel um diese Zelle. Nachweis: Maße der Öffnung im QS_CHECK, Kollisions-Debugbild frontal + schräg, Test „Feuer-Block lässt sich in die Zelle setzen“. Verstoß = P1.

## H. Audio (Klang, Musik)
- [ ] Lizenz: Paket, Verkäufer, Fab-Link und Lizenz in LIZENZEN.md. Keine KI-Stimmen ohne Rechte, keine Markennamen in Sprachaufnahmen.
- [ ] Technische Tabelle je Datei (ffprobe plus ffmpeg ebur128): Abtastrate, Kanäle, Länge, integrierte Lautheit (LUFS), True Peak. Peak höchstens −1 dBTP, kein Clipping.
- [ ] Lautheit nach Pegelplan in KLANGREGELN.md (Abschnitt 3, je Familie und Untergruppe), innerhalb einer Untergruppe höchstens ±2 LU. Impulse (Knall, Schuss, naher Donner) werden nach Spitze geregelt, höchstens 3 dB Begrenzung.
- [ ] Schleifen sind nahtlos, ohne Knacken am Schnittpunkt. Belegt mit einem Bild der Wellenform an Anfang und Ende.
- [ ] Kein Rauschen, Brummen oder Hall, der nicht zum Ort passt. Bei Schritten ist jede Untergrundart einzeln benannt.
- [ ] Höreindruck kurz beschrieben (Zweck im Spiel, passt zum Endzeit-Stil, kein Comic- oder Sci-Fi-Klang).
- [ ] Hörprobe als Zusammenschnitt (≤60 s je Gruppe) neben QS_CHECK.md.

- S18 (Lord 10.12. 08:20, ersetzt H/FreeSlabEdges): Grundstück eben (≤2 cm) mit weicher Böschung (Rauschen, keine Stufen/Kanten, Stützmauer erst ab ~1,5 m); Seitenbild am Hang Pflicht; harte Kante/schiefes Grundstück = P1. Gilt ab nächster Generatorversion (nach Grundgerüst).
- S18 Ergänzung Lord 10.12. 08:21: auch Straßen – Fahrbahn quer eben, Böschung natürlich, keine Felswand/Stufe am Einschnitt = P1.
- S14-Messung (verschärft 10.12. nach Lord 13:20): Jede Öffnung (Tür, Fenster inkl. Laden und Laibung) hat zu jedem Kamin/Sockel/Wange/Anbau mindestens 1 volle Blockzelle (≥1,0 m) freie Wand. Messung im Frontalbild in Pixeln gegen die Blockbreite (Fensterbreite 1 m), Messwert je Öffnung in QS_CHECK und Befund Pflicht; ohne Messwert = UNGEPRÜFT. Kamin/Sockel ohne sichtbar versetzte Stufen an der Fassade (zweistufig = P1), außer Lord gibt ein Vorbild frei. Ober-QS misst vor jeder Endfreigabe mit Anbau selbst nach. Discord-Text nennt nur Gemessenes.

## Liste Z – Master-Treue (Pflicht ab 11.12. 19:21Z, Lord: „ich sage immer wieder, haltet euch ans Master-Dokument“)
- Jeder QS_CHECK nennt je Funktion das Master-v19-Kapitel (Nummer + wörtliches Zitat, auch Nachträge S/A–M). Fehlt Kapitel/Zitat oder weicht die Umsetzung ab (z. B. Aufsatz automatisch statt Mod-Slots wie 7 Days) = P1, GESPERRT.
- Gibt es zur Funktion kein Kapitel: ausdrücklich „kein Master-Kapitel“ schreiben, Vorbild (7 Days/UL) nennen, Ober-QS fragt Lord.
- Fach-QS prüft die Zeile mit; Ober-QS prüft vor jeder Endfreigabe selbst nach.

## Liste L – Lampen (S21, Lord 15.12.)
- Jede Lampe/Leuchte: Schirm durchsichtig und leicht verschmutzt, Birne/Röhre sichtbar, leuchtet, Strom-Zustand als Datenfeld. Nahbild + Nachtbild. Verstoß = P1. Zeile im QS_CHECK mit Zitat S21.

## Liste W – Spielnachweis (Pflicht ab 15.12. 19:24 Berlin, Lord: „Ja das muss natürlich alles jemand checken“)
Anlass: 107 animierte Blöcke, im Spiel spielt keiner seinen Clip ab; Tests prüften nur Dateien.
- Jede Abgabe weist die Funktion IM SPIEL nach (Tür öffnet, Turm dreht/schießt, Lampe leuchtet, Block steht im Katalog und ist platzierbar, Klang kommt aus dem echten Hub, Fahrzeug fährt über Main), nicht nur „Datei/Clip/Test auf Hilfsfunktion vorhanden“.
- QS_CHECK trägt die Zeile „Spielnachweis“: Weg (Test über den echten Pfad oder Spielbild/Probe), Gegenprobe (Verdrahtung entfernt → rot).
- Fehlt der Spielnachweis = P1, keine Endfreigabe. Bildsicht allein reicht nicht, wenn nur ein Vorschauszenen-Bild vorliegt (Release-Spielbild nötig).

## Liste B-Fenster – Fenster und Türen sind eigene Blöcke (Lord 15.12. 20:06 „Nein, Fenster sind eigene Blöcke. Das solltet ihr wissen“)
- Fenster und Türen sind IMMER eigene Blöcke (eigene Blockart im Katalog, eigene Zelle), nie Wandblöcke mit eingearbeiteter Öffnung. Gilt für Blöcke, Gebäude, POI, Gebäude-Bauer/Prüfer und Mega-Prompt.
- Abweichung = P1 (Wandblock mit Fensterloch, Fenster als Textur/Decal, Tür als Wandöffnung ohne Türblock). Prüfen im Katalog und im Plan, nicht nur im Bild.

## Liste B-Block – Blockaufbau und Verfall (Lord 15.12. 20:10–20:21)
1. Jede Blockseite hat einen eigenen Material-Slot; UVs am Blockraster, nahtlos an allen Ecken und Kanten (Nahprobe aller Ecken/Kanten Pflicht für 9/10; Verstoß = P1).
2. Blockmaterialien: Holz, Ziegel, Blech, Beton, Stahlbeton. Putz/Fliese nur als Seiten-Texturen (Innenräume) wie bei 7 Days, keine eigenen Materialblöcke.
3. Je Material Halb-, Viertel- und Bruchblöcke, damit Löcher/Schäden unordentlich und realistisch wirken (zu ordentliche Löcher = P1).
4. Jedes Gebäude hat Verfallsstufen leicht/mittel/stark und halb zerfallen (Planer und Bauer liefern alle Stufen; fehlt eine = P1).

## Leitziel Finale (S24, Lord 15.12. 22:04): Spielgefühl 1:1 wie 7 Days + Undead Legacy + Lords Änderungen
- Jede Abgabe nennt im QS_CHECK, wie das Verhalten/Gefühl im Vergleich zum 7-Days-/UL-Original aussieht (Werte, Ablauf, Rückmeldung, Tempo). Sichtbare Abweichung ohne Lords Wunsch = P1 (zusammen mit Liste Z).
- S24 Präzisierung (22:06): gilt für Spielgefühl, UI, Crafting und Abläufe; Optik nach Absprache besser/realistischer als 7 Days. Prüfmaß: „Fühlt es sich beim Spielen wie 7 Days + Undead Legacy an?“

## Liste B-Einbaulage (Lord 16.12. 06:03–06:05)
- Fenster, Türen, Tore, Luken, Zäune, Geländer und Ähnliches gibt es in drei Einbaulagen im Block: mittig, vorne bündig, hinten bündig (ID-Teil _mitte/_vorn/_hinten). Fehlt eine Lage bei einer Blockart = P1 (Katalog prüfen, je Lage ein Bild).

## Liste Q – Werte nur mit Quelle (Lord 19.12.2026 11:12, gilt für ALLE Threads)
Lord: „Schon wieder ausgedachte Werte, lass das! Das gilt für alle.“
- Keine geratenen oder ausgedachten Werte (Schaden, Kosten, Zeiten, Faktoren, Reichweiten, Tabellen, Annahmen).
- Jeder Wert im QS_CHECK mit Quelle: 7-Days-Datei/Zeile, Undead-Legacy-Wert, Master-Kapitel mit Zitat, oder Lords Wort (Datum/Uhrzeit). Unbekanntes wird Lord gefragt, nicht geschätzt.
- Werte mit „ANNAHME“, „geschätzt“, „Platzhalter“ oder ohne Quelle = P1, nicht freigebbar (Code-QS und Ober-QS sperren). Ausnahme nur, wenn Lord den Wert ausdrücklich bestätigt hat.
- Bei jeder Abgabe prüfen: Konfigurationsdateien, Tabellen, Tests (Grenzwerte), Daten-JSON.
