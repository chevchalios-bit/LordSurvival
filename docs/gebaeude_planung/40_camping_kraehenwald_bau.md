
# Bau-Blatt 40 – Camping Krähenwald (Krähenau)

Plan: `docs/poi_plaene/40_camping_kraehenwald.md` · `Hut/Shelter` [Offen: Art Campingplatz] · einmalig, Lot 60×44. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). Nie nahe Naturcamping 64 (S15).

## 1. Lore
**[Lore 2.8, 5.6, 7]** Camping Krähenwald (Wohnmobile, Angeln), braunes Hinweisschild; zweiter Platz Rabenbach-Aue (64). Standortangabe „B47 vs. L312“ [Offen].

## 2. Aufbau
Rezeption 10×6 mit Kiosk, Sanitärgebäude 8×5, Stellplätze (Textur) mit Wohnwagen/Wohnmobilen (Modelle nach Freigabe), Angelsteg am Teich (Holz), Lagerfeuerstelle. Ausprägungen: Waldrand; am Teich; um Zufahrtsschleife. Lampen je Raum, Pfostenlaternen am Weg, Sanitär Wandlampen.

## 3. Schilder
Braunes Hinweisschild „Camping Krähenwald“ CK-01, Platzregeln-Tafel CK-02, Stellplatznummern (= MH-01), Kiosk-Schild, Angelverbot-/Angelschein-Schild.

## 4. Eigene Blöcke
Holzsteg-Set (Steg, Geländer, Poller), Rezeption-Theke, Sanitärkabinen (MH-06), Schranke, Feuerstelle, Zeltplatz-Deko, Anschlusssäulen (MH-07), Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| CK-01 | `ls_block_schild_camping_braun_*`, `_platzregeln_tafel_2x2`, `_angel_hinweis_1x1` | **A** |
| CK-02 | `ls_block_holzsteg_*` (Segment, Ende, Treppe, Geländer, Poller; intakt/morsch/eingebrochen), `_boot_ruder_*` | A |
| CK-03 | `ls_block_schranke_einfahrt_*` (Clip), `_rezeption_kiosk_*`, `_feuerstelle_ring_*`, `_holzstapel_*`, `_zelt_*` (3 Typen, zerrissen) | B |
| CK-04 | `ls_block_wohnmobil_vorzelt_*`, `_campingstuhl_*`, `_tisch_klapp_*` (Deko) | C |
| CK-05 | Ruinen / Sanitär verfallen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
