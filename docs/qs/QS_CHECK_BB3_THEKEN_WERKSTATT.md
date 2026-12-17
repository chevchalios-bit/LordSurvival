# QS_CHECK Block-Bauer 3 – Theken, Regale, Kühlmöbel, Werkbänke, Werkstattgeräte, Leuchten (16.12.2026)

Branch `claude/project-thread-8cqjvh`. Lieferung als Zugangsliste `game/assets/neue_bloecke/zugaenge_bb3.json` + GLB (Absprache BB1: Einmischen auf dem PC mit `neue_bloecke_index.py --nur-zugaenge`). Master v19 S21 (Katalog/Prefab, Blöcke im Raster), S23 (Tankstelle/Werkstatt: „Werkstatt mit … Werkbänken/Regalen und Werkzeugwagen; Lager mit Regalen …; Shop mit … Getränkeregalen und Kasse“), S19 (AAA, nichts grell).

## A – Aufgabe
1. **Zustände** (heil/verwittert/beschädigt/zerstört, Kleinteile zusätzlich umgekippt) für 21 Poly-Haven-Props der Werkstatt (`p30_zustaende.py`): Rost aus Scan per Masken-Bake (Flecken, Hohlräume, Kanten), Schmutz von unten und Staub oben, Teile ab/abgefallen, Verbiegen.
2. **Leuchten** (`p31_leuchten.py`, Lampenregel 15.12.): Glas durchsichtig mit Schmutz aus Scan, Birne sichtbar, Marker `ls_light`, `braucht_strom`, `licht`, `licht_zustand` (intakt/flackernd/aus); Käfigleuchte `kaefigleuchte_industrie_1x1` unter gleicher ID durch eine einzelne Wandleuchte ersetzt (BB1 16.12.), dazu Varianten `_wand_a/_wand_b/_doppelt`.
3. **Eigenbau** (keine Fremdmodelle): Werkbänke 5 Varianten (`p32`, Bedrunka+Hirth/Lista-Bauart, RAL 7035/5012/6011/3000, Multiplex 40 mm, Lochwand 10/38 mm), Ladenregale 5 (`p33`, Tegometall-Bauart, Wand hoch/niedrig, Gondel, Gondelkopf), Kassentheken 7 (`p34`, gerade 1×1/2×1, Ende, Ecke, Klappe-Durchgang, 3 Farben, HPL-Front), Kühlmöbel 5 (`p35`, Glastür 1/2/3-türig, Kopf in Farbe, Eistruhe mit Glasschiebedeckel).
4. **Container-Regel (Lord 16.12. 11:36):** jeder Behälter ist Container. Index-Feld `container: {slots, beute}` (Werkbank 24 + Station, Theke 16, Kühlschrank 18/30/42, Eistruhe 20, Ladenregal 24, Lagerwagen 30, Werkzeugwagen 20, Werkzeugkasten 12, Werkzeugkiste 8, Schweißwagen 9, Regale 24, Kanister 4, Fässer 6; zerstört halbe Slots). Schubladen/Türen/Klappen/Deckel sind Knoten `schublade_n`/`tuer_n` mit Clips `open`/`close` (Knotenregel wie Tore, `Interactables.CreateAnimated`): Schubladen mit Kasten fahren 80 % aus, Türen schwenken 100° am Anschlag gegenüber dem Griff, Thekenklappe klappt hoch, Eistruhendeckel schiebt. Korpus der Werkbank-Container hohl (Innenraum, Fachboden). Zerstört/umgekippt: starr (Tür/Schublade verklemmt), weiter Container.

## G – Geprüft (Selbstnote streng, Lehre 15.12.: Threads bewerten ~1,5 zu hoch)
| Familie | heil | Zustände | Bemerkung |
|---|---|---|---|
| Werkstatt-Props Poly Haven (Bohrmaschinen, Kompressor, Wagen, Fässer, Kanister, Generator, Schraubstock …) | 8,5 | 8 | Scans gut; zerstört verbogen + Teile am Boden, könnte noch stärker verbeult sein |
| Leuchten | 8,5 | 8 | Birne durch Schmutzglas sichtbar (Bild von unten) |
| Werkbänke | 8 | 7,5 | Schubladen öffnen geprüft (Bild offen/zu); Holzplatte im Zustand vergraut statt Rost |
| Ladenregale | 8 | 7,5 | ohne Ware (Ware = eigene Deko) |
| Kassentheken | 7 | 7 | schlicht, Ecke mit Überschneidung → Nacharbeit |
| Kühlmöbel | 8 | 7,5 | Glas durchsichtig, Türen schwenken |
Damit noch **nicht 9**: keine Discord-Abgabe, QS-Abgabe als Zwischenstand. Nacharbeit: Theke (Kantenprofile, Fußleiste, Ecke), verbeulte statt gebogene Zerstörung für Möbel, Ware in Regalen/Kühlschrank als eigene Deko-Blöcke.

## M – Maßstab
Alle Maße in der Zugangsliste aus dem GLB gemessen ([B,H,T]), Fußpunkt unten Mitte, Front +Z. Zustände bleiben in den Zellen des heilen Blocks (`raster_halten`: Überstand durch Neigen/Verbiegen/Fallteile wird auf ganze Zellen zurückgeführt). Regal Stahlrahmen A war in der Quelle Dezimeter (11 m) → `skala 0.1`, beide Stahlrahmenregale auf 2 Blöcke Höhe (`zellen`). Theke Tiefe 0,70 (+0,12 Kundenablage), Arbeitshöhe 0,90, Ablage 1,05; Werkbank 0,84 hoch, 0,75 tief; Kühlschrank 0,6 m je Tür, 2,0 hoch.

## P – Leistung
Poly-Haven-Props auf 20–30 k Dreiecke dezimiert, Eigenbau 2–15 k. Bilder: `p30_verkleinern.py` (JPEG q88, max 2048 px, unter 1 m Blockgröße 1024, einfarbige Lackbilder 512), danach `p30_extern.py`: gemeinsamer Texturordner `bb3/tex` per uri (wie BB2), 217 GLB 300 → 197 MB – Beispiel Kompressor+Werkbank 25 → 8 MB. Kollision: Konvexhülle ~180 Flächen (Props) bzw. Kasten (Eigenbau). Ein Material je Teil-Zustand, Glas einzelnes Alpha-Netz. LOD/Culling: Godot-Import-LOD (generiert) + Sichtweite des Deko-Laders; Messung im gebündelten PC-Lauf (BB1).

## V – Vorher/Nachher, Bauweise
Vorher: Kasten-Requisiten bzw. Fab-Theken nur lokal (Note 6–8). Nachher: `docs/qs/bilder_bb3/eigenbau_zustaende.png` (Kühlschrank, Ladenregal, Werkbank Lochwand, Theke je heil→zerstört), `container_offen_zu.png` (Schubladen/Türen/Thekenklappe über Clip open). Bauweise wie 7 Days: Möbel sind Blöcke im Raster (Grundfläche ganze Zellen), Container mit Slots, Funktionsknoten. **Spielnachweis: offen** – läuft im gebündelten Godot-Lauf über BB1 (Import, `NeueBloeckeTest`, `ContainerBloeckeTest`, 2–3 Spielbilder). Ohne Spielbild keine 9 (Lehre 16.12. Klinker).

## Quellenprüfung
7 Days (Referenz für Container/Station, keine Übernahme), Lords Fab-Theken (Megascans, nur lokal → nicht pushbar, darum Eigenbau), Poly Haven CC0 (gesichtet: alle Werkstatt-/Licht-Modelle, Kits wie mounted_fluorescent_lights verworfen), BlenderKit (PC, nicht erreichbar aus der Cloud). Referenzfotos (Wikimedia Commons): Kühlregal „Canned soft drinks in a shop fridge, São Paulo“ (CC0), Ladenregal „Empty supermarket shelves in Australian supermarket 03“ (CC BY-SA 4.0), Werkbank „Garage Workbench“ (CC BY 2.0), Kompressor „Sealey SA5020 50 Litre Compressor“ (CC BY 2.0), Theke „Brødr. Hanssens Auto … Counter“ (CC BY-SA 4.0); Werkbank-Maße nach Herstellerblättern Bedrunka+Hirth/Lista. Referenztafeln mit Foto daneben: auf dem PC (Cloud hat keinen Zugriff auf Commons-Bilder).

## Test
`game/src/Tests/ContainerBloeckeTest.cs` (neu, im TestRunner): Container-Slots 1–64 mit Beutegruppe, alle BB3-Behälter angemeldet; animierte GLB haben Clips open/close, alle Knoten vorhanden, Ruhelage = zu, open bewegt. `dotnet build` in der Cloud grün; Godot-Lauf über BB1.

## Master-Abgleich
S21 (Katalog-/Deko-Index, ganze Zellen), S23 (Werkstatt/Shop-Ausstattung, keine Kasten-Requisiten), S19 (AAA, Lampen ohne Emission, Licht über Marker), Lord-Regeln 15./16.12. (Varianten 4–5 + ≥3 Zustände, Container, Funktionsblöcke, Lampenregel, nur CC0 pushen). Lizenzen: `docs/LIZENZEN.md` Abschnitt „Block-Bauer 3“.

## Nachtrag 16.12.: Zweisäulen-Hebebühne (p37_hebebuehne.py)
- Eigenbau (kein Fremdmodell), Texturen Poly Haven CC0 (rusty_metal_02, rust_coarse_01). Quellenprüfung: 7DtD hat keine Hebebühne als Block, Poly Haven/ambientCG ohne passendes Modell → Eigenbau.
- Varianten: enzianblau, feuerrot, signalgelb, lichtgrau (Portal 4,00 m) + bodenplatte_enzianblau (3,00 m, ohne Portal); je heil/verwittert/beschaedigt/zerstoert = 20 Blöcke.
- Maß M: 3,85 × 4,00 × 1,87 m (Zellen 4×4×2), Säulenabstand 3,24 m, passt für Pkw laut MASSPRUEFUNG Werkstatt.
- Funktion: station, animiert (hub_1/hub_2 heben Schlitten + Arme 1,80 m, Clips open/close, Ruhelage unten). Kollision nur Säulen + Traverse (Auto fährt durch).
- Ehrliche Note: heil 8, Zustände 7,5. Spielnachweis offen (BB1-Bündellauf).

## Nachtrag 16.12.: Preismast / Preisstele TK-01 (p38_preismast.py)
- Eigenbau; Beton Poly Haven concrete_wall_006 (CC0), Lack-/Alu-Rauheit aus rusty_metal_02 (CC0), Schildgrafik selbst gezeichnet (Liberation Sans, OFL). Quellenprüfung: 7DtD/Poly Haven ohne Preismast; Datenblätter pwm Totem/Ministar als Maßreferenz.
- 5 Bauarten: Pylon 1x5, Rohrmast 1x5, Zweibein 2x6 (mit Infofeld), Stele 1x3, Betonstele 1x3; je heil/verwittert/beschaedigt/zerstoert = 20 Blöcke (bb3/tankstelle). Alle Maße in ganzen Zellen (B ≤ 1,00 bzw. 2,00 m).
- Lore (Master v19 S23, Plan 01): Landtank 24h mit Diesel 1,64 / Super E10 1,71 / Propan 0,89; übrige Bauarten tragen generische Lore-Namen (Lore 2.7). Tauschbilder für alle 9 Namen in bb3/tankstelle/tausch (Materialien schild_logo/schild_preis/schild_info, UV 0..1 je Feld).
- Zustände: Schildtexturen je Zustand selbst gealtert (Ausbleichen/Vergilben, Läufer, Risse, fehlende Prisma-Ziffern, ausgebrochene Acrylstücke mit sichtbarer Röhre), p30 überbackt schild_* nicht mehr; Metall/Beton über p30. Kein Umkippen (Lord 14:07), nur Schiefstand in der Zelle.
- Licht: Marker ls_light im Logokasten, braucht_strom, licht_zustand an/an/flackert/aus.
- Ehrliche Note: heil 8, zerstört 8, verwittert 7,5. Spielnachweis offen (BB1-Bündellauf).

## Nachtrag 16.12.: Schilder TK-16/TK-17 (p39_schilder.py)
- Eigenbau, Grafik selbst gezeichnet (eigene vereinfachte Piktogramme, keine Kopie von Normzeichen-Dateien), Metall Poly Haven CC0.
- Dachschild (Leuchtkasten 0,80 m, Alu-Profil, Konsolen): 2x1, 3x1, 4x1, 24h-Modul 1x1, Außenecke 1x1; Tauschbild je Lore-Name (bb3/schilder/tausch).
- Hinweisschilder: Pfosten (Rauchverbot, Motor aus, Einfahrt, Ausfahrt, Feuerlöscher), Doppelpfosten (Rauchverbot + Motor aus), Wand (Rauchverbot, Motor aus, Feuerlöscher, Hausnummer), Wand quer (Einfahrt, Ausfahrt).
- Einbaulagen _mitte/_vorn/_hinten für alle außer Eckmodul (Lord 16.12. 07:05), je 4 Zustände: 196 Blöcke.
- Zustände: Acryl (Dachschild) Risse/Ausbrüche, Blechschilder Einschüsse/Kratzer/Folienabplatzer, schief in der Zelle, nichts fällt heraus.
- Ehrliche Note: Dachschild 8, Hinweisschilder 8 (Piktogramme "Motor aus" noch schwach lesbar). Spielnachweis offen.

## Nachtrag 16.12.: Tankstellen-Dach TK-02 (p40_tankdach.py) – Stand, noch nicht abgabereif
- Eigenbau, Beton Poly Haven CC0, Alterung selbst gerechnet (keine Fremdtextur). Ersetzt den PC-Bestand (Wellblech/Blende, Note ~6, nicht im Repo).
- 1x1-Zellen: feld, feld_leuchte (ls_light, braucht_strom), rand, rand_ecke, rand_rinne, stuetze, stuetze_fuss; Blende in 3 Markenfarben; je heil/verwittert/beschaedigt/zerstoert = 68 Blöcke (bb3/tankstelle). Untersicht auf z=0 der Dachzelle, Stütze stößt stumpf an.
- Zustände: Lamellen fehlen/aufgeklappt (nur nach oben, nie unter die Zelle), Blende gerissen und eingedrückt (≤2,5 cm), Unterkappe/Folie weg, Diffusor fehlt; Alu-Verbund kreidet statt zu rosten.
- Ehrliche Note: heil 8, zerstört 7 (Blende zeigt Rasterlinien, Wiederholung je Zelle). Spielnachweis offen.

## Nachtrag 16.12. abends: BB1-Spielbefund Lauf 3ecd4e47 und Audit alte Blöcke
- Rost (BB1 7,5: zerstörter Kühlschrank weiß-fleckig, Lagerwagen orange). Ursache belegt per Probelauf (eine Änderung je Schritt): Grundierung linear 0,13 + 7 % Band erschien im Spiel als helle Inseln, Hohlraummaske über ganze Flächen. Neu in p30_zustaende.py: Grundierung dunkelgrau 0,05, Band 2,5 %, AO-Gewicht 0,5, Rost ×(0,42/0,31/0,24) dunkelbraun, Aufbruch-Rauschen Maßstab 9 / Gewicht 0,45. Probebilder Blender (Kühlschrank/Werkbank/Lagerwagen zerstört) ohne helle Flecken. Alle p30-Zustände neu gerechnet. Spielnachweis offen.
- Umkippen: Lord-Regel 16.12. 14:07 (Zerstörtes kippt nie um) → keine neuen _umgekippt-Zustände mehr; 26 vorhandene _umgekippt-Einträge samt GLB entfernt (Lords Ja 16.12. 16:41 Berlin).
- Hebebühne (BB1 7,5, „mehr Detail an Säulen und Armen“): Säulen mit Kantenverstärkung, Langlöchern, Knotenblechen, Hydraulikzylinder + Kettenrolle im Schlitz, Schaum-Kantenschutz, Typen-/Last-/Warn-/Bedienschild; Arme als Kastenprofil 130×100 mit Teleskop, Stirnkragen, Zahnsegment-Arretierung, Sechskantspindel, geripptem Gummiteller, Höhenadapter; Traverse mit Untergurten, Eckblechen, Schaum-Abschaltbügel, Endschalter, Schlauch mit Schellen; Aggregat mit Kühlrippen, Schauglas, Not-Aus-Pilz. Maß 3,85 × 4,00 × ≤1,97 m (Arme 0,91 m). Ehrliche Note heil 8,5–9 (Blender), Spielnachweis offen.
- Preismast (BB1 8,5): Pylon-Unterteil mit Service-Piktogrammen (Shop, Bistro, Waschen, Luft) statt leerer Fläche. Note 8,5–9 (Blender).
- Zapfsäule (neue Familie, Lord 16.12. 17:36: alte Blöcke werden im alten Look aufgewertet, nicht ersetzt): p41_zapfsaeule.py, Referenz Datenblätter Tokheim Quantium 510 / Wayne Helix (Bauart, nicht kopiert). IDs ls_block_zapfsaeule_mpd_<super|diesel|propan>_landtank_1x2 + mpd_super_freie_tankstelle / mpd_super_tank_und_rast. Zustände: Display/Topper gealtert (Risse, Ausbrüche), beschädigt 1 Ventil fehlt, zerstört Tür aufgebrochen (Messwerk/Pumpe sichtbar), 2 Ventile abgerissen, Schlauchenden am Boden. Korpus 0,76 × 1,96 × 0,50 m, mit Ventilen ≤ 0,97 m (1×1-Zelle, 2 hoch). LCD-Rechner, Topper, Edelstahltüren, farbige Zapfventile, hängende Schläuche; braucht_strom. Je heil/verwittert/beschaedigt/zerstoert. Ehrliche Note heil 8,5 (Blender).
- Zapfinsel Beton (neue Familie, alte zapfinsel_sockel_* bleiben): p42_zapfinsel.py, IDs ls_block_zapfinsel_beton_*: gerade 2x1, kurz 1x1, Ende 2x1 (Kopf halbrund + Anfahrschutzbügel 1,0 m), Ecke 2x2 (L + Bügel), Montage 2x1 (Säulen-Montagerahmen); Beton Poly Haven CC0, Kantenwinkel gelb-schwarz. Höhe 0,20. Note heil 8 (Blender).
- Alte Hebebühne ls_block_werkstatt_hebebuehne_3x2 (Audit B1): passt nicht in 3×2 (echte Hebebühne braucht 4 Zellen) → Planer/Gebäude-Bauer nehmen ls_block_hebebuehne_2saeulen_*; Zurückziehen der alten ID nur mit Lords Ja.

## Nachtrag 16.12. abends: alte Blöcke im alten Look aufgewertet (Lord 16.12. 17:36)
- Werkzeugwagen grün (Audit B3, 62c69dc7): Poly Haven tool_cart, gleiche ID, ins 1×1-Raster (0,98 × 0,74 × 0,58), Container 20 Slots (Schubladen), 4 Zustände. Tafel block_katalog/bb3_werkstatt/werkzeugwagen_alt_neu.png. Note 8,5 (Blender).
- Hallenleuchte hängend (Audit B5, 2cb46333): p43_hallenleuchte.py, alter Look (dunkle Wanne, weißer Reflektor, 2 × T8, Schutzgitter, Ketten), hängt an der Zellendecke (z 0,58–1,0), ls_light + braucht_strom; heil/verwittert/beschädigt/abgehängt/zerbrochen. p30 neue Option z_versatz (hängende Blöcke fallen sonst auf den Zellboden). Note 8,5 (Blender).
- Elektroherd (Audit C6, e9bdacea): Poly Haven electric_stove, gleiche ID, jetzt Container 8 Slots "kueche": Backofentür klappt um die Unterkante 88° nach vorn (p36 KLAPPE_UNTEN), Schublade fährt aus; 4 Zustände. p30 neue Option kante=bevel: Kantenmaske per Bevel-Knoten, weil Pointiness bei punktarmen Scanflächen die ganze Seitenwand rostig färbte (Probebild vorher/nachher). Note 8 (Blender).
- Kompressor und Säulenbohrmaschine bleiben unverändert: beide sind schon Poly-Haven-Scans in 2K mit Zuständen; ein Nachbau brächte keinen Gewinn.
- Werkbank rostig, Kfz-Werkbank Rollschrank, Reifenregal, alte Zapfsäulen: nur am PC (Fab-Texturen) → BB1 liefert Referenzbilder mit Maßen nach docs/qs/alt_referenz_bb3/, dann Nachbau im alten Look aus CC0.
- Alte Wurzeldateien bleiben, bis BB1 nach Tafel und Spieltest tauscht. Spielnachweis für alle drei offen (Bündellauf mit e9bdacea).
