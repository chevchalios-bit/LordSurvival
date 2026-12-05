# LordSurvival Studio – Rollen und Ablauf

Stand: 05.12.2026 · gilt für aktive Arbeitssitzungen (Kapitel 13c/13d). Ein dauerhaft laufendes Team wird dadurch nicht eingerichtet.

## Rollen

| Rolle | Wer | Verantwortung | Liefert | Gibt frei |
|---|---|---|---|---|
| Auftraggeber / Executive Producer | **Lord** | Ziele, Prioritäten, Stilrichtung, letzte Abnahme | Wünsche, Entscheidungen, Messungen am Referenz-PC | Meilensteine |
| Direktor & Hauptagent (Integration) | Claude (Hauptsitzung) | plant Meilensteine, integriert Änderungen, sichert geprüfte Stände, schreibt UEBERGABE.md | Builds, Übergabe, Berichte alle 30 min | technische Checkpoints |
| Controller / Supervisor (QS) | Claude-Prüfer (eigener Durchgang) | gleicht Aufgaben mit dem Masterdokument ab, prüft Freigabekriterien, begrenzt parallele Arbeit an denselben Dateien | priorisierte Befundliste P0–P2 | Board-Status „freigegeben“ |
| Game Designer | Claude-Rolle | Regeln, Balance, Zahlen aus dem Masterdokument in Daten umsetzen | Designnotizen in docs/design/ | Regelverhalten |
| Programmierer (Entwicklungsagenten) | Claude-Rollen je Komponente | abgegrenzte Änderungen an genau einer Komponente | Code + passende Tests | – |
| Grafiker / Technical Artist | Claude-Rolle, später echte Assets | Materialien, Licht, Modelle, Stil nach 04a–04c | Material- und Modellliste, Vergleichsbilder | Darstellungstest |
| Sound Artist | Claude-Rolle, später echte Aufnahmen | Schritte, Materialklänge, Horden, Wetter, Untertitel | Klangliste, Audiodateien | Hörprobe |
| Performance-Agent | Claude-Prüfer (eigener Durchgang) | CPU, GPU, Speicher, Ladezeiten, Bildzeiten; trennt Messung von Vermutung | Leistungsbefunde, Messanleitung | Leistungsziel 10d |
| Beta-Tester | Claude-Prüfer + Lord am PC | reproduziert Fehler, spielt den integrierten Stand | Fehlerberichte mit Schritten | – |

Regeln:
- Statusmeldungen brauchen keine Bestätigung. Bei einem Blocker wird an unabhängigen Aufgaben weitergearbeitet.
- Keine Arbeit oder Testabdeckung behaupten, die nicht ausgeführt wurde. Fensterlose Tests belegen nur CPU-, Logik- und Speicheraufgaben.
- Ausführbare Dateien werden während laufender Tests nicht überschrieben.
- Sichtbare Änderungen brauchen einen Darstellungstest am echten Bildschirm. Bis dahin bleibt die grafische Abnahme offen.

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
