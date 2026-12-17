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
| `game/assets/waffen/makarov_pm/makarov_pm.glb` und daraus gerendert `game/assets/ui/items/makarov_pm.png` | Makarov-Modell (Spiel, Ego, Inventarsymbol) | **ROT** – aus Lords Makarov_Kit (7DtD-Mod zz_UL_LordWaffen, Izayo-Prefab makarovpm.unity3d; laut glb-Vermerk „quelle“); das Inventarsymbol ist ein Render dieses Modells | Rechte bei den Mod-Autoren; nur für Lords privates Projekt, vor jeder Weitergabe Modell und Symbol ersetzen | – | 11.12.2026 |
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
| `game/assets/baeume/birke/*` (birke_01–08, birke_jung_01–03 .glb, Rinde/Laub-Texturen, impostor_*) | Scan-Birken für Wald und Unterholz (Stufe 5 Endgrafik), umgewandelt mit `tools/baeume/birken_umwandeln.py`, Fernstufe selbst gebacken (`BaumImpostorBacken`, `tools/baeume/impostor_atlas.py`) | „FC_BirchTreeSample“ über Fab, Lords Fab-Konto (`_quellen\texturen\fab_gratis\FC_BirchTreeSample`) | Fab Standard License: Nutzung im Spiel erlaubt, auch außerhalb von Unreal; Rohdateien nicht einzeln weitergeben (🟡 nur privat) | nein | 12.12.2026 |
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

## Fahrzeuge (game/assets/fahrzeuge/, 15.12.)

| Teil (glb) | Werk | Urheber | Lizenz | Quelle |
|---|---|---|---|---|
| quad/quad.glb | Quad Bike 3d | Tech developers (Deepu.Dra) | CC BY 4.0 – Namensnennung: „This work is based on "Quad Bike 3d" by Tech developers licensed under CC-BY-4.0“ | https://sketchfab.com/3d-models/quad-bike-3d-aa9d465112c8419a832f204e0d97fa52 |
| gelaendewagen/gelaendewagen.glb | Lada Niva (Marke im Spiel entfernt: Emblem, Kennzeichen, Reifen- und Mattenschrift) | Greg McKechnie | CC BY 4.0 – Namensnennung: „This work is based on "Lada Niva" by Greg McKechnie licensed under CC-BY-4.0“ | https://sketchfab.com/3d-models/lada-niva-26ebf5872bce4ff4ad2baee41882d6b2 |
| fahrrad/fahrrad.glb (+ Texturen) | Vintage Roadster Bicycle (Teile getrennt, Ständer klappbar, keine Schrift im Modell) | EmberAssets | Fab-Standardlizenz (gratis über Lords Fab-Bibliothek 15.12., im Spiel erlaubt, Rohdateien nicht weitergeben) | https://www.fab.com/listings/32693945-5bcf-4336-8248-97d75537560f |
| motorrad/motorrad.glb (+ Texturen, „Dirty“-Satz) | Post Apocalyptic Motorcycle – Rigged Off Road Enduro Bike (Logos entfernt: Tank-Schädel, Reifenschrift, tools/fahrzeuge/logo_weg.py) | Fab-Gratisinhalt aus Lords Fab-Bibliothek (06.12., Liste fab_neu_9-12.md) | Fab-Standardlizenz (gratis, im Spiel erlaubt, Rohdateien nicht weitergeben) | Fab, Rohdaten I:\LordSurvival\_quellen\texturen\fab_gratis\Post_Apocalyptic_Motorcycle |

Tank-Aufkleber (motorrad/aufkleber/tank_rabe.jpg, tank_rabenmark.jpg, Generator tools/fahrzeuge/tank_aufkleber.py) und alle Bauskripte tools/fahrzeuge/ sind eigenes Werk. Die Fab-Standardlizenz gilt laut Fab-Nutzungsbedingungen für jeden Fab-Inhalt (auch gratis); sie liegt mit dem Bibliothekseintrag in Lords Epic-Konto vor.

Blender-Werkzeuge `tools/blender/` (nur Export-Pipeline, nicht im Spiel): Verfahren (Strahlentest für verdeckte Flächen, Höhenschnitt-Vergleich) angelehnt an arthur-pedro/blender-object-bundle (MIT), Code neu geschrieben, nichts kopiert. Grün, keine Nennungspflicht.
Eigensynthese Sound-Designer 15.12. (numpy, `tools/sound/fahrzeuge_waffen_synth.py`; keine fremden Aufnahmen, frei im Projekt): `assets/sounds/fahrzeuge/*` (Motorrad, Fahrrad, Reifen, Ständer) und `assets/sounds/waffen/huelse_*`.

**ROT (nur privat, vor Weitergabe ersetzen):** Die Handlagen am Lenker (VehicleDef.Hand7L/Hand7R für Fahrrad, Motorrad und Quad) sind Zahlenwerte aus 7 Days to Die (Data/Config/vehicles.xml, IKHand*Rotation, sowie die Lenker-Transforms der Fahrzeug-Prefabs aus vehicles.bundle, The Fun Pimps). Lord hat sie am 15.12. um 19:15 freigegeben. Übernommen wurden nur Zahlen, keine Modelle und keine Dateien; die Kopie liegt in I:\LordSurvival\_projektablage\7dtd_waffen\fahrzeuge\.

**Fahrerkörper (17.12., 0.43.1):** `game/assets/spieler/spieler_v21.glb` = Spielerfigur v2.1 (MakeHuman/MPFB-Grundkörper und -Kleidung CC0, Quaternius Universal Animation Library CC0, eigene Nachbearbeitung lordsurvival/assets/spieler/v2_1/) – frei. **ROT (nur privat):** Fußlage am Pedal (Fußgelenk 10 cm über, 5–8 cm hinter, 6 cm außen am Pedal) sind Zahlenwerte aus 7 Days to Die (vehicles.xml, vehicleBicycle IKFootL/RPosition); keine Modelle/Animationen übernommen.

**Nachprüfung 17.12. abends:** `game/assets/fahrzeuge/motorrad/fussrasten.glb` = eigene Fußrasten (tools/fahrzeuge/fussrasten_bau.py, Blender-Skript, ohne Fremdquelle) – frei. Fahrrad-Basisfarbe: Markenschrift und Wappenschilder des Fab-Modells entfernt (tools/fahrzeuge/fahrrad_schrift_weg.py, in fahrrad_fab_bau.py). **ROT (nur privat):** Lenkwinkel 28° und Lenktempo 130 °/s (Fahrrad), Lenktempo 130 °/s (Motorrad) und Ausstiegsreihenfolge links/rechts/hinten/vorn/oben aus 7 Days vehicles.xml (nur Zahlen).

