
# Bau-Blatt 49b – Haustypen-Tafel Privatgebäude (Erweiterung Plan 49)

Gilt für Wohnhäuser (alle **Vollblock**, Lord 15.12. 09:30). Ziel (FEHLLISTE_MASTER §5): ≥24 Grundrisstypen. Generator wählt Typ, Dach, Fassade, Palette per Seed; **gleiche Typen nicht nah beieinander (S15)**, Mindestabstand-Test je Typ (Vorschlag: gleicher Typ ≥ 60 m, gleicher Typ + gleiche Palette ≥ 150 m). Geschoss 4 (3+1), Lampe je Raum, Hausnummer, Zustände heil/zerstört/völlig zerstört + Block-Zustände (§7). Zeitliche Einordnung nur nach Lore (nichts erfinden) → Epochen sind [Plan]. Möbel: Fab, lokal, Möbelraster.

## 1. Grundrisstypen (Plan 49 hat V1–V5, Typ 1–5 bleiben; 6–26 neu)
| Nr | Typ | Maß (Grund) | Geschosse/Dach | Merkmal |
|---|---|---|---|---|
| 1–5 | bestehende V1–V5 aus Plan 49 | – | – | unverändert |
| 6 | Bungalow L-Form | 14×9 | 1 + Walmdach | Terrasse im Winkel, Garage angebaut |
| 7 | Stadtvilla | 11×11 | 2 + Walmdach | Erker, Freitreppe |
| 8 | Doppelhaushälfte | 7×11 | 2 + Satteldach | Spiegelpartner, Trennwand |
| 9 | Reihenmittelhaus | 5×12 | 2 + Satteldach | Trennwand beidseitig (WH-11) |
| 10 | Reihenendhaus | 6×12 | 2 + Satteldach | Seiteneingang |
| 11 | Siedlungshaus 50er | 8×10 | 1,5 + steiles Satteldach | Kniestock, Dachgaube |
| 12 | Fertighaus 90er | 10×9 | 2 + Satteldach flach | Klinkerriemchen (WH-10) |
| 13 | Fachwerkhaus | 9×8 | 2 + Satteldach | Fachwerk, Überhang OG |
| 14 | Landhaus mit Anbau | 10×8 + 5×5 | 2 + Satteldach + Pult | Pultdach an Satteldach |
| 15 | Winkelhaus | 12×8 + 8×6 | 2 + Satteldach L | Hof im Winkel |
| 16 | Hanghaus | 10×9 | 1 + Keller sichtbar | Sockelgeschoss, Hangterrasse |
| 17 | Mehrfamilienhaus klein | 12×10 | 3 + Walm/Flach | Treppenhaus, 3 Wohnungen |
| 18 | Mehrfamilienhaus Block | 24×11 | 4 + Flachdach | 2 Treppenhäuser, Balkone (WH-07) |
| 19 | Zeilenbau Plattenstil | 36×12 | 4–5 + Flachdach | Wohnpark (Plan 47), Balkon-Raster |
| 20 | Gründerzeithaus | 12×14 | 3–4 + Mansard | Stuck, hohe Fenster 1×3 |
| 21 | Villa | 14×12 | 2 + Mansard/Turmerker | Wintergarten, Freitreppe |
| 22 | Winzer-/Bauernwohnhaus | 11×9 | 2 + Satteldach | Torbogen, Hofzufahrt (Farmhouse) |
| 23 | Kleinhaus/Siedlerhäuschen | 6×8 | 1,5 + Satteldach | Schuppenanbau |
| 24 | Haus mit Ladenzeile EG | 10×12 | 3 + Satteldach | Wohnen über Laden (Ortskern) |
| 25 | Doppelhaus Hang | 9×10 pro Hälfte | 2 + Pultdach | Treppenweg |
| 26 | Holzhaus (Block, Blockhaus-Stil) | 9×8 | 2 + Satteldach | Rundstamm, Veranda (HT-01) |

## 2. Variationsachsen (je Haus per Seed)
- **Dach (≥10):** Satteldach, Walmdach, Krüppelwalm, Mansarde, Pultdach, Flachdach (Attika), Zeltdach, Tonne Blech, Schleppdach-Anbau, Versetztes Pultdach. **Deckung:** Ziegel rot/braun/anthrazit, Beton, Schiefer, Blech, Bitumen, Reet [Plan: Reet nicht belegt, nur sparsam].
- **Fassade (≥14):** Putz weiß/gelb/grau/ocker, Klinker rot/dunkel, Riemchen, Holz horizontal/vertikal, Schindel, Fachwerk, Eternit/Schiefer-Verkleidung, Naturstein-Sockel, Waschbeton, Sichtbeton, Blech-Verkleidung.
- **Haustür (≥6):** Holz klassisch, Holz Glas, Metall, Kunststoff weiß, Rundbogen, Doppeltür; **Fenster (≥6):** Sprossen, Kunststoff, Holz, Rundbogen, bodentief, Dachfenster; **Läden:** Klappladen, Rollladen, ohne.
- **Anbauten (≥12):** Veranda, Balkon, Terrasse, Vordach, Windfang, Carport, Garage, Wintergarten, Erker, Gaube, Kamin außen, Außentreppe.
- **Garten (≥20 Teile):** Hecke, Zaun (Holz/Metall/Maschendraht/Mauer), Hochbeet, Gewächshaus, Komposter, Schaukel, Sandkasten, Trampolin, Pool klein, Schuppen, Brunnen, Obstbaum, Wäscheleine, Mülltonnen, Briefkasten, Hundehütte, Grillplatz, Gartentisch, Holzstapel, Regentonne.
- **Palette:** je Fassade 6 Farben, Dach 4, Tür 5 (Material/TA, keine neue Geometrie).
- **Zustände je Haus:** heil, verwittert, beschädigt, zerstört, völlig zerstört; verlassen: Möbel umgekippt, Koffer, Fluchtspuren (GEGEN_STERIL).

## 3. Raumprogramm-Bausteine (je Typ kombiniert)
Wohnzimmer, Küche, Esszimmer, Flur, Bad, Gäste-WC, Elternschlafzimmer, Kinderzimmer, Arbeitszimmer, Keller (Heizung, Vorrat, Werkstatt), Dachboden (Kisten, Wäschetrockner), Garage (Werkbank, Regale), Hauswirtschaftsraum. Mindestgrößen nach Master (Schlafzimmer ≥3×3). **Lampe je Raum**, Stile 3 (einfach, bürgerlich, gehoben) × 8 Raumarten → Fab-Möbel + Lampen-Familie.

## 4. Fehlliste (Zusatz zu WH/SC/SH/ST/HT/RUI aus Plan 49; Block-Bauer, großzügig)
| Nr | Block | Prio |
|---|---|---|
| HT-A01 | `ls_block_haus_wand_vollblock_<fassade>_*` für 14 Fassaden (Wand, Außenecke, Innenecke, Fenster, Tür, Sockel, Giebel), je Zustand heil/verwittert/beschädigt/zerstört | **A** |
| HT-A02 | Dach-Familien `ls_block_dach_<form>_<deckung>_*` (First, Traufe, Ortgang, Kehle, Grat, Gaube) für 10 Formen, Deckungen per Material | **A** |
| HT-A03 | Fenster-/Tür-Stile (je ≥6, animierte Türen, Fensterläden Clips) in 3 Zuständen | **A** |
| HT-A04 | Anbauten ≥12 (Familie aus FEHLLISTE_MASTER §6.2), Wintergarten Glas, Außentreppe, Freitreppe | A |
| HT-A05 | Gründerzeit-Details: Stuckgesims, Fensterbekrönung, Mansardfenster, Erkerdach, Zierfries | B |
| HT-A06 | Plattenbau-Set: Balkon-Raster, Treppenhausfenster, Plattenfuge-Fassade, Flachdach-Attika, Aufzugs-/Lüftungsaufbau | B |
| HT-A07 | Mehrfamilienhaus: Treppenhaus-Set (Treppe, Podest, Geländer, Briefkastenanlage 3×1, Klingeltafel 1×1, Hausflurlampe) | A |
| HT-A08 | Reihen-/Doppelhaus: Trennwand (WH-11), Zaunverbinder, Spiegel-Giebel | A |
| HT-A09 | Gartenfamilie ≥20 (WH-08/WH-09 erweitert) je 2 Zustände | B |
| HT-A10 | Keller-Set: Kellertreppe, Heizungsanlage, Öltank, Vorratsregal, Waschmaschine/Trockner (Fab), Lichtschacht 1×1 | B |
| HT-A11 | Lampenfamilie Wohnraum: Decke, Pendel, Wand, Tisch, Steh, Spiegel (je 3 Stile, klare Schirme, Birne sichtbar, später Strom; Lord 10:04) | **A** |
| HT-A12 | Innen-Oberflächen: Tapeten ×6, Raufaser, Vertäfelung, Fliesen ×4, Dielen, Parkett, Laminat, Teppich, PVC, Estrich als Materialien (TA) + Sockelleisten-Block | A |
| HT-A13 | Ruinen-Familie je Typ: eingestürzter First, Dachloch, verfallener Kamin, schiefe Veranda, Wandloch, Brandschaden | A |
| HT-A14 | Weg-/Hof-Elemente: Plattenweg, Kiesweg, Pflasterstreifen, Hoftor, Zaunpfosten, Gartentür | B |
