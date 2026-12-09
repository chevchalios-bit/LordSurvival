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

## Offen (Stand 9.12. 12:35 Berlin, sparsam)
- S8: Merge nach ENDFREIGABE ohne Push-Ja; main zuletzt geprüft 0a296260 (#75, Strahlung ec7e5fdb, #73 fa792fde alle TREE_OK).
- Auflagen Nachtlauf 10.12. 3 Uhr: erstes Öffnen Kiste/Rucksack ≤13,99 ms, keine Gen1-Pause >13,99 ms Stadt (sonst Revert); #73 GPU-Mehrkosten Stadt ≤0,05 ms (Leistungsprüfer).
- #70 31a35cd2: alle Fach-QS frei außer P1 Daumenkeil Ego 0,7 s → Regie R2c 58be6247 (Probe FREI), Waffen tauscht Clips + Ego-Nahbild.
- #74 ls-gen-3.2 91f97633: Code FREI; Bild-QS/Bau/Welt P1 (Wasserstreifen, See Hütte, Felsband, Inneres = 3.1 belegen), TestRunner-Konflikt. Standard bleibt 3.0 bis 3.1-Freigabe.
- Musterhaus g9tovz 33bc6615 (Code-P1 behoben) → R1j mit Helfern innen/außen (Fassade A2 532e49ff: Bild-QS-P1, Quader-Kollision P1, #63 im Stand).
- S-Straße gs9sol R3b: freie Kanten 70 an 2 Tankstellen, Plattenweg wartet TA-Belag (Asphalt-PR nach #75).
- PR #76 Dachrinnen bbf821b2: Code FREI, Formenbilder fehlen.
- Altfehler P1: Rebar ru_w_b_1/ru_w_d_7 (Spiel), Felswand Straßeneinschnitt + grauer Hangfleck (Welt/TA), Wall in 3.0-Welten (BOARD).
- Discord nächste Nummer 400.

## Verlauf ab 9.12. 12:35 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_9-12-1100_bis_1235.md)
- 9.12. 12:37 Berlin: PR #76 Kopf 23f9801e mit Bildern (bloecke/rinne_76/), 12 Formen (fr_s2/wfr_* raus, kommen mit Anstrich je Seite). Fach-QS parallel informiert.
- 9.12. 12:38 Berlin: PR #76 23f9801e GESPERRT (Bild-QS P1 Fallrohr vor Rinnenfront statt aus Ablauf); Maßstab, Bau/Welt R68 FREI; P2 Profil/Rohr eckig/Textur.
- 9.12. 12:38 Berlin: Fassade A2 a0ba0f27 (in g9tovz 4432d9fc), Render mit #63 c91f1bfe (Auflage #63 vor Musterhaus auf main), Formkollision DekoKollision.cs. Bei Bild-QS; Code-QS prüft mit R1j.
- 9.12. 12:39 Berlin: Fassade A2 GESPERRT (Bild-QS P1 weiße Pixelformen Einfahrt, Sockel schwarzer Kasten mit Saum); A1-Punkte behoben.
- 9.12. 12:45 Berlin: PR #77 Asphalt (TA 16010f88) Code ok, P1 Liste P (Voronoi ~90–130 Hashes/Straßenpixel) → PC-Messung im Leistungsprüfer-Lauf, ≤0,05 ms; TA Hinweis Textur backen.
- 9.12. 12:46 Berlin: PR #78 Bewehrung Ruinen (Spiel 722e9807): SegInside alle 5 mm, RebarTest alle 50 Ruinenformen×4 (main 171 Ecken außerhalb → 0). Warte Code-QS + Leistungsprüfer; Bild (Vorher/Nachher Bruchkante) von Bild-QS nötig? → angefragt.
- 9.12. 12:46 Berlin: #77 Bild-QS GESPERRT (P1 Schlaglöcher Teller-Ellipsen Stufe alt; neu/mittel FREI). PC-Messung A/B/C läuft.
- 9.12. 12:51 Berlin: #76 R2 01616b52 (TrimFrom/Blech-Netz in BuildArrays, Halbrundrinne, Stutzen, wfr_* zurück) → Code-QS volle Suite + Bauzeit/DC, Bild-QS.
- 9.12. 12:52 Berlin: Bau/Welt R68b #76 01616b52 FREI. Auslauf ~10 cm über Boden: real üblich (Auslaufbogen), kein S-Anschluss-Verstoß (Rohr an Wand befestigt), aber QS_CHECK-Angabe falsch → korrigieren (widerlegter Haken = nächste Abgabe Belegbild je Haken).
- 9.12. 12:52 Berlin: Bild-QS #76 R2 FREI (P2 U-Profil Deckel, Schelle, Rohrtextur). #76 wartet nur auf Code-QS (BuildArrays) + Maßstab-Delta (Rohr 12-seitig, Rinne neu).
- 9.12. 12:53 Berlin: Maßstab #76 R2 FREI (Mündungsunterkante 1,8 cm, QS_CHECK-Angabe stimmt damit; Bau/Welt-„10 cm“ = Oberkante). Warte Code-QS.
- 9.12. 12:55 Berlin: #70 551d7602 (Daumen R2g, Naht-Lagen aus Regie-Netz) → Bild-QS (von Waffen), Maßstab, Code-QS Delta.
- 9.12. 12:56 Berlin: #70 551d7602 GESPERRT (Bild-QS P1 Axt seitlich 0,53/0,75 Einstiche Daumenansatz; Keil weg). Maßstab FREI.
- 9.12. 13:00 Berlin: ENDFREIGABE PR #78 Bewehrung 911344a7 (Code-QS FREI 722e9807, Delta nur QS_CHECK, P frei, konfliktfrei). Kein Bild → kein Discord.
- 9.12. 13:00 Berlin: #77 R2 0572c403 Bild-QS FREI (Schlaglöcher). Endfreigabe braucht: PC-Messwert, Fernbild/Flimmer-Clip, 7D-Land-/Ortsstraßen-Vergleich.
- 9.12. 13:01 Berlin: main d52138d0 = merge-tree(0a296260, #78 911344a7) TREE_OK.
- 9.12. 13:02 Berlin: ENDFREIGABE PR #70 Nahkampf 04edb35b (Bild-QS R2h FREI, Maßstab FREI, Code-QS 551d7602 + Delta nur Clip-glb, konfliktfrei auf d52138d0, LIZENZEN ROT ok, D-Zielbild/D-Ausholen erfüllt). Discord 400–403 (ROT) – Korrektur zu 388–390. Nächste Nummer 404.
- 9.12. 13:03 Berlin: main 2830fad7 = merge-tree(d52138d0, #70 04edb35b) TREE_OK.
- 9.12. 13:03 Berlin: Discord 400–403 gesendet (#70).
- 9.12. 13:05 Berlin: #74 R3 68b9bb85 (Streifen = Himmelslücke behoben, See = Kreisstraße, Felsband Altbefund; RimInnerTest Inneres = 3.1 außer Straßen/Gebäude durch Autobahnführung; Kulisse 62k Dreiecke, 1 DC, 115 ms beim Laden ok) → Bild-QS, Bau/Welt, Code-QS.
- 9.12. 13:05 Berlin: Bau/Welt R66c #74 GESPERRT (Kegel mit geraden Flanken am Horizont, Liste E; See oben rechts verschwunden?). Inneres-Nachweis ok.
- 9.12. 13:07 Berlin: Liste P PC: #73 Auflage erfüllt (GPU −0,007 ms). #77 Asphalt GESPERRT (+0,217 ms GPU, FPS 272→257) → TA backen/abschalten. Neuer P1: Ruckler 7–9 s nach Start (gc1/upload/physik) → Leistungsprüfer/Spiel. Discord-Nummernkonflikt Leistungsprüfer 313/314 (bereits belegt) → gemeinsame Zählung ab 404.
- 9.12. 13:18 Berlin: Fassade A3 55c06e42 (Sockel Holz statt Beton – ok), bei Bild-QS. Auflage Musterhaus-Endfreigabe: #63 + TA-ErdFleck-Patch auf main oder im Stand, Abnahmebilder aus genau diesem Stand.
- 9.12. 13:25 Berlin: #76 R2 alle Fach-QS FREI (Code 229/229, keine Mehrlast). Vor Endfreigabe Rückfrage: heller/bläulicher Streifen links an Holzwand in rinne_gesamt (Durchsicht?). Discord-Stapel rinne76 404–409 vorbereitet, noch nicht gesendet.
- 9.12. 13:27 Berlin: #77 0c2d73e6 (2 einpassige Zellabfragen, Details ≤70 m): Bild-QS FREI (Flimmer-GIF ok, P2 echter Clip). Offen: PC-Nachmessung, 7D-Straßenvergleich (Liste A, TA sucht im Netz).
- 9.12. 13:30 Berlin: ENDFREIGABE PR #76 Dachrinnen 01616b52 (alle Fach-QS FREI, Streifen = Lackzelle). Discord 404–408 (rinne76). Neuer P1 TA: Lackfarbe je 16-m-Weltzelle wechselt mitten im Haus (block.gdshader Z.296). Code-QS #74 68b9bb85 FREI (P2: Gebäude/Straßen am Rand anders im QS_CHECK nennen, Fernhülle GPU im PC-Lauf, PlanH freigeben, Q13 auf Grenze); #74 wartet Bild-QS/Bau/Welt-P1 (See weg, Kegel).
- 9.12. 13:30 Berlin: Discord 404–408 gesendet (#76).
- 9.12. 13:35 Berlin: Fassade A3b ba4c4dc3 Bild-QS FREI (Lücke 10/13/15 = Reifen lesbar). Musterhaus außen ohne Bild-P1; Endfreigabe erst im Ganzen mit R1j (innen + #63 + ErdFleck auf main/im Stand).
- 9.12. 13:36 Berlin: main 1ed0b4e7 = merge-tree(2830fad7, #76 01616b52) TREE_OK. P2 Waffen: LoadSwingClip NullRef ohne Import → Null-Check.
- 9.12. 13:40 Berlin: #77 0c2d73e6 Liste P GESPERRT (+0,184 ms GPU) → TA backt Risse in Textur. Discord 409/410 Leistungsprüfer. LP-17 Startfreeze 52 ms erneut.
- 9.12. 13:42 Berlin: Lord 13:41 zu Leistungstests → PC-Läufe nur 1× täglich gebündelt + Nachtlauf, Einzelmessung nur bei P1-Notfall (Liste P ergänzt). Ober-QS fordert keine Einzelläufe mehr an. Tageslauf 10.12.: #77 Textur, #74 Fernhülle.
- 9.12. 13:44 Berlin: #74 R4 0c2457eb: See = Himmel jenseits Sichtweite (auch R1-Zähne), Kegel = echter Berg innen wie 3.1 (falls symmetrischer Kegel: Altfehler 3.1, eigener P1 Welt, keine Sperre #74). RimInner prüft Seen im Randgürtel. Bild-QS/Bau/Welt/Code-QS laufen.
- 9.12. 13:44 Berlin: Nachtrag S10 Weltboden ohne sichtbare Wiederholung (Lord 13:42/13:44, via Asset-Thread).
- 9.12. 13:44 Berlin: #74 R4 0c2457eb Bild-QS FREI + Bau/Welt R66d FREI. Warte Code-QS-Delta; Fernhülle-GPU im Tageslauf 10.12. als Auflage (wirkt nur in 3.2-Welten, Standard 3.0). Altfehler Welt/TA: Filzflecken, Felsband Straßeneinschnitt, glatte Kuppenberge.
- 9.12. 13:46 Berlin: Bau/Welt R69 Möbel R5: kueche, esstisch, kuehlschrank_alt FREI (Kollision); bett_doppel GESPERRT (Kollision p95 2,53 cm). Endfreigabe Möbel nach Bild-QS + Maßstab.
- 9.12. 13:48 Berlin: ENDFREIGABE #74 Weltrand 0c2457eb (Code-QS/Bild-QS R4/Bau-Welt R66d FREI, merge-tree gg. 1ed0b4e7 sauber). Auflagen: FarRing-GPU im Tageslauf 10.12., Standard bleibt ls-gen-3.0 bis 3.1. P2: Testgrenze, PlanH, Q13. Discord 411–415. Maßstab Möbel R5 FREI (Küche, Esstisch, Kühlschrank, Bett doppel; Auflagen Eckteile nur Ecken, Oberschrank UK 1,40–1,50, Wand ≤5 cm). bett_doppel bleibt GESPERRT (Bau/Welt Kollision); Möbel R5 wartet auf Bild-QS.
- 9.12. 13:48 Berlin: PR #79 Haus-Kennung CUSTOM0.g (Block-Designer bcbb1149, inkl. TA-Shader 1b11eb6b) gegen Lackwechsel-P1 eingegangen. Angefragt: Bild-QS, Leistungsprüfer (Papierurteil, ~16 MB/Stadt +9 %), Code-QS informiert der Block-Designer selbst.
- 9.12. 13:48 Berlin: main ccec97dd = 1ed0b4e7 + #74 0c2457eb geprüft: Eltern richtig, merge-tree TREE_OK, keine .uid. Discord 411–415 gesendet.
- 9.12. 13:49 Berlin: #79 Bild-QS: Lack über Zellgrenze FREI, kein Verlust FREI (6,4 % = Abplatzmaske neuer Zufall); Nachbarhaus-Unterschied UNGEPRÜFT → Bild 2 Holzhäuser nachfordern (Block-Designer). Wartet zusätzlich Leistungsprüfer + Code-QS.
- 9.12. 13:49 Berlin: Möbel R5 GESPERRT (Bild-QS 4/4 P1: Küche/Esstisch/Kühlschrank aufgemalte Kantenlinien, Bett verzogen; Decke 337k→64k FREI). Maßstab FREI, Bau/Welt Bett P1. An Asset-Verteiler.
- 9.12. 13:49 Berlin: #79 Liste P FREI (Papier, ~0,1 % VRAM, kein Fragment-Aufwand; VRAM-Wert im Tageslauf 10.12.). LP-18 Attributkompression als P2-PR an Block-Designer (Fugen-Nachweis). #79 wartet: Nachbarhaus-Bild (Bild-QS), Code-QS.
- 9.12. 13:55 Berlin: #79 194effcb Bild-QS komplett FREI (Nachbarhäuser verschieden, A einheitlich 2 Seiten). Wartet nur noch Code-QS.
- 9.12. 14:05 Berlin: Maßstab: Musterhaus-Einrichtung R1 (67bhvw 178f916a) GESPERRT P1 Laufweg Esstisch 0,78 (mit 1,60er Tisch 0,68) < 0,8 → an Inneneinrichter. Außen A1–A3, S-Straße R3, #79, TA-Asphalt/Wege ohne Maßbefund. R1i weiter P1 keine Figur.
- 9.12. 14:13 Berlin: #77 Asphalt 15ab42de 7D-Vergleich GESPERRT 3 P1: Ton zu hell/kühl, gleichmäßiges Salz-Pfeffer-Rauschen statt Asphalt, Gras gleichverteilt auf Fahrbahn statt in Rissen/Rand (ggf. Welt). P2 Flicken groß/hart, Markierungen nach Grundgerüst. P-Nachmessung Tageslauf 10.12.
- 9.12. 14:15 Berlin: ENDFREIGABE #79 Haus-Kennung 194effcb (Code-QS FREI inkl. Delta, Bild-QS FREI, Liste P FREI Papier; merge-tree gg. ccec97dd sauber, keine .uid). Auflage VRAM Stadt im Tageslauf 10.12. CUSTOM0-Belegung im QS_CHECK (r Anstrich, g Haus, b Unterkante, a Alter). P2 LP-18 Attributkompression. Discord 416–419. Bild-QS #77 R4: 2 P1 (Schlaglöcher nach Backen glatt, Vorher/Nachher fehlt) an TA.
- 9.12. 14:16 Berlin: Musterhaus-Einrichtung R1b 309d78ca Maßstab FREI (Esstisch längs, Laufwege ≥0,875). Geht mit R1j-Bildrunde (POI-Designer) an Bild-QS/Bau-Welt.
- 9.12. 14:17 Berlin: main eb0354c5 = ccec97dd + #79 194effcb geprüft: TREE_OK, keine .uid. Discord 416–419 gesendet. TA-P1 Lackwechsel damit auf main erledigt.
- 9.12. 14:18 Berlin: Bau/Welt R69b bett_doppel R5b Kollision FREI (P2 Pfostenkappen aus Deko-Belegung, Sicht-Δ). Möbel R5 Kollision komplett frei; bleibt GESPERRT durch Bild-QS (4 P1).
- 9.12. 14:20 Berlin: ENDFREIGABE bett_doppel R5b (Maßstab/Bau-Welt R69b/Bild-QS FREI; Lizenz Fab gratis + Namensnennung Helindu.Art bestätigt, LIZENZEN.md beim Einbau Auflage; Kopfteil an Wand, Pfostenkappen keine Ablage). Discord 420. Küche/Esstisch/Kühlschrank R5 weiter GESPERRT (Bild-QS).
- 9.12. 14:30 Berlin: Lord 14:30 FESTE REGEL Möbel im Blockraster des 7D-Vorbilds → Nachtrag S11 + Liste M-Raster. bett_doppel-Endfreigabe ZURÜCKGESTELLT (1,56×1,97 = 2×2-Fläche, Vorbild 2×3) bis Maßstab-Neuprüfung; Discord 420 bleibt stehen, Korrektur mit nächster Freigabe. Alle freigegebenen Möbel vor Einbau neu prüfen.
- 9.12. 14:33 Berlin: Maßstab Raster vorab: Vorbild bed02 MultiBlockDim 2,1,2 = 2×2 (nicht 2×3) → Lord-Karte gestellt, bett_doppel passt 2×2. Weitere Vorbildwerte in MOEBEL_RASTER.md (folgt). Ober-QS-Entscheid: Unterschränke B = 1,00 (Raster, P1), Tiefe 0,60/Arbeitshöhe 0,85 bleiben realistisch (MASSSTAB), Modell füllt Zelle in Breite.
