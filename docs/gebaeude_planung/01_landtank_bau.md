# Bau-Blatt 01 – Landtank 24h (freie Dorftankstelle)

Plan: `docs/poi_plaene/01_landtank_24h.md` · `BuildingKind.GasStation` (`Tankstelle.cs`, 3 Formen) · wiederholbar, 5 Variationen (S19 c) · ab `ls-gen-3.1` · Bauweise **Vollblock** (S23 a).
Zitat S23 e: „Dorftankstelle (Satteldach) = LANDTANK 24H … Einordnung nach S19: freie Dorftankstellen wie Landtank 24h sind wiederholbar, Zapfhaus Rasthof B47 ist ein einmaliges Wahrzeichen.“
Stand-Hinweis: Die Tankstelle existiert bereits als Worktree `I:\LordSurvival\_tankstelle` (Branch `claude/tankstelle-lord`, v17, **uncommittet**, S23 f). Dieses Blatt plant die **5 Landtank-Variationen** über diesen Stand hinaus. Der Bauer baut auf v17 auf und darf v17 nicht verwerfen.

## 1. Lore und Marke
- **[Lore 2.7/5.4]** Landtank 24h, Ausfahrt Krähenau, L312, „freie Dorftankstelle, 24 h“; auch in anderen Dörfern. Diesel 1,64 €, Super E10 1,71 €, Propan 0,89 €, Waschanlage, Shop, Gasflaschen. **bb_26** „Freie Tankstelle der Rabenmark“, Gerüst **v_doppelt** (`geruest_v_doppelt` ✓ + Tafelteile).
- Krähenau: abgelegenes Dorf am Wald, Sperrgebiet-Gerüchte, Depot-Weg. Graffiti „NICHT NACH KRÄHENAU“ (Lore 2.9) nur in Zustand Zerstört, nur am Lore-Ort Krähenau (Seitenwand) [Plan 01].
- Weitere Dorftankstellen: generische Namen aus Lore 2.7 „Weitere aus dem Spiel“ (Tankstelle Nord, Freie Tankstelle, Tank & Rast, Straßentank, Tankstelle am Feld, Tankhof Süd, Roadhouse Tank, Kraftstoff & Shop) – diese Namen sind Lore, **nicht erfunden**; je Variante eine, Preise generisch ähnlich [Plan].
- **Abgrenzung:** Zapfhaus (bb_27, Kaltenbach-Süd + Rasthof) = Plan 09, Benzinhof (Aschendorf) = Plan 22. Landtank ≠ Zapfhaus: kein Rasthof, keine Truckerlounge.
- Preismast zeigt die drei Lore-Preise nur am Lore-Ort; Nebenexemplare mit leicht anderen Zahlen im selben Stil [Plan].

## 2. Bauweise und Maße (Vollblock)
Lot 34×26 eben, weiche Böschung (S18). Maße Plan 01: Shop 9×7, Lager/Büro 5×3, Waschhalle 5×9 (Durchfahrt, Tore 4×3), Vordach 14×8 (Rand ≥2,20 licht, Plan: 4 m), Gaskäfig 3×2, WC 2×3 im Shop. Alle Maße außen, Wand 1 Vollblock → Shop innen 7×5 (Plan sagt Innen ≈8×6: **Abweichung begründet** [S19 f]; Bauer: Shop auf 10×8 außen anheben, alternativ Plan-Innenmaß einhalten). Geschoss 4 (3+1), Shop 4 licht. Einfahrt/Tür zur Straße (S4). Vorplatz/Einfahrt Geländetextur (S7).

## 3. Räume und Lampen (Lord 15.12.)
| Raum | Inhalt (Zellen) | Lampe |
|---|---|---|
| Verkaufsraum | Kasse/Theke 1×1 je Modul (3er-Reihe), Ladenregal frei 1×2 ×3, Wandregal 2×1 ×4, Getränkekühlschrank/volle Getränkeregale 1×1–2×2 H 3 ×2, Snack-/Softdrink-Automat 1×1, Kaffeemaschine auf Theke, Zeitungsständer | 3 Deckenleuchten + Kassenlampe + beleuchtetes Plakat (gedeckt) |
| Lager/Büro | Schreibtisch 2×1, Aktenschrank 1×1 H 2, Regale, Kisten, Rundfass | 1 Deckenleuchte; eigene Außentür (S23 c) |
| WC | WC 1×1, Waschtisch 1×1, Fliese Wand/Boden; **genau 1 Tür vom Laden** (S23 c) | 1 Wandleuchte |
| Waschhalle (V1 nur) | Portal/Bürsten (Fehlliste TK-04), Ablaufrinne, Technikraum-Tür | 2 Hallenleuchten + Tor-Leuchten |
| Werkstattbox (V5) | Tor 3×3 vor Bühne in gerader Achse (S23 c), Reifenregal, Werkbank | 2 Hallenleuchten |
| Vordach | Außenleuchten unter dem Vordach (≥6, Einbau), Preismast beleuchtet gedeckt | siehe Fehlliste TK-03 |

## 4. Fünf Variationen (Plan 01 Abs. 4, ergänzt)
| Var | Baukörper | Dach | Fassade | Anbau/Eingang | Innen (anders!) | Lore-Zuordnung |
|---|---|---|---|---|---|---|
| **V1** | Shop 9×7 links, Vordach quer vor Shop, Waschhalle 5×9 rechts | Flachdach mit Attika + Blechkante | Putz + Blech | Tür mittig, Waschhalle mit 2 Toren 4×3 | Kasse links, WC links hinten, Lager hinten links | Landtank Krähenau (Lore-Ort) |
| **V2** | Shop mittig, Vordach parallel zur Straße, L-Lager hinten | Flachdach + Pultdach Lager | Ziegelsockel + Putz | Eingang seitlich neben Insel | Kasse rechts, Lager L-förmig, WC außen (Außentür) | generische Dorftankstelle (Name aus Lore 2.7) |
| **V3 Dorfform** | kleiner Shop 7×6, 1 Insel mit 2 Säulen | Satteldach, Holzvordach | Holzverschalung | Gasflaschen-Käfig an Wand, **keine** Waschanlage | Theke quer, Lager als Nische | Dorf/Wald (Krähenau-Stil) |
| **V4 Eckgrundstück** | L-förmiger Shop im Winkel, zwei Zufahrten, freies Vordach | Pultdach (ländlich) | Holz + Wellblech | Schrägtür 1×2 an der Ecke mit Vordach | Kasse im Winkel, Lager hinter | Kreuzung/Dorfmitte |
| **V5 Werkstatt-Tankstelle** | Shop 8×6 + Werkstatt/Reifenanbau 6×6, Tor 3×3 | Wellblech-Pultdach | Wellblech | Vordach auf Holzpfosten, Eingang rückseitig | Werkstattbox mit Hebebühne, Büro-Ecke | „Benzinhof“-ähnlich, aber Landtank-Marke (Plan 22 nicht verwechseln) |
Je Variante: Zapfinseln 1–3, andere Preismast-Form, andere Kassenposition. S15: nie identisch benachbart; Abstand im Generator.

## 5. Außen (Vollblock, nicht steril)
2 Zapfinseln mit je 2 Zapfsäulen (`ls_block_tankstelle_zapfsaeule_1x2` ✓), Preismast/-stele (Fehlliste TK-01), Hausnummer, Luftdruck/Wasser (nur freigegebene Modelle), Propan-Tank/Gasflaschen (Käfig TK-05), Müllcontainer ✓, Briefkasten, Klima 1–2, Solar auf Flachdach (jedes 4. Haus), Gas-/Stromkasten, Sat-Schüssel, Rinnen/Fallrohre. Asphalt/Beton nur Geländetextur/Decal, kein 3D-Plattenrand. Fahrzeug-Wracks am Vorplatz nur mit Modell. Keine Anbauten vor Fenstern/Türen (S14).

## 6. Zustände
- **Intakt:** Preismast lesbar, Zapfpistolen eingehängt, Koffer/Taschen am Eingang, 1 umgekippter Stuhl, Regale halb leer, Kasse offen.
- **Zerstört:** Vordach teilweise eingebrochen (1 Feld), 70 % Scheiben kaputt, 2–4 Wandlöcher, Zapfsäulen umgestürzt, Graffiti am Lore-Ort.
- **Völlig zerstört:** Sockel/Fundament 0–3 Zellen, Stahlstützen stumpf, Vordach am Boden, Schutt, Käfiggitter verbogen.

## 7. Blöcke/Assets
Siehe `FEHLLISTE_01_landtank.md`. Vorhanden (S23 g): Rolltor 3×3, Werkstatt-Schiebetor 3×3, Sektional-/Schwingtor 3×2, Stahltür 1×2, Sicherheits-Rollladen 2×2, Hof-Metallzaun 2 m + Hoftor 3×2, Zapfsäule 1×2, Hebebühne 3×2, Laden-Schaufenster 2×2, Kühlregal 2×2, Doppeltür Laden 2×2, Markise 3×1, Müllcontainer, Ablaufrinne, Klima-Außengerät, Solar, Leitplanke/Straßenlaterne, Gerüst v_doppelt + bb_26, WC-Fliesen. **Noch nicht verbaut** (S23 g/i): die neuen Tür-/Tor-/Fenster-/Zaunblöcke → Einbau durch Gebäude-Bauer, Typen in `PoiBlocks.cs` (Code-Auftrag, nicht Block-Bauer).

## 8. Offen
1. [Offen, Lord] S23 i: Kasten-Teile (Preisstele, Poller, Vordachblende, Zapfsäule, Kasse, Schild, „Regal umgekippt“) durch echte 3D-Modelle ersetzen und `PoiTankstelleTest` anpassen? Planer-Empfehlung: **ja** (Anti-Low-Poly S23 b).
2. [Offen] Lizenzbestätigung Welle-1-Blöcke (`docs/LIZENZEN.md`).
3. Branch `claude/tankstelle-lord` (v17) ist nur lokal – vor Variantenbau sichern (Thread cmsg_…CDDqt9y… „Sichern“, Lord 15.12.).

## 9. Eigene Blöcke (Pflicht-Einsatz, Lord 15.12.)
| Eigener Block | Wo | Richtwert |
|---|---|---|
| Dachrinnen + Fallrohre | Shop-Traufe, Lager-Pultdach, Waschhalle; Vordach-Rinne am Ende der Module | alle Traufen, ≥2 Fallrohre je Baukörper |
| Ablaufrinne `ablaufrinne_*` | unter dem Vordach, Waschhallen-Ein-/Ausfahrt | 8–14 m |
| Tankstellen-Zapfsäule 1×2 | Insel | 2–6 |
| Animierte Tore: Rolltor 3×3, Sektional-/Schwingtor 3×2, Schiebetor Werkstatt 3×3, Stahltür 1×2, Laden-Doppeltür 2×2, automatische Schiebetür 2×2 (Variante mit Kiosk) | Eingang, Waschhalle, Werkstattbox, Lager | je Variante 3–4 |
| Markise 3×1 / Laden-Schaufenster 2×2 / Sicherheits-Rollladen | Shopfront | 1–2 / 2–4 / 1–2 |
| Vordach Stahl/Wellblech (neu, TK-02) + Einbauleuchte | Zapfinseln, Eingang | je Variante ≥1 |
| Müllcontainer, Klima, Solar, Lüftung | Außen/Dach | 1 / 1–2 / jedes 4. / 1 |
| Zaun: Maschendraht + Zauntor, Hof-Metallzaun, Holzzaun (V3) | Gasflaschenkäfig-Umfeld, Grundstücksrand | mit Lücken |
| Leitplanke/Straßenlaterne Peitsche, Parkschein-/Bus-Möbel nicht (kein Lore-Bezug) | Straßenrand | 1–2 Laternen |
| Gerüst v_doppelt + Tafelteile bb_26 | an der Straße (L312) | 1 |
| Kanaldeckel, Gitterrost | Vorplatz | je 1–2 |

## 10. Schilder und Billboards (Lord 15.12.)
| Schild | Ort | Motiv/Text | Block |
|---|---|---|---|
| Billboard bb_26 „Freie Tankstelle der Rabenmark“ auf Gerüst v_doppelt | an L312/Straße vor dem Lot, sichtbar aus Fahrtrichtung | Motiv bb_26 [Lore]; generische Exemplare: Tafel „Freie Tankstelle · 24 h“ mit eigenem Namen aus Lore 2.7 [Plan] | `geruest_v_doppelt` + Tafelteile ✓ |
| Preismast/-stele | Einfahrt | 3 Lore-Preise (Lore-Ort) | TK-01 |
| Tankstellen-Dachschild/Frontschild | Vordach-Blende, Shop-Fassade | Name, „24 h“ | TK-16 (fehlt) |
| Shop-Fensterschilder („FRESH EVERY DAY“, Angebote) | Schaufenster innen | Plakat-Decals | TK-13 |
| Hinweisschilder (Rauchen verboten, Motor aus, Hausnummer) | Insel, Außenwand | generisch | TK-17 (fehlt) |
| Zufahrts-/Wegweiserschild | Einfahrt | „Ausfahrt/Einfahrt“ | TK-17 |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
