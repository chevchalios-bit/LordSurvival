# Übergabe Türen, Tore, Luken, Zäune, Geländer, Gitter (16.12.2026, an Block-Bauer 2)

Lord 16.12.: „Fenster sollte es in verschiedenen Positionen geben: mittig, vorne bündig, hinten bündig. Das auch für Türen und Tore. Das Ganze auch mit Zäunen, allem, was so ähnlich ist.“ Master v19 Kap. 04d.

## PC-Regel
Godot und Blender führt nur der erste Block-Bauer (Wände/Fenster) aus, für alle drei. Tests bündeln, nur ein Godot gleichzeitig. Blender-Prozess von Lord (PID 20268) nie anfassen.

## Stand
| Teil | Stand | Wo |
|---|---|---|
| Tür-/Tor-Lagen mitte/vorn/hinten | gebaut (150 GLB), **nur lokal**, nicht im Spiel geprüft | I:/LordSurvival/_neue_bloecke/welle47_tueren_lagen/glb |
| Davon im Arbeitsbaum | nur Haustür Holz 1x2 (3 GLB, untracked, nicht committen) | game/assets/neue_bloecke |
| Zaun-Lagen (gerade + Ende) | 27 GLB (9 Quellen), untracked, rund 290 MB, **zu groß zum Pushen**; Indexeinträge nur lokal (neue_bloecke.json uncommitted) | game/assets/neue_bloecke, Worktree I:/LordSurvival/_bloecke_katalog |
| Zaun-Ecken | keine Lagen (L-Form: ein Arm Richtung +X, einer Richtung -Z, Versatz in x und z nötig) | I:/LordSurvival/_neue_bloecke/zaeune/glb |
| Zaun-Vorschauszene | game/scenes/vorschau/r_zaun.tscn (untracked), ein Spielbild gerendert, Lagen sichtbar versetzt | tests/results/bilder/vorschau/r_zaun |

## Skripte
- tools/blockbau/p27_lagen.py: verschiebt fertige GLB entlang z (Wurzelknoten + Positionsspuren). Aufruf: `python p27_lagen.py <ausgabe> [--index]`, für Zäune `--zaun --index`. Die Änderung für `--zaun` ist noch uncommitted.
- Quellen: alle I:/LordSurvival/_neue_bloecke/*/glb mit Tür/Tor-Namen (jeweils neueste Datei), Zäune aus zaeune/glb.
- Tor-Kurbel: docs/qs/TOR_KURBEL_SCHNITTSTELLE.md. Bestand animierte Blöcke: docs/qs/ANIMIERTE_BLOECKE_15-12.md.

## Lizenzen
- Tür-/Tor-GLB (welle4_animierte_tueren und Remaster) betten Fab-Texturen ein (MetalMat: Galvanize/verzinkt, Metal2/Stahl, Lack, Alu; siehe welle4_animierte_tueren/LIZENZEN.json). **Bleiben lokal.** Für GitHub durch CC0 ersetzen (ambientCG/Poly Haven), erst dann pushen. Bildnamen je GLB: images[].name (z. B. S2A_*, RS2I_*, R4_*, R6_*, alu_*, verzinkt_*, lack_*).
- Zäune R2: nur Poly Haven CC0/prozedural (zaeune/LIZENZEN.json „remaster_r2“); eingebettete Bildnamen vor dem Push nachprüfen.

## Knoten und Animation
- Zarge: Knoten `Rahmen-col`; Flügel: `Fluegel-col` bzw. `Fluegel_links-col`/`Fluegel_rechts-col`; Zusatzteile (`Hebel_*-col`, `Riegel_*-col`, `Handrad-col`) als eigene Knoten. Kollision über die Endung -col; reine Kollisionsknoten -colonly.
- Clips `open` und `close`. Rolltore 4x3/7x4 und Handkurbel-Tore werden in game/src/Tests/NeueBloeckeTest.cs geprüft. Einen AnimTorTest gibt es auf diesem Branch nicht. Kein Spielcode spielt open/close bisher ab.
- Noch zu prüfen je Lage: Drehweg nicht in die Wand (vorn/hinten), Kollision beim Öffnen.

## Sturz und Nachbar-Stirnseite bei Türen
- Fensterblöcke sind die Öffnung selbst ohne äußeren Laibungs-Slot: die sichtbare Laibung ist die Seitenfläche der Nachbar-Wandblöcke. Türen sollen ebenso gelten.
- Sturzblock (p25_fenster_block.py, ls_block_sturz_WxH…): Material-Slots ls_laibung_putz / ls_laibung_putz_sturz / ls_laibung_innen; LaibungNachbarn und WandsetStein.LaibungBelegen übertragen das Nachbar-Wandmaterial (auch Beton). Für Türen ist das noch nicht im Spiel nachgewiesen.

## Index
Im Index registriert (ohne Lagen): ls_block_bahnuebergang_schranke_2m_1x1, ls_block_bahnuebergang_schranke_3m_1x1, ls_block_bahnuebergang_schranke_4m_1x1, ls_block_balkontuer_doppel_2x2, ls_block_balkontuer_glas_1x2, ls_block_boden_falltuer_stahl_2x2, ls_block_bunkertuer_doppel_2x2, ls_block_doppeltuer_laden_2x2, ls_block_friedhof_tor_doppel_3x2, ls_block_glasfassade_showroom_tuer_3x4, ls_block_haustuer_holz_1x2, ls_block_innentuer_holz_1x2, ls_block_jva_sicherheitstuer_1x2, ls_block_kellertuer_doppel, ls_block_kellertuer_holz_1x2, ls_block_kuehlraum_tuer_2x2, ls_block_kuehlraum_tuer_2x2_offen, ls_block_polizei_zellentuer_1x2, ls_block_rollladen_tuer_1x2, ls_block_rolltor_3x3, ls_block_rolltor_4x3, ls_block_rolltor_4x3_ausgerissen, ls_block_rolltor_4x3_halboffen, ls_block_rolltor_5x4, ls_block_rolltor_7x4, ls_block_rolltor_kasten_3x1, ls_block_rolltor_kasten_4x1, ls_block_rolltor_kasten_5x1, ls_block_rolltor_kasten_7x1, ls_block_schiebetuer_automatik_2x2, ls_block_schranke_komplett_4x1, ls_block_schranke_sockel, ls_block_sicherheitstuer_bunker_1x2, ls_block_stahltuer_industrie_1x2, ls_block_stahltuer_lager_1x2, ls_block_stahltuer_lager_1x2_offen, ls_block_tor_handkurbel_gross_1x1, ls_block_tor_handkurbel_gross_verbogen_1x1, ls_block_tor_handkurbel_klein_1x1, ls_block_tor_handkurbel_klein_verbogen_1x1, ls_block_tresortuer, ls_block_zellentuer, ls_block_zellentuer_stahl_1x1, ls_block_kuehlraum_tuer_2x2_mitte_offen, ls_block_kuehlraum_tuer_2x2_vorn_offen, ls_block_kuehlraum_tuer_2x2_hinten_offen, ls_block_rolltor_4x3_mitte_ausgerissen, ls_block_rolltor_4x3_vorn_ausgerissen, ls_block_rolltor_4x3_hinten_ausgerissen, ls_block_rolltor_4x3_mitte_halboffen, ls_block_rolltor_4x3_vorn_halboffen, ls_block_rolltor_4x3_hinten_halboffen, ls_block_stahltuer_lager_1x2_mitte_offen, ls_block_stahltuer_lager_1x2_vorn_offen, ls_block_stahltuer_lager_1x2_hinten_offen

Zäune/Geländer/Gitter: ls_block_betonzaun_sockel_ecke_2x1, ls_block_betonzaun_sockel_ende_2x1, ls_block_betonzaun_sockel_gerade_2x1, ls_block_elektrozaun_pfosten_1x2, ls_block_friedhof_mauer_zaun_2x2, ls_block_gelaender_diner_a_1x1, ls_block_gelaender_stahl_ecke_1x1, ls_block_gitterrost_steg_1x1, ls_block_jva_gitterwand_2x2, ls_block_scherengitter, ls_block_stacheldrahtzaun_1x1, ls_block_zaun_hof_metall_ecke_1x2, ls_block_zaun_hof_metall_ende_1x2, ls_block_zaun_hof_metall_gerade_1x2, ls_block_zaun_holz_ecke_1x1, ls_block_zaun_holz_ende_1x1, ls_block_zaun_holz_gerade_1x1, ls_block_zaun_industrie_2m_ecke_1x2, ls_block_zaun_industrie_2m_ende_1x2, ls_block_zaun_industrie_stacheldraht_ecke_1x2, ls_block_zaun_industrie_stacheldraht_gerade_1x2, ls_block_zaun_maschendraht_ecke_1x1, ls_block_zaun_maschendraht_ende_1x1, ls_block_zaun_maschendraht_gerade_1x1, ls_block_zaun_metall_ecke_1x1, ls_block_zaun_metall_ende_1x1, ls_block_zaun_metall_gerade_1x1, ls_block_zaun_metall_hof_2m_ecke_1x2, ls_block_zaun_metall_hof_2m_ende_1x2, ls_block_zaun_uebergang_1m_2m_1x2, ls_block_zauntor_holz_1x1, ls_block_zauntor_holz_2x1, ls_block_zauntor_maschendraht_1x1, ls_block_zauntor_maschendraht_2x1, ls_block_zauntor_metall_1x1, ls_block_zauntor_metall_2x1
