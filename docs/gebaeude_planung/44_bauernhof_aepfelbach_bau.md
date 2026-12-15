
# Bau-Blatt 44 – Bauernhof Äpfelbach (K8 bei Birkenheim)

Plan: `docs/poi_plaene/44_bauernhof_aepfelbach.md` · `Farmhouse+Barn(+Shed)` · **wiederholbar (5)** · baut auf Blatt 02 (Birkenhof) und 49 auf. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 8.1, bb_53]** Obst- und Bauernhof Familie Äpfelbach, K8 bei Birkenheim, 05341-5340; Streuobst, naturtrüber Apfelsaft, Hofladen; „Frisch vom Baum – aus der Rabenmark“, „Familienhof seit Generationen“; Loot Apfelkisten, Saftflaschen. Name nur an der K8; weitere Obsthöfe generisch.

## 2. Aufbau
Hof wie 02 + Streuobstwiese (Baumreihen), Mosterei-Schuppen mit Saftpresse, Apfelkisten-Stapel, Hofladen-Stand. Variationen: U-Hof mit Wiese; Streckhof mit Mosterei; Winkelhof mit Hofladen am Weg; kleiner Obsthof mit Scheune; Hof am Hang mit Stufenanbau. Lampen je Raum, Hof-Laterne.

## 3. Schilder
bb_53 Tafel, Hofladen-Schild „Frisch vom Baum“ AB-01, Apfel-Emblem, Preis-Kreidetafel, Wegweiser „Hofladen“ (K8), Hausnummer.

## 4. Eigene Blöcke
Rinnen/Regentonne, Scheunentor, Hofladen-Stand, Obstkisten, Mostpresse, Leiter, Streuobst-Leiter an Baum, Erntewagen, Fachwerk/Holzfassade (Plan 49).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| AB-A01 | `ls_block_schild_hofladen_*`, `_apfel_emblem_2x2`, `_wegweiser_hofladen_*` | **A** |
| AB-A02 | `ls_block_apfelkiste_stapel_*` (voll/leer/umgekippt), `_saftflaschen_regal_*`, `_mostpresse_2x2`, `_obstleiter_*`, `_erntewagen_*`, `_hofladen_stand_3x2` | A |
| AB-A03 | `ls_block_streuobst_baum_*` (Deko-Baum-Varianten, Stütze, Zaun) – ggf. Welt/Vegetation | B |
| AB-A04 | Ruinen (Mosterei, Scheune) | A |
Rest über BH-*/SC-*/WH-*.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
