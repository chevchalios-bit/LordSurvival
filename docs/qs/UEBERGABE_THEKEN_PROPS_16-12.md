# Übergabe Theken, Regale, Werkbänke, Werkstattgeräte, Leuchten, Props (16.12.2026, an Block-Bauer 3)

PC-Regel: Godot/Blender führt nur der erste Block-Bauer aus, Tests bündeln. Qualität: AAA, Ziel 9 bis 10, ehrliche Note, Echtfoto-Vergleich, 4-5 Varianten + mindestens 3 Zustände je Familie, Quellenprüfung vor Eigenbau (QS_CHECK: „Quellenpruefung: …“ und „Spielnachweis: …“), Master v19 Kap. 19/21. Funktion je Block (statisch|animiert|container|station|anzeige, Lord 16.12.), Anzeige-Container mit Ankerknoten anzeige_1..n.

## Stand und Noten (ehrliche Schätzung 15.12.)
| Familie | Stand | Note | Offen |
|---|---|---|---|
| Theken (522) | **zurückgezogen**, nicht im Index; PC-Originale welle32_theken, welle33_theken_varianten | 8 | echte Beschläge, Schienen, Kantenverschleiß; CC0-Ersatz der Megascans-Flächen |
| Ladenregale | im Index teils (Regal Stahlrahmen, Holz, Labor, Kühlregal, Reifenregal); Eigenbau-Familie P2 teils zurückgezogen | nicht neu geprüft | Füllzustände, AAA-Prüfung |
| Werkstattgeräte | Werkbänke (Rollschrank, Lager, rostig), Kompressor alt, Hebebühne, Werkzeugkästen, Werkzeugwagen: PBR-Ersatz aus Poly Haven/Fab | „9?“ nicht neu geprüft | Stichprobe mit Echtfoto, Zustände |
| Leuchten (27, Marker ls_light) | im Index | 8 | flackernd/zerbrochen, mehr Detail |
| Props (Fab-Umwandlungen) | im Index, hohe Dreieckszahl | „9?“ | Stichprobe, Dreiecke/LOD |

## Skripte (tools/blockbau)
p16_theken.py, p17_theken_varianten.py (Theken), p2_ausstattung.py, p7_familien.py (Ausstattung), p12_leuchten.py, p13_leuchten2.py, konvertiere_props.py (Fab/Poly-Haven-Props nach Block), glbbau.py, cc0mat.py (ambientCG-Materialien), strom_marker.py.

## Pfade (PC, außerhalb Git)
I:/LordSurvival/_neue_bloecke/: welle16_p2_p5_ausstattung, welle17_p7_familien, welle18_p8_fabersatz, welle19_p9_tankstelle, welle21_props2, welle22_p10_bauteile, welle23/24/26/27 (Fab), welle28_leuchten, welle29_leuchten2, welle32_theken, welle33_theken_varianten, welle37_strom.

## Lizenzen
- Theken-Flächen Holz, Granit, Edelstahl, Kunststein, Alu kommen aus Megascans: **nur lokal**, Theken-GLBs nicht ins Git, CC0-Ersatz nötig (docs/qs/THEKEN_MATERIAL_NACH_REFERENZ.md; dort die Referenz je Theke).
- Fab-Props: nur lokal. Poly Haven/ambientCG: CC0, darf ins Repo. Siehe docs/LIZENZEN.md.

## Offene Lord-Regeln
- Lampenschirme durchsichtig, leicht verschmutzt, nichts grell, keine Emission (Lampenregel 15.12.).
- Stromregel Master v19 S21 (Handkurbel als Ersatz bei Toren).
- QS-Berichte: QS_CHECK_P16_THEKEN_NACHBAU.md, QS_CHECK_P12_LEUCHTEN_STROM_WELLE26_27.md, QS_CHECK_P2_P7_AUSSTATTUNG_FAMILIEN.md. Zielbild Tankstelle/Werkstatt: ZIEL_TANKSTELLE_WERKSTATT.md.
