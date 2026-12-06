# Waffen aus Lords 7DtD-Mods (vorbereitet für den Einbau)

Je Waffe ein Ordner `<schluessel>/`. Einbau, Verhalten und Animation macht die Waffen-Rolle; hier liegen nur die Rohdaten.

| Datei | Inhalt |
|---|---|
| `<schluessel>.glb` | Ich-Sicht-Modell. Meter, Y oben, Lauf zeigt nach -Z, rechts = +X. Getrennte Knoten mit Ursprung am Drehpunkt bzw. in Ruhelage: `Rahmen` (Kinder `Hahn`, `Abzugteil`), `Schlitten` (fährt entlang +Z zurück), `Magazin` (Ursprung an der Einsteckstelle, Kind `Patrone`). Marker als leere Node3D: `Muendung`, `Hand_R`, `Hand_L` (Stützhand), `Hand_L_Magazin`, `Abzug`, `Visier_Kimme`, `Visier_Korn`, `Auswurf`; `Ref_Izayo_*` nur zum Vergleich. Animationen nur für Waffenteile. |
| `<schluessel>_boden.glb`, `<schluessel>_boden_lod2.glb` | Welt-LODs nur mit Standardausstattung, je ein Netz: LOD1 ca. 50 %, LOD2 ca. 15 % (TA 6.12.: Sichtweite ca. 40 m). LOD0 = `<schluessel>.glb` für die Ich-Sicht, ungekürzt. |
| `<schluessel>_albedo.png`, `_normal_gl.png`, `_orm.png` | Texturen in Originalauflösung (Normal OpenGL, ORM = AO/Rauheit/Metall); beide GLB verweisen darauf. Endgültige Materialien entstehen in Godot. |
| `<schluessel>_werte.json` | Originalwerte aus Lords items.xml mit Einheit, Rezept, Forschung, Lizenz. |
| `<schluessel>_anim_vorlage.json` | Ereignisliste in Sekunden je Ablauf (nachladen_leer/teil, schuss, ziehen …) und Keyframe-Spuren der Teile im Godot-Raum. Nur Timing-Vorlage. |

Werkzeug: `tools/waffen/` (Python 3, numpy, Pillow, bpy). Beispiel:
`python3 -I tools/waffen/makarov_pm.py "<Kopie von I:\7 Days Mods>\Makarov_Kit" game/assets/waffen/makarov_pm` und danach `vorschau_lod.py <glb> <ordner> <schluessel>` (LOD1 + Vorschaubilder).
Vorschaubilder liegen in den Projektdateien `lordsurvival/assets/waffen/<schluessel>/vorschau/`.
Lords Mod-Ordner wird nur gelesen, nie verändert.

## Anbauteile und Varianten (seit Malorian/Rainier AK)

Lord 6.12.: Jedes Anbauteil soll im Spiel seinen Zweck erfüllen. Schalldämpfer machen leiser, große Magazine fassen mehr, Lampen leuchten, Laser zeigen einen Punkt und Visiere verbessern das Zielen.

- Im GLB trägt jedes Teil in `extras` den `steckplatz` und den Wert `standard` (ob es ab Werk dran ist). Nicht-Standardteile sind beim Laden sichtbar. Das Spiel blendet sie nach Ausstattung ein oder aus.
- In `<key>_werte.json` steht unter `anbauteile` jedes Anbauteil aus Lords Mod: `art`, `steckplatz`, `modell_knoten` (welche Knoten sichtbar werden), `wirkung` (Kurzbeschreibung), `gewicht_kg`, `handelswert`, `effekte` (Originalwerte). Bei `perc_add` heißt +0,1 = +10 %, bei `base_add` wird der Wert addiert. Dazu kommen `waffe_aendert` (z. B. Schussklang, Zielversatz) und `ausloeser` (z. B. Lichtquelle mit Position `pos_godot`).
- Lampe und Laser ohne eigenes Modell haben Marker (`Lampe`, `Laser`). Weitere Marker: `Muendung_*` je Laufart und Mündungsaufsatz, `Visier_Holo_Punkt`, `Spannhebel`.
- Griffe und Lackierungen sind Material-Varianten unter `varianten/<gruppe>_<name>/`. In `_werte.json` steht unter `varianten` je Variante, welches Material welche Texturen bekommt. Gleiche Normalen liegen nur einmal in `varianten/_normalen/`.
- `eigene_eigenschaften` enthält Lords Sonderwerte aus der Mod, z. B. `RakTracker` (Bewegungsmelder: Reichweite m, halber Winkel, Pulse) und `RakSwing` (schwingende Anhänger).

## MP9 (B&T), Stand 6.12.2026
- 32 Anbauteile je mit Steckplatz (`farbe`, `magazin`, `schaft`, `muendung`, `visier`, `licht_laser`, `unterschiene`), Werte in `mp9_werte.json` → `anbauteile`.
- Regeln aus Lords Mod: je Steckplatz ein Teil; `unterschiene` = Vordergriff ODER X400; X400 nur mit Schalldämpfer (hängt unter `Schalldaempfer`); `modMP9StockNone` blendet beide Schaftteile aus.
- Marker: `Visier_<Name>_Punkt` je Visier (Mitte Absehen), `Lichtpunkt_*`, `Laserpunkt_*` (geschätzt), `Hand_L_Vordergriff_*` (vorläufig: Mitte der Griffbox), `Spannhebel`.
- Texturen in Originalauflösung, verlustfrei (Lord 6.12.: Reduzierung nur ohne Qualitätsverlust und nur als letztes Mittel).

## Glock 21, Stand 6.12.2026
- Knoten: `Rahmen` mit Farbteilen `Griffstueck_Schwarz/FDE/Oliv`; leerer `Schlitten` (fährt +Z zurück) mit `Schlitten_Schwarz/Edelstahl`, `Schlitten_Teile`, Visieren und Schalldämpfern; leerer `Magazinschacht` mit `Magazin`/`Magazin_Verlaengert`.
- 8 Anbauteile aus Lords Mod (Nachtvisier, DeltaPoint, 2 Schalldämpfer, Magazin +13, 3 Farben). Laser und Lampe sind in Lords Mod Grundspiel-Teile ohne eigenes Modell: Marker `Schiene_Unten`.
- Standardausstattung LOD0 hat ca. 78.800 Dreiecke (Rahmen allein ca. 55.000), also über dem TA-Rahmen von 60.000. Nicht gekürzt (Lord: nur als letztes Mittel); Entscheidung beim TA.

## M1911, Stand 6.12.2026
- Knoten: leerer `Rahmen` mit `Rahmen_Schwarz/Silber`, `Hahn`, `Abzugteil`, Visieren `Visier_Kobra/MicroT1/Vortex`; `Schlitten` mit Farben, Nachtvisier, DeltaPoint, Kompensatoren und 4 Schalldämpfern; Magazin normal/verlängert.
- 13 Anbauteile. Lords XML enthält auch M9A1-Teile; die gehören zu einer anderen Waffe und sind hier ausgelassen (`mods_nur_konfig`).

## Revolver .357 Magnum (8 Schuss), Stand 6.12.2026
- Quelle ist kein Kit-Export, sondern Lords FBX: `tools/waffen/fbx_zu_kit.py` legt Teile im Kit-Format an (Skala 1,15, Versatz 0/0,076/0,076 wie Lords Mod), danach `kit_zu_glb.py konfig/revolver357.json`. Fertige PBR-Texturen werden nur gepackt (`pbr_tex`).
- Knoten: `Rahmen` → `Kran` (Drehpunkt auf der Kranachse, schwenkt um eine Achse parallel zum Lauf) → `Trommel` (dreht um die Laufachse, 45° je Schuss) → `Auswerferstern` (schiebt entlang +Z) und `Huelse_0..7` mit je `Geschoss_k`. Kammer k liegt bei 90° + 45°·k. Dazu `Hahn`, `Abzugteil`, `Trommelriegel`, `Trommelstopp`.
- Patronenzustand wie in Lords Mod: geladen = `Huelse_k` + `Geschoss_k` sichtbar, abgeschossen = nur `Huelse_k`, leer = beides aus. Nachladen einzeln, je Patrone 0,85 s, Feuertaste bricht ab.
- 2 Anbauteile: Rotpunkt (`Visier_Rotpunkt` + `Schiene_Oben`, Marker `Visier_Rotpunkt_Punkt`) und Lampe (`Lampe`, Marker `Lichtpunkt_Lampe`). Grundwaffe ohne beides.
- Keine Bewegungsdaten in Lords Mod (nutzte Grundspiel-Arme); `revolver357_anim_vorlage.json` beschreibt nur die Abläufe.

## HK MP5A5, Stand 6.12.2026
- Knoten: `Rahmen` (mit Vordergriff), `Spannschieber` (Spannhebel vorn links, Marker `Spannhebel`), `Magazinschacht` mit `Magazin`.
- Keine eigenen Anbauteile in Lords Mod. Erlaubt sind nur Grundspiel-Seitenteile (Lampe/Laser, Marker `Seite_Anbau`); Visiere, Schalldämpfer, fremde Magazine und Schaft sind gesperrt.
- `Hand_L` liegt mittig am Vordergriff (Lords Mod: linke Faust am Vordergriff). Kimme/Korn sind aus der Geometrie geschätzt; Lords Zielwerte stehen in `hinweis_marker`.

## FN P90, Stand 6.12.2026
- Knoten: `Rahmen` (Metallteile), `Gehaeuse_Standard` und 9 Lackierungen `Gehaeuse_<Name>` (je ein ganzes Gehäuse, ersetzt das Standardgehäuse), `Abzugteil`, `Spannschieber`, `Magazin` (liegt oben) mit `Zubringer`.
- 16 Anbauteile: 3 Visiere (`Visier_UH1/PK06/OKP7`, je `Visier_*_Punkt`; das Notvisier `Visier_Kimme_Korn` wird dabei ausgeblendet), 4 Mündungsteile (`Muendung_*` je Teil), 9 Lackierungen. Dazu Grundspiel-Laser und -Lampe links am Visiergehäuse (`Seite_Anbau`, `Lichtpunkt_Seite`).

## FN FAL, Stand 6.12.2026
- Knoten: `Rahmen` (Gehäuse, Griff, Schaft), `Spannhebel_Teil`, `Magazinschacht` mit `Magazin_20` (Standard), `Magazin_30`, `Magazin_60`, `Magazin_Regenbogen`; `Handschutz_Standard` bzw. `Handschutz_Einhorn` mit `Einhorn_Horn`; `Muendungsbremse` (Standard) oder `Schalldaempfer`; `Zweibein`, `Lampe`, `Laser`, `Visier_Reflex/Holo/Punkt`.
- 10 Anbauteile mit Lords Werten. Marker: `Visier_*_Punkt` je Visier, `Lichtpunkt_Lampe`, `Laserpunkt`, `Muendung_Schalldaempfer`. Hände und Abzug sind geschätzt.
- Lords Mod hatte in der Ich-Sicht Izayo-Arme; diese sind nicht übernommen (ROT, Arme kommen von der neuen Spielfigur).

## M4 Modular, Stand 6.12.2026
- Knoten: `Gehaeuse` (Upper+Lower), `Ladehebel`, `Abzugzunge_Standard/_Flach`, `Handschutz_Keymod` (Standard) / `_Klassisch` / `_DMR` / `_MK18`, `Schaft_Klassisch` (Standard) / `_DMR` / `_LightV` / `_Rohr`, `Griff_Standard/_Elvi/_Loch`, `Vordergriff_Vertikal/_Angewinkelt`, `Magazinschacht` mit `Magazin` (30), `Magazin_Gross` (40), `Magazin_Leicht`, `Muendungstraeger` mit `Muendungsfeuerdaempfer` (Standard), `Muendungsbremse`, `Schalldaempfer`, `Schalldaempfer_Mono`.
- Je Steckplatz genau ein Teil. Der Mündungsträger sitzt für den Keymod-Handschutz. Bei anderem Handschutz ihn (samt Mündungsmarkern) um den Laufversatz nach vorn (-Z) schieben: Klassisch 0,04144 m, MK18 0,01397 m, DMR 0,14884 m. Der klassische Handschutz hat keine Schiene und sperrt die Vordergriffe.
- Keine Visiere (Lords Mod hat keine), Zielen über `Visier_Kimme`/`Visier_Korn`. Marker `Hand_L_Vordergriff_*` je Vordergriff, `Muendung_*` je Mündungsteil. Hände, Auswurf und Spannhebel geschätzt.
- 16 Anbauteile mit Lords Werten. Kein Verschluss-Netz im Modell, die Staubschutzklappe ist starr.


## MG42, Stand 6.12.2026 (erste Waffe aus Lords fertiger Mod)
- Quelle: `zz_UL_LordWaffen/Resources/MGs/mg42.unity3d` über `tools/waffen/bundle_zu_kit.py`, Texturen verlustfrei aus MG42_Kit, Werte aus `zz_UL_LordWaffen/Config`.
- Knoten: `Gehaeuse`, `Deckel` (Drehpunkt am Scharnier), `Spannhebel`, `Gurtkasten` mit `Gurt` (7 Patronen), `Lauf_MG42` (Standard) mit `Zweibein`, `Lauf_MG34`, `Schalldaempfer`.
- Marker: `Muendung`/`Muendung_MG34`/`Muendung_Schalldaempfer`, Kimme und Korn je Lauf, `Seitenmontage` und `Lichtpunkt_Lampe` (Grundspiel-Laser/-Lampe), `Visierpunkt_Reflex`/`_Zielfernrohr` (Visiere an der MG42 gesperrt). Abzug, Auswurf, Spannhebelgriff geschätzt.
- 6 Anbauteile: MG34-Lauf, eigenes Zweibein, Schalldämpfer, Laser, Lampe, Grundspiel-Zweibein (gesperrt).

## Abgleich mit Lords fertiger Mod (zz_UL_LordWaffen), 6.12.

Quelle ist ab jetzt Lords fertige Mod (`Mods/zz_UL_LordWaffen`, Bundles + Config-XML), gelesen mit `tools/waffen/bundle_zu_kit.py`. Texturen kommen verlustfrei aus den gleichnamigen Kit-PNGs (die Bundle-Texturen sind DXT/BC7-komprimiert).
Die früher aus den Kits gebauten Waffen wurden Teil für Teil gegen die Bundles verglichen:
- gleich: makarov_pm, malorian, mp9, glock21, m1911, revolver357, mp5a5, fal, m4modular, svd
- angepasst: rainier_ak (lose Abzugszunge weg, Anhänger unter Glücksbringer), p90 (50 Patronen im Magazin ergänzt), mossberg590 (6 Visiere, die nur im Kit lagen, entfernt)
- direkt aus dem Bundle: mg42

## Vorschaubilder

Nur noch aus der Spiel-Vorschau-Szene des TA (`assets/materials/spiel_vorschau.tscn`, siehe docs/VORSCHAU.md) mit `src/Render/WaffenVorschau.cs`. Aufruf: `python3 tools/waffen/godot_vorschau.py <key>`; danach `tools/waffen/qs_check.py <key>` für QS_CHECK.md (Sichtpunkte in `konfig/qs_sicht.json`). Ablage: Projektdateien `lordsurvival/assets/waffen/<key>/vorschau/`.

## MP9-N (B&T), Stand 6.12.2026 (aus Lords fertiger Mod)
- Quelle: `zz_UL_LordWaffen/Resources/SMGs/mp9.unity3d`, Prefab MP9N; Texturen verlustfrei aus MP9_Kit/Data/tex. Item `gunHandgunT3BTMP9N`, Anbauteile mit `installable_tags` modsMP9N.
- Fester Vordergriff im Gehäuse (Marker `Hand_L` aus Lords Handbeschreibung). Die 9 Zusatz-Vordergriffe und die Farbe Tan gibt es in Lords Mod nur für die MP9, deshalb hier nicht.
- 23 Anbauteile: Magazin 20, Schaft eingeklappt/ohne, Schalldämpfer, M600V, X400 (nur mit Schalldämpfer), PEQ-15, DBAL, 15 Visiere.
- Dreiecke Standardausstattung 141.387 (Lords Original-Gehäuse), über dem TA-Rahmen von 100k; nicht reduziert (Lord: nur als letztes Mittel), an den TA gemeldet. Boden-LODs 70.693 / 21.208.

## Gesperrte Anbauteile
- `qs_gesperrt: true` im GLB-Extra und in der Konfig: Teil bleibt mit Steckplatz und Werten im Modell (Lords Regel „alle Anbauteile“), ist aber von der QS gesperrt und muss ersetzt werden.
- mg42 `Schalldaempfer`: Grundspiel-Teil mit 4×4-Farbfläche, formlos, fast schwarz.

## Materialregel der TA (6.12., gilt für alle Waffen aus Spec/Gloss-Kits)
- Rauheit = 1 − Glanz^0,8. Metall nur auf Metallteilen: Metallwert 0,75–0,9, Rauheit mindestens 0,42 (brüniert/parkerisiert) bzw. 0,28 (blank).
- Holz, Kunststoff, Gummi, Stoff: Metallwert 0, Albedo = reine Diffuse (keine Spec-Farbe eingemischt), Rauheit mindestens 0,55 (Holz), 0,5 (Kunststoff), 0,8 (Gummi), 0,85 (Stoff).
- Holz wird automatisch erkannt (farbige, rötlich-braune Diffuse bei grauer Spec). Kunststoff lässt sich aus den Spec-Karten nicht sicher erkennen (Mossberg-Polymerschaft und FAL-Griff haben helle Spec), deshalb legt die Konfig je Material fest: `"oberflaeche": {"<fnmatch-Muster>": "metall|blank|holz|kunststoff|gummi|stoff"}`.
- Makarov PM (fertige PBR-Texturen aus dem Sketchfab-Paket) ist nicht betroffen.

## Neu aus Lords fertiger Mod (6.12. abends)
- **M249** (m249.unity3d, Combined Arms NV, ROT): 19 Anbauteile mit Werten. Visiere sitzen auf dem Zuführdeckel (Eltern = Deckel, klappen mit). Kimme = Mitte der Lochkimme, Korn = Kornspitze, aus der Geometrie gemessen. Nachlade-Vorlage = Grundspiel-M60 (gleiche Knoten Handle/Ammo, Lock, Cover).
- **RS2 M60** (rs2m60.unity3d, ROT): eigenes Zweibein, Grundspiel-Schalldämpfer (wie MG42 QS-gesperrt, 4x4-Farbfläche), Laser/Lampe als Grundspiel-Teile an Seitenmontage_Laser/_Lampe.
- **FN SCAR-H** (scar.unity3d, Sketchfab, GELB): Klappvisier hoch/ab, EOTech, Vordergriff, langes Magazin, Kompensator, Mündungsbremse, Schalldämpfer. Grundspiel-Laser/Lampe erlaubt (Tag sideAttachments), Lords Mod setzt dafür keine eigene Lage.
- **AR 181** (ar181.unity3d, GELB): sehr einfaches Modell (4,6k Dreiecke), Schalldämpfer; Kimme fest (modAR181Reflex ohne Wirkung, nur für alte Spielstände).
- **M4 Block II** (m4blockii.unity3d, Sketchfab, GELB): Klappkimme, EOTech, Schalldämpfer, Vordergriff, Lampe. 75,9k Dreiecke Standard.
- Kar98k, Mosin, Winchester und FG42 wandelt der Helfer-Thread um.
- Lords Mod-Modelle sind teils größer als die Originale (Pistolen etwa Faktor 1,105, Helfer-Messung). Unverändert übernommen; ob auf Echtmaß skaliert wird, entscheidet der Waffen-Designer.

## QS-Nachbesserung und Echtmaß (6.12. abends)
- Stahl (brüniert/phosphatiert, alle Metallflächen ohne eigene Angabe): neutral grau, Grundfarbe auf sRGB ≈ 56 abgedunkelt (Verhältnisse in der Textur bleiben), Rauheit mindestens 0,45, also kein Chrom. Konfig `stahl_helligkeit`/`stahl_rau_min` je Waffe änderbar.
- `blank` behält die Farbe (Rauheit ≥ 0,28): Messing, Patronen, Hülsen (Standardmuster `*Ammo*`, `*Rnd*`, `*Bullet*`, `*Brass*`, `*Casing*`) und Lords Lackier-Varianten der Malorian.
- Echtmaß (Waffen-Designer): Konfig `skala` skaliert Netze, Drehpunkte, Marker, Animationswege und `pos_godot`; `_werte.json` enthält `skaliert`, `echtlaenge_m`, `laenge_mod_m`, `hinweis_skala`. Skaliert: Glock 21 (0,893), M1911 (0,875), P90 (0,967), Rainier AK (0,906), M249 (0,931), Mossberg 590 (0,921). Geprüft und gleich: FAL, SVD, MG42, RS2 M60. Nicht skaliert, weil das Bezugsmaß unklar ist (Schaftlage, Vorbild, Fantasiewaffe): MP9, MP9-N, MP5A5, M4 Modular, M4 Block II, SCAR-H, AR 181, Revolver, Malorian, Makarov (Länge +3,7 %, Höhe −4,3 %).
- Makarov: Standardmagazin bündig im Griff (Lords Magazin, Überstand von 42 mm in den Griff geschoben, ohne Netzverlust), Originalmagazin als Anbauteil `Magazin_Lang`, beide 8 Schuss.
- MG42-Laufmantel: Die ovalen Kühlschlitze sind nur in der Textur (Diffuse/Normal) gemalt, im Netz von Lords Modell gibt es keine Öffnungen.
