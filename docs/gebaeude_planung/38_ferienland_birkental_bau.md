
# Bau-Blatt 38 – Ferienland Birkental (verlassener Freizeitpark, Birkenheim)

Plan: `docs/poi_plaene/38_ferienland_birkental.md` · `CityBlock` [Offen: Art Freizeitpark], Lot 80×60 · einmalig. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). Abgrenzung: Therme/Freizeitpark Lindenau (63) ist ein anderer Betrieb.

## 1. Lore
**[Lore 2.8, 7, 9, bb_05]** Freizeitpark, heute verlassen; braunes Wegweiserschild „Ferienland Birkental“; Plakat bb_05 „Erholung in der Rabenmark“ (verblasst) mit Graffiti „DIE TOTEN LEBEN!“ (2.9: „THE DEAD ARE ALIVE!“). Grundriss/Fahrgeschäfte Lore-frei → [Plan].

## 2. Aufbau (Vollblock, Fahrgeschäfte als Strukturen)
Eingangsgebäude 12×8 (Kassenhäuschen, Drehkreuze), Karussell-Plattform 10×10 mit Dach, Riesenrad-Gerüst [Offen: Höhe, Planer-Vorschlag 18 m], Wasserbahn als Becken (leer/halb), Imbissbuden 4×4, Maskottchen-Statue (Motiv [Offen]), Parkplatz (Textur). Ausprägungen: Eingang vorn + Halbkreis; seitlich + Hauptweg; Wasserbahn in Mitte. Lampen: Kassen, Imbiss, Lampenketten (Birnen sichtbar).

## 3. Schilder
Wegweiser braun touristisch FL-01, Eingangsschild „Ferienland Birkental“ (Buchstabenblöcke, verwittert) FL-02, Graffiti „DIE TOTEN LEBEN!“ FL-03, Plakat bb_05, Preistafel Eintritt, Fahrgeschäft-Schilder (Mindestgröße), Lageplan-Tafel.

## 4. Eigene Blöcke
Drehkreuz, Kassenhaus, Karussell-Set (Plattform, Dach, Pferde, Stangen), Riesenrad-Gerüst-Set (Speiche, Gondel, Nabe), Wasserbahn-Set (Rinne, Boot, Kasten), Achterbahn-Schienen-Set (optional), Imbissbude, Maskottchen-Statue, Lampenkette, Zaun/Tor, Wegpoller.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| FL-01 | `ls_block_schild_wegweiser_braun_touristisch_*`, `_ferienland_eingang_buchstaben_*`, `_graffiti_tote_leben_3x1` (Block/Decal 3 Zustände), `_lageplan_tafel_2x2` | **A** |
| FL-02 | `ls_block_drehkreuz_1x1`, `_kassenhaeuschen_2x2`, `_eintritt_preistafel_*` | A |
| FL-03 | Karussell: `_karussell_plattform_*`, `_karussell_dach_*`, `_karussell_pferd_*` (3 Zustände, abgebrochen), `_karussell_stange_*` | **A** |
| FL-04 | Riesenrad: `_riesenrad_nabe_*`, `_speiche_*`, `_gondel_*` (intakt/abgestürzt), `_stuetze_*` (Höhe 18 m: Block-Bauer meldet Machbarkeit/Statik-Ersatz) | **A** |
| FL-05 | Wasserbahn: `_wasserbahn_rinne_*`, `_boot_*`, `_becken_*` (leer/Brackwasser) | B |
| FL-06 | `ls_block_imbissbude_4x4_*`, `_maskottchen_statue_2x2x4` (Motiv [Offen]), `_lampenkette_*`, `_ballonstand_*`, `_schiessbude_deko_*` | B |
| FL-07 | Ruinen: Karussell eingestürzt, Riesenrad geneigt, Zaunbruch | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
