# LordSurvival Studio – Rollen und Ablauf

Stand: 06.12.2026 · nach Masterdokument v18, Kapitel 13c–13e · gilt für aktive Arbeitssitzungen. Ein dauerhaft laufendes Team wird dadurch nicht eingerichtet.

## Rollen

| Rolle | Wer | Verantwortung | Liefert | Gibt frei |
|---|---|---|---|---|
| Auftraggeber / Executive Producer | **Lord** | Ziele, Prioritäten, Stilrichtung, letzte Abnahme | Wünsche, Entscheidungen, Messungen am Referenz-PC | Meilensteine |
| Direktor & Hauptagent (Integration) | Claude (Hauptsitzung) | plant Meilensteine, integriert Änderungen, sichert geprüfte Stände, schreibt UEBERGABE.md | Builds, Übergabe, Berichte alle 30 min | technische Checkpoints |
| Controller / Supervisor (QS) | Claude-Prüfer (eigener Durchgang) | gleicht Aufgaben mit dem Masterdokument ab, prüft Freigabekriterien, begrenzt parallele Arbeit an denselben Dateien | priorisierte Befundliste P0–P2 | Board-Status „freigegeben“ |
| Game Designer | Claude-Rolle | Regeln, Balance, Zahlen aus dem Masterdokument in Daten umsetzen | Designnotizen in docs/design/ | Regelverhalten |
| Programmierer (Entwicklungsagenten) | Claude-Rollen je Komponente | abgegrenzte Änderungen an genau einer Komponente | Code + passende Tests | – |
| Grafiker | Claude-Rolle, später echte Assets | Modelle und Konzeptgrafiken nach 04a–04c (Oberfläche: UI-Designer, Optik: Technical Artist) | Modellliste, Vergleichsbilder | neue Modelle (Darstellungstest) |
| Welt-Designer | Claude-Rolle (Thread „Zufallswelt mit Landschaft, Biomen und Wetter ausbauen“) | ganze Landschaft nach 01/01a/01d/01e/03/03a: Berge, Täler, Wälder, Seen, Flüsse, Dörfer, Städte, Gebäude; Welt immer stimmig und realistisch | Generator, Übersichtskarten, Stimmigkeitsbericht über 20 Seeds | Weltgenerator, Landschaft, Biome |
| Technical Artist | Claude-Rolle | Optik und Bildqualität: Licht, Schatten, Shader, Materialien, Post, Himmel, Wetter (04a–04d, 10e); Asset-Pipeline (_quellen, 2K, Unreal-Export per Remote Control) | Shader, Materialien, Vergleichsbilder | jede optische Änderung (mit Performance) |
| UI-Designer | Claude-Rolle | Oberfläche und HUD nach 12/12a, sehr stark nach Vorbild Undead Legacy mit eigenen Grafiken; Vergleichstafel je Fenster | Vergleichstafeln, Fensterentwürfe | jede Änderung an der Oberfläche |
| VFX Artist | Claude-Rolle | Blut, Gore, Partikel, Decals, Staub, Splitter, Feuer, Rauch, Wasser nach 10f mit festen Obergrenzen; Plan: https://claude.ai/artifact/1ctxiSB7dwKK8CsGJYRPYZ | Effekte, vfx.json, Vorschaubilder | Effekte (zusammen mit Performance) |
| Sound Artist | Claude-Rolle, später echte Aufnahmen | Schritte, Materialklänge, Horden, Wetter, Untertitel | Klangliste, Audiodateien | Hörprobe |
| Performance-Agent | Claude-Prüfer (eigener Durchgang) | CPU, GPU, Speicher, Ladezeiten, Bildzeiten; trennt Messung von Vermutung | Leistungsbefunde, Messanleitung | Leistungsziel 10d |
| Beta-Tester | Claude-Prüfer, spielt in der Cloud (PC nur für Leistungsmessung) | reproduziert Fehler, spielt den integrierten Stand, prüft Optik per Screenshots (Löcher, T-Pose, HUD am Rand, Brücken, Leiter) | Fehlerberichte mit Schritten und Bildern | – |

Regeln:
- Statusmeldungen brauchen keine Bestätigung. Bei einem Blocker wird an unabhängigen Aufgaben weitergearbeitet.
- Keine Arbeit oder Testabdeckung behaupten, die nicht ausgeführt wurde. Fensterlose Tests belegen nur CPU-, Logik- und Speicheraufgaben.
- Ausführbare Dateien werden während laufender Tests nicht überschrieben.
- Sichtbare Änderungen brauchen einen Darstellungstest am echten Bildschirm. Bis dahin bleibt die grafische Abnahme offen.

## Abnahme nach Aufgabenart (Master v18, 13e)

- Neue Gebäudeart: Designer, Grafiker, Performance, Beta
- Neue Auftragsart: Designer, Beta, Controller
- Leistungsänderung: Performance, Beta
- Neue Klänge: Sound Artist, Beta
- Speicherstand: Controller, Beta
- Änderung an der Oberfläche: UI-Designer, Beta
- Neue Effekte, Blut und Gore: VFX Artist, Performance, Beta
- Optik, Licht, Shader, Materialien: Technical Artist, Performance, Beta
- Weltgenerator, Landschaft, Biome: Welt-Designer, Controller, Beta
- Meilenstein: alle Rollen, zuletzt der Auftraggeber

## Ablauf je Aufgabe

geplant → in Arbeit → in Prüfung → freigegeben (oder blockiert)

Freigegeben ist eine Aufgabe erst, wenn Verhalten und Prüfumfang beschrieben sind, der Code integriert ist, der Build gelingt und passende Tests bestanden sind (Kapitel 13d).

## Prioritäten

- **P0** Datenverlust, Abstürze, nicht baubare Stände
- **P1** nächster spielbarer Meilenstein, nachgewiesene Leistungsprobleme
- **P2** Erweiterungen und Feinschliff

## Versionen

- **Technischer Checkpoint**: Simulationstests bestanden, Darstellung/Bedienung ungeprüft. Kennung `M<n>-<x.y.z>-cp`.
- **Spielbarer Meilenstein**: zusätzlich am Referenz-PC gespielt und gemessen. Kennung `M<n>-<x.y.z>`.
