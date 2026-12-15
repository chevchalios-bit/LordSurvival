# Lizenzzeilen Werkzeuge (Lord 15.12. 08:52 „Ja“, Master-Nachtrag S20)

Zur Übernahme in docs/LIZENZEN.md (Tabellenform wie dort). Alle Werkzeuge laufen nur im Entwicklungsbetrieb; nichts davon wird mit dem Spiel ausgeliefert, außer ausdrücklich genannt. Ober-QS hat Lizenz und Herkunft geprüft (nur offizielle Projektseiten, Lizenztext im Repo des Projekts).

| Datei(en) im Spiel | Inhalt | Quelle | Lizenz | Nennung Pflicht? | Stand |
|---|---|---|---|---|---|
| keine (Werkzeug) | RenderDoc, Grafik-Frameanalyse für Leistungsmessung | renderdoc.org / github.com/baldurk/renderdoc | MIT | nein (freiwillig) | 15.12.2026 |
| keine (Werkzeug) | Tracy Profiler, Hauptfaden-/CPU-Profil (nur bei Bedarf, eigenes Template des Leistungsprüfers) | github.com/wolfpld/tracy | BSD-3-Clause | nein | 15.12.2026 |
| Ergebnis-GLB (Möbel/POI), Werkzeug selbst nicht im Spiel | gltfpack / meshoptimizer, Netz- und Texturoptimierung (TA, nach Stufe 6 R2, mit Vorher/Nachher) | github.com/zeux/meshoptimizer | MIT | nein (bei Weitergabe Lizenztext beilegen, falls der Dekoder im Spiel liegt) | 15.12.2026 |
| erzeugte Texturen (Block-Bauer), Werkzeug selbst nicht im Spiel | Material Maker, prozedurale Texturen | github.com/RodZill4/material-maker | MIT | nein | 15.12.2026 |
| erzeugte Bildfolgen für das VFX-System, kein Laufzeit-Plugin | Effekseer-Editor, nur als Werkzeug | effekseer.github.io / github.com/effekseer/Effekseer | MIT | nein | 15.12.2026 |

Regeln: Erzeugte Dateien stehen mit ihrer eigenen Zeile in LIZENZEN.md (Werkzeug-Lizenz ersetzt keine Quelllizenz der Eingaben). Effekseer wird nicht als Plugin in Godot eingebunden. Terrain3D, Voxel Tools, Roh-Recast, Motion Matching sind abgelehnt (S20).
