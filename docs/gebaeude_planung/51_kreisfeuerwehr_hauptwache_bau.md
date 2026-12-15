
# Bau-Blatt 51 – Kreisfeuerwehr Rabenmark – Hauptwache Kaltenbach

Plan: `docs/poi_plaene/51_kreisfeuerwehr_hauptwache_kaltenbach.md` · `FireStation` · einmalig · baut auf Blatt 04 (Gerätehaus Lindenau) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_57, bb_29]** „Retten · Löschen · Bergen · Schützen“, Notruf 112, Funk „Florian Rabenmark“, „Freiwillige Feuerwehr – Mach mit!“, Kennzeichen RBM-FW, Emblem Helm vor Flammen mit gekreuzten Äxten. **[Offen]** Zentrale: Hauptwache Kaltenbach = Verwaltung, Gerätehaus Lindenau = Löschzug.

## 2. Aufbau
Wache 24×14 mit 3 Toren 4×4/5×4 (Fahrzeughalle), Wachraum, Funkzentrale 5×4, Schlauchturm, Atemschutzwerkstatt, Umkleide, OG Schulung/Ruheräume, Übungshof. Variationen: Langbau mit Mittelturm / L aus Hallen- und Verwaltungsflügel / Wache mit Innenhof und Übungsturm. Lampen je Raum, Hallenleuchten, Alarm-Blinkleuchte.

## 3. Schilder
Emblem Helm/Flammen/Äxte FW-01, „Notruf 112“-Tafel, Aufschrift „Freiwillige Feuerwehr – Mach mit!“ FW-02, Hausnummer, Hydrantenschild.

## 4. Eigene Blöcke
Sektionaltore 4×4/5×4 (Clips), Schlauchturm-Set, Hydrant/Wasserentnahme, Übungsturm-Set, Stangenrutsche, Spind-Reihe, Rinnen, Alarmleuchte.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| FW-H01 | `ls_block_emblem_feuerwehr_2x2`, `_schild_ff_mitmachen_3x1`, `_notruf_112_*` (Teil FW-01 aus Blatt 04 wiederverwenden) | **A** |
| FW-H02 | `ls_block_schlauchturm_*` (Segment, Haken, Schlauch), `_uebungsturm_*`, `_stangenrutsche_*`, `_atemschutz_regal_*` | A |
| FW-H03 | `ls_block_alarmleuchte_*`, `_hydrant_*`, `_wasserentnahme_*` | B |
| FW-H04 | Ruinen: Tor verbogen, Halle offen | A |

Rest über Blatt 04 (FW-01..22).

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
