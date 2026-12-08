# LordSurvival – Testversion spielen

**Aktualisieren:** Doppelklick auf `Aktualisieren.bat` im Ordner `I:\LordSurvival`. Holt den neuesten Stand (git pull), importiert neue Modelle, baut den Code und exportiert `builds\LordSurvival.exe` neu. Ohne diesen Schritt startet `Spielen.bat` die alte .exe.

**Starten:** Doppelklick auf `Spielen.bat` im Ordner `I:\LordSurvival`.
Die Datei startet `builds\LordSurvival.exe`. Fehlt die .exe, startet sie das Spiel ersatzweise mit dem mitgelieferten Godot.
Das Spiel öffnet im Fenster (1600 × 900). Mit Alt+Enter wechselst du in den Vollbildmodus und wieder zurück.

Spielstände liegen unter `%APPDATA%\Godot\app_userdata\LordSurvival\saves`. Das Spiel speichert alle 5 Minuten automatisch und hält 10 Generationen vor.

## Steuerung

| Taste | Aktion |
|---|---|
| W A S D / Pfeiltasten | laufen |
| Maus | umsehen |
| Umschalt | sprinten (laut, kostet Ausdauer) |
| Leertaste | springen, an Kanten hochziehen (Parkour) |
| C / Strg | ducken (leiser, schlechter zu sehen) |
| Linke Maustaste | schlagen: Zombies, Bauteile, Türen, Boden (graben) |
| E | benutzen: Türen, Luken, Regale, Kisten, Aushang, Aufträge, Geräte |
| F | Lampe an/aus |
| Tab oder I | Rucksack: Inhalt, Benutzen, Bausätze aufstellen, Forschungsunterlagen lesen; Reiter Herstellen (Handarbeit) |
| B | Baumodus an/aus: Linksklick setzen, Q Form (12 Formen), T Material (7 Materialien), R drehen, X Rückbau, G reparieren |
| J | Tagebuch: Herausforderungen und Schatzkarten |
| 1 | Konserve essen |
| 2 | Wasser trinken |
| 3 | Verband (stoppt Blutung) |
| 4 | Schiene (Bruch, Verstauchung) |
| Esc | Menü: Fortsetzen, Speichern, Weiterspielen, Neue Welt, Beenden |
| F3 | Leistungsanzeige (FPS, Bildzeit) |
| F4 | Messlauf (schreibt eine CSV-Datei) |
| F6 / F7 | Test: Horde auslösen / +1 Spielstunde |
| F10 | Debug-Menü: Zeit vorspulen, Hordennacht sofort, Horde, Wetter, Teleport, Gegenstände geben, unverwundbar, FPS-Anzeige |
| F12 | Fehlerbericht von Hand (Bild, Position, Seed, Log) |

**Testwelt:** Im Hauptmenü startet „Testwelt“ immer dieselbe Welt (Seed LORD-16) zwischen einem Dorf und einem Hof; nach 5 Minuten beginnt eine Hordennacht. So spielen QS, Bot und du immer dieselbe Szene.

**Fehlerberichte entstehen automatisch** bei Absturz, Fehlern, Rucklern, Freezes und auffälligen Zuständen (zum Beispiel Figur unter dem Gelände). Sie liegen in `I:\LordSurvival\fehlerberichte\<Zeit>_<Art>\` (bericht.md + bild.jpg).

**Sicherung:** Vor dem ersten Start einer neuen Version kopiert das Spiel deine Spielstände nach `%APPDATA%\Godot\app_userdata\LordSurvival\sicherung_versionen\`, Aktualisieren.bat zusätzlich nach `backups\spielstaende\`.

## Was du ausprobieren kannst

- **Orte:** Weiler, Dörfer, Kleinstädte und eine Stadt mit Ruinenkern, dazu Höfe, Hütten und Raststätten. In Häusern stehen Kisten mit Beute.
- **Zombies:** Ihre Dichte hängt vom Ort ab (Stadtkern am dichtesten). Sie reagieren auf Geräusche und darauf, ob sie dich sehen. Nachts sind sie schneller.
- **Häuser:** Zombies steigen durch Fenster und schlagen geschlossene Türen ein. Drinnen bist du nicht sicher.
- **Wanderhorden:** Sie ziehen alle 6 bis 24 Spielstunden durch, mit 40 bis 400 Zombies.
- **Bunker in Stufe 1 bis 3:** Die Zugänge sind versteckt, unter Teppich, Regal oder Brettern, im Brunnen oder als Stollen. Notizen in Häusern geben Hinweise. In Anlagen der Stufe 3 brauchst du Sicherung und Strom für die Sicherheitstür.
- **Zerstörung:** Wände, Türen und Decken lassen sich einschlagen. Ohne Träger stürzen Teile ein. Du kannst auch graben.
- **Aufträge am Aushang in Orten:** Es gibt Stufe 1 bis 6 und acht Arten: Suchen, Räumen, Bergen, Strom, Liefern, Stellung halten, Erkunden und Reparieren. Dazu kommen Eilaufträge und der Kombi-Auftrag. Als Belohnung wählst du eins von drei Angeboten.
- **Überleben:** Hunger, Durst, Ausdauer, Blutung und Brüche.

## Bekannte Grenzen dieser Testversion

- Die Grafik ist noch Platzhalter (einfache Formen). Das realistische Aussehen kommt in späteren Meilensteinen.
- Es gibt noch keinen Klang.
- Fahrzeuge, Händler, Handwerk und Bunker der Stufen 4 und 5 sind geplant, aber noch nicht drin.
- Häuser haben bisher nur einen Raum und kein Obergeschoss.
- Die Leistung ist auf 120 FPS bei 1440p mit 600 Zombies ausgelegt. Den Pflichttest gibt es im Menü. Bitte nur starten, wenn kein anderes Spiel läuft.

Rückmeldungen bitte einfach im Projekt schreiben, gern mit Uhrzeit und Ort, an dem es passiert ist.
