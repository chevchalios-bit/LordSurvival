# QS-Prüfbericht Verlauf 8.12. 21:00–22:00 Berlin (Archiv)

- 8.12. 21:04 Berlin: main 7b222aad geprüft: 2f38e13b #64 = 853ed53e OK, b66f5ad1 Rauch-Fix = f364b399 OK, 7b222aad Patch zeilengleich mit freigegebenem Patch. P1 Rauchtest main behoben.
- 8.12. 21:08 Berlin: Möbel 3c kommode_1/couchtisch_1: Bild-QS FREI (P2 Lack zu gepflegt, Kontaktschatten TA), Bau/Welt R58 UNGEPRÜFT (Debugbild, p95, Abstellfläche, LOD fehlen) → keine Endfreigabe.
- 8.12. 21:16 Berlin: PR #65 (dfb26d55, nur tools/nachtlauf.ps1, PS 5.1 stderr-Fix) gelesen: ok, konfliktfrei. P2: fehlgeschlagener git pull sollte auch in KURZ.txt/Discord-Zeile stehen. ENDFREIGABE nach Code-QS (vor 3 Uhr nötig).
- 8.12. 21:16 Berlin: **ENDFREIGABE Ober-QS #65 (dfb26d55)** – Code-QS frei, nur Skript, konfliktfrei; P2 pull-Warnung in KURZ.txt.
- 8.12. 21:17 Berlin: #65 neuer Kopf 42008876 (+3 Zeilen pull-Warnung in KURZ/Discord, gelesen, ok). Freigabe dfb26d55 ersetzt: ENDFREIGABE gilt für 42008876, sobald Code-QS das Delta frei meldet.
- 8.12. 21:17 Berlin: **ENDFREIGABE Ober-QS #65 (42008876)** – Code-QS Delta frei; P3 Überspringen nach gescheitertem Pull ohne KURZ-Warnung (später).
- 8.12. 21:18 Berlin: #65 42008876 ENDFREIGABE ZURÜCKGEZOGEN: Merge ändert zusätzlich tests/results/testbericht_M1.md (−61) + karte_LORD-16.png (Beifang, vom Spiel-Thread gefunden). Eigenes Versäumnis: nur Diff-Kopf gelesen, nicht --stat gegen merge-tree. Regel ab jetzt: vor jeder Endfreigabe 'git diff --stat main merge-tree(main,Kopf)' vollständig. Neuer Kopf mit Rücksetzung → erneut prüfen.
- 8.12. 21:18 Berlin: KORREKTUR: Nachprüfung zeigt, merge-tree(origin/main 7b222aad, 42008876) ändert NUR tools/nachtlauf.ps1 (+12/−2). Kein Beifang gegenüber main; Spiel-Thread vergleicht vermutlich gegen lokalen Stand mit erzeugten tests/results. ENDFREIGABE #65 42008876 bleibt gültig.
- 8.12. 21:24 Berlin: Kisten-/Rucksackfenster 8b84973c (qs/kistenfenster/): Cloud Rucksack 0,3 ms (vorher 36), Kiste wieder 0,6–0,9 ms (vorher 40). Weiter gesperrt bis PC-Release (Leistungsprüfer nach 23 Uhr, ≤13,99 ms auch ERSTES Öffnen) + Code-QS-Delta.
- 8.12. 21:36 Berlin: **ENDFREIGABE Ober-QS Möbel 3c kommode_1 + couchtisch_1** (Asset, noch nicht verbaut): Bild-QS, Maßstab, Bau/Welt R58b frei; Fab-Standardlizenz gratis ok; Liste P 1 DC, Kollision ≤1000 Dreiecke, LOD per Import + Sichtende 40 m (beim Einbau messen). P2 Lack gepflegt, Tisch 0,26 m. Discord 362–363.
- 8.12. 21:37 Berlin: Discord Möbel 362–363 gesendet. Nächste Nr. 364.
- 8.12. 21:48 Berlin: **ENDFREIGABE Ober-QS stehlampe_holz** (Bild/Maßstab/Bau-Welt frei, Fab-Standard). schrank_gross GESPERRT (Bau/Welt P1 C-b Deckfläche 1,13 cm > 1 cm; Bild-QS frei, P2 glänzend). Discord 364.
- 8.12. 21:48 Berlin: Discord Stehlampe 364 gesendet. Nächste Nr. 365.
- 8.12. 21:58 Berlin: **ENDFREIGABE Ober-QS haengeleuchte** (Bild/Maßstab/Bau-Welt frei; P2 Glas flach). tischlampe: Bild + Bau/Welt frei, aber 0,20 m wirkt neben Kommode wie Spielzeug → Maßstab entscheidet (Nachtrag P authentisch), bis dahin keine Endfreigabe. schrank_gross: Deckelebene 0,00 cm, wartet Bau/Welt-Debugbild.
- 8.12. 21:59 Berlin: tischlampe GESPERRT (Maßstab P1: 0,20 m, Soll 0,35–0,60 m) → ersetzen, nicht strecken, bis dahin nicht im Musterhaus.
