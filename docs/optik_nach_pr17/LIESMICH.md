# Optik-Teile, die auf Welt-PR #17 warten
PR #17 (Welt-Nacharbeiten, Fernhülle, Landscape25) ist noch offen und wurde am 9.12. aus dem Optik-Branch grj5i0 herausgenommen,
damit PR #11 (Optik inkl. Musterhaus-Materialien) unabhängig auf main kann (Code-QS-Sperre 216/220).
Nach dem Merge von #17 wieder einbauen:
- Walddach jenseits der Baumweite (Commits 2b00231f, 22d867a6): TerrainManager_walddach.cs.txt = TerrainManager.cs-Stand mit Walddach (Krone(), Alpha = 1 − Kronendichte in groben Stufen, AvgMask).
- Art.SetBiomes(..., snowOffsetM: 25f) am Fernmaterial der Fernhülle (Welt-Designer).
GrassField.cs bleibt im Optik-Stand (Grasdichte je Biom, BiomVersatz, Wertrauschen; mit Welt-Designer abgestimmt).
