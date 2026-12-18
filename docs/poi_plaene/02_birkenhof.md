# 02 – Birkenhof (Hofladen & Bauernhof, Familie Brandt)

**Häufigkeit:** Wiederholbar (mehrfach pro Welt, mind. 4–5 Bau-Variationen) · Regel: Master v19 S19, S15

**BuildingKind:** `Farmhouse` + `Barn` + `Shed` + `Stable` (Hofgruppe, `Hof.cs`, 3 Anordnungen 44×34, Hof-Slots 10×8) · **Lot:** Hof 44×34 · **Bauer:** Bauer 1 (ländlich), Haus nach Musterhaus-Körper

## 1. Lore [belegt]
- Birkenhof – Hofladen & Bauernhof (Familie Brandt), Birkenheim, Feldweg 2 (5.1). Frische Eier, Kartoffeln, Hofmilch, Hausmacher Wurst, Selbstbedienung rund um die Uhr, **seit 1903**. Liefert Milch an die Birkenhof-Molkerei (Birkenheim). Tafel bb_19, Gerüst holz, „Birkenheim (Rabenmark)“.
- Birkenheim: Dorf, Landwirtschaft, Ausflugsziel. Konkurrent Agrarhandel Grünfeld (Birkenheim).
- Ergänzend: Bauernhof Äpfelbach an der K8 bei Birkenheim (Obst, Apfelsaft, Hofladen, bb_53), siehe Variante.

## 2. Planung [abgeleitet]
**Hof (Hofgruppe, Zaun mit Tor 4 m, Zufahrt vom Feldweg):**
| Gebäude | Kind | Maß | Geschoss/Dach |
|---|---|---|---|
| Wohnhaus | Farmhouse | ca. 10×9, Veranda ganze Front, Anbau | 2 Geschosse à 4 Blöcke, Satteldach, Giebel zur Straße, Ziegelschornstein, Gauben |
| Scheune | Barn | ca. 14×10 | Tenne + Heuboden, Scheunentor 4×3/5×3, Satteldach |
| Stall | Stable | ca. 12×7 | Milchkannen-Rampe, Pultdach/Satteldach |
| Hofladen | Shed | 5×4 | Pultdach, Selbstbedienung (24 h) |
| Remise/Unterstand | Shelter | 6×4 | offen, Pultdach |

**Wohnhaus-Grundriss (Muster `8, Musterhaus-Körper):**
- EG: Diele (1–2 breit) mit U-Treppe 2+2 und Podest · Wohnküche mit Kamin (Feuerzelle 1×1×1, Kaminwand frei von Fenstern/Türen) · Stube · Bad/WC · Hintertür zum Hof (Stufe).
- OG: Flur mit Treppenaustritt (≥1 m frei) · Elternschlafzimmer ≥3×4 (Doppelbett 2×2, 2 Nachttische, Schrank 1×2) · Kinderzimmer ≥2,5×3 · Bad ≥2×2,5. Jedes Zimmer eigene Tür und Fenster; keine Durchgangszimmer.
- Jahreszahl **„1903“** im Giebel (aus der Lore) als Schriftblock/Schild.
**Hofladen (Shed 5×4):** Regale 1,00 (Bücherregal-Raster), Kühltruhe/Kühlschrank 1×1 H 2, Eierstiege, Kartoffelkisten (1×1), Wurstvitrine, Schild „Selbstbedienung rund um die Uhr“, Kasse **nicht** besetzt (SB). Strom: Zählerkasten außen.
**Scheune:** Tor 5×3 (Flügel außen, 2 Zellen frei davor), Heuballen (Deko), Leiter zum Heuboden (Brüstung), Werkbank 2×2.
**Stall [Plan, aus „Hofmilch“ abgeleitet, nicht ausdrücklich Lore]:** Boxen, Milchkannen/Milchtank, Tür 1×2 (Stalltür).
**Außen:** Hofzaun (Musterhaus-Zaunpool lz_8_6_x, Eckstücke `lze_8`, Pfosten auf Boden ≤2 cm), Hoftor, Briefkasten, Regentonne am Fallrohr, Holzstapel (nicht vor Fenstern), Windrad auf Mast mit Fundament (Außenbereich), Solar auf Süddach (nur teils), Klima 0–2. Hof/Zufahrt eben, Rest weiche Böschung; Hofboden als Geländetextur.

## 3. Zustände
- **Intakt:** Eier-/Kartoffelkisten gefüllt, Milchkannen am Stall, Wäsche, umgekippter Stuhl auf Veranda, Koffer im Flur, Traktor/Wagen **nur mit freigegebenem Modell**.
- **Zerstört:** Scheunendach eingebrochen, Tor aus den Angeln, Hofladen umgestürzt, Zaunlücken, Wandlöcher am Wohnhaus.
- **Völlig zerstört:** Grundmauern, Kaminruine, Zaunreste, Hofladen nur Fundament.

## 4. Varianten (Wiederholbar: 5 Hofanordnungen und Haustypen, ab ls-gen-3.1)
| Var | Hofanordnung (Hof.cs-Slots) | Wohnhaus | Nebengebäude |
|---|---|---|---|
| V1 U-Hof | Wohnhaus am Feldweg, Scheune und Stall seitlich, Hofladen am Tor | 2 Geschosse, Giebel zur Straße, Veranda ganze Front, Satteldach | Scheune 14×10 Satteldach, Stall Pultdach |
| V2 Streuhof | Scheune quer hinten, Wohnhaus giebelseitig, Hofladen frei am Weg | Walmdach, Anbau mit Pultdach | Remise offen, Schuppen |
| V3 Streckhof | Wohnhaus, Stall und Scheune in einer Reihe unter versetzten Firsten | langgestreckt 18×8, Putz + Holz, Eingang seitlich | Tenne im Anschluss, Hofladen im Stall-Giebel |
| V4 Winkelhof (L) | Haus und Scheune im rechten Winkel, Hof offen zur Zufahrt | L-Grundriss mit Erker, Schindeldach | Stall im Winkel, Holzstapel |
| V5 Kleinhof | nur Haus + Schuppen + Hofladen-Häuschen, kleiner Zaun | eingeschossig + Kniestock, Dachgaube | Windrad auf Mast, kein Stall |
Hinweis: Hofladen (Lore „Selbstbedienung rund um die Uhr“) steht nur beim Birkenhof am Lore-Ort; weitere Höfe tragen generische Hofnamen. Haus-Innenaufteilung wechselt je Variante (Wohnküche vorn/hinten, Treppenlage). Bauernhof Äpfelbach: eigene Datei 44. Namen der Lore stehen nur am Lore-Ort; weitere Exemplare tragen generische Namen im Lore-Stil. Pflicht nach S15: nie identisch in direkter Nachbarschaft, Mindestabstand im Generator.

## 5. Gameplay [Plan]
Vorrats-POI (Master 01a: ländliche Orte bieten Vorräte, Werkstoffe, Unterschlupf; reguläre Zombiedichte gering, Wanderhorden können Höfe durchqueren). Mögliche Bunker-Luke im Schuppen/Brunnen (Master 01b-Zugangsbeispiele, nur wenn Welt-Designer ein Bunkerprofil zuteilt). Zombie-Art `bauer`. Auftrags-Tauglichkeit in jedem Zustand (Master 01d Funktion).

## 6. Regel-Check / Offen
Bauernhaus Geschosshöhe 4 (laut Doku „nach Pause umbauen“, bereits Musterhaus-Körper). Dachrinnen `7` prüfen. Obstbäume später. Hofladen-Preise/Texte nur aus Lore (nichts erfinden).
