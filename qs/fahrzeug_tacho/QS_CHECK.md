# QS_CHECK – Fahrzeug-HUD (Tacho unten mittig), 17.12.

## Auftrag
- Lord 17.12. 20:17: „für die Autos ein GUI, ein Tacho mit allen nötigen Anzeigen, unten mittig im Bild“. Koordinator: für Fahrrad, Motorrad, Quad, Lada; nur beim Fahren; Schalter Ein/Aus; Fahrrad zeigt Teilmenge; nur Cloud.
- Entwurf in vier Runden (v1 „3 von 10, KI-Slop“ → v5): Lord 20:49 „mehr Tiefe und 3D“, 20:51 „sehe keine Tiefe“, 20:53 „Ja bitte“ zu v5 (`bilder/entwurf_tacho_v5.png`).
- Vorbild: echte Armaturen (Fotoansicht Commons: Motorrad-Tacho, Oldtimer-Armaturenbrett; nur angesehen, nichts übernommen). Keine Marken.

## Master-Abgleich
- Kap. 11 (Fahrzeuge): „Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand, Stauraum“ → Anzeigen für Tempo, Tank/Ausdauer, Zustand, Traglast, Licht, Motor, Reserve, Schaden.
- Kap. 12 (Oberfläche): einstellbar (Ein/Aus, drei Größen), Stil der bestehenden Oberfläche (dunkle Schiefertöne, Bernstein statt türkis wegen Armaturlicht).
- Fahrzeugwerte mit dem Fahrzeug-Thread abgestimmt: kein Gang/keine Drehzahl (gibt es nicht), keine Hupen-Lampe (kein Zustand), Tempo bei Vierrad aus `Fahrgestell.LinearVelocity`.

## A – Funktion
- `game/src/UI/FahrzeugHud.cs`: Steuerknoten, unten mittig, nur sichtbar beim Fahren, Schalter und Größe aus `GameSettings` (`FahrzeugHud`, `FahrzeugHudGroesse`, Einstellungen → Oberfläche, Standard an/groß). Verdrahtung: `Main.Fahrzeuge.cs` (VehicleFrame), `MainUi.cs` (Anlegen).
- Anzeigen: Rundtacho km/h (Nadel, Tempo im Fenster), links Tank (Motorfahrzeuge) bzw. Ausdauer (Fahrrad), rechts Zustand, Traglast-Segmente mit kg, Lampen Licht/Motor/Reserve/Schaden. Fahrrad: 3 Lampen, kein Motor.
- Tachoende je Fahrzeug über dem Sprinttempo (Fahrrad 40, Motorrad 60, Quad 80, Geländewagen 100 km/h). Nadel gedämpft, Schatten behält die Lichtrichtung.
- Bilder: `tools/ui/tacho_bauen.py` erzeugt alle Ebenen (eigene Zeichnung, keine Fremdbilder) nach `game/assets/ui/tacho/`.

## G – Messwerte
- Test `FahrzeugHudTest` (einzeln grün): Bilder vorhanden, Skala > Sprinttempo, Messwerte (Tank 0,50, Zustand 0,25, Licht, Traglast), an/aus/ohne Fahrzeug, Lampenebenen Fahrrad/Motorrad, Einstellung speichern/laden.
- `FahrzeugZubehoer` weiter grün.

## M – Maßstab
UI-Basis 1920×1080: Tacho 640×268 bei „groß“ (1/3 Breite, ¼ Höhe), 0,8 mittel, 0,65 klein. Texte klein, aber lesbar nur bei „groß“.

## P – Leistung
- Nadeln/Schatten nur drehen, Zahl und Lampen nur bei Änderung neu setzen. Gemessen im Test: **0 B Speicherbelegung in 2000 Bildern** (steady state).
- Bildkosten: 3 Zifferblätter × 7 Ebenen + Gehäuse, alles Texturen, kein Shader. Messung im Release (Frametime ≤ 13,99 ms) steht aus, PC erst nach BB1-Ende.

## V – Vorher/Nachher
`bilder/spielbilder_tacho_v6.png`: gleiche Spielszene ohne/mit Tacho (echte Engine, Vulkan/lavapipe), dazu alle vier Fahrzeuge. 7 Days: Minibike/Motorrad zeigen nur schlichte Anzeige am Rand; unser Tacho ist ausführlicher auf Lords Wunsch (Rangfolge Lord > UL > 7 Days).

## Ehrliche Note
**8/10.** Optik wie im Entwurf, Tiefe sichtbar. Offen: (1) kleinste Beschriftungen (Tank, Zustand, km/h) nur bei „groß“ gut lesbar; (2) Preview-Szene ohne Fahrzeug: Quad/Geländewagen haben auf diesem Branch noch keine Traglast (zeigt 0/0 kg, kommt mit dem Fahrzeug-Thread); (3) echte Parallaxe (Nadel mit Kopfbewegung) nicht gebaut; (4) Release-Frametime und PC-Bild offen; (5) Gebrauchsspuren sind gleichmäßiger als bei einem Foto.
