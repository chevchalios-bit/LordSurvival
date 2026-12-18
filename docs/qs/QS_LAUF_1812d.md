# QS Lauf 18.12.2026 (d) - Bündel, Holzwand-Shader, Kurzbilder (Master v19 Kap. 13d)

Noten nur nach Spielbild (Schulnote / von 10), streng. Keine Familie ist "fertig". Bilder: `docs/qs/bilder_lauf_1812d/{bb1,bb2,bb3}/` (960 px, Kamera wie Lauf 18.12c, Bühne Lauf0030Buehne). Das Fenster war bis 08:15 begrenzt (PC-Übergabe an den Leistungsprüfer).

## Stand des Lauf-Branches (lokal, nie gepusht): lauf/buendel-1812d
- Basis claude/bloecke-katalog-anmeldung 135e783c3, darauf lokaler Arbeitsstand (180a9acea), BB2 90b30c984 (enthält ad939dde; 4c4a9e63 noch NICHT drin, kommt in der Runde 09:30), BB3 777d693b8 (enthält 826d257a9).
- Konflikte: zugaenge_bb2/bb3.json = theirs. vorab_pruefung.py/vorab_ausnahmen.json = origin/claude/project-thread-169urd. glbbau.py: beide Seiten vereint (cutoff von BB2 plus extras alpha_ferne). phmat.py: BB2-Seite (BB3-Seite war in allen 5 Konfliktstellen leer).
- p64_steckdosen_lokal.py, klinker_formen_lauf.py, neue_bloecke_index.py --nur-zugaenge --lauf-ersetzen gelaufen (Zugangslisten neu 108, geändert 399). Geänderte neue_bloecke.json NICHT auf den Anmelde-Branch.
- Import einfädig (ca. 25 min), build 0 Fehler.

## Test
NeueBloeckeTest allein: 55 von 56 bestanden (Ziel 56/56 verfehlt). Rot: "Neue Blöcke (Teilmenge im Projekt): Modell lädt ..., Maße stimmen mit dem Index" mit 7 Befunden:
- 5 x wandset_klinker_halb_links/halb_rechts/viertel_ol/viertel_or/viertel_ul: Ursache ist der Lauf-Ersatz (klinker_formen_lauf.py) - die Muster-GLB sind echte Zuschnitte (Breite 0,5 bzw. 0,5 x 0,5), der Index trägt noch das Maß der Vollform (1 x 1 x 1,014). Kein Modellfehler, nur Lauf-Stand gegen Index; löst sich mit der Tafel-Entscheidung (Index mitziehen oder Lauf-Ersatz lassen).
- ls_block_kassentheke_ecke_graphit_1x1: GLB (0,97 x 1,05 x 0,97) statt Index (1 x 1,05 x 0,82). Eigner Block-Bauer (Index/GLB passen nicht zusammen), nicht angefasst.

## Shader wandduenn.gdshader (Punkt 4)
Alle vier Änderungen wörtlich angewandt (STOSS 0,12 als const nach "uniform int zustand", Schleife 12, beide Vergleiche STOSS, Ton 0,93 + 0,13 * r3). Zeilen stimmten mit der Vorgabe überein.
Im Bild (holzwand.jpg): Bretter laufen erkennbar länger, die Wand ruhiger als in 1812c; dass wandduenn für die Holzwand rendert, folgt daraus (Stoßbild hat sich geändert). Es bleiben senkrechte Stöße im etwa 1-m-Raster sichtbar, die nach Blockgrenzen aussehen; ob sie aus der Atlas-Textur gebacken sind, ist NICHT belegt (nur ein Bild, kein Gegenversuch).
Roter Fleck links und schwarzer Fleck oben rechts: kein Fehler, sondern gewollte seltene Varianten, die der Job in die Wand setzt (tools/blockbau/p47_wandset_duenn_muster.py Zeile 32): _v8 = Rest vom roten Anstrich (Zelle x=-2,5 / y=1), _v6 = dunkle Bretter (Zelle x=2,5 / y=2). Nicht behoben. Befund: _v6 wirkt fast schwarz und rechteckig, zu hart gegen die übrigen Bretter; Vorschlag Block-Bauer: aufhellen.

## Noten (nur Spielbild)
| Bild | Note | Befund |
|---|---|---|
| Holzwand 5 m / 20 m | 3 / 5 | Längere Bretter, ruhiger als vorher (3- / 5); Stoßraster 1 m noch lesbar, zwei seltene Varianten ziehen den Blick. |
| Stahlbeton 5 m / 20 m | 2- / 7 | Fugenraster und Ankerpunkte spärlich, keine Kachelung; 20 m ruhig, 3x-Ausschnitt flach. |
| Maschendraht Garten 5/12/20 m | 3 / 5 | 5 m gut lesbar, 12 m dunkle Rauten, 20 m nur ein heller Streifen ohne Flimmern. Ob draht_ferne (Schleier ab ~12 m) greift, ist NICHT geprüft (GLB-Materialnamen nicht kontrolliert). |
| Garagentor Milchglas zu / offen | 2- / 7 | Milchglas glaubhaft, Rahmen sauber, offen fährt das Tor unter die Decke; im offenen Bild kleiner schwarzer Strich in Feld 2 (Artefakt). |
| Eisentor 4 Zustände, 10 m | 3 / 5 | heil dunkelgrün, verwittert rostig deutlich; beschädigt und zerstört kaum voneinander zu unterscheiden. |
| Werkbank rostig v11, Reihe | 3+ / 6 | Lack platzt zustandsweise weiter ab, zerstört steht schief; Unterschied heil / verwittert gering. |
| Spind zu / offen, Karton | 2- / 7 | Tür öffnet sauber, Innenraum mit Stange und Brett, Karton lesbar; Innenraum sehr dunkel. |
| Hängeleuchte von unten | 2 / 7 | Körper, Wannenfläche und Halter stimmig. |
| Schiebetor Werkstatt | 3 / 6 | Torblatt Blech/Holz, Rahmen offen. |
| Hoftor Schiebe Blech Trapez 4 Zustände | 2- / 7 | Zustände gut unterscheidbar, vierter hängt schief. |

## Nicht gelungen / offen
- Steckdosen nah (bb1_153/154): Bild FEHLGESCHLAGEN, die Kamera trifft nur Wandfläche bzw. Gras, keine Dose im Bild. Offen (Kamera/Item-Position der Zugangsliste prüfen).
- Nicht angesehen (nur erzeugt): putz.jpg, hofzaun.jpg.
- Keine ALT/NEU-Tafeln gebaut (Zeit), Vergleich nur gegen docs/qs/bilder_lauf_1812c.
- Handkurbel-Nahbild (BB2 4c4a9e63): nicht gemacht, Kopf nicht eingemischt.
- Leistung nicht gemessen, volle Suite und Rauchtest nicht gelaufen.
