# Master v19 – Nachtrag 13.12. (Grafik): Endgrafik-Stand, Boden-Ausbau v6c & Grafik-QS (S22)

Stand 13.12.2026. Gilt als Teil von `docs/LordSurvival_Master_v19.txt` (dort am Ende als „S22“ eingetragen). Die `.docx`-Fassung wurde am 13.12.2026 ebenfalls um S22 ergänzt (`.txt` und `.docx` aktualisiert). Hinweis zur Nummerierung: „S20“ (Animations- und Waffen-Stand, nur in der `.txt`-Fassung) und „S21“ (POI-Prefab-Format, Katalog und POI-Editor) sind bereits vergeben; dieser Grafik-Nachtrag wird daher als „S22“ geführt.

## S22 Endgrafik-Stand, Boden-Ausbau v6c & Grafik-QS 13.12.2026
Stand 13.12.2026 (laufend gepflegt). Hinweis zur Nummerierung: „S20“ (Animations- und Waffen-Stand) und „S21“ (POI-Prefab-Format, Katalog und POI-Editor) sind bereits vergeben; dieser Grafik-Nachtrag wird daher als „S22“ geführt.

**a) Einordnung & Rahmenbedingungen.**
- Zielbudget 1440p (`docs/LEISTUNG.md`): 143 FPS bei 2560×1440, Grafik „Hoch“, ohne Upscaling/FG, exklusives Vollbild ohne VSync → **6,99 ms** Frame-Budget (Referenz-PC: RTX 4080, i5-13600KF).
- Alle Grafik-Branches werden in getrennten Worktrees unter `F:\pruef_*` nach Claudes QS-Ablauf (`docs/wissen/qs-bilder.md`, `qs-code.md`, `qs-controller.md`) mit RTX-4080-Vulkan-Vorher/Nachher-Renderings und 90-Sekunden-Messläufen (`--messlauf wildnis`) geprüft und erst nach Lords Freigabe gemergt.

**b) `origin/claude/lp20b-deko` (`a636f09a`, Worktree `F:\pruef_deko`) — FREIGABEREIF (0 P1 / 0 P2).**
- 109 GLBs ohne eingebettete Bilder, 327 externe Texturen, ~72 % VRAM-Ersparnis (~1.125 MB statt ~4.060 MB), optisch identisch auf Vulkan-Renderings.
- Merge-Hinweis: Nach Pull `game/.godot/imported` leeren, um 327 veraltete UID-Fehler zu vermeiden.

**c) `origin/claude/endgrafik-boden` (`fc54c87a` → lokal `v6c` in `F:\pruef_boden`) — FERTIG BIS AUF FAB-LIZENZKLÄRUNG.**
- Ausbau auf **16 echte Bodenlagen** in einem 2×8-WebP-Atlas (`2048×8192`, `slices/horizontal=2`, `slices/vertical=8` wegen WebP-16383-px-Höhenlimit), Lagen 0–7 bit-identisch, Lagen 8–15 aus 8 Fab-Megascans mit verifizierten OpenGL-Y+-Normalen (gepackt über `tools/boden/boden_atlas.py`):
  - Lagen 8–11: Herbstlaub (`fallen_autumn_leaves`), moosiger Waldboden (`mossy_forest_floor`, 2× UV), Wildgras (`wild_grass`, 2× UV), Kiefernnadeln (`fallen_pine_needles`).
  - Lagen 12–15: Klee/Gras (`clover_patches_on_grass`, 1× UV), Trockengras (`dried_grass`, 2× UV), Waldboden (`forest_floor`, 1× UV), Schotter auf Erde (`gravel_on_soil`, 2,25× UV).
- Anti-Tiling & Optik: Mikkelsen-Hex-Tiling mit verzerrten Hex-Zellen, Spiegelung, Skalen-Jitter, tiefenbasiertem Height-Blending, Wiesen-/Buchenwald-/Bergwald-Abstimmung und Makro-/Rauheitsvariation (20–55 m) sowie ruhiger 110-m-Übersicht.
- **GPU-Optimierung `v6c` & 1440p-Messlauf (`--messlauf wildnis`, 90 s, RTX 4080, 2560×1440, Hoch, ohne VSync):**
  - `fc54c87a` (Ausgangsstand): 350,0 FPS Ø · 2,80 ms GPU Ø (p99 3,08 ms) · 635 DC
  - `v5` (12 Lagen): 228,7 FPS Ø · 4,31 ms GPU Ø (p99 4,78 ms) · 629 DC
  - `v6b` (16 Lagen unoptimiert): 211,8 FPS Ø · 4,66 ms GPU Ø (p99 5,27 ms) · 641 DC
  - **`v6c` (16 Lagen optimiert): 256,9 FPS Ø · 3,82 ms GPU Ø (p99 4,17 ms, Max 6,57 ms, ruckelfrei) · 631 DC** — optisch praktisch identisch zu `v6b` (mittlere RGB-Abweichung 0,01–0,32 von 255), erreicht durch 38–50-m-Hex-LOD auf 1-Tap-Albedo + Mip-Normale, Height-Blend-2.-Lage-Skip, Überspringen geschärfter Hex-Gewichte `< 0,004`, Scan-Block-Skip ab 160 m und distanzgegatetes Rauschen.
- Verifikation: `dotnet build` 0 Fehler, `-- --test` 22/22 grün.
- **Offen vor Merge:** Lizenzklärung für Fab/Quixel-Megascans (kein CC0) bezüglich Weitergabe im Repo sowie Lizenzvermerk in `boden_lagen.json` / `docs/LIZENZEN.md`.

**d) `origin/claude/endgrafik-wald` (`ab5f0afa`, Worktree `F:\pruef_wald`) — IN ARBEIT (3 P1-Fixes laufen).**
- Offene P1-Punkte aus QS: (1) durchsichtige nahe Birkenstämme (1–10 m, Alpha-/Shader-Pfad in `baum_scan.gdshader`), (2) 457-ms-Sync-Laderuckler beim Erstladen der 12 Baum-Assets (vs. 13,99 ms Budget), (3) Draw Calls & GPU-Kosten im dichten Wald (775–855 DC / 4,4–4,8 ms vs. 428 DC / 3,1 ms alt). Nach Abschluss werden die finalen Messwerte hier ergänzt.

**e) `origin/claude/endgrafik-licht` (`8e3e2fc9`, Worktree `F:\pruef_licht`) — IN ARBEIT (2 P2-Fixes & Messlauf laufen).**
- 5 neue `EndgrafikTest`-Tests und `LS_AUS`-Schalter grün.
- Offene Punkte aus QS: (1) dunkles, rauchiges Horizont-Dunstband um 08:00 Uhr, (2) Abendlicht 18:54 zu beige-grau und Mittag 12:00 um −14 % dunkler, (3) offener 1440p-GPU-Messlauf (Liste P). Nach Abschluss werden die finalen Messwerte hier ergänzt.
