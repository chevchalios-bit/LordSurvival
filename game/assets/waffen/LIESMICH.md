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

## Anbauteile und Varianten (seit Malorian/Rainier AK)

Lord 6.12.: Jedes Anbauteil soll im Spiel seinen Zweck erfüllen. Schalldämpfer machen leiser, große Magazine fassen mehr, Lampen leuchten, Laser zeigen einen Punkt und Visiere verbessern das Zielen.

- Im GLB trägt jedes Teil in `extras` den `steckplatz` und den Wert `standard` (ob es ab Werk dran ist). Nicht-Standardteile sind beim Laden sichtbar. Das Spiel blendet sie nach Ausstattung ein oder aus.
- In `<key>_werte.json` steht unter `anbauteile` jedes Anbauteil aus Lords Mod: `art`, `steckplatz`, `modell_knoten` (welche Knoten sichtbar werden), `wirkung` (Kurzbeschreibung), `gewicht_kg`, `handelswert`, `effekte` (Originalwerte). Bei `perc_add` heißt +0,1 = +10 %, bei `base_add` wird der Wert addiert. Dazu kommen `waffe_aendert` (z. B. Schussklang, Zielversatz) und `ausloeser` (z. B. Lichtquelle mit Position `pos_godot`).
- Lampe und Laser ohne eigenes Modell haben Marker (`Lampe`, `Laser`). Weitere Marker: `Muendung_*` je Laufart und Mündungsaufsatz, `Visier_Holo_Punkt`, `Spannhebel`.
- Griffe und Lackierungen sind Material-Varianten unter `varianten/<gruppe>_<name>/`. In `_werte.json` steht unter `varianten` je Variante, welches Material welche Texturen bekommt. Gleiche Normalen liegen nur einmal in `varianten/_normalen/`.
- `eigene_eigenschaften` enthält Lords Sonderwerte aus der Mod, z. B. `RakTracker` (Bewegungsmelder: Reichweite m, halber Winkel, Pulse) und `RakSwing` (schwingende Anhänger).

## MP9 (B&T), Stand 6.12.2026
- 32 Anbauteile je mit Steckplatz (`farbe`, `magazin`, `schaft`, `muendung`, `visier`, `licht_laser`, `unterschiene`), Werte in `mp9_werte.json` → `anbauteile`.
- Regeln aus Lords Mod: je Steckplatz ein Teil; `unterschiene` = Vordergriff ODER X400; X400 nur mit Schalldämpfer (hängt unter `Schalldaempfer`); `modMP9StockNone` blendet beide Schaftteile aus.
- Marker: `Visier_<Name>_Punkt` je Visier (Mitte Absehen), `Lichtpunkt_*`, `Laserpunkt_*` (geschätzt), `Hand_L_Vordergriff_*` (vorläufig: Mitte der Griffbox), `Spannhebel`.
- Texturen in Originalauflösung, verlustfrei (Lord 6.12.: Reduzierung nur ohne Qualitätsverlust und nur als letztes Mittel).
