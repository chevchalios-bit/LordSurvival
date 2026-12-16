# Nachschlage-Kapitel `K3_glb_bloecke.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 609-962 -->
### 3.4 Custom-GLB-Blöcke (📸 Block-Master-Katalog 13.12.2026)

#### 3.4.1 Status & Einsatzregel (zeitlos + Stand)
- 📸 **256 GLB-Baublöcke** (inkl. 35 Billboard-Gestellblöcke `bb_block_*`), davon **93 animiert** (ᴱ, `AnimationPlayer` mit `open`/`close`, Taste **E**, Ruhepose geschlossen). Exakte Mesh-Collider `-col` → `ConcavePolygonShape3D`. Neue Wellen kommen laufend dazu (W14–W24 geplant laut Set-Lücken-Analyse).
- 📸 **Stand 13.12.2026: KEINER ist im Spielkatalog angemeldet**, und `ls-poi v1` hat **kein Feld** für GLB-Blöcke. Solange das so ist:
  1. Öffnung/Fläche im Prefab **mit Katalogformen** bauen, Türblätter über `tueren`.
  2. Gewünschten GLB-Block in die **GLB-Einbauliste** des Bau-Berichts: `id`, Zielzelle(n) x/y/z, Front (+Z nach außen), Begründung.
  3. Optional `tags`-Eintrag `glb:<id>` (≤ 40 Zeichen).
- **Sobald GLBs angemeldet sind** (neues Prefab-Feld oder Formschlüssel im Live-Katalog): direkt verwenden und die Katalog-Ersatzlösung ablösen. **[OFFEN: Lord/POI-Designer]**
- Wandblöcke sitzen **in der Wandöffnung, Front nach außen (+Z)**; Raster im Dateinamen (`2x2`, `3x2` …) = B × H in Blöcken; echte Bounding-Box kann leicht abweichen (Anhang B „Anschluss-Hinweis“).
- Vor „nicht gefunden“: `I:\LordSurvival\_neue_bloecke\` (alle Unterordner), Master-Katalog und `/workspace/neue_bloecke_*` durchsuchen (S23 g). 📸 Am 13.12. lagen auf dem PC nachweislich `welle_5\glb\` (12) und `zaeune\glb\` (14); übrige Wellen auf der Box/Transfer-ZIP **[OFFEN: Übertragung prüfen]**.
- Qualitätsstufe beachten (Audit 13.12.): für Nahansichten Blöcke der Stufe 2/3 bevorzugen (`/workspace/QUALITAETS_AUDIT_BLOECKE.md`).
- **Zeitlose Einbau-Rollen** (`einbau_rolle`): Fundament · Fassade · Fenster · Eingang/Tor · Dach/Aufbau · Technik/Rohre · Innenraum · Außenbereich · Einfriedung/Zaun · Verteidigung/Sperre · Boden/Entwässerung · Straßenausstattung · Werbung/Fassaden-Emblem · Allgemein. Neue Blöcke über ihre Rolle einordnen.

#### 3.4.2 📸 GLB-Blöcke nach Einbau-Rolle (13.12.2026, alle 256, automatisch erzeugt)
Spalten: ID · Name · Raster · reale Maße B×H×T · ᴱ · Paket · Lore-Schlüssel (Auszug). Anschluss-Hinweise und PC-Zielpfade: Anhang B.

📸 256 GLB-Baublöcke, davon 93 animiert (Stand 13.12.2026 09:52).

#### Fundament (2)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `bb_block_beton_anker` | Betonsockel 1 m mit Stahl-Ankerplatte, 4 Ankerbolzen mit Muttern | 1×1 · 0.98×0.995×0.98 m |  | billboards_w1 | billboard |
| `bb_block_beton_warnstreifen` | Baustellen-Betonsockel 1 m mit verwitterten rot-weissen Warnstreifen und Stahl-Fussplatte | 1×1 · 0.968×0.981×0.968 m |  | billboards_w1 | billboard |

#### Fassade (21)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_markise_laden` | Gestreifte Laden-Markise mit Gelenkarmen | – · 1.0×0.51×0.942 m |  | welle_2 | laden, gastro |
| `ls_block_briefkasten_anlage_1x1` | Briefkastenanlage 1×1 | 1×1 · 0.9×0.98×0.39 m | ᴱ | welle_5 | wohnhaus, post |
| `ls_block_markise_laden_3x1` | Laden-Gelenkarmmarkise 3×1 | 3×1 · 3.0×0.43×0.3 m | ᴱ | welle_5 | laden, gastro |
| `ls_block_geldautomat_wand_1x2` | Wand-Geldautomat 1×2 | 1×2 · 1.0×2.0×0.65 m |  | welle_6 | sparkasse, laden, tankstelle |
| `ls_block_notleiter_rueckenschutz_1x2` | Notleiter mit Rückenschutz 1×2 | 1×2 · 0.741×2.0×0.943 m |  | welle_6 | industrie, wohnhaus, schule, feuerwehr |
| `ls_block_baustellen_geruest_2x2` | Baustellen-Gerüst 2×2 | 2×2 · 2.08×2.003×0.84 m |  | welle_9 | baustelle, wohnhaus |
| `ls_block_baustellen_schuttrutsche_1x2` | Baustellen-Schuttrutsche 1×2 | 1×2 · 0.824×1.992×0.824 m |  | welle_9 | baustelle |
| `ls_block_kino_schaukasten_wand_2x2` | Kino-Plakat-Schaukasten 2×2 | 2×2 · 2.0×2.0×0.26 m | ᴱ | welle_10 | kino |
| `ls_block_kirche_altar_3x2` | Kirche altar 3×2 | 3×2 · 2.8×2.095×1.1 m |  | welle_13 | kirche |
| `ls_block_kirche_beichtstuhl_2x2` | Kirche beichtstuhl 2×2 | 2×2 · 2.06×2.08×0.955 m | ᴱ | welle_13 | kirche |
| `ls_block_kirche_buntglas_chor_3x3` | Kirche buntglas chor 3×3 | 3×3 · 3.0×3.0×0.58 m |  | welle_13 | kirche |
| `ls_block_kirche_buntglas_lanzette_1x3` | Kirche buntglas lanzette 1×3 | 1×3 · 1.0×3.0×0.58 m |  | welle_13 | kirche |
| `ls_block_kirche_buntglas_rosette_3x3` | Kirche buntglas rosette 3×3 | 3×3 · 3.0×3.0×0.55 m |  | welle_13 | kirche |
| `ls_block_kirche_buntglas_spitzbogen_2x3` | Kirche buntglas spitzbogen 2×3 | 2×3 · 2.0×3.067×0.58 m |  | welle_13 | kirche |
| `ls_block_kirche_eckquader_pfeiler_1x3` | Kirche eckquader pfeiler 1×3 | 1×3 · 0.94×3.0×0.94 m |  | welle_13 | kirche |
| `ls_block_kirche_kanzel_2x3` | Kirche kanzel 2×3 | 2×3 · 1.95×3.0×1.24 m |  | welle_13 | kirche |
| `ls_block_kirche_kirchenbank_2x1` | Kirche kirchenbank 2×1 | 2×1 · 2.024×1.08×0.74 m |  | welle_13 | kirche |
| `ls_block_kirche_ornament_fries_2x1` | Kirche ornament fries 2×1 | 2×1 · 2.01×1.0×0.41 m |  | welle_13 | kirche |
| `ls_block_kirche_radleuchter_2x2` | Kirche radleuchter 2×2 | 2×2 · 1.84×1.34×1.84 m |  | welle_13 | kirche |
| `ls_block_kirche_strebepfeiler_fiale_1x3` | Kirche strebepfeiler fiale 1×3 | 1×3 · 0.8×3.03×1.05 m |  | welle_13 | kirche |
| `ls_block_kirche_wasserspeier_rabe_1x1` | Kirche wasserspeier rabe 1×1 | 1×1 · 0.7×1.0×1.06 m |  | welle_13 | kirche |

#### Fenster (16)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_fenster_vernagelt` | Vernageltes Fenster | – · 1.0×1.0×0.215 m |  | welle_2 | wohnhaus, laden |
| `ls_block_fensterladen_holz` | Holz-Fensterläden, doppelt | – · 1.0×1.0×0.215 m | ᴱ | welle_2 | wohnhaus, bauernhof, gastro |
| `ls_block_panzerglas_rahmen` | Verschraubter Stahlrahmen mit Panzerglas | – · 1.0×1.0×0.16 m |  | welle_2 | sparkasse, polizei, bunker |
| `ls_block_fenster_doppel_2x1` | Doppelfenster 2×1 | 2×1 · 2.0×1.022×0.37 m | ᴱ | welle_3 | wohnhaus, schule, kreishaus |
| `ls_block_fenster_drehkipp_1x1` | Drehkipp-Fenster 1×1 | 1×1 · 1.0×1.022×0.37 m | ᴱ | welle_3 | wohnhaus, kreishaus, schule |
| `ls_block_fenster_keller_kipp_1x1` | Keller-Kippfenster 1×1 | 1×1 · 1.0×1.0×0.332 m | ᴱ | welle_3 | wohnhaus |
| `ls_block_fenster_schiebe_2x1` | Schiebefenster 2×1 | 2×1 · 2.0×1.022×0.4 m | ᴱ | welle_3 | wohnhaus, laden |
| `ls_block_jalousie_aussen_2x1` | Außenjalousie 2×1 | 2×1 · 2.0×1.022×0.274 m | ᴱ | welle_3 | kreishaus, wohnhaus, klinik |
| `ls_block_rollladen_1x1` | Rollladen 1×1 | 1×1 · 1.0×1.024×0.274 m | ᴱ | welle_3 | wohnhaus, laden |
| `ls_block_rollladen_2x1` | Rollladen 2×1 | 2×1 · 2.0×1.024×0.274 m | ᴱ | welle_3 | wohnhaus, laden |
| `ls_block_rollladen_sicherheit_2x2` | Sicherheits-Rollladen 2×2 | 2×2 · 2.0×2.007×0.33 m | ᴱ | welle_3 | laden, sparkasse, werkstatt |
| `ls_block_klappladen_doppel_2x1` | Doppel-Klappladen 2×1 | 2×1 · 3.884×0.98×0.388 m | ᴱ | welle_5 | wohnhaus, bauernhof |
| `ls_block_jva_wachturm_fenster_2x2` | JVA-Wachturm-Fenster 2×2 | 2×2 · 2.001×2.0×0.73 m |  | welle_7 | jva, depot, kontrollpunkt |
| `ls_block_laden_schaufenster_2x2` | Laden-Schaufenster 2×2 | 2×2 · 2.0×2.0×0.5 m |  | welle_9 | laden, gastro |
| `ls_block_kirche_spitzbogen_fenster_2x3` | Kirchen-Spitzbogenfenster 2×3 | 2×3 · 2.0×3.067×0.58 m |  | welle_10 | kirche |
| `ls_block_flugplatz_tower_fenster_3x2` | Flugplatz tower fenster 3×2 | 3×2 · 3.06×2.0×1.173 m |  | welle_12 | wohnhaus |

#### Eingang/Tor (27)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_schranke_sockel` | Stahl-Schrankensockel rot-weiß mit Gegengewicht | – · 0.935×0.96×0.56 m |  | welle_1 | kontrollpunkt, depot, basis |
| `ls_block_kellertuer_doppel` | Doppelte schräge Außen-Kellertür (Riffelblech) | – · 2.0×0.979×1.0 m | ᴱ | welle_2 | wohnhaus, bunker |
| `ls_block_rolltor_3x3` | Industrie-Rolltor 3×3 m | 3×3 · 3.0×3.0×0.42 m | ᴱ | welle_2 | industrie, werkstatt, feuerwehr |
| `ls_block_rolltor_5x4` | Lagerhallen-/Feuerwehr-Rolltor 5×4 m | 5×4 · 5.0×4.0×0.433 m | ᴱ | welle_2 | industrie, feuerwehr, depot |
| `ls_block_scherengitter` | Metall-Scherengitter für Ladenfronten | – · 1.0×2.0×0.12 m | ᴱ | welle_2 | laden |
| `ls_block_tresortuer` | Bank-/Bunker-Tresortür mit Handrad | – · 1.0×2.0×0.6 m | ᴱ | welle_2 | sparkasse, bunker, basis |
| `ls_block_rollladen_tuer_1x2` | Rollladen-Tür 1×2 | 1×2 · 1.0×2.007×0.266 m | ᴱ | welle_3 | laden, wohnhaus |
| `ls_block_bunker_luke_stahl_1x1` | Bunker-Stahlluke 1×1 | 1×1 · 1.0×0.47×1.0 m | ᴱ | welle_4 | bunker, basis, depot |
| `ls_block_doppeltuer_laden_2x2` | Laden-Doppeltür 2×2 (Glas) | 2×2 · 2.0×2.0×0.198 m | ᴱ | welle_4 | laden, post |
| `ls_block_garagentor_sektional_3x2` | Sektional-Garagentor 3×2 | 3×2 · 3.0×2.004×2.2 m | ᴱ | welle_4 | wohnhaus, werkstatt |
| `ls_block_haustuer_holz_1x2` | Holz-Haustür 1×2 | 1×2 · 1.0×2.0×0.187 m | ᴱ | welle_4 | wohnhaus, bauernhof |
| `ls_block_scheunentor_doppel_3x3` | Scheunen-Doppeltor 3×3 | 3×3 · 3.0×3.0×0.277 m | ᴱ | welle_4 | bauernhof, silo, forst |
| `ls_block_schiebetor_werkstatt_3x3` | Werkstatt-Schiebetor 3×3 | 3×3 · 6.21×2.98×0.32 m | ᴱ | welle_4 | werkstatt, industrie, autohaus |
| `ls_block_stahltuer_industrie_1x2` | Industrie-Stahltür 1×2 | 1×2 · 1.01×2.0×0.189 m | ᴱ | welle_4 | industrie, werkstatt, bunker |
| `ls_block_balkontuer_doppel_2x2` | Balkon-Doppeltür 2×2 | 2×2 · 2.04×2.0×0.2 m | ᴱ | welle_5 | wohnhaus, hotel |
| `ls_block_balkontuer_glas_1x2` | Balkon-Glastür 1×2 | 1×2 · 1.04×2.0×0.2 m | ᴱ | welle_5 | wohnhaus, hotel |
| `ls_block_garagentor_schwingtor_3x2` | Garagen-Schwingtor 3×2 | 3×2 · 3.0×2.008×1.78 m | ᴱ | welle_5 | wohnhaus, werkstatt |
| `ls_block_sicherheitstuer_bunker_1x2` | Bunker-Sicherheitstür 1×2 | 1×2 · 1.0×1.98×0.3 m | ᴱ | welle_5 | bunker, basis |
| `ls_block_feuerwehr_hallentor_3x3` | Feuerwehr-Hallentor 3×3 | 3×3 · 3.0×3.0×0.36 m | ᴱ | welle_6 | feuerwehr, thr |
| `ls_block_schiebetuer_automatik_2x2` | Automatik-Schiebetür 2×2 | 2×2 · 3.8×2.0×0.226 m | ᴱ | welle_6 | laden, klinik, sparkasse, bahnhof |
| `ls_block_jva_sicherheitstuer_1x2` | JVA-Sicherheitstür (Schleusentür) 1×2 | 1×2 · 1.0×2.0×0.24 m | ᴱ | welle_7 | jva, polizei, amtsgericht |
| `ls_block_kirche_portal_doppel_2x3` | Kirchen-Doppelportal 2×3 | 2×3 · 2.0×3.0×0.626 m | ᴱ | welle_10 | kirche |
| `ls_block_bunker_panzerschott_2x2` | Bunker-Panzerschott 2×2 (Schiebetor) | 2×2 · 2.0×2.002×0.599 m | ᴱ | bunker | bunker, depot, basis |
| `ls_block_bunkertor_doppel_3x2` | Doppeltes Bunkertor 3×2 | 3×2 · 3.0×2.0×0.49 m | ᴱ | bunker | bunker, depot, basis |
| `ls_block_bunkertor_doppel_3x3` | Doppeltes Panzer-Bunkertor 3×3 | 3×3 · 3.0×3.0×0.542 m | ᴱ | bunker | bunker, depot, basis |
| `ls_block_bunkertuer_doppel_2x2` | Doppelte Stahl-Bunkertür 2×2 | 2×2 · 2.0×2.0×0.465 m | ᴱ | bunker | bunker, depot, basis |
| `ls_block_flugplatz_hangar_schiebetor_4x3` | Flugplatz hangar schiebetor 4×3 | 4×3 · 4.24×3.0×0.37 m | ᴱ | welle_12 | industrie, wohnhaus |

#### Dach/Aufbau (25)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_kaefigleiter_ausstieg` | Käfigleiter-Ausstieg mit Haltebügeln | – · 0.768×0.81×0.941 m |  | welle_1 | industrie, billboard, wasserwerk |
| `ls_block_laufsteg_durchstieg` | Gitterrost-Laufsteg mit Durchstiegsöffnung & Geländer | – · 1.0×0.992×1.0 m |  | welle_1 | industrie, billboard |
| `ls_block_giebelfeld_holz` | Fachwerk-Giebelfeld (Halbgiebel) | – · 1.0×1.0×0.165 m |  | welle_2 | wohnhaus, bauernhof |
| `ls_block_fenster_dach_1x1` | Dachfenster 1×1 | 1×1 · 1.0×1.02×0.151 m | ᴱ | welle_3 | wohnhaus |
| `ls_block_dach_oberlicht_klappe_2x1` | Dach-Oberlichtklappe 2×1 | 2×1 · 2.1×0.408×1.02 m | ᴱ | welle_6 | industrie, schule |
| `ls_block_sirene_mast_1x2` | Sirenenmast 1×2 | 1×2 · 0.64×1.98×0.64 m |  | welle_6 | feuerwehr, kreishaus, bunker, schule |
| `ls_block_funkmast_antenne_2x2` | Funkmast-Antennenkopf 2×2 | 2×2 · 1.283×2.01×1.266 m |  | welle_7 | radio, rmtv |
| `ls_block_funkmast_segment_1x2` | Funkmast-Segment 1×2 (Fachwerk) | 1×2 · 0.99×2.03×0.99 m |  | welle_7 | radio, rmtv, depot |
| `ls_block_dach_solarpanel_2x1` | Dach-Solarpanel 2×1 | 2×1 · 2.04×0.801×0.96 m |  | welle_8 | wohnhaus, industrie, basis |
| `ls_block_kirche_glockenstuhl_2x2` | Kirchen-Glockenstuhl 2×2 | 2×2 · 2.02×2.0×0.983 m |  | welle_10 | kirche |
| `bb_block_holz_riegel` | Waagerechter Holzriegel 24 x 24 cm mit verzinkten Baendern | 1×1 · 1.0×0.266×0.25 m |  | billboards_w1 | billboard |
| `bb_block_holz_strebe` | Schraege Holzstrebe 45 Grad (y-z-Ebene) mit verzinkten Knotenblechen | 1×1 · 0.216×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_holz_stuetze` | Verwitterter Schwerholz-Pfosten 28 x 28 cm mit verzinkten Stahlbaendern und Anschlusslaschen | 1×1 · 0.29×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_kaefigleiter` | Stahl-Steigleiter mit Rueckenschutzkorb (Ring + 5 Stabstreben), Wandhalter bis zur Zellkante hinten | 1×1 · 0.77×1.0×0.745 m |  | billboards_w1 | billboard, industrie |
| `bb_block_kaefigleiter_ausstieg` | Leiter-Ausstieg ohne Korb mit Steg-Konsole (Kragarme + geteilter Randtraeger) zum Wartungssteg | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard, industrie |
| `bb_block_stahl_fachwerk` | Offener Stahl-Fachwerkblock: 4 Winkelstiele, Gurte, X-Diagonalen auf allen Seiten, Knotenbleche mit Schrauben | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_stahl_itraeger_h` | Waagerechter IPE-Quertraeger 0,36 m mit Knotenblechen nach vorn/hinten | 1×1 · 1.0×0.36×1.0 m |  | billboards_w1 | billboard |
| `bb_block_stahl_itraeger_v` | Senkrechter HEB-Stahltraeger 0,4 m mit Fussplatte und Knotenblechen bis zur Zellkante (vorn/hinten) | 1×1 · 0.4×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_stahl_monopol` | Stahl-Rundmast D 0,8 m mit Flanschringen (12 Schrauben) und 4 Anschlussleisten bis zur Zellkante | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_stahl_monopol_kreuz` | Stahl-Rundmast mit durchlaufendem Doppel-T-Quertraeger und Stirnplatten | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_stahl_strebe` | Diagonal-Stuetzstrebe 45 Grad (Vierkantrohr 0,12 m) in der x-y-Ebene mit Kopfplatten | 1×1 · 1.0×1.0×0.176 m |  | billboards_w1 | billboard |
| `bb_block_stahl_strebe_z` | Diagonal-Stuetzstrebe 45 Grad in der y-z-Ebene (Rueckstuetze/Ausleger) | 1×1 · 0.16×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_steg_konsole` | Steg-Konsole: 2 Kragarme, Rand- und Rueckentraeger, Kopfbaender; traegt den Wartungssteg in der Zelle davor | 1×1 · 1.0×0.966×1.0 m |  | billboards_w1 | billboard |
| `bb_block_wartungssteg` | Stahl-Gitterrost-Wartungssteg 1 m mit Schutzgelaender (Handlauf, Knieleiste, Fussleiste) vorn, Rueckwinkel mit Schrauben | 1×1 · 1.0×0.98×1.0 m |  | billboards_w1 | billboard |
| `bb_block_wartungssteg_lampe` | Wartungssteg mit totem, verrostetem Flutlicht-Strahler (dunkle Scheibe, kein Leuchten) auf die Tafel gerichtet | 1×1 · 1.0×0.98×1.0 m |  | billboards_w1 | billboard |

#### Technik/Rohre (19)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_kragarm_konsole` | Stahl-Wandkragarm mit I-Profil & Strebe | – · 0.24×0.94×0.976 m |  | welle_1 | industrie, billboard |
| `ls_block_lueftung_bogen` | 90°-Lüftungskanal-Bogen | – · 0.83×0.51×0.83 m |  | welle_1 | industrie, klinik, laden, bunker, schule |
| `ls_block_lueftung_ende` | Lüftungskanal-Endstück mit Lamellengitter | – · 0.89×0.53×0.68 m |  | welle_1 | industrie, klinik, laden, bunker, schule |
| `ls_block_lueftung_gerade` | Verzinkter Lüftungskanal mit Abhängung | – · 1.0×0.766×0.8 m |  | welle_1 | industrie, klinik, laden, bunker, schule |
| `ls_block_rohr_bogen` | 90°-Industrierohrbogen, verflanscht | – · 0.725×0.45×0.725 m |  | welle_1 | industrie, wasserwerk, kraftwerk, stadtwerke |
| `ls_block_rohr_flansch` | Rohrstück mit Mittel-Flanschmuffe | – · 1.0×0.5×0.5 m |  | welle_1 | industrie, wasserwerk, kraftwerk, stadtwerke |
| `ls_block_rohr_kappe` | Rohr-Endstück mit Klöpperboden & Entlüftungsventil | – · 0.782×0.632×0.45 m |  | welle_1 | industrie, wasserwerk, kraftwerk, stadtwerke |
| `ls_block_rohr_t_stueck` | Rohr-T-Stück, 3 Flansche | – · 1.0×0.725×0.45 m |  | welle_1 | industrie, wasserwerk, kraftwerk, stadtwerke |
| `ls_block_lueftungsklappe_wand_1x1` | Wand-Lüftungsklappe 1×1 | 1×1 · 1.0×1.0×0.965 m | ᴱ | welle_5 | industrie, bunker |
| `ls_block_wartungsklappe_wand_1x1` | Wand-Wartungsklappe 1×1 | 1×1 · 1.0×1.0×0.957 m | ᴱ | welle_5 | industrie, stadtwerke, wohnhaus |
| `ls_block_foerderband_segment_2x2` | Förderband-Segment 2×2 | 2×2 · 1.68×1.86×2.02 m |  | welle_6 | industrie, steinbruch, bergwerk, forst |
| `ls_block_trafo_schaltanlage_1x2` | Trafo-/Schaltanlage 1×2 | 1×2 · 0.96×1.978×0.875 m |  | welle_6 | industrie, kraftwerk, stadtwerke |
| `ls_block_silo_trichter_2x2` | Silo-Trichter 2×2 | 2×2 · 1.806×2.0×1.806 m |  | welle_7 | silo, bauernhof, industrie |
| `ls_block_wasserwerk_schieber_2x2` | Wasserwerk-Rohrschieber 2×2 | 2×2 · 2.03×1.77×0.702 m | ᴱ | welle_7 | wasserwerk, stadtwerke, industrie |
| `ls_block_klima_aussengeraet_1x1` | Klima-Außengerät 1×1 | 1×1 · 1.032×0.875×0.545 m |  | welle_8 | kreishaus, laden, klinik, wohnhaus |
| `ls_block_lueftungskanal_tstueck_1x1` | Lüftungskanal-T-Stück 1×1 | 1×1 · 1.0×0.766×0.9 m |  | lueckenfueller | industrie, klinik, bunker |
| `ls_block_rohr_industrie_tstueck_1x1` | Industrie-Rohr-T-Stück 1×1 | 1×1 · 1.0×0.81×0.725 m |  | lueckenfueller | industrie, wasserwerk |
| `ls_block_saegewerk_gatter_3x2` | Saegewerk gatter 3×2 | 3×2 · 3.0×2.22×1.19 m |  | welle_12 | forst |
| `ls_block_saegewerk_holzstapel_2x2` | Saegewerk holzstapel 2×2 | 2×2 · 2.16×1.487×1.156 m |  | welle_12 | forst |

#### Innenraum (24)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_zellentuer` | Stahl-Gitter-Zellentür | – · 1.0×2.0×0.209 m | ᴱ | welle_2 | jva, polizei |
| `ls_block_bodenluke_holz_1x1` | Bodenluke Holz 1×1 | 1×1 · 1.0×0.104×1.0 m | ᴱ | welle_4 | wohnhaus, bauernhof, basis |
| `ls_block_innentuer_holz_1x2` | Holz-Innentür 1×2 | 1×2 · 1.0×2.055×0.175 m | ᴱ | welle_5 | wohnhaus, kreishaus, schule, hotel |
| `ls_block_kellertuer_holz_1x2` | Holz-Kellertür 1×2 | 1×2 · 1.0×2.0×0.22 m | ᴱ | welle_5 | wohnhaus |
| `ls_block_polizei_zellentuer_1x2` | Polizei-Zellentür 1×2 | 1×2 · 1.0×2.0×0.21 m | ᴱ | welle_6 | polizei, jva, amtsgericht |
| `ls_block_schalter_panzerglas_2x1` | Panzerglas-Schalter 2×1 | 2×1 · 2.0×1.0×0.82 m |  | welle_6 | sparkasse, post, kreishaus, polizei |
| `ls_block_tresor_schliessfach_1x2` | Tresor-Schließfachschrank 1×2 | 1×2 · 1.0×2.0×0.5 m |  | welle_6 | sparkasse |
| `ls_block_jva_gitterwand_2x2` | JVA-Gitterwand 2×2 | 2×2 · 2.02×2.0×0.26 m |  | welle_7 | jva, polizei |
| `ls_block_schule_spindwand_2x2` | Schul-Spindwand (10 Spinde) 2×2 | 2×2 · 2.0×2.0×0.528 m | ᴱ | welle_7 | schule, sport, depot |
| `ls_block_schule_tafelwand_3x2` | Klapp-Schultafel 3×2 | 3×2 · 1.54×2.0×0.165 m | ᴱ | welle_7 | schule |
| `ls_block_studio_schallwand_2x2` | Studio-Schallwand 2×2 | 2×2 · 2.0×2.0×0.335 m |  | welle_7 | radio, rmtv, kino |
| `ls_block_gitterrost_steg_1x1` | Gitterrost-Steg mit Geländer 1×1 | 1×1 · 1.04×1.121×1.0 m |  | welle_8 | industrie, kraftwerk, basis |
| `ls_block_klinik_trennwand_glas_2x2` | Klinik-Glastrennwand mit Doppeltür 2×2 | 2×2 · 2.0×2.0×0.12 m | ᴱ | welle_8 | klinik, apotheke |
| `ls_block_stahltreppe_industrie_1x1` | Industrie-Stahltreppe 1×1 (steigt 2 m) | 1×1 · 0.912×2.035×1.03 m |  | welle_8 | industrie, basis, kraftwerk |
| `ls_block_werkstatt_hebebuehne_3x2` | Werkstatt-Hebebühne 3×2 | 3×2 · 2.996×2.0×1.83 m | ᴱ | welle_8 | werkstatt, tankstelle, autohaus |
| `ls_block_supermarkt_kuehlregal_2x2` | Supermarkt-Kühlregal 2×2 | 2×2 · 2.0×2.0×0.822 m | ᴱ | welle_9 | laden, tankstelle |
| `ls_block_amt_aktenschrank_wand_2x2` | Amt-Aktenschrankwand 2×2 | 2×2 · 2.0×2.0×0.579 m | ᴱ | welle_10 | kreishaus, amtsgericht, polizei |
| `ls_block_amt_buergerschalter_2x2` | Bürgeramt-Schalter 2×2 | 2×2 · 2.0×2.0×0.76 m | ᴱ | welle_10 | kreishaus, amtsgericht, post |
| `ls_block_druckerei_rollendruck_3x2` | Rollendruckmaschine 3×2 | 3×2 · 2.96×1.7×1.033 m |  | welle_10 | zeitung |
| `ls_block_gericht_richterbank_3x2` | Richterbank 3×2 | 3×2 · 3.04×2.0×1.001 m |  | welle_10 | amtsgericht, kreishaus |
| `ls_block_kino_kassenhaeuschen_2x2` | Kino-Kassenhäuschen 2×2 | 2×2 · 2.039×2.0×1.1 m | ᴱ | welle_10 | kino |
| `ls_block_kino_sitzreihe_2x1` | Kino-Sitzreihe 2×1 | 2×1 · 2.01×1.191×0.658 m |  | welle_10 | kino, schule |
| `ls_block_brauerei_fasslager_2x2` | Brauerei fasslager 2×2 | 2×2 · 2.04×2.0×1.002 m |  | welle_12 | gastro |
| `ls_block_brauerei_sudkessel_2x2` | Brauerei sudkessel 2×2 | 2×2 · 2.06×2.719×2.06 m | ᴱ | welle_12 | gastro |

#### Außenbereich (42)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_muelltonnenbox_doppel_2x1` | Doppel-Mülltonnenbox 2×1 | 2×1 · 2.0×1.003×0.948 m | ᴱ | welle_5 | wohnhaus |
| `ls_block_laderampe_ueberladebruecke_2x1` | Laderampe mit Überladebrücke 2×1 | 2×1 · 2.0×1.003×1.005 m | ᴱ | welle_6 | industrie, laden, silo |
| `ls_block_briefkasten_paketstation_2x2` | Rabenpost-Paketstation 2×2 | 2×2 · 2.12×2.0×0.76 m | ᴱ | welle_8 | post, wohnhaus, laden |
| `ls_block_tankstelle_zapfsaeule_1x2` | Tankstellen-Zapfsäule 1×2 | 1×2 · 1.195×2.0×0.6 m |  | welle_8 | tankstelle, werkstatt |
| `ls_block_ampel_mast_1x3` | Ampelmast 1×3 | 1×3 · 0.54×3.075×0.73 m |  | welle_9 |  |
| `ls_block_baustrom_verteiler_1x2` | Baustrom-Verteiler 1×2 | 1×2 · 0.69×1.66×0.64 m | ᴱ | welle_9 | baustelle, industrie |
| `ls_block_bushaltestelle_rvb_3x2` | RVB-Bushaltestelle mit Wartehäuschen 3×2 | 3×2 · 3.12×2.72×1.662 m |  | welle_9 |  |
| `ls_block_hydrant_oberflur_1x1` | Überflurhydrant 1×1 | 1×1 · 0.992×1.025×0.992 m |  | welle_9 | feuerwehr |
| `ls_block_muellcontainer_gross_2x1` | Großer Müllcontainer 2×1 | 2×1 · 1.422×1.415×1.196 m | ᴱ | welle_9 | wohnhaus, laden, industrie |
| `ls_block_parkschein_automat_1x2` | Parkscheinautomat 1×2 | 1×2 · 0.52×1.634×0.449 m |  | welle_9 |  |
| `ls_block_strassenlaterne_peitsche_1x4` | Peitschen-Straßenlaterne 1×4 | 1×4 · 0.4×3.995×1.6 m |  | welle_9 |  |
| `ls_block_telefonzelle_rabenpost_1x2` | Rabenpost-Telefonzelle 1×2 | 1×2 · 1.04×2.0×1.073 m | ᴱ | welle_9 | post, bahnhof |
| `ls_block_gleis_bahnsteigkante_2x1` | Bahnsteigkante 2×1 | 2×1 · 2.0×0.923×1.0 m |  | lueckenfueller | bahnhof |
| `ls_block_gleis_beton_bogen45_2x2` | Gleisbogen 45° auf Betonschwellen 2×2 | 2×2 · 2.263×0.364×2.005 m |  | lueckenfueller | bahnhof |
| `ls_block_lorenschiene_kreuzung_1x1` | Lorenschienen-Kreuzung 1×1 | 1×1 · 1.0×0.16×1.0 m |  | lueckenfueller | bergwerk, steinbruch, industrie |
| `ls_block_lorenschiene_rampe_1x2` | Lorenschienen-Rampe 1×2 | 1×2 · 1.0×1.16×2.0 m |  | lueckenfueller | bergwerk, steinbruch, industrie |
| `ls_block_bahnuebergang_schranke_2m_1x1` | Bahnübergang-Schranke 2 m | 1×1 · 0.68×2.49×2.3 m | ᴱ | schienen | bahnhof |
| `ls_block_bahnuebergang_schranke_3m_1x1` | Bahnübergang-Schranke 3 m | 1×1 · 0.68×2.49×3.3 m | ᴱ | schienen | bahnhof |
| `ls_block_bahnuebergang_schranke_4m_1x1` | Bahnübergang-Schranke 4 m | 1×1 · 0.68×2.49×4.3 m | ᴱ | schienen | bahnhof |
| `ls_block_gleis_andreaskreuz_1x3` | Andreaskreuz 1×3 | 1×3 · 0.916×3.01×0.44 m |  | schienen | bahnhof |
| `ls_block_gleis_bahnuebergang_2x1` | Bahnübergang Gleis 2×1 | 2×1 · 2.0×0.367×1.0 m |  | schienen | bahnhof |
| `ls_block_gleis_bahnuebergang_mitte_2x1` | Bahnübergang Mittelstück 2×1 | 2×1 · 2.0×0.375×1.0 m |  | schienen | bahnhof |
| `ls_block_gleis_bahnuebergang_rand_2x1` | Bahnübergang Randstück 2×1 | 2×1 · 2.0×0.375×1.0 m |  | schienen | bahnhof |
| `ls_block_gleis_beschaedigt_2x1` | Beschädigtes Gleis 2×1 | 2×1 · 2.0×0.733×1.008 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_beton_gerade_2x1` | Gleis gerade, Betonschwellen 2×1 | 2×1 · 2.0×0.364×1.0 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_formsignal_1x4` | Formsignal 1×4 | 1×4 · 1.67×4.105×0.6 m | ᴱ | schienen | bahnhof |
| `ls_block_gleis_holz_bogen45_2x2` | Gleisbogen 45°, Holzschwellen 2×2 | 2×2 · 2.258×0.364×2.001 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_holz_gerade_2x1` | Gleis gerade, Holzschwellen 2×1 | 2×1 · 2.0×0.364×1.0 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_holz_kurve90_3x3` | Gleiskurve 90°, Holzschwellen 3×3 | 3×3 · 3.001×0.364×3.001 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_holz_lang_2x3` | Gleis gerade lang, Holzschwellen 2×3 | 2×3 · 2.0×0.364×3.0 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_kreuzung_2x2` | Gleiskreuzung 2×2 | 2×2 · 2.002×0.364×2.0 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_prellbock_2x1` | Prellbock 2×1 | 2×1 · 2.02×1.624×1.07 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_rampe_2x2` | Gleisrampe 2×2 | 2×2 · 2.0×1.364×2.0 m |  | schienen | bahnhof, industrie |
| `ls_block_gleis_weiche_links_3x3` | Weiche links 3×3 | 3×3 · 3.118×0.364×3.001 m | ᴱ | schienen | bahnhof |
| `ls_block_gleis_weiche_rechts_3x3` | Weiche rechts 3×3 | 3×3 · 3.116×0.364×3.001 m | ᴱ | schienen | bahnhof |
| `ls_block_gleis_weichenstellhebel_1x1` | Weichenstellhebel 1×1 | 1×1 · 1.228×1.195×0.448 m | ᴱ | schienen | bahnhof |
| `ls_block_lorenschiene_gerade_1x1` | Lorenschiene gerade 1×1 | 1×1 · 1.0×0.16×1.0 m |  | schienen | bergwerk, steinbruch, industrie |
| `ls_block_lorenschiene_kurve90_1x1` | Lorenschiene Kurve 90° 1×1 | 1×1 · 1.037×0.16×1.036 m |  | schienen | bergwerk, steinbruch, industrie |
| `ls_block_lorenschiene_prellbock_1x1` | Lorenschiene Prellbock 1×1 | 1×1 · 1.0×0.55×1.0 m |  | schienen | bergwerk, steinbruch, industrie |
| `ls_block_lorenschiene_weiche_links_2x2` | Lorenschiene Weiche links 2×2 | 2×2 · 2.007×0.512×2.0 m |  | schienen | bergwerk, steinbruch, industrie |
| `ls_block_lorenschiene_weiche_rechts_2x2` | Lorenschiene Weiche rechts 2×2 | 2×2 · 2.007×0.512×2.0 m |  | schienen | bergwerk, steinbruch, industrie |
| `ls_block_strasse_bahnuebergang_rampe_1x1` | Straßenrampe Bahnübergang 1×1 | 1×1 · 1.0×0.364×1.0 m |  | schienen | bahnhof |

#### Einfriedung/Zaun (29)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_hoftor_doppel_3x2` | Hof-Doppeltor 3×2 | 3×2 · 3.12×1.99×0.41 m | ᴱ | welle_4 | bauernhof, wohnhaus, werkstatt |
| `ls_block_zauntor_holz_1x1` | Zauntor Holz 1×1 | 1×1 · 1.004×1.0×0.102 m | ᴱ | welle_4 | wohnhaus, bauernhof |
| `ls_block_zauntor_holz_2x1` | Zauntor Holz 2×1 | 2×1 · 2.004×1.0×0.094 m | ᴱ | welle_4 | wohnhaus, bauernhof |
| `ls_block_zauntor_maschendraht_1x1` | Zauntor Maschendraht 1×1 | 1×1 · 1.008×1.0×0.068 m | ᴱ | welle_4 | wohnhaus, sport, industrie |
| `ls_block_zauntor_maschendraht_2x1` | Zauntor Maschendraht 2×1 | 2×1 · 2.008×1.0×0.068 m | ᴱ | welle_4 | wohnhaus, sport, industrie |
| `ls_block_zauntor_metall_1x1` | Zauntor Metall 1×1 | 1×1 · 1.06×1.0×0.169 m | ᴱ | welle_4 | wohnhaus, schule, kirche |
| `ls_block_zauntor_metall_2x1` | Zauntor Metall 2×1 | 2×1 · 2.06×1.0×0.169 m | ᴱ | welle_4 | wohnhaus, schule, kirche |
| `ls_block_friedhof_mauer_zaun_2x2` | Friedhofsmauer mit Zaunaufsatz 2×2 | 2×2 · 2.0×1.942×0.4 m |  | welle_10 | kirche |
| `ls_block_friedhof_tor_doppel_3x2` | Friedhofs-Doppeltor 3×2 | 3×2 · 3.06×1.99×0.36 m | ᴱ | welle_10 | kirche |
| `ls_block_gelaender_stahl_ecke_1x1` | Stahl-Geländer-Ecke 1×1 | 1×1 · 1.0×0.992×1.0 m |  | lueckenfueller | industrie |
| `ls_block_zaun_industrie_2m_ecke_1x2` | Industrie-Stacheldrahtzaun 2 m Ecke | 1×2 · 0.732×1.987×0.732 m |  | lueckenfueller | industrie, depot, jva |
| `ls_block_zaun_industrie_2m_ende_1x2` | Industrie-Stacheldrahtzaun 2 m Ende | 1×2 · 1.019×1.979×0.316 m |  | lueckenfueller | industrie, depot, jva |
| `ls_block_zaun_metall_hof_2m_ecke_1x2` | Hof-Metallzaun 2 m Ecke | 1×2 · 0.7×1.99×0.809 m |  | lueckenfueller | industrie, schule |
| `ls_block_zaun_metall_hof_2m_ende_1x2` | Hof-Metallzaun 2 m Ende | 1×2 · 1.0×1.99×0.26 m |  | lueckenfueller | industrie, schule |
| `ls_block_zaun_uebergang_1m_2m_1x2` | Zaun-Übergang 1 m auf 2 m | 1×2 · 1.0×1.99×0.26 m |  | lueckenfueller | wohnhaus, industrie |
| `ls_block_zaun_hof_metall_ecke_1x2` | Hof-Metallzaun 2 m Ecke | 1×2 · 0.63×1.99×0.63 m |  | zaeune | industrie, schule, werkstatt |
| `ls_block_zaun_hof_metall_ende_1x2` | Hof-Metallzaun 2 m Ende | 1×2 · 1.0×1.99×0.26 m |  | zaeune | industrie, schule, werkstatt |
| `ls_block_zaun_hof_metall_gerade_1x2` | Hof-Metallzaun 2 m gerade | 1×2 · 1.0×1.99×0.26 m |  | zaeune | industrie, schule, werkstatt |
| `ls_block_zaun_holz_ecke_1x1` | Holzzaun 1 m Ecke | 1×1 · 0.547×1.0×0.547 m |  | zaeune | wohnhaus, bauernhof |
| `ls_block_zaun_holz_ende_1x1` | Holzzaun 1 m Ende | 1×1 · 1.002×1.0×0.094 m |  | zaeune | wohnhaus, bauernhof |
| `ls_block_zaun_holz_gerade_1x1` | Holzzaun 1 m gerade | 1×1 · 1.0×1.0×0.094 m |  | zaeune | wohnhaus, bauernhof |
| `ls_block_zaun_industrie_stacheldraht_ecke_1x2` | Industrie-Stacheldrahtzaun 2 m Ecke | 1×2 · 0.732×1.987×0.732 m |  | zaeune | industrie, depot, jva, kontrollpunkt |
| `ls_block_zaun_industrie_stacheldraht_gerade_1x2` | Industrie-Stacheldrahtzaun 2 m gerade | 1×2 · 1.002×1.979×0.294 m |  | zaeune | industrie, depot, jva, kontrollpunkt |
| `ls_block_zaun_maschendraht_ecke_1x1` | Maschendrahtzaun 1 m Ecke | 1×1 · 0.551×1.0×0.551 m |  | zaeune | wohnhaus, sport, bauernhof |
| `ls_block_zaun_maschendraht_ende_1x1` | Maschendrahtzaun 1 m Ende | 1×1 · 1.005×1.0×0.122 m |  | zaeune | wohnhaus, sport, bauernhof |
| `ls_block_zaun_maschendraht_gerade_1x1` | Maschendrahtzaun 1 m gerade | 1×1 · 1.002×1.0×0.1 m |  | zaeune | wohnhaus, sport, bauernhof |
| `ls_block_zaun_metall_ecke_1x1` | Metallzaun 1 m Ecke | 1×1 · 0.57×1.0×0.57 m |  | zaeune | wohnhaus, schule, kirche |
| `ls_block_zaun_metall_ende_1x1` | Metallzaun 1 m Ende | 1×1 · 1.0×1.0×0.14 m |  | zaeune | wohnhaus, schule, kirche |
| `ls_block_zaun_metall_gerade_1x1` | Metallzaun 1 m gerade | 1×1 · 1.0×1.0×0.14 m |  | zaeune | wohnhaus, schule, kirche |

#### Verteidigung/Sperre (19)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_stacheldrahtrolle` | NATO-Stacheldrahtrolle (Klingendraht) auf Pflöcken | – · 0.953×0.9×0.885 m |  | welle_1 | depot, kontrollpunkt, basis, jva |
| `ls_block_zugbruecke_rahmen` | Stahl-/Holz-Zugbrücke 3×2 | – · 3.0×2.0×0.53 m | ᴱ | welle_2 | basis, bunker |
| `ls_block_schranke_komplett_4x1` | Schranke komplett 4×1 mit Sockel | 4×1 · 3.937×0.96×0.6 m | ᴱ | welle_4 | kontrollpunkt, depot, basis |
| `ls_block_kontrollpunkt_schlagbaum_3x2` | Kontrollpunkt-Schlagbaum 3×2 | 3×2 · 2.95×1.152×0.575 m | ᴱ | welle_7 | kontrollpunkt, depot, jva, basis |
| `ls_block_kontrollpunkt_sperre_2x1` | Kontrollpunkt-Sperre (Beton/Stahl) 2×1 | 2×1 · 1.993×1.012×0.618 m |  | welle_7 | kontrollpunkt, depot, polizei |
| `ls_block_boden_falltuer_stahl_2x2` | Stahl-Bodenfalltür 2×2 | 2×2 · 2.0×0.166×2.0 m | ᴱ | welle_8 | basis, bunker |
| `ls_block_sandsack_barrikade_2x1` | Sandsack-Barrikade 2×1 | 2×1 · 1.992×0.8×0.838 m |  | welle_8 | basis, depot, kontrollpunkt, polizei |
| `ls_block_stacheldraht_spanischer_reiter_2x1` | Spanischer Reiter mit Stacheldraht 2×1 | 2×1 · 2.0×0.993×1.02 m |  | welle_8 | basis, depot, kontrollpunkt |
| `ls_block_zugbruecke_base_3x3` | Basis-Zugbrücke 3×3 | 3×3 · 3.11×3.0×0.68 m | ᴱ | welle_8 | basis, bunker |
| `ls_block_elektrozaun_pfosten_1x2` | Elektrozaun-Pfosten 1×2 | 1×2 · 1.0×2.049×0.401 m |  | welle_11 | basis, depot |
| `ls_block_geschuetzturm_schrot_1x1` | Schrot-Geschützturm 1×1 | 1×1 · 0.8×0.94×1.09 m | ᴱ | welle_11 | basis, depot |
| `ls_block_geschuetzturm_smg_1x1` | SMG-Geschützturm 1×1 | 1×1 · 0.811×0.99×0.915 m | ᴱ | welle_11 | basis, depot |
| `ls_block_klingenfalle_3x1` | Klingenfalle 3×1 (Rotor 2,8 m) | 3×1 · 2.145×0.713×2.464 m | ᴱ | welle_11 | basis |
| `ls_block_pfeilfalle_wand_1x1` | Wand-Pfeilfalle 3×3 1×1 | 1×1 · 1.006×1.039×1.007 m | ᴱ | welle_11 | basis |
| `ls_block_spikes_holz_1x1` | Holz-Tschechenigel-Spikes 1×1 (Stufe 1) | 1×1 · 1.023×0.965×1.073 m |  | welle_11 | basis |
| `ls_block_spikes_metall_1x1` | Winkeleisen-Tschechenigel-Spikes 1×1 (Stufe 2) | 1×1 · 0.974×0.99×1.032 m |  | welle_11 | basis |
| `ls_block_spikes_stahl_1x1` | Panzerstahl-Doppel-T-Tschechenigel-Spikes 1×1 (Stufe 3, Endgame) | 1×1 · 1.047×0.882×1.052 m |  | welle_11 | basis |
| `ls_block_sprengmine_boden_1x1` | Druckplatten-Bodenmine 1×1 | 1×1 · 1.04×0.129×0.96 m |  | welle_11 | basis |
| `ls_block_stacheldrahtzaun_1x1` | Stacheldrahtzaun 1×1 (modular) | 1×1 · 1.016×1.12×0.146 m |  | welle_11 | basis, depot |

#### Boden/Entwässerung (4)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_ablaufrinne_ecke` | Ablaufrinne 90°-Ecke | – · 1.0×1.0×1.0 m |  | welle_1 | industrie, werkstatt, tankstelle, feuerwehr |
| `ls_block_ablaufrinne_gerade` | Beton-Bodenplatte mit Entwässerungsrinne (gerade) | – · 1.0×1.0×1.0 m |  | welle_1 | industrie, werkstatt, tankstelle, feuerwehr |
| `ls_block_ablaufrinne_t` | Ablaufrinne T-Abzweig | – · 1.0×1.0×1.0 m |  | welle_1 | industrie, werkstatt, tankstelle, feuerwehr |
| `ls_block_kanaldeckel_rahmen` | Asphaltplatte mit Guss-Kanaldeckel | – · 1.0×1.0×1.0 m |  | welle_1 | industrie |

#### Straßenausstattung (2)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_leitplanke_bogen` | Straßen-Leitplanke W-Profil, 90°-Bogen | – · 0.585×0.755×0.585 m |  | welle_1 |  |
| `ls_block_leitplanke_ende` | Leitplanke Endstück, abgesenkt | – · 1.0×0.755×0.358 m |  | welle_1 |  |

#### Allgemein (8)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `ls_block_natodraht_rolle_1x1` | NATO-Klingendraht-Rolle 1×1 | 1×1 · 1.013×0.916×0.884 m |  | welle_11 |  |
| `ls_block_panzer_schiessscharte_2x2` | Bunker-Schießscharte 2×2 | 2×2 · 2.0×2.0×0.659 m | ᴱ | welle_11 |  |
| `ls_block_flugplatz_windsack_mast_1x3` | Flugplatz windsack mast 1×3 | 1×3 · 1.663×3.018×0.56 m |  | welle_12 |  |
| `ls_block_forst_hochsitz_kanzel_2x2` | Forst hochsitz kanzel 2×2 | 2×2 · 2.12×1.868×2.098 m | ᴱ | welle_12 |  |
| `ls_block_gasthof_tresen_zapfanlage_3x2` | Gasthof tresen zapfanlage 3×2 | 3×2 · 3.07×1.71×0.804 m | ᴱ | welle_12 |  |
| `ls_block_kfz_pruefgrube_2x1` | Kfz pruefgrube 2×1 | 2×1 · 2.0×1.5×1.0 m |  | welle_12 |  |
| `ls_block_kfz_reifenregal_2x2` | Kfz reifenregal 2×2 | 2×2 · 2.06×2.005×0.9 m |  | welle_12 |  |
| `ls_block_kfz_werkbank_rollschrank_2x2` | Kfz werkbank rollschrank 2×2 | 2×2 · 2.0×1.98×1.0 m | ᴱ | welle_12 |  |

#### Werbung/Fassaden-Emblem (18)

| ID | Name | Raster · Maße B×H×T | E | Paket | Lore-Keys |
|---|---|---|:-:|---|---|
| `bb_block_tafel_holz_ecke_ol` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: ecke_ol; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_ecke_or` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: ecke_or; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_ecke_ul` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: ecke_ul; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_ecke_ur` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: ecke_ur; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_mitte` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: mitte; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×0.94 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_rand_l` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: rand_l; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_rand_o` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: rand_o; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_rand_r` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: rand_r; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_holz_rand_u` | Tafelfeld 1 x 1 m (holz) Rueckwand + Rueckfachwerk, Rahmen: rand_u; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_ecke_ol` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: ecke_ol; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_ecke_or` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: ecke_or; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_ecke_ul` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: ecke_ul; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_ecke_ur` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: ecke_ur; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_mitte` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: mitte; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×0.94 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_rand_l` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: rand_l; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_rand_o` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: rand_o; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_rand_r` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: rand_r; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |
| `bb_block_tafel_stahl_rand_u` | Tafelfeld 1 x 1 m (stahl) Rueckwand + Rueckfachwerk, Rahmen: rand_u; Werbeflaeche bei z_lokal 0,945 | 1×1 · 1.0×1.0×1.0 m |  | billboards_w1 | billboard |

#### 3.4.3 📸 Werbetafeln, Gestelle & Embleme (13.12.2026)
- Motive `bb_01`–`bb_55` in die Gerüst-GLBs; `bb_56`–`bb_85` als Tafel mit Rahmen (`ls_billboard_*`) und als Quad (`glb/kompatibel/`). Gestelle auch aus den `bb_block_*` (Baupläne `bbg_*.json`). Embleme (`*_emblem`) = Fassaden-Logos. Neue Tafeln/Embleme werden genutzt, sobald sie im Master-Katalog und in einem Plan stehen.
- Verknüpfung über `werbetafeln` (§6.8). Graffiti-Tafeln (📸 `bb_05`, `bb_43`, `bb_44`) nur, wo die Geschichte es trägt.

**billboard_geruest** (6): `geruest_baustelle`, `geruest_beschaedigt`, `geruest_holz`, `geruest_monopol`, `geruest_standard`, `geruest_v_doppelt`

**billboard** (85): `bb_01_kolben_co`, `bb_02_autohof_kraemer`, `bb_03_kaltenbacher_pils`, `bb_04_bergmann_bau`, `bb_05_graffiti_warnung`, `bb_06_baustelle_sonnenhang`, `bb_07_kranz_bau`, `bb_08_baustelle_gewerbepark`, `bb_09_holz_baumarkt_hammer`, `bb_10_baustoffe_eisen`, `bb_11_frisch_nah`, `bb_12_moebel_waldheim`, `bb_13_elektro_fokus`, `bb_14_gasthof_hirsch`, `bb_15_baeckerei_mueller`, `bb_16_pizzeria_marco`, `bb_17_kanzlei_richter`, `bb_18_spedition_kranz`, `bb_19_hofladen_birkenhof`, `bb_20_agrar_keller`, `bb_21_buchhandlung_markt`, `bb_22_kaltenbacher_tageblatt`, `bb_23_linden_apotheke`, `bb_24_klinikum_kaltenbach`, `bb_25_zahnarzt_weber`, `bb_26_landtank_24h`, `bb_27_zapfhaus_rasthof`, `bb_28_kirchengemeinde`, `bb_29_feuerwehr`, `bb_30_waffen_falk`, `bb_31_army_surplus`, `bb_32_zivilschutz_militaer`, `bb_33_autohaus_boehmer`, `bb_34_volksbank_rabenmark`, `bb_35_versicherung_anker`, `bb_36_immobilien_hahn`, `bb_37_elektro_stark`, `bb_38_brennstoffe_fuchs`, `bb_39_hotel_waldblick`, `bb_40_fitness_kraftwerk`, `bb_41_gartencenter_gruenberg`, `bb_42_metzgerei_huber`, `bb_43_graffiti_gesperrt`, `bb_44_graffiti_nacht`, `bb_45_rudis_werkstatt`, `bb_46_guenters_mobilheimpark`, `bb_47_tonis_bar`, `bb_48_lurschs_3d_druck`, `bb_49_nielson_vom_dach`, `bb_50_persis_jackson_bad`, `bb_51_elektro_gruber`, `bb_52_fakedoors`, `bb_53_bauernhof_aepfelbach`, `bb_54_womsch_klatsch`, `bb_55_click_clack`, `ls_billboard_bb_56_polizei_rabenmark`, `ls_billboard_bb_57_feuerwehr_rabenmark`, `ls_billboard_bb_58_klinikum_rettung`, `ls_billboard_bb_59_thr_katastrophenschutz`, `ls_billboard_bb_60_rabenmark_bahn`, `ls_billboard_bb_61_kreisbank_rabenmark`, `ls_billboard_bb_62_bueropark_b47`, `ls_billboard_bb_63_waldhotel_alte_eiche`, `ls_billboard_bb_64_freizeitbad_lindenau`, `ls_billboard_bb_65_camping_rabenbach`, `ls_billboard_bb_66_steinbruch_kaltenbach`, `ls_billboard_bb_67_bergwerk_glueckauf`, `ls_billboard_bb_68_stadtwerke_rabenmark`, `ls_billboard_bb_69_kraftwerk_sued`, `ls_billboard_bb_70_rabenpost`, `ls_billboard_bb_71_gesamtschule_kaltenbach`, `ls_billboard_bb_72_kita_rabennest`, `ls_billboard_bb_73_jva_nord_amtsgericht`, `ls_billboard_bb_74_radio_rabenmark`, `ls_billboard_bb_75_rmtv`, `ls_billboard_bb_76_rabenmaerker_tageblatt`, `ls_billboard_bb_77_kreishaus_buergeramt`, `ls_billboard_bb_78_standortdepot_rabenforst`, `ls_billboard_bb_79_st_jakobus_friedhof`, `ls_billboard_bb_80_lichtspiele_stadthalle`, `ls_billboard_bb_81_tsv_rabenmark_1924`, `ls_billboard_bb_82_verkehrslandeplatz`, `ls_billboard_bb_83_wasser_klaerwerk_rabenbach`, `ls_billboard_bb_84_landhandel_silo_kraehenau`, `ls_billboard_bb_85_autohaus_kfz_pruefstelle`

**emblem** (30): `bb_56_polizei_rabenmark_emblem`, `bb_57_feuerwehr_rabenmark_emblem`, `bb_58_klinikum_rettung_emblem`, `bb_59_thr_katastrophenschutz_emblem`, `bb_60_rabenmark_bahn_emblem`, `bb_61_kreisbank_rabenmark_emblem`, `bb_62_bueropark_b47_emblem`, `bb_63_waldhotel_alte_eiche_emblem`, `bb_64_freizeitbad_lindenau_emblem`, `bb_65_camping_rabenbach_emblem`, `bb_66_steinbruch_kaltenbach_emblem`, `bb_67_bergwerk_glueckauf_emblem`, `bb_68_stadtwerke_rabenmark_emblem`, `bb_69_kraftwerk_sued_emblem`, `bb_70_rabenpost_emblem`, `bb_71_gesamtschule_kaltenbach_emblem`, `bb_72_kita_rabennest_emblem`, `bb_73_jva_nord_amtsgericht_emblem`, `bb_74_radio_rabenmark_emblem`, `bb_75_rmtv_emblem`, `bb_76_rabenmaerker_tageblatt_emblem`, `bb_77_kreishaus_buergeramt_emblem`, `bb_78_standortdepot_rabenforst_emblem`, `bb_79_st_jakobus_friedhof_emblem`, `bb_80_lichtspiele_stadthalle_emblem`, `bb_81_tsv_rabenmark_1924_emblem`, `bb_82_verkehrslandeplatz_emblem`, `bb_83_wasser_klaerwerk_rabenbach_emblem`, `bb_84_landhandel_silo_kraehenau_emblem`, `bb_85_autohaus_kfz_pruefstelle_emblem`