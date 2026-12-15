# QS_CHECK Gleis (p19_gleis.py) und Boden (p20_boden.py), Stand 15.12.2026
Status: lokal gebaut, NICHT registriert. Noten: Gleis gerade/Prellbock/Übergang 8,5, Weiche 7 (neu gebaut, noch nicht bewertet), Boden 8. Nacharbeit auf 9 siehe BLOCKBAU_PLATZHALTER_LISTE.md.

**Quellenprüfung (Dauerregel Lord 15.12.):**
- Gleis: gesucht in ambientCG (Rails001 = Straßenbahn-Gleistextur, Ground110 Schotter, Metal063/064), Fab-Bibliothek (nur Railroad_Control_Box = Schaltkasten, kein Gleis), BlenderKit top100 (nichts), 7-Days-Daten (kein Gleis). Entscheidung: Eigenbau der Geometrie (Schiene, Schwellen, Schotterbett, Weiche), CC0-Texturen.
- Boden: gesucht in ambientCG (Asphalt033, Road012A, PavingStones150, Ground110/111), BlenderKit top100 (mehrere Scans „Broken road“ cc_zero, als Decal-Textur prüfen), Poly Haven. Entscheidung: Eigenbau der Geometrie (Pflastersteine einzeln, Bordstein, Gully, Schlagloch), CC0-Texturen; BlenderKit-Straßenscans als Schadens-Decals zu prüfen.
