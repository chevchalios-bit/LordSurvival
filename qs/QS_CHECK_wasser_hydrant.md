# QS_CHECK Hydranten-Wasser (Master v20 VFX V4, Wasser)
- A (Auftrag): Marker `wasser_austritt` → Bogenstrahl mit Gischt, Schaum, Ringwellen, wachsender nasser Fleck; `wasser_tropfen` → Tropfen/Rieseln mit Ringwellen. Kein Fluid-Sim.
- G (Grafik): Cloud-Spielbild (lavapipe, Attrappe) siehe /mnt/project-files/vfx_wasser_hydrant/tafel_wasser_hydrant_v1.jpg. Echter Hydrant-GLB steht noch aus (Bauer legt Marker an). Echtfoto-Vergleich offen, Eigennote vorsichtig 7,5 von 10.
- M (Master): VFX V4 „Wasser“ (docs/VFX.md), Leistung ≤ 13,99 ms.
- P (Leistung): Pools fest (4 Strahlen + 8 Tropfstellen), nur ≤ 40 m, Vergabe alle 0,25 s, Test „VFX Hydranten-Wasser“: 0 B Speicher je Vergabe. GPU/CPU-Zeit nur am PC messbar: ANGEMELDET, vorher/nachher offen.
- V (Verfahren): Test VfxTest.WasserTest (in der Mini-Cloudprobe grün, volle Suite noch nicht gelaufen). Schalter: VfxSettings.WaterLeaks, WaterDistance, WaterMaxStrong/Light, VfxWasser.Enabled.
- Annahmen: Richtung = Marker −Z oder extras „richtung“ (x,y,z); Marker per Name oder extras erkannt.
