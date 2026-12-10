# Möbel- und Stationsraster (verbindlich, Teil von MASSSTAB 3.3)

Lord, 9.12.2026 13:30: „Die Möbel sollten immer dem Block Muster des Original folgen … alles nach dem 7 Days Vorbild.“
Ober-QS: Nachtrag S11, Prüfliste M-Raster, Verstoß = P1.

Quelle: Lords 7DtD-Config `blocks.xml`, Eigenschaft `MultiBlockDim` (B, H, T in Blöcken) mit Erbfolge über `Extends`. Fehlt sie, gilt 1,1,1. Nur gelesen, nichts übernommen außer der Zellenzahl.

## 1. Regel

1. **Zellenzahl = Vorbild.** Ein Möbel bzw. eine Station belegt in Breite (B) und Tiefe (T) genau so viele Blockzellen wie die Vorbild-Art. In der Höhe belegt es ⌈H⌉ Zellen. Bei Vorbild-H = 1 darf das Möbel höher sein (Sofalehne, Sekretär), das Höhenmaß aus MASSSTAB gilt dann (P2 ab +2 cm über der Zelle).
2. **Passt in die Zellen:** Außenmaß je Achse ≤ n m + 2 cm. Diese Toleranz gilt für weichen Überwurf, Griffe und Wulst.
3. **Füllt die Zellen stimmig:** Außenmaß je Achse > (n − 1) m. Sonst hätte das Modell weniger Zellen als das Vorbild.
4. **Reihenmöbel** (Küchenunterschrank, Oberschrank, Eckschrank, Theke, Spind, Regal in einer Reihe): Breite genau n,00 m (±1 cm), damit Reihen ohne Lücke schließen. Die Tiefe bleibt realistisch nach MASSSTAB, zum Beispiel Unterschrank 0,60 an der Zellrückkante. Die volle Würfeltiefe wie im Vorbild entscheidet Lord.
5. **Lage und Kollision rasten aufs Blockraster:** Ursprung des Modells auf der Zellkante bzw. Zellmitte, Drehung in 90°-Schritten. Wandmöbel stehen mit der Rückseite an der Zellrückkante (S-Stellung ≤ 5 cm). Die Kollision bleibt innerhalb der belegten Zellen.
6. **Ober-QS-Entscheid 9.12. 13:33:** Die Breite folgt dem Raster. Abweichen ist P1. Tiefe und Höhe bleiben realistisch nach MASSSTAB innerhalb der Zellen, zum Beispiel Unterschrank 1,00 breit, 0,60 tief, Arbeitshöhe 0,85. Volle Zellen in Tiefe und Höhe sind nur dort Pflicht, wo das Vorbild sie klar zeigt.
7. **Dünne Wände** (0,25 m mittig in der Wandzelle): Die S-Stellung geht vor. Die Rückseite liegt ≤ 5 cm an der Wandfläche, das Möbel ragt also bis 0,375 m in die Wandzelle hinein. Seine Zellen zählen ab der Wandfläche. Quer zur Wand liegt die Mitte auf Zellmitte oder Zellgrenze, Laufwege in ganzen Zellen.
8. Die Realmaße aus MASSSTAB 3.3 gelten weiter: Sitz 0,42–0,48, Tisch 0,72–0,76, Arbeitshöhe 0,85–0,95, Liegelänge ≥ 1,90.

## 2. Vorbild-Tabelle (Auszug je Art)

| Art | Vorbild-Block (Beispiel) | MultiBlockDim B,H,T | Soll Außenmaß B × T (m) | Realmaß-Hinweis |
|---|---|---|---|---|
| Doppelbett | bed02 (kingSizedBed) | 2,1,2 | 1,01–2,02 × 1,01–2,02 | Matratze ≥ 1,34 × 1,90 |
| Einzel-/Etagen-/Krankenbett | bunkBed*, hospitalBed, gurneyBed | 1,1,2 | ≤ 1,02 × 1,01–2,02 | Liegelänge ≥ 1,90 |
| Stuhl, Hocker, Barhocker | oldChair1, woodChair1, barStool | 1,1,1 | ≤ 1,02 × ≤ 1,02 | Sitz 0,42–0,48 |
| Sessel, Sofaelement | couchModernArm/Section/Corner | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Sofa klein (2 Sitze) | couchUglySmall | 2,1,1 | 1,01–2,02 × ≤ 1,02 | |
| Sofa groß (3 Sitze) | couchUglyLarge | 3,1,1 | 2,01–3,02 × ≤ 1,02 | |
| Beistell-, Couch-, Nachttisch | endTable, cntNightstand | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Esstisch | diningTable01 | 2,1,1 | 1,01–2,02 × ≤ 1,02 | Tisch 0,72–0,76 |
| Runder Tisch | decoTableRound | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Bürotisch, Schreibtisch | officeDesk, cntDeskWood | 2,1,1 | 1,01–2,02 × ≤ 1,02 | |
| Picknicktisch | decoPicnicTable | 3,1,3 | 2,01–3,02 × 2,01–3,02 | |
| Billardtisch | decoPoolTable | 1,1,3 | ≤ 1,02 × 2,01–3,02 | |
| Badewanne | decoClawFootBathTub, cntBathTub | 1,1,2 | ≤ 1,02 × 1,01–2,02 | |
| Toilette, Waschbecken, Spüle | cntToilet, pedestalSink, sinkKitchen | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Küchenunterschrank, Eckschrank, Theke | cntCabinetBottom, cntCounterHollowCabinet, cntCupboardCorner | 1,1,1 | **1,00** × T real (Reihe) | Arbeitshöhe 0,85–0,95 |
| Oberschrank | cntCupboardCabinet*Top | 1,1,1 | **1,00** × T real (Reihe) | UK 1,40–1,50 |
| Herd, Backofen, Mikrowelle | cntStoveOld, cntwallOven | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Holzofen | cntWoodBurningStove | 1,1,1 | ≤ 1,02 × ≤ 1,02 | nur Glut (3.3) |
| Kühlschrank | cntRetroFridge, cntFridgeStainlessSteel | 1,2,1 | ≤ 1,02 × ≤ 1,02, H 1,01–2,02 | |
| Hoher Schrank, Spind hoch, Waffenschrank | tallCabinet*, cntLockersTall, cntGunSafe | 1,2,1 | ≤ 1,02 × ≤ 1,02, H 1,01–2,02 | |
| Bücherregal | cntBookcaseFull | 1,1,1 | **1,00** × ≤ 1,02 (Reihe) | |
| Ladenregal, Büroregal | cntshelfSupplyOffice | 2,2,1 | **2,00** × ≤ 1,02, H 1,01–2,02 | |
| Ladenregal frei stehend | cntShelvesWood/Metal | 1,2,2 | ≤ 1,02 × 1,01–2,02 | |
| Truhe, Kiste | cntWoodenChest | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Große Truhe | cntHardenedChestT5, cntTraderSuperChest | 2,1,1 | 1,01–2,02 × ≤ 1,02 | |
| Waschmaschine, Trockner, Spülmaschine | cntWasher, cntDryer, cntDishwasher | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Industrie-Waschmaschine | cntWasherIndustrial | 2,2,3 | | |
| Fernseher klein, Röhre | tvCRT, tvSmallWall1x1 | 1,1,1 | | |
| Fernseher groß | tvLargeStand2x2 / tvLargeWall3x2 | 2,2,1 / 3,2,1 | | |
| Klavier | piano | 2,2,1 | 1,01–2,02 × ≤ 1,02 | |
| Spiegel, Medizinschrank | wallMirror, cntMedicineCabinet | 1,1,1 | ≤ 1,02 | |
| Lampe (Tisch, Steh, Wand) | endTableLamp, deskLampLight | 1,1,1 | ≤ 1,02 × ≤ 1,02 | Stehlampe H ≤ 2,02 |
| Parkbank | parkBenchA/B | 2,1,1 | 1,01–2,02 × ≤ 1,02 | Sitz 0,42–0,48 |
| Imbiss-Sitzbank | fastFoodBoothBench | 1,1,2 | ≤ 1,02 × 1,01–2,02 | |
| Kasse, Automat | cntCashRegister / cntVendingMachine | 1,1,1 / 1,2,1 | | |
| **Stationen** | | | | |
| Werkbank | workbench | 2,2,1 | 1,01–2,02 × ≤ 1,02, H 1,01–2,02 | Arbeitshöhe 0,85–0,95 |
| Schmiede | forge | 2,2,1 | wie Werkbank | |
| Chemiestation | chemistryStation | 3,2,1 | 2,01–3,02 × ≤ 1,02 | |
| Betonmischer | cementMixer | 1,1,1 | ≤ 1,02 × ≤ 1,02 | |
| Lagerfeuer | campfire | 1,1,1 | ≤ 1,02 × ≤ 1,02 | Feuer 1×1 (3.3 Feuerstelle) |

Lords Beispiel „Doppelbett 2×3“ weicht vom Vorbild ab (bed02 = 2,1,2). Bis Lord es anders entscheidet, gilt der Vorbildwert 2×2 (Ober-QS klärt).
Arten ohne Vorbild-Block (Kommode, Kleiderschrank, Waschtisch, Couchtisch): nächstliegende Art. Kommode und Waschtisch = Nachttisch/Schrank 1,1,1, Kleiderschrank = hoher Schrank 1,2,1 bzw. bei 2 Zellen Breite 2,2,1, Couchtisch = endTable 1,1,1.

## 3. Neuprüfung moebel_muster (9.12.2026, glbbox)

| Teil | Ist B × H × T | Vorbild-Art | Zellen Ist → Soll | Urteil |
|---|---|---|---|---|
| bett_doppel | 1,56 × 0,94 × 1,97 | Doppelbett 2,1,2 | 2×2 → 2×2 | ok (Lord-Klärung 2×3 offen) |
| badewanne | 1,80 × 0,69 × 0,78 | Badewanne 1,1,2 | 1×2 → 1×2 | ok |
| esstisch | 1,60 × 0,75 × 0,90 | Esstisch 2,1,1 | 2×1 → 2×1 | ok |
| schreibtisch_2 | 1,35 × 0,81 × 0,70 | Bürotisch 2,1,1 | 2×1 → 2×1 | ok |
| schreibtisch_1 (Sekretär) | 1,52 × 1,37 × 0,91 | Bürotisch 2,1,1 | 2×1 → 2×1 | ok (H 2 Zellen, Sekretär) |
| sofa_holz | 1,78 × 0,85 × 0,55 | Sofa klein 2,1,1 | 2×1 → 2×1 | ok |
| sofa_stoff | 2,53 × 1,10 × 1,01 | Sofa groß 3,1,1 | 3×1 → 3×1 | ok, P2 Lehne 1,10 über 1 Zelle |
| sessel_alt | 0,75 × 1,03 × 0,68 | Sessel 1,1,1 | 1×1 | ok, P2 H 1,03 (+1 cm) |
| stuhl_holz_alt / _weiss, hocker | ≤ 0,44 × ≤ 0,90 × ≤ 0,51 | Stuhl 1,1,1 | 1×1 | ok |
| beistelltisch, couchtisch_1, nachttisch_3s, tisch_2, tisch_3 | ≤ 1,00 × ≤ 0,90 × ≤ 0,65 | 1,1,1 | 1×1 | ok |
| kommode_1 | 0,86 × 1,03 × 0,45 | 1,1,1 | 1×1 | ok, P2 H 1,03 |
| waschtisch, wc | ≤ 0,61 × ≤ 0,79 × ≤ 0,71 | 1,1,1 | 1×1 | ok |
| **waschbecken** | **1,22** × 0,89 × 0,60 | Waschbecken 1,1,1 | 2×1 → 1×1 | **P1** B ≤ 1,02 (oder Doppelwaschtisch 2,00) |
| kuehlschrank_alt | 0,65 × 1,75 × 0,74 | Kühlschrank 1,2,1 | 1×2×1 | ok |
| **k_unterschrank, k_schubladen, k_spuele** | **0,80** × 0,85 × 0,60 | Unterschrank 1,1,1 Reihe | 1×1, Reihe mit 0,20 Lücke | **P1** B = 1,00 |
| **k_eckschrank** | **0,80** × 0,85 × 0,80 | Eckschrank 1,1,1 | 1×1 | **P1** 1,00 × 1,00 (L-Schenkel 0,60 tief) |
| **k_oberschrank, k_oberschrank_ecke** | **0,80** × 0,70 × 0,38/0,80 | Oberschrank 1,1,1 Reihe | 1×1 | **P1** B = 1,00 (Ecke 1,00 × 1,00) |
| **regal_1** | **1,13** × 1,79 × 0,64 | Bücherregal 1,1,1 bzw. Büroregal 2,2,1 | 2×2 mit 0,87 leer | **P1** B = 1,00 (1×2) oder 2,00 (2×2) |
| **regal_2, regal_3** | **1,08 / 1,07** × ≤ 1,12 × ≤ 0,33 | Bücherregal 1,1,1 | 2×1 mit 0,9 leer | **P1** B = 1,00 |
| **schrank_gross** | 1,70 × **2,27** × 0,59 | Hoher Schrank 1,2,1 → 2 breit 2,2,1 | 2×3×1 | **P1** H ≤ 2,02 (2 Zellen) |
| bank_holz | 1,02 × 0,46 × 0,29 | Parkbank 2,1,1 (Innenbank ohne Vorbild) | 1×1 | P2 als Innenbank ok, als Außen-/Parkbank 2 Zellen |
| ofen_alt_1/_2 | ≤ 0,43 × 0,83 × ≤ 0,47 | Holzofen 1,1,1 | 1×1 | ok |
| kiste_holz_* | 1,00 × 0,66 × 0,67 | Truhe 1,1,1 | 1×1 | ok |
| stehlampe_holz | 0,57 × 1,64 × 0,57 | Lampe 1,1,1 | 1×2 | ok (H < 2,02) |
| tellerregal, haengeleuchte, tischlampe_buero | klein | 1,1,1 | 1×1 | ok |
| kamin_1, bett_einzel, nachttisch, tischlampe | – | – | – | bleiben gesperrt bzw. nicht einsetzen |
