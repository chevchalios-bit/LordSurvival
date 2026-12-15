# Sound Fahrzeuge und Waffen – QS_CHECK

Branch `claude/project-thread-0yxc61` (Basis main 1b29852a + eingemergt `origin/claude/fahrrad` f5dd47fd, weil der Fahrzeug-Code dort liegt).
Auftrag Lord 15.12. (Vollgas 12:17): Fahrzeugklänge (Fahrrad Kette/Freilauf/Bremse, Motorrad Leerlauf/Drehzahl-Layer/Schalten/Anlassen/leerer Tank),
Waffenhandling (Schussklang mit Hall je Umgebung, Mechanik, Hülsen), Umgebung folgt später.

## Was
- `tools/sound/fahrzeuge_waffen_synth.py`: eigene Synthese (numpy + ffmpeg, keine fremden Aufnahmen, reproduzierbar, Messbericht `assets/sounds/fahrzeuge/MESSWERTE.txt`).
  Motorrad: 5 Drehzahlschleifen (1400 … 8500/min, Einzylinder-Viertakt, Zündfolge, Ventilticken, Ansaugrauschen), Anlassen, Anlassen bei leerem Tank (nur Orgeln),
  Stottern beim Leerlaufen, Zündung aus, Schalten (je 8 Varianten). Fahrrad: Kettenlauf, Freilaufklicken, Bremsquietschen (Schleifen). Reifen auf Asphalt, Kies, Erde,
  Schlamm (Schleifen). Ständer, Aufsteigen, Absteigen (je 8). Hülsen: Pistole/Gewehr/Schrot × Beton/Holz/Metall/Erde/Kies × 8 = 120 Dateien.
- `Audio/VehicleSoundModel.cs`: reine Rechnung (Gänge, Drehzahl mit Kupplungsschlupf und Drehzahllücke beim Schalten, Überblendung gleichleistungs, Zustandsautomat
  Aus/Anlassen/Läuft, Kette nur beim Treten, Freilauf beim Rollen, Bremse, Reifen nach Untergrund und Nässe).
- `Audio/VehicleAudio.cs`: Klangknoten je Fahrzeug (Kind von `Vehicle`), Schleifen starten/stoppen nach Hörbarkeit, parkende Fahrzeuge 0 Stimmen.
- `AudioHub`: Schuss trocken auf Waffen-Bus + nass über Raumbus der Umgebung (`HallBus`: Wald, Stadt, Offen, Raum klein/groß, Keller), neuer Bus `Hall_Aussen_Offen`;
  Schalllaufzeit d/343 s ab 35 m; Hülsen (`Casing`, 0,28 s nach dem Schuss, Fläche nach Untergrund); Verzögerungsring ohne Zuteilung.
- `Player`: Schuss → `Shot` + `Casing`, leeres Magazin → Leerklick, Nachladen → Magazin raus/rein/Anschlag/Verschluss zu festen Anteilen der Nachladezeit.
- `Main`: **AudioHub wurde im Spiel nirgends angelegt** (nur in UiPreview), damit waren UI-, Wetter-, Zombie- und Schussklang im echten Spiel stumm. Jetzt `AddChild(new AudioHub())`
  außer bei `--test` und `--ohne-klang`. Spiel-Thread bitte bestätigen und Wetter/Indoor/Ambience/Schritte anschließen (siehe Offen).

## Master v19 je Funktion
| Funktion | Kapitel | Zitat |
|---|---|---|
| Fahrzeug-Geräusch überhaupt | 11 Mobilität | „… mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand, Stauraum, Markern und Besitz abbilden.“ |
| Motor-/Reifenklang | 11a Bedienung | „Cockpit und Außenansicht mit nachvollziehbaren Motor-, Reifen- und Federungsgeräuschen verbinden.“ |
| Gänge, Drehzahl, Motorbremse | 11a Antrieb und Last | „Drehmoment, Übersetzung, Motorbremse, Rückwärtsgang, Handbremse und Steigfähigkeit modellieren.“ |
| Reifenklang nach Untergrund/Nässe | 11b | „Staub, Spritzer, Glanz, Geräusche und Fußspuren müssen zum Untergrund passen.“ |
| Fahrrad Kette/Freilauf leise | 11h | „Fahrrad: leise, ohne Treibstoff, wenig Stauraum.“ (Pegel Kette −32, Freilauf −30 dB RMS, deutlich leiser als Motor) |
| Leerer Tank, Anlassen | 11i | „… Tank mit Treibstoff …“ (Pflichtteile Motor, Batterie, Tank); Zündschlüssel/Kurzschluss folgen mit dem Fahrzeugmenü, Anlassen hier an das Aufsteigen gekoppelt |
| Waffenklänge aus Lords Mods | Nachtrag O | „Alle Waffenklänge … Handhabung (Nachladen in Teilen, Verschluss …) kommen aus Lords 7DtD-/Undead-Legacy-Mods.“ – Schuss/Handling der Mods bleiben unverändert, nur die Raum- und Zeitbehandlung ist neu. |
| Schussklang mit Hall, Laufzeit | 12 Rückmeldung | „… räumliche Schritte, Materialklänge … Wetter … abstimmen.“ + KLANGREGELN 2 (Hall_*-Busse) |
| Hülsen | **kein Master-Text** | Lord-Auftrag 15.12. (Koordinator-Relay „Mechanik, Hülsen“). **P1 für Ober-QS: Nachtrag im Master**; Hülsenklänge sind Eigensynthese, weil die Mods keine Hülsenklänge liefern. |
| Abweichung | Vorspann | „Fahrzeuge erst danach“ – Lord hat Fahrzeuge am 15.12. ausdrücklich beauftragt (Lord > Master). |

## Prüfungen (Cloud, Godot 4.7.2 mono)
- Neue Tests in `AudioTest`: Motorrad Gänge/Drehzahl/Überblendung, Anlassen/leer/Stottern/Aus, Fahrrad Kette/Freilauf/Bremse, Reifen + **0 B je Takt (20.000 Takte)**,
  Hall je Umgebung/Hülsenfläche/-art, Dateien je ≥ 8 Varianten. Ergebnisse siehe Nachtrag unten.
- Schleifen: Nahtsprung unter dem 99,9-%-Normalschritt, alle 12 `OK` (MESSWERTE.txt). Cloud kann nicht hören: Hörprobe über Ober-QS im Zusammenhang (Video mit Spielton) offen.

## A / G / M / P / V
- A: Lords Hörabnahme fehlt (Eigensynthese klingt wie sauberes Sounddesign, kein Fotorealismus – Lord entscheidet, ob einzelne Klänge später durch Mod- oder CC0-Aufnahmen ersetzt werden; Schlüssel bleiben gleich).
- G: entfällt (kein Bild).
- M: Hüllen/Abstände: Motor hörbar bis 90 m, Reifen 45 m, Kette/Freilauf 30 m, Schuss 400 m (wie bisher), Hülse 25 m.
- P (Leistung): Klangmodell 0 B je Takt (Test). Stimmen je Fahrzeug höchstens 2 Motorstufen + 2 Reifenarten + Kette/Freilauf + Bremse + 1 Einzelklang = 8, nur beim Fahren.
  Schuss jetzt 2 Stimmen (trocken + Hall) statt 1, Hülse 1; Verzögerungsring 24 Plätze, danach verworfen (Dauerfeuer). Speicher: 77 Fahrzeugdateien 1,3 MB, 120 Hülsen ~0,4 MB.
  Vorher/nachher-Bildzeit: nicht in der Cloud messbar, **PC-Release-Lauf beim Leistungsprüfer anzumelden** (Hordennacht mit Dauerfeuer + Fahrt Motorrad).
- V: Rangfolge Lord > UL > 7 Days: 7 Days hat Fahrzeugklang pro Fahrzeug (Motor-Loop, Hupe); Gänge/Drehzahl-Layer und Hall sind darüber hinaus (Lord 15.12. 07:26 „7 Days = Maßstab, keine Grenze“).

## Offen
- Spiel-Thread: Wetter (`Precip`, `SetWind`), `Indoor`, `Ambience` und Schritte je Bild anschließen; erst dann gilt der Hall je Raum wirklich (bis dahin Standard Wald/draußen).
- Waffen-Designer: Zeitmarken der Nachladeklänge je Waffe an die Regie-Clips binden (jetzt feste Anteile 0 / 45 / 72 / 88 %).
- Schlamm-/Federungs-/Aufprallklänge, Fahrzeughupe, Seilwinde, Autos: folgen mit Vierrad-Physik.
- Generator-/Strom-Klänge: Game-Designer-Thread.

## Nachtrag Testlauf (15.12., Cloud, frischer Import)
- Volle Suite: **289 bestanden, 0 fehlgeschlagen** (`-- --test`), darunter 6 neue Klangtests (Motorrad Gänge, Anlassen/leer/Stottern/Aus, Fahrrad, Reifen + 0 B je Takt über 20.000 Takte, Hall/Hülsen, Dateien je ≥ 8 Varianten).
- Rauchtest (`-- --smoke`) nicht gelaufen: kein Welt-/POI-Eingriff. Klangeinbau in `Main` (AudioHub) betrifft nur Nicht-Testläufe, bitte im PC-Release-Lauf beim Leistungsprüfer mitmessen.

## Nachtrag Code-QS-Runde 2 (15.12.)
- P1 (1): `origin/main` (Quad/Geländewagen) eingemergt, Konflikte in `Vehicle.cs` (Klang vor dem Vierrad-Return) und `docs/LIZENZEN.md` aufgelöst, keine History umgeschrieben.
- P1 (2): `LastInput = inp` steht jetzt vor dem Vierrad-Zweig; `VehicleAudio` nutzt `AmBoden` (Vierrad: Räder am Boden). Quad nutzt die Motorrad-Schichten, Gangtempi nach `TempoSprint/14` gestreckt (Motorrad unverändert 1,0). Master Kap. 11h „Quad: zwischen Motorrad und Pkw“ – ein Einzylinder-ATV-Motor passt zu den Motorrad-Schichten, ein eigenes Modell folgt mit Pkw/Geländewagen (Vierzylinder).
- P1 (3): neue Verdrahtungstests mit echtem Hub im Baum: Schuss über `Player.AttackForTest` löst Trocken- und Hall-Stimme und wartende Hülse aus (vorher 0/0/0); Motorrad und Quad mit `InputOverride` Gas 1 → Drehzahl > 2000, Schichtsumme > 0,9. **Gegenprobe rot** bestätigt (LastInput hinter den Vierrad-Zweig → Quad-Test fehlgeschlagen).
- Lizenz: die Probe mit dem echten Leerlauf (dklon, CC BY-SA 3.0) ist wieder aus dem Paket und dem Code entfernt; Quellen bleiben nur lokal in `_quellen\sounds\auswahl_netz`.
- Volle Suite nach main-Merge: **314 bestanden, 0 fehlgeschlagen**.
