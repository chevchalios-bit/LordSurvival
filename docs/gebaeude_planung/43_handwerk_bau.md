
# Bau-Blatt 43 – Handwerk: Elektro- & Heizungsbau Stark, Nielson vom Dach, Elektro Gruber

Plan: `docs/poi_plaene/43_handwerk_aschendorf_kaltenbach.md` · `Workshop`/`Shop+Workshop` · einmalig. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 8, 8.1, bb_37/49/51]** Stark: Aschendorf, Industriestraße 4, 05341-7310, PV, Wärmepumpen, 24h-Notdienst. Nielson vom Dach: Aschendorf, Zimmererweg 3, 05341-6290, „Immer dicht – in der ganzen Rabenmark!“. Elektro Gruber: Kaltenbach, Bahnhofstraße 24, 05341-4177, „Strom, der läuft“, unterscheidet sich von Stark.

## 2. Aufbau
Stark: Halle 14×9, Büro 6×5, Lager (Kabeltrommeln, Wärmepumpen), PV-Muster auf Dach. Nielson: Zimmerei-Halle 14×9 mit Abbundplatz, Ziegel-Lager, Büro, Gerüstteile, Muster-Dach-Dekobau. Gruber: Ladenhaus 9×8 (Hausgeräte-Ausstellung), Werkstatt/Lager 6×6, Transporter-Stellplatz. Je 3 Ausprägungen. Lampen je Raum.

## 3. Schilder
bb_37/49/51 Tafeln; Stark-Blitz-Schild HW-01, Nielson-Dachhaus-Schild HW-02, Gruber-Blitz-Ausleger HW-03, Notdienst-Aushang, Hausnummern 4/3/24.

## 4. Eigene Blöcke
Solarpanel-Set (Dach), Wärmepumpe außen, Kabeltrommel, Dachziegel-Stapel, Holzbalken-Lager, Abbund-Bock, Dachstuhl-Muster, Hausgeräte-Reihe (Fab), Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| HW-01 | `ls_block_schild_handwerk_*` (3 Logos, Austauschtextur), `_notdienst_aushang_*` | **A** |
| HW-02 | `ls_block_solarpanel_dach_*` (Modul, Reihe, Halterung; sauber/schmutzig/zerbrochen), `_waermepumpe_aussen_2x1`, `_wechselrichter_*`, `_kabeltrommel_*` | A |
| HW-03 | `ls_block_dachziegel_stapel_*`, `_dachlatten_stapel_*`, `_balken_lager_*`, `_abbund_bock_*`, `_dachstuhl_muster_*`, `_geruest_teile_*` | A |
| HW-04 | `ls_block_hausgeraete_ausstellung_*` (Waschmaschine, Herd, Kühlschrank Reihe), `_ladentheke_klein_*` | B |
| HW-05 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
