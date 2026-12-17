# Praxistest Gebäude-Bauer-Prompt v2 kompakt (17.12., Master v19 Kap. 13d)

## Ergebnis
- **v2 ist inhaltlich gleich v1.5:** Gegenprobe wiederholt, 1.761 nicht leere Zeilen von v1.5, 0 fehlen in Kern + K1–K7. Kern 124 KB statt 242 KB. Für diesen Bau reichten Kern + K6 + Suchtreffer in K3/K5.
- **Kein Mangel aus diesem Lauf geht auf das Kürzen zurück.** Die Fehlgriffe und Lücken unten stecken genauso in v1.5.
- **Empfehlung:** v2 kann v1.5 ersetzen, mit den Nachträgen unter „Lücken“.
- **Grenze des Tests:** Vergleichsbasis ist die v1.3-Auswertung, ein v1.5-Bau existiert nicht. Ein Lauf, nicht blind (ich kannte v1.3). „v2 baut gleich gut wie v1.5“ ist damit gestützt, aber nicht per A/B-Bau belegt.

## Was gebaut wurde (Überarbeitung Bestand, §0.8 Nr. 1)
Skript `bauer_v2_musterhaus.py` auf `musterhaus_vorher.lspoi.json` (gleiche Basis wie v1.3), Ergebnis `musterhaus_v2.lspoi.json`:
Stockbett (eigener Block), zweite Tischlampe, 2 Wandleuchten und Briefkasten (eigene Blöcke), Brennholz, Mülltonne, Hackklotz, Wrack, 2 × Efeu, vernageltes Fenster, 10 Mikro-Teile, 4 Kisten dazu, `eigener_zustand=false`.

`--poi-pruefen`: **0 Fehler**, 611 Warnungen (v1.3-Prefab: ebenfalls 611; die ersten gezeigten sind `raumspiegel` und Außen-Deko außerhalb der Größe).

## Bilder (einspaltig, v1.3 und v2 mit derselben Pipeline, Worktree-Stand)
- `vergleich_aussen.jpg`: K1, K2, K4
- `vergleich_innen.jpg`: K6, K6c, K6d
- `zustaende_nacht.jpg`: Zerstoert, Ruine, Nacht K7 (nur v2)

## Noten H1–H7 (Intakt, Selbstbewertung)
| | v1.3 (1–5) | v2 (1–5) | v2 (1–10, §0.8 Nr. 5) | Beleg |
|---|---|---|---|---|
| H1 Silhouette | 3 | 3 | 5 | Bestand, unverändert |
| H2 Fassade | 3 | 3 | 5 | außen fast deckungsgleich; neu sichtbar nur eine Wandleuchte |
| H3 Umfeld | 3 | 3 | 5 | kein Fahrzeug, Zonen schwach |
| H4 Innen | 4,5 | 4,5 | 7 | Stockbett und Kisten dazu; in K6c fehlt die warme Lampe von v1.3 |
| H5 Story | 2 | n. a. | n. a. | Bestandsbau |
| H6 Licht | 3,5 | 3,5 | 5 | K7 praktisch schwarz |
| H7 Spielfluss | 2 | n. a. | n. a. | Bestandsbau |

**Keine Freigabe** (verlangt ≥ 8 je Kriterium). Praktisch Gleichstand mit v1.3.

## Mängel am v2-Bau: 8
1. Q6 Fahrzeugrest fehlt (`wrack_pkw` zeichnet nichts).
2. Q4: Efeu und Bretter in K1/K2/K4 nicht erkennbar; keine 3 Spuren je Fassade.
3. Q15: Rinnen und Fallrohre nicht auf eigene Blöcke umgestellt (Bestandsteile gelassen).
4. Q5 Eingang: keine Hausnummer/Fußmatte; zweite Wandleuchte in K1 nicht zu sehen.
5. Stockbett weiß/metallisch, bricht die gedeckte Stimmung (Q9).
6. Schlafzimmer: neue Lampe in K6c nicht im Bild, v1.3 war dort besser.
7. K7 schwarz; Wandleuchten als `dm:` geben kein Licht (Engine).
8. Zerstoert zu mild: 36 Zellen entfernt, 2 ohne Halt, Q10 verlangt ≥ 60 sichtbare Schäden (Engine).

Während des Baus behoben: Kiste stand vor dem Kamin (Prüfer meldet das nicht); Zerstoert/Ruine waren identisch mit Intakt.

## Lücken und Fehlgriffe im Prompt (v2 und v1.5 gleich)
1. **`flags.eigener_zustand`:** Der Prompt nennt die Wirkung „nicht belegt [OFFEN]“ (§2.6). Belegt ist: `true` schaltet `ApplyState` ab, alle drei Zustände sehen gleich aus. Das exportierte Musterhaus steht auf `true`. Nachtrag: „bei Prefabs immer `false`, außer eigener Zustandsbau“.
2. **Eigene Blöcke:** §0.8 Nr. 2 und K3 §3.4.1 sagen „nicht platzierbar“. Im Katalog dieses Zweigs stehen 1.154 `ls_*`-Teile als `dm:<id>` und werden gezeichnet (Stockbett, Wandleuchte). In `main` fehlen sie noch (dort würden sie still entfallen). Nachtrag mit dem Merge nötig; wer nur die K6-Liste (109 Teile) liest, findet sie nie.
3. **`wrack_pkw`:** §7.2 empfiehlt es; `fahrzeug_gelaendewagen.glb` fehlt in Worktree und `main`-Stand, es entfällt ohne Meldung.
4. **Fehlende Dateien:** `pruefe_prefab_vorab.py` (A16, als Blocker verlangt) und Anhang A/B liegen nicht im Paket.
5. **`poi/GEGEN_STERIL.md`** (Liste S) ist unter diesem Pfad hier nicht vorhanden.

Einziger v2-eigener Punkt: Die Zuordnungstabelle funktioniert, aber der Kasten „Harte Regeln“ sollte Lücke 1 und 2 nach dem Nachtrag mit enthalten, damit sie ohne Kapitel-Lesen gelten.

## Nicht gemacht
Frischer `--poi-katalog` (hätte Projektdateien geändert), Vorab-Skript (fehlt), Liste S1–S18, Master-Zitate, Lichtplan, voller Bildsatz (Grundriss, Treppen, Zaunfuß, K8), 7-Days-Tafel, Prüfer-Prompt-Durchgang, Leistungsmessung (P), QS_CHECK.md. Sichtbarkeit von Briefkasten, Brennholz, Mülltonne, Hackklotz ist nicht einzeln belegt.
