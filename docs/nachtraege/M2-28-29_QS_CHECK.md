# QS_CHECK – M2-29 Kamine · Runde 7 (Bild-QS R6: nur Scheite)

PR #12. Runde 6 liegt unter alt_runde6/. Maßstab-Wächter: frei (R6).

| Befund | Änderung | Bild |
|---|---|---|
| P1 Holzkohle wie Reifenprofil/Mauerwerk, treppig | Neues Rissmuster aus Voronoi-Schollen mit zufälliger Dichte (0–2 Punkte je Zelle), längs der Faser gestreckt (1:2,5). Ergibt unregelmäßige, verschieden große Schollen. Risse mit weicher Kante (smoothstep, keine Pixeltreppen), Aschesaum. Neu ist eine Normal-Map aus der Risshöhe. 512 px mit linearer Filterung und Mipmaps | kamin_fertig_tag_kalt_scheite, _rost_boden |
| P1 Glut als gleichförmige Zickzackstreifen | Die Glut sitzt jetzt in denselben Rissen: Tiefe aus der Rissmaske, zur Kante und nach oben auslaufend, dunkelrot bis orange. Nur ein Teil der Risse glüht (Rauschmaske), unten am stärksten | kamin_fertig_tag_brennt_scheite, kamin_fertig_abend_scheite |
| P1 Stirnseiten knallrote Scheiben | Die Stirnseite ist jetzt Hirnholz: Jahresringe, radiale Schwundrisse unterschiedlicher Länge, ein Ringriss, Aschesaum am Rand. Bei Feuer glühen nur diese Risse, zur Mitte hin stärker | *_scheite |
| P2 Ruß an der Rückwand oben | Rußverlauf dunkler (oben 16 % statt 30 %), setzt tiefer an | kalt Rückwand oben 4/3/3, unten 26/23/21 |

## Messwerte (Mittel-RGB [Streuung], kamin_fertig_*_feuerraum)
| | Scheite | Rauchschlund | Rückwand oben | Rückwand unten | Wange |
|---|---|---|---|---|---|
| kalt | 32/32/34 [6,6] | 13/11/10 [8,4] | 4/3/3 | 26/23/21 [8,6] | 33/31/31 [23] |
| brennt | 91/61/48 | 107/61/36 | 69/35/19 | 101/59/39 | 74/49/39 |
| Abend, brennt | 90/49/25 | 126/69/34 | 82/37/14 | 109/54/25 | 67/30/13 |

- Rückwand oben ist kalt bewusst fast schwarz (Ruß). Das Steinmuster bleibt im Bild erkennbar.
- SeatingTest und FireplaceTest grün. Kein PC-Lauf.

---

# QS_CHECK – M2-29 Kamine · Runde 6 (Bild-QS R5 + Befunde aus der VFX-Kaminfeuer-Prüfung)

PR #12. Runde 5 liegt unter alt_runde5/.

| Befund | Änderung | Messung / Bild |
|---|---|---|
| P1 Holzkohle als Wabenmuster, Scheite ideal rund | Neue Holzkohle-Textur: Längsrisse entlang der Faser in wechselnden Abständen, dazwischen versetzte Querrisse. Ergibt unregelmäßig rechteckige Schollen verschiedener Größe mit Aschesaum. Scheite leicht unrund (±9 %, zu den Enden schlanker), zwei mit Aststumpf, Stirnseiten als dunkles Hirnholz | kalt 32/32/34 [6,6]; kamin_fertig_tag_kalt_scheite, _rost_boden |
| VFX-Prüfung: Glut an Unterseiten als Leopardenmuster | Die Glut sitzt jetzt in denselben Holzkohle-Rissen: eine eigene Rissmaske, nur an der Unterseite und nach oben auslaufend, nur ein Teil der Risse glüht. Die Schnittenden haben einen glühenden Kern | kamin_fertig_tag_brennt_scheite |
| VFX-Prüfung: Seitenwände milchig/durchscheinend, waagerechte Linie | Ursache waren die halbdurchsichtigen Rußverlauf-Flächen vor den Wänden. Sie sind **entfernt**. Ruß und Schamott stecken jetzt in einem deckenden Wandmaterial (Rußverlauf nach oben im Shader), nichts im Feuerraum ist mehr transparent | kamin_fertig_tag_kalt_seitenwand (Gegenlicht auf die Seitenwand) |
| P2 Rauchschlund 0/0/0 | Decke heller verrußt, Steine sichtbar | 17/15/13 [5,3] |
| P2 Rost/Aschewanne untexturiert | Gusseisen mit Zunderflecken und rauer Oberfläche; Asche körnig (Normal-Map) | _rost_boden, _scheite |
| P2 Ruß im Feuerraum fehlt (VFX) | Rußverlauf im Wandmaterial: Rückwand oben kalt 11, unten 29 | – |
| Maßstab-Wächter: Maße + 1,80-m-Figur | Maßstabsfigur 1,80 m mit 20-cm-Teilung | kamin_fertig_tag_brennt_massstab, _nah, _seite |

## Maße fertiger Kamin
- Breite: Herdplatte 1,70 m, Sims 1,74 m, Schornsteinzug 1,50 m.
- Höhe: Sims-Oberkante 1,17 m, Schornsteinzug bis 2,61 m.
- Feuerraum: 0,88 m breit, 0,75 m hoch, 0,53 m tief. Herd 0,11 m über dem Boden, Herdplatte 0,55 m tief.
- Kamin aus Blöcken: Öffnung 1 Feld (Feuerraum 0,63 × 0,54 × 0,79 m), Schornstein je Feld 1 m.

## Kaminfeuer von VFX
- Einhängepunkt im PR: `Fireplace.FireHook(glut, feuerpunkt, schornsteinkopf|null, zug)`. Er wird am Ende von `Fireplace.Build` aufgerufen. Beim fertigen Kamin liegt der Schornsteinkopf bei (0, 2,61, −0,1) im Pivot, beim Blockbau oben auf den Draft-Zellen.
- Beim Merge eine Zeile ergänzen: `Fireplace.FireHook = (g, at, top, draws) => VfxFire.Attach(g, at, top, draws);` (VFX-Branch claude/project-thread-15c5lf). Der Kamin steht dann schon in der Welt, base_y stimmt also.

## Messwerte (Mittel-RGB [Streuung], kamin_fertig_*_feuerraum)
| | Scheite | Rauchschlund | Rückwand oben | Rückwand unten | Wange |
|---|---|---|---|---|---|
| kalt | 32/32/34 [6,6] | 17/15/13 [5,3] | 11/9/9 | 29/26/24 [9,2] | 38/36/35 [22] |
| brennt | 92/63/49 | 114/66/39 | 83/44/26 | 106/63/43 | 80/54/44 |
| Abend, brennt | 90/50/26 | 133/73/36 | 96/45/19 | 115/58/27 | 73/33/15 |

- Durchsicht: keine transparenten Flächen im Feuerraum; Gegenlicht und Schornsteinblick wie in Runde 3, von der Bau-QS bestätigt.
- SeatingTest und FireplaceTest grün. Kein PC-Lauf.

---

# QS_CHECK – M2-29 Kamine · Runde 5 (Bild-QS-Befunde Runde 4)

PR #12. Runde 4 liegt unter alt_runde4/. Die Feuerraum-Punkte aus Runde 4 hat die Bild-QS als erledigt bestätigt.

| Befund | Änderung | Messung / Bild |
|---|---|---|
| P1 Scheite kalt reines Schwarz (0/0/2) | Eigene Holzkohle-Textur: Schollen im Krokodilmuster mit tiefen Rissen und hellerem Aschesaum. Bekommt dasselbe Restlicht wie der Feuerraum, folgt dem Umgebungslicht und ist nachts aus | kalt 34/34/36 (Ziel 20–40), kamin_fertig_tag_kalt_feuerraum / _rost_boden |
| P2 Ruß im Feuerschein kaum sichtbar | Rußverlauf dichter (bis 90 %) und tiefer angesetzt (ab 25 cm über dem Herd statt 40 cm) | brennt: Rückwand oben 69/37/23 (vorher 83/48/32), unten 106/66/48 (vorher 115/74/55) |
| P2 Sims ohne Maserung | Eigenes Eichenmaterial: Maserung längs, Jahresringe mit Schwung, Poren, keine Kachelfugen | kamin_fertig_tag_*_nah, _feuerraum |

Unverändert:
- Kalt, Tag: Rückwand unten 30, Wange 37 (Streuung 20).
- Nachts außen 0, die Rückwand leuchtet nur bei Feuer.
- Bau-QS-Freigabe gilt weiter; die Geometrie ist unverändert.
- SeatingTest und FireplaceTest grün. Kein PC-Lauf.

---

# QS_CHECK – M2-28 Sitzmöbel, M2-29 Kamine · Runde 4 (Bild-QS-Befunde Runde 3)

PR #12. Bilder aus der Spiel-Vorschau-Szene des TA (spiel_vorschau.tscn b681043, Vulkan/lavapipe). Runde 3 liegt unter alt_runde3/. Bau-QS hat den Bau-Teil in Runde 3 freigegeben.

## Änderungen
| Befund Bild-QS | Änderung | Bild |
|---|---|---|
| P1 kalter Feuerraum reines Schwarz (0/0/0) | Ursache: SSAO löscht das Himmelslicht in der 60 cm tiefen Nische, ohne GI fehlt das Streulicht vom Raumboden. Neu: kleines **Restlicht** aus der Steintextur, das dem Umgebungslicht der Welt folgt (Fireplace.SetRestlicht über GlutLicht). Tags sichtbar, nachts praktisch aus. Albedo Steine 0,17–0,24, Fugen 0,09–0,13 (nie unter 0,045) | kamin_fertig_tag_kalt_feuerraum, kamin_bloecke_tag_kalt_oeffnung |
| P1 Innenwände glatt wie Putz | Eigene Schamottstein-Textur: 25 × 6,25 cm im Läuferverband, 1-cm-Fugen, Kanten dunkler, je Stein andere Tönung. Rußverlauf über Flächen vor Rückwand und Wangen, unten klar, oben bis 78 % Ruß; Decke dicht verrußt, Fugen noch erkennbar | *_feuerraum, *_oeffnung |
| P2 Glut als Streusel | Glut nur noch in einer Rissnaht an der Unterseite jedes Scheits und auf den Schnittenden. Oberseite ist Holzkohle grau-schwarz (Albedo 0,13/0,12/0,11) | kamin_fertig_tag_brennt_feuerraum, _rost_boden |
| P2 keine Flamme | VFX ist angefragt, der Einhängepunkt ist der Knoten „Glut“ | – |

## Messwerte (Mittel-RGB [Streuung], kamin_fertig_*_feuerraum)
- Kalt, Tag: Rückwand 24/25/26 [6,3], Wange 45/44/45 [21,9], Sturzband oben 7/7/9 [3,7]. Ziel 15–30 bei Streuung > 5 ist für die Rückwand erfüllt. Das Sturzband ist bewusst die dunkelste Stelle.
- Brennt, Tag: Rückwand 124/74/50 [35], Wange 91/65/55 [17]. Glutlicht 0,4/0,24/0,13 (vorher 0,5/0,3/0,16).
- Abend, brennt: Rückwand 138/74/37, außen 0/0/0. Das Restlicht leuchtet nachts nicht.
- Schattenseite: 55 % (Ziel ≥ 35 %).

## Durchsicht und Löcher
- [x] Gegenlicht (kamin_bloecke_tag_brennt_gegenlicht) und Blick in den Schornstein (…_schornstein_blick) zeigen nichts Durchscheinendes. Die Bau-QS hat in Runde 3 bestätigt.
- [–] P2 Glutsaum außen an den Wangenkanten (Glutlicht ohne Schatten).

## G. Code
- [x] SeatingTest und FireplaceTest grün, Build grün. Kein PC-Lauf.

---

# (Runde 3) QS_CHECK – M2-28 Sitzmöbel, M2-29 Kamine · Runde 3 (Master v18 04d Z.461–467, 08 Z.593)

PR #12, Stand c5f9a1c. Bilder aus der Spiel-Vorschau-Szene des TA (spiel_vorschau.tscn b681043, Vulkan/lavapipe). Runde 1 und 2 liegen unter alt_runde1/ und alt_runde2/.

## Änderungen zu Runde 2
| Befund | Änderung | Bild |
|---|---|---|
| Bau-QS: Sitzen auf Generator-Kästen gesperrt | `Seating.HouseFurniture = false` (Standard aus). Sitzen geht nur auf registrierten Sitzen. Schalter wird erst mit den Fab-Sitzmöbeln eingeschaltet. Test prüft „Standard aus“ | – |
| Bild-QS P1 Ruß rot | Ruß jetzt auf **Beton**-Basis, dunkelgrau getönt (0,10 / Oberkante 0,045). Ohne Feuer: Wange innen 6/7/10, Rückwand 0/0/0 (schwarzgrau, nicht rot) | kamin_fertig_tag_kalt_feuerraum |
| Bild-QS P1 Scheite kantig | Runde Zylinder, 16 Segmente, r 5 cm, verkohlte Rinde + Glutrisse | *_feuerraum, *_rost_boden |
| Bild-QS P1 Scheite schweben | Scheite liegen auf dem Rost (Unterkante = Rostoberkante), Rost auf 4 Füßen auf dem Herd, Aschebett darunter | kamin_fertig_tag_brennt_rost_boden |
| Glanzpunkt auf Scheiten | Glutlicht 0,5 m über dem Rost und 6 cm weiter hinten, keine Überstrahlung mehr | kamin_fertig_tag_brennt_feuerraum |
| Rauchspur | Rußfahne an der Sturzvorderkante + dunkles Rußband oben im Feuerraum | *_nah |
| Flammen/Rauch fehlen | **Nicht dieser PR.** Board M2-29: „Feuer, Rauch und Licht von VFX/Optik“. Beim VFX-Thread angefragt; Einhängepunkt = Knoten „Glut“ (GlutLicht) im Kamin | – |

## Messwerte (Mittel-RGB, kamin_fertig_*_feuerraum)
- Brennt (Tag): Wange innen 65/34/22, Rückwand 130/69/35 (vom Glutlicht angestrahlt), Außenziegel 93/57/45.
- Kalt (Tag): Wange innen 6/7/10, Rückwand 0/0/0. Der Farbton im brennenden Bild kommt nur vom Licht (0,5/0,3/0,16), nicht vom Material.
- Schattenseite: 55 % (unverändert, Ziel ≥ 35 %).

## Durchsicht und Löcher (Pflichtpunkt seit 19:33)
- [x] Gegenlicht von hinten (kamin_bloecke_tag_brennt_gegenlicht): kein Licht/Himmel durch Fugen oder Ecken, Wand geschlossen.
- [x] Blick in den Schornstein von unten (kamin_bloecke_tag_brennt_schornstein_blick): Zug durchgehend, Himmel nur oben am Austritt, keine Lücke zwischen Öffnung und Schornsteinblöcken.
- [x] Fertiger Kamin: Rückwand, Wangen, Sturz und Schornsteinzug schließen ohne Spalt (kamin_fertig_tag_brennt_seite).
- [–] P2: Glutlicht wirft keinen Schatten (Leistung), dadurch schmaler oranger Saum an den Wangenkanten außen und unter dem Sims (Abendbild). Kein Durchblick, nur Licht.

## A. Vorschau
- [x] Im Spiel gerendert (SpielVorschau), 1600×900; Tag brennt/kalt, Abend, Kollision, Schornsteinblick, Gegenlicht.
- [x] Gleiches Material in allen Ansichten; keine Logos, keine Texte. Emission nur bei Feuer.

## B. Modelle
- [x] Eigene Geometrie, keine Fremd-Assets, ≈ 500 Dreiecke.
- [x] Nichts schwebt (Rostfüße, Scheite aufliegend); Kollision nach Form (FireplaceTest, ≤ 2 cm).
- [–] P2 Sims: Holz ohne sichtbare Maserung auf Distanz.

## C. Blöcke
- [x] Kaminöffnung/Schornstein im nahtlosen Ziegelmaterial.

## D. Animation
- [–] Sitzanimation: Animations-Regie A3 (Seating.Sat/Stood, AnimClip). Sitzen in Häusern bis Fab-Möbel aus.

## G. Code
- [x] SeatingTest, FireplaceTest grün; Build grün. Kein PC-Lauf.

---

# (Runde 2) QS_CHECK – M2-28 Sitzmöbel, M2-29 Kamine · Runde 2 (Master v18 04d Z.461–467, 08 Z.593)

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
