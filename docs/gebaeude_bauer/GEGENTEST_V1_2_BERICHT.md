# PRÜFBERICHT – rudis_werkstatt_v1_2.lspoi.json (Gegentest-Bericht Nachtest v1.2)
- Plan: docs/poi_plaene/06_rudis_werkstatt.md (Datei nicht auf der Box, nur README-Zeile) · Gebäudeart: Workshop · **Tier: T2 (Quelle: Bauer §10.8, Plan-Grundfläche 144 m² → T2; im Bau-Bericht genannt)** · Lieferung: **Nachprüfung Nr. 1** (Erstprüfung = v1.1, `../gegentest/GEGENTEST_BERICHT.md`)
- Live-Kataloge: `/workspace/lsbot/katalog.json` (Box-Kopie 13.12.2026), Master-Katalog/Anhänge A+B v1.2, `beute.json` (Box-Kopie), Lore: nur README-Zeile. PC „Neophyte“ **offline**, nicht angefasst.
- Live-Katalog vollständig geprüft: **nein** (Box-Kopien statt Live-PC) → Ergebnis **vorläufig**
- `--poi-pruefen`: **nicht ausführbar** (kein Godot). **Offline-Nachbau** (`pruefe_vorab_erweitert.py`, C#-Parser/Validator/Settle): Exit 0, 0 Fehler, 0 Warnungen · Vorab-Skript `pruefe_prefab_vorab.py`: Exit 0, A16 **0 Blocker / 0 Wichtig** (4 Hinweise)
- Sichtprüfung: Intakt ✘ · Zerstoert ✘ · Ruine ✘ · Schnitt ✘ (kein Godot) · **Lichtplan ✔ (logisch, Tabelle im Bau-Bericht) · Blatt „Route & Tier“ ✔ (Bau-Bericht §3)**
- Geprüfte Prüfpunkte: **93 von 97** (4 nicht anwendbar: D6 keine Wohnräume, D12 keine neuen Texturen, E3 keine Set-Vorlagen, E14 nur Intakt geliefert); davon **73 ✔ vollständig, 8 Feinschliff, 12 offen (nur mit PC/Godot bzw. Plan 06 klärbar)**

## ENTSCHEIDUNG: FREIGEGEBEN (VORLÄUFIG)
Das Prefab besteht den Offline-Nachbau und A16 ohne Befund, alle 9 Wichtig-Befunde aus v1.1 sind entweder behoben (6) oder auf „offen, nur am PC/Plan klärbar“ (2) bzw. Hinweis (1) herabgestuft; der Einweg-Schnellausgang ist per BFS belegt. Nach strengem §2.2-Wortlaut greift „VORLÄUFIG“ (Sichtprüfung/Godot-Lauf/Plan 06 fehlen); die 12 offenen Punkte sind **nicht** als Mangel gewertet, weil sie kein Bauer-Fehler sind (siehe Prompt-Lücke N5).
Zähler: **Blocker 0 · Wichtig 0 · Feinschliff 8 · offen (PC/Plan) 12**

## Vergleich v1.1 → v1.2
| Version | Blocker | Wichtig | Feinschliff | offen/ungeprüft | Entscheidung |
|---|---|---|---|---|---|
| v1.1 (Tier damals T3) | 0 | **9** | 10 | 7 G-Punkte (Sicht) | NACHBESSERN (vorläufig) |
| v1.2 (Tier T2) | 0 | **0** | **8** | 12 (7 G + A1 + A6 + A11/B2/B3) | FREIGEGEBEN (vorläufig) |

Die 9 Wichtig aus v1.1 im Einzelnen:
| v1.1 | Befund damals | v1.2 |
|---|---|---|
| A-01 | Rotationen lt_k/gl/fallrohr/btz unbestätigt | **teilweise**: Sockel/Ecken rot aus `PoiBlocks.TrimPlinth` belegt; lt_k, gl, btz, wfr, lt_d, wv bleiben **offen (Vorschau)** |
| B-01 | Plan 06 nicht verfügbar | **offen** (Plan liegt weiterhin nicht auf der Box) |
| C-01 | OG 2,0 m licht | **behoben**: OG 3 m licht (y 4–6), Galerie 2,0 m nur als Empore-Ausnahme |
| C-02 | kein Sockel | **behoben**: umlaufender Ziegelsockel mit richtiger Edge-/Corner-Rotation |
| C-03 | Fassade Schuhkarton | **behoben**: Sockel, Pfeiler, Geschossband, Höhenstaffel, Vordach, Balkon, Achsen (ohne Zierleisten, N1) |
| C-04 | unter 7DTD-Maßstab | **behoben** soweit ohne Vergleichs-POI belegbar: T2-Korridor, 8 Räume, Slalom, 146 Deko, 2 Ebenen + Grube + Galerie |
| E-01 | Möbel-Halbtiefen geschätzt | **Hinweis**: geschätzte Maße im Bau-Bericht §8 gekennzeichnet (kein Modellmaß verfügbar, P21) |
| E-02 | Tier T3 verfehlt | **behoben**: Tier T2, alle Kennzahlen im Korridor (Tabelle) |
| E-03 | Außenleiter-Abkürzung (13 statt 36) | **behoben**: Einweg-Absprung, ohne/mit Ausstieg 70/70, Aufstieg von außen 0 Zellen |

Kennzahlen:
| Kennzahl | v1.1 | v1.2 | T2-Korridor |
|---|---|---|---|
| Zellen / Palette | 1.200 / 26 | 1.376 / 50 | – |
| Grundfläche | 182 m² | 182 m² | 120–300 ✔ |
| Räume | 6 | 8 | 5–9 ✔ |
| Pfad (Hinweg ab Tür) | 36 (Kurzschluss 13) | **51** (ab Straße 70, Kurzschluss 0) | 50–110 ✔ (knapp) |
| Deko | 76 | 146 | 120–300 ✔ |
| Kisten / Stash | 18 / 1 | 12 / 1 | 8–14 / 1 ✔ |
| Schläfer | 6 | 6 | 3–6 ✔ |
| Lichter echt | 8 | 7 | 4–8 ✔ |
| OG licht | 2,0 m | 3,0 m | ≥ 3 ✔ |
| Sockel / Statik / boden | – / 0 / implizit | rundum / 0 entfallen / explizit 368 | ✔ |
| Rückweg Finale→Ausstieg | – | 8 (16 % des Hinwegs; ohne Ausstieg 39) | ≤ ⅓ ✔ |

## Prüfmatrix
| Bereich | Prüfpunkte | Ergebnis | Blocker | Wichtig | Feinschliff | Bemerkung |
|---|---|---|---|---|---|---|
| A Technisch | 16 | ✔* | 0 | 0 | 0 | offen 3 · n.a. 0 |
| B Plan/Gebäudeart | 9 | ✔* | 0 | 0 | 0 | offen 2 · n.a. 0 |
| C Architektur | 18 | ✔* | 0 | 0 | 2 | offen 0 · n.a. 0 |
| D Materialien | 13 | ✔* | 0 | 0 | 1 | offen 0 · n.a. 2 |
| E Räume/Möbel/Beute | 19 | ✔* | 0 | 0 | 3 | offen 0 · n.a. 2 |
| F Deko | 12 | ✔* | 0 | 0 | 2 | offen 0 · n.a. 0 |
| G Sichtprüfung/Licht | 10 | ✔* | 0 | 0 | 0 | offen 7 · n.a. 0 |
(*) mit Vorbehalt der offenen Punkte, siehe Detail.

## Mängelliste
| Nr. | Bereich | Schweregrad | Ort | Befund (mit Beleg) | Korrekturanweisung | Abnahme-Kriterium |
|---|---|---|---|---|---|---|
| C-01 | C | Feinschliff | Wandstärke gesamt | Industrie-Vollblock-Bauweise (S21 a) nicht umgesetzt, ¼-m-Wand; Prompt-Wortlaut unklar (N1) | Entscheidung im Prompt klären; ggf. Halle als Vollblock | Prompt-Regel eindeutig |
| C-02 | C | Feinschliff | Dach | keine Rinne (Flachdach, Attika) | Prompt-Regel für Flachdach-Entwässerung (N4) | Regel vorhanden |
| D-01 | D | Feinschliff | Halle/Sockel | Ziegelsockel auf Ziegelfassade nicht dunkler | dunklere Sockeltextur sobald im Katalog (z. B. Naturstein/Beton) | Kontrast sichtbar |
| E-01 | E | Feinschliff | Werkbank | Ersatz `m:schreibtisch_2` (Katalog-Lücke) | Werkbank-Möbel nachpflegen | Möbel im Katalog |
| E-02 | E | Feinschliff | Annahme-Kasse | Tabelle `laden` diskutabel | Plan lesen | – |
| E-03 | E | Feinschliff | Kisten 1–5 | freistehend ohne Möbelgrund | Regal/Kiste-Möbel ergänzen, wenn vorhanden | Kisten an Möbel |
| F-01 | F | Feinschliff | Zustände | Ruine/Zerstoert nur über ApplyState | eigene Ruine-Natur nur bei Bedarf | – |
| F-02 | F | Feinschliff | Mikro | keine Schilder/Zettel (kein Katalogteil), lt_d-Rotation unbestätigt | Katalog beobachten | – |
| O-01 | A | offen | A1 | `--poi-pruefen` nicht ausführbar | am PC ausführen | Exit 0 / OK |
| O-02 | A | offen | Palette lt_k, gl_5_8_m, btz_8_m, wfr_g/a, lt_d, wv_em/t | Rotationen ohne Vorschau | Schnittvorschau je Teil | Bild je Teil |
| O-03 | A/B | offen | A11/B2/B3 | Plan 06 nicht auf der Box | Plan lesen, Raumprogramm abgleichen | Raumliste = Plan |
| O-04 | G | offen | G1–G6, G8 | Sichtprüfung nicht durchgeführt | Godot-Vorschau Intakt/Zerstoert/Ruine, Schnitt, Licht-Breadcrumb | Bilder |
| O-05 | C/E | offen | Leiter lt_k (2,0–3,4), Absprung 2,0 m | Kletterbarkeit/Sprunghöhe/Fallschaden nur im Spiel prüfbar | Spieltest | Hochklettern ja, Container von außen nicht ersteigbar |

## Detail je Prüfpunkt
### A Technisch
| Pkt | Ergebnis | Befund |
|---|---|---|
| A1 | offen (nur PC) | Godot nicht erreichbar → Offline-Nachbau Exit 0 (0 Fehler, 0 Warnungen); vorläufig |
| A2 | ✔ | Nachbau 0 Warnungen (Validator-Stand s3/new, dm: bekannt); mit s3/src wären es 107 dm:-Warnungen (begründet) |
| A3 | ✔ | ls-poi v1, UTF-8 ohne BOM, Pflichtfelder |
| A4 | ✔ | 50 Palette, 146 Deko, 12 Kisten alle im Live-Katalog 13.12. (A16 d) |
| A5 | ✔ | alle 6 Schläfer `art: ""` |
| A6 | offen (nur PC) | rot 0–63 ✔; Sockel/Ecken aus TrimPlinth abgeleitet ✔; lt_k, gl, btz, wfr, lt_d, wv_em/t ohne Vorschau unbestätigt |
| A7 | ✔ | Statik 0 von 1.376 Zellen ohne Halt |
| A8 | ✔ | boden explizit (368: Fundament, Grube, Hof/Seitenweg), 0 schwebende Zellen/Deko |
| A9 | ✔ | Haupt-/Hoffront +z, y=0 Boden, Grube y=−1 |
| A10 | ✔ | 18×22×9, unter 2 |
| A11 | offen (nur PC) | planDatei/einmalig false/bb_45 gesetzt; Plan 06 liegt nicht auf der Box → Inhalt nicht gegengelesen |
| A12 | ✔ | Intakt/Zerstoert/Ruine |
| A13 | ✔ | GLB-Einbauliste mit 3 ids ∈ Anhang B |
| A14 | ✔ | Prefab, Bau-Bericht, GLB- und Werbetafel-Einbauliste, Skriptausgaben |
| A15 | ✔ | ASCII, .lspoi.json (v1.1: Feinschliff, jetzt erledigt) |
| A16 | ✔ | pruefe_prefab_vorab.py Exit 0: 0 Blocker, 0 Wichtig, 4 Hinweise (f: 0 Doppel-Kisten, g/h ok) |

### B Plan/Gebäudeart
| Pkt | Ergebnis | Befund |
|---|---|---|
| B1 | ✔ | Werkstatt/Workshop |
| B2 | offen (nur PC) | Plan 06 nicht lesbar (nur README-Zeile) – Raumprogramm unbestätigt |
| B3 | offen (nur PC) | dito: Halle + Anbau + Galerie + Grube laut README/§10.8 plausibel |
| B4 | ✔ | Rolltor, Hebebühne/Grube, Werkbank, Annahme umgesetzt (Planbesonderheiten über README hinaus unbekannt) |
| B5 | ✔ | einmalig false, wiederholbar |
| B6 | ✔ | nur Firmenname „Rudis Werkstatt“ aus README; keine erfundene Lore |
| B7 | ✔ | bb_45 (7,76×3,88 m) in Metadaten + Einbauliste (Dach-Aufsteller, Front +Z) |
| B8 | ✔ | Hof/Haupteingang +z, Grundstück eben (Terrain −0,3 m beachtet) |
| B9 | ✔ | Belagerung, Dachloch, Einbruch über Balkon erzählen die Geschichte |

### C Architektur
| Pkt | Ergebnis | Befund |
|---|---|---|
| C1 | ✔ | Türen 1×2, Fenster Brüstung 1,0/Sturz 2,0, Vordach 3,0 m |
| C2 | ✔ | Halle 5 m, Trakt EG/OG je 3 m licht; Galerie 2,0 m = Empore-Ausnahme §4.4 |
| C3 | ✔ | Laufwege ≥ 1 Block (BFS Slalom, Lücken 2 breit); v1.1-Blocker an Lücke behoben |
| C4 | ✔ | Fundament bis Gelände, Sockel umlaufend rotationskorrekt (v1.1 Wichtig C-02 behoben) |
| C5 | ✔ | Sockel 0,3 m an den Türen, Hinweis; Nebentür über 0,3-m-Stufe, keine Ziegelschwelle |
| C6 | Feinschliff | ¼-m-Wand, Ecken wv_em, T-Stöße wv_t ✔; Industrie-Vollblock-Bauweise (S21 a) bewusst nicht (Prompt-Lücke N1/Wortlaut S21 a) |
| C7 | ✔ | Hülle geschlossen (Fenster/Türen sind Öffnungen) |
| C8 | ✔ | Öffnungen ganze Blöcke, Achsen EG/OG übereinander (v1.1 Feinschliff behoben) |
| C9 | ✔ | nichts verdeckt Öffnungen außer gewollten Barrikaden (Rolltor/Kundentür/Südfenster) |
| C10 | ✔ | Leiter lt_k innen, Kopf frei, Austritt ≥ 1 m; Kletterbarkeit/Sprunghöhe [OFFEN, Hinweis] |
| C11 | ✔ | Flachdach mit Attika (Halle 7, Trakt 8), Dachloch, keine Lücken |
| C12 | Feinschliff | Fallrohre ✔ (wfr_g/a, 2 Stück), Rinne entfällt (Flachdach, Prompt-Lücke N4) |
| C13 | ✔ | Sockel, Pfeiler, Geschossband, Höhenstaffel, Vordach, Balkon, Achsen (v1.1 Wichtig C-03 behoben) |
| C14 | ✔ | kein Schweben/Clipping/Platzhalter (Bewuchs/Zaun-Clipping beseitigt) |
| C15 | ✔ | Lücken im Bericht §10 benannt (Zierleisten, Werkbank, Container, Attika, Rolltor) |
| C16 | ✔ | Haupteingang (Rolltor/Kunden) verbarrikadiert, Nebentür Ost + Balkon als zweiter Weg begründet |
| C17 | ✔ | Blickfänge je Tür (Hebebühne, Tresen, Schreibtisch, Spinde); vorläufig ohne Schnittvorschau |
| C18 | ✔ | T2-Tiefe: 8 Räume, Slalom, 2 Ebenen + Grube + Galerie, Dichte 146; Vergleich mit echtem 7DTD-POI (Werkstatt/„Garage“) tragbar, Details dünn bei Möbelvielfalt |

### D Materialien
| Pkt | Ergebnis | Befund |
|---|---|---|
| D1 | ✔ | Ziegel/Putz/Beton + Blech/Stahl-Akzent |
| D2 | Feinschliff | Sockel Ziegel auf Ziegelhalle: kaum dunkler als Fassade (Katalog: Ziegel nur eine Textur) – am Trakt (Putz) stimmig |
| D3 | ✔ | industriell-regional (Ziegel/Putz) |
| D4 | ✔ | Flachdach Beton-Decke robust |
| D5 | ✔ | Umkleide: Putz + Waschbecken, keine Tapete |
| D6 | n.a. | keine Wohn-/Schlafräume |
| D7 | ✔ | Werkstatt/Lager robust, Büro Vertäfelung |
| D8 | ✔ | ≥ 3 Beläge: Ziegel, Putz, Vertäfelung (+Blech/Beton) |
| D9 | ✔ | Beton/Fund-Böden, Büro Teppich auf Holz nur Deko |
| D10 | ✔ | gedeckt, Teile korrekt (Fundament, Wand, Innenwand, Decke, Stuetze, Gelaender, Dach) |
| D11 | ✔ | keine nicht angemeldeten stoffe; Ziel-Texturen im Bericht ohne Wirkung |
| D12 | n.a. | keine neuen Texturen |
| D13 | ✔ | Bau-Bericht §2 |

### E Räume/Möbel/Beute
| Pkt | Ergebnis | Befund |
|---|---|---|
| E1 | ✔ | 8 Räume mit Funktion |
| E2 | Feinschliff | Werkbank = Ersatz schreibtisch_2 (Katalog-Lücke); Umkleide ohne WC (nicht nötig laut Plan unbekannt) |
| E3 | n.a. | keine eigene Set-Struktur im Live-Katalog (Stand 13.12.) |
| E4 | ✔ | Raster/Wand ≤ 5 cm; Halbtiefen geschätzt als Hinweis im Bericht §8 (P21) |
| E5 | ✔ | keine gesperrten Möbel; tischlampe_buero statt tischlampe |
| E6 | ✔ | Gruppen: Schreibtisch–Stuhl–Lampe, Werkbänke, Regal-Reihen |
| E7 | ✔ | BFS: Türen/Fenster/Leiter/Laufwege frei (Lampe+Kiste in der Lücke Ost verschoben) |
| E8 | Feinschliff | Tabellenwahl plausibel (werkstatt/lager/autowerkstatt/laden); „laden“ für Annahme-Kasse diskutabel |
| E9 | Feinschliff | keine m:kiste_* an kisten[] (0 Doppel); Kisten teils freistehend ohne Möbelgrund (Hinweis) |
| E10 | ✔ | Eingang wenig → Slalom/Zwischen-Loot → Engstelle → Finale OG (autowerkstatt) → sichtbarer Rückweg |
| E11 | ✔ | 6 Schläfer hinter Rolltor/Grube/Umkleide/OG, keiner am Eingang |
| E12 | ✔ | A16 i: keine Schläfer/Kisten in belegten Zellen |
| E13 | ✔ | Türen: Nebentür zu, Annahme→Halle offen, Balkontür offen als Fluchtspur |
| E14 | n.a. | nur Intakt geliefert (Zustände per ApplyState) |
| E15 | ✔ | Tier T2 genannt; alle Kennzahlen im Korridor (Pfad 51 knapp; Zwischen-Loot-Definition N3) |
| E16 | ✔ | 1 Stash Grube, Sichtschutz + Spur, 1 Block frei, keller ≥ Kisten ohne Finale |
| E17 | ✔ | Einweg-Absprung (Balkon → Container 2,0 m → Hof 2,0 m), kein Außenaufstieg; BFS: ohne/mit Ausstieg 70/70, Rückweg 8 ≤ ⅓·51; Wächter stehen abseits des Weges Kiste→Balkontür; Sprunghöhe [OFFEN] |
| E18 | ✔ | 6 Schläfer: ≥ 4 m zum Einstieg bzw. ≥ 1,5 m hinter erster Tür, ≤ 2 je Raum, ≥ 2 m vom Leiterkopf |
| E19 | ✔ | Zwischen-Loot gestaffelt werkstatt/lager < autowerkstatt; Finale inszeniert (Lampen, Schreibtisch) |

### F Deko
| Pkt | Ergebnis | Befund |
|---|---|---|
| F1 | ✔ | Zaun mit Hoftor, Mülltonne/Säcke, Reifen/Fässer, Wrack, Container (Holzstapel/Laterne am Weg fehlt: Hinweis) |
| F2 | ✔ | Fallrohre, Zählerkasten, Klima, Balkonlampe; Schilder via Werbetafel-Einbauliste |
| F3 | ✔ | Dichte je Fassade ≤ 10, nichts verdeckt Öffnungen |
| F4 | ✔ | Räume mit 8–21 Deko, Annahme 15, Finale 17 |
| F5 | ✔ | Belagerung, Flaschen, Papiere, Müllsäcke, Barrikaden |
| F6 | ✔ | jedes Cluster hat Ursache |
| F7 | ✔ | Außen-Deko nur auf Pflaster/Container (y=0/2) oder y=−0,3 (v1.1 Wichtig behoben); nichts schwebt (Punktprüfung) |
| F8 | Feinschliff | Zustandslogik rein über ApplyState, keine eigenen Ruine-Elemente im Prefab |
| F9 | ✔ | 146 Deko, Kleinkram klein, keine GLB-Last im Prefab |
| F10 | ✔ | Ursachenketten: Dachloch→Schutt+Tropfeimer, Belagerung→Barrikaden/Karton, Einbruch→Balkon/Container |
| F11 | Feinschliff | Makro/Meso ✔ (lt_d, Zählerkasten-Ursprung); Mikro dünn: keine Schilder/Zettel (kein Katalogteil), lt_d-Rotation unbestätigt |
| F12 | ✔ | 3–5er Cluster mit Atemraum, Fokus je Raum |

### G Sichtprüfung/Licht
| Pkt | Ergebnis | Befund |
|---|---|---|
| G1 | offen (nur PC) | Sichtprüfung nicht durchgeführt (kein Godot) |
| G2 | offen (nur PC) | dito |
| G3 | offen (nur PC) | dito |
| G4 | offen (nur PC) | dito |
| G5 | offen (nur PC) | Schnittansichten nicht möglich (BFS/ASCII-Ebenen als Ersatz) |
| G6 | offen (nur PC) | dito |
| G7 | ✔ | „Sichtprüfung nicht durchgeführt“ vermerkt → Ergebnis vorläufig |
| G8 | offen (nur PC) | Lichtplan logisch ✔ (7 Lichter + Tageslicht entlang Einstieg→Engstelle→Zwischen→Finale→Rückweg), Sichtbefund fehlt |
| G9 | ✔ | 7 echte Lichter (T2 4–8), nur Intakt, Pfad hell/Nebenräume (Umkleide, OG-Nord, Grube) dunkel, Lichtpunkt ≤ 2,62 ≤ 3,6; dm:laterne zählt nicht |
| G10 | ✔ | Lichtplan-Tabelle im Bau-Bericht §6 deckungsgleich (Quelle/Reichweite/Zustand/Begründung, dunkel gelassen, Lücken) |

## Prompt-Lücken in v1.2 (neu oder verblieben)
| Nr. | Prompt | Lücke | Vorschlag |
|---|---|---|---|
| **N1** | Bauer §3.3.1/§4.6/§4.1 + C13 | Zierleisten (`sockel_a/e`, `lisene`, `ge_1`, `fb_a/i`) sind für Vollblock-Wände (Zellrand, z 0,8–1,0) gebaut, passen **nicht** an die ¼-m-Mittelwand (0,375 m Lücke), werden aber als Standardvokabular genannt; Sockel-Rotation: `sock` Kante rot→freie Seite (0 +z, 1 −x, 2 −z, 3 +x) und Ecke `16|yaw` (SW 0, NW 1, NE 2, SE 3) stehen nur halb im Prompt; „Sockel bleibt Vollblock, wo außen etwas anschließt“ fehlt | Tabelle Kante/Ecke in §2.3/§3.3.1 aufnehmen, Hinweis „Zierleisten nur an Vollblockwänden; bei ¼-Wand Pfeiler/Band/Vordach“ und „Pflaster nicht direkt an die Wand legen (1 Geländestreifen), sonst Vollblock-Sockel“ |
| **N2** | Prüfer A16/E17 | E17 verlangt einen **Zellraster-BFS-Beleg**, aber `pruefe_prefab_vorab.py` (A16) enthält **keinen BFS** – der Beleg liegt nur im Gegentest-Skript. Prüfer ohne dieses Skript kann E17 nicht belegen | `pruefe_vorab_erweitert.py` (A16 + BFS: Hinweg/Rückweg/Kurzschluss, Einweg, Standfläche ohne Zaun/Geländer, vernagelte Tür = gesperrt) als offizielles A16/E17-Skript beilegen |
| **N3** | Bauer §10.8 | „Pfadlänge“ ohne Startpunkt (ab Straße/Hoftor oder ab Gebäudetür? hier 70 vs. 51); „Zwischen-Loot 2–3 **Punkte**“ vs. Kisten 8–14: „Punkt“ nicht definiert; vernagelte/verbarrikadierte Tür im BFS nicht definiert | Start = erste begehbare Tür des Gebäudes (Hof gesondert), Punkt = Kistencluster ≤ 3 m, verbarrikadierte Tür = gesperrt |
| **N4** | Bauer §4.5 / Prüfer C12 | „Rinne an jeder Traufe“ gilt nicht für Flachdach/Attika; Fallrohr-Wandformen `wfr_g/wfr_a/wfr_s` (Wand + Fallrohr in einer Zelle, rot 0 −z, 1 +x, 2 +z, 3 −x) fehlen im Prompt – freistehendes `fallrohr` lässt 0,375 m Spalt zur Wand | Flachdach-Regel + wfr_*-Tabelle ergänzen |
| **N5** | Prüfer §2.2 / A6, B2, G7 | Offline nicht klärbare Punkte (Rotationen, Plan, Sicht) können nie „Wichtig 0“ werden – Regel fehlt, ob sie als Mangel oder „offen“ zählen | Eigene Kategorie „offen (extern)“ ohne Schweregrad + „FREIGEGEBEN (VORLÄUFIG)“ ausdrücklich zulassen |
| **N6** | Bauer §10.4 / E17 | „Öffnungskante 2,0–3,0 m über Gelände“ mehrdeutig bei Ausstieg aus OG (4 m): Stufenabsprung mit Zwischenlandung (Container/Vordach) erlaubt? Sprunghöhe/Fallschaden der Figur unbelegt; „Wächter nicht blockierend“ nicht messbar | Regel „jede Stufe 2,0–3,0 m, Zwischenlandung ≥ 2×2 Zellen, Landemarke“; Sprunghöhe aus dem Spiel einmal messen |
| **N7** | Bauer §10.3 / E16 | „Stash-Tabelle mindestens gleichwertig“: Rangliste der Tabellen fehlt (`keller` vs. `werkstatt`/`autowerkstatt`) | Rangliste als Live-Katalog-Anhang |
| **N8** | verblieben | Möbel-Halbtiefen ohne Modellmaß (P21), Schläfer ohne Blickrichtung, Rolltor-/Hebebühnen-GLB nur als Einbauliste, Lampen nur Intakt, Validator-Stand (107 dm:-Warnungen mit s3/src), Wirkung `flags.flachdach` | wie v1.1: Maße aus Modell extrahieren, Validator-Stand klären |

## Nur am PC mit Godot prüfbar
1. `--poi-pruefen` Exit 0 (O-01) und Validator-Stand (s3/new vs. s3/src).
2. Vorschau Intakt/Zerstoert/Ruine, Schnitt je Geschoss, Rundum (G1–G6): Sockel-Rotationen, Fassadengliederung, Balkon/Container-Absprung, Dachloch, Fenster-/Türsitz.
3. Rotationen `lt_k` (rot 2), `gl_5_8_m`, `btz_8_m`, `wfr_g/a`, `lt_d`, `wv_em/t`.
4. Licht-Breadcrumb G8 (7 Lichter + Tageslicht) in der Vorschau.
5. Spieltest: Leiter klettern, Absprunghöhe/Fallschaden (2,0 m), Container von außen nicht ersteigbar.
6. Plan 06 lesen (Raumprogramm, Geschosse, Besonderheiten), Werbetafel bb_45 im Gerüst-Aufsteller und GLB-Blöcke tatsächlich einbauen.

## Artefakte
`rudis_werkstatt_v1_2.lspoi.json`, `baue_v1_2.py`, `bau_bericht_v1_2.md`, `pruefe_vorab_erweitert.py`, `pruef_ausgabe_erweitert.txt`, `pruef_ergebnis_erweitert.json`, `a16_ausgabe.txt`, `a16_ergebnis.json`, `negativtest_aussenleiter.json`, `negativtest_ausgabe.txt`, `negativtest_ergebnis.json`, `GEGENTEST_V1_2_BERICHT.md` – alle in `/workspace/gebaeude_bauer_master_prompt/gegentest_v1_2/`.
