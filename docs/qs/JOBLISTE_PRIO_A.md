# Jobliste Variantenausrollung Prio A (Stand 17.12., Block-Bauer 1, Master v19 Kap. 04d/13d)

**Nur vorbereitet, nicht ausgerollt, nichts im Index.** Ergänzt den Abschnitt "Jobliste Variantenausrollung Prio A" in
`QS_PRIO_A.md` um Mengen; dort stehen je Job die Punkte "Vorher klären". Start je Familie erst, wenn ihr Muster nach
Spielbild eine Note hat. Ziel je Familie: 4 bis 5 Varianten, mindestens 3 Zustände.

## Entscheid (17.12., Block-Bauer 1; weitergegeben vom Auftraggeber dieser Sitzung)
- **Alle Varianten werden gebaut**, je Familie aber erst, wenn ihr Muster nach **Spielbild** mindestens **8,5** hat.
- Reihenfolge: bestandene Muster zuerst; darin **Fenster vor Stahlbeton**.
- **Farbvarianten über gemeinsame Texturen / Materialtausch**, nicht als eigene eingebettete Texturen je GLB. Die Mengen unten
  zählen Farben noch als eigene GLB (Obergrenze); Test dazu in `QS_PRIO_A.md` ("Fensterfarben per Materialtausch"): Farbe je GLB über `baseColorFactor` mit gemeinsamen Texturen sollte ohne Lader-Änderung gehen (in Godot ungeprüft), ein Tausch beim Setzen geht nicht.
- **Noch nichts ausgerollt.**

Die Zahlen beschreiben den Vollausbau. "Muster" = GLB, die heute in
`bilder_prio_a/*_muster_glb/` liegen und im Ziel mitgezählt sind.

## Übersicht
| Job | Familie (Generator) | Ziel GLB | davon als Muster da | noch zu erzeugen |
|---|---|---|---|---|
| V1 | Fenster PVC + Holz Sprossen (`p46`) | 450 | 16 | 434 |
| V2 | Wandsets Holz + Wellblech (`p47`) | 181 | 91 | 90 |
| V3a | Beton (`p49`, `p50`) | 45 | 17 | 28 |
| V3b | Stahlbeton (`p49`, `p50`) | 136 | 17 | 119 |
| V4 | Sturz Klinker (`p52`) | 30 | 4 | 26 |
| V5 | Sturz Beton + Stahlbeton (`p52`) | 60 | 8 | 52 |
| V6 | Massivtreppe Beton (`p53`) | 60 | 12 | 48 |
| V7 | Innenputz (`p51`, nur Shader) | 0 | 0 | 0 |
| V8 | Wand-Lüftungsgitter (`p54`) | 105 | 21 | 84 |
| **Summe** | | **1067** | **186** | **881** |

## Je Familie
| Job | Größen / Formen | Farben | Varianten | Zustände | Lagen | Rechnung |
|---|---|---|---|---|---|---|
| V1 | 1x1; PVC einflügel, Holz Sprossen | weiss, braun, anthrazit | 5 | heil, verschmutzt, gesprungen, zerbrochen, zugenagelt, ausgerissen | ohne, vorn, mitte, hinten bei heil, gesprungen, zerbrochen (wie heute im Index) | 2 x 5 x 3 x (3x4 + 3) |
| V2 | voll, halb_unten, viertel_ul, ecke, ende, sockel, giebel_unten_links, giebel_unten_rechts, sturz (dazu als p58-Muster: halb_oben, halb_links, halb_rechts, giebel_oben_links, giebel_oben_rechts; in der Rechnung noch nicht enthalten) | keine GLB-Farben (Weltshader) | voll: Holz 8, Blech 7; sockel 4; übrige 1 | heil, verwittert, beschädigt, zerstört (für v1 aller Formen, voll und sockel bis v4) | 4, nur heil | Holz 36+7+3+27+9+9 = 91; Blech 36+6+3+27+9+9 = 90 |
| V3a | voll, sockel, ecke, ende, krone, fenster | keine | voll 4, ecke 4, übrige 1 | heil, verwittert, beschädigt, zerstört (voll v2-v4 ohne zerstört) | keine | 32 IDs im Index + 9 (voll v2-v4) + 4 (fenster) |
| V3b | alle 44 IDs im Index (voll, halb, viertel, sockel, ecke, ende, giebel, krone, krone_ecke) + fenster | keine | wie im Index (meist 4) | heil, verwittert, beschädigt; zerstört nur das vorhandene voll-Muster | keine | (44 + 1) x 3 + 1 |
| V4 | 1x1, 2x1 | keine | 5 | heil, verwittert, beschädigt | offen | 2 x 5 x 3 |
| V5 | 1x1, 2x1; Beton, Stahlbeton | keine | 5 | heil, verwittert, beschädigt | offen | 2 x 2 x 5 x 3 |
| V6 | lauf, sockel, kante, massiv (je 1x1) | keine | 5 | heil, verwittert, beschädigt | keine | 4 x 5 x 3 |
| V7 | Klinker-Rückseiten und Fensterfutter | keine | im Shader (Weltkoordinaten) | keine | keine | keine GLB |
| V8 | 1x1 | Alu, verzinkt, lackiert | 5 (heute nur v1; v2 bis v5 noch zu entwerfen) | heil, verwittert, beschädigt, zerstört | ohne, vorn, mitte, hinten, nur heil | 3 x 5 x (4 + 3) |

## Offene Punkte vor dem Ausrollen
- V1: Farben nur für v1 statt für alle 5 Varianten ergäbe 210 statt 450 GLB (2 x (3 + 4) x 15). Zweiflügel 2x1 und weitere Fensterformate sind nicht enthalten. `p46` hat noch keinen Zustands-Parameter.
- V2: Ob eigene Zustands-GLB je Variante im Spiel wegen des Weltshaders anders aussehen, ist ungeprüft; wenn nicht, entfallen 36 GLB (voll und sockel v2 bis v4).
- V3b: größter offener Posten. Ob Stahlbeton verwittert/beschädigt je Form gebraucht wird, ist nicht entschieden; nur heil wären 45 GLB. Die Generatoren decken halb, viertel und giebel noch nicht ab.
- V4/V5: Die vorhandenen `sturz_1x1` bis `5x1` (10 GLB) bleiben; 3x1 bis 5x1 je Material sind nicht geplant.
- V6: Stahlbeton/Stein, Austritt und Podest fehlen; Abgrenzung zu `trf_2_*`.
- V8: nichts in Godot geprüft.
- Alle: Speicher und Importzeit für rund 900 neue GLB sind nicht gemessen. Texturen je Familie in `tex/` teilen.

## Regeln je Job
Saat bzw. `var` in Name und Zufall aufnehmen (Grundvariante bleibt byte-gleich), Lieferung nur über eigene
Zugangsliste (nie direkt in `neue_bloecke.json`), `vorab_pruefung.py` 0 Fehler, Vorschau ALT/NEU, danach Godot-Import
und Spielbild.
