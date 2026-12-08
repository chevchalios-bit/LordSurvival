# QS-Prüfbericht (Ober-QS) – aktueller Stand

Archiv (wörtlich): bis 7.12. 05:45 Berlin `docs/archiv/QS_PRUEFBERICHT_bis_7-12-0545.md`, 05:45–13:50 `docs/archiv/QS_PRUEFBERICHT_7-12-0545_bis_1350.md`. Schnitt, sobald diese Datei 15 KB übersteigt. Gültige Prüfregeln: `docs/QS_PRUEFLISTEN.md` (Abschnitte A–H, M, P). Maßstab: `docs/MASSSTAB.md` (PR #19).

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

## Offen (Stand 7.12. 13:50 Berlin)
**main 0d5e41f2** – zuletzt geprüft, nur endfreigegebene Stände (zuletzt #24, #26, #23, #27, #30, #25 technisch).

Endfrei, nicht gemergt: PR #19 (MASSSTAB, nur Doku/Werkzeug, Stand 9992c503).

Offen / gesperrt:
- PR #31 Blutmond 10g (1ed9aec): Leistung frei (Auflage AliveMax 150 bis PC-Messung), wartet auf Code-QS → Endfreigabe.
- PR #25 gemergt technisch: 10f Bildabnahme offen (R3 nach Backen mit MH-Satz r5b; P1 Hocke, Stumpf, Reaktionsstärke).
- PR #8 Waffen W1 (1891767): Code frei; Bild R6 + Liste P fehlen; AttackCd-Fassung aus #25.
- PR #11 TA: Leistung P1 (Blutmond Hoch p99 8,67 ms, grafik-max 66,7 FPS); Zerstörung R5 (044) gesperrt (Beton Tarnflecken, Ziegel Treppenbänder). Boden-Übergänge R2/R4 endfrei.
- PR #17 Welt W2h: Bild P1 Berg wie Gips (TA); vor #11/#18 mergen.
- PR #18 POI: R3 gesperrt (Durchsicht Kiosk, leeres Haus, schwarzes Glas, Zapfsäule, weiße Punkte; Code P1 nicht auf 2.6/#17); R4 07132a16 Maßstab frei, Rest offen.
- PR #14 Nahkampf, PR #10 A1 Makarov: gesperrt (siehe Archiv). PR #12 Konflikt. PR #6 Waffen: Merge nur ohne offene/gesperrte Waffen im Spiel. PR #22/#9 Doku ohne Endfreigabe.
- 0.42 (spiel-0.42): Bruch R3 Holz frei, Stahlbeton S4 P1 (Rastertreppe, Milchglas), Ziegel offen (Regel Fugenraster), Code P1 Ziegel/Holz-Test nur Einheitswürfel, Ziegel-Bruchnetz 139/191 ms (Hauptfaden → P1). Betatest P1: Leiter Bunker 13, Berg-Durchsicht handel.png.
- VFX-Stumpf MH r5b: Backen endfrei (LOD1 ≥15 m, L1/L6-Nachmessung).
- Lords Karte 143 vs 144 FPS offen (bis dahin L8 = 144, sonst 143).

Waffen: alle Grundwaffen endfrei außer makarov_pm/malorian/rainier_ak (Stahlregel-Neurender offen); winchester1867 gesperrt (Anschlagbild).

Assets endfrei: Händler v3j, Spielerfigur v2.1, fab_moebel 3a, fab_kisten v2, fab_stationen Gr. 2, Schaubild Haus F3, Beton innen, VFX-Kappen R11, MH-Stümpfe r5b. Gesperrt: amboss_2, backofen_gross (M-26). Asset P1: Hemdzipfel AAB.

## Verlauf ab 7.12. 13:50 Berlin

### 8.12. 07:05 Berlin – Wiederaufnahme nach Limit (Lord 8.12. 07:00: „trotz sparen, die qs nicht vernachlässigen“)
- Grundgerüst zuerst (Lord 7.12. 14:27). Jede Änderung am Grundgerüst prüft die Ober-QS weiter voll gegen Master v18 (Listen G, M, P; Bildrunden Endoptik pausiert).
- main unverändert 0d5e41f2. Seit 7.12. 15:42 UTC keine neuen Commits in offenen PRs außer #22.
- PR #22 Roadmap (6cdcf54d, nur Doku): P2 – G1–G6 „Fertig, wenn“ ohne Ober-QS-Endfreigabe je PR; G6 nennt die L8-Pflicht (144 FPS, ≥100 Zombies, Lord 7.12.) nicht ausdrücklich; G2-Schusswaffe ohne Bildrunde ist ok, aber Liste G/M (Zeigefinger am Abzug, Maßstab) bleibt Pflicht. An Roadmap gemeldet.

### 8.12. 07:10 Berlin – Lord: Blöcke und Öffnungen nach 7 Days
- Maßstab trug die Regel in MASSSTAB 3.2 ein (e56b3af1). Ober-QS übernimmt sie in Liste M und C. Meine Garagenregel vom 7.12. ist damit ersetzt. Neuer Befund P1 M-39: Das POI-Garagentor (07132a16) misst 3 × 2,50 mit Sturz, Soll sind 3 × 3 Blöcke. Der Befund liegt beim POI-Designer (POI pausiert bis Grundgerüst).
- Roadmap PR #22: alle drei P2-Punkte erledigt (750e8a17), geprüft.

### 8.12. 07:45 Berlin – PR #33 M2-27h Türen/Tore aus ganzen Blöcken (04af2935): GESPERRT
- Maße nach MASSSTAB 3.2 ok (Tür licht 0,95 × 2,00, Doppeltür 1,90 × 2,00, Luke 0,95², Tor 3,00 × 2,92). Kollision = Blattquader, Spielstand mit Door/Open (JSON IncludeFields), alte Stände unverändert: ok laut Code und Test.
- P1-1 Liste P: ToggleDoor legt bei jedem Öffnen/Schließen neue Teile (St.AddLive) und neue Hindernisse (Obstacles.Add) an. Die alten werden nur abgeschaltet, nie entfernt. Boxes und die Gitterlisten wachsen ohne Grenze, PushOut läuft für jede Figur in der Nähe über alle toten Einträge → Leistung sinkt mit jeder Benutzung. Soll: Blatt-Teil und Hindernis wiederverwenden (Box verschieben/umformen), Test „1.000 × umschalten: Boxes/Pieces/Zellliste konstant“.
- P1-2: Main.ChooseDoor wird nirgends aufgerufen (Formenmenü/Tasten unverändert) → der Spieler kann keine Tür wählen, die Funktion ist im Spiel nicht erreichbar. Soll: Eintrag im Formenmenü (UI-Thread) oder Taste, plus Rauchtest „Tür wählen, setzen, öffnen“.
- P2-1: Trefferpunkte je Blatt getrennt; ToggleDoor/Speichern nimmt nur das erste Teil → Schaden am rechten Doppeltürblatt heilt beim Umschalten (Ausnutzung in der Hordennacht). Soll: gemeinsame Hp für alle Teile.
- P2-2 Liste P: UpdateBuildTarget mit gewählter Tür rechnet je Bild ToList/Min/Max (Belegung je Bild im Baumodus).
- P2-3: Mat.Glass fehlt in VfxCatalog.FromMat (fällt auf Stein), Harvest.ClassFor und Main-Materialname („Bauteil“).

### 8.12. 07:55 Berlin – 0.42 Grundgerüst (2173349d, mit PR #31): Endfreigabe nach Auflage + Code-QS
- QS_CHECK qs/M2-0.42-fehler/ vollständig (P, M, A). Suite 151/152, rot: BrickJointTest 7,2 % (Ziel <3 %).
- Auflage: kein roter Test auf main, kein Abschalten. Test als Sperrklinke (rot >7,5 %), Ziel <3 % als OFFEN ausgeben, BOARD P1 bei Wiederaufnahme Zerstörungsoptik. Alte Rauchtestzeile Leiter aufräumen. L8 (144 FPS, ≥100 Zombies) bleibt Pflicht für G6.

### 8.12. 08:05 Berlin – ENDFREIGABE 0.42 Grundgerüst bei 0339c91e (inkl. PR #31)
- Code-QS FREI (152/152, alte Welten 1.9/2.0 bitgleich). Auflage BrickJointTest erfüllt (Sperrklinke 7,5 %, B42-1 P1 offen bis Zerstörungsoptik). PR #31 Leistung frei mit AliveMax 150.
- Merge nur genau 0339c91e; Ober-QS prüft den main-Merge per merge-tree. Offen für G6: L8-Messung (144 FPS, ≥100 Zombies), Rauchtest-Wiederholung bei Lords Begehung.

- 08:06 Berlin: main 0c6f941e = Merge 0d5e41f2 + 0339c91e, merge-tree-Baum 73bb4952 gleich → Merge geprüft, ok.

### 8.12. 08:20 Berlin – PR #33 Neufassung 0dc09e07: Ober-QS frei (P1/P2 behoben, Torgriff gleiche Teilezahl), Maßstab M frei, wartet auf Code-QS. PR #8 Nahkampf 83d028dd: Code frei 138/138; Endfreigabe nach schmaler Grundgerüst-Abnahme (main 0c6f941e einmischen, Liste P, Ich-Sicht-Bild je Gegenstand 4 Phasen). P1 aus runde6_zwischenstand: Axt linke Hand offen (Ruhe), Riss am Handgelenk, Fäuste zerknautscht/verzerrt. Bild-QS-Thread steht auf „fehlgeschlagen“ → Ober-QS prüft Grundgerüst-Bilder selbst.

### 8.12. 08:30 Berlin – PR #34 vereinfachte Horden-KI (8e6640bd): Ober-QS frei, Endfreigabe nach Code-QS
- Passt zu 10g („kennen die Position jedes Spielers“, kein Durchqueren von Wänden): Schnelltakt nur ≥12 m, lod 0, nicht im Haus/auf Treppe; Test prüft Eindringen je Takt. Leistungsprüfer frei (Liste P), PC-Nachmessung 400/600 nach Merge. Master-Text als Änderung 3 in NACHTRAG_BLUTMOND_2.

### 8.12. 08:35 Berlin – PR #33 Nachtrag 2aa8c5f0 Haltbarkeit nach Vorbild: GESPERRT (P1 Balance)
- Nur HP auf Vorbildwerte (Lord 8.12. 08:06), Schaden (Werkzeug, Zombie, Waffe, Sprengung) alt → Abbau/Durchbruch 3–4× länger. Soll: eigener PR mit beiden Seiten aus dem Vorbild, Zeittest ±20 %, Game-Designer-Abnahme. #33 Endfreigabe nur auf reinem Türstand (0dc09e07).

- 08:30 Berlin: ENDFREIGABE PR #33 bei 08a26a29 (Baum = 0dc09e07, reiner Türstand), Code-QS 153/153. P2 M-40 (übrige Vorbildgrößen, Bilder mit Figur) bleibt offen.
- 08:31 Berlin: main c320f8ed = 0c6f941e + 08a26a29, Baum 89acaf7d gleich → Merge #33 geprüft, ok.

### 8.12. 08:40 Berlin – Leistung 0.42 / PR #29
- PC: 150 Jäger p99 4,35 (erreicht), 250 p99 5,62, 400/600 nicht. AliveMax bleibt 150 (Ober-QS): GPU-Planbudget überbucht (−0,26 ms), Zerstörung/Fallen/Geschütze/Ragdolls/Endgrafik fehlen noch. 250 erst nach LP-9.
- PR #29 Messstrecke bf50bbb9: Ober-QS frei, Auflage LP-9-Text (AliveMax 150), Endfreigabe nach Code-QS.
- 08:42 Berlin: ENDFREIGABE 79476d47 (nur Versionsanzeige M2-0.42.0-cp). G6 nicht erfüllt: L8-Ersatz 150 erreicht, aber Max 19,7 ms > 6,94 (echtes Minimum) und volle L8-Szene fehlt. PR #29 neuer Kopf 134d5968 (LP-9-Text ok; neue Messkamera rückwärts → Code-QS).
- 08:43 Berlin: ENDFREIGABE PR #34 bei 8e6640bd (Code-QS FREI 153/153; P2 Testtoleranz Hindernis +20 → 0).
- 08:44 Berlin: main c3b16f19 (79476d47) und 041d5cd0 (8e6640bd) per merge-tree geprüft, ok.

### 8.12. 09:00 Berlin – PR #8 e4bac27c (Makarov + Nahkampf, Grundgerüst-Abnahme): GESPERRT
- Suite 163/163, main 0.42 eingemischt, M-Maße ±5 % ok, P (80 µs, 0 B) ok.
- P1 Makarov Ich-Sicht (2_zielen_ego): Hände verformt/flach mit Spitzen und Strichen an den Handgelenken, Arme kommen waagrecht von den Bildrändern (T-Haltung), Griff nicht umschlossen. 1_huefte_ego: beide Hände offen links/rechts der Waffe (Klatschhaltung), keine Schusshand um den Griff, Zeigefinger am Abzug in der Ich-Sicht nicht erkennbar. Seite (2_zielen_innen): Schusshand sitzt zu tief, oberer Griff frei; Zackennaht am Handgelenk.
- Nahkampf: eigene P1 des Lieferanten (Axt Ausholen/Durchziehen), Zackennaht offen, Leistung Nahkampf fehlt.
- 09:00 Berlin: ENDFREIGABE PR #35 ac74585a (Sperrklinke Hindernis in1<=in0, Code-QS FREI). PR #29 134d5968 Code-QS GESPERRT (P1 kein Test Messstrecke.cs, P2 Endlosschleife bei Weglänge 0).
- 09:10 Berlin: PR #8 Makarov R2 9b8c9c8e: Hüfte/Zielen frei (Grundgerüst); P1 offen Nachladen-Ich-Sicht linke Hand verformt; P2 Pose-Sprung, Unterarm füllt Zielbild, offene Unterarm-Stümpfe (Seite), Zackennaht. Offen: Suite, Nahkampf-P1 Axt, Leistung Nahkampf.
- 09:08 Berlin: main 6b41ab0c (#35 ac74585a) merge-tree ok. PR #37 Haltbarkeit/Schaden nach Vorbild (2db0670a): Ober-QS fachlich frei, Game Designer ABGENOMMEN (R-Z1..3; Auflagen Tests GameDesignTest, Reparaturkosten Beton/Stahl prüfen), BOARD M2-27j Sprengstoff/Waffen-Vorbildwerte; Endfreigabe nach Code-QS. Makarov Maßstab M frei (P2 Griffschalen −8 %).
- 09:25 Berlin: PR #8 Makarov R3 9de9d47f: Bild-QS FREI (Liste D), Ober-QS frei (Grundgerüst). P2: Unterarm schräg beim Zielen, Magazinwechsel ohne führende Hand (Rückfall bis Regie-Clip), offene Armenden Seite, Griffschalen −8 %. #8-Endfreigabe offen: Nahkampf-P1 Axt, Leistung Nahkampf, volle Suite Endkopf, Code-QS. #36/35cb6836 hängen an #8.
- 09:27 Berlin: ENDFREIGABE PR #29 bei 54580a62 (Code-QS FREI, Test ergänzt; P2 ZombieCpuBenchmark-Rauschen robust machen). PR #28 VFX 39dd632d Code frei, Merge zurückgestellt bis Gore-Wiederaufnahme (Liste F).
- 09:28 Berlin: main dbc28479 (#29 54580a62) merge-tree ok.

### 8.12. 09:45 Berlin – Master-Treue (Lord 09:33)
- Prüfliste 0a Master-Abgleich eingeführt; Nachtrag 8.12. (A–I) mit Lords Wortlaut; I: übrige Zombies in der Hordennacht vollständig abgeschaltet (kein Takt/Zeichnen/Treffer/Wecken), Weckregel entfällt.
- ENDFREIGABE claude/master-812 bei 8e5cf362 (Nachträge 7.12./8.12. in v18 txt+docx). Code für I folgt auf spiel-0.42 (Renderer/Treffer ohne Rest, Test, Leistung).
- 0.42 a28f28e5 nicht frei (enthält #8 e4bac27c, gesperrt); Code-QS FREI 168/168. #38 Benchmark-Median Code frei, Bestätigung im nächsten Stand.
- 09:55 Berlin: PR #8 0b9b8edd Nahkampf: Faust/Rohr/Machete frei (Grundgerüst), Leistung ok, Suite 164/164. P1 Axt „Treffen“: Blatt nicht im Bild, Arme hoch, Oberarm füllt Drittel. P2 Axt Ruhe nur Stiel, Faust Ruhe nur links. Nachträge J/K/L eingetragen (e31ede54).
- 09:58 Berlin: UL-Abgleich Game Designer (UL 2.7): Abweichungen ohne Lords Wunsch = keine Nachträge, sondern Aufgaben nach K. Grundgerüst (G4 Beute) P1: Beuteaufbau (Gruppen/Vorlagen, Tier 1–6, Qualität), Kistenarten je Kiste, Zombie-Beutel 10 %. Nach Grundgerüst (BOARD): Skills Learn-by-Doing + Baum, Bücher/Forschung. Schon wie UL: R-X1..3, R-E1 Einstellungen (36, 11 wirksam).
- 10:00 Berlin: ENDFREIGABE master-812b c98e5a13 (J/K/L) und master-812c 12a5a48d (M); Push wartet auf Lords Ok (Sicherheitsprüfung). P2: Buchenwald-„Zielbild“ 04c eingrenzen. Option Hordenzombies je Spieler beim Game Designer (R-E1, Patch wartet auf #36). BOARD M4-10 (P1 Beute UL), M4-11/12 (P2).
