
# Bau-Blatt 33 – Gastro unterwegs und Molkerei (Burger-Grill „Route 47“, Imbiss Anatolia, Birkenhof-Molkerei)

Plan: `docs/poi_plaene/33_gastro_unterwegs_und_molkerei.md` · `Shop` (Gastro) / `Shop+Warehouse` · Burger-Grill **wiederholbar (5 Variationen)**, Imbiss und Molkerei einmalig. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]).

## 1. Lore
**[Lore 2.6, 5.1, 5.6]** Burger-Grill „Route 47“ (Drive-in, „Rast am Highway“, B47); Imbiss Anatolia, Aschendorf, Döner 5,50 €; Birkenhof-Molkerei, Birkenheim, Milch/Käse (Milch vom Birkenhof, Plan 02).

## 2. Aufbau
| Betrieb | Haus | Inhalt | Lampen |
|---|---|---|---|
| Burger-Grill | 12×8, Lot 28×20; Drive-in-Fenster 1×1 + Schiebeluke | Gastraum 6×6, Küche 5×5 (Fritteuse, Grill, Abzug), Stellplätze, Pylon; Variationen: quer, Winkel+Terrasse, Pavillon+Vordach, Containerlook, Eckgrill+Biergarten | je Raum, Pylon |
| Imbiss Anatolia | 8×6, Lot 10×10 | Grill-Theke, 3 Stehtische, Dönerspieß (Deko), Preistafel „Döner 5,50 €“; Straßenimbiss / Eckbude / Altbau | 2 + Leuchtschild |
| Molkerei | 14×10, Lot 24×18 | Annahme mit Milchtank-Rampe, Käserei 8×6 (Kessel 2×2), Kühllager, Hofverkauf 4×4; Hofmolkerei / mit Halle / Holz-Ziegel | je Raum, Hygieneleuchten |

## 3. Schilder
Pylon GR-01 „Route 47“ (Autobahn-/Highway-Optik), Drive-in-Menütafel GR-02, Preistafel „Döner 5,50 €“ GR-03, Molkerei-Schild + Milchkanne-Emblem GR-04, Hofverkaufs-Aushang.

## 4. Eigene Blöcke
Schiebeluke/Drive-in-Fenster, Containerlook-Wandset, Pavillon-Vordach, Terrassen-/Biergarten-Set, Lüftungshauben, Fliesen (MZ-08), Milchtank-Rampe, Kühlraumtür (SM-13), Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| GR-01 | `ls_block_pylon_route47_*`, `_drivein_menutafel_2x2`, `_preistafel_doener_1x1` (Austauschtextur) | **A** |
| GR-02 | `ls_block_drivein_fenster_1x1` (Schiebeluke Clip), `_drivein_theke_*`, `_gastro_kueche_*` (= AK-05) | A |
| GR-03 | `ls_block_containerwand_gastro_*` (Containerlook mit Fenster/Tür) | B |
| GR-04 | `ls_block_doenerspiess_deko_1x1`, `_grill_theke_*`, `_stehtisch_1x1`, `_biergarten_garnitur_*` | B |
| GR-05 | Molkerei: `_milchtank_rampe_*`, `_kaesekessel_2x2`, `_kaeseregal_*`, `_milchkannen_stapel_*`, `_kuehllager_tuer_*`, `_hofverkauf_stand_*` | A |
| GR-06 | Ruinen je Betrieb | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
