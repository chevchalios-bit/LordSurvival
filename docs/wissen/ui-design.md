---
name: UI-Design
description: Gültige UI-Regeln (Vorbild Undead Legacy, Stil, Dateigrenzen) als Kurzblatt
---
Kurzblatt. Den Verlauf vom 6.12. (Tafeln, PR #3, Bildstudio) habe ich wörtlich nach archiv/ui-design-6-12.md verschoben. Der Thread „Spieloberfläche gestalten“ ist geschlossen.
- Die UI richtet sich SEHR STARK nach Undead Legacy (Aufbau, Bedienung, Dichte, Qualitätsfarben). Grafik, Icons und Texte sind eigen. Nach Master v18 12a gibt es für jedes neue Fenster eine Vergleichstafel, umgesetzt wird erst nach Lords Abnahme. Abnahme durch UI-Designer und Beta-Tester. Fahrzeugmenü erst mit M3.
- Für das Vorbild darf D:\Steam\…\Mods\UndeadLegacy (Config/XUi) gelesen werden, aber nur Lage und Größe, nichts übernehmen.
- Stil (Lord 14:47, „so festhalten“): kühle Schiefertafeln, Auswahl türkis, Qualität als Fachfläche mit Balken unten, Blättern „‹ 1 › N insgesamt“, gerenderte Gegenstandsbilder aus dem Bildstudio (game/src/UI/Icons/ItemStudio*.cs). Später werden sie mit echten Modellen aus dem Asset-Thread neu gerendert.
- Karte wie das UL-Kartenfenster, aber das Kartenbild detailliert wie ein Satellitenbild. Gürtel mit 10 Plätzen (Tasten 1–0). Rechtsklick-Menü wie in 7 Days.
- Dateigrenzen: UI-Code nur unter game/src/UI/, die Verdrahtung in Main.cs macht der Spiel-Thread (game/src/UI/FENSTER.md). .import-Dateien nicht einchecken.
- Bilder nie direkt an Lord, nur über die Ober-QS nach Endfreigabe. Jede Abgabe braucht ein QS_CHECK.md (Prüflisten A/G).
- Schrift-Prüfbilder in 2560×1440 rendern: Die UI-Basis ist 1920×1080, und die 1600×900-Vorschau (Faktor 0,83) reißt Wörter auseinander. Das ist kein Font-Fehler (8.12.).
- Offen: 68 doppelte Formnamen im Katalog (Bitte an Block-Designer). Gegenstandsbilder mit echten Modellen.
