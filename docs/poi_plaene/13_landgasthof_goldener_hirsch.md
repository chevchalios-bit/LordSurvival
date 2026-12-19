# 13 – Landgasthof „Zum Goldenen Hirsch“ (Lindenau, Dorfplatz 1)

**Häufigkeit:** Einmalig (Wahrzeichen, max. 1× pro Welt) · Regel: Master v19 S19

**BuildingKind [Offen]:** keine passende Art im Enum. Vorschlag: `Shop` als **Gastro-Variante** (Theke, Großküche, Gastraum) mit Obergeschoss-Gästezimmern, oder neue Art (nur der POI-Designer vergibt) · **Lot [Plan]:** 24×26 am Dorfplatz · ls-gen-3.1

## 1. Lore [belegt]
- Landgasthof Zum Goldenen Hirsch, **Dorfplatz 1, Lindenau**, 05341-3131. Gutbürgerliche Küche, **Biergarten**, **Gästezimmer** (2.6). Tafel bb_14, Gerüst v_doppelt/holz, „Küche aus der Rabenmark“.
- Lindenau: Dorfplatz als typischer Ort (1). Kaltenbacher Pils ist Leitmarke der Region („Echt aus der Rabenmark“, 2.6).

## 2. Planung [abgeleitet]
**Baukörper: gegliedertes Gasthaus am Platz (Traufseite zum Dorfplatz, Giebel zur Gasse), Anbau Saal, Biergarten hinten:**
| Teil | Maß | Geschoss | Dach |
|---|---|---|---|
| Haupthaus (Gaststube, Küche, Gästezimmer) | 16×10 | EG 4 + OG 4 + Dachgeschoss (Kniestock) | Satteldach mit Überstand, 2 Gauben, Ziegelschornstein |
| Saalanbau | 10×8 | 5 licht (Saal höher) | Satteldach, Giebel zum Hof |
| Veranda/Vorbau (überdachter Eingang) | 6×3 | – | Pultdach, Holzpfosten, Geländer |
| Biergarten | 14×10 | offen | Geländetextur Kies + Zaun, Sonnenschirm-Deko, Bäume |
| Nebengebäude (Schuppen/Lager) | 5×4 | 3 | Pultdach |
- **EG:** Gaststube 8×7 (Tische 1×1/2×1, Stühle 1×1, Stammtisch, Theke 4 Module mit Hockern 1×1, Zapfanlage), Nebenzimmer, Saal 10×8 (Stuhlreihen, Bühne 4×2), **Küche** 5×5 (Herd 1×1, Spüle, Kühlschrank 1×2 H 2, Arbeitstisch 2×1), Vorratsraum, Gäste-WC, Windfang. Flur mit Treppe (U-Lauf 2+2).
- **OG Gästezimmer (belegt: „Gästezimmer“; Anzahl/Größe Plan):** 4 Zimmer à 4×4 (Doppelbett 2×2, Nachttisch, Schrank 1×2, Stuhl, Waschbecken), 1 gemeinsames Bad 3×3 + WC (Etagenbad) – oder Variante mit eigenem Bad 2×3 je Zimmer; Wirtswohnung 2 Zimmer + Bad. Flur ≥1,5 m, kein Durchgangszimmer, jedes Zimmer Fenster. Dachboden mit Truhen.
- **Außen:** Wirtshausschild (Ausleger, goldener Hirsch als Emblem [Plan aus dem Namen]), Gasthaus-Fassade Holz/Putz mit Fachwerk-Elementen, Fensterläden, Blumenkästen, Biergarten-Bänke (Picknicktisch-Raster 3×3 oder Bierbank 2×1), Zapfhahn-Fass (Deko), Mülltonnen, Wäscheleine, Klima 0–1, Rinnen, Außenleuchten, Sat. Dorfplatz davor: Kopfsteinpflaster-Textur, Brunnen/Linde [Plan, Zielbild Z32].

## 3. Zustände
- **Intakt:** Tische gedeckt, Gläser, Schankanlage voll, Gepäck und Mäntel an Garderobe, Gästebuch, offene Zimmertüren, umgekippte Stühle.
- **Zerstört:** Saaldach eingebrochen, Biergartenzaun nieder, Fenster zerbrochen, Wandloch in Küche.
- **Völlig zerstört:** Grundmauern, Schornsteinstumpf, Brunnenrest.

## 4. Ausprägungen (Wahrzeichen: pro Welt wird eine dieser Bauformen aus dem Seed gewählt): Haupthaus längs + Saal hinten; L-Form mit Biergarten im Winkel; Eckhaus am Platz mit Erker.

## 5. Gameplay [Plan]
Versorgung/Unterschlupf im Dorf (Master 01a: Gasthof als lokaler Orientierungspunkt möglich). Nahrungs-Beute (Küche), Schläfer in Gästezimmern (Obergeschoss), Zombie-Art `kellner` (Bauer-2-Liste). Kein Händler (Lore: Dorf muss keinen haben).

## 6. Regel-Check / Offen
**BuildingKind/Typ [Offen]** (Gasthof ist laut Doku nicht in den 15 Arten). OG-Grundriss nach `8. Kamin/Schornstein nie vor Fenstern (Fenster x/Tür prüfen).
