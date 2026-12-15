# Bau-Blatt 07 – Kreiskrankenhaus / Rabenmark-Klinikum Kaltenbach

Plan: `docs/poi_plaene/07_kreiskrankenhaus_kaltenbach.md` + Plan 52 (RRB, Heli-Pad) · `Hospital` · **einmalig**, 3 Ausprägungen · Großbau (Bauer 3) · Leistung Liste P kritisch · Lampe je Raum, Schilder, eigene Blöcke vor Fab.

## Lore und Schilder
**[Lore 5.3, bb_24 / bb_58]** Kreiskrankenhaus Kaltenbach (Phase 3: Rabenmark-Klinikum, 24 h Notaufnahme, Chirurgie, Heli-Pad), B47 Ausfahrt Kaltenbach-Nord, Zentrale 05341-9000 bzw. 2400; Blutspendedienst; „Hier wurden die ersten Bissopfer eingeliefert.“ Gerüst bb_24 **monopol**. Gesundheitsamt-Tafel „Bei Fieber und Bissverletzungen: Notaufnahme meiden – 05341-112“. **[Entschieden, Lord 15.12. 09:32 „Jeweils verschieden“]** Es gibt **zwei Häuser**: (A) **Kreiskrankenhaus Kaltenbach** (B47 Ausfahrt Kaltenbach-Nord, Zentrale 05341-9000, bb_24, Blutspendedienst, „erste Bissopfer“) und (B) **Rabenmark-Klinikum Kaltenbach** (Kaltenbach an der B47, 24 h Notaufnahme, Chirurgie, Heli-Pad, Tel. 05341/2400, bb_58, Rettungsdienst RRB, Plan 52). Beide **einmalig**, je 3 Ausprägungen, **nie nahe beieinander** (S15; Stadtplaner: verschiedene Seiten von Kaltenbach). Unterschied: (A) ältere Bauweise, Haupttrakt + Querflügel, Blutspende, Kesselhaus; (B) modernerer Bau, Chirurgietrakt im OG, Heli-Pad-Fläche, RRB-Rettungswache angebaut, mehr Glas. Fehlliste gilt für beide; KH-15 (Heli-Pad) nur (B), KH-08 (Blutspende) nur (A), Notaufnahme-Schilder in beiden mit je eigenem Namen und Emblem.
Schilder: bb_24 + bb_58 an der B47-Zufahrt; Wegweiser „Notaufnahme“, „Blutspende“, „Besucher“ KH-01; Fassadenschrift „Kreiskrankenhaus Kaltenbach“; Notaufnahme-Leuchtschild (aus) KH-02; Gesundheitsamt-Tafel KH-03; Etagenübersicht-Tafel in der Halle KH-04; Hausnummer.

## Raumprogramm und Lampen
Haupttrakt 36×12 (EG + 2 OG, je 4), Querflügel 14×12, Eingangsbau 8×6, Technikbau 8×8 mit Schornstein, Notaufnahme-Vordach 6×8, Keller (Technik/Archiv). Lampen: Flure Leuchtstoffbänder alle 4 m, jedes Zimmer 1–2 (Patientenzimmer 1 + Nachttischlampe), OP-Lampe (OP 1), Notaufnahme-Behandlungsräume 2, Halle Pendel, Treppenhäuser 1 je Etage, Technik/Keller 1–2 je Raum; Notbeleuchtung (grün, aus).

## Eigene Blöcke (Pflicht-Einsatz)
Automatik-Schiebetür 2×2 ✓, Doppeltür ✓, Innentür ✓, Sicherheits-/Bunkertüren ✓ (Technik, Leichenkeller), Fenster Drehkipp/Schiebe ✓, Außenjalousie ✓, Klima-Gruppen ✓ (Flachdach), Lüftung ✓ + Lüftungskanal, Solar ✓, Blitzableiter, Wartungsklappe ✓, Treppe Stahl ✓, Gitterrost-Steg ✓, Geländer ✓, Rohre ✓, Trafo ✓, Wasserwerk-Schieber ✓ (Technik), Müllcontainer ✓, Laderampe ✓, Bushaltestelle ✓, Parkschein ✓, Leitplanke ✓, Gerüst monopol ✓.

## Fehlliste
| Nr | Block | Hinweis |
|---|---|---|
| KH-01 | `ls_block_wegweiser_klinik_*` (Pfeile, Piktogramme, Textur austauschbar), `_aussen_pfosten` | **A** |
| KH-02 | `ls_block_notaufnahme_leuchtschild_2x1` | A |
| KH-03 | `ls_block_tafel_gesundheitsamt_2x1` | A |
| KH-04 | `ls_block_etagenplan_tafel_1x1`, `_zimmer_nummer_1x1` | A |
| KH-05 | `ls_block_kh_bett_1x2` (Krankenbett ✓ Sketchfab roh → Eigenbau-Wunsch), `_nachttisch_1x1`, `_infusionsstaender_1x1`, `_bettvorhang_*` (Sketchfab) , `_monitor_1x1`, `_rollstuhl_1x1`, `_trage_1x2` | A |
| KH-06 | `ls_block_op_tisch_1x2`, `_op_lampe_decke_2x2`, `_instrumententisch_1x1`, `_narkose_wagen_1x1`, `_hygieneschleuse_*` | A |
| KH-07 | `ls_block_roentgen_geraet_2x2`, `_ct_ring_3x3` (Plan: Röntgen/Labor), `_labor_tisch_2x1`, `_zentrifuge_1x1`, `_kuehlschrank_labor_1x2` | B |
| KH-08 | `ls_block_blutspende_liege_1x2`, `_blutbeutel_ständer`, `_kuehlschrank_blut_1x2` | A (Lore) |
| KH-09 | `ls_block_empfang_theke_gerade_1x1`, `_ecke`, `_ende`, `_triage_tafel`, `_wartebank_3x1`, `_cafeteria_theke_*`, `_automat_getraenke_1x2` | A |
| KH-10 | `ls_block_aufzug_tuer_2x2` (animiert), `_aufzug_schacht_*`, `_kabine_2x2` (Plan: Aufzugsschacht, „Aufzug nicht belegt“ → Planer: nur Schacht + Tür, nicht begehbar) | B |
| KH-11 | `ls_block_krankenhaus_fassade_*` (Fensterband 1×1 ×n, Gesims, Sockel, Vordach Stahl/Glas P1+W14, Rampe, Attika) | **A** |
| KH-12 | `ls_block_flur_handlauf_wand_*`, `_flur_schiebetuer_brandschutz_2x2`, `_notausgang_tuer_1x2` + Schild | A |
| KH-13 | `ls_block_technik_kessel_2x2`, `_kamin_schornstein_4x4x12` (Ziegel), `_schaltschrank_1x2` ✓ Basis, `_notstromaggregat_2x1` | B |
| KH-14 | `ls_block_leichenkeller_kuehlfach_2x2` (Plan: Leichenkeller-Zugang) | B |
| KH-15 | `ls_block_krankenwagen_zufahrt_markierung` Decals, `_poller_*`, `_heli_pad_markierung_8x8` (nur Plan 52, Lore: Heli-Pad) | B |
| KH-16 | Ruine: Dacheinbrüche, ausgebrannter Flügel (Ruß), Betonskelett, Schornsteinstumpf | A |
| KH-17 | Streugut: Akten, Infusionsbeutel, Rollstuhl umgekippt, Zettel (Textfragmente nur Lore-Vokabular) | C |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
