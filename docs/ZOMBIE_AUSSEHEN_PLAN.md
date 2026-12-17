# Plan: eigenes Aussehen für die 35 Zombie-Arten (Stand 17.12.2026)

Auftrag Lord 17.12. 14:05 („ja unbedingt, und sollte sich am 7 Days orientieren“), Zusatz 14:08 („die sehen aber absolut nicht nach unserer AAA-Grafik aus“, „aber erst für später“).
**Nur Plan.** Bau erst nach dem Blockbau, kein PC-Lauf. Master v19: Kapitel 03 „Figuren und Bewegung“ (unterschiedliche Silhouetten und Kleidung, Wiederholungen vermeiden), „Asset-Quellen“ (MakeHuman nur zum Testen, professionelle Modelle für die Endfassung, aus einem Guss), 10e (gleiche Modelle gebündelt, Animationsdaten teilen), 10f (Gore-Bereiche je Eckpunkt).

## 1. Ausgangslage (geprüft)

- Spiel: 8 MakeHuman-Körper mit VAT (`game/assets/zombies`, 234 MB). LOD0 ≈ 14.200, LOD1 ≈ 3.800 Dreiecke, 23 Clips, ein Material je Körper, Kleidung nur als Textur. Tafel: `/mnt/project-files/zombies_modelle/8_koerpermodelle_tafel.png`.
- Ehrliche Note der Körper: **4 von 10**. Haut wie Wachs, Kleidung ohne Falten, Stoff und Gebrauchsspuren, Haare als Helm, Hände und Füße grob, alle gleich hager. Kleidung auf diese Körper zu legen reicht deshalb nicht. Die Körper selbst werden ersetzt.
- Zuordnung im Code: `ZombieRenderer` wählt den Körper über `Tint % 8` (Zufall 0–255). `zombie_arten.json` hat kein Feld für das Aussehen.
- Im Projekt sind schon besser: der **AAB-Zombie** (Fab, Studio New Punch, 25 Körperteile, Gore-Pipeline) und der **MetaHuman-Händler v3** (Ober-QS-frei, Lord: „so sollte das immer sein“).

## 2. Was 7 Days macht (gelesen aus `Data/Config/entityclasses.xml` und `Mods/UndeadLegacy/Config/entityclasses.xml`, nur lesend)

- **Jede Art hat ein eigenes Prefab.** Dazu kommen meist 2–4 Texturvarianten („AltMats“), z. B. Boe 3, Steve 5.
- **Mehrere Arten teilen ein Netz** und unterscheiden sich nur durch Material:
  - Tourist und Bowler (`Hawaiian/ZHawaiian` und `ZBowler`, Bowlingjacke)
  - Janitor und Inmate (`Mechanic/ZMechanic` und `ZInmate`, oranger Overall)
  - Chuck und Frostclaw
  - Rancher und Plague Spitter
  - Demolition baut auf Soldier auf
- **Körperbau über Vorlagen:** `zombieTemplateShort` (Arlene, Marlene, Steve, Tom Clark, Businessman, Nurse, Screamer, Burnt), `zombieTemplateSlimFemale` (Party Girl), sonst `zombieTemplateMale`. Die Physikkörper `zombieFat` und `zombieFemaleFat` gelten für Cop, Tourist, Bowler und Big Mama.
- **Größe (SizeScale):** Chuck und Frostclaw 1,2; Boe, Moe, Biker, Inmate, Skateboarder 1,08; Arlene 0,9; Steve und Tom Clark 0,95.
- **Varianten Feral, Radiated, Charged und Infernal** ändern nur das Aussehen: Augenglühen und Farbstich (orange, grün, blau, orange-glühend). Es gibt kein neues Netz.
- Die Firefighter-Art (Undead Legacy) nutzt ein eigenes Netz aus dem Mod-Paket.

Was das für uns heißt: **etwa 22 eigene Netze, die übrigen Arten über Texturen**, dazu Varianten über den Shader. Daraus wird nichts übernommen, weder Netze noch Texturen. 7 Days ist nur das Vorbild für die Typen.

## 3. Merkmalliste je Art (Typ wie im Vorbild, Umsetzung eigener Entwurf)

Spalte „Netz“: welcher Grundkörper und welches Kleidungsnetz. „Silh.“ ist das Merkmal, an dem man die Art aus 20 m erkennt.
Belegt aus den Vorbilddateien bzw. dem Wiki: Name, Körpervorlage, Größe, geteilte Netze, Kahlkopf bei Boe, Lumberjack (Strickmütze, rotes Flanell, Jeans, Bart), Screamer (weißes Kleid, lange schwarze Haare, klein), Soldier (offene Weste, offener Rumpf), Demolition (gepanzert, Sprengladung auf der Brust), Cop (aufgedunsen, Uniform, Holster), Bowler (Bowlingjacke), Inmate (oranger Overall).
Bei den Zivilisten (Arlene bis Yo) beschreibt das Wiki keine Kleidung. Diese Zeilen sind ein **eigener Entwurf** und werden in Phase 0 mit je einem 7-Days-Spielbild gegengeprüft.

| # | Art | Häufigk.¹ | Körper | Kleidung (eigener Entwurf nach Typ) | Silh. | Netz |
|---|---|---|---|---|---|---|
| 1 | Darlene | 11,9 | Frau normal | Strickjacke, Rock, Strumpfhose zerrissen | Rocksaum, Jacke offen | F-normal + Jacke/Rock |
| 2 | Boe | 11,6 | Mann kräftig, ×1,08 | Unterhemd zerfetzt, Arbeitshose, Stiefel, **kahl** | Glatze, breite nackte Arme | M-kräftig + Hose |
| 3 | Arlene | 11,5 | Frau klein, ×0,9 | Trägertop, kurze Jeans | klein, schmal | F-klein + Top/Shorts |
| 4 | Marlene | 11,5 | Frau klein, ×0,97 | Morgenmantel/Nachthemd, Hausschuhe | langer weiter Saum | F-klein + Mantel |
| 5 | Tom Clark | 11,4 | Mann schlank, ×0,95 | Hemd offen, Jeans, lange Haare | lange Haare | M-schlank + Hemd |
| 6 | Steve | 11,3 | Mann schlank, ×0,95 | Shorts, nackter Oberkörper, Sportschuhe (5 Texturvarianten) | dürr, nackter Rumpf | M-schlank + Shorts |
| 7 | Joe | 11,3 | Mann schlank | Jeansjacke, T-Shirt, Kappe | Schirmmütze | M-schlank + Jacke |
| 8 | Yo | 11,2 | Mann normal, ×1,02 | Kapuzenpulli, Jogginghose | Kapuze | M-normal + Hoodie |
| 9 | Moe | 11,2 | Mann kräftig, ×1,08 | Hosenträger, Flanellhemd, Bauch | Bauch + Träger | M-kräftig + Hemd |
| 10 | Businessman | 10,5 | Mann schlank | Anzug, Krawatte, Halbschuhe | Sakko, Krawatte | M-schlank + Anzug |
| 11 | Tourist | 8,5 | Mann fett | Hawaiihemd, Shorts, Sandalen | Bauch, bunt-verblichenes Hemd | M-fett + Hemd |
| 12 | Lumberjack | 8,2 | Mann groß, breit | Strickmütze, rotes Flanell, Jeans, Bart | Mütze, Bart, Schultern | M-groß + Flanell |
| 13 | Skateboarder (Thug) | 7,9 | Mann athletisch, ×1,08 | Kapuze/Beanie, weite Hose, Knieschoner | weite Hose | M-athl. + Hose |
| 14 | Nurse | 6,6 | Frau klein | Schwesternkittel, Haube | Kittel hell | F-klein + Kittel |
| 15 | Crawler | 6,4 | Mann schlank, **Beine ab** | Fetzen; kriecht flach | flach am Boden | eigenes Netz (Steve-Stumpf) |
| 16 | Party Girl | 4,9 | Frau schlank | kurzes Kleid, ein Stöckelschuh | Kleid, Haare | F-schlank + Kleid |
| 17 | Biker | 4,5 | Mann kräftig, ×1,08 | Lederweste/Kutte, Jeans, Stiefel, Bart | Weste, Bart | M-kräftig + Leder |
| 18 | Utility Worker | 4,3 | Mann normal | Warnweste, Arbeitshose, Helm | Helm + Weste | M-normal + Weste/Helm |
| 19 | Hazmat | 4,1 | Mann ×1,08 | Schutzanzug gelb-oliv, Maske, Stiefel | Maske, Anzugfalten | **eigenes Netz** |
| 20 | Janitor | 3,9 | Mann normal | Hausmeister-Overall grau | Overall | M-normal + Overall |
| 21 | Soldier | 3,7 | Mann athletisch | Tarnhose, offene Weste, Rumpf aufgerissen | Weste, Helm | **eigenes Netz** (Oliv nach Lord) |
| 22 | Big Mama | 3,7 | Frau fett | Kittelkleid geblümt | massig | F-fett + Kleid |
| 23 | Cop | 3,6 | Mann aufgedunsen | Uniform, Gürtel, Holster | Riesenbauch | **eigenes Netz** (Blähform) |
| 24 | Burnt | 2,8 | Frau/Mann klein | verkohlt, Kleidung eingebrannt | glänzende Kruste | eigenes Hautnetz + Shader |
| 25 | Bowler | 2,7 | = Tourist | Bowlingjacke | wie Tourist | **Textur auf Tourist** |
| 26 | Inmate | 1,7 | = Janitor, ×1,08 | oranger Overall | Orange | **Textur auf Janitor** |
| 27 | Lab Worker | 1,5 | Mann normal | Laborkittel, Brille | langer Kittel | M-normal + Kittel |
| 28 | Mutated | 1,3 | Mann fett, mutiert | Fetzen, Geschwüre | Wucherungen | **eigenes Netz** |
| 29 | Rancher | 0,9 | Mann normal | Cowboyhut, Hemd, Stiefel (ohne Spuckangriff) | Hut | M-normal + Hut |
| 30 | Chuck | 0,9 | Riese ×1,2 | Fetzen, Haut gerissen | sehr groß | **eigenes Netz** |
| 31 | Demolition | 0,9 | wie Soldier, schwer | Panzerung, Ladung auf der Brust, die bei Treffern blinkt | Brustladung | Soldier-Netz + Panzer |
| 32 | Screamer | 0 (Sonder) | Frau klein | weißes Kleid, lange schwarze Haare | weiß + Haare | F-klein + Kleid |
| 33 | Plague Spitter | 0 | = Rancher | ohne Spuckangriff | wie Rancher | **Textur auf Rancher** |
| 34 | Frostclaw | 0 | = Chuck | vereist, Reif | wie Chuck | **Textur auf Chuck** |
| 35 | Firefighter (UL) | 0 (Sonder) | Mann normal | Feuerwehr-Schutzjacke mit Reflexstreifen, Atemschutz, Helm | Helm, Streifen | **eigenes Netz** |

¹ Ort plus Horde in Prozent aus `zombie_arten.json`. „0“ heißt: spawnt noch nicht (Sonderangriff offen).
Kein Spinnenzombie (Lord). Varianten Feral, Radiated, Charged und Infernal laufen über den Shader (Augen, Farbstich, Adern). Es gibt kein eigenes Netz dafür.

## 4. Optionen für AAA-Körper (Note ehrlich, Aufwand für den Grundaufbau)

| Option | erreichbare Note | Aufwand | Leistung/Speicher | Haken |
|---|---|---|---|---|
| A. MakeHuman behalten, nur bessere Texturen und Kleidung | 6–7 | klein | gleich | MakeHuman-Grundform bleibt sichtbar, verfehlt die 9 |
| **B. MetaHuman-Körper + Fab-Gratis-Kleidung + eigener Zerfall** | **9** | mittel (Pipeline aus dem Händler v3 vorhanden) | gebacken auf 25–30k LOD0, Kopf ohne Gesichtsknochen | Erstellung nur in UE 5.8 auf Lords PC (Unreal-Thread). Lizenz erlaubt Godot (geprüft 6.12.). Gesicht muss stark entstellt werden, sonst wirkt es lebendig |
| C. Fab/Sketchfab-Fertigzombies (wie AAB) | 8–9 je Modell | klein je Modell | unterschiedlich | Gratisangebot reicht nicht für 22 Netze, Stile passen nicht zusammen (Master: „aus einem Guss“) |
| D. Alles selbst modellieren und malen | 9–10 | sehr groß | frei | Wochen je Körper, ohne Fotoscan-Haut kaum 9 |

**Empfehlung B, ergänzt um C:**
- **8 Grundkörper aus MetaHuman:** Mann schlank, normal, kräftig, athletisch, fett, Riese sowie Frau klein, normal, fett.
- **Kleidung:**
  - Fab-Gratispakete (Survivor Outfit ist schon geprüft), dazu MetaHuman-Grundkleidung.
  - Eigene Teile in Blender mit Cloth-Simulation für Falten.
  - Stoff-Scans aus Poly Haven und ambientCG (CC0).
- **Zerfall als eigene Schicht im Shader:**
  - Totenflecken, Adern, Risse und eingetrocknetes Blut über Masken.
  - Drei Stufen (frisch, verwest, ausgetrocknet), Werte nach der Farbvorlage in `OPTIK_BUDGET.md`.
- **AAB-Zombie als Messlatte** in jeder Vergleichstafel, vielleicht auch als Grundlage für Mutated oder Chuck.

## 5. Leistung (144 FPS, 600 Zombies, GPU-Posten 0,7 ms ist schon überbucht)

**Problem VAT:** Jedes Netz braucht eine eigene Bewegungstextur. Heute sind es 8 Netze mit 234 MB. 22 Netze mit doppelter Punktzahl wären über 1 GB, das geht nicht.

**Vorschlag: Knochen-Textur statt VAT (BAT).**
- Die Clips werden einmal je Skelett als Knochenmatrizen gespeichert, etwa 1–2 MB für alle 23 Clips. Jedes Netz und jedes Kleidungsteil liest dieselbe Textur.
- Netze lassen sich dann frei kombinieren, also Körper + Hose + Jacke + Helm.
- MultiMesh-Bündelung und die Gore-Bereiche je Eckpunkt (10f) bleiben.
- Kosten: im Vertex-Shader 4 statt 2 Texturzugriffe je Punkt. Der Leistungsprüfer misst das vorher in einem Prototyp gegen VAT (L1/L6).
- Entscheidung bei Gegner-KI, TA und Leistungsprüfer.

| Stufe | Abstand | Dreiecke je Figur | gleichzeitig |
|---|---|---|---|
| LOD0 | bis 12 m | ≤ 30.000 (Gesicht, Finger, Kleidungsfalten) | ≤ 24 |
| LOD0b | 12–35 m | ≤ 12.000 | ≤ 80 |
| LOD1 | 35–80 m | ≤ 4.500 (wie heute) | Rest |
| LOD2/Fernbild | ab 80 m | ≤ 1.000 oder Impostor | Masse der 600 |

- **Texturen:**
  - Hautatlas je Grundkörper (2K, BC7, Albedo + Normal + ORM).
  - Kleidung als Texture2DArray je Grundkörper: eine Schicht je Art, 2–3 Abwandlungen je Art wie die AltMats im Vorbild.
  - Ziel ≤ 512 MB VRAM für alle Zombies (heute 234 MB).
  - Zerfall und Schmutz als gemeinsame Kachelmasken, jede Figur mit eigenem Versatz.
- **Zeichenaufrufe:** ein MultiMesh je Netzteil und Stufe statt je Art. Leere Bündel werden versteckt. Mit Kleidungsteilen nach Art bündeln, damit es nicht mehr als 150 Aufrufe für Zombies werden.
- **Spiel-CPU:** keine Änderung an der KI. Die Art steht schon in `ZombieSim.Species`, der Renderer liest nur daraus.

## 6. Code-Schalter (klein, kommt mit Phase 1)

1. `zombie_arten.json`: neues Feld `"aussehen": {"koerper": "m_kraeftig", "teile": ["hose_arbeit", "unterhemd"], "texturen": ["boe_a", "boe_b", "boe_c"], "groesse": 1.08}`. Das Feld `groesse` gibt es schon und wird genutzt.
2. `ZombieRenderer`: statt `Tint % nv` gilt `Aussehen[Species]`. `Tint` wählt nur noch die Texturabwandlung und den Zerfallsversatz.
3. Shader: `INSTANCE_CUSTOM.b` trägt Texturschicht + Tönung, die Variante (Feral …) steuert Augenglühen und Farbstich.
4. Test: jede Art hat ein Aussehen, jeder Verweis existiert, und Index 0 bleibt Boe. Die Spielstände bleiben gleich, weil sich Species/Variant nicht ändern.
5. Übergang: Fehlt ein Aussehen, fällt die Art auf den heutigen MakeHuman-Körper zurück. So geht nichts kaputt.

## 7. Reihenfolge und Aufwand (Cloud-Thread-Tage, ehrlich geschätzt)

| Phase | Inhalt | Aufwand |
|---|---|---|
| 0 | 7-Days-Spielbild je Art als Referenz (lesend, nur intern), Echtfotos je Kleidungstyp, Merkmalliste bestätigen | 1 Tag |
| 1 | BAT-Prototyp + Messung, Code-Schalter, Zerfall-Shader, 1 MetaHuman-Grundkörper als Muster bis Note 9 (Lords Abnahme) | 4–6 Tage, 1 PC-Fenster für UE-Export |
| 2 | Die 10 häufigsten Arten (Darlene … Businessman, zusammen ≈ 70 % aller Spawns): 7 Grundkörper, je Art 1–2 Kleidungsteile + 3 Abwandlungen | 8–10 Tage |
| 3 | Plätze 11–23 (Tourist … Cop), davon eigene Netze Hazmat, Soldier, Cop, Crawler | 8–10 Tage |
| 4 | Rest + Sonderarten (Burnt, Mutated, Chuck, Demolition, Firefighter, Screamer) und Textur-Arten (Bowler, Inmate, Spitter, Frostclaw) | 6–8 Tage |
| 5 | Gore-Kappen und Stümpfe für die neuen Körper (VFX-Pipeline wiederverwenden), LODs, Leistungslauf L1/L6/L8 | 3–4 Tage |

**Summe ≈ 30–40 Thread-Tage.** Mit 2 Bauern parallel ab Phase 2 sind das **etwa 4–5 Wochen**. Die erste sichtbare Art auf Note 9 kommt nach etwa 1 Woche.

## 8. Qualitätsbar

- Je Art eine Tafel (Skill `ls-vorschautafel`): unser Modell vorn, seitlich, hinten und aus 20 m als Silhouette, daneben das 7-Days-Spielbild (nur intern) und ein Echtfoto der Kleidung.
- Benotung streng nach `ls-abnahme-vergleich`, frei ab 9. Die Prüfstelle zieht 1,5 Punkte von der Selbstnote ab.
- Pflichtpunkte:
  - Haut mit Poren und Zerfall statt Wachs.
  - Stoff mit Falten, Nähten und Schmutz an den richtigen Stellen.
  - Haare als Strähnenkarten.
  - Hände mit Fingern.
  - Jede Art aus 20 m eindeutig.
  - Kein Abschnitt fabrikneu.
- Leistung im QS_CHECK vorher und nachher (Release-Build, L1/L6).

## 9. Entscheidungen Lord (17.12. 15:36 Berlin: „alle 3“)

Alle drei Fragen mit Ja beantwortet: MetaHuman-Grundkörper (einmal UE 5.8 auf Lords PC zum Start), 7-Days-Spielbild je Art als interne Vergleichsreferenz auf der Tafel (nur anschauen, nichts übernehmen), Firefighter (Undead Legacy) bleibt.

Ursprüngliche Fragen

1. Grundkörper aus **MetaHuman** (Empfehlung, braucht beim Start einmal UE 5.8 auf deinem PC) oder lieber Fertigzombies von Fab/Sketchfab?
2. Darf je Art ein 7-Days-Spielbild als interne Vergleichsreferenz auf der Tafel stehen? Es wird nur angeschaut, nichts übernommen.
3. Soll die Firefighter-Art aus Undead Legacy bleiben, obwohl sie noch keinen Sonderangriff hat?
