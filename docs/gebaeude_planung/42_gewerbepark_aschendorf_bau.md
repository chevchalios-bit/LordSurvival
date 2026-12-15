
# Bau-Blatt 42 – Gewerbepark Aschendorf (Park GmbH & Co. KG, Kranz, Stahlmann, Womsch & Klatsch)

Plan: `docs/poi_plaene/42_gewerbepark_aschendorf.md` · einmalig je Betrieb · Betriebshof-Familie (Halle + Büro + Hof) wiederverwendet (= Blatt 28/43/48). Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 2.2, 2.3, 10, bb_07/08/54]** Gewerbepark Aschendorf GmbH & Co. KG (Hallen/Büro ab 400 m², Hahn vermietet, Baustellengerüst, B47); Kranz Hoch- & Tiefbau (seit 1962, 05341-7700, Kranverleih); Metallbau Stahlmann (Hallen, Tore, Treppen); Womsch & Klatsch (Abbruch, 05341/88420, „Wir machen Platz – schnell, sauber, restlos.“, Abrissbirne vor Zahnrad, Anthrazit/Baustellengelb/Rost). Nicht verwechseln mit Büropark Nord (61).

## 2. Aufbau
Park: 2 Hallenriegel 24×16, Rolltore 4×3, Bürogebäude 14×10 (2 Gesch.), Pylon mit Mietflächen-Tafel, teils Rohbau (Baustellen-Zustand). Kranz: Werkhalle 16×10, Büro 8×6, Kran groß (Deko), Materialplatz, Container. Stahlmann: Halle 16×10 mit Kranbahn, Schweißplätze, Musterteile (Tor, Treppe). Womsch: Halle 14×10, Büro 6×4, Abbruchgerät, Schuttcontainer, Abrissbirne. Je 3 Ausprägungen. Lampen Hallenreihen, je Büro, Schweißplatz Arbeitsleuchte.

## 3. Schilder
Pylon Gewerbepark (Mietflächen) GP-01 (Austauschtafel „zu vermieten“), Kranz-Schild GP-02, Stahlmann-Schild, Womsch-Emblem Abrissbirne+Zahnrad GP-03, Bauzaun-Banner, Hausnummern.

## 4. Eigene Blöcke
Hallen-Set (BM-03..05), Rohbau-Set (Stützen, Deckenplatten, Bewehrung), Kran (Turm, Ausleger, Haken), Kranbahn (BM-08), Schweißtisch, Schuttcontainer, Abrissbirne, Rolltore, Stahltreppen-/Tor-Muster.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| GP-01 | `ls_block_pylon_gewerbepark_*` (Mietflächen-Tafel, Austausch), `_schild_kranz_*`, `_emblem_abrissbirne_zahnrad_2x2`, `_schild_metallbau_*` | **A** |
| GP-02 | Rohbau: `ls_block_rohbau_stuetze_*`, `_rohbau_decke_*`, `_bewehrung_*`, `_schalung_*` (nach Zustand: Rohbau/halbfertig/verwaist) | **A** |
| GP-03 | `ls_block_turmdrehkran_segment_*` (Mast, Ausleger, Gegengewicht, Haken; 3 Zustände), `_mobilkran_deko_*` (Modell) | A |
| GP-04 | `ls_block_abrissbirne_*`, `_schutt_haufen_*` (Beton/Ziegel/gemischt), `_schuttcontainer_*`, `_abbruchbagger_deko_*` (Modell) | A |
| GP-05 | `ls_block_schweissplatz_*`, `_stahltraeger_lager_*`, `_muster_tor_*`, `_muster_treppe_stahl_*`, `_gasflaschenwagen_*` | B |
| GP-06 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
