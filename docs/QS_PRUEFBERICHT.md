# QS-Prüfbericht (Ober-QS) – aktueller Stand

Alles bis einschließlich 7.12. 05:45 Berlin steht wörtlich in `docs/archiv/QS_PRUEFBERICHT_bis_7-12-0545.md`. Gültige Prüfregeln: `docs/QS_PRUEFLISTEN.md` (Abschnitte A–H, M). Maßstab: `docs/MASSSTAB.md` (PR #19).

## Grundregeln (Lord + Ober-QS, gelten weiter)
- Masterdokument v18 hat Vorrang; Abweichung nur nach Lords ausdrücklicher Entscheidung.
- Ober-QS gibt als Einzige ENDFREIGABE (an Lord, main, Discord). Fach-QS: Bild (A, B, D, F, Waffen), Bau/Welt (C, E, POI, Möbel, Kollision), Code (G), Maßstab (M). Widerspruch → strengere Sicht gilt.
- Nur Bilder aus dem Spiel (Godot, Spiel-Licht/-Kamera) zählen. Jede Abgabe mit QS_CHECK.md; ein widerlegter Haken → nächste Abgabe nur mit Belegbild je Haken.
- Pflicht: Durchsicht/Löcher, Maßstab (Liste M), Schatten ≥35 % (dunkler Naturboden ≥30 % nur mit Graukarte ≥35 %), Gegenlicht Waffen ≥0,6 Bildbreite.
- Waffen 1:1; Faktor aus 3 unabhängigen Maßen, danach alle Pflichtmaße ±5 %; abweichende Baugruppe als Mod-Teil benennen, nie einzeln skalieren. Anbauteile nur mit Einzelbild. ROT-Lizenz = nur privat, markiert.
- Animation: kein Finger durch die Waffe, Zeigefinger am Abzug; Handgelenk Ruhe/Halten ≤25°, Einhand ≤30°, Zweihand-Schwung ≤50° mit Foto, Rückstoß ≤2 Bilder bis 30°. Eine Spielerfigur: v2.1.
- Merge: PR-Stand nur mit Endfreigabe auf genau diesem Commit; jeder main-Merge wird geprüft. Bekannte P1 ohne Rückschritt dürfen in die nächste Version, wenn in BOARD + UEBERGABE.
- Entscheidungen 7.12.: Ziegel brennt die Schmiede (kein Brennofen ohne Lord); Amboss als Station Bahn 0,75–0,80 m; Werkbänke 2 Felder; Nickel ≠ Stahlregel (m1897 „vernickelt“); Fremdwappen W1867 als ROT zulässig; Sockel ohne Stufe vor Tür >0,35 m = P1.

## Offen (Stand 7.12. 05:45)
**main 49cacfc** – zuletzt geprüft, enthält nur endfreigegebene Stände (0.41, #15, #3, #4, #20, #13 + Nachtrag, #21).

Endfrei, noch nicht gemergt: PR #19 (MASSSTAB, nur Doku/Werkzeug).

Gesperrt / in Arbeit:
- PR #17 Welt W2h: Code frei (55c8fa2), Bau frei; Bild P1 Berg wie Gips/überstrahlt (TA). Vor #11 und #18 mergen.
- PR #11 TA: Code frei; Bild gesperrt (Zerstörung main-Stand: Holz Wachs, Treppenkanten, Blech mit Steintextur; Boden-Übergänge: Kachelmuster Ödland/Hochgebirge, Gras in Reihen). .gitignore-Konflikt: beide Blöcke behalten.
- PR #18 POI v1 R2: Bild 7 P1, Bau P1 Ortgang stufig (dpu/dpz nutzen), Maßstabsfigur fehlt/vor Sockel, Sockel 0,45 ohne Stufe (P1). Wartet auf #17.
- PR #8 Waffen W1 (1891767): Code FREI (127/127); Bild R6 fehlt → keine Endfreigabe; Merge-Auflage AttackCd aus #25. Konflikte mit #25 (Player.cs, ZombieSim.cs) und #26 (TestRunner.cs).
- PR #14 Nahkampf: Faust R4 P1 (Daumen längs, Tunnel), Stiel-Ego facettiert; Schwung R1 P1 (offene Hand, Stiel durch Kopf, Ich-Sicht Beidhänder).
- PR #10 A1 Makarov R3: P1 Stützhand flach/offen, Ich-Sicht winzig ohne Visierlinie; Nachladen R4 (Waffendrehung je Bild).
- PR #12 Sitzmöbel/Kamine: Konflikt BOARD.md; nur mit VFX-Kaminfeuer.
- PR #6 Waffen: Code frei; Grundwaffen siehe unten, Anbauteile gesperrt.
- PR #24 Aufräumen (Doku): Verschiebung wörtlich geprüft (79/79 Zeilen im Archiv); Endfreigabe nach Code-QS.

Waffen – Grundwaffen endfrei: Malorian, MP9, Rainier, Makarov (P2), M4 Block II, Glock 21, M1911, AR181, SCAR-H, MG42, M249, RS2M60, benellim2, g17gen5, fn509, hkp30l, steyrhahn, starmodelb, pt9m, kar98k, mosin, winchester1873, fg42, hkump45, remington870, aa12, hksmg2, hkump378, hkmp7, m1897, s686, ppsh41.
Offen: makarov_pm/malorian/rainier_ak (Stahlregel-Neurender). Gesperrt: winchester1867 (Anschlagbild).

Assets: Händler v3j, Spielerfigur v2.1, fab_moebel 3a, fab_kisten v2, fab_stationen Gr. 2, Schaubild Haus F3, Beton innen, VFX-Kappen R11 endfrei. Gesperrt: amboss_2 (Schatten 22 %), backofen_gross (M-26). Asset P1: Hemdzipfel im AAB-Basis-Zombie.

Für 0.42 (Spiel-Thread): B41-1 Leiter, B41-2 Liegepose, B41-3 GC, B41-4 Bruchgeometrie, B41-5 Bruch-Optik s4 (Beton/Holz/Blech), PERF-03 29,8 ms, M-27 Werkbank 2 Felder, UEBERGABE nachziehen (Speicherformat 3 seit #20, Klang vorhanden). Bruch-Geometrie 0.42 gesperrt (schwebender Holzbrocken, Voxelstufen Stahlbeton, Renderer muss Forward+ sein).

## Verlauf ab 7.12. 05:45
- 7.12. ~05:50 Aufräumer-Bitten erledigt: Bericht geteilt (Archiv bis 05:45), Speicherblatt Ober-QS gekürzt (2,6 KB). PR #24 Aufräumen (5ab957b, nur Doku) ENDFREIGABE: 79 UEBERGABE-Zeilen wörtlich in docs/archiv/UEBERGABE_verlauf.md, BOARD M2-11 verschoben, Master v16/v17 archiviert, README → v18; Code-QS FREI. Merge nur 5ab957b durch Spiel-Thread. P2 UEBERGABE: Speicherformat 3, „kein Klang“ streichen (an Spiel-Thread).
- 7.12. 04:51 UTC: remington870magpul (9bleiu e0e1052) ENDFREIGABE (Bild-QS frei, Maßstab frei: Faktor 0,892, Maßstabsbild ≈0,95 m vs Soll 0,933, 0,69 Bildbreite; M-28 erledigt), an Discord. POI R3 (g9tovz e954e9db, Code) Abschnitt M frei mit P2 M-35 (Veranda-Pultdach 2,00 m licht über Hauszugang, Richtwert ≥2,20). M-34 Bilder ausstehend. PR #19 271cb2e5 weiter endfrei (nur MASSSTAB.md), Merge offen.
- 7.12. 04:54 UTC: main 3b848aa7 = Merge PR #24, Baum identisch mit endfreigegebenem 5ab957b (nur Doku, 10 Dateien) – geprüft OK. UEBERGABE-P2 (Format 3, Klang) im 0.42-Doku-Schritt.
- 7.12. 05:00 UTC: Code-QS PR #8 fd2774c FREI (Code). Endfreigabe wartet auf Bild-QS R6. Merge-Reihenfolge beachten: #8 vs #25/#26 Konflikte.
- 7.12. 05:06 UTC: Bau/Welt TA-Bodenübergänge R2 (bilder/TA-boden-uebergaenge-2) GESPERRT: P1 Punktraster Hochgebirgs-Schotter (Hochsicht); P2 Aue Pfützen/Binsen, Beleg echte Weltgrenze. PR #11 bleibt ohne Endfreigabe.
- 7.12. 05:07 UTC: Bild-QS TA-Biomübergänge R2: Wald↔Wiese, Aue↔Wiese, Wiese↔Ödland frei, Hochgebirge P1 (Punktraster). Ober-QS: strengere Sicht (Bau/Welt sperrt die Abgabe) → keine Teil-Endfreigabe, Endfreigabe gesamt nach Hochgebirge-Fix; Aue-P2 mitliefern.
- 7.12. 05:09 UTC: Maßstab POI g9tovz 0adab28: M-35 erledigt (Veranda-Traufe 2,23 m, Test). Garage GESPERRT P1 M-36 (Einfahrt licht 3,25/4,25 m, Soll ≥6 Zellen ≈5,25 m). PR #18 ohne Endfreigabe. MASSSTAB 98bf1d21.
- 7.12. 05:12 UTC: PR #25 Trefferreaktion f506152 Code FREI (119/119, p99 0,376 ms). Endfreigabe wartet auf Bildnachweis (Liste D, Bild-QS). P2: Flinch soll Angriff unterbrechen (AttackCd); Maimed nicht gespeichert. Konflikt #8 (Player.cs, ZombieSim.cs). An Gegner-KI.
- 7.12. 05:15 UTC: Leistungsprüfer = neue Fach-QS (Performance, docs/LEISTUNG.md PR #23 Entwurf). L1 0.41 ungültig (VSync 143 Hz), Teilwerte im Budget. LP-1 P1 GC-Gen1-Spitzen 20–29 ms alle ≈42 s (= B41-3) beim Spiel-Thread. Nachmessung ohne VSync läuft.
- 7.12. 05:22 UTC: Waffen-Umwandlung yrgltu 162ed1b (alle 43 Waffen, Paket 3 drin, Gegenlicht quer 0,63–0,71, QS_CHECK 0 offen): Lizenzen geprüft ok (m4modular/mp5a5/fal/p90/svd/mossberg590/revolver357/mp9n ROT bzw. CC BY+ROT). Maßstab frei (M-31, M-33 erledigt). Endfreigabe je Waffe nach Bild-QS zu 162ed1b (Visier-Korrekturen neu). Makarov/Malorian/Rainier offen (Stahlregel-Neurender, Lord: Waffen niedrig priorisiert).
- 7.12. 05:24 UTC: ENDFREIGABE Grundwaffen yrgltu 162ed1b (Bild-QS 16 frei, Maßstab frei, Lizenz geprüft; ROT nur privat, ar181 GELB): revolver357, mp5a5, fal, m4modular, p90, mossberg590, mp9, mp9n, ar181. Übrige der 16 (glock21, m1911, m249, mg42, rs2m60, scar, m4blockii) behalten Freigabe. SVD GESPERRT (P1 Kornpfosten fehlt, Bild-QS-Freigabe 00:34 zurückgenommen; war bei Ober-QS nie endfrei). An Discord.
- 7.12. 05:27 UTC: PR #26 Spielregeln 41fa655: Code FREI (119/119). Board-Abnahmen SPIELREGELN §4 von Ober-QS bestätigt (Stichprobe 10a/10b/09 gegen v18 stimmig; Auflagen GD-01/03/04/06 offen im BOARD). Endfreigabe nach: testbericht_M1.md raus, Doc-Kommentar WellFedSeconds, main 3b848aa einmischen (UEBERGABE/archiv aus #24); Code-QS bestätigt Nur-diese-Änderung. Konflikt #8 (TestRunner.cs).
- 7.12. 05:26 UTC: PR #26 5e83a28 ENDFREIGABE (Diff zu 41fa655 selbst geprüft: nur Kommentar verschoben, testbericht raus, main 3b848aa ohne Konflikt; 9 Dateien). Merge nur 5e83a28 durch Spiel-Thread.
- 7.12. 05:25 UTC: PR #25 Bild R1 (2b6acbf) GESPERRT (Bild-QS): P1 Liste M fehlt, Figur 20 % statt ≥60 %, Hocke springt beim Fallen, Gegenlicht fehlt. Keine Endfreigabe; neuer Code-Stand 2b6acbf braucht auch Code-QS.
- 7.12. 05:26 UTC: main 48961c07 = Merge PR #26, Baum identisch mit 5e83a28 – geprüft OK. GD-Auflagen + UEBERGABE-P2 auf spiel-0.42 (b91ff22a, a75df560).
- 7.12. 05:32 UTC: ENDFREIGABE svd (yrgltu 11e467c7, ROT; Kornpfosten eigenes Werk in LIZENZEN; Diff zu 162ed1bb nur SVD + konfig). Bild-QS frei, Maßstab frei. An Discord. Stand 11e467c7 komplett frei außer Makarov/Malorian/Rainier (offen) und winchester1867 (gesperrt).
- 7.12. 05:35 UTC: PR #25 63e7053 Code FREI (120/120), P2 Flinch/Maimed erledigt (ZombieRec.Mm/Gm, Format gleich), Rest-P2 Rundlauf-Test Speichern→Laden. Endfreigabe weiter gesperrt bis Bild R2 (Liste M, Figur ≥60 %, Hocke-Sprung, Gegenlicht).
- 7.12. 05:35 UTC: Maßstab POI g9tovz 7c8b59c1: M-36 erledigt (Garage 6 m, licht 5,75 m, Tor zur Front, Test). POI R3 Code ohne offene Maßbefunde, Bilder M-34 ausstehend. PR #18 Endfreigabe erst mit Bildern (Bild-QS + Bau/Welt). MASSSTAB 495a8b70.
- 7.12. 05:36 UTC: PR #25 Bild R2 (62474d0) GESPERRT (Bild-QS): P1 T-Pose beim Liegen, Reaktion zu schwach; offen Hocke, Stumpf.
- 7.12. 05:58 UTC: Lord 05:54 Dauerregel „maximale Performance, alles optimieren ohne Qualitätsverlust“ → Prüfliste P Leistung (Pflicht, ab 06:00; laufende Runden P2), G verweist; Leistungsprüfer als Fach-QS P. Master-Nachtrag-Text docs/nachtraege/MASTER_v18_NACHTRAG_LEISTUNG_7-12.md an Spiel-Thread (spiel-0.42). Fach-QS informiert.
- 7.12. 05:58 UTC: Code-QS: PR #8 f113ff8 GESPERRT (P1 Konflikt TestRunner.cs seit #26, CS8300; P1 AttackCd 0,6 statt #25-Fassung ≤0,2; P2 HitRay ohne Aufrufer/Test). PR #23 1ccdf6c Code FREI; LEISTUNG.md gegen v18 ok (CPU-Summe 6,99, VFX 0,3 = 04e). Endfreigabe #23 nach Vorbelegung Sekunden×200 (alloc_kb sonst verfälscht, Mess-Werkzeug) + Test SystemBudget/CsvRow; an Leistungsprüfer.
- 7.12. 05:59 UTC: PR #23 df38221: Auflage umgesetzt (Vorbelegung s×300×1,1+64, auch _measure/_measureExtra; Test SystemBudgetCsv), dazu Doku L1b, main-Merge #26, Messkopf 33398b4. Endfreigabe wartet auf Code-QS-Lauf df38221 (neuer Code 33398b4 mitprüfen).
- 7.12. 06:06 UTC Runde: main 48961c07 unverändert. Entscheidung PR #6 (Waffen): Merge nach main erst, wenn Makarov/Malorian/Rainier freigegeben oder aus dem PR genommen bzw. im Spiel nicht auswählbar (Liste G: keine gesperrten Teile in main); winchester1867 ebenso. Code-QS prüft #6 noch.
- 7.12. 06:14 UTC: Lord 06:08 (Berlin 07:08) Frage Blutmond im Master → fehlte weitgehend. Nachtrag 10g geschrieben (docs/nachtraege/MASTER_v18_NACHTRAG_BLUTMOND_7-12.md, 8751d3ed), an Spiel-Thread. Lord-Pflicht Hordennacht 144 FPS (L8, Leistungsprüfer) übernommen; Entscheidungskarte an Lord: 10d insgesamt 144 statt 143? Bis dahin L8 144, Rest 143. PR #23 Kopf be4b5e4 (+04004c8 Doku) wartet auf Code-QS. LP-5 P1 GC-Ursache beim Spiel-Thread.
- 7.12. 06:16 UTC: Master-Nachträge auf spiel-0.42 geprüft: Leistung d84f5b27 (10e, 13d), 10g Blutmond ddd28e3f (Kapitel + Änderungsliste), BOARD BM-01..06. Kommt mit 0.42 nach main.
- 7.12. 06:16 UTC: Bau/Welt 0.42 Bruchgeometrie (spiel-0.42 bc2d5db) GESPERRT: P1 Stahlbeton-Bewehrung S4 über Blockhülle (Test meldet trotzdem 0 außerhalb → Test fehlerhaft, Code-QS soll Prüfung mitprüfen), P1 Ziegel-Lappen S4 über Fassade; P2 Holzsplitter, Liste P fehlt. B41-4 bleibt offen.
- 7.12. 06:23 UTC: Code-QS 0.42 RebarTest (a1b2262) P1: Test prüft nur achsparallelen 1-m-Würfel; Rebar läuft in Welt-Achsen im AABB + 3 cm Überstand ohne SDF-Prüfung → Spielweg (gedrehte Teile, Formblöcke Rot4) ragt raus. Soll: Test mit gedrehten Kästen/Formblöcken, Eckpunkte gegen ShapeSdf ≤2 mm, Stäbe in Teil-Lage, Verlängerung kappen. Code-QS meldet direkt an Spiel-Thread.
- 7.12. 06:24 UTC: PR #23 be4b5e46 ENDFREIGABE (Code-QS 120/120, Auflage Vorbelegung + Test erfüllt, mergeable clean). Merge nur be4b5e46 durch Spiel-Thread.
- 7.12. 06:25 UTC: Leistungsprüfer P zu PR #25 (7f3677b) FREI (L1 600 s: Ø 204,6 FPS, p99 5,43 ms, KI 0,233/0,693). Endfreigabe #25 weiter offen: Bild R2 gesperrt, Code-QS für 7f3677b nötig. BOARD-Konflikt nur Doku.
- 7.12. 06:28 UTC: main 6318bdf1 = Merge PR #23, Baum identisch mit be4b5e46 – geprüft OK.
- 7.12. 06:29 UTC: Bild-QS VFX-Stumpf-MH R1 UNGEPRÜFT (Liste P + M fehlen), vorab P1 Halsstumpf weiße Platte, Beinkappe flache Zielscheibe; Backen der 8 Figuren gesperrt. Bild-QS bis 20:27 UTC ohne Nachrichten → Befunde in qs/BILD_QS_BEFUNDE.md lesen.
- 7.12. 06:35 UTC: PR #27 Beute als Daten 61bbb7a Code FREI (121/121, R-L2 0 Abweichungen). Endfreigabe nach GroupOf-Wörterbuch/Weight-Cache (Lord-Dauerregel Leistung, LP-5) + Abschnitt Leistung; an Game Designer.
- 7.12. 06:36 UTC: PR #27 f7f4c8a: GroupOf-Wörterbuch + Gewicht-Cache (3,09 µs/1.937 B → 0,50 µs/245 B je Kiste), SPIELREGELN §5 Leistung. Endfreigabe wartet auf Code-QS f7f4c8a.
- 7.12. 06:47 UTC: spiel-0.42 d8d319f2 main eingemischt (Main.cs AllocProbe+SysTime), 130/130. Bruch R2 bilder/M2-0.42-bruch-r2 an Bau/Welt, Bild, Code-QS (Bild-QS antwortet über BILD_QS_BEFUNDE.md).
- 7.12. 06:48 UTC: Bau/Welt Bruch R2 (d8d319f2): Stahlbeton FREI (Bau), Ziegel GESPERRT P1 (facettierter Klumpen statt Stufen je Stein), Holzsplitter P2. Bild-QS + Code-QS (RebarTest) ausstehend.
- 7.12. 06:48 UTC: PR #8 1891767 Code FREI (127/127, Strahltest). Auflage: kommt #25 zuerst, AttackCd-Fassung aus #25. Endfreigabe weiter nach Bild R6 (+ Liste P).
- 7.12. 06:48 UTC: Bild-QS Bruch R2 GESPERRT: P1 Holz S4 Sägezahnreihe, P1 Stahlbeton S4 Rastertreppe am Bruchrand + Milchglas-Bruchfläche; P2 Holzmaserung (TA). Strengere Sicht: Stahlbeton trotz Bau-FREI gesperrt. B41-4/B41-5 offen.
- 7.12. 06:51 UTC: Bild-QS VFX-Stumpf-MH R2 GESPERRT (formal komplett): P1 Fleisch satinglänzend ohne Fasern, P1 Hals Untersicht glatte Kuppel mit getreppter Saumkante. Backen bleibt gesperrt.
- 7.12. 07:01 UTC: PR #27 f7f4c8a8 ENDFREIGABE (Code-QS 122/122, R-L2 0 Abw., Liste P erfüllt). Merge nur f7f4c8a8.
- 7.12. 07:04 UTC: main 9ed7836f = Merge 6318bdf1 + PR #27 f7f4c8a8, Baum = saubere Zusammenführung (merge-tree) – geprüft OK.
- 7.12. 07:12 UTC: Bild-QS VFX-Stumpf-MH R3 GESPERRT, nur noch P1 Hals-Untersicht Ei-Kuppel mit Treppenfacetten (zerrissener Rand in Geometrie nötig); danach Backen aus Bildsicht frei (Endfreigabe Ober-QS bleibt nötig).
- 7.12. 07:21 UTC: Entscheidung PR #25 (bbe5cf6) Kreisabhängigkeit VAT-Satz: technischer Merge zulässig unter Auflagen: (1) kein Rückschritt mit altem Satz, fehlende Clips → alter Ablauf, Test; (2) Godot-Vergleichsbilder main vs bbe5cf6 liegend/fallend, Bild-QS prüft nur Rückschritt (BILD_QS_BEFUNDE.md); (3) BOARD/UEBERGABE „10f Bildabnahme offen“; (4) Code-QS bbe5cf6. Keine Bildfreigabe der Trefferreaktion (R3 nach Backen).
- 7.12. 07:27 UTC: Code-QS 0.42 8bf964e GESPERRT (134/134): Bewehrung erledigt (0 von 3.696 Netzen außerhalb), P1 Test Ziegel/Holz nur Einheitswürfel + keine Lappen-Netzprüfung; Ziegel-Bruchnetz 139/191 ms je Netz. Ober-QS: läuft das auf dem Hauptfaden → P1 (Liste P, Budget), im Hintergrund P2 mit Messwert Explosion 20 Blöcke.
- 7.12. 07:31 UTC: PR #25 0d70779 Auflagen: (1) ReactClipFallback-Test 160/0 Ruheposen, (2) Vergleich bilder/KI-Trefferreaktion/merge_vergleich selbst gesehen: keine T-/Ruhepose, Leichen gleich (0,3 % Schattenrand), neu nur lebend Gefallener liegend → kein Rückschritt; Bild-QS kann über BILD_QS_BEFUNDE.md widersprechen, (3) BOARD M1-16c/UEBERGABE Wortlaut. Offen: (4) Code-QS 0d70779 → dann Merge-Freigabe (technisch, ohne Bildfreigabe 10f).
- 7.12. 07:35 UTC: Lord 07:32 UTC Regel Referenz 7 Days (selbst suchen, „in diese Richtung, nur realistischer“) → Prüfliste A Pflicht (Referenz im QS_CHECK, sonst ungeprüft), Master-Nachtrag docs/nachtraege/MASTER_v18_NACHTRAG_REFERENZ_7-12.md an Spiel-Thread; Bild-QS + Bau/Welt informiert.
- 7.12. 07:34 UTC Runde: main 9ed7836f unverändert. Bild-QS (BILD_QS_BEFUNDE 07:31): PR #25 Merge-Vergleich FREI, kein Rückschritt. #25 wartet nur noch auf Code-QS 0d70779.
- 7.12. 07:38 UTC: TA: Lords 13 Referenzbilder (referenz/optik_7days, LIESMICH R1–R8). Optik-Ziele R1–R8 in Master-Nachtrag Referenz (404dd4ef, 04a/13d), Regel fremde Spielbilder nur intern (Prüfliste A P1), Discord-Thread angewiesen referenz/ + konzeptgrafiken/referenz_lord auszuschließen. An TA + Spiel-Thread.
- 7.12. 07:37 UTC: Discord bestätigt: nur gemeldete Pfade, referenz/ + konzeptgrafiken/referenz_lord ausgeschlossen. Lord-Ausnahmen ohne Endfreigabe: betatest/ als „[Betatest – ungeprüft]“, Leistungstest-Bilder (TA/Leistungsprüfer) als „[Leistungstest – ungeprüft]“, ohne Fremdspiel-Inhalte.
- 7.12. 07:41 UTC: PR #30 Ducktempo 1,3 m/s 007b054b ENDFREIGABE (Code-QS 123/123, Rauchtest ok, Liste P, mit Animations-Regie abgestimmt). Merge nur 007b054b.
- 7.12. 07:54 UTC: PR #25 0d707792 MERGE-FREIGABE (technisch, ohne Bildfreigabe 10f): Auflagen 1–4 erfüllt (Code-QS 130/130, Fallback 0 Ruheposen, Bild-QS kein Rückschritt, BOARD-Vermerk). An Spiel-Thread + Gegner-KI.
- 7.12. 07:55 UTC: main e7244472 = Merge 9ed7836f + PR #30 007b054b, Baum = saubere Zusammenführung – geprüft OK. #25 Merge-Freigabe gegeben, Merge ausstehend.
- 7.12. 07:59 UTC: VFX-Stumpf-MH R5 Bild FREI (P2 Kontur, Halshaut), M/A/Durchsicht ok. Endfreigabe Backen GESPERRT bis Leistungsprüfer-Urteil: LOD0 37.741 / LOD1 7.889 Dreiecke vs Budget 15k/4k (Liste B/P) – gemeinsamer Körper aller 8 MH-Figuren (Masse L1/L8). Vorschlag an VFX: Lappen nur LOD0.
- 7.12. 07:59 UTC: Bau/Welt TA Boden R4 (TA-boden-uebergaenge-3) + Zerstörung R4 (TA-zerstoerung-043) UNGEPRÜFT (Liste P + Referenz fehlen). Vorbefund Boden frei (Punktraster weg); Zerstörung P1 Holz S4 verschmiert, helle Fugen Ziegel-Bruchplatten.
- 7.12. 08:00 UTC: Leistungsprüfer Stumpf-MH R5: LOD0 37.741 FREI mit Auflage (nach Backen L1/L6 messen, GPU p99 >6,0/5,0 ms → LOD-Grenze), LOD1 7.889 P1 → Kappen/Lappen nur LOD0, LOD1 Quellnetz + einfache Kappe ≤4.500. Backen nach LOD1-Umbau (Bild 45 m, Durchsicht). An VFX.
- 7.12. 08:02 UTC: Bild-QS TA-boden-uebergaenge-3 FREI (P2 Leistung/Referenz), TA-zerstoerung-043 R4 GESPERRT (P1 Beton Tarnflecken, Ziegel Treppenbänder; Holz/Stahl/Blech frei). Entscheidung Übergang: Folgerunden, die vor 06:00/07:34 begonnen haben → fehlende Liste P/Referenz = P2, nicht ungeprüft (Prüfliste A ergänzt). Bau/Welt um formales Urteil Boden R4 gebeten. Zerstörung R4 gesperrt (strengere Sicht, P1 beider QS).
- 7.12. 08:03 UTC: ENDFREIGABE TA-Bodenübergänge R2 (TA-boden-uebergaenge-2: Wald↔Wiese, Aue↔Wiese, Wiese↔Ödland) + R4 (TA-boden-uebergaenge-3: Bergwald↔Hochgebirge, Buchenwald↔Wiese); Bild-QS + Bau/Welt frei; P2 Liste P, Referenz, Aue-Bild, echte Weltgrenze. An Discord + TA. Zerstörung R4 gesperrt (4 P1).
- 7.12. 08:05 UTC: POI R3 (bilder/poi-v1-r3, 7c8b59c, PR #18 88/88) an Fach-QS. Master-Nachtrag POI-Gestaltung 01d (624ac214) an Spiel-Thread; Abnahme je Gebäudeart ≥3 Seed-Varianten, kein Quader.
- 7.12. 08:01 UTC: Bau/Welt POI R3 GESPERRT: P1 Durchsicht Tankstelle (Kioskdecke von unten durchsichtig, pfosten_unten). P2 Geländer T-Pfosten, schwarze Fenster, Liste P, Referenz.
