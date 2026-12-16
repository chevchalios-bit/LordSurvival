# Gebäude-Planung (Glied 1 der Kette)

Kette (Lord 15.12.2026): **Gebäude-Planer** → Block-Bauer → Gebäude-Bauer (Mega-Prompt v1.3) → Gebäude-Prüfer → Ober-QS.
Der Planer liefert je Gebäude ein **Bau-Blatt** und eine **Fehlliste** (Blöcke, Modelle, Decals, die es im Katalog nicht gibt). Der Gebäude-Bauer startet erst, wenn alle Pflicht-Einträge (Prio A) seiner Fehlliste geliefert und im Spielkatalog angemeldet sind.

## Dateien
| Datei | Inhalt |
|---|---|
| `06_rudis_werkstatt_bau.md` | Bau-Blatt Rudis Werkstatt (Plan 06, 5 Variationen) |
| `FEHLLISTE_06_rudis_werkstatt.md` | Fehlende Blöcke/Modelle/Decals Werkstatt (WS-xx) |
| `01_landtank_bau.md` | Bau-Blatt Landtank 24h (Plan 01, 5 Variationen) |
| `FEHLLISTE_01_landtank.md` | Fehlende Blöcke/Modelle Tankstelle (TK-xx) |
| `FEHLLISTE_GESAMT.md` | Zusammenführung, nach Prio und Block-Bauer-Paket sortiert, mit Überschneidungen |

## Quellen (Stand 15.12.2026, alle auf Lords PC unter `I:\LordSurvival`)
`_billboards\LORE_FIRMEN_MARKEN.md` (Lore, Master v19 S19) · `docs\poi_plaene\01, 06, README` · `_neue_bloecke\LORDSURVIVAL_BLOCK_MASTERKATALOG.md` (377 Einträge, Stand 13.12.), `SET_LUECKEN_ANALYSE.md`, `LORDSURVIVAL_WEITERE_PLAENE.md` · `docs\MOEBEL_RASTER.md` · `assets\KATALOG.md` · Master v19 S19, S23.

## Verbindliche Regeln dieser Blätter
- **Lord 15.12.:** Jeder Wohnraum/Arbeitsraum bekommt eine Lampe (löst den offenen Punkt „Lampe je Raum vs. Breadcrumb-Licht“ im Sinn von S17: Lampe je Raum). Werkstätten und Gewerbe werden in **Vollblock-Bauweise** gebaut wie die Tankstelle (Master v19 S23 a: `Bau.Voll`, 1×1×1 m, keine ¼-m-Flicken).
- Master S19 b/c (einmalig vs. wiederholbar, 4–5 Variationen, nie identisch nebeneinander), S19 f (7-Days-Raster als Richtschnur, begründete Abweichung erlaubt), S23 b/c (keine Low-Poly-/Kasten-Platzhalter, keine sinnfreie Deko).
- Lore wird nicht erfunden. Kennzeichnung: **[Lore]** belegt, **[Plan]** abgeleitet, **[Offen]** Entscheidung nötig. Namen der Lore nur am Lore-Ort.
- Status-Spalte in Fehllisten: **Katalog ✓** = laut Masterkatalog/KATALOG.md vorhanden; **Roh** = Quelle liegt auf dem PC, noch nicht umgewandelt; **fehlt** = neu zu bauen. „Nicht verifiziert“ = Planer konnte die Datei nur über Katalogtext, nicht im Spielstand prüfen (Asset-Verteiler gegenprüfen).

## Regel „Eigene Blöcke aktiv nutzen“ (Lord 15.12. 06:26)
Unsere eigenen Blöcke, die 7 Days nicht hat (Regenrinnen, Fallrohre, animierte GLB-Tore/-Fenster, Billboards/Gerüstblöcke, Schilder, Zäune, Vordächer, Lüftung, Klima, Solar, Ablaufrinnen usw.), werden in **jedem** Bau-Blatt aktiv eingeplant, wo sie passen. Jedes Bau-Blatt führt dazu den Abschnitt „Eigene Blöcke (Pflicht-Einsatz)“ mit Stückzahl-Richtwert je Variante. Der Bauer darf sie nicht weglassen, ohne Begründung im QS_CHECK.

## Regel „Schild/Billboard auf jedem Nicht-Privatgebäude“ (Lord 15.12. 06:28)
Jedes **nicht private** Gebäude (Gewerbe, Tankstelle, Werkstatt, Amt, Klinik, Hof mit Verkauf usw.) bekommt auf seinem Grundstück ein passendes Schild oder Billboard nach der Lore (Tafel bb_xx, falls die Lore eine nennt; sonst generisches Schild im Lore-Stil, Name nach Master S19 c). Jedes Bau-Blatt führt dazu den Abschnitt „Schilder und Billboards“ (Art, Ort auf dem Grundstück, Motiv, Gerüst). Fehlende Schildblöcke stehen in der Fehlliste (Paket P6). Wohnhäuser bleiben ohne Schild (nur Hausnummer).

## Regel „Nicht an Blöcken geizen“ (Lord 15.12. 06:41)
Jedes Gebäude bekommt alle Blöcke, die es glaubwürdig und detailreich machen, inklusive Varianten (je Block mind. 2–3 Optik-Varianten: sauber, verwittert, beschädigt) und gebäudetypischer Spezialblöcke. Im Zweifel steht ein Block mehr auf der Fehlliste. Die Fehllisten enthalten dafür den Abschnitt „Erweiterung großzügig“ (Nummern WSx-/TKx-). Der Block-Bauer entscheidet über Zusammenlegen, nicht über Streichen.

## Entscheidungen Lord 15.12. 08:07 („Alles ja“)
1. **Vollblock auch für Scheunen und Nutzbauten** (Scheune, Stall, Schuppen, Hofladen); Wohnhäuser und Hütten bleiben Musterhaus-Bauweise.
2. **Gasthof (Plan 13) und Bank (Plan 25) bekommen eigene Gebäudearten** (`BuildingKind`-Vergabe nur durch den POI-Designer, nur anhängen): Auftrag an POI-Designer.

Stand 15.12. 08:10: BuildingKind.Inn und BuildingKind.BankBranch angelegt (POI-Designer, g9tovz a2d9e86c); Vollblock für Nutzbauten steht in BAUANLEITUNG §14.

## Regel „Eigene Blöcke vor Fab-Assets“ (Lord 15.12. 08:41)
Beim Planen und Bauen von Gebäuden werden **bevorzugt unsere eigenen Blöcke** (`ls_block_*`, Basisblöcke, Billboard-Gestellblöcke) verwendet, nicht Fab-/Fremd-Assets. Reihenfolge: 1. Basis-/Katalogblock, 2. neuer eigener Block (Fehlliste), 3. nur wenn beides nicht glaubwürdig geht: freigegebenes Fremdmodell (Lizenz in `LIZENZEN.md`). In den Bau-Blättern gelten die als „Roh Fab/Sketchfab/Poly Haven“ genannten Modelle daher nur als **Übergangslösung** und stehen zusätzlich in `FEHLLISTE_GESAMT.md` Abschnitt „Fab-Ersatz“ als Eigenbau-Wunsch.
**Präzisierung Lord 15.12. 08:41:** Fab-/Fremd-Assets nur dort, wo wir **keinen eigenen Block in AAA-Qualität und Detail** hinbekommen (z. B. Fahrzeuge, organisch komplexe Teile). Die Begründung „Eigenbau in AAA nicht machbar“ steht dann im QS_CHECK.

Entscheid 15.12. 09:32 (Lord „Jeweils verschieden“): zwei Kirchen und zwei Krankenhäuser, je einmalig (siehe 05_kirche_bau.md, 07_krankenhaus_bau.md). Plan-Dateien 05/07 müssen entsprechend getrennt werden (Auftrag an POI-Designer/Plan-Pflege).

Stand 15.12. 09:35: BuildingKind für die Doppelungen angelegt (POI-Designer, g9tovz 164d7f5f): Church = St. Jakob (Kirchplatz 1), ChurchYard = St.-Jakobus & Stadtfriedhof (Kirchgasse 2), Hospital = Kreiskrankenhaus, Clinic = Rabenmark-Klinikum. Plan 05/05b, 07/07b.

## Lord 15.12. 09:25 – Varianten und Zustände
„Nicht an Blöcken geizen, gerne mehrere Varianten von einem Block in verschiedenen Zuständen.“ Umgesetzt als Zustands-Matrix (heil, verwittert, beschädigt, zerstört, je Art umgekippt/verbrannt/überwuchert) mit mind. 3 Geometrie-Varianten je häufiger Familie, siehe `FEHLLISTE_MASTER.md` Abschnitt 7. Gilt für alle Fehllisten.

## Lord 15.12. 09:30 – Immer Vollblock, Möbel bevorzugt Fab
Alle Gebäude immer Vollblock (auch Kirche, Krankenhaus, Wohnhäuser). Möbel am liebsten Fab (Modelle, nur lokal). Siehe `FEHLLISTE_MASTER.md` Abschnitt 8.

## Stand 15.12. ~11:30 (Vollgas)
Neue Blätter: 11 Waffen Falk, 14 Mobilheimpark, 15 Baumarkt, 16 Army Surplus, 17 Schröder Baustoffe, 18 Bahnhof, 49b Haustypen-Tafel (26 Typen, Variationsachsen). Offen: BuildingKind `Station` (POI-Designer), Gleis-Familie (Lords Entscheid).

Blätter 19, 20, 21, 24, 26, 27, 28, 29, 30, 31 am 15.12. ~12:00 ergänzt (Vollgas). Stand: 33 Blätter. Nächste: 33–48, 50–78 (nach Typ gebündelt).

Blätter 33–40 am 15.12. ~12:30 ergänzt. Nächste: 41–48, 50–78.

Blätter 41–48 am 15.12. ~13:00 ergänzt (Stand 49 Blätter inkl. 49b). Nächste: 50–78 (gebündelt).

Blätter 50–60 am 15.12. ~13:30 ergänzt. Nächste: 61–78.

Blätter 61–69 am 15.12. ~14:00 ergänzt. Nächste: 70–78.

Blätter 70–78 am 15.12. ~14:30 ergänzt: **alle 78 Lore-Pläne haben jetzt ein Bau-Blatt** (Ausnahmen: 05b/07b Teile von 05/07, Blatt 49b Haustypen). Nächste: Gesamt-Abgleich mit Block-Bauer-Katalog, gemeinsame Familienliste (FEHLLISTE_FAMILIEN.md).

## Lord 15.12. 11:43 – Boden, Grundstücksformen, Ebenen
Asphalt/Schotter überall wo sinnvoll, beliebige Grundstücksgrößen/-formen, Geschosse und Keller mit Treppen/Aufzug. Siehe FEHLLISTE_MASTER §9. Bilder v2: `bilder_v2/` (alle 80 Blätter mit Lageplan, Ebenen, Ansicht).

- **Lord 15.12. 12:03 Maßprüfung:** Ausstattung muss real in die Fläche passen (Hebebühne mit Auto, Fahrzeug, Regal, Bett, Bänke). Gilt für alle Gebäude, Regeln und Richtwerte in `MASSPRUEFUNG.md`; jedes Bau-Blatt hat Abschnitt 6.
- **Lord 15.12. 11:49–12:02:** keine Schuhkartons (gegliederte Baukörper, Dachlandschaft), Isometrie je Blatt, Asphalt/Kies/Pflaster und viel Grundstücks-Deko. Stand: bilder_v3 (6 Blätter), Rest noch bilder_v2.

- **Lord 15.12. 20:43 Markenfarben:** frei wählbar, nur Lursch's 3D Druck (bb_48, Blatt 28) = Grün.

- **Lord 15.12. 20:06 FEST:** Fenster und Türen sind eigene Blöcke, nie Wandblöcke mit Öffnung. In Bau-Blättern, Blockbedarf und Mega-Prompt-Hinweisen so führen.

- **Lord 15.12. 20:09:** je Gebäude mehrere Varianten, jeweils leicht/mittel/stark verfallen (V1–V3), siehe `VERFALLSSTUFEN.md`, Abschnitt 7 in allen Bau-Blättern.
- **Lord 15.12. 20:10:** auch halb zerfallene Gebäude in verschiedenen Stufen (V4, 25/50/75 %), siehe VERFALLSSTUFEN.md.
- **Einbaulagen (Lord 16.12. 06:03–06:05):** Fenster, Türen, Tore, Luken, Zäune, Geländer und Ähnliches gibt es je in drei Lagen im Block: mittig, vorne bündig, hinten bündig (ID-Teil `_mitte` / `_vorn` / `_hinten`). Die Bau-Blätter wählen die Lage je Fassade (außen bündig vorne, innen hinten bündig, Zaun mittig oder an der Grenze), der Block-Bauer baut alle drei.
- **Container-Regel (Lord 16.12. 11:36):** Alles, was ein Behälter ist, also Schränke, Kisten, Kommoden, Theken, Regale, Spinde, Truhen, Tresore, Waffenständer, Schubladenmöbel, ist ein **Container zum Lagern bzw. für Loot** (Slots, Füllgrade sichtbar, Tür/Schublade animiert). In allen Funktion-Spalten und Bau-Blättern so führen; Spiellogik (Container, Loot-Tabellen) beim Spiel-Thread/Game Designer.
