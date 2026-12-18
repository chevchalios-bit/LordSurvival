# QS_CHECK Endgrafik Waldboden (TA, 15.12.2026)

Branch `claude/endgrafik-waldboden`, Basis main ed82c23, ein Commit. Farne und Totäste um jeden Waldbaum (nur Nahbereich), Poly Haven CC0.

## Z Master-Abgleich
| Funktion | Kapitel | Zitat |
|---|---|---|
| Farne und Totholz am Waldboden, Welt stark überwuchert | 04a „Optik-Ziele R1–R8“, R6; Lord-Regel Index | „dichtes, büscheliges Gras …“ · Lord: „Welt stark überwuchert/viel Streugut wie KI-Zielbilder“ |
| Nur nah, ohne Schatten, im Ladebild vorgewärmt | 13 GPU / Regel R | „Schatten, Partikel, Reflexionen und volumetrischen Nebel nach gemessener GPU-Zeit skalieren.“ |
| Nur Gratis-Assets | Grundregel | Poly Haven fern_02, dry_branches_medium_01: CC0 (docs/LIZENZEN.md „Waldboden“) |
| Schrift/Logos | – | keine |

## Quellenprüfung (Lord-Regel 15.12. 18:16)
Kein Eigenbau der Modelle: fertige Poly-Haven-Scans (fern_02, dry_branches_medium_01, CC0), nur umgewandelt. Auch geprüft: PC-Ordner _quellen\texturen\polyhaven_cc0 (nur 1k-JPG ohne Alpha), Fab-Gratisbibliothek (Farn-Karten stilisiert/Unreal-Material), 7-Days-Daten (Streugut nur als Unity-Bundles, nicht übertragbar). Eigenbau nur das Streuen um die Bäume (TreeModels), weil das an unsere Abschnitts-Bäume gebunden ist.

## Änderung
- `TreeModels.WaldbodenStreuen`: je Baum 0–4 Farne (0,8–3,2 m vom Stamm, Maß 1,3–2,3) und mit 35 % ein Totast; feste Saat je Abschnitt (Seeds bleiben bit-gleich, nur Optik).
- MultiMesh ohne Schatten, Farne bis 0,4 × BirkeNahM (56 m), Totäste bis 0,25 × (35 m).
- Vorwärmen im Ladebild (`Bodenstueck` für alle 7 Netze), `LS_AUS=waldboden` = alter Stand.
- Assets `game/assets/baeume/boden/` (5,7 MB): farn_01–04 (784–2.384 Dreiecke), aeste_01–03 (je ~2.500), Texturen 2k webp mit committeten .import (Normal = normal_map 1).

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
- Befund R1 (PC 15.12., e056a98/3e8931e): wald_boden_mittag an/aus pixelgleich → im Release KEINE Farne. Code-Weg ging still über fehlende Netze hinweg (Bodenstueck null → continue).
- R2 (a14264e): Ladebild meldet „WALD Boden: n/7 Netze geladen“, fehlende glb als Fehler; Zähler `TreeModels.FarneGesetzt`; Bildmodus schreibt „BILD Waldboden: N Farne gesetzt seit Start“.
- Test über den echten Spielweg „Stufe 5b Spielweg“ (Weltstandorte LORD-16 → TerrainManager.MakeLaub): bestanden – „Abschnitt 6,15: 11 Laubbäume, 22 Farne, 3 Totäste, Zähler 22; LS_AUS=waldboden: 0“.
- Offen: Release-Spielbild am PC (Nachtlauf), Logzeilen „WALD Boden 7/7“ und „BILD Waldboden > 0“ als Beleg, Gegenprobe LS_AUS=waldboden. Ohne dieses Bild keine Endfreigabe.

## G Tests
BaumScanTest 6/6 auf diesem Branch, „Halter“ erweitert: „nah 8 Formen/40 Bäume + 47 Jungbirken + 80 Farne/14 Totäste + 1 Impostor“, Waldboden ohne Schatten, nur nah, fern keiner. Vorwärmen: nach Init 0 Kaltladungen. Volle Suite bitte Code-QS.

## M
Farn ~1 m breit × 0,43 m hoch, im Spiel 1,3–2,3 × (bis ~1 m hoch, wie Adlerfarn). Totast 0,8–1,3 m. Keine Kollision (Streugut).

## A/V Bilder
Lord 15.12. 16:34 Berlin: Waldbild Vorher/Nachher auf seinem PC (Cloud-Software-Grafik zu langsam für Wald). Selbstnote erst mit Bild.

## P (Schätzung, Beleg PC)
Je Abschnitt nah ~80 Farne + ~14 Äste ≈ 0,2 Mio. Dreiecke ohne Schatten, Alpha-Test → ≈ +0,05–0,15 ms GPU im dichten Wald. Beleg: Wald 120 s je 2× main gegen Branch, dazu LS_AUS=waldboden.

## Runde 3 (18.12.: Scan-Totholz, Stümpfe, Moosfelsen; Fichtenstand eingemischt)
- **Quellenprüfung:** Fab-Natur Runde 2 (Lords Fab-Konto, `fab_gratis\natur\Wald`, Liste funde/natur_liste_17-12.md): 12 Megascans mit A-Eignung genommen (Stümpfe moosig/Fichte, Stämme nordisch/Birke, Totholz Kiefer, Fichtenäste, Moosfelsen, Fels). Kein Eigenbau.
- `claude/endgrafik-fichte` (Jungfichten, Sträucher, Bilder fichte_nah/birke_strauch) per Merge eingemischt (b43ae30), Konflikte beide Seiten behalten.
- Werkzeuge: `tools/baeume/waldboden_scans_blender.py` (Netz vereinfacht auf 3,5–9 Tsd. Dreiecke, Ursprung unten mittig, ohne Material) + `waldboden_scans_texturen.py` (Albedo 2k, Normal/ORM 1k, BC7/BC5). FALLE: Bilder nicht mit Blender `save_render` schreiben (Farbverwaltung verdirbt Normalen/ORM) → Rohbytes.
- Einbau: `TreeModels.BodenScanNadel`/`BodenScanLaub`, je Baum mit 16 % ein Stück 2–9 m vom Stamm, leicht gekippt, 4 cm eingesunken, mit Schatten bis 0,45 × nahM; Material `OrmMaterial3D` aus Code; Vorwärmen (Logzeile „WALD Boden-Scans n/12“) und PipelineProbe. `LS_AUS=bodenscans`. Vorschau `--baum <scan>,x,z` in echter Größe.
- Test „Waldboden R3 …“: 12 Scans, je 60 Bäume Fichtenwald 7 / Birkenwald 7, fern 0, LS_AUS 0. BaumScanTest 49/49.
- Optik: nur Cloud-Reihenbild vor dem Texturfix (zu dunkel, Ursache behoben); wegen Lords Sparmodus keine weitere Cloud-Bildrunde → Spielbild + Liste P im nächsten gebündelten PC-Lauf. Selbstnote offen.

## Runde 4/5 (18.12., Lord: „aufgesetzt“, „wie aus einem Guss“)
- R4 2505b37: Scan-Shader boden_scan (Fuß in Bodenlage, Streu oben, Farbangleich), Farne um Stücke.
- R5: Gelände-Streuteppich (Megascans-Decals, 10 Lagen inkl. Moos), Walddichte je Geländeecke (UV.x = WorldGen.Forest), LS_AUS=waldstreu. Test BaumScanTest 50/50, TerrainPool/Preload 31/31, Endgrafik 38/38.
- Quellenprüfung: Lords Fab-Bibliothek (Asset-Suche lud Welle A/B Neu_18-12), Poly Haven (kein Nadelstreu-Decal), eigene Scans → Fab-Decals gewählt.
- Liste P: offen. Zusatz je Waldpixel bis 60 m: 2 Abtastungen (Array 8×1024² BPTC ≈ 11 MB VRAM). LP-Messung 2505b37: +0,05 ms/+155 MB (ohne Streu). Neu messen.
- Spielnachweis: offen (LP-Kamera mit Scan im Vordergrund nötig).
- Selbstnote Cloud: 6,5 (Teppich durchgehend, Moos/Bodendecker fehlen noch).
