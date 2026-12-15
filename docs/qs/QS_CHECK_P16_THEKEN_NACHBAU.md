# QS_CHECK P16 – Theken-Nachbau und PBR-Texturbibliothek (Block-Bauer, 15.12.2026, Master v19 S19/S21)

**Stand: NICHT angemeldet.** Selbsttor 8/10 nicht erreicht (ehrliches Urteil 6,5–7/10). GLBs liegen nur lokal (`_neue_bloecke\welle32_theken`, 66 Blöcke, 145 MB), keine Index-Anmeldung, kein Discord.

## Was neu ist
- `tools/blockbau/pbr_tex.py`: eigene PBR-Texturen ohne Wolkenrauschen: Fliesen (Fugen, Glasurrisse, Eckabplatzer), Klinker im Läuferverband (Kantenabplatzer, Salzfahnen), Holzplanken (Maserung, Äste, Streifenabrieb), Sichtbeton (Schalung, Ankerkonen, Lunker, Rostfahnen), gebürsteter Edelstahl, Terrazzo, lackiertes Blech (Paneelfugen, Kantenabrieb, Kratzer, Rostläufer). Albedo, Normal und ORM, 768 px, 1 m kachelbar.
- `tools/blockbau/p16_theken.py`: 6 Stile × (gerade, Ecke, Ende, Klappe, zerbrochen) × 2 Zustände (heil, verwittert) = 66 Blöcke; Schraubenreihen, Typenschild, Trittleiste, stilgerechte Rahmen (Stahl, Edelstahl, Holz, Lack).
- `tools/block_reaktivieren.py`: nachgebaute Blöcke unter gleicher ID wieder in den Index (setzt zielpfad, Maße, entfernt den Rückzug).

## Urteil (Nahsicht, Bilder `bilder_theken_v2/`)
A: Form stimmt, Fugen, Fliesen, Klinker, Beton lesbar. G: 1 Mesh je Block, Maße im Raster. M: PBR-Sets, kein Wolkenrauschen. P: 650–1450 Dreiecke je Block, 2 Materialien. V: verwittert klar sichtbar (Patina, Rost, Schmutzfugen). **Fehlt für 8/10:** Türspalte mit Scharnieren, sichtbare Beschädigung als Geometrie (Dellen, abgebrochene Ecke, fehlende Tür), Gebrauchsgut (Preisschilder, Kassenschublade), Dichtungsprofile. Danach Anmeldung als Remaster-Block.
