
# Bau-Blatt 24 – Praxen: Zahnarzt Dr. Weber (Lindenau) und Tierarzt Dr. Falkner (Birkenheim)

Plan: `docs/poi_plaene/24_praxen_zahnarzt_tierarzt.md` · `Shop` (+ `Shed` Tierarzt) · je einmalig · **Vollblock** · Regeln wie üblich, Zustände (§7). Teilt Apotheken-/Krankenhaus-Familie (23/07).

## 1. Lore
**[Lore 2.8, 5.3, bb_25]** Zahnarztpraxis Dr. Weber, Lindenstraße 14, Lindenau, 05341-3305, „Ihr Zahnarzt in der Rabenmark“, barrierefrei, Schmerzsprechstunde (ersetzt „Dr. Weiß“). Tierarzt Dr. Falkner, Birkenheim, keine Tafel.

## 2. Aufbau
**Zahnarzt:** barrierefrei, Rampe 1:6; Empfang/Warten 5×5, 2 Behandlung 4×4 (Behandlungsstuhl 1×1, Instrumentenschrank 1×2), Röntgen 3×3 (Bleitür), Labor 3×3, WC; Satteldach Überstand. Ausprägungen: Winkelbau; gerade + Vorbau; Praxis im EG Zweifamilienhaus.
**Tierarzt:** Praxis 10×8 (Empfang, Behandlung 4×5 mit Tisch 2×1, Labor 3×3), Stallanbau 8×5 (Boxen), Behandlungsstand im Hof, Holzfassade, Giebel zur Straße. Ausprägungen: Praxis vorn + Stall hinten; Winkel mit Hof; Praxis im Wohnhaus + Holzstall.
Lampen: je Raum, Behandlungsräume OP-Leuchte (Zahnarzt: Leuchtenarm am Stuhl), Boxen Stalllampe.

## 3. Schilder
bb_25 Tafel Zahnarzt, Praxisschild Messing PX-01 (Name austauschbar), Tierarzt-Schild PX-02 (Hundkopf/Tatze), Sprechzeiten-Aushang, Barrierefrei-Symbol, Hausnummer „14“.

## 4. Eigene Blöcke
Rampe + Handlauf, Praxistür Glas, Röntgen-Bleitür, Rinnen/Fallrohre, Klima, Stallbox-Blöcke (BH-07), Hoftor, Futtertrog, Zaun.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| PX-01 | `ls_block_schild_praxis_messing_1x1`, `_tierarzt_*`, `_sprechzeiten_aushang_1x1`, `_barrierefrei_1x1` | **A** |
| PX-02 | `ls_block_behandlungsstuhl_zahn_1x1`, `_op_leuchte_arm_1x1`, `_instrumentenschrank_1x2`, `_speibecken_1x1`, `_roentgengeraet_1x1` | A |
| PX-03 | `ls_block_blei_tuer_1x2`, `_rampe_handlauf_*` (1:6 Segmente) | A |
| PX-04 | `ls_block_behandlungstisch_tier_2x1`, `_waage_tier_1x1`, `_kaefig_stapel_1x1`, `_hundeboxen_*` | B |
| PX-05 | Warteraum-Set: Stuhlreihe 1,00, Zeitschriftenständer, Garderobe, Anmeldetresen | B |
| PX-06 | Ruine: Wandloch Behandlungsraum, Anbau eingestürzt | A |
Tierarzt-Stall teilt BH-07/ST-01. Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
