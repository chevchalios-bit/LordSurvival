# Nachtrag Master v20 (Stand 17.12.2026, 21:40 Berlin)

v20 = v19 + alle Lord-Vorgaben und Beschlüsse vom 10.12. bis 17.12.2026 aus Projekt-Memory, Repo und Thread-Berichten. **Entwurf für Ober-QS und Lord.** Bis Lord v20 bestätigt, gilt v19 weiter (Datei bleibt unverändert). Bei Widerspruch gilt der jüngere Nachtrag; über allem steht Lords aktuelle Aussage.

**Kennzeichnung je Eintrag:**
- **[beschlossen]** = Lord hat es gesagt oder ausdrücklich bestätigt (Datum und Uhrzeit Berlin).
- **[umgesetzt]** = beschlossen und im Repo-Stand (main oder genannter Branch).
- **[Plan]** = Lord ließ es nur rechnen oder planen, gebaut wird erst auf sein Wort.
- **[vorgemerkt]** = Lord wollte es festhalten, ohne Start.
- **[offen]** = Frage oder Widerspruch, den Lord entscheiden muss.

Quelle je Eintrag steht in Klammern (Memory-Datei oder Repo-Pfad). Nichts in diesem Nachtrag ist erfunden; Zahlen mit „Schätzung“ sind ungemessen.

**Wichtiger Hinweis zur Fassung (Abgleich 17.12. 22:00):** Die Master-Datei v19 im Repo (und auf Lords PC, byte-gleich) endet bei S18. Die Nachträge S19 und höher sind in **drei parallelen Reihen** auf verschiedenen Branches entstanden, die dieselben Nummern S19–S23 unterschiedlich belegen: Reihe A (11.12., Branch `master-s19-mod-slots`/`rr7usl`: Scavenger-UI, Real Limbs, Nanite-light, Blut), Reihe B (12.–13.12., Branch `bloecke-katalog-anmeldung`/`musterhaus-v13`/`hash-plattform`: Lore, Animation/Waffen, Prefab-Format, Endgrafik, Tankstelle) und Reihe C (15.–16.12., Branch `project-thread-eb1oja`: Werkzeuge, Lampen, Strom, Geschütztürme, Leitziel, Platzieren, Waffen-Baukasten, P24/Fahrzeugphysik). Keine Reihe ist auf main. v20 übernimmt alle drei **unverändert im Anhang** (Reihe A/B/C, Nummern mit Suffix, z. B. S19A, S19B) und nummeriert die neuen Nachträge dieser Fassung ab **S28** (Reihe C reicht bis S27). Die endgültige Nummernvergabe macht die Ober-QS.

---

## S28 Strom, Stromtüren, Fallen und Geschütztürme [beschlossen, Schritt 1 umgesetzt]

Lord 15.12. 10:04–10:07, Regel 13:47. Kapitel 11 „Netz“, 10g, 08, 01b, 09b. Der vollständige Text steht im Entwurf `docs/nachtraege/MASTER_v19_NACHTRAG_STROM_15-12.md` und gilt unverändert als S28.
- Stand: Code `game/src/Power/`, Test `StromTest` grün, Einbau eb1ff886 (Quelle: strom-fallen-geschuetze.md).
- **[beschlossen]** Fallen und Türme werden von Zombies wie jeder andere Block angegriffen, keine Sonderbehandlung (Lord 15.12. 12:47/13:47).
- **[vorgemerkt]** Rest (Einbau in Blöcke, UL-Fenster, Items, Kabelwerkzeug, POI-Netze) ruht bis März (Lord 15.12. 19:52); POI-Netze nur nach Lords Ja.
- **[offen]** Annahmen im Entwurf (Ladeleistung, Kapazität in Wattminuten, 25 W Turm) sind nicht gegen den UL-Code geprüft.

## S29 Block-Regeln: Fenster, Türen, Lagen, Wandstärke, Container [beschlossen]

Kapitel 04d, 04f, 01e. Gilt für Block-Bauer, Planer, Gebäude-Bauer, Prüfer, Ober-QS (Quellen: regeln-lord-bau-details.md, gebaeude-regeln-16-12.md, docs/wissen/gebaeude-regeln-16-12.md).
1. Fenster, Türen, Tore, Zugbrücken, Luken sind **eigene Blöcke**, nie Wandblöcke mit Öffnung (Lord 15.12. 21:06). Öffnungen immer in ganzen Rasterzellen, auch Türen (16.12. 08:23).
2. **Einbaulage** je Fenster, Schaufenster, Tür, Tor, Luke, Zaun, Geländer: `_mitte`, `_vorn`, `_hinten` (bündig) (16.12. 07:04).
3. Blockmaterialien Holz, Ziegel, Blech, Beton, Stahlbeton (Putz und Fliese nur als Seitentextur wie in 7 Days); je Material Halb-, Viertel- und Bruchblöcke für unordentliche Löcher; **jede Blockseite ein eigener Material-Slot**, UVs nahtlos am Raster; jedes Gebäude mit Verfallsstufen leicht, mittel, stark und halb zerfallen (15.12. 21:07–21:21).
4. **Wandstärke:** Holz- und Blech-Hauswände nur als dünne Wandsets (4 cm), Ziegel, Beton, Stahlbeton als Vollblock. Stahlbeton ist härter als Beton (Sprengen 1,5×, auch Abbauen und Zombies) (16.12. 06:45, „Ja“).
5. **Container:** alle Behälter (Schränke, Kisten, Kommoden, Theken usw.) lagern und liefern Beute (16.12. 12:36).
6. **Geräte** (Herd, Toaster, Mikrowelle, Kühlschrank u. ä.) werden später Station + Container + Strom (Essen und Getränke). Index-Felder `container`, `station`, `strom` werden jetzt vorgemerkt; Gerätewörter ohne diese Felder sind bei neuen IDs ein Fehler (16.12. 18:47). Spiel- und Stromlogik **[vorgemerkt]**.
7. **[offen]** Der Verweis „S21 a“ für Vollblock in älteren Prompts ist falsch, richtig ist S23 (laut gebaeude-regeln-16-12.md; gemeint ist S23B). Mega-Prompt v1.4 kennt die Regeln 1–5 nicht; v1.5 liegt in der Projektablage.

## S30 Qualität und Varianten für alle Blöcke [beschlossen]

Quelle: regeln-lord-bau-details.md (Lord 15.12.).
- Mindestmaß **9–10 von 10 für alles** (13:09, ersetzt 8–9). Threads bewerten sich im Mittel 1,5 Punkte zu hoch, deshalb streng benoten und ein Echtfoto danebenlegen (14:12).
- **Varianten-Pflicht** je Blockfamilie: 4–5 Geometrie-Varianten (Türen, Schubladen, Formen, Längen, Ecken, Enden) und mindestens 3 Zustände (11:48/11:49). Nicht geizen (10:25).
- Zuerst echte **Fotoreferenzen**, Material je Fläche danach, Tafel mit Referenz neben Block (11:26). Keine Grundkörper-Props mit fleckiger Rauschtextur (10:38).
- **Immer Vollblock**, alle Gebäude einschließlich Kirche und Krankenhaus; Werkstätten und Gewerbe wie die Tankstelle (10:30, 07:20).
- Lampen: durchsichtiger, leicht verschmutzter Schirm, Birne sichtbar, leuchtend, später mit Strom; jeder Wohnraum eine Lampe (10:04, 07:20).
- Eigene Blöcke (Rinnen, GLB, Billboards, Schilder) aktiv nutzen, **7 Days ist Maßstab, keine Grenze**; eigene Blöcke vor Fab (07:26, 08:41).
- Reihenfolge: **erst alle Blöcke, Decals und das `glb:<name>`-Format fertig, dann Hausbau** (10:22). Gebäudepläne: viele Grundstücksgrößen und -formen ohne Limit, mehrstöckig und mit Kellerebenen, Asphalt und Schotter wo sinnvoll (12:43).

## S31 Alte Blöcke behalten, Remaster, Stil, Prüfstelle [beschlossen]

Kapitel 04d, 04a. Quellen: MEMORY.md, pruefstelle-remaster.md, audit-alte-bloecke-16-12.md, blockbau-beschleunigen.md.
- **Alte Blöcke behalten** (Lord 16.12. 17:36): Sie gefielen ihm sehr (z. B. Stahl- und Bunkertüren). Die meisten bleiben im Look und werden nur auf AAA 10 aufgewertet (gleiche ID, gleiche Maße), **nicht durch neues Design ersetzt**. Alte IDs werden erst zurückgezogen, wenn Lord pro Familie nach Vergleichstafel alt/neu entscheidet.
- **Stil** (16.12. 18:35): Alte Blöcke haben mehr Charakter, das gilt auch für neue: Gebrauchsspuren, Details, nicht fabrikneu. Militär und Bunker in dunklem Oliv. 20:08: Charakter **und** Realismus zusammen; charakterlos-sauber oder charaktervoll-grob wird gesperrt.
- **Remaster-Regeln:** Merkmalliste des Originals, Texturquelle zuerst (CC0 weiterverwenden, Fab-Texturen per Histogramm an den nächsten CC0-Scan angleichen, Feld `textur_quelle`), dann Details. Lords Fehlerbilder: falsches Grün, fleckiger Ziegel, kachelnder Sockel, Low-Poly-Dachrinne, offene Gehrung (16.12. 20:04).
- **Remaster-Prüfstelle** (16.12. 19:04 und 20:04 „Ja“): Unabhängiger Thread prüft jede Remaster-Tafel gegen das Original, auch für neue Blöcke. Lord sieht nur **FREI ab ehrlicher Note 8,5**. Stand 17.12.: Bunkerluke, Rolltor und Rolltorkasten, Stahltür Lager, Sicherheitstür, Bunker-Doppeltür, Bunkertor 3×2 und 3×3, Panzerschott, Werkbank rostig, Kellertür, Haustür, Innentür, Balkontür und Garagentore sind FREI; Reifenmontier- und Wuchtmaschine, Hängeleuchte, Attika und Eckpfeiler noch nicht.
- **Block-Limit aufgehoben** (16.12. 18:29): Das 2-GB-Budget und die Teilbudgets für Block-Modelle gelten nicht mehr, Qualität geht vor Platz.
- **Tempo-Hebel** (16.12. 18:49 „mach alle 5“): Regeln einfrieren (Wünsche gebündelt), Prio-A-Familien zuerst, Muster auf 9, dann Varianten per Sonnet/Haiku, Cloud-Spieltest, PC höchstens 1× täglich. Skills `ls-blockfamilie-bauen`, `ls-block-remaster` gespeichert (16.12. 20:13), außerdem `ls-vorschautafel`, `ls-abnahme-vergleich`, `ls-gebaeude-bauabnahme`, `ls-fertig-pruefen`, `ls-fehler-suchen`.
- **Jobliste Prio A** (Block-Bauer 1, 17.12.): 1067 Modelle, davon 881 offen, werden voll ausgerollt, je Familie erst nach Spielbild ≥ 8,5 (Quelle: bb1-lauf-1812.md). **[offen]** Was das für den Termin der Tankstelle heißt, steht in der Roadmap (R32a).

## S32 Animierte Blöcke und dynamischer Wandbruch [beschlossen, Wandbruch Branch]

Kapitel 04d, 10f. Quellen: regeln-lord-bau-details.md, offen-zerstoerung-loecher.md.
- 107 animierte Blöcke existieren, der Spielcode spielte keine Clips ab. Regel (Lord 15.12. 20:23): **Ein animierter Block ist erst fertig, wenn er sich im Spiel bewegt.** Die Ober-QS prüft die Funktion IM SPIEL (sonst P1), auch rückwirkend. Fehler bei Blöcken und Gebäuden werden sofort behoben; Lücken in anderen Bereichen nur in der Rollendatei notieren, ruhende Threads nicht wecken (20:26). Spikes, Minen und Draht bleiben statisch.
- **Dynamische Löcher** (Lord 15.12. 21:54–22:13): Löcher in allen Größen und allen Materialien, nahtlos; Sprengen per Rakete, Dynamit oder Zombies; Kollision nach Lochform (durchschießen); Schutt passend zum Einschlag, bei Schlag von innen ohne Durchbruch nur innen; härteres Material braucht mehr Kraft. Widerstand nach Material: Holz 0,42, Blech 0,83, Ziegel 1, Beton 4,17, Stahlbeton 6,25. Dynamit 40 und Rakete 70 sind Schätzungen.
- **[umgesetzt auf Branch]** `claude/project-thread-bsgyaw` (WandBruch.cs, Tests); Eigennote 7; offen: Anschluss Waffen und KI, PC-Messung (Speicher ca. 0,6 MB je Lochblock), Beton-Krater im Schatten (TA).
- **Feuer** **[Plan]** (Lord 15.12. 21:52): Plan liegt in `docs/FEUER_PLAN.md` (Branch `claude/project-thread-eqla60`), nichts eingebaut. Kernzahlen: Zellenlogik 4 Hz, max. 4096 aktive Zellen, Budget Vorschlag 0,6 ms GPU und 0,3 ms CPU. Bau erst nach Blockbau.

## S33 Spielgefühl-Ziel und Vergleichsliste [beschlossen / Plan]

Kapitel 02, 05–09, 11, 12a. Quellen: regeln-lord-bau-details.md, vergleichsliste-7dtd-ul.md, `spielgefuehl/VERGLEICHSLISTE_7DTD_UL.md`.
- **Ziel Finale** (Lord 15.12. 22:04): Spielgefühl, UI, Crafting und Abläufe ziemlich genau 1:1 wie 7 Days + Undead Legacy + Lords Änderungen, Optik realistischer. „Ich will spielen und denken, es ist 7 Days + Undead Legacy.“
- **Rangfolge:** Lord > Undead Legacy (Rezepte, Beute, EXP, Skills, UI) > 7 Days > Rest. Master strikt, Abweichung nur auf Lords Wunsch.
- **Vergleichsliste** (Lord 15.12. 22:07 „Ja“, erstellt 17.12., nur aus Code und Daten, nichts gespielt): Ampel gelb bei Bewegung, Überleben, Inventar/Crafting, Nahkampf, Zombies, UI; grün bei Tag/Nacht; Hordennacht grün/gelb (PC-Messung fehlt). Roadmap-Vorschläge V1–V15 stehen in der Datei; die Roadmap führt sie in R38.
- **[vorgemerkt]** Lords Mod-Zahlen als Zielwerte: Parkour (Momentum bis +12 %, Slide, Landerolle, Wall-Jump max. 2, Auto-Vault), Verstohlenheit (Licht ×0,02, Lärm ×0,1, höchstens 5 min, 1 h Sperre), Blut/Nässe (Spritzer, Trocknen ca. 4 min, Regen wäscht ab). Nichts 1:1 übernehmen, rote Lizenzen markieren.
- **[offen]** Bewegung, Überleben und UI sind erst „grün“, wenn am PC gespielt wurde (Spielnachweis steht überall aus).
- Zusätzlich **[beschlossen]:** Lord 17.12. 07:12–07:22: alles außer PC-Testen darf ohne ihn vorangehen; Zombie-Arten (R28) vorgezogen.

## S34 Zombie-Arten und Zombie-Werte [beschlossen, umgesetzt in Beta 0.43]

Kapitel 10. Quellen: zombie-arten-17-12.md, MEMORY.md; Commits d450c11, d9abd52, 080cb79, 5e7871b, 090e3b5, 1a719cf.
- 35 Arten aus den echten Spieldateien (`D:\Steam\...\7 Days To Die`, Data\Config und Mods\UndeadLegacy\Config, nur lesend freigegeben) per Generator `tools/zombie_arten_aus_vorbild.py` nach `game/data/zombie_arten.json`: 28 aktiv, 7 ohne Spawn (offen), 5 Varianten (Feral, Radiated, Charged, Infernal u. a.), Rüstung und Regeneration. Index 0 ist Boe.
- **Kein Spinnenzombie** (Lord 17.12. 07:12). **Rancher und Schneezombie ohne Wurf- und Spuckattacke** (07:23). Läufer gibt es im Vorbild nicht, nichts erfunden.
- **Regler `zombie_dichte` entfällt ganz** (Lord 17.12. 07:32): aus Einstellungen, Neue-Welt-Menü, HUD, WorldConfig und Vorlage Entspannt entfernt. Die Option „Hordenzombies je Spieler“ (Master 10g) bleibt davon unberührt.
- **Echte Lebenswerte, Faktor 1,0** (`massstab_leben`, nicht 0,5; Lord 17.12. 09:19). Ein Boe hat damit 200 Leben.
- Verdrahtet: Wanderhorden, `zombie_wahrnehmung` (Standard aus), Rüstung, Regeneration.
- **[offen]** Spawn je POI-Art und Biom, eigene Modelle, Sonderangriffe der 7 offenen Arten, Spielgefühl-Test „Boe 200 Leben“ am PC (Auflage der Ober-QS).

## S35 Zombie-Aussehen, Leichen, Ragdoll, Überfahren [teils beschlossen, Rest Plan]

Kapitel 10, 10f. Quellen: zombie-arten-17-12.md, leichen-verwitterung.md, ragdoll-plan-17-12.md, gegner-ki.md.
- **Aussehen [beschlossen, Zeitpunkt später]** (Lord 17.12. 14:05–15:36): Heute gibt es nur 8 MakeHuman-VAT-Körper für 35 Arten, alle Zivilisten, „absolut nicht AAA“. Ziel: eigenes Aussehen je Art, an 7 Days orientiert, Körper auf AAA, **erst nach dem Blockbau**. Lord sagte „alle 3“ Ja: MetaHuman-Grundkörper (UE 5.8 einmal am PC), 7-Days-Spielbild je Art als interne Tafel-Referenz (keine Assets), Firefighter bleibt. Plan `docs/ZOMBIE_AUSSEHEN_PLAN.md`: ca. 22 Netze, 30–40 Thread-Tage (Schätzung). Pflicht für Endmodelle: UE-Standard-Skelett und 12 Gore-Bereiche.
- **Platzhalter-Aussehen** (Lord 17.12. 14:13 „mach den besten Platzhalter“, keine Freigabe für 7-Days-Assets): Branch `claude/project-thread-7evx48`, frühestens 0.44, Eigennote erkennbar 6,5, AAA 4, daher nicht freigegeben.
- **Leichen [vorgemerkt]** (Lord 17.12. 15:36/15:37): Leichen bleiben mehrere **Tage** liegen und verwittern langsam, Vorbild Project Zomboid (Konzept, nichts kopieren). Heute: Ring 256, 150 s Lebensdauer, nicht im Spielstand. Dafür nötig: Speichern, höhere Obergrenze, Verwitterungsstufe im Shader. Kosten Schätzung unter 0,5 ms GPU, ungemessen. Gebaut wird nur auf Lords Freigabe.
- **Ragdoll [Plan]** (Lord 17.12. 21:30 „Nur rechnen und planen“; 21:34 „Nur Messfall jetzt“): Heute gibt es **kein echtes Ragdoll**, Tote sind ein Quader-Pool (8/16/32). Plan: Puppe mit 12 Körpern und 11 Gelenken, Drop-In-Ragdoll (MIT) nur als Vorlage, max. 24 wach (Schätzung 0,3–0,5 ms bei 30). **[beschlossen]** Nur der Messfall (`LS_MESS_RAGDOLL=N` im Blutmond-Messlauf, Branch `claude/project-thread-s6dacw`). Lord stellte die Frage, ob Ragdoll erst mit den End-Zombie-Modellen Sinn ergibt (**[offen]**).
- **Fahrzeuge überfahren Zombies** (Lord 17.12. 21:36) **[Plan]**: Impuls aus Masse × Tempo, gleicher Pool, Messfall Fahrt durch Horde mit 50 km/h in Stufe A.
- **Real Limbs / Skelett-Zombies** **[vorgemerkt]** (Lord 11.12. 19:33, 15.12. 10:09 „unbedingt“): abtrennbare Gliedmaßen mit echten Gelenken, Hybrid VAT fern und Skelett-Puppe nah (Plan-Doc, Schätzung 0,3–0,7 ms).
- Gliedverlust mit Folgen (Kriechen, einhändig) und Trefferreaktion Stufe 2 sind auf main (Stand 7.12.).

## S36 Mehrkern-Regel und Leistungsmessung [beschlossen / Messlauf angemeldet]

Kapitel 10d, 10e, 13. Quellen: mehrkern-regel.md, MEMORY.md.
- **Lord 17.12. 20:24 „Ja, für alle sinnvollen und nötigen Systeme, nicht nur für neue“.** Fünf Regeln: (1) reine Rechnung auf Feldern statt Godot-Objekte in Schleifen, (2) Ergebnisse sammeln und im Hauptfaden anwenden, (3) eigener Zufallsgenerator je Gruppe (Seeds bleiben bit-gleich), (4) kein gemeinsamer Zustand ohne Plan, (5) QS_CHECK-Feld „Mehrkern-tauglich“.
- **Messen zuerst** (Lord 17.12. 19:42 „Ja unbedingt messen“): Der Leistungsprüfer misst im Release bei Hordennacht mit mindestens 100 Zombies getrennt: Zombie-Schleife, Physik, Hauptfaden-Render, GPU, Kernauslastung, dazu 20–30 echte Ragdolls (nach dem Block-Bauer-Lauf, sonst im 3-Uhr-Nachtlauf).
- **Ist-Stand:** parallel sind TerrainManager, WorldGen, Structures-Netze, Speichern. Einkernig sind ZombieSim.Update (größter Hebel, Schätzung 2–4 Tage), Flow-Field, Spielschleife. Physik-Faden und Render-Faden sind ungetestet. **[Plan]** Umbau je System erst auf Lords Wort; Kandidaten: ZombieSim, Flow-Field/Raumhash, Wandbruch, Gras, Wasser, Feuer, Leichen.
- **Leistungsziel:** Master v19 nennt 143 echte FPS (6,99 ms). Projektnotizen und CLAUDE.md nennen 144. **[offen]** Welche Zahl gilt; bis Lord entscheidet gilt der Master (143). Die Prüfregel R (kein Bild über 13,99 ms beim Öffnen von Fenstern) und 0 B Belegung je Bild bleiben.
- Lords PC: PC-Läufe 1× täglich gebündelt plus 3-Uhr-Nachtlauf, PC-Jobs beim Leistungsprüfer anmelden. Messungen nur im Release-Build. Vorgemerkt, Vorbild ZombiesEvolve_Sparen: kein ganzes Rudel sucht im selben Bild.

## S37 Fahrzeuge [teils umgesetzt, Eigenbau pausiert]

Kapitel 13f (M3), 11b. Quellen: fahrzeuge-fahrrad.md, fahrzeuge-zubehoer-0431.md, fahrzeug-teilesystem.md.
- **[umgesetzt auf Branch]** `claude/fahrrad` / `claude/fahrrad-0431`: Fahrrad (Fab Vintage Roadster, 7-Days-Fahrrad, nicht Minibike), Motorrad mit Benzin und Tanken, Tank-Aufkleber herstellbar, Quad und Geländewagen mit Vierrad-Physik (SnowRunner-Stil mit Jolt, kein Softbody), Lada. **Gelände verformt sich** beim Durchfahren, Festfahren möglich (Pflicht Lord 15.12. 10:49); Schlamm und Spurrillen sind gebaut. **Nicht auf main**; Ehrliche Note 7, PC-Bilder Hände und Lenker noch nicht bestanden (Stand 17.12.).
- Zubehör (Lord 17.12. 18:18/18:19, 21:12–21:16): Klingel/Hupe (X, Lärm an Zombies), Fahrzeuglicht (F), Springen mit Leertaste ab 1,5 m/s, Gepäckfenster (Tab) mit **Stauraum nach Undead Legacy, Gewicht zählt**. 7-Days-Werte sind belegt (Licht 35 m/52°/0,7; Sprungkraft Fahrrad 4/0,05, Motorrad 1/0,8). **Traglast (Rad 25, Motorrad 40, Quad 100, Lada 400 kg) und Lärmradien sind Schätzungen**; die UL-Werte kann nur Lord am PC freigeben („erst später“).
- **Fahrzeug-HUD** (Lord 17.12. 20:17): Tacho unten mittig für alle Fahrzeuge **[in Arbeit]**; Entwurf `entwurf_tacho_v1/v2.png` wartet auf Lords Ja. **[offen]** Zeigt die Gangzahl nur an?
- **Fahrrad-Skill** (Lord 17.12. 19:02) **[vorgemerkt]**: weniger Ausdauerverbrauch beim Treten, weniger Tempoverlust bei voller Beladung (Fahrrad 25 bzw. 38 kg), als Learning by doing (siehe S38).
- **Teilesystem** **[Plan, pausiert]** (Lord 17.12. 15:44–15:58): Fahrzeuge aus Einzelteilen mit Zustand (Batterie, Motor, Zündkerzen, Bremsscheiben usw.) wie Project Zomboid; bei voller Ladung steigen Verschleiß und Benzinverbrauch (20:04); **Benzinsystem** wie Zomboid (Kanister, Zapfsäule nur mit Strom, Abzapfen, Tankleck unter 70 % Zustand) (16:48). **Modulares Auto-System** (Lord 20:06/20:13 „Leg das mal so an“): tauschbare Achsen, Federung, Reifen (Riesenreifen ca. 1,1 m), Getriebe, Höherlegung, Anbauteile mit Werten je Teil; Lords Beispielbilder nur als Stilvorlage. Schätzung 21–34 Tage Cloud inkl. ca. 31 Modelle, ungemessen. Reihenfolge A→B→D→C→E→F→G, erstes Auto Rock-Crawler. **Bau erst auf Lords Startwort.**
- **Autos [beschlossen]** (Lord 17.12. 15:58): Fürs Spiel eigener Neubau nach Ansichten und Datenblättern (3–10 Tage je Auto, Note 8,5–9); der Olds 442 (Workshop, **rote Lizenz**, nur privat) bleibt Platzhalter und Größenreferenz (Branch `claude/project-thread-41gnxx`, nicht auf main, nicht im Export). Nur gratis Referenzen (US-Armee-TMs gemeinfrei, Wikimedia mit Lizenzprüfung). **[offen]** Was mit den Fahrzeugen aus der Fab-Bibliothek geschieht.
- Vorbilder: Zomboid-Fahrzeugsystem nur als Konzept (Lord 17.12. 15:38), Physik SnowRunner-Stil; Fahrphysik-Wissensseite (vehicle-fundamentals) (MIT-0-Snippets nutzbar) als Abgleich vorgemerkt (16.12. 12:04).

## S38 Grundmechanik, Überleben, Fortschritt [teils umgesetzt, Rest Plan]

Kapitel 02, 08, 09, 12a. Quellen: kern-mechanik-17-12.md, spielkern-sparmodus-16-12.md.
- **[umgesetzt]** Überlebensregler (Schaden gegeben/erhalten, Infektion, Wiedereinstieg), `tod_verlust` (nichts/alles/alles löschen), Erfahrungsmalus beim Tod als Einstellung mit Standard 0 % (Lords Entscheid), Test G5 (Commits 93fb836, 504af9c).
- **Kälte/Hitze** (GD-03): Code `Climate.cs` und Schalter `temperatur` (Standard aus), alle Zahlen Annahmen; Feuer-Anbindung und Kleidung noch nicht verdrahtet **[umgesetzt als Gerüst]**.
- **Learning by doing für ALLE Fertigkeiten** (Lord 17.12. 19:01 und 20:01) **[vorgemerkt]**: Skills steigen durch Benutzen. UL hat es schon, deshalb zuerst die UL-Config lesen (lesend freigegeben), Werte übernehmen, Lücken als Annahme markieren (Lord 19:02). Gehört zu Perks und Attributen (GD-04).
- **[Plan]** Verstohlenheit, Beute-Respawn/Suchzeit, Rezept- und Gegenstandsliste aus UL, Fernkampf, später Tiere (Lückenliste im Kern-Mechanik-Thread, sparsam).
- Sparmodus des Kern-Threads (Lord 17.12. 19:57).

## S39 Beta 0.43 und 0.43.1 [beschlossen / Termin]

Quelle: beta-0-43.md, bb1-lauf-1812.md.
- **Termin** (Lord 17.12. 14:07): Beta 0.43 und 0.43.1 **bis 18.12. 12:00 Berlin**. Version `M2-0.43.0-beta`.
- **0.43** ist auf main (`bcc9a00`, Ober-QS ENDFREIGABE): Zombie-Arten, Spielkern-Regler, Schwung-Speicher. **0.43.1** (PR 99/101, Merge `af0713c` auf main): Ausrüstungsfenster nach Lords Muster (Master 12a), Tab-Fokus, Schatzkarte im Rucksack, Looten ohne Abbruch, Ducken umschaltbar, Blockschaden und Blutmond-Tempo verdrahtet.
- **Auflagen** der Ober-QS: PC-Lauf (Blutmond-Pulk p99, Leichenkörper 0 B, Trefferreaktionen bei 600 Zombies) und das Gefühl des Boe-Zombies (200 Leben) am PC. PR 99 hat im Release bestanden (12,1–12,5 ms, Ziel ≤ 13,99 ms); offen sind zwei PC-Bilder (Karte mit Zeiger, Hauptmenü).
- Beta-Upload macht Lord selbst am PC (4 Zip-Teile und .bat, 7,4 GB). Ein Beta-Zip enthält Möbel und Deko teils mit **halbierten Texturen**; der Beta-Thread baut neu, wenn der PC frei ist (Lord 17.12. 18:12).
- Update auf Lords PC: `Aktualisieren.bat`.

## S40 Weitere Vormerkungen [vorgemerkt, nichts bauen]

Quellen: ideen-spaeter.md, MEMORY.md.
- **Gegenstände frei platzieren** (Lord 16.12. 11:51): Item halten, F2 = Vorschau, Klick oder E setzt, Strg = Stapel, drehen und spiegeln, skalieren 30–250 %, auf echten Oberflächen im 1/8-Block-Raster, an Wände hängen, stapeln, mit E ohne Verlust zurücknehmen, kein Despawn, keine Physik, Landclaim beachten; Essen und Getränke als Teller- und Glasmodelle. Nachbauen, nicht kopieren. Nach dem Blockbau.
- **Gras wächst nach, breitet sich aus, Autos drücken es nieder** (Lord 17.12. 18:23): 1-m-Wuchskarte, 3–4 Tage Cloud (Schätzung), erst Niederdrücken und Nachwachsen, nach dem Blockbau, nur auf Lords Startwort (`funde/gras_wuchs_plan_17-12.md`).
- **Obstbäume** mit erntbaren Früchten (Bäume trotzdem fällbar) und **Regentonne** unter dem Fallrohr (kein echtes Fluidsim) (10.12.).
- **Waffen:** modernes Handling und Schussgefühl (Rückstoß, Mündungsblitz, Hülsenauswurf, Kimme und Korn, keine Treffermarker) (12.12.); AR-Familie mit Baukasten aus Teilen, Lackierung und Anpassungsbildschirm für ALLE Waffen, eigene Namen, nachbauen statt kopieren (16.12. 11:52).
- **Grafikoptionen:** FSR 2, DLSS und Frame Generation als Menüoptionen, ersetzen nicht die echten Frames (12.12.).
- **Endgrafik-Thread nach Blockbau** (Lord 16.12. 13:37 „Ja, aber später“): Spielbild in Godot an die Blender-Cycles-Vorschau angleichen (SDFGI/VoxelGI, SSAO, weiche Schatten, AgX/ACES, Nebel, Bloom), KI-Zielbilder als Referenz.
- **Nicht nutzen:** REA (Reverse Engineer Anything) nur speichern (16.12. 15:06); Superpowers nicht installieren; BlenderMCP erst mal weglassen; Higgsfield nicht verwenden (11.12.). Twist-Knochen im Arm-Rig als Idee (16.12. 15:34).
- **Verweise:** Nanite-light-Wälder und Scavenger-UI-Teile liegen in S19–S21 der PC-Fassung (nicht im Repo geprüft).
- **Nahkampf-Griffe** gelten nur vorläufig (Lord 8.12., „später absolut inakzeptabel“), Makarov-Handhaltung kaputt (11.12.), noch offen.

## S41 Arbeitsregeln für alle Threads [beschlossen]

Quellen: MEMORY.md, tempo-und-modelle.md, regeln-lord-bau-details.md.
- **Master-Treue** (Lord 11.12. 20:21): Vor jedem Bauschritt das Master-Kapitel lesen; die QS_CHECK nennt je Funktion das Kapitel mit Zitat, sonst P1.
- **Eigeninitiative und Quellenprüfung** (Lord 15.12. 18:16/19:16): Vor jedem Eigenbau vorhandene Quellen prüfen (7-Days-Daten, Lords Mods, Fab, BlenderKit) und vorschlagen; Zeile „Quellenprüfung“ im QS_CHECK.
- **„Erledigt“ nur mit Bild aus dem Release-Spiel auf Lords PC**, eine Vorschau zählt nicht (Lord 10.12. 14:45). Prüfliste W: jede Abgabe belegt die Funktion im Spiel.
- **Prioritäten** (Lord 15.12. 18:52): 1) Block-Bauer hat Vorrang auf dem PC, 2) Musterhaus-Test mit dem Mega-Prompt, 3) Nebenprojekte gebremst; Welt/POIs > Zombies/Spieler > Herstellen. Gebäude-Bauer 1–3 pausieren bis zur Musterhaus-Abnahme.
- **Tempo und Modelle:** Vollgas nur auf Lords Wort mit Endzeit, danach sparsam. Ausnahme (16.12. 12:32): ohne Endzeit für Blöcke, Wandbruch und VFX. Sonnet als Standard, Haiku für Listen, Opus für Schweres; Opus-Threads geben einfache Teilarbeit an Sonnet/Haiku. Nur ein Godot gleichzeitig am PC.
- **Wächter** (Lord 17.12. 14:51): „Agenten dürfen nie von alleine stehen bleiben.“ Der Koordinator prüft die Threads regelmäßig und stößt ruhende Block-Bauer an. Cloud-Container starten bei Turn-Ende neu und beenden Hintergrundläufe; Läufe im Vordergrund oder mit langem Timeout fahren.
- **Updates an Lord** alle 2–3 Stunden gebündelt, Dringendes sofort; Chat kurz halten, Bilder nur gebündelt oder FREI (16.12. 20:27).
- **Endfreigabe** der Ober-QS geht direkt auf main (der Spiel-Thread mergt). Discord nur freigegebene Bilder (Tests „ungeprüft“, Konzepte „Konzept“), die Webhook-URL nie ins Repo.
- Lords PC: Vor langen Cloud-Software-Renders Lord fragen, ob lieber auf dem PC (15.12. 16:25). Löschen nur mit Lords Ja (der Olds-Cache `I:\LordSurvival\_olds442`, ca. 20 GB, bleibt).

## S42 Offene Entscheidungen für Lord (Sammelliste)

1. Gilt 143 oder 144 FPS als Ziel? (S36)
2. Zombie-Aussehen und Ragdoll: erst mit End-Modellen? Ragdoll Stufe A jetzt (nur Messfall beschlossen). (S35)
3. Tacho: Gang nur Anzeige? Ja zum Entwurf. (S37)
4. Startwort für Teilesystem/modulares Auto, Gras-Wuchs, Mehrkern-Umbau, Leichen, Feuer, Gegenstände platzieren.
5. Fab-Fahrzeuge: was wird daraus? (S37)
6. UL-Ordner für Fahrzeugwerte und Perk-Config: Zugriff nur am PC. (S37, S38)
7. Werden S19–S23 aus der PC-Fassung ins Repo übernommen, damit v20 vollständig ist?
8. Bestätigt Lord v20 als verbindlich (CLAUDE.md und Projektnotizen verweisen bis dahin auf v19)?
