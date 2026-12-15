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
| `game/assets/moebel_muster/{kommode_1,couchtisch_1,schrank_gross,stehlampe_holz,haengeleuchte,tischlampe_buero,stuhl_holz_alt,stuhl_holz_weiss,tellerregal,kinderbett}.glb` | Musterhaus-Möbel: Kommode, Couchtisch, Kleiderschrank, Stehlampe, Hängeleuchte, Bürolampe, zwei Holzstühle, Tellerregal, Kinderbett (Bed Wood Single) (umgewandelt: Ursprung unten mittig, Kollision nach Form) | Quixel Megascans über Fab, Lords Fab-Konto: `Residential_European_Rural_Furniture_*` (Rural_Dresser_Wood_01, Rural_Table_Wood_Low_01, Stühle, Tellerregal), `Historic_Mansion_Furniture_*` (Mansion_Wardrobe_Wood_Large), Wooden_Floor_Lamp, Lighting_Fixtures_Set_1, Urban_Office_Lamp (Herkunft je Teil: Projektdateien `lordsurvival/assets/KATALOG.md`, Gruppen 3a/3c/3d) | Fab Standard License: Nutzung im Spiel erlaubt, auch außerhalb von Unreal; Rohdateien nicht einzeln weitergeben | nein | 9.12.2026 |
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
| `game/assets/sounds/zombies/zombie_{roecheln,knurren,angriff,tod}_*` (geschnitten, teils verfremdet, gepegelt) | Zombiestimmen: Röcheln, Knurren, Angriff, Tod | Sonniss #GAMEAUDIOGDC Bundle: Epic Stock Media „Humanoid Creatures Vol 4“, „Halloween Game“, SoundBits „Vox Bestiae“, 344 Audio „Haunting Ambiences Vol. 5“ | Sonniss GDC Bundle EULA: lizenzfrei, privat und kommerziell, Bearbeitung erlaubt; nicht einzeln weitergeben, kein KI-Training | nein | 8.12.2026 |
| `game/assets/sounds/zombies/zombie_{angriff,tod,knurren}_*` (Teil: stark verfremdete Männerstimmen, keine Worte) | Angriff, Tod, Stöhnen, Grunzen als Zombie-Grundlage | Fab „Male Character Vocalizations Sound Effects Pack LITE Edition“, Hove Audio (kostenlos; Fab-Eintrag vermutlich fab.com/listings/6199187d-eb1e-4b30-ae3e-a46fece5e83e, Asset-Verteiler bitte bestätigen) | Fab Standard License | nein | 8.12.2026 |
| `game/assets/sounds/waffen/nahkampf_treffer_*` (gepegelt) | Nahkampftreffer auf Körper | Sonniss #GAMEAUDIOGDC Bundle: David Dumais Audio „Melee Weapons Sound Effects Pack 2“ | Sonniss GDC Bundle EULA (wie oben) | nein | 8.12.2026 |
| `game/assets/sounds/welt/tuer_metall_*` (geschnitten, Tonhöhe, geschichtet) | Stahltür auf/zu | Sonniss GDC 2026: InMotionAudio „USA Hotel“ (Treppenhaustür); Kenney „Impact Sounds“ (CC0) | Sonniss GDC Bundle EULA / CC0 1.0 | nein | 8.12.2026 |
| `game/assets/sounds/welt/tuer_holz_*` (aus Einzelteilen gebaut) | Holztür auf/zu: Klinke, Knarzen, Schlag, Riegel | Kenney „RPG Audio“, „Impact Sounds“ (CC0); Sonniss GDC 2026: 344 Audio „Cinema Experience Vol. 1“, Epic Stock Media „HD Lock And Mechanism Sound Design Kit“ | CC0 1.0 / Sonniss GDC Bundle EULA | nein | 8.12.2026 |
| `game/assets/sounds/waffen/schuss_makarov_pm*`, `makarov_pm_*`, `waffe_*` (geschnitten, mono, gepegelt; Schuss mit Raumanteil aus Vanilla-Fernschuss) | Makarov: Schuss nah/fern/Schalldämpfer, Leerklick, Nachladen in Teilen, Zielen; allgemein Ziehen, Wegstecken, Waffenbewegung | **ROT** – aus Lords 7DtD-Installation (Lord 8.12. 16:11 „Alle Waffen Sounds aus meinen Mods nehmen“): zz_UL_LordWaffen (makarovpm.unity3d, Izayo-Prefab), GManEFTWeaponAudio, 7 Days to Die Vanilla (weapons.bundle). Herkunft je Clip: Lords PC `I:\LordSurvival\_quellen\sounds\waffen_mods\katalog.csv` | Rechte bei den Mod-Autoren bzw. The Fun Pimps; nur für Lords privates Projekt, vor jeder Weitergabe ersetzen (`game/assets/sounds/waffen/LIZENZ_ROT.txt`) | – | 8.12.2026 |
| `game/assets/animation/ego/ego_nahkampf_7d_einhand.glb/.json`, `ego_nahkampf_7d_beid.glb/.json` (+ `.glb.import`) | Ego-Nahkampfbewegungen Keule/Rohr, Machete, Axt, Vorschlaghammer (ruhe, schlag, schwer, ziehen, wegstecken), auf LS-Mensch v2.1 übertragen (tools/animation/sieben) | **ROT:** Vanilla 7 Days to Die (The Fun Pimps), per AssetRipper aus dem Spiel ausgelesen (Lord 8.12. 20:10) | proprietär, keine Lizenz zur Weitergabe | entfällt: NUR PRIVAT, vor jeder Weitergabe/Veröffentlichung ersetzen | privat, Grundgerüst 9.12.2026 |
| `game/assets/animation/ego7/ego_7d_1zu1_v21.glb` (+ `.import`, ausgelagerte Bilder `ego_7d_1zu1_v21_*`) | Ego-Nahkampf 7DtD 1:1 (Lord 10.12. 15:01): baseRigFP-Skelett, 34 Clips Hold/Fire/FireHeavy/Unholster/Holster mit Fingern, Anker Waffe7R/RightWeapon7; Armhaut = eigene Spielerfigur v2.1 auf 7DtD-Skelett (tools/animation/arm7/bau7_paket.py, haut7.py) | **ROT:** Vanilla 7 Days to Die (The Fun Pimps), Bewegungen und Skelett aus common.bundle; Armnetz eigen | proprietär, keine Lizenz zur Weitergabe | entfällt: NUR PRIVAT, vor jeder Weitergabe/Veröffentlichung ersetzen | privat, 10.12.2026 |
| alle übrigen Modelle, Shader, Texturen aus Code, Karten, Texte | Gelände, Häuser, Bäume, Gras, Himmel, Wasser, Händler, Ersatz-Zombiefigur | eigenes Werk (LordSurvival) | eigenes Werk | – | – |

Kein Inhalt aus 7 Days to Die außer den ROT markierten Teilen (nur privat, Lord 6.12.), kein Inhalt aus Undead Legacy oder anderen Spielen. Prüfsummen der Quellpakete stehen in `lordsurvival/assets/zombies/LIESMICH.md`.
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

## Deko- und Müll-Modelle (Z34–Z47)

Je Teil Lizenzart in `docs/LIZENZEN_DEKO.md` und im Teil-Eintrag von `game/assets/deko/deko_musterhaus.json`: Poly Haven/ambientCG = CC0, Megascans/Fab = Fab Standard (im Spiel erlaubt, Rohdateien nicht weitergeben). Rot = „nur Unreal“ oder ungeklärt (derzeit 3 Teile aus Construction_VOL2: farbeimer, kabeltrommel, schubkarre; nicht im Musterhaus-Satz), nur gekennzeichnet zeigen.

Gemälde in den Bilderrahmen (bilderrahmen_*_v12–v27): Motiv Public Domain + Rahmen Eigenbau. 16 Gemälde von Wikimedia Commons, alle Maler 1898 oder früher gestorben; Reproduktionen gemeinfreier Bildwerke sind nach § 68 UrhG nicht geschützt (Ober-QS 09.12.2026 FREI):

- bilderrahmen_gefallen_v18: Fjodor Wassiljew († 1873), Fyodor Vasilyev - Thaw - Google Art Project.jpg – https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_-_Thaw_-_Google_Art_Project.jpg
- bilderrahmen_gefallen_v24: Théodore Rousseau († 1867), Sortie de forêt à Fontainebleau, soleil couchant par Théodore Rousseau.jpg – https://commons.wikimedia.org/wiki/File:Sortie_de_for%C3%AAt_%C3%A0_Fontainebleau,_soleil_couchant_par_Th%C3%A9odore_Rousseau.jpg
- bilderrahmen_gefallen_v27: Pieter Claesz († 1660), Pieter Claesz - still life famsf.jpg – https://commons.wikimedia.org/wiki/File:Pieter_Claesz_-_still_life_famsf.jpg
- bilderrahmen_gross_v12: Iwan Schischkin († 1898), Ivan Ivanovich Shishkin - Rye field, 1878.jpg – https://commons.wikimedia.org/wiki/File:Ivan_Ivanovich_Shishkin_-_Rye_field,_1878.jpg
- bilderrahmen_gross_v16: Alexei Sawrassow († 1897), RooksBackOfSavrasov.jpg – https://commons.wikimedia.org/wiki/File:RooksBackOfSavrasov.jpg
- bilderrahmen_gross_v20: John Constable († 1837), John Constable - The Hay Wain (1821).jpg – https://commons.wikimedia.org/wiki/File:John_Constable_-_The_Hay_Wain_(1821).jpg
- bilderrahmen_gross_v23: Meindert Hobbema († 1709), Meindert Hobbema 001.jpg – https://commons.wikimedia.org/wiki/File:Meindert_Hobbema_001.jpg
- bilderrahmen_klein_v14: Iwan Schischkin († 1898), At the Edge of a Birch Grove (Shishkin).jpg – https://commons.wikimedia.org/wiki/File:At_the_Edge_of_a_Birch_Grove_(Shishkin).jpg
- bilderrahmen_klein_v17: Alexei Sawrassow († 1897), Алексей К. Саврасов - Проселок (1873).jpg – https://commons.wikimedia.org/wiki/File:%D0%90%D0%BB%D0%B5%D0%BA%D1%81%D0%B5%D0%B9_%D0%9A._%D0%A1%D0%B0%D0%B2%D1%80%D0%B0%D1%81%D0%BE%D0%B2_-_%D0%9F%D1%80%D0%BE%D1%81%D0%B5%D0%BB%D0%BE%D0%BA_(1873).jpg
- bilderrahmen_klein_v21: Camille Corot († 1875), Souvenir de Mortefontaine - Jean-Baptiste Camille Corot - Musée du Louvre Peintures MI 692 bis - photo 2.jpg – https://commons.wikimedia.org/wiki/File:Souvenir_de_Mortefontaine_-_Jean-Baptiste_Camille_Corot_-_Mus%C3%A9e_du_Louvre_Peintures_MI_692_bis_-_photo_2.jpg
- bilderrahmen_klein_v25: Willem Claesz. Heda († 1680), Still Life Pewter and Silver Vessels and a Crab.jpg – https://commons.wikimedia.org/wiki/File:Still_Life_Pewter_and_Silver_Vessels_and_a_Crab.jpg
- bilderrahmen_mittel_v13: Iwan Schischkin († 1898), Shishkin, Ivan - Morning in a Pine Forest.jpg – https://commons.wikimedia.org/wiki/File:Shishkin,_Ivan_-_Morning_in_a_Pine_Forest.jpg
- bilderrahmen_mittel_v15: Iwan Schischkin († 1898), Ivan Shishkin - Winter.JPG – https://commons.wikimedia.org/wiki/File:Ivan_Shishkin_-_Winter.JPG
- bilderrahmen_mittel_v19: Fjodor Wassiljew († 1873), Fyodor Vasilyev Wet meadow Study 11011.jpg – https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_Wet_meadow_Study_11011.jpg
- bilderrahmen_mittel_v22: Jacob van Ruisdael († 1682), De molen bij Wijk bij Duurstede Rijksmuseum SK-C-211.jpeg – https://commons.wikimedia.org/wiki/File:De_molen_bij_Wijk_bij_Duurstede_Rijksmuseum_SK-C-211.jpeg
- bilderrahmen_mittel_v26: Jean Siméon Chardin († 1779), Jean Siméon Chardin - Still-Life with Cat and Rayfish - WGA04740.jpg – https://commons.wikimedia.org/wiki/File:Jean_Sim%C3%A9on_Chardin_-_Still-Life_with_Cat_and_Rayfish_-_WGA04740.jpg

## Bodenscans Gelände (Optik T3)

`game/assets/materials/ground/boden_albedo.webp`, `boden_normal.webp`: acht Bodenflächen von Poly Haven (polyhaven.com), Lizenz CC0 (gemeinfrei, keine Namensnennung nötig): leafy_grass, forest_leaves_02, forest_ground_04, brown_mud_leaves_01, grass_path_2, gravel_floor, brown_mud_02, brown_mud_rocks_01. Auf 1024² verkleinert und zu Texturstapeln gepackt (`boden_lagen.json`).

## Musterhaus-Möbel (game/assets/moebel_muster/, Runde 4, Inneneinrichter 9.12.)

Privatprojekt, Namensnennung nach CC BY 4.0:

| Teil (glb) | Werk | Urheber | Lizenz | Quelle |
|---|---|---|---|---|
| nachttisch_3s | Three Drawer Nightstand | David-SDUK | CC BY 4.0 | Fab/Sketchfab |
| wc | Toilet (Lowpoly-Fassung) | Osian3D | CC BY 4.0 | Fab/Sketchfab |
| badewanne | Simple Bathtub | neverfollow81 | CC BY 4.0 | https://sketchfab.com/3d-models/simple-bathtub-4f0df513307e4d8b958345570f6cf5b0 |
| waschbecken | Bathroom Sink Cabinet | jimbogies | CC BY 4.0 | Sketchfab |
| spiegel_blind | Worn Victorian Mirror (Antique Mirror) | MOJackal | CC BY 4.0 | Sketchfab |
| bett_doppel | Bed with a bed cover | Helindu.Art | CC BY 4.0 (vorsorglich, Fab gratis) | Fab/Sketchfab |

Fab-Standardlizenz (nur im Projekt, nicht weitergeben): sessel_alt, sofa_stoff (Max3d); esstisch, k_* (Old Worn Furniture Pack); fernseher_roehre (CRT TV). Eigenes Modell: kuehlschrank_alt (Asset-Thread).


## Tankstelle (game/assets/fab_ts, Stand v7 12.12.2026)

Namensnennung nach CC BY 4.0 (Sketchfab-Downloads, Liste in `_quellen/texturen/sketchfab_ccby/LIZENZEN_sketchfab.md`):

| Teil (glb) | Werk | Urheber | Lizenz | Quelle |
|---|---|---|---|---|
| regal_chips | Supermarket Potato Chips Shelf Asset | Rendevr | CC BY 4.0 | https://sketchfab.com/3d-models/supermarket-potato-chips-shelf-asset-4e4ccc3074f0474bbfa23611c46a4029 |
| regal_drinks | Supermarket Drinks Shelf Asset | Rendevr | CC BY 4.0 | https://sketchfab.com/3d-models/supermarket-drinks-shelf-asset-4f22309bf38e4941a3ea2237ac886acb |

CC0 (Poly Haven, keine Namensnennung nötig): tonne (Metal Trash Can, polyhaven.com/a/metal_trash_can). v8: nur die saubere Tonne samt Griffen (ohne Rost-Tonne und ohne die daneben liegenden Deckel), Texturen 1024 px, 0,55 MB.

Fab gratis (Fab-Standardlizenz, nur im Projekt, nicht weitergeben): zapfsaeule (Urban Gas Station Pump Metal Weathered), automat (Drink vending machine), leuchte (Fluorescent Ceiling Lamp), kasse, terminal, trenner, korb, korb_alt, preisschild, plakat, gurken, joghurt, kaffee, marmelade, muesli, reis, zucker (Free Supermarket Props Sample) sowie die übrigen Megascans-/Fab-Props im Ordner (besen, betonsperre, eimer, fass, fass_kaputt, gasflasche, gastank, kanister, leiter, muellhaufen, oeldose, rad, reifenstapel, schubkarre).


## Car Repair Garage and MOT Workshop — 3DAssets.dev (CC0 1.0)

- Quelle: https://3dassets.dev/packs/car-repair-garage-and-mot-workshop (CC0 1.0 Universal, keine Namensnennung nötig)
- Dateien in `game/assets/fab_ts/`: ws_buehne (Two post vehicle lift), ws_rolltor (Roller shutter door module), ws_werkbank (Workbench with engineer's vice), ws_wagen (Rolling tool chest), ws_trolley (Two shelf tool trolley), ws_kompressor (Belt drive air compressor), ws_reifen (Tyre changer), ws_wuchten (Wheel balancer), ws_oelfass (Waste oil drum), ws_oelwagen (Wheeled waste oil drainer), ws_regal (Parts shelving bay, stocked), ws_licht (Twin tube ceiling light bar)
- Verwendung: Tankstelle v9, Werkstattbox (Bauform 2) und Lager

## Two-Post Car Lift — tevy (CC0 1.0)

- Quelle: https://tevy.dev/models/two-post-lift (Two-Post Car Lift, CC0 1.0 Universal, keine Namensnennung nötig)
- Datei in `game/assets/fab_ts/`: ws_hebebuehne.glb (Texturen eingebettet; ws_hebebuehne_*.png entpackt der Godot-Import)
- Verwendung: Tankstelle v11, Werkstattbox (Bauform 2) – Zwei-Säulen-Hebebühne gerade vor dem Rolltor (ersetzt ws_buehne)


## Tankstelle v14 (12.12.2026): Kolben-Türen und -Rolltor aus _dot_werkstatt_20261212 (R18/R19)

| Datei (game/assets/fab_ts/) | Herkunft | Lizenz |
|---|---|---|
| kolben_fab_tuerrahmen_r18.glb, kolben_fab_tuerblatt_r18.glb (+ extrahierte Texturen *_DoorFrame-01_*, *_Door-01_*) | Door Pack Free (Fab, Gratis-Angebot), Modelle Door-01 / DoorFrame-01; Quelle lokal I:\LordSurvival\_quellen\texturen\fab_gratis\Door_Pack_Free; Patina-Textur aus _dot_werkstatt_20261212\Einrichtung_R18_Quellen\tuer_patina.py (Kolben & Co. R18) | Fab Standard License (kostenlose Fab-Inhalte, Nutzung in Spielen erlaubt, keine Weitergabe der Rohdateien). Lizenztext/Listing-Link lag in _dot_werkstatt_20261212 NICHT bei – vor Release nachtragen. |
| kolben_r19_tueranschlag.glb (+ *_Tuerfalz_gealtertes_Metall_wear.png) | Eigenbau Kolben & Co. R19 (Blender, Kolben_Tueranschlaege_R19.py) | Projekt-eigenes Asset |
| kolben_r18_rolltor.glb (+ *_wear.png) | Kolben & Co. R18 (Kolben_Einrichtung_R18.py): eigene Materialien/Rahmen auf Basis von Einrichtung_R18_Quellen\rolltor.glb (Knoten "shutter/blue", "shutter/charcoal" – vermutlich 3DAssets.dev "Car Repair Garage and MOT Workshop", CC0, wie ws_rolltor) | CC0-Basis (Herkunft von rolltor.glb vor Release bestätigen) + Projekt-Bearbeitung |

Übernahme: tools/v14/kolben_uebernahme.py (nur ASCII-Namen für Material/Bild/Knoten, Texturen im GLB eingebettet, keine externen URIs).


## v15 (12.12.2026) – Lüftungsblöcke aus _neue_bloecke

- `game/assets/fab_ts/ls_block_lueftung_gerade.glb`, `ls_block_lueftung_bogen.glb`, `ls_block_lueftung_ende.glb`: übernommen aus `I:\LordSurvival\_neue_bloecke\welle1_industrie_strasse` (projekteigene Blöcke, Welle 1). Im Quellordner liegt kein Lizenznachweis; NB_W1_IMPORT.txt enthält nur das Importprotokoll. Herkunft der Texturen bitte noch bestätigen.



## v16 (12.12.2026) – weitere neue Blöcke und Werbemotive

- `game/assets/fab_ts/ls_block_{ablaufrinne_ecke,ablaufrinne_gerade,ablaufrinne_t,kaefigleiter_ausstieg,kanaldeckel_rahmen,kragarm_konsole,leitplanke_bogen,leitplanke_ende,rohr_bogen,rohr_flansch,rohr_kappe,rohr_t_stueck,schranke_sockel,stacheldrahtrolle}.glb`: aus `I:\LordSurvival\_neue_bloecke\welle1_industrie_strasse\glb` (projekteigene Blöcke Welle 1; im Quellordner kein Lizenznachweis, nur NB_W1_IMPORT.txt).
- `game/assets/fab_ts/bb_block_kaefigleiter.glb`: aus `I:\LordSurvival\_realistische_props\game\assets\billboards\gestelle_bloecke\bloecke` (projekteigen, Lizenz dort nicht dokumentiert).
- `game/assets/fab_ts/bb_26_landtank_24h.glb`, `bb_27_zapfhaus_rasthof.glb`, `bb_01_kolben_co.glb`: Werbemotive aus `I:\LordSurvival\_billboards\export\werbung` (projekteigene Motive).
- Herkunft/Lizenz der Texturen bitte bestätigen.



## v17 (12.12.2026) – WC-Fliesen

- `game/assets/materials/blocks/fliese_wand/` (aus Tiles_06, entsättigt/aufgehellt) und `fliese_boden/` (Tiles_09): aus `I:\LordSurvival\_quellen\texturen\fab_gratis\Materials_CeramicTiles` (Fab, gratis; Fab Standard License – Nutzung im Spiel erlaubt, keine Weitergabe der Rohdateien). Auf 1024 px verkleinert, ORM = AO/Rauheit/0.

