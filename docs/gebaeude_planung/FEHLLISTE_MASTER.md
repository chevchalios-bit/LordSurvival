# FEHLLISTE MASTER (Gebäudeplaner, 15.12.2026)

Auftrag Lord 15.12. 09:22–09:24: „Erst alles auf Blöcke/Assets setzen“ – der Gebäudeplaner prüft, was an Blöcken/Assets für **alle Lore-Gebäude** und für **sehr viele Privathäuser in sehr vielen Variationen** fehlt. Hausbau ruht, bis alles da ist. Regeln: eigene Blöcke vor Fab, Fab nur wo Eigenbau in AAA nicht machbar; Vollblock Werkstatt/Gewerbe/Nutzbauten; Lampe je Raum; Schild je Nicht-Privatgebäude.

## 1. Methode und Stand
- Quelle Soll: alle Bau-Blätter 01–13, 22, 23, 25, 32, 49 (269 Einträge mit konkreter ID) plus Typ-Analyse für die noch ungeplanten Lore-Gebäude und Privathäuser (Abschnitte 4 und 5).
- Quelle Ist: `_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json` (Stand 15.12. ca. 09:20, 973 Einträge, davon 808 Baublöcke ls_block_*/bb_block_*). Der Block-Bauer hat seit Mittag der Fehllisten schon vieles geliefert (z. B. Vordächer 36, Theken 36, Grabsteine 33, Kirchenteile 18, Regale 18, Dachrinnen 15, Fallrohre 12, Preismast 4, Hallenleuchten 4).
- Automatischer Abgleich: `ABGLEICH_KATALOG_15-12.md` (Zeile je Eintrag, Treffer, Status).
- Ergebnis: **269 Einträge – 71 vorhanden, 105 teilweise (ähnlicher Block da, Variante/Zustand prüfen), 93 fehlen.** Treffer sind Schlüsselwort-Vergleiche; der Block-Bauer bestätigt vor Streichung.

| Gebäude | vorhanden | teilweise | fehlt |
|---|---:|---:|---:|
| Autohaus Böhmer (12) | 1 | 4 | 4 |
| Apotheke (23) | 1 | 4 | 6 |
| Birkenhof (02) | 3 | 7 | 7 |
| Bäckerei (03) | 6 | 4 | 5 |
| Bank (25) | 0 | 6 | 3 |
| Depot (08) | 1 | 7 | 4 |
| Feuerwehr (04) | 5 | 7 | 7 |
| Landgasthof (13) | 0 | 6 | 9 |
| Krankenhaus (07) | 2 | 7 | 3 |
| Kirche (05) | 1 | 5 | 3 |
| Krause (22) | 0 | 2 | 1 |
| Kolben & Co (22) | 0 | 2 | 2 |
| Metzgerei (32) | 3 | 5 | 2 |
| Reifen Bauer (22) | 0 | 2 | 2 |
| Schuppen (49) | 0 | 0 | 1 |
| Supermarkt (10) | 4 | 6 | 8 |
| Landtank (01) Pflicht | 22 | 8 | 5 |
| Wohnhaus (49) | 3 | 4 | 2 |
| Werkstatt (06) Pflicht | 17 | 16 | 15 |
| Zapfhaus (09) | 2 | 3 | 4 |

## 2. Was nach Abgleich wirklich fehlt (Gebäude-Pflichtliste, nur Status „fehlt“)
Vollständig in `ABGLEICH_KATALOG_15-12.md` (Filter „fehlt“). Prio A der Bau-Blätter bleibt Prio A. Hauptgruppen der Lücken:
1. **Schilder/Embleme mit austauschbarer Textur** (Hofschild, Ausleger Bäckerei/Apotheke/Metzgerei, Wirtshausschild, Sperrgebiet-/Warnschilder, Feuerwehr-/Kolben-/Jakobsmuschel-Embleme, Notaufnahme-Leuchtschild, touristisches Braunschild, Gebäudenummern): **eine Schildfamilie** (Wand, Ausleger, Pfosten, Relief, Leuchtkasten) mit Textursatz je Gebäude. Prio A.
2. **Innenausstattung als Blöcke** (Betten, Sofas, Küchen, Kicker, Kachelofen, Garderobe, Truckerlounge, Feldbett, Doppelstockbett, Tiefkühltruhe, Einkaufswagen, Obstkisten, Vitrinen, Teigmaschine, Kaffeemaschine, Café-Tische): sehr dünn belegt. Möbel laufen bisher als Einzelmodelle (Asset-Thread, `assets/KATALOG.md`), nicht als Blöcke. **Entscheid nötig (Lord):** Möbel weiter als Modelle im Möbelraster oder als ls_block-Familie? Planer-Empfehlung: Möbel bleiben Modelle (MultiMesh, Möbelraster), aber Eigenbau statt Fab, und die Blockfamilie deckt nur Wand-/Reihen-/Stationsteile ab.
3. **Spezialgeräte** (Waschportal, Abgas-Absaugung, Kletterwand, Mehl-/Teigmaschinen, Röntgen/OP, Leichenkeller, Funk-/Leitstelle, Hofbackofen): Prio B, je Gebäudeart.
4. **Markierungen/Decals** (Stellplätze, Zufahrten, Ölflecken): TA/VFX, keine Blöcke.
5. **Ruinen-Varianten je Gebäude**: Zustand Zerstört/Völlig zerstört; Block-Bauer liefert `_zerbrochen/_umgekippt/_verbrannt`-Varianten (schon gelebte Praxis im Katalog), Planer fordert sie für jede neue Familie.

## 3. Nicht verwendete, aber schon vorhandene Blöcke
Für den Gebäude-Bauer: Zerstörungs-Varianten (`*_zerbrochen`, `*_umgekippt`, `*_verbrannt`) sind im Katalog bereits mitgeliefert; Bauer nutzt sie in Zustand Zerstört. Fremdmodelle (Fab/Sketchfab) werden nach Lords Regel nur noch mit Begründung verbaut.

## 4. Noch nicht geplante Lore-Gebäude (14–78): Typ-Lücken nach Katalog-Schnell-Index
Der Schnell-Index (Masterkatalog Abschn. 2) zeigt je Typ, was es gibt. Gebäudeplaner-Befund je Typ (fehlend, ohne Einzelplanung; Einzelblätter folgen im Sparmodus gebündelt):
| Typ (Pläne) | Vorhanden | Fehlt (Prio A/B) |
|---|---|---|
| JVA, Amtsgericht, Kreishaus (27, 55, 69, 70) | Zellentüren, Gitterwand, Wachturm-Fenster, Richterbank, Amtsschalter, Aktenschrank, Stacheldrahtzaun, Schlagbaum | A: Wappen/Emblem, Wartebank, Aktenregal-Rollwagen, Gerichtssaal-Bank-Set, Zellenpritsche, Hofgang-Gitter, Besucherschleuse, Fahnenmasten, Amtsschilder; B: Metalldetektor-Rahmen, Wachhäuschen, Sirene |
| Schule, Kita, Berufskolleg (67, 68) | Spindwand, Tafelwand, Schultisch/-stuhl, Dach-Oberlicht, Zaun/Tore | A: Pausenhof-Set (Bänke, Fahrradständer, Basketballkorb), Turnhalle (Matten, Reck, Basketballanlage, Bodenmarkierung), Kita-Kleinmöbel/Garderobe, Schulbus-Haltestelle, Klassenschilder; B: Chemiesaal/Werkstatt-Labor, Aula-Bühne, Mensa-Theke |
| Bahnhof, RMB, Bahnübergang (18, 56) | Gleise (26), Bahnsteigkante, Schranken, Signal, Andreaskreuz, Telefonzelle | A: Bahnsteigdach (Stahl/Glas, Ecke/Ende), Fahrkartenautomat, Bahnhofsuhr, Anzeigetafel, Bänke, Unterführung/Treppe, Güterschuppen-Tor, Prellbock ✓; B: Fahrradständer, Gepäckwagen, Kiosk, Signalbrücke |
| Post, Bank (59, 60, 61) | Briefkasten-Anlage, Paketstation, Schalter, Tresor, Geldautomat | A: Postschalter, Paketregal, Schließfach-Wand, Posthorn-Emblem; B: Postauto-Stellplatz |
| Polizei, THR, Rettung (50, 52, 53) | Zellentüren, Panzerglas, Kontrollpunkt, Sandsack | A: Wachtresen, Waffenschrank-Reihe, Fahrzeughalle THR, Heli-Pad-Markierung, Blaulicht-Mast, Wappen-Schilder; B: Verhörraum-Set |
| Praxen, Zahnarzt, Tierarzt (24) | Klinik-Trennwand, Jalousie | A: Behandlungsstuhl/-liege, Zahnarztstuhl + Lampe, Röntgen, Wartebank, Tresen, Schilder; B: Tierarzt-OP-Tisch, Käfigwand |
| Wasser, Kraftwerk, Stadtwerke, Klärwerk (57, 58, 76) | Rohre, Schieber, Trafo, Gitterrost, Stahltreppe | A: Tankwand/Behälter (rund, 3 Größen), Klärbecken-Rand/Geländer, Kühlturm-Segment, Turbinenhalle-Kran, Hochspannungs-Mast/Isolatoren, Schaltwarte-Pult, Umspannwerk-Zaun; B: Leitungen/Kabeltrassen, Pumpe, Schlammsilo |
| Landhandel, Silo, Hof (77, 44, 35) | Silo-Trichter, Laderampe, Hoftor | A: Siloturm-Segment (rund, hoch), Förderschnecke, Fahrzeugwaage, Getreidekasten, Futtersilo, Brennstoff-Lager (Tank, Kohle-Boxen), Agrarmaschinen-Halle-Tor; B: Saatgut-Regale |
| Industrie, Fabrik, Gewerbepark, Hallen (28, 29, 42, 43, 45–48, 53) | Förderband, Rolltore, Rohre, Rinnen | A: Hallenbinder/-kran, Industriekamin, Lagertanks, Palettenregal hoch, Laderampen mit Dock-Leveler, Maschinensockel, Werkstatt-Kleinbetrieb-Sets (3D-Druck-Station, Fliesen-Ausstellung, Türen-Ausstellung, Fitnessgeräte, Logistik-Fördertechnik); B: Spänesilo, Schweißstraße |
| Steinbruch, Bergwerk, Kalk/Basalt (45, 65, 66) | Loren-Schienen, Förderband, Käfigleiter | A: Brecher/Mühle, Förderturm (Schacht), Halde/Schüttkegel-Block, Silo, Sprengkammer-Tür; B: Seilbahn-Stütze |
| Flugplatz (75) | Hangar-Schiebetor, Windsack-Mast | A: Tower-Aufbau, Tankwagen-Stand, Rollfeld-Befeuerung (aus), Hangar-Vorfeld-Markierung, Segelflugzeug-Halterung; B: Flugzeugmodelle (Modell, Fab nur wenn Eigenbau nicht AAA) |
| Sport, Stadion, Therme, Camping, Hotels (74, 38–40, 62–64) | Kinosessel, Zauntore | A: Tribüne (Stufen, Sitzschalen), Flutlichtmast, Fußballtore/Spielfeldlinien, Umkleide-Reihen, Schwimmbecken-Rand/Treppe/Sprungturm, Rezeption, Hotelzimmer-Set, Zelt, Wohnwagen, Mobilheim A–E (Wandsets), Camping-Sanitär; B: Kegelbahn, Sauna |
| Radio, TV, Zeitung (71, 72, 59) | Schallwand, Rollendruck, Funkmast | A: Regiepult, Kamera-Kran, On-Air-Leuchte, Mikrofonarm, Redaktions-Tische, Antennenschüssel-Gestell; B: Plakatwände |
| Baumarkt, Möbelhaus, Elektromarkt, Gartencenter, Einkaufszentrum (15, 17, 19, 29, 30, 41) | Rolltore, Rampe | A: Hochregal Lager, Gartencenter-Regale/Pflanztische/Folientunnel, Möbel-Ausstellung (Küchen-/Schlafzimmer-Inseln), Elektro-Regalwand, Rolltreppe (Center), Kundenwagen, Parkdeck-Rampe; B: Brunnen, Aufzug |
| Marktplatz, Gastro, Bar, Kino (31, 33, 13, 47) | Gasthof-Tresen, Kino, Markise | A: Marktstand, Brunnen (3×3), Laternen, Bänke, Pergola, Bar-Hocker, Zapfsäule Bar, Pizzaofen, Grillstation, Sitzgarnituren, Kinoleinwand, Popcornmaschine; B: Springbrunnen |
| Kleinbetriebe Handwerk (43, 48) | Werkbank-Rollschrank, Rolltore | A: Schreinerei (Hobelbank, Sägen), Dachdecker-Lager (Gerüst ✓), Galabau/Gerüstbau-Hof (Rohrgerüste, Paletten), Tischler; B: Lackiererei-Kabine |
| Friedhof, Kapelle, Denkmal (05b) | Grabsteine 33, Tor, Mauer | A: Kapelle/Leichenhalle-Teile, Urnenwand ✓, Wegkreuze; B: Gruft-Tür |
| Bunker, Zivilschutz (54) | Bunkertüren 4, Luken, Panzerschott | A: Notstrom/Lüftungsaggregat, Etagenbetten, Druckschleuse, Warnschilder (Zivilschutz); B: Wasserfilter |
| Bahnbetriebswerk, Lokschuppen (56) | Gleise | A: Drehscheibe, Lokschuppen-Tor, Wasserkran, Kohlenbunker; B: Rangierlok-Stand |
| Wohnpark Sonnenhang, Mehrfamilienhaus (47) | Balkontüren, Müllbox, Briefkastenanlage | A: Balkon-Set (Platte, Geländer, Konsole, Trennwand), Treppenhaus-Tür, Klingelanlage, Wäschespinne, Spielplatz, Tiefgaragen-Rampe, Flachdach-Attika ✓; B: Aufzug |
Alle diese Typen bekommen im Sparmodus gebündelt Einzelblätter (Mobilheimpark, Baumarkt, Army Surplus, Baustoffe, Bahnhof als nächste). Die Gruppierung oben ist die **Block-Bauer-Vorschau**, damit die Familien schon jetzt angelegt werden können.

## 5. Privathäuser in sehr vielen Variationen (Baukasten-Bedarf)
Lord 15.12.: „sehr viele Privathäuser in sehr vielen Variationen, gleiche Typen nicht nah beieinander“ (S15). Planung: Variation entsteht durch **Kombination** aus Hausgrundtyp × Dachform × Fassade × Anbau × Eingang × Farbpalette × Zustand × Garten, nicht durch Einzelmodelle.
**Ziele (Mindestumfang, Planer-Vorschlag, Lord bestätigt/ändert):**
| Dimension | Ziel | Stand im Katalog | Fehlt |
|---|---:|---|---|
| Grundrisstypen (sichtbar verschieden) | ≥ 24 | Plan 49: 5 Haus-Variationen | 19 weitere Typen: Bungalow, Einfamilienhaus Satteldach, Winkelhaus, Doppelhaus, Reihenhaus-Zeile, Reihenendhaus, Altbau Ziegel mit Anbau, Fertighaus 90er, Siedlungshaus 50er, Gründerzeit-Stadthaus, Villa, Fachwerkhaus, Blockhaus, Landhaus, Arbeiterhaus, Hofhaus, Mehrfamilienhaus 3–4 Geschosse, Wohnblock, Dachgeschoss-Haus (Kniestock), Split-Level am Hang |
| Dachformen/Deckungen | ≥ 10 | Basis 334 Dachformen; Gaube 2 | Deckungs-Materialien als BMat/Textur: Ziegel rot/braun/anthrazit, Schiefer, Eternit, Bitumen, Wellblech, Reet, Schindel, Moosdach; Dachüberstände, Ortgang-Ecken (K1) |
| Fassaden | ≥ 14 | BMat: Putz, Ziegel, Holz, Schindel, Tapete u. a. | Klinker, Riemchen, Stülpschalung ✓, Eternit-Schindel, Rauputz, Sichtbeton, Fachwerk-Set, Sockel-Varianten, 12 Putzfarben, Verfall-Stufen (Moos, Risse, Graffiti) |
| Fenster/Türen-Stile | ≥ 12 je | Fenster 6 ✓ animiert, Haustür 1 | Haustüren in 8 Stilen (Holz, Glas, Stahl, Altbau mit Oberlicht, Landhaus), Fenster mit Sprossen/Rundbogen/Rahmenfarben, Fensterbank, Sturz, Rollladenkasten |
| Anbauten | ≥ 12 | Erker 3, Gaube 2, Schornstein 1 | Veranda, Terrasse mit Pergola, Balkon (Platte/Geländer/Konsole), Vordach Haustür, Windfang, Carport, Garage ✓ (Tore), Wintergarten, Außentreppe, Kellerabgang, Anbau Pult, Schuppen-Anbau |
| Haustechnik | – | Rinnen 15, Fallrohr 12, Klima ✓, Solar ✓ | Zählerkasten, Gasanschluss, Sat-Schüssel, Antenne, Regentonne, Blitzableiter (opt.) |
| Garten/Umfeld | ≥ 20 Teile | Zaun-Sets 14, Zauntore ✓, Müllbox ✓ | Hecke (3 Formen), Beet, Hochbeet, Komposter, Gartenhaus, Schaukel, Sandkasten, Trampolin, Pool klein, Wäscheleine/-spinne, Gartenmöbel, Briefkasten ✓, Hausnummer |
| Innenräume je Haus | 8 Raumarten × 3 Stile | Möbel 42 als Modelle (Katalog), Deko 109 | Küchenzeile (Unterschrank/Oberschrank/Eck/Spüle) im 1,00-Raster, Bad (Wanne, Dusche, WC ✓, Waschtisch ✓), Schlafzimmer (Bett, Schrank, Kommode), Wohnzimmer (Sofa, Sessel, TV, Regal), Kinderzimmer, Flur (Garderobe), Keller, Dachboden; Lampen je Raum (Stehlampe, Pendel, Tischlampe, Wandlampe) |
| Wandbeläge/Böden | ≥ 8 / ≥ 8 | BMat Tapete, Vertäfelung, Fliesen ✓ | Tapetenmuster (6), Raufaser, Fliese Wand/Boden Varianten, Dielen, Parkett, Laminat, Teppich, PVC, Estrich |
| Zustände | 3 | – | je Block `_zerbrochen/_umgekippt/_verbrannt/_ruine` |
**Folge für den Block-Bauer:** Priorität nach Häufigkeit im Spiel: (1) Anbau-Familie (Veranda/Balkon/Terrasse/Vordach/Windfang/Carport), (2) Haustür- und Fensterstile, (3) Dachdeckungen/Fassaden als Material-Varianten (TA/Material, nur geringe Geometrie), (4) Garten-Set, (5) Küchen-/Bad-/Schlafzimmer-Reihenmöbel, (6) Lampenfamilie je Raum.
**Folge für die Pläne:** Plan 49 wird um ≥ 19 Haustypen erweitert (Planer liefert Typentafel im nächsten Sparmodus-Schritt); Generator wählt Typ, Dach, Fassade, Palette per Seed; „gleiche Typen nicht nah beieinander“ (S15) mit Mindestabstand-Test je Typ.

## 6. Reihenfolge für den Block-Bauer
1. Schildfamilie (Textur austauschbar) – blockiert fast jedes Nicht-Privatgebäude.
2. Anbau-Familie Privathaus (Veranda, Balkon, Terrasse, Vordach, Windfang, Carport) + Haustüren/Fensterstile.
3. Vollblock-Wandsets Putz/Klinker/Holz/Wellblech/Fliese (Gewerbe + Nutzbauten).
4. Lampenfamilie (Hallen, Pendel, Wand, Tisch, Stehlampe, Außen).
5. Gebäudespezifisch nach den Fehllisten P1–P23 (Rest „fehlt“ und „teilweise“).
6. Spezialgruppen der ungeplanten Typen (Abschnitt 4), beginnend mit Bahnhof, Schule, Industrie, Wasser/Energie.
7. Möbel-Eigenbau statt Fab nach Entscheid in Abschnitt 2.
Hausbau ruht, bis 1–5 fertig und im Spielkatalog angemeldet sind (Lord 15.12.).

## 7. Varianten- und Zustandsregel (Lord 15.12. 09:25: „nicht an Blöcken geizen, gerne mehrere Varianten von einem Block in verschiedenen Zuständen“)
Gilt für **jeden** Block und jedes Asset in allen Fehllisten (P1–P23, Abschnitte 2–6), auch wenn die Zeile nur einen Namen nennt.
**Zustands-Matrix je Blockfamilie (Minimum):**
| Zustand | Suffix | Inhalt |
|---|---|---|
| heil / intakt | `_heil` (Basis, ohne Suffix) | sauber, leichte Gebrauchsspuren |
| verwittert | `_verwittert` | Farbe blättert, Rost, Moos, Schmutz nach Ursache (Regen unter Rinne, Rost an Schraube) |
| beschädigt | `_beschaedigt` | Löcher, Risse, verbogen, Scheibe gesprungen, Teile fehlen |
| zerstört | `_zerstoert` | Trümmer-/Ruinenform, bleibt Block mit Kollision nach Form |
| je nach Art zusätzlich | `_umgekippt`, `_verbrannt`, `_ueberwuchert`, `_zerbrochen` | Möbel/Schilder/Lampen/Zäune/Tore |
**Mehrere Geometrie-Varianten je Zustand:** mind. 3 Varianten (a/b/c) für häufige Blöcke (Wand, Dach, Zaun, Tür, Fenster, Schild, Lampe, Möbel, Deko), mind. 2 für seltene Spezialblöcke. Varianten unterscheiden sich in Form/Detail, nicht nur in der Farbe (Farbvarianten über TA/Material).
**Benennung:** `ls_block_<familie>_<name>_<zustand>_<a|b|c>`; Animationsblöcke (Türen, Tore, Rolltore, Klappen) behalten Clips `open`/`close` in jedem Zustand, in `_zerstoert` fest offen oder ohne Clip.
**Reihenfolge:** erst `heil` + `beschaedigt` + `zerstoert` je Familie (Mindestsatz, damit Gebäude-Zustände heil/zerstört/völlig zerstört bauen können, Master S23 c), dann `verwittert`/Sonderzustände. Jeder Block mit QS_CHECK, PBR, gleiche Qualität wie `_neue_bloecke`.
**Zählung:** Die Zahlen in den Fehllisten sind Familien; Block-Bauer meldet die Ist-Zahl der Zustände × Varianten zurück, Planer rechnet den Abgleich neu.

## 8. Entscheide Lord 15.12. 09:30 („Immer Vollblock! Möbel am liebsten Fab“)
- **Alle Gebäude immer Vollblock** (Master S23 a, `Bau.Voll`, 1×1×1 m), auch Kirche, Krankenhaus/Klinikum, Wohnhäuser, Hütten. Damit gelten die Vollblock-Wandsets (Abschnitt 6, Punkt 3) für **alle** Gebäudetypen; Pläne 05/05b/07/07b und 49 werden darauf ausgelegt (Sakralbau: Maßwerk, Strebepfeiler, Gewölbe als Vollblock-Sets; Krankenhaus: Fassaden-/Flursets). Frühere Annahme „Kirche/Krankenhaus nicht Vollblock“ ist hinfällig.
- **Möbel: bevorzugt Fab**, als Modelle (MultiMesh, Möbelraster 1,00), **nur lokal** (nicht pushen, Lizenz-Kennzeichnung nach `docs/LIZENZEN.md`). Dies ist ausdrücklich Lords Entscheid und ersetzt für Möbel die Regel „Eigenbau vor Fab“. Zustandsvarianten (Abschnitt 7) für Möbel: Fab-Modelle plus eigene Zustands-Varianten (umgekippt/zerbrochen/verbrannt) nur, wo Fab keine liefert. Für alle übrigen Blöcke bleibt Eigenbau vor Fab.
- Folge für Liste: Abschnitt 2 „Innenausstattung als Blöcke“ entfällt, stattdessen Fab-Möbelliste je Raumart (Asset-Verteiler/Fab-Bibliothek) im Möbelraster.

## 9. Lord 15.12. 11:43 – Boden, Grundstücke, Ebenen
- **Asphalt oder Schotter überall, wo es Sinn macht:** Zufahrten, Parkplätze, Höfe, Laderampen, Wege, Stellplätze, Tankplätze, Lagerflächen; Gehwege/Plätze Pflaster. Straßen bleiben Geländetextur (Master), die Flächen davor werden als Boden-Blöcke/Decals (Asphalt mit Rissen/Flicken/Markierung/Öl, Schotter mit Spurrillen/Pfützen/Bewuchs, Pflaster) in je ≥3 Varianten und Zuständen gebaut.
- **Grundstücksgrößen und -formen ohne Limit:** rechteckig, L, Eck/Trapez, Keil, U, Hang, Tiefgrundstück, Innenhof u. a.; Größen frei je Seed. Weiche Böschung (S18) bleibt.
- **Mehrere Ebenen:** jedes Blatt kennt Erdgeschoss, Obergeschosse (gleich oder verschieden) und Keller/Tiefgarage, mit Treppen und Aufzug (Treppenhaus-Kern). Bilder zeigen je Ebene einen Grundriss.

## §10 Paket P24 – Militär-/Einsatz-Einrichtung (Lord 16.12. 10:43, nur Anregung durch Mod-Bildtafeln, nicht kopieren)
Später für Militärgebäude (08 Bundeswehr-Depot, 53, 54, 73 u. a.), mehrere auch **zivil** (Polizei 50, Kreisfeuerwehr 51, Rettungsdienst 52, THW 53, Behörden). Kein Bau jetzt, Vorrang haben Tankstelle/Werkstatt. Raster 1,00, Möbel nach `MOEBEL_RASTER.md`, Optik realistisch, Fab-Modelle bevorzugt für Möbel (lokal), eigene Blöcke für Wandmontage/Industrie. Je Block ≥ 3 Geometrie-Varianten, Zustände heil/verwittert/beschädigt/zerstört (+ umgekippt/verbrannt), Verfall V1–V4, Einbaulagen _mitte/_vorn/_hinten bei Wand-/Öffnungsteilen.
| Gruppe | Blöcke (Maße [Plan]) | Zivil-Variante |
|---|---|---|
| Schlafen/Spind | Etagenbett 1×2 (2 Ebenen, 3 Varianten), Feldbett 1×2, Spind 1×1 (offen/zu/aufgebrochen), Spindreihe, Helm-/Rucksackregal 1×1–2×1, Stiefelregal | Polizei: Ruheraum-Liege, Umkleidespind |
| Tische/Büro | Bürotisch 1×2 (3 Formen), Klapptisch 1×2, Kartentisch 2×2, Lagetafel (Wand, 2×1 / 3×2), Pinnwand, Funk-/Kommandopult 2×1, Leitstellenpult, Schreibtisch mit Funkgerät | Polizeiwache: Tresen/Anzeigenaufnahme, Leitstellenpult |
| Werkbänke/Wartung | Werkbank Wartung / Reinigung / Reparatur 2×1 (3 Ausführungen), Teile- und Werkzeugschrank 1×1 (Schubladen offen/zu), Werkzeugwand, Schraubstock | Hausmeister-/Fahrzeugwerkstatt |
| Waffen/Munition | Waffenregal 2×1, Waffenschrank 1×1, Waffentresor 1×1/2×1 (Gitter), Munitionskiste 1×1 (3 Größen, Stapel), Munitionsschrank, Gitterbox | Polizei: Waffenschrank Wache, Asservatenschrank, Tresor |
| Lager/Container | Regale (Stahl, Holz, Palette), Container/Gitterbox, Transportkisten, Feldküche-/Verpflegungsregal, Tonnen | Lager Rettungsdienst/Feuerwehr |
| Licht | Leuchte Decke (Hallen-/Zelle-/Notlicht), Wandleuchte, Flutlicht (Mast/Wand), Handlampe-Halter; Schirm klar/verschmutzt, Birne sichtbar, später Strom | Polizei/Behörde: Leuchtstoffleuchte, Blaulicht-Aufsatz |
| Beschilderung/Info | Karten (Wand, Rahmen), Warnschilder (Gefahr, Sperrgebiet, Zutritt verboten, Munition), Hinweis-/Kompaniebanner, Fahnenmast | Polizei: Hinweistafel, Wappen, Bürgerinformation |
| Zellen/Wache (zivil, auch Militärarrest) | Zellengitter-Tür, Pritsche, Zellentoilette, Verhörtisch | Polizei-Gewahrsam (Blatt 50), JVA (69) |
Planer-Folgeschritt: bei Blatt 08, 50, 51–54, 69, 73 diese Zeilen als Bedarf einordnen und zivile/militärische Variante je Gebäude wählen.

### P24 Funktion je Gruppe (Lord 16.12. 10:44)
**Container-Regel (Lord 16.12. 11:36):** Alles, was ein Behälter ist, also Schränke, Kisten, Kommoden, Theken, Regale, Spinde, Truhen, Tresore, Waffenständer, Schubladenmöbel, ist ein **Container zum Lagern bzw. für Loot** (Slots, Füllgrade sichtbar, Tür/Schublade animiert). In allen Funktion-Spalten und Bau-Blättern so führen; Spiellogik (Container, Loot-Tabellen) beim Spiel-Thread/Game Designer.
| Gruppe | Funktion |
|---|---|
| Schlafen/Spind | Spind, Spindreihe: **animiert** (Tür open/close, Clips) + **Container** (Beute/Lager); Etagenbett/Feldbett statisch, Schlafen optional (Spiel) |
| Tische/Büro | Bürotisch/Schreibtisch: **animiert** (Schubladen) + **Container**; Kartentisch/Lagetafel/Funkpult: statisch bzw. **Anzeige** (Karte/Tafel), später evtl. Funk-Interaktion |
| Werkbänke/Wartung | **Werkbank** (Crafting-Station mit Rezepten) + **Container** (Schubladen animiert); Teile-/Werkzeugschrank: **animiert + Container** |
| Waffen/Munition | Waffenregal/-ständer/-schrank/-tresor: **Anzeige-Container** (eingelagerte Waffen als 3D-Modelle sichtbar, Tür/Gitter animiert, Tresor mit Schloss); Munitionskiste/-schrank: **animiert + Container** |
| Lager/Container | Regale, Gitterbox, Container-Türen: **Container** (Füllgrade 3 Stufen sichtbar), Türen **animiert** |
| Licht | Leuchten: **Strom-Verbraucher** (Strom-Metadaten, ein/aus) |
| Beschilderung/Info | statisch (Textur austauschbar) |
| Zellen/Wache | Zellengitter-Tür: **animiert** + abschließbar |
**Blockbau:** GLB mit Knotenregel wie bei Türen (Rahmen/`-col`, bewegtes Blatt/Schublade `…-col`, Clips open/close), Wurzel-`extras` `container_slots`, `anzeige_slots` (Ankerpunkte `ls_slot_<n>` für die 3D-Waffenmodelle), Station `werkbank` (siehe unten).
**Nicht im Block-/Planer-Bereich, Spiellogik nötig:** Container (Beute/Lager/Inventar), **Anzeige der gelagerten Waffen** (Waffenmodell je Slot sichtbar machen), **Werkbank-Rezepte/Craft-UI** (Undead-Legacy-Regel: Rezepte, Beute, UI) und Strom/Schloss. Zuständig: Spiel-Thread und Game Designer. Block-Bauer liefert nur die Blöcke samt Slots/Ankern, Planer das Bedarfsblatt.

## §11 Container-Regel (alle Familien)
**Container-Regel (Lord 16.12. 11:36):** Alles, was ein Behälter ist, also Schränke, Kisten, Kommoden, Theken, Regale, Spinde, Truhen, Tresore, Waffenständer, Schubladenmöbel, ist ein **Container zum Lagern bzw. für Loot** (Slots, Füllgrade sichtbar, Tür/Schublade animiert). In allen Funktion-Spalten und Bau-Blättern so führen; Spiellogik (Container, Loot-Tabellen) beim Spiel-Thread/Game Designer.
Betrifft u. a. Theken (Bäckerei, Metzger, Apotheke, Bank, Kasse), Regale (Laden, Lager, Bibliothek), Kommoden, Schränke (Küche, Kleider, Werkzeug, Medizin), Kisten/Truhen/Fässer, Spinde, Tresore, Bettkästen, Kühltruhen, Vitrinen.

## 12. Strom-Geräte als Container und Crafting-Stationen (Lord 16.12. 18:47)

Küchen- und Haushaltsgeräte laufen später mit Strom und sind zugleich Lagercontainer und Crafting-Stationen für Essen/Getränke. Jedes Gerät braucht im GLB: Stromanschluss-Punkt (Knoten `strom_in`), Zustände aus/an (Licht, Display), Bedienfläche, bei Container Knoten `anzeige_<n>` (Inhalt sichtbar) und bei Tür/Klappe Knoten `blatt` nach der Animationsregel. Spiellogik (Strom, Station, Container) liegt beim Spiel-Thread/Game Designer.

| Gerätegruppe | Arten | Funktion |
|---|---|---|
| Kochen | Herd/Backofen, Kochfeld, Mikrowelle, Toaster, Wasserkocher, Kaffeemaschine, Fritteuse, Grill, Reiskocher | Crafting Essen/Getränke, Strom |
| Kühlen | Kühlschrank, Gefrierschrank, Kühltruhe, Kühltheke, Getränkekühlschrank, Eismaschine | Container (Haltbarkeit), Strom |
| Spülen/Waschen | Geschirrspüler, Waschmaschine, Trockner | Station/Container, Strom, Wasser |
| Gastro | Kaffeevollautomat, Zapfanlage, Getränkeautomat, Snackautomat, Pizzaofen, Heißluftofen, Wärmetheke | Station/Container, Strom |
| Sonstige Haushaltsgeräte | Mixer, Brotbackautomat, Sodamaschine, Entsafter | Station, Strom |

Einsatz: Küchen und Wohnräume in allen Wohnhaus-Blättern, Gastro in 03, 09, 13, 32, Kantinen in 04, 08, 74. Die 3 Einbaulagen gelten nicht, aber Zustände heil/verwittert/beschädigt/zerstört und Verfallsstufen.

## 13. Steckdosen und Lichtschalter als fertige Assets (Lord 17.12. 17:50)

Eigene, fertige Elektro-Assets, vorhandene Fab-/BlenderKit-/CC0-Modelle statt Eigenbau, KEINE aufgemalte Elektrik in der Wandtextur. IDs und Quellenliste liefert der Block-Bauer nach der Quellenprüfung.

| Teil | Regel | Einbauhöhe |
|---|---|---|
| Lichtschalter | je Raum mind. 1, neben der Tür auf der Schlossseite | ca. 1,05 m |
| Steckdose Wohnraum | mehrere je Raum, an freien Wandstücken | 0,3 m |
| Steckdose Küche | über der Arbeitsplatte (Geräte laut §12) | ca. 1,1 m |
| Steckdose Werkstatt/Halle | Aufputz | 1,1–1,3 m |
| Außen/Feuchtraum | Aufputz mit Klappdeckel | 0,5–1,1 m |

Zustände wie bei allen Blöcken (heil/verwittert/beschädigt/zerstört). Raster: Zierteile ohne eigene Zelle (Wandanbau), dürfen keine Fenster/Türen verdecken.

Quelle (Block-Bauer 17.12. 16:53): fertige Fab-Modelle aus Lords Ladung vom 9.12., nur lokal, noch nicht registriert: Steckdose 1-fach, 3-fach, 4-fach (mit Netzwerkbuchse), Lichtschalter. Schalter auf der Griffseite der Tür. IDs/Maße/Höhen folgen in docs/qs/PLANER_STECKDOSEN.md (Branch claude/bloecke-katalog-anmeldung).
