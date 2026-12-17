# QS_CHECK – Zombie-Platzhalter je Art (17.12.2026)

Auftrag: Lord 17.12. 14:13 „mach den besten Platzhalter“ (Koordinator: nur Gratis-/eigene Quellen, nichts aus 7 Days übernehmen, kein PC, frühestens 0.44, kein Merge ohne Ober-QS).
Branch `claude/project-thread-7evx48` (von main bcc9a00, Beta 0.43). Tafel: `/mnt/project-files/zombies_modelle/platzhalter/zombie_platzhalter_tafel.jpg`.

## Was gebaut ist
- `game/data/zombie_aussehen.json`: je Art (alle 35) Körper aus den 8 MakeHuman-Körpern, Ober-/Unterteil (Farbe ×1–3, Muster uni/original/Tarn/Karo/Hawaii/Leder/Jeans/Schutzanzug/zweifarbig/verkohlt), Kopf (Haar, kahl, Helm, Mütze, Maske, Kapuze, Hut, Haarfarbe), Haut (normal, verbrannt, mutiert, Frost, blass), Zerfall, Schalter (kurze Hose, Oberteil aus, kurze Ärmel, Kittel/Kleid, Gürtel, Handschuhe, Reflexstreifen, Brustladung). Jede Zeile hat eine Notiz, was Platzhalter ist.
- Teile-Masken `game/assets/zombies/*_teile.png` (512², L8, verlustfrei, 8 × 256 KB): aus den Netz-Teilen gebacken (`tools/zombies/aussehen_export.gd` + `aussehen_masken.py`, Klassen Haut/Haare/Oberteil/Unterteil/Schuhe/Augen/Kleinteil).
- `ZombieAussehen.cs` (Laden, Körperwahl je Art, Shader-Felder, Packen), `ZombieRenderer`: Körper = Art statt `Tint % 8`, Art/Variante in INSTANCE_CUSTOM (r = Clip + 32 × Variante, b = Art + Tönung); Leichen behalten Art und Variante (`Corpse.Species/Variant`).
- `zombie_vat.gdshader`: Umfärben nach Maske, Muster in Ruhehaltungs-Koordinaten, Kopfarten, Hautarten, Zerfall (Flecken, Adern), Augenglühen + Adern je Variante (Feral, Radiated, Charged, Infernal), Brustladung blinkt.
- Vorschau `Render/ZombieArtenVorschau.cs` (LS_ZA_GRUPPE 0–5).

## A – Auftrag
- [x] Aussehen-Feld je Art + Zuordnung beim Spawn (über Species im Sim, auch Leichen)
- [x] Artentypische Kleidung per Textur/Shader (Soldat oliv Tarn + Helm, Hazmat gelb + Maske, Feuerwehr mit Streifen + Helm, Schwester, Cop, Biker, Häftling orange …)
- [x] Verwesung/Wunden per Shader (Flecken, Adern; Blut der Albedo bleibt erhalten)
- [ ] Gratis-Kleidungsnetze (MakeHuman/Fab/Sketchfab): NICHT gemacht. Grund: jedes neue Netz braucht eine neue VAT (+30 MB je Körper) und einen PC-Lauf; das ist Phase 1–4 im Plan.
- [x] Ehrlich ausgewiesen: `platzhalter: true` in den Daten, Notiz je Art, Tafel-Überschrift, Testausgabe „PLATZHALTER“

## G – Tests (Cloud, Godot 4.7.2 mono, LS_TEST=GameDesign, 0 Fehler in der Gruppe)
- ZombieAussehen Daten: 35 Arten, 35 verschiedene Aussehen, die 10 häufigsten verschieden – grün (vorher rot: Crawler = Steve, behoben)
- ZombieAussehen Körper: Masken vorhanden, Frauenarten nur auf Frauenkörpern, jede Art nutzt alle ihre Körper – grün
- ZombieAussehen Packen: Clip/Variante/Art exakt, auch Halbgenauigkeit – grün
- ZombieAussehen Leiche: Art/Variante bleiben nach dem Tod – grün
- ZombieArten (3) weiter grün. **Volle Suite + Rauchtest noch nicht gelaufen** (Pflicht vor Merge).

## M – Maßstab
Unverändert (Größe je Art aus `zombie_arten.json`, Körper wie bisher).

## P – Leistung (Cloud, NICHT gemessen am PC – Pflicht vor Merge)
- Draw-Calls: unverändert (weiter ein MultiMesh je Körper und Stufe, Art steckt in den Instanzdaten).
- Speicher: +2 MB VRAM (8 Masken), keine neuen Netze/VAT. 0 B Belegung je Bild: `Put()` schreibt nur in vorhandene Puffer, `BodyOf` ist Feldzugriff.
- GPU: Fragment-Shader + 3 Texturabfragen (Maske, 2 Albedo-Mips) und 2–5 Rauschaufrufe je Pixel. Vorher/Nachher nur am PC im Release-Build messbar (L1/L6, Hordennacht 600). Schätzung: Zombie-Posten +0,05–0,15 ms bei 1440p; Risiko, weil der Posten laut Plan schon überbucht ist → Leistungsprüfer anmelden.

## V – Vergleich Vorbild / Optik (streng)
- Erkennbarkeit der Typen aus 5–10 m: **6,5/10**. Gut: Häftling, Hazmat, Feuerwehr, Arbeiter, Soldat, Holzfäller, Schwester, Screamer, Verbrannt, Varianten-Glühen. Schwach: Chuck/Frostclaw (Jackenform bleibt sichtbar), Yo/Skateboarder (Streifen des alten Hemds scheinen durch), Kopfbedeckungen ohne Krempe/Schirm, Kleider ohne Rockform.
- AAA-Optik gegen Echtfoto: **4/10** (Körper bleiben MakeHuman; Kleidung nur umgefärbt). Echtfotos konnten in der Cloud nicht geladen werden (Wikimedia nicht freigegeben), 7-Days-Bilder bewusst nicht verwendet (Lords Frage 2 im Plan offen).
- Damit unter der 8: nicht als FREI an Lord, nur als Zwischenstand.

## Master-Abgleich
- v19 Kap. 03 (Z. 307): „Wiederholungen durch unterschiedliche Silhouetten, Kleidung und versetzte Animationen reduzieren.“ → Kleidung je Art erfüllt (Platzhalter), Silhouetten NICHT (gleiche 8 Netze).
- v19 „Asset-Quellen“ (Z. 375): „Zum Testen dienen Zombies aus MakeHuman/MPFB (CC0) …, professionelle Modelle folgen für die Endfassung.“ → passt: Testkörper, Endfassung offen.
- v19 10e (Z. 707): „Gleiche Modelle gebündelt zeichnen, Animationsdaten teilen“ → erfüllt, keine neuen Bündel.
- Lizenzen: nur eigene Daten/Shader, Masken aus den vorhandenen CC0-Körpern. Nichts aus 7 Days oder Mods.

## Offen (P2)
1. PC: Leistung L1/L6 (Hordennacht 600) vorher/nachher, Release-Build.
2. Volle Suite + Rauchtest vor Merge, Ober-QS.
3. Streifen-Durchschein bei `uni` auf zm_mann_jung (Detail aus Mip 3,5 noch zu stark).
4. Echte Formen (Helm, Hut, Weste, Kleid, Kapuze, Crawler-Stümpfe) nur mit eigenen Netzen: Plan Phase 1–5.
