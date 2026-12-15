
# Bau-Blatt 52 – Rettungsbund (RRB) und Heli-Pad am Rabenmark-Klinikum

Plan: `docs/poi_plaene/52_rettungsdienst_und_heli_pad.md` · Rettungswache **wiederholbar (5)** [Offen: BuildingKind Rettungswache], Heli-Pad einmalig (Bodenplatz/Dachlandeplatz) · Nähe Klinikum (07b) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_58, bb_24]** Rabenmärker Rettungsbund RRB, Wachen Kaltenbach & Birkenheim, Rettungsdienst 112, Emblem Lebensstern mit Äskulapstab und Rabenflügel, Blaugrün/Rettungsrot (kein rotes Kreuz). Rabenmark-Klinikum: 24h Notaufnahme, Chirurgie, Heli-Pad, 05341/2400. **[Offen]** Klinikum = Kreiskrankenhaus? Lord: zwei Häuser (Clinic/Hospital).

## 2. Aufbau
Wache 14×10: Fahrzeughalle 8×8 (Tor 4×4, 2 Stellplätze), Aufenthalt, Bereitschaft 2 Betten, Sanitätslager, Desinfektion; Variationen: Hauptstraße / Winkel / Anbau Gerätehaus / Dorfwache Holz-Putz / Neubau 90er Glas. Heli-Pad 12×12 mit H-Markierung (Textur), Windsack, Randbefeuerung, Zufahrtsweg; Dachlandeplatz auf Bettenhaus [Plan]. Lampen je Raum, Pad-Befeuerung.

## 3. Schilder
Emblem Lebensstern RB-01, „Notaufnahme“-Wegweiser, „Landeplatz“-Schild, Wache-Schild Blaugrün, Hausnummer.

## 4. Eigene Blöcke
Sektionaltor 4×4, Windsack, Pad-Befeuerung (Leuchtenfamilie), Rettungsliege-Rampe, Dachlandeplatz-Rand.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| RB-01 | `ls_block_emblem_rettungsbund_lebensstern_2x2`, `_wegweiser_notaufnahme_*`, `_schild_landeplatz_*` | **A** |
| RB-02 | `ls_block_heli_pad_12x12_*` (Boden, Rand, H-Markierung als Decal, Zustände verwittert/Riss), `_windsack_*`, `_pad_befeuerung_*` | A |
| RB-03 | `ls_block_rettungswache_halle_wand_*`, `_desinfektion_*`, `_bereitschaft_bett_*` (Fab) | B |
| RB-04 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
