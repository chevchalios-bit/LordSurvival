
# Bau-Blatt 47 – Wohnpark Sonnenhang (Kaltenbach-Nord, halbfertig)

Plan: `docs/poi_plaene/47_wohnpark_sonnenhang.md` · `House` (Siedlung) aus Haustypen 49b (Typen 8, 9, 10, 12, 19, 25), einmalig, Lot 70×50. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden. Wiederholung nach S15, nie identisch nebeneinander.

## 1. Lore
**[Lore 1, 2.2, 9, bb_06]** Neubaugebiet, halbfertig; Bauherr Kaltenbach Projektbau GmbH, Vertrieb Hahn Immobilien, Architekten Lindner + Haas, „Gefördert durch den Landkreis Rabenmark“; Gerüst baustelle.

## 2. Aufbau
8–12 Reihen-/Doppelhäuser (Typ 8/9/10/12), teils Rohbau (Plan 47: Zustände fertig, rohbau, verwaist), Baustellenzaun, Baucontainer, Straße mit Gehweg als Blockstreifen. Variationen: Zeilenbau; Sackgasse mit Wendehammer; Hangsiedlung mit Stufen. Lampen: fertige Häuser je Raum, Rohbauten Baulampen, Straßenlaternen.

## 3. Schilder
Großes Baustellenschild bb_06 (Projekt, Bauherr, Architekt, Förderung) SO-01, Vertriebs-Schild Hahn SO-02 („zu verkaufen“), Straßen-/Hausnummern, Bauzaun-Banner.

## 4. Eigene Blöcke
Rohbau-Set (GP-02), Bauzaun/Baucontainer (BU-04), Gerüst-Set (Rohrgerüst, Planen rot-weiß), Gehweg-/Bordstein-Streifen, Wendehammer-Poller, Zählerkasten, Mülltonnen, Briefkastenanlage.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| SO-01 | `ls_block_bauschild_gross_4x3` (Austauschtextur), `_verkaufsschild_immobilie_*`, `_bauzaun_banner_*` | **A** |
| SO-02 | `ls_block_geruest_rohr_*` (Standard, Stütze, Belag, Netz/Plane rot-weiß; 3 Zustände), `_bauaufzug_*`, `_betonmischer_*` | A |
| SO-03 | `ls_block_bordstein_*`, `_gehweg_platten_*`, `_wendehammer_*`, `_strassenlaterne_*` (aus), `_hausanschluss_baugrube_*` | A |
| SO-04 | Haustyp-Sets aus 49b (Rohbau-Zustand je Typ: Mauerwerk, Decke, offenes Dach) | A |
| SO-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
