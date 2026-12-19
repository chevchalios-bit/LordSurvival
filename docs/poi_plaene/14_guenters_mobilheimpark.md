# 14 – Günters Mobilheimpark (Am Waldrand bei Birkenheim)

**Häufigkeit:** Einmalig (Wahrzeichen, max. 1× pro Welt) · Regel: Master v19 S19

**BuildingKind:** `Hut` (Mobilheime/Verwalterhütte) + `Shelter` (Waschhaus/Unterstand) als **Weiler-Gruppe** (Master 01a „Häusergruppen 2–6 Hauptgebäude“) · **Lot [Plan]:** 52×38, Stellplätze eben mit weicher Böschung · ls-gen-3.1

## 1. Lore [belegt]
- Günters Mobilheimpark, **Am Waldrand bei Birkenheim**, 05341-9920. Dauerstellplätze, Ferien-Mobilheime, Strom & Wasser. Betreiber **Günter**. „Ruhig wohnen im Grünen“. **Heute stehen dort verlassene Mobilheime (Loot: Konserven, Werkzeug).** Tafel bb_46 (Gerüst holz), „Am Waldrand bei Birkenheim · Rabenmark“ (8.1).
- Straße „Am Waldrand“ ist ein Straßenname (7); Hotel Waldblick liegt in Birkenheim, Am Waldrand 1 (anderer Betrieb).

## 2. Planung [abgeleitet]
**Alle Mobilheime als Blockbau (keine Fertigmodelle), schlicht, 3 Typen:**
| Gebäude | Kind | Maß | Höhe/Dach |
|---|---|---|---|
| Mobilheim Typ A (klein) | Hut | 4×9 | 3 licht (kleiner Wohnraum ≥3 licht), Pultdach/Tonnendach Blech |
| Mobilheim Typ B (mit Vorbau) | Hut | 4×11 + Terrasse 3×4 | 3 licht, flaches Satteldach |
| Mobilheim Typ C (Doppelmodul) | Hut | 6×11 | 3 licht, Satteldach, Veranda |
| Verwalter-/Rezeptionshütte (Günter) | Hut | 6×5 | 4 licht, Satteldach, Vordach |
| Waschhaus/Sanitär | Shelter | 5×8 | 3–4, Pultdach |
| Geräteschuppen / Stromverteiler | Shelter | 3×3 | 3, Pultdach |
- **6–10 Stellplätze** an Kieswegen (Geländetextur), je Stellplatz ebener Platz mit weicher Böschung, Strom-/Wasser-Anschlusskästen (`7 Zähler-/Anschlusskästen, nur freigegebene Modelle), Briefkasten, Hecke/Zaun.
- **Mobilheim innen (Typ A 4×9):** Wohn-/Küchenzeile (Reihe 1,00: Unterschrank, Spüle, Herd, Kühlschrank 1×2) ~4×3, Sofa klein 2×1, Esstisch 2×1, Stühle; Schlafkabine 4×3 (Doppelbett 2×2 oder 2 Einzelbetten 1×2, Schrank 1×2); Bad 2×3 (WC, Waschbecken, Dusche); kein Durchgangszimmer. Mindestgrößen `8` (Schlafzimmer ≥3×3 passt bei 4×3).
- **Rezeptionshütte:** Schreibtisch 2×1, Schlüsselbrett, Karte der Stellplätze (Deko), Verleihwerkzeug-Regal, Kühlschrank.
- **Außen:** Fahrweg zur Straße „Am Waldrand“ (Geländetextur), Eingangsschild/Wegweiser („Ruhig wohnen im Grünen“ [Lore], übermalt/verblasst), Wäscheleine, Grill, Gartenstühle, Gasflasche, Müllcontainer, Waldrand-Bäume, Unterholz; Solar (teils, jeder 4.), Sat; Dachrinnen/Fallrohre mit Regentonnen; nie Anbauten vor Fenstern/Türen.

## 3. Zustände (je Mobilheim und Park)
- **Intakt/verlassen:** Möbel stehen, Konserven in Schränken [Lore-Loot], Werkzeug im Schuppen, Koffer, Gartenstühle, Vorhänge.
- **Zerstört:** Dacheinbrüche, Türen fehlen, Wandlöcher im Blech, Schutt, umgestürzte Hütte.
- **Völlig zerstört:** Fundamentplatten/Betonstreifen, Wasseranschluss-Reste, Blechteile.

## 4. Ausprägungen (Wahrzeichen: 1 Park je Welt, Stellplatzanordnung aus 3 Seeds; Mobilheim-Typen wiederholbar, 5 Typen)
**Parkanordnung (Seed):** Reihe entlang Waldweg; Hufeisen um Rasenplatz; zwei Reihen mit Mittelweg und Waschhaus am Ende.
**Mobilheim-Typen (wiederholbar innerhalb des Parks, nie zwei gleiche nebeneinander):**
| Typ | Maß | Dach | Besonderheit |
|---|---|---|---|
| A klein | 4×9 | Pultdach/Tonnendach Blech | Einzelkabine, kleine Küchenzeile |
| B mit Vorbau | 4×11 + Terrasse 3×4 | flaches Satteldach | Holzterrasse mit Geländer |
| C Doppelmodul | 6×11 | Satteldach | Veranda, zwei Schlafkabinen |
| D mit Carport | 4×10 + Carport 3×6 | Tonnendach, Holzpfosten | Eingang seitlich über Carport |
| E Ferien-Mobilheim | 4×10 + Vorzelt-Konstruktion (Blech) | Pultdach | Eingang am Giebelende, Gartenmöbel-Deko |
Die Typen D und E ergänzen die oben genannten A–C.

## 5. Gameplay [Plan]
Loot-POI (Konserven, Werkzeug; Lore), niedrige bis mittlere Stufe, Waldrand-Atmosphäre. Viele kleine Einzelgebäude → Zombie-Art `camper` (Bauer-3-Liste „camper“). Bunkerzugang nicht belegt.

## 6. Regel-Check / Offen
Mobilheime sind kein Standardprojekt in der Doku: Typ-Dateien im Poi-Ordner nötig; Gruppenmechanik ähnlich Hof.cs [Offen: Welt-Designer meldet neue Gruppen-Art]. Camping Krähenwald ist ein anderer Ort (Backlog).
