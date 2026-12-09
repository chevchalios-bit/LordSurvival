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

## Offen (Stand 9.12. 06:15 Berlin, sparsam)
**main 9c8a4a70** geprüft (#65 + #66).
- ENDFREI, Merge ausstehend: #56 c24d9e23 (nach #57).
- Fachlich frei, fehlt Rauchtest: #60 f3173d59.
- Musterhaus R1e a6e41494: Endfreigabe zurückgestellt (Lord 05:50: Zaunecken, Zaun schwebt; S-Stellung Kühlschrank/Kommode; S-Straße Lageplan) → R1f.
- GESPERRT: Kisten-/Rucksackfenster 8b84973c (PC-Release); POI-Bauer 2 R2; #11 TA-Optik; TA-Materialien grj5i0; Bauernhof R1 auf main nachträglich P1 Hofzaun; Stadtbild r3 ~6 Häuser ohne Straße (P1).
- Möbel endfrei (Assets): 3c alle 6, 3d tisch_2, tisch_3, regal_1/2/3, tellerregal, waschtisch, hocker, beistelltisch, schreibtisch_1/2, kamin_1 (HohlraumFuelllicht 0,15; Spieleinsatz erst nach Stadt-Beleg Leistungsprüfer).
- Neue Lord-Regeln 9.12.: S (S-Anschluss Ecken/Boden), S2 (S-Stellung, realistisch), S3 (S-Vielfalt), S4 (S-Straße). Liste A Hohlraumregel + HohlraumFuelllicht.
- Discord: zuletzt 379 (kamin_1), nächste 380. Musterhaus-Stapel 379–386 verworfen (Nummern neu ab 380).

## Verlauf ab 9.12. 05:50 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_9-12-0100_bis_0550.md, docs/archiv/QS_PRUEFBERICHT_8-12-2200_bis_9-12-0100.md und ältere in docs/archiv/)
- 9.12. 05:55 Berlin: Lord 05:50 Zaun-Eckstücke fehlen am Musterhaus (QS übersehen, z. B. Bild 381). Musterhaus R1e für Abnahme zurückgestellt: P1 S-Anschluss. Nachtrag S + Prüfliste S-Anschluss neu. Discord 379–386 nicht gesendet (PC offline), wird nach Fix neu zusammengestellt.
- 9.12. 05:55 Berlin: Bau/Welt Nachprüfung S-Anschluss: Bauernhof R1 (Bauer 1, #54 auf main, Discord 331–358) nachträglich P1 Hofzaun (Ecke ohne Pfosten, Seitenzaun ohne Wandanschluss, Tor ohne Torpfosten). Bleibt auf main (Bauer pausiert), Fix Pflicht vor nächster Bauer-1-Runde. Offen Nachprüfung POI v1 Geländer, Bauer 3 Zäune.
- 9.12. 06:00 Berlin: ENDFREIGABE Ober-QS kamin_1 (Asset, HohlraumFuelllicht 0,15; Bild-QS frei, Bau/Welt Kollision 989 frei, Maßstab frei). Auflagen: Spieleinsatz erst nach Stadt-Beleg Leistungsprüfer (angefragt), Tafeln mit 0,15 neu → dann Discord.
- 9.12. 06:00 Berlin: Lord 05:50–05:55 neue Regeln: S-Anschluss (Zaun-/Geländerecken, Zaun auf Boden), S-Stellung (Wandmöbel an die Wand, Möbel realistisch verteilen, Grundriss je Geschoss). Nachtrag S/S2. S-Stellung nicht rückwirkend für vor 05:54 freigegebene Asset-Vorschauen (kamin_1 bleibt frei, Prüfung beim Einbau im POI). Discord 379 kamin_1 gesendet.
- 9.12. 06:05 Berlin: ENDFREIGABE Ober-QS #66 b4a030ee (enthält #65 42008876, Delta 4 Zeilen: Fehlerwache-Ruhe 2 s nach Nachtlauf-Phasenwechsel/30 s nach Ende, nur Testwerkzeug-CSV, kein Spielweg; Pull-Warnung bei Übersprung an Discord). merge-tree gegen main: nur Nachtlauf.cs + nachtlauf.ps1. Merge: #65 dann #66 oder #66 allein.
- 9.12. 06:00 Berlin: main c6e00b8f geprüft = merge-tree(7b222aad, #65 42008876) exakt (Lords Ja). #66 als 9c8a4a70 bereit, Push-Karte bei Lord.
- 9.12. 06:00 Berlin: main 9c8a4a70 geprüft = merge-tree(c6e00b8f, #66 b4a030ee) exakt.
- 9.12. 06:10 Berlin: Lord-Regeln S3 S-Vielfalt (06:00/06:01), S4 S-Straße (06:03) eingetragen. Bau/Welt Rückblick main: Stadtbild r3/LORD-16 ca. 6 Häuser Ost/Südost ohne Straße/Weg = P1 (Stadtplaner), Türseite per Code-Test angefordert.
- 9.12. 06:15 Berlin: Lord 06:06 S5 S-Feuerstelle. ENDFREIGABE kamin_1 ZURÜCKGESTELLT bis Nachweis Brennraum hohl in Kollision + Öffnung ≥0,50×0,45×0,35 (Discord 379 bleibt stehen, Korrektur als neue Nachricht). Umlaute in Discord korrekt (Lords Bild).
- 9.12. 06:20 Berlin: Lord 06:06 Präzisierung S5: Feuer = 1×1-Block → Brennraum = ganze freie Blockzelle 1×1×1 m im Raster.
- 9.12. 06:25 Berlin: kamin_1 GESPERRT (Bau/Welt: 1,38×1,15×0,79, Öffnung ~0,5×0,64, keine freie 1×1×1-Zelle). Ziegelkamin Musterhaus P1 (Öffnung nur dunkle Platte). Weg offen: Umbau/Skalieren/anderes Modell (Verteiler+Maßstab).
- 9.12. 06:30 Berlin: Kaminregel der Kamin-Rolle freigegeben (1×1×1-Brennzelle, rauchfang-Form, Fertig-Kamin 2×2×1,4, Folge-PR nach #12). Öfen mit Tür nur Glut. kamin_1 kein Deko-Einsatz (Lord meinte genau solche Kamine), gesperrt bis Brennraum-Umbau. M-46a Lagerfeuer-Steinkranz 1,36→≤0,95 an Spiel-Thread. Lord 06:07/06:08: Vollgas bis 8 Uhr, nur aktuell Sinnvolles.
- 9.12. 06:35 Berlin: **ENDFREIGABE Ober-QS #67 MASSSTAB 3.4 Feuerstelle 1×1×1 (3be67012)**, merge-tree nur MASSSTAB.md +2.
- 9.12. 06:25 Berlin: #68 Kamin 1×1 (b9a669e0): Maßstab FREI, Bau/Welt R61 FREI. Ober-QS: Konflikte mit main (BOARD, Crafting, Main, TestRunner) → main einmischen; offen Code-QS, Bild-QS, Rauchtest.
- 9.12. 07:00 Berlin: **ENDFREIGABE Ober-QS sessel_alt + sofa_stoff** (Möbel R4; Bau/Welt R63, Maßstab, Bild-QS frei; Fab-Standardlizenz gratis, Godot-fähig). Auflage Sofa ≥2,6 m freie Wand, ≥1 m zur Brennzelle. P2 zu gepflegt. Discord 380–381.
- 9.12. 07:05 Berlin: Leistungsprüfer PC Release: Fenster-Pool Wiederöffnen P FREI, erstes Öffnen Kiste 30,7 ms = P1 (vorwärmen, Spiel-Thread) → Fenster-Pool weiter GESPERRT. HohlraumFuelllicht Liste P FREI (0/16/64 Lichter gleich, Draw Calls 828). gc1 19,6 ms Stadt: Ober-QS stuft auf P1 (Grenze GC-Pause 13,99 ms, Lord-Regel keine Ruckler).
- 9.12. 07:10 Berlin: gc1 P1 Ursache (Leistungsprüfer): Gelände-Jobs TerrainManager.BuildJob 45 MB/120 s, Chunk-Arrays überleben Gen0 → Gen1 8,6–19,6 ms; Bestand seit 0.41. Fix Spiel-Thread: Puffer-Pool je Job-Platz. Abnahme: keine GC-Pause >13,99 ms (Stadt + Hordennacht PC), Hintergrundbelegung <0,3 KB/Bild, P-Ganz.
- 9.12. 07:15 Berlin: Code-QS Sammellauf main 9c8a4a70 219/219, Rauchtest durch. **ENDFREIGABE Ober-QS #59 Wanduhr 06fed010** (merge-tree Main.cs+Messstrecke.cs), **#60 LOD-Normalen f3173d59** (TerrainManager+TestRunner), **#69 rauchfang bef58db2** (BlockFamilies, BlockShowcase, TestRunner; Bild/Bau/Maßstab/Code frei). Lagerfeuer 253d6682 GESPERRT nur wegen Beifang: 13 fremde .uid-Dateien (aedcdd0f) → entfernen. #11 f51319e9 GESPERRT (MatColors 7/11, Fix aus Musterhaus-Branch übernehmen).
- 9.12. 07:20 Berlin: **ENDFREIGABE Ober-QS Lagerfeuer M-46a 9b850e3f** (= 253d6682 ohne 15 .uid-Beifang; merge-tree nur Main.cs, TestRunner.cs, GrassField.cs). Kette Spiel-Thread lokal: #59→3de91c6f, #60→7ad907e8, #69→349655dc, #67→c1047851, Push-Karte bei Lord.
- 9.12. 07:25 Berlin: **ENDFREIGABE Ober-QS nachttisch_3s + wc** (Assets, alle Fach-QS frei; CC BY David-SDUK/Osian3D). Auflage: CC-BY-Nennung in docs/LIZENZEN.md vor main-Merge (macht, wer die Assets ins Spiel bringt; Ober-QS prüft). wc P2 Sitzring 0,36. badewanne gesperrt (Bild P1 Material, ×0,90). Discord 382–383.
- 9.12. 07:25 Berlin: main c1047851 geprüft: Kette 3de91c6f(#59 06fed010) → 7ad907e8(#60 f3173d59) → 349655dc(#69 bef58db2) → c1047851(#67 3be67012), je merge-tree exakt.
- 9.12. 07:35 Berlin: 7DtD-Ego-Nahkampf R3 (lb6ok1 7af7d3d4): Bild-QS Fotobeleg Max-Phase: Keule/Machete FREI, Schläger schwer GESPERRT (Stielende im Handgelenk, Netzriss Unterarm, Phase 0,25). Lehre bestätigt: Fotobeleg Pflicht, sonst Fehler übersehen.
