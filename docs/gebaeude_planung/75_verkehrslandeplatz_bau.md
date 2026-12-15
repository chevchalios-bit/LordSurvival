
# Bau-Blatt 75 – Verkehrslandeplatz Rabenmark (Aschendorfer Feld)

Plan: `docs/poi_plaene/75_verkehrslandeplatz_rabenmark.md` · [Offen: Kind Flugplatz] · einmalig · **Vollblock** (Gebäude) · Piste = Geländetextur · Flugzeuge nur nach Freigabe · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore]** Graspiste 08/26, Segelflugschule & Verein, Rundflüge, Hangar & Tankstelle, Flugbetrieb Sa & So, Funk 122,800, 05341/8200, Himmelblau/Orange, Emblem Flugzeug mit Rabenschwingen über Windsack. Pistenlänge nicht in der Lore [Offen].

## 2. Aufbau
Graspiste ca. 600×30 (Textur), Windsack-Mast, Tower/Vereinshaus 12×8 (2 Gesch., Aussichtsraum), Flugschule 8×6, Hangar 30×20 (Tor bis 12×5, Abweichung begründet), Tankstelle (AvGas) klein, Parkplatz. Variationen: Gruppe an der Piste / Hangar+Tower im Winkel / am Pistenende. Lampen: Tower, Hangar, Befeuerung (aus).

## 3. Schilder
Emblem Flugzeug/Rabe/Windsack VL-01, Schild „Verkehrslandeplatz Rabenmark“ VL-02, Pistenkennzeichen 08/26 VL-03 (Decal), Flugbetrieb-Aushang (Sa & So), Funkfrequenz-Tafel.

## 4. Eigene Blöcke
Hangartor-Set (große Spannweite, Schiebetor), Windsack, Tower-Aufbau, Pistenlichter-Set, Rollweg-Markierung, AvGas-Zapfsäule (P4), Segelflug-Schleppseil-Deko, Flugzeugpark-Bremsklötze.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| VL-01 | `ls_block_emblem_flugplatz_*`, `_schild_landeplatz_*`, `_pistenkennzeichen_decal_*` (08/26), `_flugbetrieb_aushang_*` | **A** |
| VL-02 | `ls_block_hangar_wand_vollblock_*`, `_hangar_schiebetor_12x5` (Clip), `_hangar_binder_*` (30 m Spannweite; BM-04 teilen) | **A** |
| VL-03 | `ls_block_windsack_mast_*` (3 Zustände), `_tower_aufbau_*`, `_pistenlicht_*`, `_rollweg_decal_*`, `_avgas_saeule_*` | A |
| VL-04 | `ls_block_flugzeug_unterstand_*`, `_segelflug_winde_deko_*`, `_flugzeug_bremsklotz_*` (Flugzeuge: Modelle nach Freigabe) | B |
| VL-05 | Ruinen: Hangar eingestürzt | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
