# Musterhaus-Test Prompt v1.3 – Vorher/Nachher (15.12.2026, PC Neophyte)

**Wichtigste Ehrlichkeit zuerst:** Eine komplette Neukonstruktion des Musterhauses nach dem Prompt (3 Stufen Blockout/Ausbau/Dressing, Plan-Abgleich, Master-Zitate, volle Liste S) war in der Zeit nicht machbar. „Nachher“ ist deshalb **das bisherige Musterhaus (per neuem `--poi-export` als ls-poi exportiert) plus die Ergänzungen, die der Prompt v1.3 mit dem heutigen ls-poi-Format tatsächlich zulässt** (Skript `tools/poi/bauer_musterhaus_v13.py`, nur Katalognamen, Prüfer OK, 0 Fehler). Maße, Raumprogramm und Grundstück sind gleich. Beide Fassungen laufen durch dieselbe Pipeline (LS_POI_DATEI, ApplyState für Zerstoert/Ruine), gleiche Kameras K1–K8.

## Ablage (nichts davon eingecheckt außer Skript/Prefab auf Branch claude/musterhaus-v13)
- Vorher (Prefab-Export, Zustände durch das Spiel): `I:\LordSurvival\qs\musterhaus_v13_vergleich\vorher_p_<Intakt|Zerstoert|Ruine>_tafel.png` und Einzelbilder `vorher_p\<Zustand>\<aussen|innen|nacht|abend>\`
- Nachher: `nachher_<Zustand>_tafel.png`, `nachher\<Zustand>\…`
- Vorher-Generator (Original-Musterhaus mit Grundstück, nur Intakt): `vorher_Intakt_tafel.png`
- Detailvergleiche: `vergleich_K2_detail.png`, `vergleich_K4_detail.png`
- Prefabs und Prüfbericht: `prefabs\` (`musterhaus_vorher.lspoi.json`, `musterhaus_v13.lspoi.json`, `pruefbericht_v13.json`)
- Kameras (Szenenkoordinaten, Hausmitte = 0): K1 (0,2.2,20.5) frontal 15 m · K2 (17.7,3.5,17.7) Ecke 25 m · K3 Vogel 60° · K4 Rückseite 45° · K5 aus der Haustür · K6 Wohnzimmer · K6b Küche · K6c Eltern · K6d Kinder · K7 Nacht 22:30 aus K2 · K8 Abend 18:30 aus K1. Skripte `render_satz.sh`, `tafel.py`.

## Was Nachher gegenüber Vorher ändert (Prompt-Regel → Umsetzung)
| Regel | Umsetzung | Sichtbar? |
|---|---|---|
| Q14 Mikro-Teile auf Auflageflächen | 15 Teile (Tassen, Bücher, Zeitung, Topf, Einmachglas, Pflanze) auf Nachttischen, Kommode, Küchenzeile, Schreibtischen, Beistelltisch, Waschbecken | ja, innen (K6, K6b, K6c) |
| Q7/S17 Lampe je Schlafzimmer | `m:tischlampe_buero` auf Nachttisch Eltern | ja (K6c leuchtet warm) |
| Q4 Alterung nach Ursache | Spritzwasserzone W/O/N, Moos Nordseite als `farbe:`-Platten | **kaum**: hinter Zaun/Bewuchs, an K4 als graue Rechtecke mit harter Kante |
| Q7 Beute | 2 Kisten (haus, schlafzimmer) | ja (K6c) |
| Zustände | `eigener_zustand=false`: Zerstoert/Ruine erzeugt das Spiel mit dem Schweben-Fix | ja |

## Bewertung H1–H7 (Prüfer-Bogen, 1–5, Freigabe ab ≥ 4) – Vorher → Nachher, Intakt
| | Vorher | Nachher | Kommentar |
|---|---|---|---|
| H1 Silhouette | 3 | 3 | Satteldach 45° mit Gaube-losem Giebel, Veranda, Schornstein; ein Versprung, nur eine Firsthöhe. Q2 (zwei Firsthöhen, Gaube) nicht erfüllt, unverändert |
| H2 Fassade | 3 | 3 | Rahmen, Läden, Fallrohr, Rinne, Veranda da. Aber Alterung nur Putzabplatzer; neue Platten lesen als Kästen, nicht als Spuren |
| H3 Umfeld | 3 | 3 | Zaun, Weg, Bewuchs, Brennholz, Nebengebäude; kein Fahrzeug(rest), Zonen schwach, Boden vor dem Zaun kahl (Vorschau) |
| H4 Innen | 4 | 4,5 | Räume erkennbar; Nachher dichter (Mikro-Teile), Schlafzimmer mit Lampe |
| H5 Story | 2 | 2 | keine Hauptgeschichte lesbar (Privathaus ohne Lore-Plan); Schläfer/Szenen nicht ergänzt |
| H6 Licht | 3 | 3,5 | Nachtbild K7 praktisch schwarz (Vorschau-Nacht), Innenlicht nur tags sichtbar |
| H7 Spielfluss | 2 | 2 | kein Teaser/Engstelle/Finale; Haus ist als Wohnhaus ohne Dramaturgie gebaut |
Ergebnis: **keine Freigabe nach H (Ø 3,0 → 3,3)**. Der Prompt bringt bei einem Bestandsbau vor allem Innenausstattung; Außen/Story/Fluss brauchen Neubau oder Formatmittel.

## Zustände (Vorher gegen Nachher)
- Zerstoert/Ruine des alten Musterhauses gibt es im Spiel **nicht**: Der Generator markiert es als eigenen Zustand (Bilder `vorher_Intakt_tafel`, `vorher_Ruine_tafel` zeigen es unverändert). Erst im Prefab-Weg (`eigener_zustand=false`) greift `ApplyState`.
- Zerstoert wirkt schwach (wenige Löcher, Q10 verlangt Ursache und ≥ 60 sichtbare Schäden); Ruine ohne Dach und Decken, Ziegelschutt, Möbel unten bleiben. Dank Schweben-Fix schwebt nichts mehr.

## Lückenliste für Prompt/Format v1.4
1. **Eigene Blöcke (Q15/Q17) lassen sich im ls-poi nicht platzieren**: Das Format kennt nur Katalogformen, `m:` (42 Möbel) und `dm:` (109 Deko-Teile). `ls_block_*`-GLB (Regenrinnen, Zäune, Fenster, Schilder, Billboards) sind nicht ansprechbar (Deko-Präfixe: m:, dm:, farbe:, busch, unkraut, erde, handlauf, efeu_wand, baum_laub, wrack_pkw, moos_dach). Folge: Q15/Q16 sind für einen Bauer **nicht erfüllbar** → Format-Wunsch `glb:<name>` bzw. `bk:` im Prefab und im Katalog (Kapitel `deko`).
2. **Decals fehlen** (Spritzwasser, Rostfahnen, Ruß, Laufspuren): `farbe:`-Platten sehen wie Kästen aus. Wunsch an TA: Decal-Deko `decal:<art>:<breite>:<höhe>` mit weichen Rändern.
3. **Prompt sollte Bestandsbau von Neubau trennen**: Bei Überarbeitung eines Exports ist „Plan-Abgleich/Blockout/Silhouette“ nicht prüfbar; v1.4 braucht einen Abschnitt „Überarbeitung statt Neubau“ mit der Liste dessen, was ohne Neubau erreichbar ist (Q14, Q7, Licht) und was nicht (Q2, Q8, Q13).
4. **Kein Exporter im Alltag**: `--poi-export` ist neu (Branch claude/musterhaus-v13). Der Prompt muss ihn nennen, damit Vorher/Nachher mit derselben Pipeline läuft.
5. **Fehlende Lore/Plan für Privathäuser**: Q8/H5 verlangt eine Hauptgeschichte „aus der Lore des Plans“; für das Musterhaus gibt es keinen Plan. v1.4: Privathäuser bekommen eine eigene Plan-Vorlage (Bewohner, Ereignis).
6. **Schläfer/Teaser (Q13)** brauchen im Format `schlaefer_gruppen` und Blickrichtung; bisher nur Position.
7. **Kameras K1–K8** brauchen feste Koordinaten je Gebäudegröße im Prompt (hier Szenenkoordinaten mit Hausmitte; OG-Augenhöhe y 6,16, EG 2,16; Kamera nie in Wandzellen, Falle: Höhe aus altem Stand 5,4 lag im Boden).
8. **Nachtvorschau**: `--zeit 22.5` zeigt keine Leuchten (Licht nur in Intakt, aber Bild fast schwarz); K7 ist so nicht bewertbar → TA-Wunsch (Mond/Innenlicht in Vorschau).
9. **Zaun/Bewuchs verdeckt Sockel**: Alterung am Sockel (Spritzwasser) bleibt unsichtbar; v1.4: Alterung auch in 1–3 m Höhe (Laufspuren unter Fensterbänken, Gesims).
10. **Zerstoert zu mild** (Q10): `ApplyState` liefert keine Ursache; Format-Wunsch `zustand_art: brand|einsturz|kampf`.

## Nebenergebnisse (außerhalb des Tests)
- Neues CLI `--poi-export <Art> <seed> <out>` (PoiCli.cs), Schweben-Fix (`PoiBlocks.EntferneOhneHalt`) in dieser Fassung enthalten.
- Der Branch `claude/project-thread-yt8v8e` war nicht vollständig (MainMenu.cs, poi_plaene, poi_editor.tscn, materials/poi fehlten); Nachsicherung in `claude/poi-editor-nachsicherung` (poi_glb 7,5 GB bleibt lokal).
