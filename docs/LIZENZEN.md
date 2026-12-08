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
| `game/assets/materials/kiste/*` (albedo, normal_gl, orm, material.json, 1K) | Lagerkiste: Holz „Wooden Planks“ tiynbcjbw, Eisen „Rusty Metal Sheet“ tkdicbgew | Quixel Megascans über Fab, Lords Fab-Konto (aus `lordsurvival/assets/texturen/materialien_1k`) | Fab Standard License: Nutzung im Spiel erlaubt; Rohdateien nicht einzeln weitergeben | nein | 6.12.2026 |
| `game/assets/models/kisten/*.glb` | Beutekisten in 5 Zuständen (intakt, abgenutzt, offen, zerstoert, truemmer), Bretterkiste v2 | eigene Geometrie des Asset-Threads (`lordsurvival/assets/fab_kisten/werkzeug/bau.py`); Holz Quixel Megascans „Wood Planks“ throbglfw über Fab, Lords Fab-Konto | eigenes Werk; Scan-Anteil Fab Standard License (Megascans), Rohdateien nicht einzeln weitergeben | nein | 6.12.2026 |
| `game/assets/ui/fonts/Barlow*.ttf`, `OFL.txt` | Schriften Barlow und Barlow Condensed der Oberfläche | Jeremy Tribby, Barlow (github.com/jpt/barlow, Google Fonts) | SIL Open Font License 1.1: Einbetten und Weitergabe im Spiel erlaubt, Lizenztext liegt bei, Schrift nicht einzeln verkaufen | Lizenztext mitliefern (liegt bei) | 6.12.2026 |
| `game/assets/ui/icons/*.png` | Symbole der Oberfläche (Reiter, Kategorien, Knöpfe, Zeichen) | eigenes Werk: SVG-Pfade vom UI-Designer, gerendert mit Chromium (Generator in Projektdateien `lordsurvival/ui/`) | eigenes Werk | – | 6.12.2026 |
| `game/assets/ui/menu/hintergrund.jpg` | Hintergrundbild Hauptmenü | eigenes Rendering „z2_dorf“ (Blender Cycles, eigene Szene, Projektdateien `lordsurvival/konzeptgrafiken/blender/`) | eigenes Werk | – | 6.12.2026 |
| `game/assets/ui/items/*.png` | gerenderte Gegenstands- und Blockbilder (Inventar, Formenmenü) | eigenes Werk: eigene Modelle im Bildstudio `game/src/UI/Icons/ItemStudio.cs`; Oberflächen aus Quixel-Megascans-Scans (Fab, Ordner `lordsurvival/assets/texturen/materialien_1k`, nur als fertiges Bild im Spiel, keine Rohdateien) | eigenes Werk; Scan-Anteil Fab Standard License (Megascans) | nein | 6.12.2026 |
| `game/assets/ui/studio/*.png` | Etiketten, Rinde, Hirnholz, Gewebe, Karte für das Bildstudio (Texte und Marken erfunden) | eigenes Werk (prozedural, Schrift Barlow OFL) | eigenes Werk | – | 6.12.2026 |
| `game/assets/sounds/wetter/donner_*`, `regen_dach_*`, `regen_mittel_loop`, `wind_boeen_laub_loop` | Donner nah/mittel/fern/innen, Regen auf Holz-/Blechdach, Regen auf Flächen, Herbstwind (bearbeitet: gefiltert, geschnitten, gepegelt) | Fab „Free City & Nature Sounds“, Gregor Quendel – Cinematic Sound Design (fab.com/listings/15f8225f-057b-4536-af62-7a43ec328632), Lords Fab-Konto | Fab Standard License: im Spiel erlaubt, Rohdateien nicht einzeln weitergeben | nein | 6.12.2026 |
| `game/assets/sounds/wetter/regen_leicht_loop`, `regen_stark_loop`, `wind_stark_loop` | Waldregen leicht/stark, starker Wind (bearbeitet) | Fab „Essential Ambience SFX“, Sound Kajiya (fab.com/listings/c4e9f60e-f1c1-433c-8b1b-fb5867da0d64) | Fab Standard License | nein | 6.12.2026 |
| `game/assets/sounds/wetter/sturm_regen_loop`, `regen_fenster_innen_loop` | Sturmregen außen, Regen am Fenster innen (bearbeitet) | Sonniss #GAMEAUDIOGDC 2026 Bundle (InMotionAudio „Back Garden Storm“, Jake Fielding „Interior Wind Rain and Storms“) | Sonniss GDC Bundle EULA: lizenzfrei, privat und kommerziell, Bearbeitung erlaubt; nicht einzeln weitergeben, kein KI-Training | nein | 6.12.2026 |
| `game/assets/sounds/oberflaeche/*` (UI-Klänge v2, bearbeitet, geschichtet, umgepegelt) | Gegenstands-, Stoff-, Holz-, Metall-, Glas-, Münz-, Buch-, Knarr- und Riegelgeräusche | Kenney „RPG Audio“ und „Impact Sounds“ (kenney.nl) | CC0 1.0 | nein (freiwillig in den Mitwirkenden) | 6.12.2026 |
| `game/assets/sounds/oberflaeche/*` (dieselben, Teil der Ebenen) | Buchseiten, Koffer, Kleinmetall, Schreibmaschine, Auto-Bedienteile, Spielkarten, Karabiner; Papier; Spielsteine, Stofftasche, Feile, Schloss/Riegel; T-Shirt, Instrumentenkoffer, Klett, Wäschekorb | Sonniss #GAMEAUDIOGDC 2026 Bundle Teil 1: 344 Audio (Antique Books, Antique Luggage, Antique Small Metals, Antique Typewriter, Car Foley Vol. 1, Casino Cards Vol. 1, Climbing Gear Foley Vol. 1), Cinematic Sound Design (Paper Foley), Epic Stock Media (Board Game, Fantasy Game 2, HD Game Materials, HD Lock And Mechanism Sound Design Kit), InMotionAudio (Foley T-Shirt, Instrument Case, Velcro, Washing Basket Foley) | Sonniss GDC Bundle EULA: lizenzfrei, privat und kommerziell, Bearbeitung erlaubt; nicht einzeln weitergeben, kein KI-Training | nein | 6.12.2026 |
| `game/assets/sounds/atmo/drone_*_loop` (19 Schleifen, gekürzt, neu geschleift, gepegelt) | dunkle Drones für Bunker, Keller, Tunnel, Blutmond | Fab „Horror Ambient Sound Effects Pack_01“, danes_dysfunction (fab.com/listings/85cf0752-628a-4ed2-b68d-0234cc7ad8c2), aus Lords Fab-Bibliothek | Fab Standard License | nein | 6.12.2026 |
| `game/assets/sounds/atmo/see_ufer_wellen_loop`, `hagel_innen_loop` (neu gepegelt) | Uferwellen am See, Hagel innen | Sonniss #GAMEAUDIOGDC 2026 Bundle (Epic Stock Media „Public Spaces – Storms, Lakes, Parks and Rural Nature Exteriors“, Jake Fielding „Interior Wind Rain and Storms“) | Sonniss GDC Bundle EULA: lizenzfrei, privat und kommerziell, Bearbeitung erlaubt; nicht einzeln weitergeben, kein KI-Training | nein | 6.12.2026 |
| `game/assets/sounds/atmo/` Biom-Schichten (wind_*, voegel_tag, insekten_nacht, moor, bach, fluss, raum_*, stadt_wind_blech; verkettet, geschleift, gefiltert, gepegelt) | Wind, Vögel, Insekten, Moor, Wasser, Raumton | Fab „Essential Ambience SFX“, Sound Kajiya (fab.com/listings/c4e9f60e-f1c1-433c-8b1b-fb5867da0d64); Fab „Free City & Nature Sounds“, Gregor Quendel – Cinematic Sound Design (fab.com/listings/15f8225f-057b-4536-af62-7a43ec328632); Sonniss #GAMEAUDIOGDC 2026 (Altbestand Wiese/Grillen/Blechwind) | Fab Standard License bzw. Sonniss GDC Bundle EULA | nein | 6.12.2026 |
| alle übrigen Modelle, Shader, Texturen aus Code, Karten, Texte | Gelände, Häuser, Bäume, Gras, Himmel, Wasser, Händler, Ersatz-Zombiefigur | eigenes Werk (LordSurvival) | eigenes Werk | – | – |

Kein Inhalt aus 7 Days to Die, Undead Legacy oder anderen Spielen. Prüfsummen der Quellpakete stehen in `lordsurvival/assets/zombies/LIESMICH.md`.
Umwandlung ins Spiel: `tools/zombies/import_zombies.gd` (15 Bilder/s, Texturen GPU-komprimiert, Normale oktaedrisch).

## Geplante Physik-Erweiterungen (Lord 6.12. 15:43, noch nicht im Repo)

Prüfung: Doc „Physik-Erweiterungen für Godot“ (Projekt), freigegeben in Master v18 04e. QS prüft jede Zeile vor der Übernahme. Jede Zeile bekommt beim Einbau Version/Commit, Herkunft und Lizenztext.

| Erweiterung | Quelle | Lizenz | Verwendung | Stand |
|---|---|---|---|---|
| Active Ragdoll | github.com/DanilKhmyrov (Godot Asset Library) | MIT | Vorlage, Kern nach C# übertragen (PHYS-01) | geplant |
| Drop-In Ragdoll | Godot Asset Library | unklar | erst nach Lizenzprüfung | gesperrt bis Prüfung |
| VoronoiShatter | Godot Asset Library | MIT | Bruchstücke vorberechnen (PHYS-02) | geplant |
| ShatterKit | Kaufpaket 19,99 $ | kommerziell | optional, nur mit Lords Kaufzusage | nicht gekauft |
| Shift Advanced Vehicle Physics | Godot Asset Library | MIT | Fahrzeuge M3 (PHYS-03) | später |
| Bounded Buoyancy | Godot Asset Library | MIT | Auftrieb (Welt) | geplant, Welt-Thread |
| Bone Cloth + SpringBoneSimulator3D | Asset Library / Godot eingebaut | MIT | Stoff/Kleidung (Technical Artist) | geplant |

## Bodenscans Gelände (Optik T3)

`game/assets/materials/ground/boden_albedo.webp`, `boden_normal.webp`: acht Bodenflächen von Poly Haven (polyhaven.com), Lizenz CC0 (gemeinfrei, keine Namensnennung nötig): leafy_grass, forest_leaves_02, forest_ground_04, brown_mud_leaves_01, grass_path_2, gravel_floor, brown_mud_02, brown_mud_rocks_01. Auf 1024² verkleinert und zu Texturstapeln gepackt (`boden_lagen.json`).
