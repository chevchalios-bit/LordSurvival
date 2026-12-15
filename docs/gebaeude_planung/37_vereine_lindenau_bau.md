
# Bau-Blatt 37 – Lindenau: Fahrschule Wendt, Schützenverein 1888, Sportplatz

Plan: `docs/poi_plaene/37_vereine_lindenau.md` · je einmalig; BuildingKinds Büro/Vereinsheim [Offen: POI-Designer]. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). Sportplatz-Sammelstelle ist nicht das TSV-Stadion (74).

## 1. Lore
**[Lore 2.4, 5.6, 2.9]** Fahrschule Wendt (Klasse B, C, CE); Schützenverein Lindenau 1888 (nur Name, **kein Waffenlager belegt**); Sportplatz Lindenau (Evakuierungs-Sammelpunkt, später zum Bahnhof verlegt).

## 2. Aufbau
**Fahrschule** Büro 9×8, Schulungsraum 6×5 (Stuhlreihen 1,00), Anmeldung, Archiv, Übungsplatz (Textur-Markierung). **Schützenheim** 12×8, Schankraum, Schießstand-Anbau 14×4 (Deko), Pokalvitrine, Fahnenmast. **Sportplatz** Rasen (Textur), Umkleide 10×6, Flutlichtmast, Tribünenbank, Evakuierungs-Spuren (Absperrband, Feldbetten, Zelte). Lampen je Raum, Flutlicht.

## 3. Schilder
Fahrschulschild (L-Schild-Emblem) FS-01, Vereinsschild „Schützenverein Lindenau 1888“ SV-01, Sportplatz-Eingangsschild SP-01, Notfall-Sammelstelle-Tafel (Lore bb, verwittert), Hausnummern.

## 4. Eigene Blöcke
Flutlichtmast, Tribünenbank, Fahnenmast, Pokalvitrine, Zaun Sportplatz, Tor, Ball-Fangzaun, Zelt-/Feldbett-Set (BF-08), Absperrband.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| VE-01 | `ls_block_schild_fahrschule_l_*`, `_schild_verein_1888_2x1`, `_sportplatz_eingang_3x1` | A |
| VE-02 | `ls_block_flutlichtmast_12m_*` (intakt/geneigt/gefallen), `_tribuenenbank_*`, `_ballfangzaun_*`, `_tor_fussball_*`, `_umkleide_bank_*`, `_spind_reihe_*` | **A** |
| VE-03 | `ls_block_pokalvitrine_1x2`, `_scheibenwand_deko_*`, `_schiessstand_bahn_deko_*` (keine Waffen), `_vereinsfahne_*` | B |
| VE-04 | `ls_block_schulungsraum_tafel_*`, `_stuhlreihe_*`, `_verkehrsschild_lehr_*` | B |
| VE-05 | Ruinen / Sammelstelle-Zustand (Zelte, Absperrband, Feldbetten = BF-08) | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
