# Wandbruch – Schnittstelle für Waffen, Zombies, Feuer und Gebäude

Stand 16.12.2026, Branch `claude/project-thread-bsgyaw`. Master v19 04d („Kollision nach Form“, Bruchflächen zeigen das Innenmaterial), Nachtrag C (Blockschaden nach Vorbild).
Auftrag Lord 15.12. 21:54–22:30: Löcher dynamisch in allen Größen und Baustoffen, Sprengen per Rakete, Dynamit und Zombies, Kollision nach Lochform, Schutt bleibt liegen, härteres Material braucht mehr Kraft.

## 1. Einschlag melden (alles, was eine Wand trifft)

```csharp
structure.Einschlag(Einschlag.Rakete(trefferpunkt, flugrichtung, seed));   // rechnet im Hintergrund
```

- `trefferpunkt`: Weltpunkt auf der getroffenen Wandfläche. `flugrichtung`: Richtung **in die Wand hinein** (nicht die Flächennormale).
- `seed`: frei wählbar, aber gleich bleibend (gleicher Seed = gleiches Bruchbild). Er wird mit dem Einschlag gespeichert.
- Die Rechnung läuft im Hintergrund. `Structure.Poll()` übernimmt sie im nächsten Bild (das passiert bei `Main` schon). Danach folgen Netz und Kollision über den normalen Neuaufbau.
- `EinschlagSofort(e)` rechnet sofort, für Laden, Tests und Baupläne.
- `BruchBeschaeftigt`: Es wird noch gerechnet. `LetzterBruch`: das letzte Ergebnis.

| Fabrik | Energie | Art | Wer ruft auf |
|---|---|---|---|
| `Einschlag.Zombie(p, dir, seed)` | 1 | Schlag | Gegner-KI, je Treffer auf einen Wandblock |
| `Einschlag.Vorschlaghammer(p, dir, seed)` | 3 | Schlag | Spieler-Werkzeuge |
| `Einschlag.Schuss(p, dir, kaliber, seed)` | Kaliber (Gewehr 4) | Projektil | Waffen |
| `Einschlag.Dynamit(p, dir, seed)` | 40 | Explosion | Sprengstoff |
| `Einschlag.Rakete(p, dir, seed)` | 70 | Explosion | Raketenwerfer |

Die Energie-Einheit ist ein Zombieschlag. Die Werte für Dynamit und Rakete sind geschätzt; der Abgleich mit den `items.xml` von 7 Days ist offen.

## 2. Härte je Baustoff

Widerstand = Haltbarkeit des Baustoffs / Ziegel (`BaseBuilder.MatHp`): Holz 0,42 · Blech 0,83 · Ziegel 1 · Beton 4,17 · Stahlbeton 6,25.
Ein Loch gleicher Größe braucht Energie × Widerstand. Ergebnis heute: Ein Dynamit bricht 1 m Holz, Ziegel und Blech durch. Beton hält ein Dynamit aus, zwei brechen ihn durch. Stahlbeton hält auch zwei aus.
`WandBruch.WerteFuer(kind)` liefert Widerstand, Durchschuss, Randbruch und Schuttdichte.

## 3. Durchschuss (Waffen)

`WandBruch.Durchschlag(kind, dicke, energie)` gibt die Restenergie hinter `dicke` Metern Baustoff zurück (0 = das Geschoss steckt). Richtwerte für das Gewehr (Energie 4): Holz 30 cm, Ziegel 13 cm, Beton 9 cm, Stahlbeton 6 cm, Blech 1,2 cm.
Schüsse **durch ein Loch** treffen nichts: Die Kollision des Lochblocks folgt der Lochform. Sie wird aus dem Fern-Netz gebaut und weicht höchstens 1,5 cm von der Sicht ab.

## 4. Was nach dem Einschlag passiert

- `Structure.Eingeschlagen` (static Action) läuft auf dem Hauptfaden, sobald ein Einschlag übernommen ist. VFX und Klang hängen sich hier an (VFX ist schon angeschlossen: `Main.WandBruchVfx` → `VfxSystem.WandBruch`).
- `BruchErgebnis` enthält: `Treffer` (Teil-ID, −1 = nichts getroffen), `Normale`, `Durch` (durchgebrochen), `Wirksam` (Energie nach Widerstand), `Schutt` (Einzelstücke für die Physik), `Haufen` (Schutthaufen am Wandfuß), `SchuttVolumen`, `Millisekunden`.
- Schutt fällt nur auf die Seite, auf der Material frei wird. Ein Schlag von innen ohne Durchbruch wirft keinen Schutt nach außen. Bei einer Explosion fliegt das Material vom Zentrum weg.
- Teile mit weniger als 12 % Restvolumen fallen ganz weg (Statik wie bei `Kill`). Bei den übrigen sinken die HP mit dem Restvolumen.

## 5. Spielstand

`Main.WandBruchSpeichern/Laden` speichert je Bau die Einschläge, den liegenden Schutt und die Haufen. Beim Laden werden die Einschläge wiederholt, ohne erneuten Schaden; das Bruchbild ist bitgleich.

## 6. Leistung (Cloud, 16.12.)

- Rechnung je Einschlag im Hintergrund: Rakete auf Ziegel 21–33 ms, Zombieschlag 0,3 ms.
- Lochnetz 77 ms je Block (Hintergrund). Unveränderte Lochblöcke kommen aus dem Zwischenspeicher: Ein Neuaufbau nach dem zweiten Treffer dauert 0,16 s statt 1,44 s.
- LOD: Lochblöcke liegen in eigenen Netzen je 8-m-Zelle. Ab 25 m wird das Fern-Netz gezeigt, mit 24–66 % der Dreiecke.
- Dünne Wandsets (Holz/Blech, 4 cm, als Box-Teil): Lochnetz Holz ~35 ms, Blech ~93 ms je Block. Gitter ≤ Dicke/0,9 (sonst Spalt an der Blockgrenze); Blech wird flach vernetzt und danach als fertiges Netz gebogen (`Fracture.Field.Biegt/Biegung`), die Lappen am Lochrand biegen in Schlagrichtung auf. Test „dünne Platten“: kein Spalt, ≤ 120 ms je Block.
- Auf dem PC noch nicht gemessen (Leistungsprüfer): Bildzeit, B je Bild und Speicher (~0,6 MB je Lochblock) in der Hordennacht.

## 7. Verfallsstufen für Gebäude (Gebäude-Bauer)

`structure.Verfallen(stufe, seed)` nutzt denselben Bruch wie das Spiel (VERFALLSSTUFEN.md des Planers):
- Stufe 1 „leicht“: Abplatzer und Schlagspuren an ~4 % der Außenwandteile, durch Zombieschläge von außen.
- Stufe 2 „mittel“: Wandlöcher an ~10 % der Außenwandteile (Vorschlaghammer-Serien, je ~40 Teile ein Sprengloch), dazu Schutthaufen.
- Teileinsturz (V3/V4) bleibt beim Gebäude-Bauer.

Gleicher Seed ergibt dasselbe Bild. Die Einschläge stehen in `Einschlaege` und landen im Spielstand. Beim Laden setzt `Main.WandBruchLaden` jeden Bau mit gespeicherten Einschlägen zuerst zurück (`WandBruchZuruecksetzen`) und wiederholt dann die Liste, so wird nichts doppelt.
In die Welterzeugung ist das noch **nicht** eingebaut. Das darf erst mit einer neuen `ls-gen`-Version passieren, weil sich sonst alte Seeds ändern. Achtung Ladezeit: etwa 77 ms je Lochblock (Hintergrund).
Vorschau: `LS_WB_MAT=ziegel LS_WB_VERFALL=0,1,2` (Bild wb49).

## 8. Offene Anschlüsse (die Threads ruhen, nicht geweckt)

- Spiel-Thread: Raketenwerfer, Dynamit und Schuss rufen `Structure.Einschlag` auf.
- Gegner-KI: Zombieschläge auf Wandblöcke rufen `Einschlag.Zombie` auf, zusätzlich zum bisherigen `Damage`, solange es beide Wege gibt.
- Feuer-Plan: Abbrand soll denselben Bruch nutzen.
- Leistungsprüfer: Hordennacht mit vielen Lochblöcken messen.
