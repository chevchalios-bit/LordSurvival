# QS_CHECK – M2-28 Sitzmöbel, M2-29 Kamine (Master v18 04d Z.461–467, 08 Z.593)

Branch `claude/project-thread-t8u7jh`, Bilder aus der Spiel-Vorschau-Szene des TA (spiel_vorschau.tscn, Commit b681043, Vulkan/lavapipe, `--klasse`-Inhalt mit Fireplace.Build und Spielblöcken aus Art.BlockMaterial).

## A. Vorschau
- [x] Im Spiel gerendert (SpielVorschau: Spiel-Licht, Himmel, Post, Kamera 80°), kein Fremd-Render.
- [x] 1600×900.
- [x] Gesamt und Nahaufnahmen: kamin_fertig (nah, feuerraum, seite), kamin_bloecke (nah, oeffnung, seite), Abendbilder je Kamin, sofa_sitzen (stehend vor Sofa, stehend und sitzend am Platz).
- [x] Bildfüllend, Tagesbilder hell genug.
- [–] Referenzfoto: offene Kamine mit Ziegelsims, z. B. https://commons.wikimedia.org/wiki/Category:Brick_fireplaces – Form (Wangen, Sturz, Sims, Zug) danach, kein Einzelvergleich.
- [x] Schattenseiten nicht schwarz (Tag). Abendbild 20:18 Uhr bewusst dunkel, zeigt nur die Glut.
- [–] Helligkeit Schatten/Licht nicht gemessen.
- [x] Gleiches Material in allen Ansichten (Ziegel = Art.BlockMaterial(Ziegel)).
- [x] Keine Beschriftungen, Logos, englischen Texte.
- [–] Glut-Licht ist warm orange (wie Lagerfeuer); Scheite wirken im Nahlicht kräftig orange, Feuer/Flammen kommen von VFX.

## B. Modelle
- [x] Eigene Geometrie (Kästen), keine Fremd-Assets, keine Lizenzfrage.
- [x] Dreiecke: fertiger Kamin ≈ 25 Kästen ≈ 300 Dreiecke; Formblöcke 5 bzw. 4 Kästen.
- [x] Nichts schwebt; Feuerrost steht auf der Herdplatte.
- [–] Platzhalter-Stand: Sofa in der Welt ist weiterhin der Möbelkasten des Generators; Fab-Möbel und fertige Fab-Kamine kommen über den Asset-Weg.

## C. Blöcke
- [x] Kaminöffnung und Schornstein nutzen das nahtlose Blockmaterial; Fugen laufen über Öffnung, Wangen und Nachbarblöcke durch (Bild kamin_bloecke_nah).
- [x] Zerstörung: FractureMeshTest über alle 14 Formen grün (offene Kanten 0).

## D. Animation
- [–] Sitzanimation liefert die Animations-Regie (A3). Einhängepunkte: Seating.Sat/Stood, Seating.AnimClip(kind) = sitzen_stuhl/sessel/sofa/bank/hocker.

## G. Code
- [x] Master v18 04d/08 im Commit genannt.
- [x] Tests: SeatingTest, FireplaceTest neu und grün; Gesamtlauf 71/72, rot nur „Zombie-Simulation CPU je Tick“ (Cloud-CPU, nicht berührt).
- [x] Keine Optimierung.
- [x] Board M2-28/29 auf „in Prüfung“.
- [x] Keine gesperrten Teile.
- [x] Kein PC-Lauf.
