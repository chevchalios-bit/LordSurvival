# Lizenzliste fremder und erzeugter Inhalte (QS-B10, Master v17 Vorspann „eigene Inhalte“)

Jede Datei im Spiel, die nicht im Projekt von Hand geschrieben wurde, steht hier mit Quelle, Lizenz und Nennungspflicht.
Gekaufte Profi-Modelle (spätere Endfassung, Lords Entscheidung) kommen mit Rechnung/Lizenznummer in diese Liste, bevor sie eingebaut werden.

| Datei(en) im Spiel | Inhalt | Quelle | Lizenz | Nennung Pflicht? | Stand |
|---|---|---|---|---|---|
| `game/assets/zombies/zm_*`, `zw_*` (Netze `_lod0/_lod1.res`, Texturen `_albedo/_normal/_rough.res`) | Körper, Haut, Kleidung, Schuhe, Haare, Augen der 8 Test-Zombies | MakeHuman „makehuman_system_assets“, erzeugt mit MPFB 2.0.18 (makehumancommunity.org) | CC0 1.0 | nein (freiwillig in den Mitwirkenden) | Testbetrieb, 6.12.2026 |
| `game/assets/zombies/*_vpos.res`, `*_vnrm.res` (VAT) | Bewegungen idle, gehen, schlurfen, rennen, treffer, umfallen, liegen | Quaternius „Universal Animation Library“ (Standard), auf das MPFB-Skelett „game_engine“ übertragen | CC0 1.0 | nein | Testbetrieb |
| dieselben VAT | angriff, kriechen, Zombie-Haltung, Zucken | eigenes Werk (Asset-Thread, Skripte in Projektdateien `lordsurvival/assets/zombies/werkzeug/`) | eigenes Werk | – | Testbetrieb |
| Skelett und Gewichte (nur in der Quelle, nicht im Spiel) | game_engine-Rig | MPFB 2.0.18 (Programm GPL-3, wird nicht mitgeliefert; Ergebnis CC0) | CC0 1.0 | nein | – |
| `game/assets/materials/blocks/*` (albedo, normal_gl, orm, material.json) | Oberflächen der Blockmaterialien Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton | Quixel Megascans über Fab (IDs in je `material.json`), Lords Fab-Konto | Fab Standard License: Nutzung im Spiel erlaubt, auch außerhalb von Unreal; Rohdateien nicht einzeln weitergeben | nein | 6.12.2026 |
| `game/assets/ui/fonts/Barlow*.ttf`, `OFL.txt` | Schriften Barlow und Barlow Condensed der Oberfläche | Jeremy Tribby, Barlow (github.com/jpt/barlow, Google Fonts) | SIL Open Font License 1.1: Einbetten und Weitergabe im Spiel erlaubt, Lizenztext liegt bei, Schrift nicht einzeln verkaufen | Lizenztext mitliefern (liegt bei) | 6.12.2026 |
| `game/assets/ui/icons/*.png` | Symbole der Oberfläche (Reiter, Kategorien, Knöpfe, Zeichen) | eigenes Werk: SVG-Pfade vom UI-Designer, gerendert mit Chromium (Generator in Projektdateien `lordsurvival/ui/`) | eigenes Werk | – | 6.12.2026 |
| `game/assets/ui/menu/hintergrund.jpg` | Hintergrundbild Hauptmenü | eigenes Rendering „z2_dorf“ (Blender Cycles, eigene Szene, Projektdateien `lordsurvival/konzeptgrafiken/blender/`) | eigenes Werk | – | 6.12.2026 |
| `game/assets/ui/items/*.png` | gerenderte Gegenstands- und Blockbilder (Inventar, Formenmenü) | eigenes Werk: eigene Modelle im Bildstudio `game/src/UI/Icons/ItemStudio.cs`; Oberflächen aus Quixel-Megascans-Scans (Fab, Ordner `lordsurvival/assets/texturen/materialien_1k`, nur als fertiges Bild im Spiel, keine Rohdateien) | eigenes Werk; Scan-Anteil Fab Standard License (Megascans) | nein | 6.12.2026 |
| `game/assets/ui/studio/*.png` | Etiketten, Rinde, Hirnholz, Gewebe, Karte für das Bildstudio (Texte und Marken erfunden) | eigenes Werk (prozedural, Schrift Barlow OFL) | eigenes Werk | – | 6.12.2026 |
| `game/assets/waffen/makarov_pm/*` (GLB, Texturen) | Pistole Makarov PM (Modell, Texturen) | „Makarov PM“ von Martin Trafas (TinoD2), Sketchfab dbf03ce95c834cb7b07edba799dcd46a, über Lords 7DtD-Mod Makarov_Kit | CC BY 4.0 | ja: „Makarov PM“ by Martin Trafas, CC BY 4.0 | 6.12.2026 |
| `game/assets/waffen/makarov_pm/makarov_pm_anim_vorlage.json`, Animationen im GLB | Bewegung von Schlitten/Magazin/Abzug, Ereigniszeiten | Izayo Weaponpack (7DtD-Mod), aus Lords Makarov_Kit | ROT: nur privat, nur Vorlage; vor jeder Weitergabe ersetzen | – | 6.12.2026 |
| `game/assets/waffen/makarov_pm/makarov_pm_werte.json` | Werte, Rezept, Forschung | Lords eigene Mod-Werte | eigenes Werk | – | 6.12.2026 |
| `game/assets/waffen/malorian/*` (GLB, Texturen, Varianten) | Pistole Malorian Arms 3516 mit allen Anbauteilen, Griffen, Lackierungen | Fallout-4-Mod „Cyberpunk 2077 - Malorian Arms 3516“ (Nexus), Nachbau einer CD-Projekt-Waffe, über Lords 7DtD-Mod Malorian_Kit | ROT: nur privat; vor jeder Weitergabe ersetzen | – | 6.12.2026 |
| `game/assets/waffen/malorian/malorian_anim_vorlage.json`, Animationen im GLB | Bewegung Schlitten/Magazin/Abzug/Hahn, Zeiten | Clips aus Lords Malorian_Kit (vermutlich 7DtD-Grundspiel-Ableitung) | ROT: nur Vorlage | – | 6.12.2026 |
| `game/assets/waffen/rainier_ak/*` (GLB, Texturen) | Sturmgewehr Rainier AK mit Holovisier, Lampe, Schalldämpfer, Bewegungsmelder, Glücksbringer | Fallout-4-Mod „Rainier AK“ (Nexus), über Lords 7DtD-Mod RainierAK_Kit | ROT: nur privat; vor jeder Weitergabe ersetzen | – | 6.12.2026 |
| `game/assets/waffen/rainier_ak/rainier_ak_anim_vorlage.json`, Animationen im GLB | Spannschieber/Magazin beim Nachladen | 7DtD-Grundspiel Tactical AR (The Fun Pimps), aus Lords Kit | ROT: nur Vorlage | – | 6.12.2026 |
| `game/assets/waffen/mp9/*` (GLB, Texturen) | Maschinenpistole B&T MP9 mit 32 Anbauteilen (15 Visiere, 9 Vordergriffe, Lampen, Laser, Schalldämpfer, Schaft, Magazin, Farbe) | Fallout-4-Mod „MP9 Pack“ (Nexus 110809, FafnyB), über Lords 7DtD-Mod MP9_Kit | ROT: nur privat; vor jeder Weitergabe ersetzen | – | 6.12.2026 |
| `game/assets/waffen/mp9/mp9_anim_vorlage.json`, Animation im GLB | Magazin/Spannschieber beim Nachladen | 7DtD-Grundspiel SMG (The Fun Pimps), aus Lords Kit | ROT: nur Vorlage | – | 6.12.2026 |
| `game/assets/waffen/malorian/malorian_werte.json`, `rainier_ak_werte.json`, `mp9_werte.json` | Werte, Anbauteil-Werte, Rezepte, Forschung | Lords eigene Mod-Werte | eigenes Werk | – | 6.12.2026 |
| alle übrigen Modelle, Shader, Texturen aus Code, Karten, Texte | Gelände, Häuser, Bäume, Gras, Himmel, Wasser, Händler, Ersatz-Zombiefigur | eigenes Werk (LordSurvival) | eigenes Werk | – | – |

Grundsätzlich kein Inhalt aus 7 Days to Die, Undead Legacy oder anderen Spielen. Ausnahme nach Lords Auftrag vom 6.12.2026 (Übernahme seiner 7DtD-Waffen-Mods, reines Privatprojekt): die oben mit ROT markierten Teile. Sie sind nur privat nutzbar und müssen vor jeder Weitergabe ersetzt werden, auch an Mitspieler. Alle roten Dateien stehen einzeln in `docs/LIZENZ_ROT.txt`; finden mit `grep -v '^#' docs/LIZENZ_ROT.txt`, prüfen ob alle noch da sind mit `tools/waffen/rot_pruefen.sh`.

Prüfsummen der Quellpakete stehen in `lordsurvival/assets/zombies/LIESMICH.md`.
Umwandlung ins Spiel: `tools/zombies/import_zombies.gd` (15 Bilder/s, Texturen GPU-komprimiert, Normale oktaedrisch).
