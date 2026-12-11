---
name: VFX Gore Teil 3 (ab Runde 11)
description: Stumpfkappen ab R11: gemeinsamer Körper, Stumpf-Kopie Bereich 32+, offene Punkte
---
- R10 gesperrt (Schulter-Haifischflosse oberarm_gegenlicht). R11-Fix: Schlüsselbeingewicht im 20-cm-Umkreis zu 85 % an den Brustkorb (bis 30 cm auslaufend).
- FALLE (7.12. ~00:00): Der Körper ist für ALLE Zombies gleich (Gore blendet nur Bereiche aus). Jede Gewichts-/Formänderung an Rumpfpunkten für einen Stumpf (EINFRIEREN, STAUCHEN, ANLEGEN, HAUTGEWICHT) wirkt auch bei heilem Glied → bei heilem Oberarm Horn über der Schulter. Immer Gegenprobe an Figuren mit heilem Glied (unterarm_*-Bilder).
- Lösung STUMPF-DOPPEL in kappen_neu.py (nur Arme 2/4): Zustand nach split_edges merken; geänderte Punkte doppeln, Original zurücksetzen. Geänderte Rumpfflächen: Original → Kindbereich (heil sichtbar), Kopie → Bereich 32+Kind; Kappen/Futter an die Kopie hängen. Shader (Commit 280e810): Bereich 32–43 nur sichtbar, wenn Bit (r−32) gesetzt.
- Beine NICHT doppeln: Hüftzonen beider Beine überlappen im Schritt (eine Fläche kann nur einem Kind gehören) → Hosenfetzen.
- Neue Asset-Eingabe 23:45 (Hemdzipfel-Fix, alt in vat/alt_vor_zipfel/) macht am rechten Oberschenkelstumpf einen abgelösten Stoffbogen mit Himmel (bein_gegenlicht); mit alter Eingabe sauber. An Asset-Thread gemeldet, Backen angehalten; R11 erst nach neuer Eingabe abgeben.
- Zipfel v2/v3/v4 (Hüftausnahme 20/30 cm, um Schnittmitte) rissen alle den Hosenrand am Beinstumpf auf → R11 (7.12. 00:45) auf alt_vor_zipfel an Bild-QS (Bilder runde11/), glb 93.430.096 B an Asset zum Backen. Projektordner lieferte große/neue Dateien vom Asset-Thread nicht (Sync-Lücke) → Skripte per Nachricht schicken lassen.
- R11 von Bild-QS FREI 7.12. 00:43 (Endfreigabe Ober-QS offen). P2 beim Asset: Hemdzipfel und steife Stofflappen am Hals stehen waagrecht ab.
- 7.12. 01:24 Endfreigabe Ober-QS; PR #4 (Blut/Gore, 280e810) gemergt als b08e721, VAT R11 in vat_kappen_neu/. Branch claude/project-thread-15c5lf auf main zurückgesetzt.
- Debug Bereichsnummer: im gore_test-Shader Bits als 0/1-Farben ausgeben (rg>>0 und rg>>3 in zwei Läufen). Blender-Analyse /tmp/kdbg/regnah.py (Flächen je Bereich um thigh-Gelenke).
