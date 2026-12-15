
# Bau-Blatt 71 – Radio Rabenmark 94,7 – Funkhaus & Sendemast

Plan: `docs/poi_plaene/71_radio_rabenmark_funkhaus.md` · `Shop`/`Shed` [Offen: Kind Funkhaus] · einmalig · **Vollblock** · Mast 30–40 Blöcke [Plan] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_74]** „Die Stimme des Landkreises“, UKW 94,7, Nachrichten, Verkehr, Wetter & Hochwasser, Hörertelefon 05341/9470, Anthrazit/Orange, Emblem Funkmast mit Schallwellen und Rabenkopf. [Offen] Sendemast Kaltenbach vs. Funkmast Krähenau (41).

## 2. Aufbau
Funkhaus 20×12, 2 Gesch.: Studio A 6×5 mit Glasscheibe zur Regie, Studio B, Technikraum 6×5, Redaktion, Musikarchiv (Regale 1×2), Empfang; Notstromhaus 4×4; Zaun. Sendemast Stahlgitter 4×4-Fuß, Höhe 30–40, Abspannseile, Warnleuchten, Blitzableiter. Variationen: am Mast / L mit Mast im Winkel / Studio-Anbau. Lampen: „ON AIR“-Lampe, Studios gedimmt, Warnleuchten.

## 3. Schilder
Emblem Mast/Schallwellen/Rabe RA-01, Senderschild „Radio Rabenmark 94,7“ RA-02, „ON AIR“-Leuchtschild RA-03, Frequenzanzeige, Hausnummer.

## 4. Eigene Blöcke
Gittermast (FK-02), Antennenträger, Abspannseile, Glasscheibe Regie, Schallschutz-Paneele (WJ-06), Notstrom (FK-02), Zaun.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| RA-01 | `ls_block_emblem_radio_mast_rabe_2x2`, `_schild_radio_947_*`, `_onair_leuchte_1x1` (an/aus/zerbrochen) | **A** |
| RA-02 | `ls_block_sendemast_gitter_*` (30–40 Höhe: Segmente aus FK-02, Abspannung, Warnleuchten) | **A** |
| RA-03 | `ls_block_studio_mischpult_2x1`, `_mikrofon_arm_*`, `_regie_scheibe_*`, `_plattenspieler_*`, `_musikarchiv_regal_*`, `_sendetechnik_rack_*` | A |
| RA-04 | Ruinen: Mast gebrochen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
