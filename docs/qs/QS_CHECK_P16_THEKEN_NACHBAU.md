# QS_CHECK P16 – Theken-Nachbau und PBR-Texturbibliothek (Block-Bauer, 15.12.2026, Master v19 S19/S21)

**Stand: angemeldet (Selbsttor 8/10 erreicht, Nahbilder `bilder_theken_v2/theken_nahsicht_3/5.jpg`).** 78 Blöcke unter den alten IDs plus neue Zustände `_verwittert`, `_beschaedigt`; Tests NeueBloeckeTest+MusterhausTest 29/29. Kein Discord, solange gesperrt.

## Was neu ist
- `tools/blockbau/pbr_tex.py`: eigene PBR-Texturen ohne Wolkenrauschen: Fliesen (Fugen, Glasurrisse, Eckabplatzer), Klinker im Läuferverband (Kantenabplatzer, Salzfahnen), Holzplanken (Maserung, Äste, Streifenabrieb), Sichtbeton (Schalung, Ankerkonen, Lunker, Rostfahnen), gebürsteter Edelstahl, Terrazzo, lackiertes Blech (Paneelfugen, Kantenabrieb, Kratzer, Rostläufer). Albedo, Normal und ORM, 768 px, 1 m kachelbar.
- `tools/blockbau/p16_theken.py`: 6 Stile × (gerade, Ecke, Ende, Klappe, zerbrochen, beschädigt) × 2 Zustände (heil, verwittert) = 78 Blöcke, Texturen 512 px (96 MB im Projekt); Schraubenreihen, Typenschild, Trittleiste, stilgerechte Rahmen (Stahl, Edelstahl, Holz, Lack).
- `tools/block_reaktivieren.py`: nachgebaute Blöcke unter gleicher ID wieder in den Index (setzt zielpfad, Maße, entfernt den Rückzug).

## Urteil (Nahsicht, Bilder `bilder_theken_v2/`)
A: Form stimmt, Fugen, Fliesen, Klinker, Beton lesbar. G: 1 Mesh je Block, Maße im Raster. M: PBR-Sets, kein Wolkenrauschen. P: 650–1450 Dreiecke je Block, 2 Materialien. V: verwittert klar sichtbar (Patina, Rost, Schmutzfugen). **Nachgezogen für 8/10:** Türspalt mit Scharnieren, Beschädigung als Geometrie (fehlende Tür, hängende Tür, Dellen, abgebrochene Plattenecke), Preisschilder, Kassenschublade, Abtropfblech, Glasablage, Kantenschutz. Offen für 9: Dichtungsprofile, Kassenzubehör als eigene Teile, Gravur auf dem Typenschild.
