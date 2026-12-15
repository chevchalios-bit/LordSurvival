
# Bau-Blatt 55 – Öffentliche Dienste: Ordnungsamt, Busbahnhof (RVB), Kreisbauhof, Wertstoffhof (AWR), Kreisforstamt

Plan: `docs/poi_plaene/55_oeffentliche_dienste_kaltenbach_kreis.md` · je einmalig (Wertstoffhof Typ wiederholbar) · Kinds [Offen] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore Phase 3]** Ordnungsamt (Gewerbe, Sperrungen, Knöllchen; evtl. Abteilung Kreishaus 27), Rabenmark-Verkehrsbetriebe RVB (Regionalbusse, Busbahnhof Kaltenbach), Kreisbauhof & Straßenmeisterei (B47 bei Lindenau; Winterdienst, Baustellen), Abfallwirtschaft Rabenmark AWR (Wertstoffhof Aschendorf), Kreisforstamt. Details siehe Plan 55.

## 2. Aufbau
Ordnungsamt 12×9 (Schalter, Büros, Bußgeldstelle, Archiv; Sperr-Schilder-Lager). Busbahnhof: 4 Bussteige mit Dach (3 breit), Wartehalle 8×5, Fahrkartenschalter, Fahrplantafeln. Kreisbauhof: Halle 20×12 (Tore 4×4), Salzlager 10×8 (Silo), Werkstatt, Büro, Container, Verkehrsschilder-Lager. Wertstoffhof: Containerbuchten, Annahme-Häuschen, Presscontainer, Sperrmüllhalle. Forstamt: Blockhaus/Putzhaus wie Forsthaus (41). Je 3 Ausprägungen. Lampen je Raum, Bussteige Laternen.

## 3. Schilder
Amtsschilder OD-01, RVB-Haltestellenschild + Linienschild OD-02, Streusalz/Bauhof-Schild, Wertstoffhof-Tafel (Öffnungszeiten, Sortier-Piktogramme) OD-03, Verkehrszeichen-Set (Lager).

## 4. Eigene Blöcke
Bussteigdach-Set (= BF-03), Haltestellenmast, Fahrplankasten, Streusalz-Silo (KE-02), Presscontainer, Altglas-Iglus, Container-Buchten, Tore, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| OD-01 | `ls_block_schild_haltestelle_rvb_*`, `_fahrplankasten_1x1`, `_linienschild_*`, `_schild_amt_*`, `_wertstoffhof_tafel_2x2` | **A** |
| OD-02 | `ls_block_bussteig_dach_*`, `_wartehalle_glas_*`, `_busbucht_boden_*` (Zustände) | A |
| OD-03 | `ls_block_presscontainer_*`, `_altglas_iglu_*`, `_wertstoff_container_*` (5 Farben), `_sperrmuell_haufen_*`, `_annahme_haeuschen_*` | **A** |
| OD-04 | `ls_block_streusalz_haufen_*`, `_salzsilo_*`, `_verkehrsschild_lager_*`, `_streufahrzeug_deko_*` (Modell) | B |
| OD-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
