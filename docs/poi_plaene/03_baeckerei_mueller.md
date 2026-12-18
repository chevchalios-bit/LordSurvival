# 03 – Bäckerei & Café Müller (Kaltenbach, Kirchgasse 3; Filiale Birkenheim)

**Häufigkeit:** Wiederholbar (mehrfach pro Welt, mind. 4–5 Bau-Variationen) · Regel: Master v19 S19, S15

**BuildingKind:** `Shop` (Gewerbe, Bauer 2) · **Lot [Plan]:** 9×13 (Laden 8–12×10–14) · ls-gen-3.1

## 1. Lore [belegt]
- Bäckerei & Café Müller, Kirchgasse 3, Kaltenbach, **Filiale Birkenheim**, seit 1928, Kaffee to go ab 6 Uhr (2.6). Tafel bb_15, Gerüst holz, „Filiale Birkenheim · Rabenmark“.
- Kirchgasse ist eine Kaltenbacher Straße (Kirche St. Jakob, Kirchplatz 1, liegt in der Nähe: gleiche Altstadtlage, siehe Datei 05). Birkenheim: Hauptstraße mit Supermarkt/Bäckerei-Filiale (Typische Orte).

## 2. Planung [abgeleitet]
**Variante A – Kaltenbach (zweigeschossiges Stadthaus):** Fassade zur Straße, Erker oder Vordach, Gesims, Schild „seit 1928“ (Lore), Kaffeefenster.
| Raum EG (Geschoss 4: 3 licht + 1) | Maß | Fenster/Tür | Möbel (Zellen) |
|---|---|---|---|
| Verkauf | 6×5 | Schaufenster-Band 3×1×1, Tür 1×2 | Theke 4 Module 1×1 (Reihe 1,00), Brotregal 2×1 H 2, Vitrine 1×1, Kasse 1×1 |
| Café | 4×5 | 2 Fenster | 3 Tische 1×1, 1 Tisch 2×1, 8 Stühle 1×1 |
| Backstube | 5×4 | 1 Fenster, Hoftür 1×2 | Backofen 1×1 (+Wandofen), Teigtisch 2×1, Spüle 1×1, Mehlregal 1×1 H 2 |
| Lager/Kühl | 3×3 | – | Kühlschrank 1×1 H 2, Regale 1,00 |
| Personal-WC | 2×2 | Fenster/Lüftung | WC 1×1, Waschbecken 1×1 |
| Flur/Treppe | 1–2 breit | – | U-Treppe 2+2 zum OG |
- **OG (Wohnung):** Flur, Küche, Wohnzimmer, Elternschlafzimmer 3×4 (Doppelbett 2×2, Schrank), Bad 2×3; Dachboden oder Gaube. Jede Tür von beiden Seiten erreichbar.
- **Außen:** Satteldach mit Überstand + Gaube, Ziegelschornstein (Backofen-Abzug, nie vor Fenstern/Tür), Sockel, Zäunchen/Hoftor hinten, Mülltonnen, Lieferanteneingang, Klimagerät (hinten), Dachrinnen. Kein Kamin am Schaufenster.
**Variante B – Filiale Birkenheim (eingeschossig):** 8×9, Flachdach/Pultdach, Verkauf 5×4, Backstube 4×4, Lager, WC, Parkplatz klein; **Variante C:** Eckhaus mit Café-Vorbau (Veranda/Terrasse mit 3 Tischen).

## 3. Zustände
- **Intakt:** Gebäck-Auslagen (Deko), Kaffeetassen, Backbleche, Kasse offen, umgekippter Stuhl, Mehlsäcke; Fenster teils vernagelt.
- **Zerstört:** Schaufenster zerbrochen, Theke umgekippt, Decke über Backstube eingebrochen, Ruß am Ofen.
- **Völlig zerstört:** Grundmauern, Ofenruine, Schornsteinstumpf.

## 4. Varianten (Wiederholbar: 5 Bau-Variationen, ab ls-gen-3.1)
| Var | Baukörper | Dach/Fassade | Besonderheit |
|---|---|---|---|
| V1 Stadthaus | 9×13, EG Laden + Backstube, OG Wohnung | Satteldach mit Gaube, Putz + Holz, Schornstein links | Kaffeefenster zur Straße |
| V2 Spiegelung | wie V1 gespiegelt, Erker rechts, Eingang rechts | Walmdach, Ziegelsockel | Hoftor links |
| V3 Filiale | eingeschossig 8×9, Verkauf 5×4 + Backstube 4×4 | Flachdach, Putz + Blechgesims | kleiner Parkplatz, Backshop-Theke |
| V4 Eckhaus mit Café-Vorbau | L-Form, Café mit Terrasse 3×4 + Vordach | Pultdach über Vorbau | Eingang diagonal an der Ecke |
| V5 Dorfbäckerei | Dorfhaus mit Hofbackstube im Anbau, Giebel zur Straße | Holz, Satteldach, Schornstein am Anbau | Hoftor, Mehlsilo-Deko, kein Café |
Namen der Lore stehen nur am Lore-Ort; weitere Exemplare tragen generische Namen im Lore-Stil. Pflicht nach S15: nie identisch in direkter Nachbarschaft, Mindestabstand im Generator.

## 5. Gameplay [Plan]
Beutetabelle `baeckerei` existiert (Game Designer PR #48); Zombie-Art `verkäufer/kunde`. Wohnung im OG als Schläfer-Ort (Master „Schläfer im Obergeschoss“). Orientierungspunkt im Ortskern. Kaffee to go ab 6 Uhr ist nur Lore-Text (Schild/Öffnungszeit), kein Spielsystem.

## 6. Regel-Check / Offen
OG-Grundriss `8` (2 Schlafzimmer nur ab ca. 8×10 m; hier 9×13 → OG: Eltern + Kind + Bad + Flur wenn Fläche reicht). Backofen als Holzofen-/Wandofen-Block (1×1).
