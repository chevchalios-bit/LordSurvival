# Waffen aus Lords 7DtD-Mods (vorbereitet für den Einbau)

Je Waffe ein Ordner `<schluessel>/`. Einbau, Verhalten und Animation macht die Waffen-Rolle; hier liegen nur die Rohdaten.

| Datei | Inhalt |
|---|---|
| `<schluessel>.glb` | Ich-Sicht-Modell. Meter, Y oben, Lauf zeigt nach -Z, rechts = +X. Getrennte Knoten mit Ursprung am Drehpunkt bzw. in Ruhelage: `Rahmen` (Kinder `Hahn`, `Abzugteil`), `Schlitten` (fährt entlang +Z zurück), `Magazin` (Ursprung an der Einsteckstelle, Kind `Patrone`). Marker als leere Node3D: `Muendung`, `Hand_R`, `Hand_L` (Stützhand), `Hand_L_Magazin`, `Abzug`, `Visier_Kimme`, `Visier_Korn`, `Auswurf`; `Ref_Izayo_*` nur zum Vergleich. Animationen nur für Waffenteile. |
| `<schluessel>_boden.glb` | LOD1 für die Waffe am Boden (ca. 25 %, ein Netz). |
| `<schluessel>_albedo.png`, `_normal_gl.png`, `_orm.png` | 2K-Texturen (Normal OpenGL, ORM = AO/Rauheit/Metall); beide GLB verweisen darauf. Endgültige Materialien entstehen in Godot. |
| `<schluessel>_werte.json` | Originalwerte aus Lords items.xml mit Einheit, Rezept, Forschung, Lizenz. |
| `<schluessel>_anim_vorlage.json` | Ereignisliste in Sekunden je Ablauf (nachladen_leer/teil, schuss, ziehen …) und Keyframe-Spuren der Teile im Godot-Raum. Nur Timing-Vorlage. |

Werkzeug: `tools/waffen/` (Python 3, numpy, Pillow, bpy). Beispiel:
`python3 -I tools/waffen/makarov_pm.py "<Kopie von I:\7 Days Mods>\Makarov_Kit" game/assets/waffen/makarov_pm` und danach `vorschau_lod.py <glb> <ordner> <schluessel>` (LOD1 + Vorschaubilder).
Vorschaubilder liegen in den Projektdateien `lordsurvival/assets/waffen/<schluessel>/vorschau/`.
Lords Mod-Ordner wird nur gelesen, nie verändert.
