# QS_CHECK – M2-28 Sitzmöbel, M2-29 Kamine · Runde 2 (Master v18 04d Z.461–467, 08 Z.593)

PR #12, Stand 10d2885. Bilder aus der Spiel-Vorschau-Szene des TA (spiel_vorschau.tscn b681043, Vulkan/lavapipe, Spielmaterialien Art.BlockMaterial).
Runde 1 liegt unter alt_runde1/.

## Was sich nach den Befunden geändert hat
| Befund (Haupt-QS / Bild-QS / Bau-QS) | Änderung | Bild |
|---|---|---|
| Wangen leuchten grell, Glühen ohne Feuer | Glutlicht tief am Rost, Reichweite 2,2 m, steiler Abfall, schwächer. **Aus ohne Feuer** (Main.UpdateStationLight), Glutrisse/Kohle nur bei Feuer (GlutLicht) | kamin_fertig_tag_kalt vs _tag_brennt |
| Feuerraum ohne Textur, Boden schwarz | Innenflächen = verrußtes Ziegel-Blockmaterial, Aschebett = getöntes Betonmaterial (heller) | *_feuerraum |
| Scheite orange Zylinder | angekohlte Rinde (Rausch-Albedo + Normal), Glutrisse als Alpha-Schnitt, nur bei Feuer | kamin_fertig_tag_brennt_feuerraum |
| Senkrechter Strich am Vorsprung | Schornsteinzug so breit wie der Kamin (1,5 m), keine schmale Streifkante mehr | kamin_fertig_tag_brennt_nah |
| Sims flache Leiste | Simsbrett + abgesetzte Leiste + 2 Konsolen | *_nah |
| Kollision nach Form | Fertiger Kamin: 10 Kollisionsformen = genau die 10 tragenden Sichtteile, Feuerraum offen; Einsatz: Hülle von Rost und Scheiten; Formblöcke je Teil. Test FireplaceTest prüft Abweichung ≤ 2 cm und „keine Hüllkiste“ | kollision_kamin_fertig, kollision_kamin_bloecke |
| Sofa roter Quader | **Nicht Teil dieses PR**: die Hausmöbel sind Kästen des Weltgenerators (BuildingFactory). Board M2-28: „Platzhalter bis Fab-Möbel“. Fab-Sofa/Stuhl/Bank/Fireplace sind beim Asset-Thread mit Vorrang bestellt (Gruppe 3). Sofa aus den Bildern entfernt | – |
| Augenhöhe mit Zahl | stehend 1,66 m, sitzend Sofa 1,16 m (0,42 + 0,74), Stuhl 1,20 m | sitzen_augenhoehe (Kameranamen) |

## Messwerte (Mittel-RGB, kamin_fertig_tag_brennt_feuerraum, 10:30 Uhr)
- Wange innen 90/34/26 gegen Außenwand 92/57/45 (vorher 202/93/57 gegen 115/69/53). Innen jetzt dunkler als außen.
- Rückwand oben innen 70/15/7, Boden am Rost 167/88/60 (vom Rost angestrahlt).
- Ohne Feuer: Wange innen 25/18/18.
- Schattenseite (kamin_fertig_tag_brennt_seite): Schattenseite 74, Sonnenseite 135 (Graustufe) = 55 % (Ziel ≥ 35 %).

## A. Vorschau
- [x] Im Spiel gerendert (SpielVorschau), 1600×900.
- [x] Gesamt, Nahaufnahme Feuerraum, Seite, Tag (brennt/kalt), Abend, Kollision.
- [x] Referenz: offene Ziegelkamine mit Holzsims, https://commons.wikimedia.org/wiki/Category:Brick_fireplaces – Vergleich: Wangen, Sturz, Sims, verrußter Feuerraum, Rost mit Scheiten stimmen; Flammen und Rauch fehlen (VFX).
- [x] Schatten 55 % (gemessen, siehe oben). Abendbilder zeigen bewusst nur die Glut.
- [x] Gleiches Material in allen Ansichten; keine Logos, keine Texte.
- [x] Emission nur bei Feuer (Glutrisse), Farbe rotorange nach OPTIK_BUDGET.

## B. Modelle
- [x] Eigene Geometrie, keine Fremd-Assets.
- [x] Dreiecke fertiger Kamin ≈ 25 Kästen + 3 Scheite ≈ 400.
- [x] Nichts schwebt; Rost auf Herd; Kollision nach Form (Test).
- [–] Hausmöbel = Generator-Platzhalter, siehe oben.

## C. Blöcke
- [x] Kaminöffnung/Schornstein im nahtlosen Ziegelmaterial, Fugen laufen durch (kamin_bloecke_tag_brennt_nah).
- [–] P2 Bau-QS „Ziegel innen kleinerer Maßstab“: innen dieselbe Welt-Projektion mit dunkler Tönung; wirkt auf den 1-cm-Flächen kleiner, bleibt offen.

## D. Animation
- [–] Sitzanimation: Animations-Regie A3 (Seating.Sat/Stood, AnimClip).

## G. Code
- [x] Master v18 04d/08 im Commit.
- [x] SeatingTest, FireplaceTest (mit Kollisionsprüfung) grün; Blockkatalog, Herstellung grün. Gesamtlauf Runde 1: 71/72 (rot nur CPU-Zeit Zombie-Simulation in der Cloud, nicht berührt).
- [x] Board M2-28/29 „in Prüfung“, Hausmöbel als Platzhalter vermerkt.
- [x] Kein PC-Lauf.
