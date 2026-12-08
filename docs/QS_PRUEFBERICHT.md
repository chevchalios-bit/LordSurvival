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

## Offen (Stand 8.12. 10:00 Berlin)
**main 67043e3b** geprüft (0.42 0339c91e, #33, #34, #35, #29, Version, Master 8e5cf362, J/K/L c98e5a13, #38 56730413, M 12a5a48d, master-812c 4097d224, #39 5b69b57d, #37 63b1a7db, #8 bee9eb48, #41 e3b7bfb7, #40 cb8b6828, #42 3deb3d6b, #36 28409fb0, LP-11 7d4522a7).

- PR #8 (bee9eb48) und #41 (e3b7bfb7) ENDFREI 8.12. 11:45, Reihenfolge #8 → #41; #36/35cb6836 danach.
- PR #37 (63b1a7db) ENDFREI 8.12. 11:33; Auflage GameDesignTest R-Z1–R-Z3.
- PR #40 Gegner-KI (cb8b6828): fachlich frei, wartet Code-QS-Volllauf.
- PR #38 (56730413) und #39 (21e94206) ENDFREI 8.12. 11:10 Berlin; #38 zuerst, #39 Kopf 5b69b57d endfrei (Delta leer).
- claude/abschalten-812 (Nachtrag I Code): Volllauf läuft.
- Game-Designer-Patch R-E1/R-X (Option Hordenzombies je Spieler): wartet auf #36. BOARD M4-10 (P1 Beute nach UL), M4-11/12 (P2).
- PR #18 POI: zuerst vor #17 (3.0 danach eingefroren); Endfreigabe nach 0a, Code/Bau-Welt/Maßstab, Bilder ohne Grundplatte (H).
- PR #28 VFX: Code frei, zurückgestellt (Gore pausiert). PR #11 TA, #14, #10, #12, #6: unverändert (siehe Archiv).
- G6 nicht erfüllt: L8-Ersatz 150 erreicht, Max 19,7 ms, volle L8 fehlt. P2: Buchenwald-Zielbild 04c eingrenzen; M-40; B42-1 Ziegelbruch 7,3 %.

## Verlauf ab 8.12. 10:00 Berlin

- 8.12. 11:10 Berlin: main 1191ec4f = merge-tree(1b5f520d, c98e5a13) Baum e922dee0, OK. ENDFREIGABE PR #38 LP-10 Median aus 3 (56730413; Code-QS frei, 10d/10e, BOARD LP-10 behoben) und PR #39 Prüfregel R, L9/L10 (21e94206; Code-QS frei 5c71a853 157/157; Delta 21e94206 selbst geprüft: LS_MESSBILD=ohne_fps blendet nur die FPS-Anzeige in Messbildern aus, ohne Variable unverändert). Reihenfolge #38 → #39; der durch die Konfliktlösung entstehende #39-Kopf braucht neue Freigabe.
- 8.12. 11:15 Berlin: PR #40 Gegner-KI (236ecf60) GESPERRT. P1 25-m-Ausnahme widerspricht 10g/Nachtrag I. P1 Doppelarbeit mit abschalten-812 (Spiel-Thread) und R-E1 (Game Designer), nur eine Umsetzung je Punkt. P1 Option-Standard 64 → 150 (10g-Stufenleiter unverändert, Prüfliste L). QS_CHECK mit 0a fehlt.
- 8.12. 11:12 Berlin: Lord 10:09: Option Hordenzombies je Spieler Standard 64, Höchstwert 200 → Nachtrag L ergänzt (Spiel-Thread trägt in v18 ein). #40 Auflage P1-3 geändert: Standard 64 ok, Stufen bis 200, Anzeige des AliveMax-Deckels 150. P1-1 (25-m-Ausnahme) und QS_CHECK 0a bleiben.
- 8.12. 11:13 Berlin: Lord korrigiert Höchstwert 200 → 150. Nachtrag L angepasst; #40 erfüllt P1-3 damit (Standard 64, Stufen bis 150).
- 8.12. 11:15 Berlin: UI-PR #41 (418a9aa, Reglergrenzen + Infotafel): bei Bild-QS (Fassung 2 ui/einstellungen/hordenzahl) und Code-QS. #40 Kopf 08f6aa8 Standard muss Index 8 (64) sein.
- 8.12. 11:17 Berlin: ENDFREIGABE master-812c 4097d224 (enthält 5f3e199f 04c Buchenwald nur Wald/Vegetation, Zielbild 04a; 10g/12 Option 64/150 nach Nachtrag L 4927cdde; txt+docx geprüft). Ersetzt 12a5a48d als zu mergenden Stand. abschalten-812 gestoppt.
- 8.12. 11:20 Berlin: main 43edbda0 geprüft: 751d86c2 = merge-tree(1191ec4f, 56730413) OK, 43edbda0 = merge-tree(751d86c2, 12a5a48d) OK, keine fremden Commits.
- 8.12. 11:22 Berlin: ENDFREIGABE PR #39 Kopf 5b69b57d. Baum c88471c0 = merge-tree(21e94206, main 43edbda0), also ohne eigenes Konfliktdelta. RucklerGrenzen, ZombieCpuBenchmark und MessstreckeWege grün (Leistungsprüfer).
- 8.12. 11:25 Berlin: PR #8 bee9eb48 Axt Treffen: Ober-QS-P1 erledigt (Blatt am Fadenkreuz, keine Schnittkante Ich-Sicht). P2: linke Hand angeschnitten, Handgelenk 45°, Axt-Ruhe (Ruheclip Regie), Faust-Ruhe, linke Hand Durchziehen leicht offen. Wartet Bild-QS + Code-QS, dann Bündel mit #36/35cb6836.
- 8.12. 11:26 Berlin: Bild-QS 09:22: #8 Nahkampf (Faust/Rohr/Machete 0b9b8edd, Axt bee9eb48) FREI Grundgerüst; P2 Rohr/Machete Schlagrichtung, Axt-Seitenansicht Hände-Klumpen. #8 wartet nur Code-QS.
- 8.12. 11:27 Berlin: main 42d4394d geprüft: 72f09cf3 = merge-tree(43edbda0, 4097d224) OK, 42d4394d = merge-tree(72f09cf3, 5b69b57d) OK, keine fremden Commits.
- 8.12. 11:28 Berlin: Leistungsprüfer: #40 P FREI (PC, Hoch, mit grj5i0 N24: Blutmond 400 p99 5,51/Max 8,87; 600 p99 6,44/Max 10,66; Hordenstart 400 p99 5,45; R ruckelfrei). AliveMax bleibt 150 (Planbudget ohne Zerstörung/Fallen/Geschütze). N24 Schatten P frei mit Auflage Bildvergleich. LP-11 P1 (Autosicherung 14 MB → Gen1 18–21 ms) beim Spiel-Thread; Shader-Vorladen ohne Wirkung.
- 8.12. 11:30 Berlin: UI #41 e3b7bfb Bild-QS FREI; Wortrisse nur bei verkleinerter Oberfläche unter 1080p (schrift_vergleich.png, 1080p/1440p sauber, selbst gesehen) → P2 UI „Schrift unter 1080p“. Textprüfbilder künftig 2560×1440. Wartet Code-QS.
- 8.12. 11:31 Berlin: PR #37 63b1a7db Code-QS FREI 157/157 (LegacyHp getestet). Wartet Game Designer R-Z1–R-Z3, dann ENDFREIGABE.
- 8.12. 11:33 Berlin: ENDFREIGABE PR #37 Haltbarkeit/Blockschaden nach Vorbild, genau 63b1a7db (Code-QS 157/157, Game Designer R-Z1–R-Z3 abgenommen, Nachtrag C beide Seiten, merge-tree mit main 42d4394d konfliktfrei). Auflage: GameDesignTest R-Z1–R-Z3 nach Merge (Game Designer).
- 8.12. 11:36 Berlin: PR #40 cb8b6828: P1-1 erledigt (RestRegulars ohne Ausnahme, Test 400/400 inkl. Jäger), Standard 64/Max 150 nach Lord, QS_CHECK mit 0a da (qs/Gegner-KI-PR40). Leistung frei. #40 + #41 zusammen konfliktfrei mit main. Ober-QS fachlich frei; ENDFREIGABE nach Code-QS-Volllauf auf cb8b6828 (Volllauf bisher nur 08f6aa82). P2: Testkommentar „Standard 150“ veraltet.
- 8.12. 11:37 Berlin: LP-11 Sicherung ohne Ruckler (Spiel-Thread, claude/sicherung-lp11 7d4522a7): Leistung FREI (L9 PC Max 18,09 → 11,07 ms, R ruckelfrei, Gen1 weg). Wartet Code-QS + QS_CHECK 0a. PR #42 Messfahrt Wasser/Vergleichsbild (0017b983): wartet Code-QS.
- 8.12. 11:39 Berlin: Game Designer qjafv4 8964b083 (G4 1/2/5, Beute nach UL 19 Kistenarten, 173/173, QS_CHECK game_design/QS_CHECK_R-E1_R-X_M4-10.md): wartet Code-QS. P1: Einstellungsliste Hordenzombies Standard 150 → 64 (Lord 09:09).
- 8.12. 11:40 Berlin: qjafv4 28409fb0: P1 Standard 64 behoben (nur Datendatei, GameDesignTest 26/26). Wartet Code-QS.
- 8.12. 11:45 Berlin: main 15a39899 = merge-tree(42d4394d, 63b1a7db) OK. ENDFREIGABE PR #8 Waffen W1 genau bee9eb48 (Makarov R3, Faust/Rohr/Machete, Axt; Bild-QS + Ober-QS frei, Code-QS 169/169 im gemeinsamen Lauf #8+#41, Leistung Rig <0,12 ms 0 B) und PR #41 UI genau e3b7bfb7 (Reglergrenzen, Maus-Info, SpacingSpace 1). Discord: Makarov-R3- und Nahkampf-Bilder gemeldet. P2 offen laut Einträgen 11:25/11:26 und Makarov 09:25.
- 8.12. 11:50 Berlin: Discord gesendet (Ober-QS selbst, Stapel 1045): Makarov 311–315 (ID 1579793815433117739), Nahkampf 316–319 (1579793829446295574), UI-Regler 320 (1579793839714214019).
- 8.12. 11:55 Berlin: main 41442c65 geprüft: f08ab116 = merge-tree(15a39899, bee9eb48) OK, 41442c65 = merge-tree(f08ab116, e3b7bfb7) OK. Nächster Stand: claude/makarov-herkunft 638611d7 (#36 28409fb0 + Magazin 35cb6836) folgt mit QS_CHECK.
- 8.12. 12:00 Berlin: Code-QS gemeinsamer Lauf 178/178 FREI. ENDFREIGABE PR #40 Gegner-KI genau cb8b6828 (Nachtrag I/L, Leistung frei, Bild-Regler über #41), PR #42 Messfahrt Wasser genau 3deb3d6b (nur Messlauf), PR #36 Game Designer genau 28409fb0 (R-E1, R-X1–3, M4-10 Beute nach UL; QS_CHECK 0a mit UL-Einträgen; Zombie-Beutel Platzhalter-Kasten, Modell Asset-Thread). Kette main 41442c65 → #40 → #42 → #36 konfliktfrei. P2 Game Designer: Test für Xp-Rückfall aus Kills. Magazinstand 35cb6836 (in makarov-herkunft 638611d7) wartet auf eigene Code-QS. LP-11 wartet Code-QS.
- 8.12. 12:02 Berlin: main a35a50d5 geprüft (ceb9cc12/#40, 34a4d660/#42, a35a50d5/#36 je merge-tree OK). Magazinstand einzeln claude/magazinstand 53079351 (QS_CHECK qs/W1-magazinstand/), wartet Code-QS; LP-11 wartet Code-QS. Game Designer: Xp-Rückfalltest als Patch, kommt mit R-Z1–3 als neuer PR.
- 8.12. 12:08 Berlin: TA Zerstörung R6 Ziegel (TA-zerstoerung-045, f6e069b, Endoptik): GESPERRT. P1 Reihenbänder R5 erledigt (Fugenkarte). Neu P1 schwebendes Bruchstück (s3), P1 papierdünne Splitterdreiecke an Bruchkanten; P2 Ziegelmaßstab Bruchkörper Krone, Laibung größer, Hohlraum Überhang. Beton bleibt R5.
- 8.12. 12:10 Berlin: R6-P1-1/P1-2 = Fracture-Geometrie → Spiel-Thread (nach Grundgerüst). P2-1/P2-2 TA nächste Endoptik-Runde.
- 8.12. 12:12 Berlin: ENDFREIGABE LP-11 Sicherung ohne Ruckler genau 7d4522a7 (Code-QS 171/171, Leistung frei, Master-Abgleich 10d/10e/13b; konfliktfrei mit main). P3: Test Abbruch mitten im Schreiben. #42 27090f5b nicht nötig (3deb3d6b schon auf main).
- 8.12. 12:15 Berlin: main 67043e3b = merge-tree(a35a50d5, 7d4522a7) OK. claude/sicherung-abbruch cd74d865 (SaveAbortTest, nur Test + 3 .uid) wartet Code-QS.
- 8.12. 12:16 Berlin: PR #43 Waffen-Designer (8470d754, HitRay überspringt abgeschaltete Zombies, Nachtrag I, 180/180): wartet Code-QS.
- 8.12. 12:20 Berlin: Maßstab: POI-Garagenrampe 0750e80d FREI, P2 M-41 (0,5 m auf 1 m ≈27°, für Fahrzeuge über 2 Zellen strecken). Teil #18, Bilder R4 ausstehend.
- 8.12. 12:25 Berlin: ENDFREIGABE Magazinstand claude/magazinstand genau 53079351 (Code-QS 181/181, 13b, konfliktfrei mit main 67043e3b). P2: beim Laden Patronen auf Magazingröße begrenzen. #18 0750e80d add/add-Konflikt BloodMoonTests.cs.uid (POI löst).
- 8.12. 12:27 Berlin: claude/magazin-grenze 74dc432b (P2 Patronen 0..Magazin, RoundsSaveTest, 3 .uid) wartet Code-QS. Achtung: cd74d865 bringt dieselben 3 .uid mit, beim Merge auf gleichen Inhalt prüfen.
- 8.12. 12:32 Berlin: PR #44 Game Designer (R-Z1–3, R-X1 Altstand-Test, Grafikteil Einstellungsliste → docs/GRAFIKOPTIONEN.md, 186/186) wartet Code-QS. Squash gewünscht: Prüfung dann über Baum-Gleichheit (Squash-Baum = merge-tree(main, freigegebener Kopf)).
- 8.12. 12:38 Berlin: ENDFREIGABE SaveAbortTest claude/sicherung-abbruch genau cd74d865 (Code-QS 182/182, P3 LP-11 erledigt; konfliktfrei mit main und mit magazin-grenze 74dc432b).
- 8.12. 12:52 Berlin: ENDFREIGABE (Code-QS 188/188, Kette konfliktfrei auf main 67043e3b): magazin-grenze genau 74dc432b, PR #43 genau 8470d754 (HitRay überspringt Abgeschaltete, Nachtrag I), PR #44 genau ad405fe8 (R-Z1–3, PlayerXp.FromLegacy + Test, Grafikteil; Squash erlaubt, Baum muss gleich sein). P2 (statt P3): R-E1-Grafiktest überspringt still, solange docs/GRAFIKOPTIONEN.md fehlt (fehlt auf main) – sobald TA-Datei auf main, muss Fehlen rot sein (Sperrklinke, kein stilles Überspringen).
- 8.12. 13:00 Berlin: PR #18 POI 7bb77076: Code-QS FREI (182/182, alte Welten bit-gleich, ls-gen-3.0 eingefroren). ENDFREIGABE erst nach Bildern R4 (je Art 3 Seeds, ohne Grundplatte) mit Bild-, Bau/Welt-QS und Maßstab.
- 8.12. 13:05 Berlin: Bau/Welt R48: TA Ziegel-Shader R6 fachlich FREI; Bruchgeometrie (Spiel, R44) GESPERRT (facettierte Schollen, schwebende Lappen S4) – deckt sich mit Ober-QS P1-1/P1-2. P2 Bild „nah“ aus ~9 m, Fugenkarte 90 %.
- 8.12. 14:05 Berlin: Bau/Welt R49: TA R5 Holz fachlich FREI (P2 Lochränder, frisches Holz flach); Beton GESPERRT (P1 flache Tarnflecken ohne Tiefe). Entscheidung Ober-QS: Oberflächenausbrüche Beton per Fracture beim Spiel-Thread, BOARD nach Grundgerüst (mit R6-Ziegel-P1). Zerstörung gesamt erst endfrei, wenn alle drei Baustoffe frei. #18 R4: nur QS_CHECK, Bilder fehlen.
