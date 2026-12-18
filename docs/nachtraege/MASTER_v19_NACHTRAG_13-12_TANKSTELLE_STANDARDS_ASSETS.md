# Master v19 – Nachtrag 13.12. (Lord): Tankstelle – Bau- und Qualitätsregeln, Lore-Marken, Asset-Stand und offene Lücken (S23)

Stand 13.12.2026. Gilt als Teil von `docs/LordSurvival_Master_v19.txt` (dort am Ende als „S23“ eingetragen). Hinweis zur Nummerierung: „S21“ (POI-Prefab-Format, Katalog und POI-Editor) und „S22“ (Endgrafik-Stand, Boden-Ausbau v6c & Grafik-QS) sind bereits vergeben; dieser Tankstellen-Nachtrag wird daher als „S23“ geführt. Die `.docx`-Fassung (`docs/LordSurvival_Master_v19.docx`, Stand 13.12.2026 10:05) wurde nicht geändert und enthält S20–S22, aber nicht diesen Nachtrag S23.

## S23 Tankstelle und Gewerbe-POIs: Bau- und Qualitätsregeln, Lore-Marken, Asset-Stand und offene Lücken (Lord 13.12.2026)
Lord 13.12.2026: „Halte auch gerne das alles im master Dokumente fest! Und ergänze immer wieder alleine neues“. Gilt für die Tankstelle und die Gewerbe-POIs im Worktree `I:\LordSurvival\_tankstelle`, Branch `claude/tankstelle-lord` (Stand v17, uncommittet). Ergänzt S11, S14, S17, S19 und BAUANLEITUNG §12.

**a) Vollblock-Bauweise (`Bau.Voll`, 1×1×1 m).**
- Die Tankstellen-Varianten werden komplett aus vollen 1×1×1-m-Blöcken gebaut, ohne dünne ¼-m-Wand-Flicken (`WandSchluss`, `BodenAbschluss`, `Innenhaut`); diese Flicken wurden in v13 entfernt.
- Möbel, Öffnungen und Schwellen stehen sauber ausgerichtet und im Blockraster (S11, S19 f). Kein Ziegel in Türschwellen, keine blockierten oder verdeckten Öffnungen (S14, BAUANLEITUNG §12).

**b) Strikte Anti-Low-Poly- und PBR-Regel.**
- Keine Low-Poly-Modelle, keine Klotz-/Kasten-Platzhalter, keine grellen Spielzeugfarben; ausschließlich hochdetaillierte, realistisch texturierte PBR-3D-Modelle.
- Stand v16/v17: 34 Typen einfacher Kasten-Requisiten entfernt bzw. ersetzt (u. a. Eistruhe, Pylonen, Kasten-Fässer/-Kisten/-Reifen, Gaskäfig, Dachlüfter). Eckige Fässer (`fab:ws_oelfass`, `dm:fass_stahl_alt`) werden durch das runde `dm:fass_rotweiss` ersetzt, die schlichten weißen Kühlschränke (`m:kuehlschrank_alt`) im Shop durch volle Getränkeregale (`fab:regal_drinks`).
- Noch offen: Einzelne Test-Pflichtteile sind weiterhin Kasten-Teile (siehe i).

**c) Architektonische Logik und Glaubwürdigkeit.**
- Keine sinnfreien Deko-Elemente. Die Industrierohrleitung und der Lüftungskanal an der Tankstellen-Seitenwand sowie die frei auf dem Asphalt stehenden Stacheldrahtrollen waren sinnlos und wurden in v17 entfernt.
- Das WC hat genau 1 Tür (vom Laden); das Lager hat eine eigene Außentür.
- Das Werkstatt-Rolltor (3×3) liegt exakt in gerader Achse vor der 4,02-m-Zweisäulen-Hebebühne (`ws_hebebuehne.glb`).
- Lords Bauanweisungen werden genau umgesetzt, keine eigenmächtigen Umwege.

**d) Strikte visuelle QS vor Übergabe und Asset-Pfade.**
- Jedes Renderbild wird vor dem Versand auf sichtbare Mängel geprüft: offene Wände, schwebende Objekte, falsche oder nicht passende Texturen, Low-Poly-Reste.
- Fehlende Assets werden offen benannt („nicht gefunden“), statt stillschweigend ersetzt oder als verwendet behauptet zu werden.
- Asset-Pfade ≤ 150 Zeichen (Test „Assets: Pfade ≤ 150“), reine ASCII-Dateinamen ohne Umlaute und Leerzeichen.

**e) Lore-Marken und Varianten der Tankstelle (v11–v17).**
- Kiosk (Flachdach) = **ZAPFHAUS**; Dorftankstelle (Satteldach) = **LANDTANK 24H** (Preise wie auf dem Plakat bb_26: Diesel 1,64 €, Super E10 1,71 €, Propan 0,89 €); Kiosk mit Werkstattbox = **BENZINHOF** (`TankstelleAusbau.cs`, `Names`).
- Einordnung nach S19: freie Dorftankstellen wie Landtank 24h sind wiederholbar (mehrere Varianten), Zapfhaus Rasthof B47 ist ein einmaliges Wahrzeichen.

**f) Neue Materialien und verbaute Assets (Stand v17).**
- **Echte WC-Fliesen (neu in v17):** `BMat.FlieseWand` (`game/assets/materials/blocks/fliese_wand/`, cremeweiße quadratische Wandfliesen bis 2 m Höhe) und `BMat.FlieseBoden` (`game/assets/materials/blocks/fliese_boden/`, dunkle Sechseck-Bodenfliesen), aus `_quellen\texturen\fab_gratis\Materials_CeramicTiles` (Fab Standard License, in `docs/LIZENZEN.md` Abschnitt „v17 (12.12.2026) – WC-Fliesen“ eingetragen).
- **Fassade und Räume:** außen Klinkersockel und Wellblechband; Werkstatt mit Klinkersockel, Betonplatten, Hebebühne, Werkbänken/Regalen und Werkzeugwagen; Lager mit Regalen, Kiste und rundem Fass; Shop mit vollen Snack-/Getränkeregalen und Kasse (1 `FRESH EVERY DAY`-Plakat).
- **Türen/Tore (bisher verbaut):** Kolben-R18-Türen und Kolben-R18-Rolltor aus `_dot_werkstatt_20261212` in `game/assets/fab_ts/` (`kolben_fab_tuerblatt_r18`, `kolben_fab_tuerrahmen_r18`, `kolben_r18_rolltor`, `kolben_r19_tueranschlag`).
- **Übernommene Welle-1-Blöcke und Werbetafeln:** 18 GLBs aus `_neue_bloecke\welle1_industrie_strasse` plus 3 Lore-Werbetafeln (`bb_26_landtank_24h`, `bb_27_zapfhaus_rasthof`, `bb_01_kolben_co`) in `game/assets/fab_ts/`. `docs/LIZENZEN.md` vermerkt für die Welle-1-Blöcke: im Quellordner kein Lizenznachweis, Herkunft der Texturen noch zu bestätigen.
- **Teststand v17 (uncommittet in `_tankstelle`):** `dotnet build -c Debug` 0 Fehler; `PoiGewerbeTest` 22/22, `PoiTankstelleTest` 22/22, `Assets: Pfade ≤ 150` 21/21 (max. 133 Zeichen), `GeneratorMats` 21/21.

**g) Neue Türen, Tore, Fenster und Zäune: wo sie wirklich liegen (Korrektur, Stand 13.12.2026 10:12).**
- Die früheren Prüfungen haben nur `_neue_bloecke\welle2_tore_fenster` (damals leer) und die Quelltexturen angesehen und deshalb fälschlich gemeldet, es gebe keine neuen Tür-/Tor-/Fenster-/Zaun-Blöcke.
- **Am 13.12.2026 gegen 10:04–10:05 sind die neuen Block-Wellen auf PC Neophyte angekommen.** Geprüft 13.12.2026 10:12, `I:\LordSurvival\_neue_bloecke\` enthält:
  - `welle1_industrie_strasse` (18 GLBs), `welle2_tore_fenster` (12 GLBs: u. a. `ls_block_rolltor_3x3`, `ls_block_rolltor_5x4`, `ls_block_scherengitter`, `ls_block_kellertuer_doppel`, `ls_block_fenster_vernagelt`, `ls_block_fensterladen_holz`, `ls_block_tresortuer`, `ls_block_zellentuer`, `ls_block_zugbruecke_rahmen`)
  - `welle3_animierte_fenster` (10 GLBs: Drehkipp-, Doppel-, Schiebe-, Keller- und Dachfenster, Außenjalousie, Rollläden 1×1/2×1, Sicherheits-Rollladen 2×2, Rollladen-Tür 1×2)
  - `welle4_animierte_tueren` (16 GLBs: u. a. Holz-Haustür, Laden-Doppeltür, Industrie-Stahltür, Sektional-Garagentor, Werkstatt-Schiebetor 3×3, Hof-Doppeltor 3×2, Scheunentor, Schranke, Zauntore Holz/Metall/Maschendraht)
  - `welle_5` (12 GLBs, seit 12.12.: Innen-, Balkon-, Keller- und Bunker-Sicherheitstür, Garagen-Schwingtor, Klappen, Markise, Klappladen, Mülltonnenbox)
  - `welle6_rabenmark_spezial` (12), `welle7_jva_schule_radio` (12), `welle8_base_verteidigung_poi` (12, u. a. `ls_block_tankstelle_zapfsaeule_1x2`, `ls_block_werkstatt_hebebuehne_3x2`, `ls_block_klima_aussengeraet_1x1`), `welle9_stadt_strasse_laden` (12, u. a. Laden-Schaufenster, Supermarkt-Kühlregal)
  - `welle10_lore_kirche_gericht_kino` (12), `welle11_verteidigung_fallen` (12), `welle12_lore_brauerei_saegewerk_flugplatz_kfz` (12)
  - `zaeune` (14 GLBs, seit 12.12.; je gerade/Ecke/Ende: Holzzaun 1 m, Metallzaun 1 m, Maschendrahtzaun 1 m, Hof-Metallzaun 2 m, Industrie-Stacheldrahtzaun 2 m), `lueckenfueller` (12: Zaun-Ecken/-Enden, Übergänge, Geländer), `bunker_tueren` (4: Bunkertüren/-tore), `schienen_und_bue` (26)
  - dazu `_backup_welle1_vor_col_upgrade` (18) sowie `LORDSURVIVAL_BLOCK_MASTERKATALOG.md/.json` und `SET_LUECKEN_ANALYSE.md/.json`. Ein Ordner `welle13` liegt dort nicht.
- **Für die Tankstelle/Werkstatt laut Katalog passend:** Rolltor 3×3, Werkstatt-Schiebetor 3×3, Sektional- und Schwingtor 3×2, Industrie-Stahltür 1×2, Sicherheits-Rollladen 2×2, Hof-Metallzaun 2 m mit Hof-Doppeltor 3×2, Tankstellen-Zapfsäule 1×2, Werkstatt-Hebebühne 3×2.
- **Regel:** Vor der Aussage „Asset nicht gefunden“ sind `I:\LordSurvival\_neue_bloecke\` (alle Unterordner, nicht nur `welle2_tore_fenster`), der Block-Master-Katalog (`I:\LordSurvival\_neue_bloecke\LORDSURVIVAL_BLOCK_MASTERKATALOG.md`) und die Box-Ordner `/workspace/neue_bloecke_*` zu durchsuchen. Die neuen Tür-, Tor-, Fenster- und Zaunblöcke sind noch nicht in der Tankstelle verbaut; sie brauchen passende Typen in `PoiBlocks.cs` bzw. die Einbindung der animierten GLBs (Taste E, Clips `open`/`close`).

**h) Weitere vorhandene, noch nicht verbaute Assets.**
- In `_quellen\texturen\`: Ladeneingangstür `fab_gratis\AmericanDiner\...\SM_EntranceDoor_a/b`, Notausgang `fab_gratis\GymEAP\...\SM_Exit_Door`, `ModularSubwayTunnels`/`HorrorSchool`-Türen, Poly Haven CC0 `rollershutter_window_01–03` und `rollershutter_door`. Das Low-Poly `SM_Env_Fence.glb` bleibt wegen der Anti-Low-Poly-Regel ungenutzt; für Zäune gelten die neuen Blöcke aus `_neue_bloecke\zaeune`.
- In `_realistische_props`: `werkbank_rostig`, `schaltschrank_verwittert`, `exterior_aircon_unit`, `tool_cart`, `portable_generator`, `power_box_01`, `utility_box`, `fire_hydrant`, `concrete_road_barrier`, `rostfass`, `metal_jerrycan_green` (noch nicht in der Tankstelle verbaut).

**i) Noch offen (Stand 13.12.2026).**
- Neue Tür-, Tor-, Fenster- und Zaunblöcke aus g) in die Tankstelle einbauen und sichtbar machen.
- Glattere Innenputz-Textur für die Shop-Wände; der Werkstattboden ist noch zu glatt.
- Entscheidung, ob die von `PoiGewerbeTest`/`PoiTankstelleTest` erwarteten Kasten-Teile (Preisstele, Poller, Vordachblende, Zapfsäule, Kasse, Schild, „Regal umgekippt“) durch echte 3D-Modelle ersetzt und die Tests entsprechend angepasst werden.
- Lizenzbestätigung für die Welle-1-Blöcke in `docs/LIZENZEN.md`.

**j) Pflege des Masters.**
- Neue Projektentscheidungen, Bauregeln, Asset-Standards, Meilensteine und offene Asset-Lücken werden ohne erneute Aufforderung als Nachtrag im Master (`docs/LordSurvival_Master_v19.txt` und `docs/nachtraege/`) festgehalten; bisheriger Inhalt bleibt unverändert erhalten.
