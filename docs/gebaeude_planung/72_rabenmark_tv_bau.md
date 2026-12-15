
# Bau-Blatt 72 – Rabenmark-TV (RMTV) – Sendestudio Kaltenbach

Plan: `docs/poi_plaene/72_rabenmark_tv_sendestudio.md` · `Warehouse`+`Shop` [Offen] · einmalig · **Vollblock** · Studiohalle 6 licht · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore]** Regionalfernsehen, „Rabenmark aktuell“ täglich 18:30, Katastrophenwarnung, Kabel & Antenne Kanal 27, 05341/7500, Petrolblau/Silber, Emblem Fernseher mit Rabe & Signalwellen.

## 2. Aufbau
Studiogebäude 24×16: Studiohalle 14×12 (6 licht, Kulissen, Scheinwerfer-Gitter), Regie 6×5, Maske, Redaktion, Schnittplätze, Empfang; Parabolantennen (3×3, Boden/Dach), Mast; Ü-Wagen-Stellplatz mit Tor 4×4. Variationen: Halle vorn / Winkel mit Hof / Flachbau mit Schüsselfeld. Lampen: Studio-Scheinwerfer, Regie.

## 3. Schilder
Emblem Fernseher/Rabe TV-01, Schild „Rabenmark-TV“, „Rabenmark aktuell – 18:30“ TV-02, „Aufnahme läuft“-Leuchte.

## 4. Eigene Blöcke
Schüssel-Set (3×3), Scheinwerfer-Gitter, Kulissen-Wand, Kamera-Deko, Studio-Vorhang, Ü-Wagen-Tor, Mast.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| TV-01 | `ls_block_emblem_rmtv_2x2`, `_schild_rmtv_*`, `_sendebeginn_tafel_*`, `_aufnahme_leuchte_*` | **A** |
| TV-02 | `ls_block_parabolschuessel_3x3_*` (Boden, Dach; 3 Zustände), `_scheinwerfer_gitter_*`, `_scheinwerfer_*`, `_kulisse_wand_*`, `_nachrichten_pult_*`, `_greenscreen_*` | A |
| TV-03 | `ls_block_schnittplatz_*`, `_kamera_stativ_*`, `_kabel_trommel_studio_*` (Fab/Deko) | B |
| TV-04 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
