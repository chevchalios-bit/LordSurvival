
# Bau-Blatt 74 – TSV Rabenmark 1924: Stadion am Rabenbach und Kreishalle Kaltenbach

Plan: `docs/poi_plaene/74_tsv_rabenmark_stadion_kreishalle.md` · [Offen: Kinds Stadion/Halle] · einmalig · **Vollblock** (Gebäude) · nicht gleich Sportplatz Lindenau (37) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore]** Stadion: Fußball, Leichtathletik, Handball, Heimspiel Sonntag 14 Uhr, 05341/1924 (gleich Schachtanlage 66, [Offen]), Tannengrün/Weiß, Emblem Rabe mit Fußball im Lorbeerkranz. Kreishalle: siehe Plan 74.

## 2. Aufbau
Spielfeld 105×68 (Textur), Laufbahn, Haupttribüne 40×8 mit Dach (Sitzreihen 1,00), Gegengerade Stehstufen, 4 Flutlichtmasten, Vereinsheim 16×10 (Kantine, Umkleide, Geschäftsstelle), Kassenhäuschen, Zaun. Kreishalle (Mehrzweck/Handball): Halle ~40×24 (6 licht), Tribüne, Foyer, Umkleiden. Variationen Stadion: Tribüne an Straße / parallel Bach / Vereinsheim im Eck. Lampen: Flutlicht, Halle, Kantine.

## 3. Schilder
Emblem Rabe/Fußball/Lorbeer TS-01, „Stadion am Rabenbach“ TS-02, Spielplan-Tafel (Sonntag 14 Uhr) TS-03, Kreishalle-Schild, Kassenpreise.

## 4. Eigene Blöcke
Tribüne-Set (Stufen, Sitze, Dach), Flutlicht (VE-02), Zaun, Turnhallen-Set (SC-S04), Anzeigetafel, Kassenhaus, Banden.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| TS-01 | `ls_block_emblem_tsv_*`, `_schild_stadion_*`, `_spielplan_tafel_*`, `_anzeigetafel_*` (3 Zustände) | A |
| TS-02 | `ls_block_tribuene_stufe_*`, `_tribuene_sitz_*` (Schale, 3 Farben, kaputt), `_tribuene_dach_*`, `_stehstufe_*`, `_bande_*`, `_tor_fussball_*` (VE-02) | **A** |
| TS-03 | `ls_block_laufbahn_decal_*`, `_flutlichtmast_*` (VE-02), `_kassenhaus_stadion_*` | B |
| TS-04 | `ls_block_kreishalle_wand_vollblock_*`, `_hallen_tribuene_*`, `_handballtor_*`, `_hallenboden_*` | A |
| TS-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
