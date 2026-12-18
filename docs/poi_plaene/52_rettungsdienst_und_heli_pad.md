# 52 – Rabenmärker Rettungsbund (RRB) und Heli-Pad am Rabenmark-Klinikum

**Häufigkeit:** je Betrieb im Abschnitt (Wiederholbar / Einmalig) · Regel: Master v19 S19

Quelle: `_billboards\LORE_FIRMEN_MARKEN.md`, Abschnitt „Ergänzung Phase 3 (bb_56–bb_70)“ (Stand 12.12.2026, 18:14). Eigene Emblem-Dateien: `billboards_w2/embleme/<tafel>_emblem.png` (Lore). Heli-Pad ergänzt Datei 07 (Kreiskrankenhaus = Rabenmark-Klinikum Kaltenbach).

Gemeinsame Pflichten (README): 1-m-Raster, Geschoss 4 Blöcke (3 licht + 1), Öffnungen aus ganzen Blöcken, Möbelraster, 3 Zustände (Intakt/Zerstört/Völlig zerstört), Haustechnik §7 (nur freigegebene Modelle), ebenes Grundstück mit Böschung (S18), Tür/Zufahrt zur Straße (S4), ab ls-gen-3.1. Master v19 S19.

## Rabenmärker Rettungsbund (RRB) – Rettungswache (Typ) – Kaltenbach und Birkenheim
**Häufigkeit:** Wiederholbar (mehrfach pro Welt, mind. 4–5 Bau-Variationen) · **BuildingKind:** FireStation (Variante Rettungswache) [Offen: eigene Art „Rettungswache“] · **Lot [Plan]:** 18×14 · **Tafel:** bb_58

**[Lore]**
- Rettungswachen Kaltenbach & Birkenheim, Rettungsdienst 112; Emblem: Lebensstern mit Äskulapstab und Rabenflügel (Blaugrün/Rettungsrot, kein rotes Kreuz).

**[Plan]**
- Wache 14×10: Fahrzeughalle 8×8 (Tor 4×4, 2 Stellplätze), Aufenthalt, Bereitschaftsraum 2 Betten, Lager Sanitätsmaterial, Desinfektion; Emblem (Lebensstern/Äskulap/Rabenflügel) als Schriftblock an der Halle, Farben Blaugrün/Rettungsrot.
- Name nur Kaltenbach/Birkenheim; weitere Wachen generisch.

**Bau-Variationen (Wiederholbar, mind. 4–5)**
1. Wache an der Hauptstraße, Halle seitlich
2. Wache im Winkel mit Ausfahrt an der Ecke
3. Wache im Anbau eines Gerätehauses
4. Dorfwache im Holz-/Putzhaus mit Vordach
5. Neubau 90er: Flachdach, Glasfront, Halle rückwärtig

**Zustände [Plan]:** Intakt: Inventar wie am letzten Dienst-/Öffnungstag, verblasste Aushänge; Zerstört: Dach/Wände teils offen, Fenster kaputt; Völlig zerstört: Sockel, Fundament, Schutt.
**Gameplay [Plan]:** POI nach Lore-Rolle; Loot- und Gegnerprofil legt der Game Designer fest [Offen].
**[Offen]:** Kind „Rettungswache“ nicht im Enum (POI-Designer).

---

## Heli-Pad Rabenmark-Klinikum – Kaltenbach an der B47
**Häufigkeit:** Einmalig (Wahrzeichen, max. 1× pro Welt) · **BuildingKind:** Hospital (Zusatzmodul zu Datei 07) · **Lot [Plan]:** 16×16 · **Tafel:** bb_58

**[Lore]**
- Rabenmark-Klinikum Kaltenbach: 24h Notaufnahme, Chirurgie, Heli-Pad, Tel. 05341 / 2400 (bb_58, vgl. bb_24).

**[Plan]**
- Landeplatz 12×12 als Boden-Landeplatz mit „H“-Markierung (Textur), Windsack, Randbefeuerung, Zufahrtsweg zur Notaufnahme; Alternative: Dachlandeplatz auf dem Klinikum (Dach tragfähig [Plan]). Helikopter nur nach Freigabe, sonst nur Platz.
- Einbindung in Datei 07 als Zusatz.

**Ausprägungen (1 Bauform je Welt, aus 3 Seeds gewählt)**
1. Bodenlandeplatz neben der Notaufnahme
2. Dachlandeplatz auf dem Bettenhaus
3. Landeplatz am Rand des Parkplatzes

**Zustände [Plan]:** Intakt: Inventar wie am letzten Dienst-/Öffnungstag, verblasste Aushänge; Zerstört: Dach/Wände teils offen, Fenster kaputt; Völlig zerstört: Sockel, Fundament, Schutt.
**Gameplay [Plan]:** POI nach Lore-Rolle; Loot- und Gegnerprofil legt der Game Designer fest [Offen].
**[Offen]:** Ob Rabenmark-Klinikum und Kreiskrankenhaus dasselbe Haus sind, sagt die Lore nicht („vgl. bb_24“). Vorschlag: ein Haus, Schild nennt beide Namen. Telefon 05341 / 2400 gibt es auch beim Tageblatt (Abo-Service).
