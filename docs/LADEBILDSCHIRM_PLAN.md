# Plan Ladebildschirme (Stand 18.12.2026, nur Plan, noch kein Code)

Ziel: AAA, sauber und ordentlich, keine KI-Optik. Nur Deutsch. Nur eigene Renderbilder. Prozentanzeige im Ladebalken (Lord 18.12.).

## Phasen
| # | Schritt | Ergebnis | Aufwand |
|---|---------|----------|---------|
| 1 | Datendatei `game/data/ladebildschirm.json` und Leser | 40+ Tipps (Kategorien: Überleben, Crafting, Zombies, Steuerung, Strom, Bau), 15+ Lore, Motivliste | 0,5 Tag |
| 2 | UI `game/src/UI/Loading/` (Ladebildschirm, Balken mit Prozent, Tipp-/Lore-Kästen) | Prototyp mit Platzhalterhintergrund, Raster 1920x1080, eine Schrift, eine Akzentfarbe | 1 Tag |
| 3 | Schnittstelle `ILadeHost` (Fortschritt 0..1, Schritttext) | Verdrahtung macht der Spiel-Thread in Main.cs | 0,25 Tag |
| 4 | Test + Vorschau-Messung | Datei-Test (Anzahl, Kategorien, keine leeren Texte, Länge passt ins Kästchen), Bildrate Release, 0 B je Bild | 0,5 Tag |
| 5 | QS_CHECK.md (A, G, M, P, V, Master-Abgleich), Entwurf an Ober-QS | Freigabe | 0,25 Tag |
| 6 | Motive: 10-12 Spielrenderbilder in Endgrafik, ggf. PC-Lauf | Bilder erst nach Prototyp-Freigabe, Note >= 9 | 2-3 Tage, PC nötig |

Phasen 1-5 laufen komplett in der Cloud. Phase 6 braucht Lords PC (Endgrafik) und läuft im PC-Fenster.

## Gestaltungsregeln
- Raster 8 px, feste Ränder (96 px), Abstände nur Vielfache von 8.
- Eine Schrift (die des Menüs), drei Größen, eine Akzentfarbe türkis, Schiefergrau als Fläche.
- Keine Verläufe-Spielereien, kein Leuchten, keine Zierrahmen; Hintergrund abgedunkelt mit weicher Vignette.
- Balken: feste Höhe, Prozentzahl im Balken, Ziffern gleicher Breite; Fortschritt springt nie zurück, Anzeige glättet weich.
- Tipp wechselt alle 8 s mit kurzer Überblendung oder per Taste; Lore-Zitat pro Ladevorgang neu; kein Wiederholen in Folge.
- Text: gleicher Ton, Zeile für Zeile geprüft (Rechtschreibung, Umbruch, max. Zeilenzahl), kein Abschneiden.

## Inhalte (Quellen)
- Lore nur aus Master S19 / `_billboards\LORE_FIRMEN_MARKEN.md`; neu erfundene Details vor Einbau von Lord absegnen lassen.
- Tipps nur zu Funktionen, die im Spiel stehen (Abgleich mit Roadmap), sonst irreführend.
- Spätere Erweiterung: Tipps nach Ladeanlass filtern (Welt neu, Spielstand laden, Hordennacht).

## Risiken
- Ladevorgang läuft heute evtl. blockierend im Hauptfaden: dann bewegt sich der Balken nicht. Prüfen, ob Fortschritt zwischen Schritten gemeldet werden kann (Spiel-Thread).
- Motive in Endgrafik brauchen den PC; bis dahin nur Platzhalter.
- Mehrkern-Regel: Daten als Felder, kein gemeinsamer Zustand.

## Abnahme
Ober-QS prüft Entwurf zuerst. Lord sieht Bilder nur nach Endfreigabe (Datensparmodus).
