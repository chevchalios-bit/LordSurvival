# QS Lauf 18.12.2026 (c) – Weltmakro, Fernsicht, Tuerknoten (Master v19 Kap. 13d)

Noten nur nach Spielbild (Schulnote / von 10). Keine Familie ist "fertig". Bilder: `docs/qs/bilder_lauf_1812c/*_nachher.jpg` (Vorher: `docs/qs/bilder_lauf_1812b/bb1/`, gleiche Kameras 5 m / 20 m).

## Test
- NeueBloeckeTest allein (Import 22 s, build 0 Fehler): 54 von 56 bestanden. Fluegel-/Tuerkanaele jetzt gruen (kuehlraum_tuer_2x2 hat echten open/close), Maschendraht-Test (Fern-Schleier) gruen.
- Rot bleiben 2 fremde: Modelle/Masse (Bunkertuer ..._zerstoert, Gasflasche: Mass 0,6 statt Index) und Lampen/Tore (hallenleuchte_haengend ohne ls_light, bunkertor_doppel_3x2/3x3 ohne braucht_strom) – Eigner Block-Bauer, nicht angefasst.

## Noten (nur Spielbild)
| Familie | 5 m | 20 m | Befund |
|---|---|---|---|
| Beton (Shader beton_sicht, neue_bloecke) | 2- / 7 | 2- / 7 | Wand laeuft ueber Tafelgrenzen durch (kein Scan-Ausschnitt je Tafel mehr), nur noch die echten 2,5x1,25-m-Fugen; kein 1-m-Raster. |
| Stahlbeton | 2- / 7 | 3+ / 6 | Punktraster der Anker deutlich ruhiger, keine Punkte/Kacheln mehr; im 3x-Ausschnitt feine Waagerechte und leichte Gitterwirkung. |
| Holzwand | 3- / 5 | 3 / 5 | Weltmakro (Helligkeit/Waerme) wirkt kaum; senkrechte Stoesse auf dem 0,5-m-Staenderraster und Farbspruenge je Zelle weiter lesbar. |
| Maschendraht | 3 / 6 | 4 / 4 | 20 m: Rautenmuster bleibt sichtbar, ein weicher Schleier ist im Bild NICHT nachweisbar. |

## Wichtige Erkenntnis
- Die v2-Muster (`_muster1812/beton`, Regenlaeufer, Fleckung, Ankerloecher) sind in die TEXTUREN gebacken (Generator, Commit 39ca3a776). Shader-Aenderungen wirken dort nicht; das 1-m-Raster von "Beton v2" muss im Generator (Textur-Atlas, Variantenwahl je Zelle) geloest werden. Die Shader-Aenderungen wirken auf die Shader-Pfade (beton_sicht, wandset_stein beton_scan, wandduenn).
- Maschendraht: im Worktree fehlen die GLB-Quellen von bb2/zaun_draht_kette (nur .import, Szene aus dem Cache vom 02:25). Ob DrahtAlphaFerne dort greift (Materialname/extras), ist ungeklaert; nur Einheitstest. Naechster Lauf: GLB-Materialnamen pruefen.

## Geaendert
- `welt_makro.gdshaderinc` (2 Oktaven, 6 m / 2,5 m, 8 Hashes, keine Textur), eingebunden in verwitterung (Regenlaeufer/Schleier nur in Weltflecken), beton_sicht (zweiter Scan 2,6 m, Weltmakro, kein Scan-Offset je Tafel an Waenden, zweiter Scan-Massstab), wandset_stein Stahlbeton (zweite Oktave, Fleckungskontrast fern halbiert, Normalstaerke 1,6 -> 0,45 und Rauheit/AO ab 7-22 m, Ankerpunkte ab 10-26 m aus, 30 % der Tafeln ohne sichtbare Anker), wandduenn Holz (Weltmakro-Ton).
- Anisotrope Filter waren an allen Beton-Samplern schon gesetzt (project.godot Stufe 3), Mip-Bias nicht eingefuehrt.
- `draht_ferne.gdshader` + `DekoModelle.DrahtAlphaFerne`: ShaderMaterial statt AlphaHash (blend_mix, ab 8 m bis 16 m Deckung = mittlere Alpha, Mip 9).
- Tuerknoten: Test akzeptiert `blatt[n]`, `Fluegel[n]`, `tuer_<n>`. Lader (DekoModelle) hat KEINE Tuerlogik: keine Nutzung der Clips im Spiel, Kollision kommt vom Godot-Import (StaticBody unter dem Knoten). kuehlraum_tuer_2x2: open/close als Schiebe-Translation 1,7 m (konstante Spuren verwirft der Import; daher fehlte der Kanal). kuehlschrank_glastuer gehoert BB3: nicht angefasst.
- Export-Preset: exclude_filter `_muster*/*, _muster*/*/*, assets/vorschau_tmp/*, *.blend, *.blend1, *.md, *.psd, *.kra`. moebel_muster bleibt (Laufzeit). docs/, qs/, tests/ liegen ausserhalb des Projektordners game/.

## Nicht geschafft
- Leistung nicht gemessen (Regel R); Shaderkosten: Beton +2 Texturzugriffe nah, Stahlbeton +2 Lod-Zugriffe, Holz 4 Hashes.
- Holzwand-Raster nicht geloest (Stossraster/UV im Atlas, braucht Weltkoordinaten-UV fuer die Hoehe oder Generator).
- Volle Suite und Rauchtest nicht gelaufen.
