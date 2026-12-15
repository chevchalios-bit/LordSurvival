
# Bau-Blatt 21 – Autohaus Seidel (Lindenau)

Plan: `docs/poi_plaene/21_autohaus_seidel.md` · `Shop` + `Workshop` · einmalig · **Vollblock** · Abgrenzung: Böhmer (12) Showroom, Rabenmark (78) Kaltenbach, Seidel klein, schlicht. Regeln wie üblich.

## 1. Lore
**[Lore 2.7, 5.6]** Gebrauchtwagen, „0 % Finanzierung“, kleiner Konkurrent von Böhmer; keine Tafel, keine Adresse (Lindenau).

## 2. Aufbau
Verkaufsraum 12×8 (Glasfront), Büro 4×4, Werkstattanbau 10×8 mit Tor 4×3, Freifläche mit Wimpelketten, Zaun mit Lücke, Satteldach schlicht. Ausprägungen: Verkauf vorn + Werkstatt rechts; Winkel mit Freifläche; Ladenbau an der Straße + Werkstatt hinten.
| Raum | Lampe |
|---|---|
| Verkauf | 3 (Deckenschiene) |
| Büro | 1 + Tischlampe |
| Werkstatt | 2 Hallenleuchten |
| WC | 1 |

## 3. Schilder
Banner/Fensterfolie „0 % Finanzierung“ SE-01, Preisschilder-Ständer SE-02 (Windschutzscheiben-Zettel), Fassadenschrift „Autohaus Seidel“ (Name aus Lore), Wimpelkette.

## 4. Eigene Blöcke
Werkstatt-Rolltor 4×3 (P2), Schaufensterfront, Wimpelketten-Block, Preisstand, Hebebühne-Deko (aus P5), Rinnen, Außenleuchte, Zaun mit Lücke ✓.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| SE-01 | `ls_block_banner_finanzierung_3x1`, `_fensterfolie_0prozent_2x2` | A |
| SE-02 | `ls_block_preisschild_auto_1x1`, `_preisstaender_1x1` | B |
| SE-03 | `ls_block_wimpelkette_*` (3 Farbvarianten, zerrissen) | B |
| SE-04 | `ls_block_stellflaeche_decal_*` (Linien, Ölfleck) | B |
| SE-05 | Verkaufsraum-Schiene: `_glasfront_*`, `_beratungstisch_*`, `_schluesselbrett_1x1` | B |
| SE-06 | Ruine: Glasfront kaputt, Werkstattdach offen | A |
Teilt Werkstatt-Ausstattung P5, Tore P2. Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
