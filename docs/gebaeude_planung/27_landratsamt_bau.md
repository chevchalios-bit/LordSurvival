
# Bau-Blatt 27 – Landratsamt / Kreishaus Kaltenbach (Rathausstraße / Kreisplatz 1)

Plan: `docs/poi_plaene/27_landratsamt_kaltenbach.md` · `CityBlock` (Verwaltungsbau) [Offen: BuildingKind `Amt`, POI-Designer] · einmalig · **Vollblock** · Regeln wie üblich, Zustände (§7).

## 1. Lore
**[Lore 6, 2.4, 2.9, bb_59, bb_77]** Kaltenbach Kreisstadt; Landratsamt an der Rathausstraße; Plakat „Landkreis Rabenmark – Aufschwung Rabenmark 2030“; Gesundheitsamt-Aushang „Bei Fieber und Bissverletzungen: Notaufnahme meiden – 05341-112“; Kreis-Krisenstab im Kreishaus; Kreishaus & Bürgeramt, Kreisplatz 1, Kfz-Zulassung, Mo–Fr 8–12, 05341/1000, Marineblau/Gold, Säulenportal mit Rabe. **[Offen]** Adresse Kreisplatz 1 vs. Rathausstraße; Planer-Vorschlag: ein Gebäude.

## 2. Aufbau (Vollblock)
Verwaltungsbau 24×12, 3 Geschosse + UG-Archiv, Ziegel/Putz, Walmdach, Mittelrisalit, Haupteingang Doppeltür 2×2 mit Freitreppe, Säulenportal, Flure 3 breit, Büroreihen 4×4, Sitzungssaal 8×6 (Krisenstab-Raum mit Lagetisch/Funkraum), Bürgeramt EG (Zulassung, Meldewesen, Pass, Wartebereich 1,00-Reihen, Ordnungsamt als Abteilung). Fahnenmast, Wappen am Giebel (Rabe auf Grün über drei Wellen). Ausprägungen: Rechteckbau Risalit; L-Bau mit Innenhof; Altbau + 90er-Anbau.
Lampen: je Raum, Flure Reihe, Sitzungssaal Pendel, Treppenhaus. Außen: Vorplatz Kreisplatz, Fahnen, Poller, Kfz-Zulassung-Stellplätze.

## 3. Schilder
Amtsschild „Landratsamt“ LA-01 + „Kreishaus & Bürgeramt“ LA-02 (Marineblau/Gold), Wappen LA-03, Öffnungszeiten „Mo–Fr 8–12 Uhr“, Plakat „Aufschwung Rabenmark 2030“ (bb), Gesundheitsamt-Aushang (Wortlaut Lore), Wegweiser Abteilungen, Hausnummer „1“.

## 4. Eigene Blöcke
Säulenportal-Set, Freitreppe breit, Risalit-Giebel, Mansard/Walm-Dach, Fahnenmast, Rinnen/Fallrohre (Gebäudehöhe), Blitzableiter, Heizungsschornstein, Klima, Wappenrelief, Messingtürgriffe, Laternen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| LA-01 | `ls_block_schild_amt_gross_4x1` (Austauschtextur), `_kreishaus_3x1`, `_oeffnungszeiten_1x1`, `_abteilung_wegweiser_1x1` | **A** |
| LA-02 | `ls_block_wappen_rabe_relief_2x2` (Rabe auf Grün/Wellen), `_emblem_saeulenportal_rabe_2x2` | A |
| LA-03 | `ls_block_saeulenportal_*` (Säule, Gebälk, Giebel, Freitreppe 6 br.) | **A** |
| LA-04 | `ls_block_amt_wand_vollblock_*` (Ziegel/Putz, Gesims, Risalit, Rundbogenfenster 2×3, Sockel) | A |
| LA-05 | `ls_block_fahnenmast_*` (Fahne intakt/zerrissen), `_vorplatz_poller_*` | B |
| LA-06 | `ls_block_buergeramt_schalter_*` (Reihe 1,00, Glasscheibe, Ticketautomat 1×2), `_wartebank_reihe_*`, `_kennzeichenpraegung_deko_*` | A |
| LA-07 | `ls_block_krisenstab_lagetisch_3x2`, `_wandkarte_sammelpunkte_3x2`, `_funkraum_regal_*` (Deko-Modelle/Fab) | B |
| LA-08 | `ls_block_plakat_aufschwung_2030_*`, `_aushang_gesundheitsamt_1x1` (Lore-Wortlaut) | A |
| LA-09 | Ruine: Dach/Wände teils offen, Fenster kaputt, Säulenportal eingestürzt | A |
Archiv-/Büromöbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
