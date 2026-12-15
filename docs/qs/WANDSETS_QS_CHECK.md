# QS_CHECK Vollblock-Wandsets (Familie 2, Generator tools/blockbau/p18_wandsets.py)

Stand 15.12.2026. 140 Blöcke: 7 Arten (Klinker, Putz grau, Putz ocker, Beton, Holz, Fliese, Wellblech) × 5 Formen (voll, sockel, ende, ecke, fenster) × 4 Zustände (heil, verwittert, beschaedigt, zerstoert).
ID: `ls_block_wandset_<art>_<form>_1x1[_verwittert|_beschaedigt|_zerstoert]`. Block 1 × 1 × 1 m, Aussenseite +Z.

- **A (Aufbau):** Klinker = ~100 einzeln geformte Steine mit Fuge, 5 Farbtöne, Rollschicht-Sturz am Fenster. Putz = Zellen mit Sockelband, Fensterfasche, Risse, Abplatzer mit Klinker darunter. Beton = 4 Schalungstafeln, Ankerlöcher, Bewehrung (rostig) bei Schaden. Holz = Stülpschalung. Fliese = Einzelfliesen mit Fuge. Wellblech = Trapezprofil als Geometrie. Zerstört = Durchbruch mit Lücke in der Kollision, Bruchstücke.
- **G (Geometrie):** 700–4300 Dreiecke je Block, 0,25–0,65 MB. Kollision nur auf dem Kern, Reliefschicht ohne Kollision.
- **M (Material):** CC0 ambientCG (Concrete034, Plaster001, Planks037A, Metal027, Metal009), Quelle/Lizenz in docs/LIZENZEN.md.
- **P (Leistung):** vor/nachher nicht gemessen (nur Modelle, 42 MB GLB gesamt); Dreiecksbudget je Block unter 4,5k.
- **V (Varianten):** 5 Formen × 4 Zustände je Art. Hinweis: Lords Regel „4–5 Varianten“ ist über die Formen erfüllt; weitere Varianten (Farbton, Läufer/Binder-Muster) folgen bei Bedarf.
- **Ehrliche Note:** Klinker 9, Beton 9, Fliese 9, Putz grau/ocker 8,5, Holz 8,5, Wellblech 8,5. Putz verwittert wirkt wolkig-dunkel, Holz-Verwitterung und Wellblech-Rost sind noch zu glatt. Arten unter 9 stehen auf der Nacharbeitliste, nicht freigegeben.
- **Master-Abgleich:** Vollblock-Familie laut FEHLLISTE_FAMILIEN Nr. 2; Giebel/Tür-Form fehlt noch (Nacharbeit).

**Quellenprüfung (Dauerregel Lord 15.12.):** gesucht in ambientCG (CC0), Poly Haven (`_quellen\texturen\polyhaven_cc0`), Fab-Bibliothek (`_quellen\texturen\fab_gratis`), BlenderKit top100, Lords 7-Days-Daten. Gefunden: nur Oberflächentexturen (ambientCG Bricks097/060/113A, Plaster001, Concrete034, Tiles139/141/142, Planks037A/040, Metal027), keine fertigen modularen Wandblöcke mit Zuständen. Entscheidung: Eigenbau der Geometrie (geformte Steine, Fugen, Risse, Durchbrüche) mit CC0-Texturen. Hinweis: Die Klinkersteine nutzen bisher getöntes Concrete034; die frisch geladenen Bricks097/060/113A sind noch nicht eingebaut (Nacharbeit).
