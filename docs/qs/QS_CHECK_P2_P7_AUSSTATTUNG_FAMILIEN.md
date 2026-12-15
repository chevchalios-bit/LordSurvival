# QS_CHECK – Pakete P2–P6 (Ausstattung) und P7 (gebäudeübergreifende Familien), Block-Bauer 15.12.2026

Branch `claude/bloecke-katalog-anmeldung`. Quellen: `docs/gebaeude_planung/FEHLLISTE_GESAMT.md` und Bau-Blätter (WS-03…16, TK-01/03–08/12, BK-02/03/11/12, AP-05, BN-04, MZ-03/08, SM-04/13, ZP-01/02/05, GH-08, WSx-26, TKx-06). Gelesen: Master v19 S19 (Blockformat, Ursprung unten Mitte, +Z Front), S21, S23.
Werkzeug: `tools/blockbau/glbbau.py`, `p2_ausstattung.py` (P2–P6), `p7_familien.py` (P7). Ausgabe PC: `_neue_bloecke\welle16_p2_p5_ausstattung\glb\` (68 Blöcke, 76 MB) und `_neue_bloecke\welle17_p7_familien\glb\` (107 Blöcke, 137 MB); Kopie im Spielprojekt `game/assets/neue_bloecke/` (Gesamt Teilmenge 218 Blöcke, 350 MB, unter dem 1-GB-Limit).

## Lieferung P2–P6 (68 Blöcke)
- **Rolltore (animiert, Clips `open`/`close`, Knoten `blatt`):** `rolltor_4x3`, `rolltor_7x4`, `_4x3_halboffen`, `_4x3_ausgerissen`; Kasten/Zarge `rolltor_kasten_3x1/4x1/5x1/7x1`.
- **Leuchten (ohne Emission):** `hallenleuchte_haengend_1x1` (+`_abgehaengt`, `_zerbrochen`), `wandleuchte_aussen_1x1` (+`_zerbrochen`), `vordach_einbauleuchte_1x1` (+`_zerbrochen`).
- **Tankstelle:** `preismast_landtank_1x5` / `_blank` (+`_schief`, `_umgekippt`), `preisstele_landtank_1x3` / `_blank` (+`_beschaedigt`), `gasflaschenkaefig_3x2` (+`_leer`, `_aufgebrochen`), `poller_{rotweiss,gelb,verzinkt}_1x1` (+`_schief`, `_umgefahren`), `radstopper_beton_2x1`, `rammschutz_buegel_1x1`. Preise der Landtank-Tafel exakt aus der Lore (`_billboards\LORE_FIRMEN_MARKEN.md`): Diesel 1,64 €, Super E10 1,71 €, Propan 0,89 €, „LANDTANK 24H“.
- **Werkstatt:** `zaun_wellblech_{gerade,ecke,ende}_2x2` (+`_luecke`, `_flickwerk`, `_umgekippt`), `stahlregal_lager_1x2` (+`_teile`, `_umgekippt`), `werkzeugwand_2x2` (+`_halb_leer`, `_heruntergerissen`), `schweisstisch_2x1` (+`_verbrannt`, `_umgekippt`), `oberlicht_lichtband_2x1` (+`_loch`).
- **Schilder (eine Familie, Textur austauschbar über Material `ls_schild_motiv`):** `schild_fassade_wand_3x1`, `schild_fassade_ausleger_2x1`, `schild_hof_1x1` je Weiß/Blau/Gelb/Grün/Rot, plus `_schief`/`_abgerissen`-Zustände. Aufschrift neutral („FIRMENNAME“, „FIRMA“, „HOF“), je Gebäude per Textur zu ersetzen.

## Lieferung P7 (107 Blöcke, einmal gebaut, von mehreren Gebäuden genutzt)
- **Theken-Modul (Reihe 1,00 m; Rückseite z=0, Kundenseite +Z):** je Stil `gerade`, `ecke`, `ende`, `klappe` (+`gerade_zerbrochen`, `klappe_offen`); Stile `baeckerei_glas` (BK-03), `apotheke_hv` (AP-05), `bank_panzerglas` (BN-04), `metzger_vitrine` (MZ-03), `kasse` (TKx-06/SM-04), `annahme` (WSx-26).
- **Diner (ZP-02):** `diner_theke_chrom_{gerade,ecke,ende}_1x1`, `diner_hocker_drehbar_1x1` (+`_umgekippt`), `diner_sitznische_bank_2x1` (+`_aufgeschlitzt`).
- **Aufsteller/Wegweiser:** `aufsteller_kreide_1x1` (+`_leer`, `_umgefallen`; BK-02), `wegweiser_gross_b47_2x3` (+`_schief`, `_umgeknickt`) und `_pfosten_1x3` (ZP-01, Textur austauschbar).
- **Kühlraum (SM-13):** `kuehlraum_tuer_2x2` (+`_offen`), `kuehlraum_wand_{gerade,ecke,sockel}_1x3`.
- **Vollblock-Sets (ein gemeinsames Set für WSx-28–30, TKx-22, FW-21, SM-14, BH-22, MZ-08):** `wand_vollblock_<Stoff>_{voll,ende,ecke}_1x1` für fliese_weiss, fliese_gruen, putz_grau, putz_ocker, klinker, holz, beton, kalk; `boden_vollblock_{fliese_weiss,fliese_gruen,beton,holz}_1x1`; `fliese_wand_vollblock_sockel_1x1`.
- **Erker/Gaube/Dach (BK-11/AP-11):** `erker_fenster_3x1_{putz,ziegel}` (+`_zerbrochen`), `gaube_satteldach_1x1`, `gaube_schlepp_1x1`, `dachfenster_velux_1x1` (+`_zerbrochen`). **Fachwerk (BK-12):** `fassade_fachwerk_{gerade,ecke,ende,fenster}_1x3`.
- **Dusche/Spind (ZP-05/FW-08/WSx-23):** `duschkabine_1x1` (+`_zerbrochen`), `spind_reihe_{gruen,grau}_3x2` (+`_aufgebrochen`, `_umgekippt`). **Lichter (GH-08):** `lichterkette_girlande_3x1/5x1` (+`_defekt`), `laterne_haengend_1x1` (+`_zerbrochen`).
- Streichungen/Zusammenlegungen: keine. Farb- und Stilvarianten über Material statt eigener Geometrie. Noch **nicht** gebaut: gebäudespezifische Reste der Fehllisten (WSx/TKx-Spezial, FW, SM, BH, BN, MZ, AP, GH, KZ-Einzelteile), Bürocontainer/Seecontainer (WS-13/14), Domschacht, Luftsäule, Waschportal (TK-Rest), Hirsch-/Wirtshausschild-Texturen. Folgt.

## A, G, M, P, V
- **A:** Alle Prio-A-Familien aus dem Nachtrag des Koordinators geliefert (Theken, Diner, Schilder, Vollblock, Kühlraum, Erker/Gaube, Fachwerk, Dusche/Spind, Lichterketten, Wegweiser, Aufsteller).
- **G:** keine Änderung an Welt/Generator; nur `dm:<id>`-Deko über zweiten Index `assets/neue_bloecke/neue_bloecke.json`; Höhen-/Generator-Hashes unverändert (geprüft mit und ohne Index in Aufgabe 1).
- **M:** 1 m = 1 Einheit, Ursprung unten Mitte, Wand z=0, Front +Z. Test vergleicht Bounding-Box mit Index (±0,15 m) und Ursprung y ≥ −0,05. Im Test gefunden und behoben: Quader-Kollision von Rohren/Pollern ragte um den Radius unter y=0 (Generator-Bug in `glbbau.tube`, alle 218 Blöcke neu erzeugt); schiefe Teile (Poller, Preismast, Schild) liegen jetzt per `auf_boden()` bei y=0. Kreide-Aufsteller: hinteres Stützbein stand zuerst vor der Tafel, gedreht und geprüft.
- **P:** 130–700 Dreiecke je Block (Sicken-Wellblech ≈ 2 k), 1-K-Texturen; Textur-Größe: P7 ≈ 1,3 MB je Block (drei 1-K-JPEG je Material). Keine Emission, Kollision aus wenigen Quadern, Kleinteile ohne Kollision. Keine Belegung je Bild durch die Blöcke selbst. Messung im Spiel erst mit Gebäuden (offen).
- **V:** Texturen nur aus vorhandenen CC0-Sets (`LIZENZEN.json` in `gebaeude_texturen_pbr`, Poly Haven), Schilder/Tafeln selbst erzeugt, nichts gekauft, nichts gelöscht, Katalog vorher gesichert. Befund an Ober-QS (unverändert): Welle-14-Vordächer ragen nach −Z, Gebäude-Bauer muss sie um 180° drehen.

## Tests
- `LS_TEST=NeueBloeckeTest` (5 Fälle, Ergebnis siehe unten): Index (521 Teile, davon 218 im Projekt), fehlende GLB still ignoriert, Teilmenge lädt/Netz/Kollision/Maße/Ursprung, **neu: Rolltore haben Clips `open` und `close`**, `dm:`-Katalog + Prüfer.
- Vorbestehend rot, nicht von mir: PoiBlocksTest und LandscapeOldWorldTest (Hash-Abweichung Windows/Linux, mit und ohne Index gleich), POI-Editor-Tests (Dateien im Hauptordner unversioniert). Vollsuite nicht gelaufen (Ober-QS).

## Sicht-QS
Kontaktbögen `welle16_p2_p5_ausstattung\bogen\`, `welle17_p7_familien\bogen\` (107 Vorschaubilder angesehen: Theken, Vollblöcke, Aufsteller, Diner). Bekannte kosmetische Schwächen: Wandleuchten-Gitterstäbe wirken wie Stangen, Einbauleuchte ist eine schlichte Platte, Zaun-Ecke teils nur angedeutet, Theken-Aufsätze „zerbrochen“ zeigen Rahmen mit Scherbenrest; Stahltextur wirkt dunkel (Quelle).

---
## Nachtrag P8 – Fab-Ersatz (Lord-Regel 15.12.: eigene Blöcke vor Fab-Assets)
`tools/blockbau/p8_fabersatz.py`, Ausgabe `_neue_bloecke\welle18_p8_fabersatz\glb\` (43 Blöcke, 25 MB), im Projekt angemeldet (Index 564 Teile). Master v19 S19/S21/S23 wie oben.
- **Ladenregal-Familie** (SM-02/03, TKx-07, TK-11): `regal_laden_{gerade,ende,doppelt}_1x2` je leer/`_dosen`/`_flaschen`/`_kartons`/`_gepluendert` (Ende ohne Kartons/Geplündert), `_gerade_1x2_umgekippt`.
- **Werkstattgeräte** (WM-01–07, WSx-06/07/10): `werkbank_2x1` (+`_verbrannt`, `_umgekippt`), `werkzeugwagen_1x1` (+`_umgekippt`), `kompressor_1x1` (+`_umgekippt`).
- **Streugut** (WM-04–06, WSx-35, RB-02): `fass_{blau,rot,grau,rost}_1x1` (+`_blau_offen`, `_rot/_rost_umgekippt`), `kanister_{gelb,rot,oliv}_1x1` (+`_umgekippt`), `reifen_stapel{1,3,5}_1x1`, `_stapel3_schief`, `reifen_stehend_1x1`.
- **Fassade Zubehör** (WS-11, WH-01): `hausnummer_emaille_1x1` (+`_schief`, Textur über Material `ls_hausnummer_motiv` austauschbar), `wandleuchte_haus_laterne_1x1` (+`_zerbrochen`).
- **Test:** NeueBloeckeTest 5/5 und MusterhausTest (Pfadlänge) grün, 261 Modelle geprüft. **Sicht:** 43 Vorschauen angesehen, Reifen nach Sichtung auf feinere Facetten gebracht. Nicht gebaut aus der Fab-Ersatz-Liste: Schraubstock als eigener Block (steckt als Aufsatz in der Werkbank), Zählerkasten, Gasflaschen-Rack (Prio B).
