# LordSurvival

Eigenständiges Survival-Spiel nach dem Masterdokument v18 (docs/LordSurvival_Master_v18.docx; ältere Fassungen in docs/archiv/). Engine: Godot 4.7 .NET mit C#.

## Ordner (Kapitel 13a)

| Ordner | Inhalt |
|---|---|
| `game/` | Godot-Projekt (Quellcode in `game/src`, Shader in `game/shaders`) |
| `docs/` | Masterdokument, Studio-Rollen, Board, Meilensteine, Übergabe |
| `tests/results/` | Testberichte |
| `tools/` | Sicherung, Tests |
| `builds/` | ausführbare Versionen (nicht in der Quellerfassung) |
| `backups/` | Sicherungen (nicht in der Quellerfassung) |

## Erster Start

1. **Godot 4.7.2 .NET** (Datei „Godot_v4.7.2-stable_mono_win64.zip“) von https://godotengine.org/download/windows/ laden und entpacken, z. B. nach `I:\Godot`.
2. **.NET 8 SDK** (oder neuer) von https://dotnet.microsoft.com/download installieren.
3. Godot starten → „Importieren“ → `I:\LordSurvival\game\project.godot` wählen.
4. Oben rechts auf **Build** (Hammer) klicken, dann **F5** (Projekt starten).
5. Im Menü „Neue Welt erzeugen“ oder „Pflichttest: 600 Zombies“.

Leistung messen: im Spiel **F3** zeigt Bildzeiten (Ø, 1-%-Low, p99, p99,9, Max), **F4** startet einen 60-s-Messlauf. Ergebnisse liegen unter `%APPDATA%\Godot\app_userdata\LordSurvival\leistung` und `...\logs\messlaeufe.txt`. Für echte Werte das Spiel ohne Editor starten (Projekt → Exportieren, oder `Godot --path I:\LordSurvival\game`).

Tests ohne Fenster: `tools\tests.ps1` (schreibt `tests\results\testbericht_M1.md`).

## Steuerung

WASD gehen · Maus umsehen · Umschalt sprinten · Leertaste springen, an Kanten hochziehen · C ducken, im Sprint rutschen, kurz vor der Landung abrollen · Linksklick Schlag · E Kiste durchsuchen · F Lampe · 1 Konserve · 2 Wasser · 3 Verband · 4 Schiene · Esc Menü · F3 Leistungsanzeige · F4 Messlauf · F6 Horde starten (Debug) · F7 +1 Spielstunde (Debug)
