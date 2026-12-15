
# Bau-Blatt 26 – Büros und Dienstleister (Kanzlei, Versicherung, Immobilien, Projektbau, Architekten)

Plan: `docs/poi_plaene/26_buero_dienstleister_kaltenbach.md` · `Shop` (Bürovariante) · je einmalig · **Vollblock** · gemeinsamer Bürotyp, 5 Betriebe. Regeln wie üblich, Zustände (§7). BuildingKind Büro [Offen: POI-Designer, sonst Shop].

## 1. Lore
**[Lore 2.2, 2.4, 8, 9]** Kanzlei Richter & Partner (Rathausstraße 2, 05341-1010, bb_17); Anker Versicherung, Agentur Albrecht (Bahnhofstraße 11, 05341-1450, bb_35, „Sicher ist sicher“ übermalt); Hahn Immobilien (Rathausstraße 6, 05341-2210, bb_36/06/08); Kaltenbach Projektbau GmbH (bb_06); Büro Lindner + Haas Architekten (Lindenau, bb_06). Tourismusverband nur Plakat.

## 2. Aufbau je Betrieb
| Betrieb | Haus | Räume |
|---|---|---|
| Kanzlei | Altbau-Stadthaus 10×10, 2 Geschosse | Empfang 4×4, 3 Büros 4×4, Besprechung 5×4, Archiv, WC |
| Versicherung | EG-Büro Geschäftshaus 10×9 | Schalterraum 5×5, 2 Büros 4×4 |
| Immobilien | Schaufensterbüro 9×9 | Schaufenster mit Aushängen, Beratungstische, Modelltisch Sonnenhang, Archiv |
| Projektbau | Bürohaus 10×8 (2 Gesch.) + Baucontainer + Lager 6×4 + Bauzaun | Planschrank, Baumodelltisch |
| Architekten | Büro 10×8, 1,5 Gesch. (Galerie), modern | Zeichentische, Planschränke, Modellbau |
Je 3 Ausprägungen (siehe Plan). Lampen: je Raum, Büros Schreibtischlampe + Decke.

## 3. Schilder
Messing-Kanzleischild BU-01 (Austausch-Textur), Anker-Emblem BU-02, übermaltes Fensterschild „Sicher ist sicher“ BU-03, Aushang-Rahmen Immobilien BU-04, Baustellenschild/Bauzaun-Banner „Gefördert durch den Landkreis Rabenmark“ BU-05, Architekten-Schild, Hausnummern 2/6/11.

## 4. Eigene Blöcke
Bürofenster-Familie, Messingschild-Halter, Schaufenster 2×2, Containertür, Bauzaun-Element, Rinnen/Fallrohre, Außenleuchten, Briefkastenanlage, Klima.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BU-01 | `ls_block_schild_messing_kanzlei_1x1`, `_firmen_hausschild_2x1` (Textur austauschbar) | **A** |
| BU-02 | `ls_block_emblem_anker_2x2`, `ls_block_fensterschild_uebermalt_2x1` | A |
| BU-03 | `ls_block_aushang_rahmen_immobilien_2x2`, `_modell_tisch_wohnpark_2x1` | B |
| BU-04 | `ls_block_bauzaun_element_*` (3 Varianten), `_bau_banner_3x1`, `_baucontainer_buero_*` (Fenster/Tür) | A |
| BU-05 | `ls_block_planschrank_2x1`, `_zeichentisch_2x1`, `_baumodell_tisch_1x1`, `_planrolle_deko_*` | B |
| BU-06 | `ls_block_schalter_buero_klein_*`, `_aktenregal_wand_*`, `_besprechungsrunde_deko_*` (Möbel: Fab) | B |
| BU-07 | Ruine: Decke eingebrochen, Galerie eingestürzt, Container aufgebrochen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
