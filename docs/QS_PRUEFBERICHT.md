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

## Offen (Stand 9.12. 08:30 Berlin, sparsam)
- Merge-Kette bei Lord (Push-Karten): Lagerfeuer f01abb43 → Fenster-Pool ca22e888 (vorläufig, Auflage Nachtlauf erstes Öffnen ≤13,99 ms) → Formenmenü fc15c0ac → #11 39d6de83 → Gelände-Puffer 9dbbec48 (Auflage Nachtlauf keine GC-Pause >13,99 ms) → #71 63c9bce9; dazu #70 bf4897bc. Alle endfreigegeben; main danach per merge-tree prüfen.
- #68 Kamin 1×1 R4 53532463: alle Fach-QS FREI, Ober-QS P1 BarkCharred-Ruckler (fertige Textur/Ladeablauf).
- Musterhaus R1g d5a2aea3: P1 Brennraum-Ruß/Asche, Straße im Bild + Lageplan, MusterhausTest S-Straße rot (auf Vorschau-Bauplatz begrenzen, alle Bauplätze = Auflage Welteinbau). Danach Endfreigabe für Lords Abnahme + Discord.
- S-Straße Stadtplaner d2f3036f GESPERRT (Tankstelle, X-Zaun, QS_CHECK, Bilder); gs9sol Konflikt mit main.
- kamin_1/kamin_2 Umbau (niedrig). Spiegel (Möbel-4) offen. LIZENZEN vor main: nachttisch_3s/wc/badewanne/waschbecken (POI).
- Discord nächste Nummer 391.

## Verlauf ab 9.12. 07:25 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_9-12-0550_bis_0725.md)
- 9.12. 07:35 Berlin: 7DtD-Ego-Nahkampf R3 (lb6ok1 7af7d3d4): Bild-QS Fotobeleg Max-Phase: Keule/Machete FREI, Schläger schwer GESPERRT (Stielende im Handgelenk, Netzriss Unterarm, Phase 0,25). Lehre bestätigt: Fotobeleg Pflicht, sonst Fehler übersehen.
- 9.12. 07:40 Berlin: Musterhaus R1f (g9tovz 0129db86) GESPERRT. P1: Kaminwange links (Stülpschalung, 8–10 cm Spalt mit Durchsicht), Brennraum R/B 1,8 (ohne Ruß), S-Straße (Gartenweg endet 15 m vor der Straße, Einfahrt nur an einer Ecke), Bild 04 mit Schnitt (schwebende Teile); Ecke hinten links UNGEPRÜFT. FREI: Maßstab, Zaun/S-Anschluss (0 cm), S-Stellung, Brennzelle 9/9. P2: 270 DC/317k Dreiecke nah. An POI zu R1g.
- 9.12. 07:42 Berlin: 7DtD-Ego-Nahkampf R3b (lb6ok1 0dfacdb0): Bildsicht FREI (Bild-QS, Schläger raus). Endfreigabe offen: P1 fehlender LIZENZEN-Eintrag ROT, P1 Beifang (64 Dateien, A1_runde3/BOARD) → eigener Branch ab main; Einbau separat Code-QS.
- 9.12. 07:45 Berlin: ENDFREIGABE vorläufig Kistenfenster-Pool b3052120 (Code-QS FREI 218/218, merge-tree auf c1047851 sauber, 13 Dateien); Auflage Nachtlauf erstes Öffnen ≤13,99 ms sonst Revert; f4f59c5f nicht frei (3 fremde .uid). PR #11 65941a94 Code-QS FREI, aber P1 Beifang water_t7.gdshader.uid (verwaist) → TA. Ego-Nahkampf sauberer Kopf e79b12ca (25 Dateien, LIZENZEN ROT) wartet auf Push.
- 9.12. 07:47 Berlin: ENDFREIGABE PR #11 39d6de83 (nur .uid entfernt ggü. 65941a94, Code-QS FREI; merge-tree auf c1047851 sauber, 38 Dateien).
- 9.12. 07:49 Berlin: #68 Kamin 1×1 f5f367c0 neu abgegeben (auf main, konfliktfrei 29 Dateien); P1 Beifang 15 fremde .uid → Kamin-Thread; Fach-QS läuft.
- 9.12. 07:51 Berlin: #68 43381739 (Beifang bereinigt, nur Fireplace/Seating .uid neu). Maßstab FREI (P2 Feuer 0,98). Bild-QS GESPERRT: P1 Scheite Wabenmuster, Nah-/Seitenbilder aus >30 m UNGEPRÜFT, P2 Ruß. → Kamin-Thread R3.
- 9.12. 07:53 Berlin: Code-QS Musterhaus R1f (a248bebd) GESPERRT: P1 ls-gen-3.0-Hash verändert (AE74… statt 37ED…; meine frühere Bestätigung zurückgezogen, 3.0 bleibt bit-gleich, nur 3.1), P1 BlockCatalogTest Rezepte Generator-Stoffe. → POI zu R1g.
- 9.12. 07:47 Berlin: ENDFREIGABE badewanne ×0,90 (Maßstab 1,80×0,69×0,78, Bau/Welt R63c Kollision hohl, Bild-QS Email FREI; eigene Sicht: steht an der Wand). P2: Außenseite gleichmäßig, Enden-Segmente unten, Füße schwarz, Abplatzer ohne Normal. CC BY neverfollow81 → LIZENZEN.md vor main (POI). Discord 384–385.
- 9.12. 07:55 Berlin: Lagerfeuer-Merge f01abb43 = merge-tree(c1047851,9b850e3f) geprüft. ENDFREIGABE vorläufig Fenster-Pool umgeschrieben auf ca22e888 (Delta zu f01abb43 identisch zu b3052120 auf main, 13 Dateien; TestRunner nur Zusätze). Reihenfolge Lagerfeuer → Fenster-Pool → #11 39d6de83. Gelände-Puffer 87e891c7 QS_CHECK folgt.
- 9.12. 07:58 Berlin: S-Straße Stadtplaner d2f3036f GESPERRT (Bau/Welt R64: Tankstelle ohne Zufahrt, X-Zaun offen; Bild-QS: kein QS_CHECK, Zufahrtsbild ohne Weg/Fahrbahn, Pläne zu klein). Neue Runde je Grundstücksart.
- 9.12. 07:55 Berlin: PR #70 Nahkampf-Einbau 5713ad98 eingegangen: merge-tree sauber (10 Dateien); P1 LIZENZEN ROT fehlt (auf Regie e79b12ca aufbauen), P1 Rohr nicht in Bild-QS-Freigabe; Code-QS + Bild-QS angefragt.
- 9.12. 07:58 Berlin: Gelände-Puffer 9dbbec48 vorgeprüft: merge-tree sauber (4 Dateien, keine .uid), Geometrie byte-gleich, Vorher/Nachher bildgleich (eigene Sicht), Hintergrund ≈0 KB/Bild, Cloud 0 Bilder >13,99 ms. Endfreigabe nach Code-QS; PC-Bestätigung Nachtlauf 3 Uhr (Auflage).
- 9.12. 08:00 Berlin: Formenmenü-Vorwärmen a6b71cfd (auf ca22e888) vorgeprüft: 5 Dateien +53/−1, keine .uid, konfliktfrei mit #11 39d6de83. Endfreigabe nach Code-QS.
- 9.12. 08:05 Berlin: PR #71 Nachtlauf Formenmenü 63c9bce9 vorgeprüft: 3 Dateien, keine .uid, konfliktfrei auf c1047851. Endfreigabe nach Code-QS. Gelände-Puffer: Leistungsprüfer Liste P Cloud frei; Formenmenü neuer Kopf fc15c0ac (nur QS_CHECK).
- 9.12. 08:07 Berlin: ENDFREIGABE Gelände-Puffer 9dbbec48 (Code-QS + Liste P frei; Auflage Nachtlauf 3 Uhr keine GC-Pause >13,99 ms Stadt) und Formenmenü-Vorwärmen fc15c0ac (auf ca22e888). Code-QS Sammelprüfung FREI auch #70 5a26b9c1 und #68 26e8b32a – beide weiter Bild-QS-P1. S-Straße gs9sol a76dc3db Konflikt mit main.
- 9.12. 08:08 Berlin: ENDFREIGABE PR #71 63c9bce9 (Code-QS FREI, 3 Dateien).
- 9.12. 08:10 Berlin: ENDFREIGABE wc (neue Fassung Albedo 0,61) + waschbecken (1,22×0,89×0,60, Wand ≥1,3 m; P2 Holz rötlich/frisch; CC BY jimbogies → LIZENZEN vor main). Discord 386–387. #68 R4 53532463: Bild-QS FREI; Code-QS-Nachprüfung Delta Fireplace.cs/GlutLicht.cs angefragt.
- 9.12. 08:12 Berlin: #68 R4 53532463: alle Fach-QS FREI; Ober-QS P1 (strenger als Code-QS P2): BarkCharred 512² per GetPixel/SetPixel im Hauptfaden = Einmal-Ruckler (Lord-Regel keine Ruckler) → fertige Textur oder Ladeablauf.
- 9.12. 08:15 Berlin: Musterhaus R1g (d5a2aea3) eingegangen; 3.0 wieder bit-gleich, Katalogtest getrennt. Antwort POI: Abnahme auf Vorschau-Bauplatz ok, Test dort nicht rot/abgeschaltet, Auflage P1 vor Welteinbau LotAccess + S-Straße alle Bauplätze. Eigene Vorprüfung P1: Bild 03 zeigt keine Straße, Trittplatten diagonal ins Nichts; Brennraum wirkt sauber (Bild-QS misst). An Fach-QS.
- 9.12. 08:17 Berlin: ENDFREIGABE PR #70 bf4897bc (Bild-QS FREI, Code-QS FREI 5a26b9c1 + Delta Clipdaten/Lizenz/Testgrenze, merge-tree sauber 11 Dateien, LIZENZEN ROT). Regie-Asset-PR entfällt. Discord 388–390 (ROT gekennzeichnet).
