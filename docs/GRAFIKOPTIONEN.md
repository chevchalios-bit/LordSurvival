# Grafikoptionen (Optik-Plan T8)

Lords Regeln (8.12.): Schatten für alles und alle anderen Effekte einzeln umschaltbar, jeweils in mehreren
Qualitätsstufen. Grundlage für die Einstellungsliste des Game Designers. Vorbild Aufbau: 7 Days to Die / Undead Legacy.

- **Voreinstellung** „Niedrig / Mittel / Hoch / Ultra / Eigene“ setzt alle Zeilen; jede Zeile danach einzeln änderbar
  (dann steht die Voreinstellung auf „Eigene“).
- **Standard = Hoch** (Referenz für 144 echte FPS in der Hordennacht, 1440p, RTX 4080). Ultra ist nicht im Budget.
- Kosten: gemessen am Referenz-PC (Grafik Hoch, Blutmond) wo angegeben, sonst Schätzung (≈).
- Status: **da** = Schalter existiert schon (Messschalter LS_AUS / LS_GRAFIK oder Menü), **Grundgerüst** = mit dem
  Grundgerüst ins Menü, **später** = mit der jeweiligen Optikstufe.

## 1 Schatten
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Sonnenschatten Qualität | aus / niedrig (2048, 2 Kaskaden) / mittel (4096, 3) / hoch (4096, 4, weich) / ultra (8192, 4, weich hoch) | hoch | Schattenposten 0,9 ms | Grundgerüst |
| Sonnenschatten Weite | 60 / 100 / 150 / 220 m | 150 m | max-Modus 220 m | da (LS_AUS=schattenweit) |
| Weiche Schatten (Filter) | hart / weich / weich hoch | weich | | da (weichschatten) |
| Lampenschatten (Punkt-/Spotlichter) | aus / 2 / 4 / 8 / 16 Lichter mit Schatten | 4 | 16 Würfelschatten = −17,5 ms gemessen, daher Grenze | da (punktschatten, schattenbegrenzung) |
| Lampenschatten Auflösung | niedrig / mittel / hoch | mittel | | später |
| Zombie-Schatten | aus / 12 / 24 / 50 / alle | 50 | N24→N50 +0,19 ms, alle +0,7 ms p99 (gemessen) | **da, im Menü** |
| Spielerschatten (eigener Körper) | aus / an | an | ≈ 0,05 ms | später (Spielermodell) |
| Vegetationsschatten Bäume | aus / nah (40 m) / mittel (80 m) / weit (150 m) | mittel | | Grundgerüst |
| Vegetationsschatten Gras/Büsche | aus / nur Büsche / alles | nur Büsche | Gras-Schatten teuer | Grundgerüst |
| Gebäudeschatten | Blockbauten immer an; Detailstufe nah / weit (Fernhülle wirft) | weit | | Grundgerüst |
| Kleinkram-Schatten (Möbel, Beute, Deko) | aus / bis 20 m / bis 45 m / bis 90 m | 45 m | | Grundgerüst |
| Tierschatten | aus / an | an | | später |
| Kontaktschatten (Bildschirmraum) | aus / an | an | ≈ 0,1 ms | später |

## 2 Licht und Umgebung
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Globale Beleuchtung (SSIL) | aus / niedrig / mittel / hoch / ultra | mittel | 0,25 ms (gemessen) | da (ssil) |
| SDFGI | aus / an (experimentell) | aus | +3,5–5 ms CPU, Innenräume schwarz (gemessen) | da (LS_SDFGI) |
| Hohlraum-Fülllicht (Kamin-Brennräume, Nischen) | aus / an | an | schattenlos, specular 0, ≤ 16 aktiv, aus ab 15 m; geschätzt < 0,005 ms je Licht, Stadt-Beleg Liste P fehlt noch | da (fuelllicht, HohlraumFuelllicht.Erlaubt) |
| Umgebungsverdeckung (SSAO) | aus / niedrig / mittel / hoch / ultra | mittel | | da (ssao) |
| Bildschirmspiegelungen (SSR) | aus / niedrig / mittel / hoch | mittel | 0,26 ms (gemessen) | da (ssr) |
| Lampen Anzahl/Reichweite | niedrig / mittel / hoch | hoch | | da (punktlichter) |
| Farbabstimmung (Endgrafik Z1/Z2/Z4) | neutral (ACES, alt) / natürlich (AgX, Farb-LUT 32³, Sonne nach Kelvin, kühle Schatten) | natürlich | AgX +0,02 ms (gemessen 6.12.), LUT 1 Abfrage im Tonemap-Durchgang ≈ 0,01 ms; Beleg Liste P offen | **da, im Menü** (LS_AUS=agx, farblut) |
| Lichtstrahlen (Gottstrahlen) | aus / niedrig / hoch | niedrig | ≈ 0,2 ms | später (Endoptik) |
| Raytracing / Pathtracing | aus (Option, sobald Engine es kann) | aus | nicht im FPS-Ziel | später |

## 3 Atmosphäre und Wetter
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Volumennebel | aus / niedrig (64×48) / mittel (128×96) / hoch (192×128) | mittel | 0,02–0,06 ms (gemessen) | da (nebel) |
| Wolken | einfach / geschichtet (Schleierwolken, warme Unterseiten bei tiefer Sonne) | geschichtet | nur Himmelsshader (Pixel mit Himmel, Radiance schrittweise) ≈ 0,02–0,05 ms; Beleg Liste P offen; volumetrisch später | **da, im Menü** (LS_AUS=wolkenschicht) |
| Nebelschwaden | aus / niedrig (1 Rauschabfrage je Nebelzelle) / hoch (2) | niedrig | FogVolume 240 × 60 × 240 m um die Kamera, braucht Volumennebel; ≈ 0,05–0,15 ms; Beleg Liste P offen | **da, im Menü** (LS_AUS=schwaden) |
| Niederschlag Partikel (Regen/Schnee) | niedrig / mittel / hoch | mittel | | später (Wetter W4/W5) |
| Nässe und Pfützen | aus / an / an + Spiegelung | an | | da im max-Modus |
| Blitze/Gewitterlicht | aus / an | an | | da (gewitter) |
| Sichtweite | 300 / 600 / 1000 / 1500 m | 1000 m | | Grundgerüst |

## 4 Effekte (VFX)
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Effektqualität (Partikel, Rauch, Funken) | niedrig / mittel / hoch / ultra | hoch | VFX-Budget 0,8 ms | **da, im Menü** |
| Blut und Decals Menge | niedrig (64) / mittel (256) / hoch (512) / ultra (1024) | hoch | Grenzen in vfx.json | später (an Menüzeile Effekte gekoppelt) |
| Decals Lebensdauer | kurz / mittel / lang | mittel | | später |
| Gore | voll / reduziert / aus | voll | | **da, im Menü** |
| Ragdolls gleichzeitig | 8 / 16 / 32 | 32 | | später |
| Zerstörungsbrocken | niedrig / mittel / hoch | hoch | Posten 0,3 ms | später |
| Feuer und Rauch | niedrig / mittel / hoch | hoch | | später |
| Mündungsfeuer-Licht | aus / an | an | | später |
| Blut auf dem Bildschirm | an / aus | an | | **da, im Menü** |

## 5 Vegetation und Gelände
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Grasdichte | niedrig / mittel / hoch / ultra | hoch | Vegetation 1,2 ms | Grundgerüst |
| Gras-Sichtweite | 40 / 70 / 100 / 150 m | 100 m | | Grundgerüst |
| Baum-Sichtweite / Fernstufe | niedrig / mittel / hoch | hoch | | Grundgerüst |
| Bäume Detail (Impostoren ab) | 60 / 120 / 200 m | 120 m | | später (Hebel 4) |
| Wind in Pflanzen | aus / an | an | | später |
| Gelände-Detail (Scans) | einfach / Scans | Scans | 0,48 ms (gemessen) | da (scans) |
| Objekt-Detailstufen (LOD-Abstand) | niedrig / mittel / hoch | hoch | | Grundgerüst |
| Zombie-Detailstufen (voll / LOD0b) | 10/30 m · 15/45 m · 25/60 m | 15/45 m | | da (LS_ZOMBIE_LOD0/1) |

## 6 Wasser
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Wasserqualität (Wellen, Kaustik) | niedrig / mittel / hoch | mittel | | später (T7) |
| Wasserphysik-Wellen um Figuren | aus / nah / alle | nah | | später (T7) |
| Wasserspiegelung | Himmel / SSR | SSR | | später |

## 7 Texturen und Materialien
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Texturqualität | niedrig (½) / mittel / hoch (2K) | hoch | Speicher, nicht ms | Grundgerüst |
| Anisotrope Filterung | 2× / 4× / 8× / 16× | 8× | | Grundgerüst |
| Material-Details (Zerstörungsoptik, Poren, Parallaxe) | einfach / voll | voll | | später |

## 8 Bild und Nachbearbeitung
| Option | Stufen | Standard | Kosten / Hinweis | Status |
|---|---|---|---|---|
| Kantenglättung | aus / FXAA / TAA / MSAA 2× / 4× | FXAA | | Grundgerüst |
| Tonwerte | Filmisch / AgX | AgX | 0,02 ms (gemessen) | da (agx) |
| Leuchten (Glow/Bloom) | aus / niedrig / hoch | niedrig | | da (glow) |
| Bewegungsunschärfe | aus / niedrig / hoch | aus | | später |
| Tiefenunschärfe (Zielen) | aus / an | an | | später |
| Filmkorn / Vignette / Farbstich | je aus / an | an | | später |
| Schärfen | 0–100 % | 30 % | | später |
| Hochskalierung FSR / DLSS, Frame Generation | aus / … | aus | nicht im FPS-Ziel | später (Master 10e) |
| Renderauflösung | 50–100 % | 100 % | | Grundgerüst |

## Umsetzung
- Alle Zeilen laufen über einen Weg: `GameSettings` (Feld je Zeile) → `EnvController.Anwenden()` / Renderer.
  Die heutigen Messschalter (`LS_AUS`, `LS_GRAFIK`) bleiben und gehen beim Messen vor.
- Menü: Reiter „Bild“ bekommt Unterabschnitte Schatten, Licht, Atmosphäre, Effekte, Vegetation, Wasser, Texturen,
  Nachbearbeitung. Jede Zeile mit Kurztext und Kostenhinweis (wie UL/7 Days).
- Der Leistungsprüfer misst jede Zeile einzeln (Kosten Hoch → Niedrig) und trägt die Zahlen hier ein.
