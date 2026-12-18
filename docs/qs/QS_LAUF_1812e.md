# QS Lauf 18.12.2026 (e) - Kurzbilder open-Clips, Handkurbel (Master v19 Kap. 13d)

Noten nur nach Spielbild (Schulnote / von 10), streng, nichts ist "fertig". Bilder: `docs/qs/bilder_lauf_1812e/` (960 px, Buehne Lauf0030Buehne, Forward+, alle 7 angesehen).

## Stand Lauf-Branch (lokal, nie gepusht): lauf/buendel-1812e
- Basis Anmelde-Branch d1066acbe, BB2 origin/claude/project-thread-dksdhd b37ef184b, BB3 origin/claude/project-thread-8cqjvh e59bb8410 (NICHT eef201c8: Aktenschraenke/Stahlkisten neu kommen ins naechste Fenster). Beide Merges ohne Konflikt. Klinker: 8 Muster-GLB (halb_links/rechts/oben/unten, viertel_ol/or/ul/ur) mit Muster-Massen in zugaenge_klinker_zuschnitte.json (0,505 breit, Ueberstand <= 0,005), Index mit --nur-zugaenge --lauf-ersetzen neu. Import einfaedig 13 min, build 0 Fehler.
- Shader-Aenderungen (Laeufer, Wandkrone 4 m) vom Anmelde-Branch eingemischt.

## Test
NeueBloeckeTest allein, zweimal (vor und nach den Shader-Aenderungen): je "Tests: 55 bestanden, 1 fehlgeschlagen". Rot: "Neue Bloecke (Teilmenge im Projekt): Modell laedt, hat Netz und -col-Kollision, Masse stimmen mit dem Index (+-0,15 m), Ursprung unten (y >= -0,05)": ls_block_kanaldeckel_1x1_hinten / _hinten_beschaedigt / _hinten_verwittert: Ursprung y -0,06 (3 Befunde). Herkunft BB2 (bb2/kanaldeckel_alt, p85/v2), nicht angefasst. Die Klinker-Masse sind jetzt gruen, keine Maschendraht-Befunde, draht_ferne.gdshader nicht geaendert.

## Noten (nur Spielbild)
| Bild | Note | Befund |
|---|---|---|
| dachluke.jpg oben (heil / "open") | n.b. | Falsch gebaut: beide Luken zu (Job ohne Clip), die rechte ist NICHT offen, Beschriftung irrefuehrend. Zugestand: Deckel dunkelblau mit grossen orangen Rostflecken, wirkt auf Ziegelsockel stark gefleckt. Note 4 / 5 |
| dachluke.jpg unten (open) | 2- / 8 | Deckel klappt sauber auf, Sockel Ziegel glaubhaft; Innen dunkel, kein Einstiegsschacht sichtbar (Blick von aussen). |
| kuehlraumtuer.jpg oben heil/verwittert | 3 / 6 | Tuer weiss mit Flecken, Rahmen dunkel; verwittert kaum vom heilen Stand zu unterscheiden. |
| kuehlraumtuer.jpg unten open | 2- / 8 | Tuer schwenkt auf, Rahmen und Schwellenblech klar, Schatten stimmt. |
| haustuer.jpg open | 2 / 8 | Gruene Tuer mit Fenstern schwenkt weit auf, weisser Rahmen sauber; Rahmen wirkt neu, nicht verwittert (Zustand heil). |
| handkurbel.jpg gross und klein, heil/verwittert, 1,5 m | 3 / 6 | Rost am Kurbelarm und Bolzenkopf, Gehaeuse dunkelblau, gelbes Schild. Frage "Rostlaeufer unter den Bolzen auf Abstand": NEIN, nicht sichtbar; der Rost sitzt am Kurbelarm, unter Bolzen/Schrauben keine Laeufer. Verwittert unterscheidet sich vor allem durch Kantenrost. Bauteil schwebt ohne Wand (Buehne). |
| spind.jpg open | 2- / 8 | Tuer weit offen, Regalboden und Kleiderstange innen sichtbar, Blau-Metall glaubhaft; Griff ragt als dunkler Fleck. |
| aktenschrank.jpg | 5 / 3 | Fehler im Lauf-Stand: komplett WEISS ohne Material, kein Clip open (neuer BB3-Stand eef201c8 nicht eingemischt). |
| stahlkiste.jpg | 5 / 3 | Fehler im Lauf-Stand: komplett WEISS ohne Material, kein open-Clip. Gleicher Grund. |

## A/G/M/P/V
A: Kurzbilder ohne Spielwelt. G/M: Masse laut Index. P: Leistung nicht gemessen. V: Vorher/Nachher nur fuer Dachluke (kein "alter Stand" gerendert).

## Offen
Dachluke Vorher/Nachher mit echter Zu/Offen-Paarung; eef201c8 einmischen und Aktenschrank/Stahlkiste neu rendern; Kanaldeckel hinten (y -0,06, BB2); Rostlaeufer unter den Bolzen der Handkurbel.
