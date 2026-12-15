
# Bau-Blatt 60 – Kreisbank Rabenmark – Hauptstelle und Filialen

Plan: `docs/poi_plaene/60_kreisbank_rabenmark.md` · `BankBranch` · Hauptstelle einmalig, Filiale **wiederholbar (5)** · teilt Blatt 25 (BN-*) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_61]** Kreisbank Rabenmark: Hauptstelle Marktplatz 1 Kaltenbach, 05341/6100, „Regional · Sicher · Persönlich“, Tannengrün/Goldocker, Emblem Tanne über Rabe; Filialen Lindenau & Birkenheim. Marktplatz 1 neben Kreissparkasse (25, nicht direkt nebeneinander).

## 2. Aufbau
Hauptstelle 14×10, 3 Gesch.: EG Schalterhalle (Reihe 1,00, Geldautomat-Nische), Beratung, Tresorraum 3×3; OG Büros. Variationen: Stadtpalais mit Eckturm / Eckhaus Rundbogen / Glasbau 90er. Filiale 8×8: Schalterraum, Beratung, Automat, kleiner Tresor; Dorf-Satteldach / Flachbau Vordach / EG Wohnhaus / Eckfiliale / Pultdach. Lampen je Raum.

## 3. Schilder
Emblem Tanne über Rabe KB-01, Fassadenschrift „Kreisbank Rabenmark“ (Tannengrün/Gold) KB-02, Geldautomat-Schild, Öffnungszeiten, Hausnummer.

## 4. Eigene Blöcke
Tresortür (BN-*), Schalterglas, Geldautomat-Block, Eckturm-Set, Rundbogen-Set, Glasfassade, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| KB-01 | `ls_block_emblem_kreisbank_tanne_rabe_2x2`, `_fassadenschrift_kreisbank_4x1`, `_geldautomat_schild_*` | **A** |
| KB-02 | Tresor/Schalter/Automat aus Blatt 25 (BN-01..15) wiederverwenden, nur Farbe Tannengrün/Gold per Material | A |
| KB-03 | `ls_block_eckturm_*`, `_rundbogen_portal_*`, `_glasfassade_90er_*` | B |
| KB-04 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
