# Master v19 Nachträge Reihe C (aus Branch, unverändert)

- Lord 10.12. 13:20 (Kamin-Freigabe beanstandet): Abstand jeder Öffnung inkl. Laden zu Kamin/Sockel/Anbau ≥ 1 volle Blockzelle freie Wand; Kamin ohne sichtbar versetzte Stufen (zweistufig = P1). Messwert im Bild Pflicht.

## S20 Werkzeug- und Technikentscheidungen (Lord 15.12. 08:52 „Ja, aber alles andere was für uns etwas wäre auch“)
- Physik: Jolt bleibt (in Godot 4.7 eingebaut). Ragdolls nur für die nächsten Zombies mit Obergrenze; Trümmer mit Schlafmodus; die Horde läuft ohne Physikkörper.
- Wegfindung: Horden-Wegfindung als gemeinsames Flussfeld auf dem Blockraster statt Navmesh (Kap. KI/Weg bleibt, Umsetzung Gegner-KI).
- Asset-Pipeline: gltfpack/meshoptimizer (MIT) für Möbel- und POI-GLBs (TA, nach Stufe 6 R2, mit Vorher/Nachher Dreiecke/VRAM/Bild, Eintrag LIZENZEN.md); Impostor für Bäume (seit Stufe 5, Erweiterung Fichten/Rotbuche, Schalter in GRAFIKOPTIONEN); Material Maker als Texturwerkzeug (Block-Bauer).
- VFX: Effekseer nur als Editor; Effekte als Bildfolgen für unser VFX-System, kein Laufzeit-Plugin. Animation: Mixamo-Retarget/IK nur mit Godot-Bordmitteln (Lizenz je Clip in LIZENZEN.md prüfen).
- Abgelehnt: Terrain3D, Voxel Tools (für W7 Höhlen später GDExtension-Probe), Roh-Recast, Motion Matching, eigene Engine. Alles Genannte gratis (MIT/zlib).
- Prüfung: Ober-QS prüft jede Umsetzung nach Liste P (Ragdoll-Obergrenze, Schlafmodus, Flussfeld ≤ Budget, Horde 100+ ohne Physikkörper) und Liste Z (Kapitel+Zitat).

## S20b Werkzeug-Nachtrag (Lord 15.12. 08:54 „Auch was für Fahrzeuge, Animation etc. … absolut alles was uns nutzen kann“)
- Übernommen: Godot-IK (TwoBoneIK3D, FABRIK3D, LookAt, ab 4.6), SpringBoneSimulator3D, Mixamo-Retarget mit Bordmitteln, OpenVAT (Blender, GPL, nur Werkzeug, Ergebnis eigen), Shader-Vorkompilieren (Leistungsprüfer), Asset-Werkzeuge Auto-Kollision/Goblend/Instant Meshes/License Manager (Asset-Verteiler), Godot-AdvancedVehicle als Vorlage (Fahrrad-Thread), Tracy/RenderDoc (Leistungsprüfer), FSR 2 (Endgrafik, als Option).
- Später vorgemerkt: LimboAI (Tiere/Händler/Banditen), Steamworks.NET/GodotSteam (Koop-Lobby; Koop sonst Godot-ENet), Shift Advanced Vehicle Physics (Autos), Verdeckungs-Culling in Städten neu messen, DLSS/XeSS über Streamline, Voxel Tools für W7.
- Abgelehnt: Mesh-Slicer zur Laufzeit, netfox, Beehave, friflo ECS, ProtonScatter/Spatial Gardener, Lua-Modding.
- Prüfung: jede Übernahme mit Lizenzzeile (Liste Z/LIZENZEN.md, Eingaben und Werkzeug getrennt), Messung nach Liste P; GPL-Werkzeuge (OpenVAT) nur als Werkzeug, nie ins Spiel.

## S21 Lampen (Lord 15.12. 09:04, FESTE REGEL)
- Lampenschirme und -gläser sind durchsichtig, leicht verschmutzt (Staub/Fliegenschmutz, kein undurchsichtiges Weiß); im Inneren sind Birne bzw. Röhre, Fassung und Kabel sichtbar. Die Lampen leuchten (Lichtquelle, Hohlraumregel/Fülllicht und Liste P beachten) und brauchen später Strom (Stromsystem vormerken: Leitungen/Generator/Schalter; bis dahin Zustand „Strom an/aus“ als Datenfeld je Lampe, nicht fest verdrahtet).
- Prüfung (Bild-QS + Block/Asset-Prüfung): jede neue Lampe/Leuchte (Decke, Wand, Steh-, Tisch-, Straßen-, Neonröhren) mit Nahbild: Schirm durchscheinend, Birne/Röhre erkennbar, leichter Schmutz, kein weiß ausgebrannter Körper; fehlende Durchsicht/Birne = P1. Leuchten auch im Dunkeln mit Licht prüfen (Lichtkegel, Blendung, Schatten ≥35 %-Regel).
- Umsetzung: Block-Bauer rüstet die bestehenden Leuchten nach; Stromsystem als Vormerkung in der Roadmap (Game Designer).

## S22 Stromsystem aus Undead Legacy, Strom für Tore (Lord 15.12. 09:06, FESTE REGEL, ergänzt S21)
- Das Stromsystem wird aus Undead Legacy übernommen (Rangfolge Lord > UL > 7 Days): Generatoren, Leitungen, Schalter, Verbraucher, für ALLES (Lampen S21, Stationen, Geräte, Tore). Regeln und Werte aus UL, nicht kopieren (eigene Umsetzung, eigene Grafiken, Master 12a „Dateien aus UL nicht übernehmen“).
- Türen und Tore aus Stahl oder sehr dick und schwer funktionieren nur mit Strom: Rolltore, Hallentore, Stahltüren, Tresor-/Bunkertüren. Diese Gebäude-/Blockteile tragen einen Marker „braucht Strom“ (Datenfeld) und lassen sich ohne Strom nicht öffnen/schließen (Notöffnung/Aufbrechen später per Regel). Gewöhnliche Holztüren und leichte Tore bleiben ohne Strom.
- Prüfung: Marker je betroffenem Block/Tor im QS_CHECK der Block-/POI-Abgabe (Zeile Zitat S22), Verhalten im Test (ohne Strom zu, mit Strom auf), Liste P für Leitungsnetz (Flussfeld/Graph, keine Bildkosten). Fehlt der Marker bei Stahl-/Rolltoren neuer Abgaben = P1. Umsetzung des Netzes: Game Designer/Code (Stromsystem), Block-Bauer setzt Marker bei den bestehenden Toren.

- Lord 15.12. 09:06 Ergänzung: Strom gilt auch für Fallen, Geschütztürme und alle Verteidigungsanlagen, die in Undead Legacy Strom brauchen (Marker „braucht Strom“ wie bei Toren; ohne Strom inaktiv). Umsetzung des Stromsystems später auf Lords Wort.

## S23 Geschütztürme (Lord 15.12. 09:07, FESTE REGEL, ergänzt S22)
- Geschütztürme bekommen alle Eigenschaften aus 7 Days: Munitionsinventar (Munition einlegen/entnehmen, Anzeige), Stromanschluss (S22, ohne Strom inaktiv), Einstellungen (Ziele, Reichweite, Feuermodus, Freund/Feind nach 7-Days-Muster), Kamera-Vorschau zum Ausrichten, Besitz/Bedienung, Schaden und Reparatur. Wo Undead Legacy abweicht, hat UL Vorrang (Rangfolge Lord > UL > 7 Days).
- Prüfung: je Eigenschaft ein Test (Munition verbraucht und nachfüllbar, ohne Strom/Munition kein Schuss, Einstellungen wirken, Vorschau-Kamera nur beim Ausrichten, Speichern/Laden), Liste G-Wirkung (Treffer bis Hp/Kill über Spielweg), Liste P (mehrere Türme + Horde 100+). QS_CHECK mit Zitat S23 und 7-Days-/UL-Vergleichsbild der Bedienung. Umsetzung später auf Lords Wort.

NACHTRAG S24 – Leitziel Projektfinale (Lord 15.12.2026 22:04 Berlin)
Fürs spätere Finale des Projektes soll das Spielgefühl ziemlich genau 1:1 sein wie 7 Days to Die + Undead Legacy + Lords Änderungen. Rangfolge wie bisher: Lord > Undead Legacy > 7 Days > Rest. Leitziel für alle Entscheidungen und Prüfmaßstab der QS: Bei Zweifel gilt das Verhalten von 7 Days bzw. Undead Legacy (Werte, Abläufe, Rückmeldungen, Tempo, Haptik), Abweichungen nur auf Lords Wunsch und als Nachtrag.
S24 Präzisierung (Lord 15.12.2026 22:06 Berlin): Das Leitziel gilt für ALLES: Spielgefühl, UI, Crafting, Abläufe. Die Optik ist wie besprochen realistischer und besser als 7 Days. Maßstab: Lord will das Projekt spielen und denken, es ist 7 Days + Undead Legacy.

NACHTRAG S25 – Gegenstände frei platzieren (Lord 16.12.2026 11:51 Berlin: "sowas bitte auch eintragen, als Funktion")
Lord beschreibt eine 7-Days-Mod als Vorbild. Nachbauen (nicht kopieren), Umsetzung später durch Spiel-Thread/Game Designer; Rangfolge Lord > Undead Legacy > 7 Days. Funktion:
1. Man hält einen Gegenstand (Essen, Getränk, Waffe, Buch, Werkzeug, alles, was kein Block ist), drückt F2: eine durchsichtige Vorschau folgt dem Blick. Linksklick oder E stellt EINEN ab, Strg + Linksklick den ganzen Stapel.
2. Beim Platzieren: Mausrad/R dreht, F spiegelt, Strg + Mausrad skaliert (30 % bis 250 %), Rechtsklick/Esc/F2 beendet.
3. Echte Teller-/Getränkemodelle: 37 Modelle decken alle Vanilla-Speisen und -Getränke; Essen aus anderen Mods behält sein eigenes Modell.
4. Sitzt auf der echten Fläche: Tischplatten, Theken, Regale, Halbblöcke, Raster 1/8 Block; Blick auf eine Wand = Gegenstand aufhängen.
5. Stapeln: Tasse auf platziertem Buch; wird das untere weggenommen, rutscht das obere herunter. Hohle Theken: Gegenstände auf den Rand, nicht über das Loch.
6. E auf einen platzierten Gegenstand nimmt ihn zurück (gleiche Qualität, Mods, Haltbarkeit, Anzahl).
7. Platzierte Gegenstände despawnen nie, haben keine Physik, Landclaims werden respektiert. F2 halten öffnet das Einstellungsfenster.
Prüfregel: Spielnachweis (Liste W) Pflicht; QS_CHECK nennt den Vergleich zum Vorbild; 0 B je Bild, Speichern/Laden der Platzierungen, keine Physikkörper.

NACHTRAG S26 (Lord 16.12. 10:52): Waffen-Teile-Baukasten, Lackieren und Anpassungsbildschirm für ALLE Waffen
Vorbild: eine 7-Days-Mod (Waffenfamilie mit Baukasten). Nachbauen, nicht kopieren: eigene Namen, eigene Gestaltung passend zur Undead-Legacy-UI. Umsetzung später (Waffen-Thread, UI-Thread, Game Designer); jetzt nur eintragen, nichts wecken.
1. Gilt für alle möglichen Waffen (Gewehre, Pistolen, Schrotflinten, MGs, später auch Nahkampf wo sinnvoll), nicht nur eine Familie. Erste Ausbaustufe: Sturmgewehrfamilie (AR-15/AR-10-Bauart, rund 10 Modelle, Typen eigene Namen).
2. Teile-Baukasten: je Waffe Teilegruppen (Gehäuse/Receiver, Läufe, Handschutze, Schäfte, Pistolengriffe usw.; Richtwert 53 Teile je Familie, 11 Läufe, 13 Handschutze, 12 Schäfte, 12 Griffe). Alle Schäfte/Griffe passen an alle Waffen der Familie; Unpassendes wird nicht angeboten.
3. Werte je Teil: Lauflänge, Gewicht, Griff usw. wirken auf Schaden, Reichweite, Rückstoß, Streuung, Handling; Anzeige in der Werte-Tafel (Schaden, Magazin, Kadenz, Reichweite, Haltbarkeit).
4. Vordergriffe mit eigener Haltung (Unterarm folgt dem Handgelenk auf den Spielerarmen) und Rückstoßminderung (Richtwerte −20 bis −30 %). Echte Visiere (Tragegriff, Klappvisier; Optik verdeckt Korn). Aufsätze/Anbauteile.
5. Lackieren je Teil: 3 Farben, Muster, Oberfläche, Mustergröße, -winkel, Verschleiß; Kopieren auf andere Teile; Farben/Muster/Oberflächen aus dem Crafting-Core-Vorbild nachgebaut.
6. Anpassungsbildschirm: Reiter Anbauteile / Lackieren / Bauen / Klassische Ansicht; drehbares 3D-Modell mit Teilbeschriftungen; Anbauteile per Slot durchschalten (nur Passendes aus dem Rucksack, Abgebautes zurück in den Rucksack); Leuchtpunktfarbe; Werte-Tafel. Stil wie unsere UL-UI.
7. Eigenes Handling je Familie (Halte-/Nachladeanimationen), Schussklang je Lauflänge, ausgeworfene Hülsen mit untergrundabhängigem Aufprallklang (Hülsen brauchen eigenen Master-Text, bisher ohne).
8. Freischaltung über Crafting-Stufe (Maschinengewehre ab Stufe 26, Qualitätsstufen bis 60, Spezialmodell BR-20 ab 61); Herstellung an der Waffenwerkbank.
Prüfregel: Liste Z (Master-Zitat), Spielnachweis (Liste W: Teile im Spiel tauschen, Werte ändern sich, Lackierung sichtbar am Modell im Spiel), 0 B je Bild, Speichern/Laden der Konfiguration, Lizenz je Modell. Mindestqualität 9–10.

NACHTRAG S27 (Lord 16.12. 11:43–12:28, vorgemerkt, Umsetzung später): P24, Fahrzeugphysik-Leitfaden, Rock-Crawler
1. Paket P24 Militär-/Einsatz-Einrichtung (Lord 11:43–11:45): Bildtafeln eines Militär-Mods nur als Anregung (nachbauen, nicht kopieren), mit Zivil-Varianten (Polizei, Feuerwehr). Funktionsblöcke je Art: animiert, Container, Werkbank, Anzeige-Container (Waffenständer zeigen eingelagerte Waffen in 3D). Eintrag in FEHLLISTE_MASTER §10 und BLOCKBEDARF_GESAMT mit Spalte „Funktion“. Gilt für Planer, Block-Bauer und Gebäude-Bauer; gebaut wird nach Tankstelle/Werkstatt. Prüfung: Spielnachweis (Liste W) je Funktionsblock (Container nimmt Gegenstände auf, Werkbank stellt her, Waffenständer zeigt die eingelagerte Waffe im Spiel).
2. Fahrzeugphysik-Leitfaden (Lord 12:04): https://vehicle-fundamentals.prototypeeverything.com/ (auch llms-full.txt) als Grundlage der SnowRunner-artigen Fahrphysik: Raycast-Federung, Reifenschlupf, Ackermann, Antriebsstrang, Bremsen, ABS/Traktionskontrolle. Code-Snippets stehen unter MIT-0 und sind nutzbar (Lizenzzeile in docs/LIZENZEN.md), der Doku-Text wird nicht kopiert. Abgleich mit VierradPhysik.cs bei Wiederaufnahme der Fahrzeuge. Ergänzt Kap. 11 (Terrain-Verformung, Festfahren). Prüfung: Fahrversuch im Spiel, Liste P (0 B je Bild).
3. Rock-Crawler (Lord 12:28): fahrbares Geländefahrzeug, gebaut im Blender-Skript-Thread (Quellen/Werkzeuge zuerst prüfen, Liste Quellenprüfung); BlenderMCP (Addon + MCP-Server) vorerst nicht, höchstens später ausprobieren. Muss wie die anderen Fahrzeuge Spielnachweis haben (Einsteigen, Fahren, Hände am Lenkrad, Speichern), Lizenz je Modell, Mindestqualität 9–10.
