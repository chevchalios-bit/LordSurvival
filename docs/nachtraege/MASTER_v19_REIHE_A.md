# Master v19 Nachträge Reihe A (aus Branch, unverändert)

## S19 Ausrüstung und Zielen nach Idee „Scavenger UI“ (Lord 11.12. 18:09, Nexus-Mod 14428 als Ideengeber, nur Mechanik, nichts übernommen)
- Quelle der Idee: Mod „Scavenger UI“ für 7 Days to Die. Übernommen wird nur die Spielidee; kein Code, keine Texte, keine Assets. Rangfolge bleibt Lord > Undead Legacy > 7 Days (Lords Werte und UL-Regeln gehen vor).
- Vier Teile, Reihenfolge: (1) Bild-in-Bild-Zielfernrohre, (2) Rasterinventar, (3) Gewicht und realistische Ausrüstung (Traglast), (4) Waffenteile und Zusammenbau. Nicht gewünscht: Magazine als eigene Gegenstände, Medkit-Rad (Lord nannte sie nicht).
- S19.1 PiP-Scopes: Beim Zielen zeigt eine zweite Kamera die Vergrößerung nur innerhalb der Linse; Rest des Bildes unvergrößert. Je Zielfernrohr eigener Rahmen, Absehen, Vergrößerung (Werte, z. B. Rotpunkt 1x, 4x, 8x). Zweite Kamera läuft nur beim Zielen, mit eigener Auflösung und Sichtweite. Leistung: Liste P gilt (Messung vorher/nachher, Bild unter 13,99 ms, 0 B je Bild).
- S19.5 MOD-SLOTS AN WAFFEN (Lord 11.12. 20:20, FESTE REGEL, wie 7 Days; gilt für alle Anbauteile): Jede Schusswaffe hat Mod-Slots mit Typ (Visier, Mündung, Unterlauf …). Ein Anbauteil (Zielfernrohr, Rotpunkt, Schalldämpfer …) liegt zuerst als Gegenstand im Gepäck und ist erst an der Waffe und wirksam, wenn der Spieler es in einen passenden Slot der Waffe einsetzt. NIE automatisch aufsetzen, auch nicht „wenn im Gepäck“. Ausbauen legt das Teil zurück ins Gepäck. Der Zustand gehört zur Waffe und wird gespeichert (passt zu Kapitel 06: „Einbauten“ bleiben am Gegenstand erhalten). Bedienung später im Waffen-/Rasterfenster nach 12a (Slots wie 7 Days).
- Hinweis S19.2 / 12a: 12a verlangt die Oberfläche „sehr stark nach Undead Legacy“. Das Raster ist Lords Wunsch vom 11.12. (Lord geht vor); Fenster-Aufbau, Anordnung und Farbcodierung der Qualitätsstufen bleiben nach UL, nur der Rucksack wird zum Raster. Vor dem Bau legt der UI-Designer die Vergleichstafel an (12a „Vorgehen“).
- S19.2 Rasterinventar: Gegenstände belegen B×H Felder nach Größe, Drehen mit R, Platzieren und Stapeln. Ersetzt das Slot-Inventar (Annahme, Lord kann widersprechen). Größen und Gewichte aus dem Katalog.
- S19.3 Gewicht und Traglast: Jeder Gegenstand hat Gewicht; Überlast verlangsamt. Rucksack, Taschen und Rüstung schalten zusätzliche Raster-Reihen frei und erhöhen das Limit.
- S19.4 Waffenteile und Zusammenbau: Waffen aus Einzelteilen (Anbauteile getrennt, Zusammenbau im Menü), anschließend an die Waffen-Umwandlung (waffen-design).
- Prüfung: je Teil Test und QS_CHECK.md; Optik mit Vorher/Nachher-Spielbild; UI nach UL-Vorbild und Bild-QS.

## S20 Real Limbs: abtrennbare Gliedmaßen bei Zombies (Lord 11.12. 18:33, vorgemerkt „für später“)
- Zombies bekommen später abtrennbare Gliedmaßen (Arme, Beine, Kopf) bei Treffern, Idee wie die gleichnamige 7DtD-Mod; nur die Idee, nichts aus der Mod übernommen.
- Anknüpfung: vorhandene Gore-Stümpfe der MakeHuman-Zombies (VFX/Gore) und Zombie-Treffzonen. Abgetrennte Teile als eigene Objekte mit Physik, Lebensdauer begrenzt (Leistungsbudget Liste P, Hordennacht ≥100 Zombies, Effekte einstellbar in Stufen).
- Folgen im Spiel (Kriechen ohne Beine, Verhalten ohne Arm) mit Game Designer klären. Nicht vor PiP-Scopes und Rasterinventar.

## S21 „Nanite-light“ für Wälder (Lord 11.12. 18:37, vorgemerkt „für später“)
- Eigenbau in Godot, kein volles Nanite: automatische LODs je Baum (z. B. meshoptimizer), GPU-getriebene Instanzen mit Compute-Culling (Frustum + Verdeckung), Occlusion Culling und Impostors (Octahedral) für ferne Bäume.
- Ziel: dichte Wälder bei 144 echten FPS ohne sichtbaren Verlust (Liste P, Bild unter 13,99 ms, 0 B je Bild, Messung nur im Release-Build am Lords PC). Qualität einstellbar in Stufen.
- Zuständig später: Technical Artist, Welt, Leistungsprüfer. Nicht vor PiP-Scopes und Rasterinventar.

## S22 Dynamisches, realistisch fließendes Blut (Lord 11.12. 18:46, vorgemerkt „für später“, erweitert 10f Absatz „Blut“)
- Stand im Master: 10f beschreibt prozedurales Blut (Spritzer nach Schlagrichtung, Lachen unter Toten, Eintrocknen, Budget 256 Decals und 64 Lachen). Nicht beschrieben war das Fließverhalten; das kommt hier dazu.
- Verhalten (Lords Vorgabe 6.12., VfxBloodFlow): Blut ist dickflüssig, fließt langsam, bleibt liegen, läuft an Wänden herab, tropft ab, bildet unten eine neue Lache und reagiert auf den Untergrund (Neigung, Material, Saugfähigkeit, Wasser/Regen verdünnt). Kein echtes Fluidsystem; Näherung per Shader, Decals und wenigen Tropfenpartikeln.
- Leistung: gehört in das Gore-/Blutbudget nach 10f (0,8 ms GPU, 0,3 ms CPU, Liste P), Fließeffekte nur nah und sichtbar, sinken zuerst bei Knappheit; einstellbar in Stufen.
- Zuständig später: VFX-Rolle mit Technical Artist und Leistungsprüfer. Nach PiP-Scopes und Rasterinventar.
