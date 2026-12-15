---
name: Engine-Wahl Godot gegen Unreal
description: Ergebnis des Engine-Vergleichs Godot 4.7 C# gegen UE 5.8 (6.12.), Empfehlung, Messversuch
---
- 6.12. 13:40 Vergleich geliefert (Thread „Engine-Wahl Godot oder Unreal prüfen“). Empfehlung: bei Godot bleiben, Unreal 5.8 als Werkzeug (Fab/Megascans-Export, MetaHuman, Zielbilder). Lord entschied 6.12. 13:26: BEI GODOT BLEIBEN, Unreal nur als Asset-Werkzeug. Kein Messversuch.
- Gründe: Cloud-Arbeitsweise (Tests, Bilder, Beta, QS laufen headless in der Cloud) geht nur mit Godot; UE braucht Lords PC + GPU. 143 FPS mit Lumen bei 1440p schwer (Lumen Lite in 5.8 ca. 2x schneller als HQ, Ziel aber 60 FPS-Klasse). Blockwelt in UE: Nanite nicht zur Laufzeit baubar, also vorgefertigte Blockformen als Instanzen. UE-Pathtracer ist Offline/Film, nicht Spielzeit.
- Code M2-0.37.0: ca. 23k Zeilen C#; Generator/Logik (Roads, WorldGen, Towns, Bunkers, Wayfinding, Save, Quests, Crafting, Horde) ca. 9k Zeilen ohne Godot-Bezug, wären in UE nur per C++-Neuschrieb oder UnrealSharp (Community-Plugin) nutzbar.
- Umstiegsschätzung: ca. 120–200 h Agentenarbeit bis Gleichstand, fast alles per Remote Control auf Lords PC.
- Vorgeschlagener Messversuch (4–6 h, PC): gleiche Testszene (Buchenwald Megascans, 600 VAT-Zombies, ~50k Blockinstanzen, 1440p) in UE 5.8 (Lumen Lite, Mass + AnimToTexture) und Godot, p99 und Ø FPS vergleichen.
