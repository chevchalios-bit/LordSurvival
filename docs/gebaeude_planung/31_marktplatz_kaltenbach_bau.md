
# Bau-Blatt 31 – Marktplatz Kaltenbach (Pizzeria, Buchhandlung, Modehaus, Tonis Bar, Kino/Stadthalle, Tageblatt/Druckhaus)

Plan: `docs/poi_plaene/31_marktplatz_kaltenbach.md` · `Shop`/`Shop (Gastro)`/[Offen: Kino, Büro] · je einmalig · **Vollblock** · Häuserzeile Marktplatz 5/7/9 + Marktstraße; Marktplatz selbst plant der Stadtplaner (Brunnen, Pflaster). Regeln wie üblich, Zustände (§7). Nichts erfinden: Namen nur aus Lore.

## 1. Lore
**[Lore]** Pizzeria da Marco, Marktplatz 7, 05341-4420, bb_16 (Steinofen, Lieferservice, Mittagstisch 7,90 €); Buchhandlung am Markt, Marktplatz 5, bb_21 (seit 1972, Mo–Sa 9–18:30); Modehaus Engel, Fußgängerzone („Mode für die ganze Familie“); Tonis Bar, Marktstraße 12, 05341-2790, bb_47 (Kneipe seit 1998, Mi–So ab 18, Darts); Kino Lichtspiele Kaltenbach / Raben-Lichtspiele & Stadthalle (bb_80, 05341/4900, Weinrot/Gold, Filmrolle vor Vorhang mit Rabenflügel); Kaltenbacher Tageblatt (bb_22, seit 1949, Abo 05341-2400) vs. Rabenmärker Tageblatt, Druckhausstraße 6 (bb_76, seit 1948, 05341/2600, Creme/Schwarz/Rostrot, Rabe mit Feder über Zeitung). **[Offen]** Zeitungs-Namen/Alter; Kino = Raben-Lichtspiele (Vorschlag ja).

## 2. Aufbau (Vollblock, Altstadtstil: Putz/Klinker, Satteldach, Erker, Fachwerk-Elemente)
| Betrieb | Haus | Inhalt | Lampen |
|---|---|---|---|
| Pizzeria | Stadthaus 9×11, OG Wohnung | Gastraum 6×7 (Tische 1×1, Bänke), Steinofen 2×2 gemauert, Küche 4×5, Lieferstation, Hinterhof | je Raum, Pendel |
| Buchhandlung | Ladenhaus 9×10 | Regalwände 1×2×3, Tische, Kasse, Schreibwaren, Bestellbüro, OG Archiv | je Raum |
| Modehaus Engel | Kaufhaus 12×14, 2 Gesch. | EG Damen/Herren, OG Kinder, Treppe U, Umkleiden 2×2, Kassen, Puppen | Reihen |
| Tonis Bar | 8×10 + Keller | Theke Reihe 1,00, Dartwand, Bühne 3×3, Küche klein, Leuchtreklame aus | Stimmungslicht |
| Kino + Stadthalle | Kino 14×22 + Halle 28×18 (6 licht) | Foyer, Kasse/Kiosk, Saal mit ansteigenden Reihen, Vorführraum, Leinwand; Halle: Bühne 12×6 mit Vorhang, Bestuhlung/Messefläche, Foyer 10×8, Garderobe, Küche | Saal gedimmt, Bühnenscheinwerfer |
| Tageblatt/Druckhaus | Verlagshaus 12×10 (2 Gesch.) + Druckhalle 20×12 + Expedition mit Rampe | Redaktion, Archiv, Druckvorstufe, Rotationsmaschine Deko 8×3, Rollenlager | je Raum, Halle |
Je 3 Ausprägungen (Plan).

## 3. Schilder
Pizzeria: Ausleger „Pizzeria da Marco“ + Leuchtschild MP-01, Speisetafel (Kreide, 7,90 €); Buchhandlung: Ausleger Buch MP-02, „Seit 1972“; Modehaus: Fassadenschrift MP-03; Tonis Bar: Leuchtreklame (aus) MP-04, Bierwerbung-Schild; Kino: Leuchtfries „Lichtspiele“ MP-05, Plakatrahmen MP-06 (Filmplakate fiktiv, nicht real); Zeitung: Emblem Rabe+Feder MP-07, Zeitungskasten MP-08; bb_16/21/47/22 Tafeln; Hausnummern 5/7/12/6.

## 4. Eigene Blöcke
Ausleger-/Fassadenschild-Familie (austauschbare Textur), Markisen ✓, Schaufenster 2×2 ✓, Rinnen/Fallrohre, Erker/Gaube, Fachwerk (BK-12), Terrassen-Set Gastro (Tische/Sonnenschirm Deko), Hoftor, Lieferroller-Deko, Vordach Kino, Filmplakat-Rahmen, Theaterbühnen-Set, Schnürboden-Vorhang.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| MP-01 | `ls_block_schild_ausleger_gastro_*` (Pizzeria, Bar), `_leuchtschild_pizzeria_2x1`, `_speisetafel_kreide_1x1` | **A** |
| MP-02 | `ls_block_schild_ausleger_buch_1x1`, `_buchstaben_fassade_*` (Modehaus), `_leuchtreklame_bar_3x1` (aus/flackernd/zerbrochen) | A |
| MP-03 | `ls_block_steinofen_pizza_2x2` (gemauert, Zustände), `_gastro_tisch_*`, `_bank_3x1`, `_lieferstation_*`, `_moped_deko_*` (Modell) | A |
| MP-04 | `ls_block_kneipe_theke_*` (gerade, Ecke, Zapfsäule 1×1, Gläserregal, Hocker), `_dartwand_2x2`, `_buehne_3x3`, `_bierfass_stapel_*` | A |
| MP-05 | Kino: `_kinosessel_reihe_1x1` (ansteigend, 3 Zustände), `_leinwand_wand_*`, `_vorfuehrraum_projektor_1x1`, `_foyer_kasse_*`, `_kiosk_theke_*`, `_plakatrahmen_*`, `_leuchtfries_lichtspiele_4x1`, `_vordach_kino_*` | **A** |
| MP-06 | Stadthalle: `_buehne_12x6_*`, `_buehnenvorhang_*` (3 Zustände), `_scheinwerfer_traverse_*`, `_halle_stuhl_reihe_*`, `_garderobe_*`, `_halle_wand_vollblock_*` (6 licht) | A |
| MP-07 | Druckhaus: `_rotationsdruckmaschine_8x3_deko`, `_papierrolle_*`, `_rollenlager_*`, `_expedition_rampe_*`, `_zeitungskasten_1x1`, `_emblem_rabe_feder_2x2`, Druckerei-Schild | A |
| MP-08 | Buch/Mode: `_buecherregal_3x1x3` (3 Füllgrade), `_buechertisch_*`, `_kleiderstaender_*`, `_schaufensterpuppe_*` (3 Zustände), `_umkleide_kabine_*` | B |
| MP-09 | Terrasse Gastro: `_sonnenschirm_*`, `_terrassen_abgrenzung_*` (Blumenkübel/Zaun), `_heizpilz_1x1` | B |
| MP-10 | Fassaden-Altstadt: Putz/Klinker/Fachwerk-Wandset, Erker, Gesimse, Dachgauben (= HT-A01/04) | A |
| MP-11 | Ruine je Haus: Dach/Wände offen, Schaufenster zerstört | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
