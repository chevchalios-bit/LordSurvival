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
**main 51d4dc98** geprüft (0.42 0339c91e, #33, #34, #35, #29, Version, Master 8e5cf362, J/K/L c98e5a13, #38 56730413, M 12a5a48d, master-812c 4097d224, #39 5b69b57d, #37 63b1a7db, #8 bee9eb48, #41 e3b7bfb7, #40 cb8b6828, #42 3deb3d6b, #36 28409fb0, LP-11 7d4522a7, Magazinstand 53079351, cd74d865, 74dc432b, #43 8470d754, #44 ad405fe8 Squash, B42-8, Nachtrag N 62f04735, BOARD LP-12/13/M-42, B41 63e93bbd, Tore cd2dfd47, LP-13 436d3d32, #46 6d97fcf2, #44 3a9d1c16, LP-14).

- PR #8 (bee9eb48) und #41 (e3b7bfb7) ENDFREI 8.12. 11:45, Reihenfolge #8 → #41; #36/35cb6836 danach.
- PR #37 (63b1a7db) ENDFREI 8.12. 11:33; Auflage GameDesignTest R-Z1–R-Z3.
- PR #40 Gegner-KI (cb8b6828): fachlich frei, wartet Code-QS-Volllauf.
- PR #38 (56730413) und #39 (21e94206) ENDFREI 8.12. 11:10 Berlin; #38 zuerst, #39 Kopf 5b69b57d endfrei (Delta leer).
- claude/abschalten-812 (Nachtrag I Code): Volllauf läuft.
- Game-Designer-Patch R-E1/R-X (Option Hordenzombies je Spieler): wartet auf #36. BOARD M4-10 (P1 Beute nach UL), M4-11/12 (P2).
- PR #18 POI: zuerst vor #17 (3.0 danach eingefroren); Endfreigabe nach 0a, Code/Bau-Welt/Maßstab, Bilder ohne Grundplatte (H).
- PR #28 VFX: Code frei, zurückgestellt (Gore pausiert). PR #11 TA, #14, #10, #12, #6: unverändert (siehe Archiv).
- G6 nicht erfüllt: L8-Ersatz 150 erreicht, Max 19,7 ms, volle L8 fehlt. P2: Buchenwald-Zielbild 04c eingrenzen; M-40; B42-1 Ziegelbruch 7,3 %.

## Verlauf ab 8.12. 20:00 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_8-12-1900_bis_2000.md, docs/archiv/QS_PRUEFBERICHT_8-12-1740_bis_1900.md, docs/archiv/QS_PRUEFBERICHT_8-12-1500_bis_1740.md, docs/archiv/QS_PRUEFBERICHT_8-12-1000_bis_1500.md)

- 8.12. 20:05 Berlin: #58 9b2007f3 (aus Entwurf): Axt = cc798023 + vier Nullwerte + clip_stiel_dreh 90, Durchzieh-Test rechte Faust/Stiel grün; 206/207 (Rauschen). Ober-QS axt_treffen_ich_discord.png gesehen: Faust zu, Schneide in Schlagrichtung (Haus zur Kamera), am Fadenkreuz – ok. Neu ggü. Bild-QS-Stand: Schneidendrehung 90° → Bild-QS Kurzblick auf axt_4phasen (griff_r5). Wartet Code-QS + Bild-QS Axt.
- 8.12. 20:06 Berlin: Bild-QS 18:10 Axt #58 FREI. #58 wartet nur noch Code-QS.
- 8.12. 20:08 Berlin: #18 R4d (036391d, bilder/poi-v1-r4d): Ober-QS selbst: Tankstellen-Vorplatz am Hang jetzt bündig (keine Kante), Haus-Hang mit gemauerter Treppe ok. FreeSlabEdges 0 von 2824 (vorher 695 Garagenrampen). 3 Hütten am aktuellen Stand; Hütten-Hang max 0,29 m (Generator setzt Hütten auf ebenen Waldboden) – akzeptiert, Hangfall belegt durch Haus 4,2 m/Tankstelle. ls-gen-3.0 37ED131BE1B3426A: zugestimmt. Wartet Code-QS, Bild-QS, Bau/Welt.
- 8.12. 20:09 Berlin: Bild-QS 18:20 #18 R4d FREI außer P1 Hütte V2 = Doppel von V0 (2,2 % Diff, gleiche Hülle). Ober-QS: 01d verlangt ≥3 verschiedene → P1 bleibt, dritte unterscheidbare Hütte (anderer Seed) nötig; keine Freigabe ohne.
- 8.12. 20:11 Berlin: ENDFREIGABE PR #52 Testwerkzeuge genau 29413f44 (Code-QS 211/211, Rauchtest alles ok, Motorfehler 0; P1-1 async Bild, P1-2 Wache 2,9 + RucklerFlags 2,6 µs, P-Ganz Senkung, P1-3 Aktualisieren.bat grün auf Lords PC; Discord-Text je Version = Lord-Auftrag; debug_menue Standard an). Konfliktfrei mit main f6526819. Danach #59 nachziehen (Main.cs).
- 8.12. 20:12 Berlin: Bau/Welt R56 #18 R4d GESPERRT nur P1 Hütte V0=V2 (deckt Bild-QS). R52-P1 erledigt. P2 weiße Betonfuge/Podest Haus-Hangtreppe, Beton-Hüttenstufen, offenes Garagentor dunkel, V2 Rückseite kahl.
- 8.12. 20:14 Berlin: Kisten-Freeze-Fix claude/fenster-pool 4100ef50 (qs/kistenfenster): erstes Öffnen 40→16,5 ms, Wiederöffnen 40→5 ms. Ober-QS: 16,5 ms bleibt Ruckler (>13,99, Lord-Regel) → Fenster im Ladebildschirm vorwärmen, Nachweis erstes Öffnen ≤13,99 ms im Release am PC (P-Release). Wartet Code-QS + Leistungsprüfer. #52 lokal 18b0eb4e (Push-Karte bei Lord).
- 8.12. 20:15 Berlin: Leistungsprüfer Liste P Kistenfenster FREI (Cloud 16,5 ms, +55 Knoten); neuer P1 Rucksack-/Herstellfenster 35,8 ms (+269 Knoten). Ober-QS: Kistenfenster-ENDFREIGABE erst mit PC-Release-Nachweis erstes Öffnen ≤13,99 ms (Cloud-Wert reicht nicht), darf mit dem Rucksackfenster gebündelt kommen.
- 8.12. 20:20 Berlin: #18 Kopf 43e567bc: Delta zu 036391d nur PoiVorschau.cs (+8, Vorschau-Auswahl) – selbst geprüft. Hütte V2 = F6 (First längs, Vordach am Giebel) statt K9. Wartet Bild-QS/Bau-Welt auf V2 + Code-QS-Ergebnis 036391d.
- 8.12. 20:21 Berlin: Bau/Welt R56b #18 43e567b FREI (Hütte V2 F6 eigene Form, 3 Formen). P2 nach Merge. Wartet Bild-QS V2 + Code-QS.
- 8.12. 20:22 Berlin: Bild-QS 18:25 Hütte V2 FREI → R4d Bildsicht komplett FREI. #18 43e567bc wartet nur Code-QS (Lauf auf 036391d gilt, Delta nur Vorschau).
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
