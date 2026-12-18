# 18 – Bahnhof Kaltenbach (Regionalbahn RB 47 – eingestellt)

**Häufigkeit:** Einmalig (Wahrzeichen, max. 1× pro Welt) · Regel: Master v19 S19

**BuildingKind:** **keine passende Art** (Enum: House, Farmhouse, Barn, Shed, Church, Shop, Workshop, FireStation, CityBlock, Hut, RestStop, Warehouse, GasStation, Supermarket, Police, School, Hospital, Prison, MilitaryBase, BunkerTop, Stable, Shelter). **Vorschlag:** neue Art `Station` (nur anhängen, nur der POI-Designer vergibt) · **Lot [Plan]:** 46×22 am Ortsrand an der Strecke · ls-gen-3.1+

## 1. Lore [belegt]
- Kaltenbach (Kreisstadt): Typische Orte u. a. **Bahnhof**, Bahnhofstraße. **Bahn:** Regionalbahn **RB 47 (eingestellt)** (1). Straße Bahnhofstraße (Farben Kessler, Anker Versicherung Nr. 11, Elektro Gruber Nr. 24).
- **Notfall-Sammelstelle Bahnhof Kaltenbach** (bb_32, 5.5): „Die Sammelstelle Sportplatz Lindenau (2.9) wurde später zum Bahnhof verlegt.“ Schild „Notfall-Sammelstelle Bahnhof Kaltenbach →“ (7). Tafel „Evakuierung Sammelpunkt Sportplatz Lindenau“ (2.9).
- Birkenheim hat „Am Bahndamm“ (Fuchs Brennstoffe, Am Bahndamm 3).
- **Nicht belegt:** Gleisaufbau, Lokschuppen, Zeitplan, Zugfahrzeuge.

## 2. Planung [abgeleitet]
**Ziel: Zielbild „Bahnhof am Ortsrand an Strecke“ (Z24, Stadtplanung).**
| Teil | Maß | Höhe | Dach |
|---|---|---|---|
| Empfangsgebäude (Ziegel, Putz) | 16×9 | EG 4 licht (+1), OG Dienstwohnung 4 | Satteldach mit Gauben, Schornstein |
| Bahnsteigdach | 30×5 | 4 licht am Rand ≥2,20 | Blech auf Stahlstützen |
| Bahnsteig(e) | 40×4 | eben | Geländetextur/Blöcke |
| Güterschuppen | 12×6 | 4 | Pultdach, Tor 3×3 |
| Fußgängerunterführung/Steg [Plan] | 6×3 | – | – |
| Fahrradunterstand | 8×3 | – | Pultdach |
- **Empfangsgebäude EG:** Schalterhalle (Schalter-Theke Reihe 1,00, Fahrkartenautomat 1×2 H 2), Wartesaal (Bänke 2×1, Parkbank-Raster), Kiosk-Ecke (optional), Gepäckraum, WC, Dienstraum; Treppe zur Dienstwohnung (Flur, Schlafzimmer, Küche, Bad). Fahrplan-Aushang, Uhr, Wegweiser.
- **Sammelstelle-Zustand:** Absperrband, Zelte/Pavillon (Deko), Feldbetten (1×2), Wasserkanister, Gepäckberge, Plakate „Notfall-Sammelstelle“ [Lore-Text], Hinweis auf Radio Rabenmark 94,7 [Lore].
- **Gleise:** Straßen sind Geländetextur; für Gleisbett gibt es in der Doku **keine** Regel → [Offen] (Geländetextur/Decal oder Blöcke); Weichen/Signale als Deko nur nach Asset-Freigabe.
- **Außen:** Vorplatz mit Taxi-/Bushaltestelle, Fahrradständer, Laternen, Bänke, Müll, Bewuchs auf Gleisbett, Graffiti (Stil der Lore, z. B. „KEINE HILFE KOMMT“ [Lore 2.9]). Haustechnik: Rinnen/Fallrohre, Außenleuchten, Antenne, Uhr, Lautsprecher (Deko), Blitzableiter möglich.

## 3. Zustände
- **Intakt (Sammelstelle fluchtartig verlassen):** Zelte aufgebaut, Koffer, Bahnsteigbänke, Fahrpläne, 1 umgekippter Rollwagen.
- **Zerstört:** Bahnsteigdach teils eingestürzt, Fenster zerbrochen, Zelte zerrissen, Wandlöcher.
- **Völlig zerstört:** Bahnsteigkante, Dachstützen, Grundmauern des Empfangsgebäudes.

## 4. Ausprägungen (Wahrzeichen: pro Welt wird eine dieser Bauformen aus dem Seed gewählt): Bahnhof an Streckenseite links; spiegelverkehrt; Haltepunkt ohne Empfangsgebäude (nur Dach, Wartehalle) für kleine Orte (Lore: RB 47 hielt in mehreren Orten ist **nicht** belegt → nur als Vorschlag).

## 5. Gameplay [Plan]
Zentraler Erzähl-Anker (Sammelstelle, Evakuierung), Zombie-Art nicht belegt („reisender“ als Vorschlag), mittlere Dichte, Endraum Gepäckraum/Büro. Verbindet Lore Radio/Behörden mit Spielwelt.

## 6. Regel-Check / Offen
**Neue Art [Offen]:** POI-Designer muss `BuildingKind` vergeben und im Welt-/Stadtplan lagern (Bahnhof Ortsrand an Strecke). Gleis/Strecken-Technik nicht dokumentiert. Bis dahin nicht baubar.


## 7. Nachtrag Phase 3 (Lore-Ergänzung 12.12.2026, 18:14; Master S19)
**[Lore]** Rabenmark-Bahn (RMB), „Im Stundentakt durchs Tal“, Hauptbahnhof Kaltenbach, RB 47 Kaltenbach – Lindenau – Aschendorf, Auskunft 05341 / 4747, Anthrazit/Weinrot/Creme (bb_60). Postamt Kaltenbach: Bahnhofstraße 2 (bb_70). Busbahnhof Kaltenbach (RVB, Phase 3).
**[Plan]** Farbwelt, Emblem und Fahrplanaushänge: Datei 56; Güterschuppen und Haltepunkte ebenfalls 56; Postamt 59; Busbahnhof 55.
**[Offen]** Telefon 05341 / 4747 gleich Autohaus Böhmer.
