# Änderungsprotokoll LordSurvival

Für Lord verständlich, ohne Technikbegriffe. Jede neue Version bekommt oben einen Abschnitt „## <Version> · <Datum>“
mit kurzen Punkten. Das Spiel zeigt den Abschnitt der laufenden Version im Hauptmenü („Neu in …“), wenn die Version
zum ersten Mal startet. Aktualisieren.bat schickt ihn einmal je Version an Discord. Pflege: der Spiel-Thread bei jeder neuen Version,
Lieferanten tragen ihre Punkte unter „## Nächste Version“ ein.

## Nächste Version

- Weniger Ruckler direkt nach dem Spielstart: Das Gelände in Sichtweite wird jetzt noch im Ladebild fertig aufgebaut. Das Laden dauert dadurch rund 3 Sekunden länger.
- Weltrand wie in 7 Days: In den letzten rund 130 Metern vor dem Rand liegt eine Strahlungszone. Sie macht immer stärker Schaden und schiebt dich langsam zurück. Das gilt auch in alten Spielständen, eine Basis direkt am Rand nimmt dort also Schaden.
- Feste Testwelt: Im Menü startet „Testwelt“ immer dieselbe Welt zwischen einem Dorf und einem Hof. Nach 5 Minuten beginnt eine Hordennacht.
- Fehlerberichte entstehen jetzt automatisch: Bei einem Absturz, Fehler oder Ruckler legt das Spiel selbst einen Bericht mit Bild im Ordner „fehlerberichte“ ab. F12 schreibt zusätzlich einen von Hand.
- Debug-Menü mit F10: Zeit vorspulen, Hordennacht sofort, Teleport, Gegenstände, unverwundbar, FPS-Anzeige.
- Vor dem ersten Start einer neuen Version werden deine Spielstände automatisch gesichert.
- Nachts kann ein Bot die Testwelt drei Spieltage lang durchspielen und morgens einen Bericht ablegen.
- Ladezeiten werden gemessen (Ziel: Welt in unter 20 Sekunden spielbar).

## M2-0.42.0-cp · 8.12.2026

- Zombies laufen in der Hordennacht als dichter Pulk und drängeln sich nicht mehr ineinander.
- Herstellen ist vereinfacht: wenige Grundrezepte wie in Undead Legacy, der Rest folgt nach dem Grundgerüst.
- Neue Beute in Apotheke, Bäckerei, Supermarkt und Autowerkstatt.
- Die Makarov-Pistole merkt sich ihren Magazinstand im Spielstand.
- Speichern ruckelt nicht mehr, und ein abgebrochenes Speichern zerstört keinen Spielstand.
- Türen lassen sich öffnen und schließen, Zombies kommen nur durch offene Türen.
- Gürtel und Stationen: Plätze lassen sich sauber wählen, Werkbänke stehen auf dem Bauraster.
- In der Hordennacht schlafen die übrigen Zombies, damit die Bildrate hoch bleibt.
