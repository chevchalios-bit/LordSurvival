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

## Offen (Stand 9.12. 14:35 Berlin, sparsam)
- main eb0354c5 geprüft (#74 Weltrand, #79 Haus-Kennung). Discord nächste 421.
- Lord-Karte Bett 2×2 (Vorbild bed02) oder 2×3; bett_doppel R5b Endfreigabe zurückgestellt (Discord 420 bleibt).
- Nachtrag S11 Möbelraster / Liste M-Raster: Maßstab baut masstab/MOEBEL_RASTER.md + Neuprüfung aller moebel_muster; Unterschrank B 1,00 (P1), Tiefe/Höhe realistisch.
- Nachtrag S12 Räume passen zum Haus (BAUANLEITUNG §8), Liste S-Grundriss.
- #77 Asphalt 15ab42de GESPERRT 5 P1 (Ton, Körnung, Gras auf Fahrbahn, Schlaglöcher geglättet, Vorher/Nachher fehlt); P Tageslauf 10.12.
- Möbel R5 Küche/Esstisch/Kühlschrank GESPERRT (Bild-QS, aufgemalte Kanten), neu nach Raster.
- Musterhaus R1j: OG neu (g9tovz 0bf87f00), Einrichtung R1b 309d78ca Maßstab FREI; Auflagen #63 + ErdFleck auf main, Figur in jedem Bild.
- S-Straße R3b, #70 Rest-P2, LP-17 Startfreeze, Nachtlauf 10.12. 3 Uhr Auflagen, Tageslauf 10.12. (FarRing-GPU, VRAM #79, #77).

## Verlauf ab 9.12. 14:35 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_9-12-1235_bis_1435.md)
- 9.12. 14:35 Berlin: ENDFREIGABE PR #80 Möbelraster (Doku, 4cdc96ca, MOEBEL_RASTER.md + MASSSTAB 3.3), Bettzeile vorbehaltlich Lord. M-47 P1 Neuprüfung: k_* B 0,80→1,00, Eck 0,80→1,00, regal_1/2/3 B 1,07–1,13→1,00, waschbecken 1,22→≤1,02/2,00, schrank_gross H 2,27→≤2,02 → Einbau gesperrt bis Nacharbeit. Rasterkonform: bett_doppel (2×2), badewanne, esstisch, Schreibtische, Sofas, Stühle, Tische, Kühlschrank, Öfen, Kisten, Lampen.
- 9.12. 14:35 Berlin: Lord Karte: Doppelbett 2×2 wie Vorbild → bett_doppel R5b ENDFREIGABE wieder gültig (Discord 420 bleibt korrekt). S11/M-Raster angepasst.
- 9.12. 14:40 Berlin: main 1e912568 = eb0354c5 + #80 4cdc96ca geprüft (merge-tree s.o.). Bett-Auflage erledigt (Lord 2×2).
- 9.12. 14:41 Berlin: Bild-QS esstisch + kuehlschrank_alt R5b FREI (P2 flache Abplatzer, wolkige Flecken). Endfreigabe wartet auf Verteiler-Antrag mit Bau/Welt-Beleg (Geometrie unverändert?) + Maßstab R5b. Küche weiter GESPERRT (+ M-47 Raster).
- 9.12. 14:42 Berlin: Lord 14:41 noch mehr Token sparen → keine Prüfrunden-Weckrufe, Sicherheitsnetz 3 h, max. 2–3 Bilder (Tafeln) je Abgabe, Runden bündeln; Liste P ergänzt, an alle Fach-QS + Lieferanten.
- 9.12. 14:43 Berlin: ENDFREIGABE esstisch + kuehlschrank_alt R5b (Bild-QS, Bau/Welt R69/R69c, Maßstab Raster 2×1/1×2×1 FREI; Lizenz esstisch Fab gratis, Kühlschrank eigen). Discord 421–422. Küche weiter GESPERRT.
- 9.12. 14:51 Berlin: ENDFREIGABE LP-17 Startruckler 2bb30422 (Code-QS FREI, Liste P vorläufig FREI Cloud, merge-tree gg. 1e912568 sauber). Auflage PC-Endbeleg Tageslauf 10.12. (≤13,99 ms Start, keine Physik-Zeitlupe), sonst Revert; Ladezeit 24,8 s angenommen, nicht steigern. P2 Physiktakt-Wiederherstellung robust.
- 9.12. 14:53 Berlin: main 81d607c3 = 1e912568 + LP-17 2bb30422 geprüft (s. merge-tree). P2-Stand lp17-physik-p2 b653cf35 wartet Code-QS.
- 9.12. 14:53 Berlin: ENDFREIGABE LP-17 P2 b653cf35 (Code-QS FREI, Basis 81d607c3, 3 Dateien). LP-17-PC-Auflage bleibt.
- 9.12. 14:54 Berlin: main c23f129a = 81d607c3 + LP-17 P2 b653cf35 geprüft.
- 9.12. 15:09 Berlin: #77 Asphalt R5 16bc0c57 eingegangen (2 Bilder nach Sparregel). Ober-QS-Blick 7D-Vergleich: Ton/Gras ok; nah glatt-gummiartig + Flicken-Polygone P2 bis Bild-QS. Spurrillen = Abhängigkeit Welt-Abstandskarte. An Bild-QS + Code-QS (GrassField, Blutmond-Zeittest einzeln). P-Nachmessung Tageslauf 10.12.
- 9.12. 15:10 Berlin: Bild-QS #77 R5 GESPERRT 1 P1 (Grasriss = grüner Schlauch/Band statt dunkler Riss mit Halmen); übrige P1 erledigt. P2 Brandfleck-Hof, Scherben-Flicken, gummiartig nah. An TA.
- 9.12. 15:12 Berlin: Code-QS #77 R5 GESPERRT P1 Delegat-Belegung GrassField.StrassenGras im Hauptfaden (LP-6-Rückschritt, ~50–150 KB/Zelle) → Fix + Test ≤1 KB/Zelle. Sonst grün (Hash30, Blutmond-600 einzeln p99 3,2). P2 RAM/VRAM Karten, Ladezeit GetImage. An TA.
- 9.12. 15:34 Berlin: #77 27017a0d: TA meldet Grasriss-P1 + Delegat-P1 behoben (Belegung 0 B/1433 Proben, 228/228). Bilder gebündelt mit CC0-Asphaltscan (Lord 15:17 „mehr nach Asphalt wie 7 Days“); Prüfung erst bei Abgabe.
- 9.12. 15:51 Berlin: Bau/Welt R69d: kueche (1,00), fernseher_roehre, sat_schuessel, zaehlerkasten FREI; klima_wand/_rost GESPERRT P1 Kollision max 11,31 cm; P2 Steigrohr Zählerkasten offen. Warten Bild-QS + Maßstab.
- 9.12. 15:52 Berlin: ENDFREIGABE kueche R5c (k_* 1,00, M-47 erledigt) + fernseher_roehre 1×1 (Bild-QS/Bau-Welt R69d/Maßstab FREI; Lizenz Fab gratis). Discord 423–424. GESPERRT: klima_wand/_rost (Bau/Welt Kollision 11,31 cm), sat_schuessel (Markenlogo), zaehlerkasten (DANGER-Aufkleber; QS_CHECK falsch „keine Schrift“). P2 Zählerkasten Steigrohr offen, Wetterkopf ≥3,5 m.
- 9.12. 16:00 Berlin: #77 R7 bc06d6e4 (Lord 15:17/15:42: Poly-Haven-CC0-Scans, Risse/Flicken/Schlaglöcher neu; Lizenz CC0 ok) an Bild-QS + Code-QS (inkl. P1-Fix 27017a0d). P Tageslauf 10.12.
- 9.12. 16:00 Berlin: Bild-QS #77 R7 FREI außer S10 UNGEPRÜFT (Höhen-/Schrägbild fehlt) → 1 Bild nachfordern. P2 Verguss Pinselstrich, Netzrisse gleichmäßig, Hof weich.
- 9.12. 16:04 Berlin: Code-QS #77 R7 bc06d6e4 FREI (P1 Delegat behoben, Hash/Ortshash gleich, Laden nur Ladephase, VRAM 8 MB). P2 Shader 4–6 textureGrad statt 2–4. Endfreigabe #77 wartet: S10-Bild + Liste-P-Beleg im Tageslauf 10.12. (R3 war P1 +0,184 ms gemessen → keine Freigabe mit Auflage).
- 9.12. 16:05 Berlin: #77 R7 bc06d6e4 Bild-QS komplett FREI (S10 ok; P2 Randsaum gleich breit, Sandbankett fehlt). Code-QS FREI. Endfreigabe wartet NUR auf Liste-P-Beleg Tageslauf 10.12. (Leistungsprüfer).
- 9.12. 16:08 Berlin: #77 58e01d35 (Shader-P2, 2 statt 4 Abfragen außerhalb Übergangsband) Code-QS FREI. Wartet: 1 Vorher/Nachher + Pixeldiff (Liste A, Bild-QS) und P-Tageslauf 10.12. auf 58e01d35.
- 9.12. 16:09 Berlin: #77 58e01d35 Liste A Vorher/Nachher Bild-QS FREI (kein Verlust). #77 jetzt Bild/Code komplett FREI auf 58e01d35; Endfreigabe NUR nach P-Beleg Tageslauf 10.12.
- 9.12. 16:10 Berlin: fernseher_roehre Endfreigabe ZURÜCKGESTELLT (Verteiler fand Typenschild „CRT TV“/Seriennr./VOLUME-CHANNEL-MENU, QS_CHECK hatte „keine Schrift“); Neubild zur Bild-QS, Discord 424 bleibt, Korrektur mit nächster Freigabe. Einbau als Platzhalter ok, Abnahmebilder erst mit neuem Modell. Waschbecken + Kinderbett bei Fach-QS.
- 9.12. 16:10 Berlin: waschbecken GESPERRT (Bild-QS Holz übersättigt/gemalt; Maßstab+Bau/Welt FREI). kinderbett GESPERRT (Maßstab Liegebreite 0,55 innen < 0,70; Bild/Bau FREI). An Verteiler.
- 9.12. 16:14 Berlin: Lord 16:12 Vollgas bis 17 Uhr (an Fach-QS). ENDFREIGABE PR #81 LEISTUNG.md (Doku, 89e40394): PC-Messregeln, Flächen-Shader A/B ≤+0,05 ms GPU (gilt ab jetzt auch für #77), Großbau-Budget, LP-17/18.
- 9.12. 16:14 Berlin: Lord 16:14: POI-Auswertungszahlen nur Richtwerte, Gestaltung nah am Vorbild entscheidet → Liste S-Richtwerte.
- 9.12. 16:15 Berlin: main 43468a47 = c23f129a + #81 89e40394 geprüft.
- 9.12. 16:16 Berlin: Lord Karte Geschosshöhe B: 4 Blöcke (3 licht + 1 Decke) → Nachtrag S13; Maßstab ändert MASSSTAB, POI-Designer baut Musterhaus um.
- 9.12. 16:16 Berlin: Lord 16:16: Geschosshöhe darf je Haus variieren, 4 Blöcke Regelfall → S13 angepasst.
- 9.12. 16:17 Berlin: Lord 16:16/16:17: Geschosshöhe variabel nach Stil, für alle Gebäudearten → S13 ergänzt. ENDFREIGABE PR #82 MASSSTAB 3.6 (a8a80919, Doku). M-48 Umbau Musterhaus/POIs offen.
- 9.12. 16:18 Berlin: main 0e497722 = 43468a47 + #82 a8a80919 geprüft.
- 9.12. 16:23 Berlin: #77 R8 22c75286: Code-QS Delta FREI (Rauschen +≤3 wr() nah, Tageslauf). Bild-QS GESPERRT P1 Verguss unverändert breit/verwischt trotz „behoben“; Netzrisse/Schlagloch/Bankett FREI; P2 Bankett gleichförmig. TA: beheben oder Verguss auf R7 zurück.
- 9.12. 16:47 Berlin: #77 R9 ed518d1e: Code-QS FREI (+4 wr nah seit R7, Tageslauf). Bild-QS GESPERRT P1 Rissflanke Perlenkette/Stempeltakt; Bankett UNGEPRÜFT (Nahbild fehlt); P2 Rissinneres flach, Schulter unsichtbar.
- 9.12. 16:51 Berlin: ENDFREIGABE kinderbett R2 (Maßstab/Bau-Welt R69f/Bild-QS FREI; Lizenz Fab gratis Megascans). Discord 425. P2 Kopfteil Gegenlicht dunkel.
- 9.12. 17:00 Berlin: Vollgas vorbei, wieder sparsam (Fach-QS wussten es seit 16:13). Discord nächste 426.
- 9.12. 17:03 Berlin: #77 R10 48431fae Bild-QS GESPERRT neuer P1 Sinus-Nebenriss (Rückschritt); Perlenkette + Bankett nah FREI; P2 Rechteckblock am Rissstoß, Hauptriss weich. Code-QS Delta offen.
- 9.12. 17:03 Berlin: Code-QS #77 R10 GESPERRT P1 Vorzeichen-Kanal asph_a.png R: 31.696 0↔255-Sprünge → Phantomrisse (vermutlich = Sinus-Nebenriss Bild-QS). Abhilfe: R ohne Vorzeichen + Supersampling/feinere Karte; Bild mittel/fern Pflicht.
- 9.12. 17:17 Berlin: ENDFREIGABE waschbecken R2 (Bild-QS FREI, Geometrie/Kollision unverändert → Maßstab + Bau/Welt R69e gelten; CC BY 4.0 jimbogies → LIZENZEN.md Auflage). Discord 426. Möbel R5 komplett frei; offen sat_schuessel, zaehlerkasten, klima_wand, fernseher Neubild.
- 9.12. 17:23 Berlin: ENDFREIGABE klima_wand, klima_wand_rost (CC0), sat_schuessel, zaehlerkasten (Fab gratis) – Bild-QS/Bau-Welt R69g/Maßstab FREI. Discord 427 (Tafel). GESPERRT: spiegel_blind (Bau/Welt p95 2,12 cm), fernseher_roehre (Bild-QS Emblem-Verdacht).
- 9.12. 17:34 Berlin: ENDFREIGABE spiegel_blind (Maßstab, Bild-QS, Bau/Welt R69h FREI; CC BY 4.0 MOJackal → LIZENZEN). Discord 428. Möbelpaket R5 komplett; nur fernseher_roehre offen (Emblem).
- 9.12. 17:34 Berlin: fernseher_roehre Neubild Bild-QS FREI (nur Piktogramme) + Bau/Welt R69g + Maßstab 1×1 → ENDFREIGABE wieder gültig (Discord 424 bleibt korrekt). Musterhaus-Paket R5 komplett endfreigegeben.
- 9.12. 17:45 Berlin: ENDFREIGABE regal_1/2/3 auf 1,00 (M-47; Maßstab, Bau/Welt R69i, Bild-QS FREI). Auflage: QS_CHECK-Maßzeilen regal_1/2 tauschen (glb/Bild richtig). P2 regal_1 Rückseite an Wand im Musterhaus belegen. Discord 429. M-47 offen nur schrank_gross.
- 9.12. 17:52 Berlin: ENDFREIGABE schrank_gross (H 2,00, 2×2×1; Maßstab/Bau-Welt R69j/Bild-QS FREI). M-47 vollständig erledigt. P2 Schrank zu edel. Discord 430.
- 9.12. 18:05 Berlin: ENDFREIGABE PR #83 Aktualisieren.bat (91eef15d, nur bat +17/−11, merge-tree gegen main 0e497722 sauber). Nichts wird gelöscht, lokale Änderungen landen im Stash. Auflage: nach erstem Lauf auf Lords PC `git stash list` prüfen und Lord den Rückweg (`git stash pop`) nennen. P2: Zeilenumbruch vor echo, falls .git/info/exclude ohne Newline endet.
- 9.12. 18:01 Berlin: main d8eb5715 (#83) per merge-tree geprüft = 0e497722 + 91eef15d, nur Aktualisieren.bat, kein Beifang. Auflage über Koordinator an „Aktualisieren am PC reparieren“.
- 9.12. 18:03 Berlin: ENDFREIGABE PR #84 (302b9140, Basis d8eb5715, nur Aktualisieren.bat +2, merge-tree sauber): Zeilenumbruch vor exclude-Einträgen. Lieferbranch 5aa4c807 hatte .import-uid-Beifang, korrekt weggelassen. Auflage 1 aus #83 erledigt (Koordinator).
- 9.12. 18:02 Berlin: main eda56db6 (#84) per merge-tree geprüft = d8eb5715 + 302b9140, nur Aktualisieren.bat +2.
- 9.12. 18:12 Berlin: #77 R11 a3fdde59 GESPERRT (Bild-QS): Phantome erledigt, Flanke FREI, S10 ok; P1 Schlagloch flach (Median −24 %, Kreidesaum), P1 Flicken gemalt (große Polygone); P2 Stoß-Klecks. Code-QS zum Vorzeichen-Fix offen.
- 9.12. 18:38 Berlin: #77 R11 Code-QS FREI (Phantome 0 in 8 Fällen, 1 Abfrage, Format/VRAM unverändert, Suite 237/237, Hashes gleich; TA-Hänger 169/228 nicht reproduzierbar = Cloud-Umgebung). Bleibt GESPERRT wegen Bild-QS-P1 (Schlagloch, Flicken); Liste P Tageslauf 10.12.
- 9.12. 18:40 Berlin: #77 R12 3f340732 GESPERRT (Bild-QS P1 Schlagloch = Fleck/Vignette, keine richtungsabhängige Wand, kein Splitt). Flicken FREI, Drehung UNGEPRÜFT (schräge Straße fehlt). Code-QS-Diff offen.
- 9.12. 18:41 Berlin: #77 R12 Code-QS FREI (nur Shader/asph_a.G/Tool, R/B/A unverändert, Naht sauber, keine neue Abfrage, 14/14 gezielt, Hashes gleich). Gesperrt bleibt Bild-QS-P1 Schlagloch.
- 9.12. 19:08 Berlin: #77 R13 12a1aa86 GESPERRT: Lochwirkung FREI; P1 Splitt/Brocken fehlen, P1 Flicken achsneutral (Ober-QS-Entscheid: Drehung an Weltachsen = sichtbare Abweichung), Zackenkante 35°-Straße mit Spielbild belegen (sonst S10 P1); P2 Bruchfläche weich. Lord 19:06: Vollgas bis 21 Uhr.
- 9.12. 19:09 Berlin: #77 R13 Code-QS FREI; QS_CHECK-Angabe „Mehrkosten nur in Schlaglochpixeln“ falsch (Block ungegatet für alle Straßenpixel) → P1 für R14: in if (pothole>0.001) fassen, Pixel-Diff außerhalb Löcher = 0.
- 9.12. 19:11 Berlin: Musterhaus R1j g9tovz 1bfc9a75 GESPERRT (Bild-QS 5 P1: Innenwände Außenschalung, Küche Oberschrank vor Fenster/nicht R5c, kein Straßenanschluss, Erdfläche S10, weißes Quadrat Platzhalter-Verdacht; UNGEPRÜFT Treppe, Zaunfuß, Bad). Bau/Welt + Maßstab offen.
- 9.12. 19:14 Berlin: R1j Maßstab FREI (P2 Stababstand); Bau/Welt R70 GESPERRT (P1 Lauf 1 ohne Handlauf, Treppentafel fehlt; P2 Hängeschrank über Fensterbekleidung; Liste P 940 Netze = P2, Auflage vor Welteinbau). Gesamt an POI für R1k.
- 9.12. 19:55 Berlin: #77 R14 e48a8f46 GESPERRT (Bild-QS, von mir im Bild bestätigt): P1 Splitt weiß/gleichförmig (Salz), P1 Brocken flach mit hellem Rand (Aufkleber), P1 Grashalm gestrichelt; Hinweis Lochwirkung R13 wieder schwächer. Flicken achsneutral FREI. Zackenkante UNGEPRÜFT. Code-QS offen.
- 9.12. 19:54 Berlin: #77 R14 Code-QS FREI (Gating wirksam, Splitt/Brocken nur Lochpixel nah, keine neue Abfrage, G-Naht sauber, Flickfläche 1,7 %, 14/14, Hashes gleich). Gesperrt nur durch Bild-QS-P1.
- 9.12. 20:16 Berlin: #77 R15 f4370e45 Code-QS FREI (nur Shader, alles gegatet + st_vis, ALU je nahem Lochpixel ~+15 %). Grashalm-Rasterausfall <1 px aus #77 genommen → eigener offener P1 Gras-Runde TA. Bild-QS R15 offen.
- 9.12. 20:17 Berlin: #77 R15 GESPERRT nur P1 Splitt (gleiche Zeltform/Ausrichtung, Häufung unsichtbar). Lochwirkung + Brocken FREI (P2 Kantenhöhe). Danach Zackenkante-Spielbild + Liste P Tageslauf.
- 9.12. 20:26 Berlin: #77 R16 5a386797 Bild-QS + Code-QS FREI (Splitt/Brocken/Lochwirkung/Zackenkante; ALU +30 % ggü. R14 nur nahe Lochpixel). ENDFREIGABE nach Liste P Tageslauf 10.12. (R16 messen, ≤+0,05 ms). Neben-Befunde: Welt P1-Verdacht Fahrbahnsprung doppelte Breite (an Welt-Designer), P2 heller Fächer im Gras (TA), P1 Gras-Halm <1 px (TA Gras-Runde).
- 9.12. 20:27 Berlin: Fahrbahnsprung r16 = Einmündung (LORD-16, B 38/Umgehung Eichendorf, RoadMask geprüft) → kein P1. P2 Eckausrundung an Einmündungen (R 6–10 m) beim Welt-Designer für nächste Straßenversion.
- 9.12. 21:22 Berlin: TA Gras-Halm-Mindestbreite (Patch ta_vorrat) Bild-QS FREI (Standbild), Code-QS FREI + P2 inverse→transpose/Skalierung (mitnehmen). Offen: PC-Bewegtbild Flimmern, Liste P A/B Tageslauf, Schleier am Stiel. Lord 20:55: Vollgas bis 0 Uhr.
- 9.12. 21:50 Berlin: ENDFREIGABE toaster + monitor (Elektro-Paket, Fab Standard; Maßstab/Bau-Welt R71/Bild-QS FREI). Discord 431–432. GESPERRT: telefon (C Kollision 7,22 cm), waschmaschine (Kissenkorpus, Wellenringe), mikrowelle (Platzhalter-Gehäuse), ventilator (21 Mat/22 DC, Vorher/Nachher fehlt).
- 9.12. 21:57 Berlin: Musterhaus R1k g9tovz 7306e379 GESPERRT: Maßstab + Bau/Welt R72 FREI; Bild-QS 5 P1 (Erdfläche Weltmaske – auch an Welt-Designer, Zaunfuß-Doppelbretter, schwarzer Schlitz Treppe, Durchsicht Tür/Sturz, Tapeten-Stempel S-Vielfalt).
- 9.12. 23:07 Berlin: Schleier am Stiel = Gelände-xz-Projektion an Hängen (TA-Beleg hang45_vorschau). Offener P1 weltweit (alle Böschungen/Felshänge): TA-Runde Triplanar nur in steilen Pixeln nach #77-Merge, Vorher/Nachher + Liste P. Gras-Patch mit Code-QS-P2 eingebaut, Code-QS-Nachprüfung läuft.
- 9.12. 23:27 Berlin: Musterhaus R1l g9tovz 94e17650: Maßstab + Bau/Welt R73 FREI; Bild-QS GESPERRT 2 P1 (Ortsboden hinter Zaun in T1 03, neuer Schwarzschlitz Treppe EG einzeln/12). P2 Türblatt 0,92 in Zarge 0,90, Raumfarben, Verandastufe, toter ZaunCheck.
- 9.12. 23:46 Berlin: Musterhaus R1m 896b9dce: Bau/Welt R73b FREI (Auflage Anschlagleiste + Gegenlichtbild Haustür); Bild-QS GESPERRT 2 P1 (Bretterwand-Textur reinschwarze Fugen → TA-Material; Zaunfuß-Bild ohne Ortsboden fehlt → Grundstücksboden auslegen).
- 9.12. 23:55 Berlin: TA block_fugen_min (block.gdshader, ungepusht): Bild-QS Vorschau FREI; Code-QS GESPERRT P1 Albedo-Untergrenze 0,055 je Kanal global (Stahl +180 %, Ziegel Farbverschiebung) → je Material + über Helligkeit; P2 AO-Untergrenze global. R1m-P1 Fugen offen. Ab 0 Uhr sparsam.
- 10.12. 00:13 Berlin: TA block_fugen_min R3 (FugeMin 0,07 nur holz_natur) Code-QS + Bild-QS Vorschau FREI → POI setzt als eigenen Commit auf g9tovz; R1m-P1 Fugen bleibt bis Flur-Nachmessung in R1n.
