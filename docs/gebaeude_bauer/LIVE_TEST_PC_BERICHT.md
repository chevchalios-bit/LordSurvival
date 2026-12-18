# LIVE-TEST auf PC Neophyte – rudis_werkstatt_v1_2.lspoi.json

Stand: 13.12.2026, ca. 12:10 (Europe/Berlin). Echter Lauf auf Neophyte gegen `I:\LordSurvival` (Godot 4.7.2 mono, GPU NVIDIA RTX 4080, Forward+). Geschrieben wurde nur nach `I:\LordSurvival\_gegentest_v1_2\`; `D:\Steam` nicht berührt, keine Quell-/Spiel-/Plandatei überschrieben, kein `dotnet build`.

## 1. Aufruf (belegt aus PoiCli.cs / PoiVorschauDatei.cs / VORSCHAU.md)
- Godot: `I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`
- Prüfen: `Godot --headless --path I:\LordSurvival\game -- --poi-pruefen <datei> [--bericht out.json] [--json]` (Exit 0 gut · 1 Fehler im Prefab · 2 Aufruf/Datei). **Ein `--poi-vorschau`-Schalter existiert nicht.**
- Vorschau (Dateimodus, nicht headless, braucht GPU): Umgebungsvariablen `LS_POI_DATEI=<datei>`, `LS_POI_ZUSTAND=Intakt|Zerstoert|Ruine`, optional `LS_POI_SCHNITT=<m über Boden>`; Aufruf `Godot --path game res://assets/materials/spiel_vorschau.tscn --rendering-driver vulkan -- --klasse LordSurvival.World.PoiVorschau --name X --aus <ordner> --kamera name:px,py,pz:zx,zy,zz --nur-eigene [--zeit 22.5]`. Szenen-Koordinaten = Prefab-Koordinaten minus Mittelpunkt der Prefab-Fläche (9 | 11), Tür/Front +z.
- Katalog: `docs\poi_katalog.json` auf Neophyte (13.12. 09:26, 485.957 Byte) ist **bytegleich** zur Box-Kopie `/workspace/lsbot/katalog.json` (SHA-256 603489fd…229e6a1b). Kein Update nötig.
- Dateitransfer: CopyFromBox/CopyToBox/Read erreichen `I:\` nicht (nur Home-Ordner); Datei per Shell (Base64 → certutil -decode) übertragen, SHA-256 identisch (594c902a…24cc0). Rückweg der PNGs ebenfalls per Shell/Base64.

## 2. Echtes `--poi-pruefen`
- **Exit-Code 0** (als `$LASTEXITCODE` direkt vom Godot-Prozess gemessen; Gegenprobe mit nicht vorhandener Datei = Exit 2).
- Ausgabe: `poi-pruefen: …rudis_werkstatt_v1_2.lspoi.json: OK — 0 Fehler, 0 Warnungen, 1376 Zellen`
- Statistik (pc_pruefer_bericht.json): 18×22×9, unter 2, Palette 50, 1 Werbetafel, 7 Türen, 12 Kisten, 6 Schläfer, 146 Deko, 1 Fassade, 368 Boden, 2 Schutt, **statik_entfallen 0**. Deckt sich 1:1 mit dem C#-Nachbau/A16 der Box.
- Der Vorschau-Dateimodus prüft intern erneut: 0 Fehler, 0 Warnungen.

## 3. Plan-06-Abgleich (`docs\poi_plaene\06_rudis_werkstatt.md`, jetzt gelesen)
Plan: Werkhalle 10×8 (4 licht), Büro 4×4, Teilelager 4×4, Vorhof ≥ 6, Tor 5×3 (oder 4×3), Nebentür 1×2 zum Büro, Hinterhoftür, flaches Satteldach + Oberlicht-Band, Büro Pultdach, Zugänge Tor/Hintertür/Dachluke, **Endraum Teilelager**, Beutetabelle `autowerkstatt`, Zombie-Art `mechaniker`, Außen: Motto-Schild, Zaun, Klima, Außenleuchte, Dachrinnen, Fallrohre.

| Plan-Punkt | Test-POI | Urteil |
|---|---|---|
| Halle ≈ 10×8 | Halle 8×11 (88 statt 80 m²), Trakt gesamt 14×13 = 182 m² | ~ ok, Summe 26 % über Plan (bekannt, T2-Korridor ok) |
| Büro 4×4 / Teilelager 4×4 | Annahme/Büro ✔, Ersatzteillager OG-Nord ✔ (nicht im EG angebaut) | ~ Abweichung (Lager oben statt angebaut) |
| Tor 5×3 oder 4×3 | Rolltor **3 breit** (x 3–5) × 3, verbarrikadiert | ✘ **B2-Abweichung** (3×3 gehört nur zu V4) |
| Nebentür 1×2 zum Büro | (13, 0–1, 9) → Annahme | ✔ |
| Hinterhoftür | keine (Kundentür 11,12 verbarrikadiert, Tür 9,10 innen) | ✘ |
| Satteldach + Oberlicht-Band / Pultdach Büro | Flachdach mit Attika, nur Dachloch | ✘ (Baukörper-Variante nicht V1) |
| Dachluke | Dachloch (3,6,7) mit Schutt | ~ |
| Endraum = Teilelager | Endraum = Meisterbüro OG-Süd (autowerkstatt); Ersatzteillager liegt auf dem Weg | ✘ **B3/A11-Abweichung** |
| Beutetabelle `autowerkstatt` | Finale 2× `autowerkstatt` ✔ | ✔ |
| Zombie `mechaniker` | alle 6 Schläfer `art: ""`; "mechaniker" steht nicht im Katalog | offen (kein Katalogwert) |
| Hebebühne (Grube/Stützen ok) | Säulen + Grube/Stash | ✔ |
| Werkbank ×2, Reifenstapel, Ölfässer, Regale, Schreibtisch | ✔ (schreibtisch_1/2, regal_1–3, Reifen, Fässer) | ✔ |
| Werkzeugwagen, Schweißtisch, Schraubstock, Kaffeemaschine, Kalender/TÜV-Plakate, Spind, Personal-WC 2×2, Aktenschrank | **keine** Deko-Einträge dieser Art (nur Waschbecken, Kommode) | ✘ Katalog-Lücke bzw. nicht umgesetzt |
| Motto-Schild | Werbetafel bb_45 (Dach-Aufsteller, nur Einbauliste) | ✔ (in der Vorschau nicht sichtbar) |
| Außenleuchte | Hängeleuchte unter dem Balkon (leuchtet in Intakt) | ✔ |
| Fallrohre ✔ (2, in der Vorschau sichtbar) · Dachrinnen ✘ (Flachdach) · Zaun ✔ · Klima ✔ (klima_wand_rost) | | ~ |

## 4. Vorschau (echt gerendert, 1600×900, `vorschau/`)
Gerendert: Intakt außen (4 Kameras + front/ost), Schnitt EG/OG (3,2 m / 7,5 m, Draufsicht + Schräg), Innen Tag und Nacht (5 Kameras), Zerstört außen + Schnitt EG, Ruine außen. Alle Läufe Exit 0, keine Fehler im Log.

Bewertung (G1–G8):
- **G1 Fassade/Sockel – ✔:** Ziegel-Halle gegen Putz-Trakt klar getrennt, bündiger Ziegelsockel umlaufend, Betonpfeiler am Portal, Vordach, Fallrohr, Geschossband, Balkon mit Geländer; wirkt gegliedert, kein Musterhaus-Look.
- **G2 Rotationen – ✔ (Stichprobe):** Leiter (`lt_k`) steht mit Sprossen zum Raum, Balkon-/Galeriegeländer parallel zur Kante, Zaun-Ecken geschlossen, Sockel-Ecken ohne Lücke, Fallrohr plan an der Wand.
- **G3/G8 Licht – ✔:** Nur Intakt: warmweiße Punkte (Hängeleuchte unter dem Balkon, Stehlampe an Grube/Engstelle, Tischlampe/Galeriekante) bilden nachts eine lesbare Lichtspur; Umkleide/OG-Nord bleiben dunkel. Nachts ist der OG-Finale-Raum fast schwarz (nur Lichtkante am Geländer) – gewollt, aber Belohnungsraum sehr dunkel.
- **G4 Innenraum/Schnitte – ✔:** Halle in drei Boxen mit Trennwänden, Grube, Dachloch, Galerie, Schutt, Kommode, Stuhl/Schreibtisch.
- **G5 Clipping – ✔ (keine sichtbar):** nichts schneidet durch Wände; die Kommode in der Annahme steht sichtbar, aber knapp über dem Boden (Optik-Detail, ohne Maßangabe nicht prüfbar).
- **G6 Zustände – ~:** Zerstört ok (Lücke im Tor, 25 Zellen entfernt, Lichter aus). **Ruine: 558 Zellen entfernt, 154 ohne Halt; Möbel/Deko der oberen Ebene (OG, Galerie) schweben danach frei in der Luft** (Ruine front/hoch).
- **G7 Vorhof – ~:** Betonvorhof trägt in der Vorschau durchgehend Gras; das ist sehr wahrscheinlich ein Vorschau-Effekt (Gras-Feld ohne Aussparung), im Spiel nicht geprüft.
- **Fehlende Modelle (erwartet):** Rolltor/Hebebühne/Container sind Blockersatz (Rolltor = blaugraue Blechfläche); Werbetafel nicht sichtbar.

## 5. Funde
1. **Code/Engine (neu, echt): Ruine/Zerstört lassen Deko und Möbel der Obergeschosse schweben** (Deko wird nicht mit der Statik "gesettled", `PoiBlocks.Settle` betrifft nur Zellen). Gilt für jedes ls-poi mit OG-Deko. Prompt-Folge: Hinweis im Bauer-Prompt §10 / Prüfer E/G, dass OG-Deko in Ruine hängen kann (Ruine immer visuell prüfen) – oder Engine-Fix.
2. **Prompt (Plan-Abgleich): Tor-Breite 3×3 widerspricht Plan 06 (5×3/4×3)** – Prompt muss "Plan-Maße vor Tier-Heuristik" priorisieren; Rolltor-Einbauliste sollte `ls_block_rolltor` mit passender Breite nennen.
3. **Prompt (B3/A11): Endraum** muss laut Plan "Teilelager" sein; Bauer-Prompt sollte den Plan-Endraum als harte Vorgabe vor die Finale-Dramaturgie stellen.
4. **Prompt: Möbel-Lücken des Plans** (Werkzeugwagen, Schweißtisch, Kaffeemaschine, Spind, WC …) vor dem Bau gegen Katalog abgleichen und Ersatz explizit nennen.
5. **Plan-Datei lag nicht auf der Box** (Bau-Bericht "nicht verifizierbar"): Plan-Dateien gehören in den Live-Katalog-Anhang (Raumprogramm-Auszug pro Plan).
6. **Schläfer-Art:** Plan nennt `mechaniker`, Katalog kennt die Art nicht → "art" bleibt leer.
7. Kein Prüfer-Fehler, keine Parser-Abweichung zur Box (A16-Nachbau und echtes `--poi-pruefen` stimmen überein).

## 6. Urteil
**Technisch: BESTANDEN** (Exit 0, 0 Fehler, 0 Warnungen, Vorschau in Intakt/Zerstört/Ruine fehlerfrei gebaut).
**Gegen Plan 06: TEILWEISE** – Tor 3×3 statt 5×3, Endraum ≠ Teilelager, keine Hinterhoftür, Flachdach statt Satteldach, mehrere Planmöbel fehlen. **Gestalterisch: gut** (7DTD-POI-Niveau in Fassade, Licht, Vertikalität; deutlich über Musterhaus). Freigabe: **FREIGEGEBEN mit Auflagen** (Auflagen = Funde 1–4).

## 7. Dateien (Box: /workspace/gebaeude_bauer_master_prompt/gegentest_v1_2/)
- pc_pruefer_bericht.json, pc_pruefer_ausgabe.txt
- vorschau/*.png (PC: `I:\LordSurvival\_gegentest_v1_2\vorschau\`)
- Empfohlene Bilder: vorschau/i_aussen_front.png · vorschau/i_aussen_ost_nebentuer.png · vorschau/i_schnitt_eg_schraeg.png · vorschau/i_innen_nacht_i3_montage_grube.png (Ruine-Fund: vorschau/r_aussen_hoch.png)
