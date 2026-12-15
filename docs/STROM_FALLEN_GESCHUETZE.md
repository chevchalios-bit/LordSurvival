# Strom, Fallen und Geschütztürme – Design (Game Designer, 15.12.2026)

Auftrag Lord 15.12.2026 (10:04–10:07, über Koordinator): „Stromsystem wie Undead Legacy übernehmen (Generatoren, Leitungen, Verbraucher), für alles. Lampen brauchen Strom, sonst aus. Bestimmte Türen/Tore nur mit Strom: alle aus Stahl oder sehr dick/schwer (Rolltore, Hallentore, Stahltüren). Gilt auch für elektrische Fallen, Geschütztürme etc. Geschütztürme mit allen 7-Days-Eigenschaften (Munitionsinventar, Strom, Einstellungen, Kamera-Vorschau zum Ausrichten usw.).“

Rangfolge: Lord > Undead Legacy > 7 Days. Werte stehen in `game/data/strom.json` (eine Quelle, Feld `ul` je Eintrag nennt den UL-Block). Code: `game/src/Power/`. Tests: `StromTest` (R-P1 bis R-P12 + Leistung).

## 1. Master-Bezug (wörtlich, Master v19)

| Kapitel | Zitat | Umsetzung |
|---|---|---|
| 11 „Netz“ | „Erzeuger, Solarversorgung, Batterien, Verbraucher, Leitungen, Schalter, Relais, Zeitsteuerung, Signale, Beleuchtung, Türen und elektrische Basisobjekte als verbundenes Netz speichern. Leistung, Ladezustand und Schaltzustand getrennt anzeigen.“ | `PowerGrid` (Knotenarten Generator, Solar, Wind, Batterie, Verbraucher, Schalter, Relais, Zeitschaltung, Sensor), Felder `Supplied`, `Charge`, `On` getrennt; Speichern `PowerWorld.State` |
| 11 „Probe“ | „Stromversorgung bei laufender Zeitschaltung unterbrechen. … den Host neu starten. Sitz, Inventar und Energie vergleichen.“ | Test R-P12 (Zeitschaltung läuft, speichern/laden, 10 s Weiterlauf identisch) |
| 10g „Fallen und Geschütze“ | „Holz- und Eisenstacheln, Stacheldraht, Klingenfalle, Elektrozaun, Pfeilfalle, Flammenfalle, Selbstschussanlagen (Schrot, Automatik) und Minen. Sie nutzen sich ab, brauchen Strom bzw. Munition, und Gegner können sie angreifen.“ | `TrapSystem` (Klinge, Zaun, Stacheln, Flamme, Pfeil, Mine; Abnutzung je Treffer; Haltbarkeit = Block-HP über `IBlockHp`, Zombies greifen sie wie jeden Block über den normalen Blockschaden an, keine Sonderlogik – Lord 15.12. 13:47), `TurretSystem` (Schrot, MP, Gatling) |
| 10g „Leistungsziel“ | „… CPU-Budget dort mit eigenen Posten für Zerstörung (0,5 ms) und Fallen/Geschütze (0,4 ms).“ | Leistungstest: Mittel 0,047 ms je Bild in der Cloud, 0 B je Bild |
| 08 „Stationen für Bauteile“ | „Jede Station hat eigene Rezepte, Eingänge, Brennstoff oder Energie und Arbeitszeiten.“ | elektrische Stationen als Verbraucher (E-Herd 500 W, Tischsäge 200 W …) |
| 01b | „Schlüssel, Codes, Schalter, Stromversorgung und mehrteilige Hinweise nach Anlage kombinieren.“ | Grundlage für POI-Netze (Abschnitt 8) |
| 09b | „Strom wiederherstellen: Sicherung oder Stromversorgung einer Anlage in Gang setzen.“ | POI-Netz mit `wiederherstellbar` (Abschnitt 8) |
| Nachtrag K | Undead Legacy als allgemeines Vorbild der Spielmechanik | UL-Werte aus UL 2.7 Config |

## 2. Netzlogik (wie UL/7 Days)
- **Leitungen als Baum:** jedes Gerät hat genau eine Eingangsleitung (Kabelwerkzeug), beliebig viele Ausgänge. Kein Kreis, Höchstlänge 14 m (7 Days Elektrozaun-Spannweite; Relais verlängern). Reine Verbraucher geben keinen Strom weiter.
- **Teilnetz = Topf (UL):** Alle Erzeuger und Batterien in einem zusammenhängenden, geschlossenen Teil des Baums teilen sich die Leistung (UL `PowerInfo`: Erzeugung/Verbrauch je Netz). Offene Schalter, Zeitschaltungen außerhalb ihres Fensters und nicht ausgelöste Sensoren trennen ihre Kinder ab. Sensor und Zeitschaltung brauchen selbst Strom.
- **Zu wenig Strom:** Verbraucher bekommen Strom nach Priorität (`strom.json` „prioritaet“): Türen/Schalter 0, Licht/Sensoren 1, Fallen/Geschütze 2, Stationen/Geräte 3. Was nicht mehr passt, bleibt aus (kein „alles halb“).
- **Generator:** nur mit Benzin und vom Spieler eingeschaltet. Verbrauch = UL `FuelRate` je Sekunde bei Volllast × Lastanteil (alle UL-Generatoren: voller Tank = 20.000 s Volllast). Mehrere Generatoren eines Netzes teilen die Last.
- **Batterie:** liefert nur, was Generatoren/Solar/Wind nicht schaffen; lädt aus Überschuss mit `lade_rate × Ausgang` (UL 0,1 × 250 W = 25 W bei der Autobatterie). Ladung in Wattminuten (UL `Capacity`).
- **Solar:** Nennleistung × Tageslicht (`WorldClock.Daylight`) × Wolkenfaktor (bis −70 %, Annahme).
- **Wind:** Lords Mod zz_UL_WindStrom gilt vor UL (UL-Formel war fehlerhaft): Kurve Wind³, Sturm aus über 65, wieder an unter 55, Höhenbonus bis +30 % ab 61 m.
- **Takt:** 10 Hz fest (`takt_hz`), Fallen/Geschütze jedes Bild. Reihenfolge der Knoten nur bei Leitungsänderungen neu.

## 3. Lampen und Türen
- **Lampen:** jeder Block mit `braucht_strom: true` (Block-Bauer-Index, Knoten `ls_light`) leuchtet nur eingeschaltet **und** versorgt (`PowerGrid.LampLit`). 5 W je Lampe (UL `ulmLight*Player`), Scheinwerfer 60 W. Lampen ohne `braucht_strom` (Kerze, Öllampe) bleiben frei. Lords Lampenregel 10:04 (Schirm, Birne sichtbar) bleibt Sache des Block-Bauers.
- **Türen/Tore:** `DoorPower.FromIndex(braucht_strom, strom_fallback)`:
  - Holz/leicht → `Frei` (Hand).
  - Stahl/schwer ohne Kurbel (`strom_fallback: "nein"`: Stahl-/Sicherheits-/Zellentür, Tresor, Kühlraum, Schranke) → mit Strom Motor, **ohne Strom verschlossen**.
  - Rolltore, Hallen-, Schiebe-, Bunkertore, Zugbrücke (`"handkurbel"`) → mit Strom Motor, ohne Strom Handkurbel nach `docs/qs/TOR_KURBEL_SCHNITTSTELLE.md` (Fortschritt = Kurbelwinkel / (2π × Umdrehungen)).
  - Bedarf 5 W (UL `ULM_PoweredDoor`), Motorfahrt 0,6 s je Meter Torhöhe (Annahme).
- **Spielergebaute Stromtüren** und **POI-Türen** gehorchen derselben Regel; in POIs ohne wiederhergestellten Strom bleiben schwere Tore zu oder brauchen die Kurbel (Kap. 01b/09b).

## 4. Geschütztürme – alle 7-Days-Eigenschaften
| Eigenschaft (7 Days) | Umsetzung |
|---|---|
| Strom nötig | Verbraucher im Netz (MP 25 W, Schrot 25 W, Gatling 30 W UL) |
| Munitionsinventar 3 Fächer, eingerastet | `AmmoSlots` 3 × 300 (MP/Gatling) bzw. 3 × 150 (Schrot); nur erlaubte Munition; `Locked` = eingerastet, sonst kein Schuss |
| Zielwahl Selbst/Verbündete/Fremde/Gegner | `TargetMask` + Tiere; Standard nur Gegner (`geschuetz_ziele_standard`) |
| Reichweite, Schwenkbereich | MP 30 m, Schrot 15 m (7-Days-Wiki), Gatling 30 m / 90° / 90° (UL); Gier/Neigung um die eingestellte Richtung |
| Kamera-Vorschau zum Ausrichten, blauer Kegel | `TurretCameraPreview`: SubViewport 384×216 nur solange das Fenster offen ist; Klick ins Bild setzt Richtung (`ClickToAim`), Neigung begrenzt |
| Schlafen, Aufwachen, Salve, Abkühlen, Streuung, Kopftreffer | Zustände Schlaf → Aufwachen → Suchen → Zielen → Feuern → Abkühlen (UL `FallAsleepTime 10`, `WakeUpTime 0,5`, `BurstRoundCount`, `BurstFireRate`, `CooldownTime`, `RaySpread`, `DamageBonus.head 3`) |
| Block darüber sperrt | `Blocked` (Baukörper oberhalb, vom Einbau gesetzt) |
| Sichtlinie | `IDefenseSink.LineOfSight` (Blockraster) |
| Blockschaden bei Fehlschuss | `BlockDamage` (UL `BlockDamage 1`) |
| Haltbarkeit, reparierbar | `Hp` (1000/2500) |
| Rezept | UL: Ballistiktisch Stufe 2, Stahl, Zahnräder, Rohre, Waffenteile, 2 E-Motoren, 2 Platinen, Kabel, Bewegungsmelder (Rezepte im nächsten Schritt in die Rezeptdaten) |

Lords eigene Turm-Mods (Turret_Kit: MG-Mehrlauf, Hexapod-Deckenturm, Laser mit Akku, Expanse-Gatling) sind als Varianten-Vorlage vorgemerkt: gleiche Werte wie das UL-Vorbild, eigene Modelle; Laser mit Akku-Munition (100 Schuss) passt in `AmmoSlots`.

## 5. Fallen
| Falle | Werte (Quelle) | Verhalten |
|---|---|---|
| Klingenfalle 1/2/3 | 20/50/100 W, 20/23/26 Schaden, Abnutzung 4 je Treffer, 2500/5000/10000 HP (UL ulmBladeTrap2/3) | Rotor 1,4 m, Treffer alle 0,5 s |
| Elektrozaun 1/2/3 | 5 W, 6 Schaden/s × 4 s, 1,5 s Immunität, aus unter 50 HP, 14 m Spannweite (7 Days), HP 200/2500/5000 (UL) | Pfostenpaar, Lähmung über `Stun` |
| Stachelplatte | 10 W, 15 Schaden, Abnutzung 10, Auslösung 6 m (UL ulmTrapSpikesPowered) | fährt aus, wenn Ziel nahe |
| Flammenfalle | 25 W (UL), Brand 5 s, Brennstoff Benzin (Annahme) | Kegel 30°, 4 m |
| Pfeilfalle | 10 W (7 Days), Munition Eisenpfeile 3 Fächer (Annahme) | Wandblock, Kegel 10°, 12 m |
| Druckmine | ohne Strom, 300 Schaden, 3 m, Blockschaden | einmalig |
| Holz-/Eisenstacheln, Stacheldraht, NATO-Draht | ohne Strom | gehören zu Blockschaden/Bewegung (Block-HP nach PR #37), keine Netzlogik nötig |

## 6. Datenmodell
- `strom.json`: `erzeuger[]`, `batterien[]`, `wind`, `verbraucher[]`, `fallen[]`, `geschuetze[]`, `tueren`, `prioritaet`, `leitung`, `geschuetz_ziele_standard`.
- Laufzeit (`PowerWorld`): `PowerGrid` (Felder fester Größe, 4096 Knoten), `TurretSystem` (256), `TrapSystem` (512), `TargetSet` (1024 Ziele je Bild, nur nahe Figuren), `IDefenseSink` (Treffer, Lähmung, Brand, Blockschaden, Sichtlinie an Main/ZombieSim).
- Spielstand: `SaveData.Power` (`PowerWorld.State`); alte Stände ohne Feld laden ein leeres Netz.

## 7. Leistungsbudget (144 FPS, Hordennacht ≥ 100 Zombies, 0 B je Bild)
- CPU-Posten „Fallen und Geschütze“ 0,40 ms (docs/LEISTUNG.md). Gemessen (Cloud, Debug-Build, 100 Zombies, 12 Türme, 40 Fallen, 300 Knoten, 60 s): **Mittel 0,047 ms, 0 B in 3600 Bildern** (Gegenprobe mit 16-B-Ballast wird rot). Längstes Bild 1,3 ms = Cloud-Ausreißer, PC-Messung im Release-Build steht aus (Leistungsprüfer, Lauf L8).
- Zielsuche gestaffelt 5 Hz je Turm, Netz 10 Hz, keine Lambdas/Strings im Takt, `double` für Tank und Ladung (float verlor Kleinstverbrauch).
- GPU: Mündungsfeuer/Funken unter VFX; Kamera-Vorschau kostet nur bei offenem Fenster (klein, ohne Schatten).
- Lichter: `braucht_strom` schaltet nur an/aus; echte Lichtquellen-Budget bleibt beim TA (Licht-Stufen).

## 8. Anschluss-Metadaten für Blöcke (an Block-Bauer und Gebäude-Planer)
GLB-Wurzel-Extras (zusätzlich zu `braucht_strom`):
- `strom_rolle`: `erzeuger` | `batterie` | `verbraucher` | `leitung` (Relais/Mast) | `schalter` | `sensor` | `zeit` | `poi_netz` (nur Deko-Großanlage) | fehlt = kein Strom.
- `strom_def`: Id aus `strom.json` (z. B. `generator_benzin_2`, `solar_gross`, `licht`, `tuer_strom`, `klingenfalle_2`, `geschuetz_smg`).
- Empty `ls_power_port` an der Kabelanschlussstelle (UL `WireOffset`).
- Geschütze: Knoten `Base_Static/Turret_Yaw/Turret_Pitch` (Welle 11) plus Empty `ls_muzzle` (Mündung, Kamera-Vorschau 8 cm davor) und `ls_camera`.
- Großanlagen (Kraftwerk, Umspannwerk, Wind-/Solarpark, Staudamm, Funkhaus, Klärwerk, Heizwerk, Rechenzentrum): `strom_rolle: "poi_netz"`, `poi_netz_id` (z. B. `umspannwerk_kaltenbach`), `wiederherstellbar: true`, `versorgt_radius_m`. Sie sind keine Spieler-Generatoren; wiederhergestellt (Auftrag „Strom wiederherstellen“, 09b) versorgen sie Lampen, Stromtüren und Tore der POIs im Radius. Erst nach Lords Ja zum POI-Netz einbauen.

## 9. Modelle und Varianten-Regel
Lord: je Blockfamilie 4–5 Geometrie-Varianten in ≥ 3 Zuständen, AAA. Welle 11 liefert je Falle/Turm **eine** Form (heil, animiert). Offen beim Block-Bauer: je Gerät 4–5 Varianten × heil/beschädigt/zerstört, dazu Generatoren (Benzin 1–7), Batterien (3), Solar (5), Windräder (4), Schalter, Relais, Zeitschaltung, Bewegungsmelder, Druckplatte, Stolperdraht, Terminal. Lords Generator-Mod (Display) und Turm-Mods sind Vorlagen.

## 10. Annahmen (im UL-Code prüfen, dann Werte nachziehen)
1. Ladeleistung = `ChargeRate × Output`, Entladung ohne Verlust (UL `DrainRate` ungenutzt).
2. `Capacity` in Wattminuten.
3. `TurnSpeed 22,5` als Nachführfaktor je Sekunde.
4. MP-/Schrot-Turm 25 W, Pfeilfalle 10 W, Klingenfalle Stufe 1 20 W, Sensoren 2–5 W: 7-Days-Werte aus Fan-Wiki (7-Days-Config nicht geöffnet: „7 Days nicht anfassen“).
5. Flammenfalle mit Benzin, Pfeilfalle mit Eisenpfeilen als Munition.
6. Motorfahrt Tor 0,6 s je Meter.

## 11. Noch nicht in diesem Schritt (nächste PRs)
1. Einbau in Main/Blöcke: Bauen/Abbauen der Geräte, Kabelwerkzeug, `TargetSet` aus ZombieSim füllen, `IDefenseSink` an Treffer/Blockschaden, Zombies greifen Fallen/Türme an (Wegsuche nach Haltbarkeit).
2. Fenster wie UL (UI-Thread): Generator (Tank, Ein/Aus, Last), Batterie, Turm (3 Fächer, Zielwahl, Vorschau, Kegel), Netzanzeige Terminal.
3. Gegenstände und Rezepte nach UL (Benzin, 9x19, 5,56, Schrot, Pfeile, E-Motor, Platine, Kabel, Relais, Sicherung …).
4. POI-Netze (Abschnitt 8) nach Lords Ja.
5. Release-Messung L8 auf Lords PC.


## Nachtrag 15.12. 13:47 (Lord): Fallen wie Blöcke
Lord: „Fallen sollten genauso angegriffen werden wie Blöcke, keine extra Behandlung“, „So wie es das masterdokument vorgibt“. Umsetzung: Fallen und Geschütztürme haben keine eigenen HP mehr. Jede Anlage verweist auf einen Block (`IBlockHp`, Index `Block[t]`); Abnutzung je Treffer und Zombie-Schaden gehen beide auf diese Block-HP. Zombies wählen Ziele und Wege nach Master 10g (Blockschaden nach Material, Wegsuche nach Haltbarkeit, „Gegner meiden bekannte Fallen nicht vollständig“) – ohne Fallen-Sonderlogik. Block-HP 0 → Anlage aus/zerstört. Ohne Welt dient `LocalBlockHp` (wird im Spielstand gesichert). Im Spiel: `BaseBuilder.AddDevice(zelle, gerät, baustoff)` setzt Falle/Turm als normales Bauteil (Zelle, Hindernis-Kasten, `Structure`-Teil, gespeichert in `BuildRec.Device`); Höchst-HP = Block-Haltbarkeit des Geräts aus strom.json (wie Türen ihre eigene Block-HP haben). `BuildBlockHp` liest und schädigt genau dieses Bauteil über `Structure.Damage` – denselben Weg wie Zombie-Schläge (`ZombieSim.BuildHits` in Main) und Werkzeuge. Test R-P13 belegt es mit echter Zombie-KI; Gegenproben (Faktor im Adapter, Sonderfall unzerstörbar) werden rot.
