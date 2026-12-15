
# Bau-Blatt 48 – GaLaBau Click & Clack und Gerüstbau Falk

Plan: `docs/poi_plaene/48_galabau_click_clack_geruestbau_falk.md` · GaLaBau einmalig, Gerüstbau Falk **wiederholbar (5)**. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 10, 2.2, bb_55]** GaLaBau Click & Clack, Gewerbegebiet Lindenau, „Erst klick, dann klack – fertig ist der Garten.“, Emblem Spaten + Heckenschere vor Eiche, Moosgrün/Bronze (Nummer frei ergänzt, kennzeichnen). Gerüstbau Falk, Birkenheim, rot-weiße Gerüstplanen.

## 2. Aufbau
GaLaBau: Halle 14×9, Büro 6×4, Pflastersteinlager, Maschinenunterstand, Pflanzenanzucht (Gewächshaus-Set GC-01), Emblem am Tor. Falk: Lagerhalle 14×8, Gerüstteile-Stapel mit rot-weißen Planen, Büro 5×4, Fahrzeugplatz; 5 Variationen. Lampen je Raum, Halle.

## 3. Schilder
Click-&-Clack-Emblem (Spaten, Schere, Eiche) GB-01, Torschild, Falk-Schild mit rot-weißer Plane GB-02, Hausnummern.

## 4. Eigene Blöcke
Gerüst-Set (SO-02), rot-weiße Plane (Block, 3 Zustände), Pflastersteinpaletten, Rüttelplatte-Deko, Heckenschere-Deko, Anzuchttisch, Betriebshof-Familie (GP).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| GB-01 | `ls_block_emblem_galabau_2x2`, `_schild_gerüstbau_falk_*`, `_torschild_*` | **A** |
| GB-02 | `ls_block_geruest_stapel_*` (Rohre, Böden, Stützen; geordnet/umgestürzt), `_plane_rot_weiss_*` (3 Zustände) | A |
| GB-03 | `ls_block_pflaster_palette_*` (3 Steinsorten), `_ruettelplatte_deko_1x1`, `_anzuchttisch_*`, `_heckenscheren_wand_*` | B |
| GB-04 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
