
# Bau-Blatt 50 – Polizeiinspektion Rabenmark (Hauptwache Kaltenbach, Außenposten Lindenau)

Plan: `docs/poi_plaene/50_polizeiinspektion_rabenmark.md` · `Police` · Hauptwache einmalig, Außenposten einmalig; Justiz-Nachbarn 69/70 (S15-Abstand) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_56, bb_73]** „Sicherheit im Landkreis“, Notruf 110, 05341/110-0, Funkrufname „Rabe“, Kennzeichen RBM-PL, Dunkelblau/Silbergrau, achtzackiger Silberstern mit Raben-Schild (kein Original-Polizeiwappen). Aushang „Sperrgebiet Krähenau – Betreten verboten“ (2.9). **[Offen]** Lage Rathausstraße/Marktplatz.

## 2. Aufbau
Wache 22×12, 2 Gesch.: Bürgerempfang mit Tresen (Reihe 1,00), Wachraum, Funkraum, Vernehmung 3×4; OG Büros, Umkleide, Ruheraum; Gewahrsam im Anbau (2–4 Zellen 2×3, Gittertür), Fahrzeughalle 12×8 (Tor 4×3), Hof mit Zaun/Schranke, Funkmast/Antennen. Variationen: L mit Hof / Langbau mit Halle im Kopf / U mit Innenhof. Außenposten 10×8 (Empfang, Büro, 1 Zelle, Stellplatz Tor 4×3). Lampen je Raum, Zellen vergittert, Blaulicht-Leuchte am Tor.

## 3. Schilder
Wachenschild mit Silberstern PO-01 (Austausch, kein Originalwappen), „Notruf 110“-Tafel, Aushang Sperrgebiet Krähenau, Hausnummer, Parkverbot-Schilder.

## 4. Eigene Blöcke
Zellentür/Gittertür (Clips), Gittermaterial, Schranke, Funkmast-Aufsatz, Fahrzeughalle-Tor, Rinnen, Tresen-Set (Reihe 1,00), Absperrgitter, Poller.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| PO-01 | `ls_block_schild_polizei_stern_*`, `_notruf_110_*`, `_aushang_sperrgebiet_kraehenau_1x1` (Lore-Wortlaut) | **A** |
| PO-02 | `ls_block_zelle_tuer_gitter_1x2` (Clip), `_zelle_pritsche_1x2`, `_zelle_wc_1x1`, `_zellenwand_gitter_*` | **A** |
| PO-03 | `ls_block_tresen_polizei_*` (Reihe 1,00, Glasscheibe), `_wachpult_*`, `_funkpult_*`, `_vernehmung_tisch_*` (Fab) | A |
| PO-04 | `ls_block_schranke_hof_*` (Clip), `_zaun_hof_hoch_*`, `_poller_*`, `_blaulicht_leuchte_*` | B |
| PO-05 | `ls_block_antenne_dach_*`, `_funkmast_wache_*` | B |
| PO-06 | Ruinen: Zellen aufgebrochen, Halle eingestürzt | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
