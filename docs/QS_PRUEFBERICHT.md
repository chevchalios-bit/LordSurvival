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

## Offen (Stand 9.12. 01:20 Berlin, sparsam)
**main 7b222aad** geprüft.
- ENDFREI, Merge ausstehend: #65 42008876 (Nachtlauf 3 Uhr bricht ohne ab; Push-Karte bei Lord), #56 c24d9e23 (nach #57).
- Fachlich frei, fehlt Rauchtest: #60 f3173d59.
- GESPERRT: Kisten-/Rucksackfenster 8b84973c (PC-Release offen); Musterhaus R1b (S12 außen, Innentreppe P1, Bodenstufe OG); POI-Bauer 2 R2; #11 TA-Optik (Hash 2.5, Plattenkanten, Nahkampf 0 Schaden nur mit #11); TA-Materialien grj5i0 (Basis, Vorbild-Hp); kamin_1 Kollision (Neubau 989, Bilder offen).
- Möbel endfrei: 3c alle 6 (inkl. tischlampe_buero), 3d tisch_2 (Konsole), tisch_3 (Arbeitstisch), regal_1/2/3, tellerregal, waschtisch (nur Kommode), hocker, beistelltisch, schreibtisch_1. Offen schreibtisch_2.
- Regeln 8.12. abends: Nachtrag P (S1–S18, keine Kopie), Q (Griffe vorläufig), R (Treppen; Schrittmaß nur P2). Rauchtest Pflicht Welt/POI. Vor Endfreigabe immer --stat gegen merge-tree.
- Discord: zuletzt Nr. 377, nächste 378.

## Verlauf ab 9.12. 01:00 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_8-12-2200_bis_9-12-0100.md, docs/archiv/QS_PRUEFBERICHT_8-12-2100_bis_2200.md, docs/archiv/QS_PRUEFBERICHT_8-12-2000_bis_2100.md, docs/archiv/QS_PRUEFBERICHT_8-12-1900_bis_2000.md, docs/archiv/QS_PRUEFBERICHT_8-12-1740_bis_1900.md, docs/archiv/QS_PRUEFBERICHT_8-12-1500_bis_1740.md, docs/archiv/QS_PRUEFBERICHT_8-12-1000_bis_1500.md)

- 8.12. 19:21 Berlin: **ENDFREIGABE Ober-QS #18 POI v1 R4d (43e567bc)** – alle Fach-QS frei (Code-QS 210/210 auf 036391d, Delta bis 43e567bc nur PoiVorschau.cs +8, selbst geprüft; Bild-QS, Bau/Welt, Maßstab frei). Kette main f6526819 → #18 konfliktfrei. Merge nur nach Lords Push-Ja, Ober-QS prüft danach per merge-tree. #54 be44fe88: Rückfrage an POI-Bauer 1 – 6c75ba30 überschreibt tests/results/testbericht_M1.md (85 Z.) + karte_LORD-16.png, nicht Teil der Lieferung → rausnehmen oder begründen, sonst P2-Auflage.
- 8.12. 19:22 Berlin: **ENDFREIGABE Ober-QS #54 Bauernhof R1 (39084e1e)** – Beifang tests/results zurückgesetzt (39084e1e = main-Stand, selbst geprüft). Kette main f6526819 → #18 43e567bc → #54 39084e1e konfliktfrei, Delta 14 Dateien nur POI ländlich + Arten/PoiBlocks/WorldGen/TestRunner. Merge nach #18 und Lords Push-Ja. Maßstab 18:21Z: M-41 erledigt (Rampen ≤0,20 m), Stadtbild 3.1 Strommasten frei mit P2 M-44 (Hausanschluss ≥5,0 m über Fahrbahn). Discord: #18 R4d Bilder 321–330, Bauernhof R1 331–358.
- 8.12. 19:23 Berlin: main 18b0eb4e (#52 = 29413f44) per merge-tree geprüft, OK. Kette 18b0eb4e → #18 → #54 konfliktfrei. Spiel-Thread lokal 51d4dc98 (#18+#54), Push-Karte bei Lord.
- 8.12. 19:24 Berlin: Fenster-Pool claude/fenster-pool 233a1e5b (Spiel-Thread): Vorwärmen im Ladeablauf, Rucksack wiederverwendet. Cloud: Kiste erstes Öffnen 10,2 ms (vorher 16,5), Rucksack 11 ms/+0 Knoten (vorher 35,8 ms/+269). Freigabe offen: Code-QS + PC-Release-Nachweis ≤13,99 ms (Nachtlauf Leistungsprüfer).
- 8.12. 19:24 Berlin: Discord gesendet: R4d 321–330 (1 Nachricht), Bauernhof R1 331–358 (3 Nachrichten), alle ohne Fehler. Nächste freie Nummer 359.
- 8.12. 19:27 Berlin: main 51d4dc98 geprüft (66370444 = #18 43e567bc, 51d4dc98 = #54 39084e1e), merge-tree OK. Ab jetzt sparsam (Lord 17:15, nach #18-Merge).
- 8.12. 19:29 Berlin: Lord 19:27: Häuser/POIs „immer noch sehr steril“ → Nachtrag P + Prüfliste S (S1–S12, docs/GEGEN_STERIL.md vom POI-Designer), ab nächster POI-Runde Pflicht, nur ls-gen-3.1. An Bau/Welt + Bild-QS.
- 8.12. 19:31 Berlin: Leistungsprüfer PC-Release fenster-pool 233a1e5b: Kiste-Freeze weg (56 → 11,6–17,4 ms), aber 3/4 Erstöffnungen >13,99 ms → weiter GESPERRT (P1, Vorladen Icons/Schrift/Texturen beim Spiel-Thread). Rucksack ungeprüft (Ereignis rucksack_auf bei Testwerkzeugen). Weitere Ruckler tag1: Physik-Nachholschritt 24 ms @9 s, Physik 19,6 ms @69 s, Gen1-GC 16,7 ms @94 s → P1 (Regel R/P-Ganz), Cloud-Bisect. Nachtsprung 56,5 ms nur Bot-Sprung, ausgenommen.
- 8.12. 19:32 Berlin: Lord 19:31 „authentisch und stimmig wie die Vorlage, mehr an die Vorgaben halten“ → Ergänzung Nachtrag P: POI-Endfreigabe nur bei stimmigem Vergleich mit 7-Days-Referenz, Abweichung = P1.
- 8.12. 19:36 Berlin: **ENDFREIGABE Ober-QS #61 Nachtlauf überspringen (20f91a4c)** – nur tools/nachtlauf.ps1 + Doku, Code-QS frei, konfliktfrei mit main 51d4dc98, kein Spielpfad (Liste P entfällt), dient Lords Sparregel; -Immer erzwingt. #62 (0c078792, Bot Rucksack auf/zu + Endbild): Diff gelesen, nur Nachtlauf-Testpfad, Kette #61→#62 konfliktfrei; wartet auf Code-QS.
- 8.12. 19:37 Berlin: Lord 19:36 „ohne sie komplett zu kopieren“ → Nachtrag P präzisiert (sehr stark an 7 Days, keine 1:1-Kopie; erkennbare Kopie = P1).
- 8.12. 19:37 Berlin: #62 neuer Kopf 60e6af4b (enthält #61 20f91a4c + Nachtlauf über Release-Export, P-Release). Wartet auf Code-QS; Merge dann einmal.
- 8.12. 19:37 Berlin: #60 LOD-Normalen (f3173d59): Bau/Welt R55c FREI (Vorher/Nachher gleiche Kamera, Sägezahn weg; Liste P ok). P2 Waffe im Bild; P2 Fernkap senkrechte Wand (vorbestehend, Welt). Wartet auf Code-QS.
- 8.12. 19:47 Berlin: Lord 19:46 Innenraum-Referenzen → Liste S13–S18 (Innen) in Nachtrag P + Prüfliste S. Lampenlicht Liste P (nah, schattenlos, Abstandsabschaltung). Tapete/Vertäfelung an Block-Designer + TA.
- 8.12. 19:48 Berlin: TA/Block-Designer Aufteilung Innenmaterial (TA Material + Nahlicht, Block-Designer Formen/Zuordnung), Bau nach Grundgerüst. Übergang S15: bis dahin zählen vorhandene Baustoffe (Ziegel, Putz, Holz) als Wandbeläge; fehlende Tapete ist kein P1 der POI-Bauer.
- 8.12. 19:50 Berlin: **P1 main 51d4dc98 Rauchtest ROT** (Code-QS 18:49Z): Wand-Schritt Main.cs ~Z.1274 First() sucht Box-Wand >2,5 m, gibt es in 3.0-Blockwelt nicht mehr. Eigenes Versäumnis Ober-QS: G-Rauch bei #18 nicht eingefordert. Ab jetzt Rauchtest Pflicht bei Welt-/POI-PRs vor ENDFREIGABE. Fix beim Spiel-Thread. **ENDFREIGABE Ober-QS #58 Griffe R5 (9b2007f3)**: Code-QS 208/208, Bild-QS frei (Rohr/Machete/Axt), konfliktfrei mit main; Rauchtest-Rot ist vorbestehend aus #18, nicht #58. Discord 359–361.
- 8.12. 19:51 Berlin: Discord #58 Griffe 359–361 gesendet (1 Nachricht, ohne Fehler). Nächste freie Nummer 362.
- 8.12. 19:52 Berlin: Lord 19:52 zu Griffen #58: „erstmal ok, für später absolut inakzeptabel“ → Nachtrag Q (Griffe nur Grundgerüst-Stand, Finale nur mit Lords ausdrücklicher Abnahme). An Regie + Waffen-Designer.
- 8.12. 19:52 Berlin: Bild-QS: POI-Bauer 2 R1 GESPERRT (P1 S12 steril: Kästen auf Rasen, weiße Fassaden; R2 arbeitet Liste S ab). Ober-QS schließt sich an.
- 8.12. 19:57 Berlin: Deko Probe 2 (102 Teile, bilder/deko/probe2) eingegangen, nur Optik, Einbau nach Grundgerüst. Fachprüfung Bau/Welt + Bild-QS. Ober-QS Lizenz: Poly Haven CC0 ok; Fab/Megascans-Teile je Teil Lizenzart (Fab Standard/UE-only) in json + docs/LIZENZEN.md nachweisen, UE-only = rot markieren (Privatprojekt zulässig). Niedrige Priorität (sparsam).
- 8.12. 19:57 Berlin: Bau/Welt R57 Deko Probe 2 FREI (C-Deko 72 ok/13 raycast/17 ohne <30 cm, 0 Fehler). Offen vor Einbau-Endfreigabe: ms je 200 Teile (Liste P), Lizenzauflage Fab, Bild-QS.
- 9.12. 01:12 Berlin: **ENDFREIGABE Ober-QS regal_3** (Bau/Welt R60e Deckel, Bild/Maßstab frei). schreibtisch_1: Bau/Welt frei, Bild-QS offen. kamin_1 neu 989 Dreiecke, Bilder offen. Discord 376 vorbereitet.
- 9.12. 01:13 Berlin: **ENDFREIGABE Ober-QS schreibtisch_1** (Bild/Maßstab/Bau-Welt frei; P2 poliert). Discord 374–377 gebündelt.
- 9.12. 01:13 Berlin: Discord Möbel 374–377 gesendet. Nächste Nr. 378.
- 9.12. 01:23 Berlin: Bau/Welt R60f: schreibtisch_2 Kollision frei; kamin_1 Neubau 989 Dreiecke FREI → Sperre aufgehoben, sobald Bild-QS Neubau-Bilder sieht. schreibtisch_2 wartet Bild-QS.
- 9.12. 01:24 Berlin: Bild-QS: schreibtisch_2 + kamin_1 GESPERRT (Loch-Optik: Zarge/Beine schwarz Median 1–4; Brennraum 10/2/1). kamin_1 bleibt gesperrt.
- 9.12. 01:44 Berlin: **ENDFREIGABE Ober-QS schreibtisch_2 (nur Konsole)** nach Neurender (Bild/Maßstab/Bau-Welt frei). Discord 378 vorbereitet (mit kamin_1 bündeln).
