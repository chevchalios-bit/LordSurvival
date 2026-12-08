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
**main c600e059** geprüft (0.42 0339c91e, #33, #34, #35, #29, Version, Master 8e5cf362, J/K/L c98e5a13, #38 56730413, M 12a5a48d, master-812c 4097d224, #39 5b69b57d, #37 63b1a7db, #8 bee9eb48, #41 e3b7bfb7, #40 cb8b6828, #42 3deb3d6b, #36 28409fb0, LP-11 7d4522a7, Magazinstand 53079351, cd74d865, 74dc432b, #43 8470d754, #44 ad405fe8 Squash, B42-8, Nachtrag N 62f04735, BOARD LP-12/13/M-42, B41 63e93bbd, Tore cd2dfd47, LP-13 436d3d32, #46 6d97fcf2, #44 3a9d1c16, LP-14).

- PR #8 (bee9eb48) und #41 (e3b7bfb7) ENDFREI 8.12. 11:45, Reihenfolge #8 → #41; #36/35cb6836 danach.
- PR #37 (63b1a7db) ENDFREI 8.12. 11:33; Auflage GameDesignTest R-Z1–R-Z3.
- PR #40 Gegner-KI (cb8b6828): fachlich frei, wartet Code-QS-Volllauf.
- PR #38 (56730413) und #39 (21e94206) ENDFREI 8.12. 11:10 Berlin; #38 zuerst, #39 Kopf 5b69b57d endfrei (Delta leer).
- claude/abschalten-812 (Nachtrag I Code): Volllauf läuft.
- Game-Designer-Patch R-E1/R-X (Option Hordenzombies je Spieler): wartet auf #36. BOARD M4-10 (P1 Beute nach UL), M4-11/12 (P2).
- PR #18 POI: zuerst vor #17 (3.0 danach eingefroren); Endfreigabe nach 0a, Code/Bau-Welt/Maßstab, Bilder ohne Grundplatte (H).
- PR #28 VFX: Code frei, zurückgestellt (Gore pausiert). PR #11 TA, #14, #10, #12, #6: unverändert (siehe Archiv).
- G6 nicht erfüllt: L8-Ersatz 150 erreicht, Max 19,7 ms, volle L8 fehlt. P2: Buchenwald-Zielbild 04c eingrenzen; M-40; B42-1 Ziegelbruch 7,3 %.

## Verlauf ab 8.12. 15:00 Berlin (davor: docs/archiv/QS_PRUEFBERICHT_8-12-1000_bis_1500.md)

- 8.12. 15:05 Berlin: Code-QS Stunde 14: main-Merges entsprechen geprüften Ständen. #18 3407bee9 (R4b) GESPERRT (add/add MessstreckeTests.cs.uid). Neu-Einfrieren ls-gen-3.0 (B7E6… → 5F3D…) von Ober-QS zugelassen, da 3.0 noch nicht auf main; Begründung in QS_CHECK; nach Merge endgültig fest, Änderungen = 3.1.
- 8.12. 15:16 Berlin: Bild-QS #18: Referenz-P1 (Liste A) erledigt (QS_CHECK 13:12). Offen P1: Varianten, Hang-Spielbild, Sockelecken, add/add .uid.
- 8.12. 15:29 Berlin: #18 8b34174e Code-QS FREI (190/190, konfliktfrei main 09d5ef07, 3.0-Hash 5F3D…). Bild-P1 Varianten, Hang-Spielbild, Sockelecken weiter offen.
- 8.12. 15:51 Berlin: Bau/Welt R50b (alle Seeds): #18 GESPERRT. P1 Varianten bestätigt (Wohnhaus gleicher Grundriss in 3 Seeds; Generator streut zu wenig). P1 neu Kiosk ungegliederter Flachdach-Quader (01d). P1 Sockelecken alle Haus-Seeds. P2 Hütte H8 ohne Schornstein trotz „100 %“, Vorplatzrand, Anbaudach/Traufe. Lord 14:48 Bremse gelöst → sofort prüfen.
- 8.12. 16:12 Berlin: Lord 15:01 (Karte Game Designer, geprüft): Herstellen im Grundgerüst vereinfacht nach UL, volle Kette später → Nachtrag N. #44 neuer Inhalt a382d407 (R-C1, SPIELREGELN 7, BOARD M4-13–16, Grafiktest OFFEN-Meldung) wartet Code-QS.
- 8.12. 16:15 Berlin: PR #45 Waffen-Designer 6991c2f4 (nur waffen.json vm_kurve Rohr/Keule/Machete, 189/189): Ober-QS-Sicht ok (Treffmoment schräg zur Mitte, Schlagrichtung lesbar). Wartet Bild-QS + Code-QS.
- 8.12. 16:18 Berlin: RÜCKNAHME Bild-Endfreigabe Rohr + Machete (nahkampf_0b9b8edd): Bild-QS P1 Liste D – in Ich-Sicht Handfläche offen, Finger umschließen Griff nicht (Treffen/Durchziehen); betrifft main (#8) und #45. Discord-Nachricht 2/3 (1579793829446295574, Bilder 316–319) wird gelöscht; Faust/Axt nach Bild-QS-Nachprüfung neu senden. #45 Schwungbahn frei, Griff-P1 offen.
- 8.12. 16:20 Berlin: RÜCKNAHME Axt-Bildfreigabe (axt_treffen_bee9eb48): Bild-QS P1 Stiel über offener rechter Hand beim Treffen. Faust bleibt FREI (P2 Fingerlücken, Treffen≈Durchziehen). Griff-P1 Rohr/Machete/Axt beim Waffen-Designer, betrifft main (#8).
- 8.12. 16:25 Berlin: claude/grundgeruest-b41 63e93bbd (B41-3 Kantenprüfung 0 B, B41-6 Gürtel 1–0 wählt nur, B41-7 Stationen auf Raster, Werkbank 2×1 M-27): Master-Abgleich vollständig. Wartet Code-QS + Maßstab (M-27).
- 8.12. 16:28 Berlin: ENDFREIGABE claude/master-n genau 62f04735 (Nachtrag N in txt+docx+Nachtragsdatei, nur Doku). Maßstab: grundgeruest-b41 M FREI (M-27 erledigt), neu P2 M-42 Chemiestation 3×1. PR #46 Gegner-KI 51f6e7e0 GESPERRT: P1 Überlappungen <0,3 m 169→245 (+45 %, sichtbarer Qualitätsverlust, Lord 7.12. nur ohne Qualitätsverlust); P1 10g-Änderung 3 Abstand 12 → 2,5 m braucht Nachweis gleicher Optik (Vergleichsvideo/-bilder 2,5–12 m) und Master-Nachtrag.
- 8.12. 16:35 Berlin: Lord (Karte): Discord-Nachricht 316–319 bleibt stehen. Korrigierte Rohr/Machete/Axt-Bilder nach Freigabe als neue Nachricht.
- 8.12. 16:40 Berlin: Leistungsprüfer main 09d5ef07 PC 8 Läufe: p99 im Budget (Blutmond 400 7,32 ohne grj5i0-Schatten), R 0/8 ruckelfrei. P1 LP-12: seit #8 36,7 KB/Bild statt 0,6 KB (Bisect) → Gen1 16–19 ms; Waffen-Designer, Sperre für Waffen-Code (#45) bis behoben. P1 LP-13: Physik-Freeze 34–55 ms Regen 169–171 s, 26,7 ms Durchquerung, Ursache offen. Lehre: Liste P verlangt künftig Belegung des ganzen Spiels je Bild (nicht nur Teilsystem).
- 8.12. 16:42 Berlin: ENDFREIGABE claude/board-lp12 genau 7e6dee2f (auf master-n 62f04735; nur BOARD LP-12, LP-13, M-42; konfliktfrei mit grundgeruest-b41).
- 8.12. 16:43 Berlin: main 7e6dee2f (FF von 09d5ef07 über 62f04735) = freigegebene Stände, OK.
- 8.12. 16:45 Berlin: #46 6d97fcf2: P1 erledigt (Überlappungen 102 < 169, Sperrklinke; 12 m bleibt). Fachlich frei; wartet Code-QS, PC-Bestätigung LP, P-Ganz-Angabe.
- 8.12. 16:48 Berlin: #46 P-Ganz: ganzes Spiel 9,2 → 8,8 KB/Bild (Cloud, Rauchtest 1.600 Bilder), Haupt-Thread 3,6 KB, Sim 0. Kein Anstieg. Wartet Code-QS + PC-LP.
- 8.12. 16:50 Berlin: ENDFREIGABE claude/grundgeruest-b41 genau 63e93bbd (Code-QS 193/193, Maßstab M frei, Master-Abgleich 12a/04f/10e). #45 6991c2f4 Code frei, aber gesperrt (Griff-P1 + LP-12-Sperre Waffen-Code). #44: a382d407 frei, Neufassung 3a9d1c16 läuft; Endfreigabe auf neuem Kopf.
- 8.12. 16:55 Berlin: PR #47 Block-Designer 5bebb6ab (ländliche Tore, Lord 15:09 auf Karte geprüft) → Nachtrag B ergänzt. Wartet Code-QS, QS_CHECK mit 0a + P-Ganz; Bilder mit Figur in Bildrunde nach Grundgerüst (wie M-40).
- 8.12. 16:57 Berlin: main b7bb5a8b = merge-tree(7e6dee2f, 63e93bbd) OK.
- 8.12. 16:59 Berlin: ENDFREIGABE claude/master-b-tore genau cd2dfd47 (Nachtrag B Ergänzung in txt+docx+Nachtragsdatei = 142a45ac, nur Doku, auf main b7bb5a8b).
- 8.12. 17:00 Berlin: LP-13 geschlossen (Messstörung durch Speicherabfrage des Messskripts; Wiederholung ohne Abfrage ruckelfrei; Regel: Messläufe ohne Nebenabfrage). Einziger R-Grund auf main: LP-12 (Gen1 16–21 ms bei 157–161 s). #46 Leistung PC frei (KI p99 −25 %), wartet Code-QS 6d97fcf2. BOARD LP-13 auf geschlossen setzen (Spiel-Thread).
- 8.12. 17:02 Berlin: ENDFREIGABE claude/board-lp13 genau 436d3d32 (auf cd2dfd47; nur BOARD LP-13 geschlossen).
- 8.12. 17:06 Berlin: ENDFREIGABE PR #46 Pulk-KI genau 6d97fcf2 (Code-QS 191/191, Leistung PC frei, Überlappungen 102<169, 12 m bleibt, P-Ganz ok) und PR #44 genau 3a9d1c16 (R-C1 Herstellen vereinfacht nach Nachtrag N, PurgeRemoved, M4-13–16). Kette konfliktfrei auf main b7bb5a8b. P2 (BOARD): Pulk-KI p99 2,15 ms > KI-Viertel 1,75 ms; Schub 0,75 (p99 1,44) zulässig, wenn Überlappungen ≤169 bleiben. #47 Konflikt BaseBuilder.cs mit main.
- 8.12. 17:08 Berlin: Kette claude/main-kette-1455 bis c600e059 vorab geprüft (cd2dfd47, 436d3d32, 97ccd983/#46 6d97fcf2 OK, 8090abb9/#44 3a9d1c16 OK). ENDFREIGABE BOARD LP-14 genau c600e059.
- 8.12. 17:10 Berlin: main c600e059 (FF von b7bb5a8b) = vorab geprüfte Kette, OK.
- 8.12. 17:15 Berlin: #45 7ccaafe4 (LP-12-Ursache NRE in WeaponRig.PlayClip ohne Arme, 36,3 KB → 0,7–0,9 KB/Bild, OhneArmeTest ≤64 B; Griff Machete/Rohr geschlossen): Ober-QS Machete/Rohr ok, Axt-Griff P1 bleibt (Auftrag Animations-Regie: pronierter Treffer-Abschnitt). Auflage: Wächter loggt einmal sichtbar. Wartet Code-QS, Bild-QS, PC-Bestätigung LP-12 (Leistungsprüfer).
- 8.12. 17:25 Berlin: #45 7ccaafe4 GESPERRT (strengere Bild-QS 15:10 gilt, Ober-QS „Machete/Rohr ok“ zurückgenommen): P1 Ich-Sicht Griff liegt über die ganze Handhöhe vor den Fingern (Seitenansicht richtig) → Verdacht Zeichenreihenfolge/Tiefentest Viewmodel, beim Waffen-Designer. Axt P1 offene Hand bleibt (Regie). Faust FREI. Kopf jetzt fc33ac92: Auflage Log „FEHLER: Arme nicht geladen“ erfüllt (OhneArmeTest prüft Meldung, Waffen 20/20); PC-Restwert 192 B/Bild Eingabe-Strings ebenfalls entfernt. Vorschlag: LP-12-Teil als eigener PR (Code-QS + PC-Bestätigung), Griff getrennt.
- 8.12. 17:15 Berlin: Code-QS #45 7ccaafe4 FREI 195/195 (ohne Arme keine Ausnahme, 39 B/Bild); P2 Schwung 109–115 µs statt ≤92 µs (Budget 150 µs, zweites Skelett-Update je Bild). Kopf jetzt fc33ac92 → Delta braucht eigene Code-QS. #45 bleibt GESPERRT (Griff Ich-Sicht, Axt).
- 8.12. 17:19 Berlin: #45 auf LP-12 reduziert, Kopf b9171315 (Wächter, Log-Meldung, StringName-Eingaben, OhneArmeTest; Griff/vm_kurve zurückgenommen → eigener PR; 195/195). Zeichenreihenfolge ausgeschlossen (LS_VM_TIEFE=1 pixelgleich) → Griff = Pose-Fehler beim Waffen-Designer. Wartet Code-QS b9171315 + PC-Bestätigung LP-12.
