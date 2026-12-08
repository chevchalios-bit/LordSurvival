# Master v18 – Nachtrag 8.12. (Lord-Wünsche, Ober-QS)

Stand 8.12. 09:40 Berlin. Der Spiel-Thread trägt diese Punkte in docs/LordSurvival_Master_v18.txt/.docx ein (Änderungsliste + Kapitel). Bis dahin gilt dieser Nachtrag als Teil des Masters.

## A. Regel zur Master-Treue (Lord 8.12. 09:33)
Alle Rollen halten sich an das Masterdokument. Abweichungen gibt es nur auf ausdrücklichen Wunsch von Lord. Ein solcher Wunsch wird am selben Tag als Nachtrag festgehalten und in v18 eingetragen. Jede Abgabe nennt im QS_CHECK den Abschnitt „Master-Abgleich“ mit Kapitel je Änderung. Ohne diesen Abschnitt ist eine Abgabe UNGEPRÜFT. Die Ober-QS gibt nur frei, was einer Master-Stelle oder einem Nachtrag entspricht.

## B. Öffnungen aus ganzen Blöcken (Lord 8.12. 07:05; Kapitel 04d, 04f)
Blöcke und Öffnungen richten sich nach 7 Days: Tür 1 × 2, Doppeltür 2 × 2, Fenster 1 × 1 (Brüstung 1, Sturz 2), Luke 1 × 1, Pkw-Garagentor 3 × 3, Werkstatt/Lkw 4 × 3 bis 5 × 3, Rolltor 3 × 3 bis 7 × 4. Kein Teilblock-Sturz, keine halbe Öffnung als Durchgang. Maße: docs/MASSSTAB.md 3.2. Umgesetzt: PR #33 (Tür, Doppeltür, Luke, Glasblock, Garagentor 3 × 3); übrige Größen M-40.

Ergänzung Lord 8.12. 15:09 (Karte Block-Designer, „Tore jetzt, Bruchstein später“): ländliche Öffnungsblöcke Scheunentor 4×3/5×3 (Flügel nach außen), Schiebetor 4×3 (außen vor der Wand), Hoftor 3×1/4×1 (Lattentor im 1-m-Zaun), Stalltür 1×2 (Ober-/Unterteil getrennt). Aufschlagbereich vor der Wand bleibt frei. Baustoff Bruchstein nach dem Grundgerüst.

## C. Haltbarkeit und Schaden nach 7 Days (Lord 8.12. 08:06; Kapitel 04d, 08, 10g)
Trefferpunkte aller Baustoffe, Öffnungsblöcke, Weltbauteile und Objekte aus materials.xml/blocks.xml des Vorbilds; Werkzeug-, Waffen-, Zombie- und Sprengstoff-Blockschaden aus items.xml/entityclasses.xml. Beide Seiten immer zusammen. Abbau- und Durchbruchzeiten ±20 % am Vorbild (Test). Balance-Abnahme Game Designer (R-Z1 bis R-Z3). PR #37; Sprengstoff/Waffen: BOARD M2-27j.

## D. Horde: übrige Zombies ruhen, vereinfachte KI (Lord 7.12./8.12.; Kapitel 10g)
In der Blutmondnacht sind nur Hordenzombies aktiv, reguläre ruhen (Ruhemodus im Spielstand). Obergrenze aktive Horde AliveMax 150, mehr erst nach Leistungsnachweis L8 mit Endgrafik (LP-9). Hordenzombies kennen die Position des Spielers ohne Wahrnehmung; ab 12 m planen sie jeden zweiten Takt neu, nah, im Haus und auf Treppen volle KI. Verhalten sichtbar gleich (Test). Siehe auch NACHTRAG_BLUTMOND_2_7-12.md (Stufenleiter, Ruhemodus, Änderung 3).

## E. Rezepte nach Undead Legacy (siehe auch K) (Lord 8.12. 09:00: „Rezepte etc sollten sich an undead legacy orientieren....ausser es ist anders gewünscht“; Kapitel 08, 12a)
Rezepte, Stationen, Zutaten, Herstellzeiten und Freischaltung orientieren sich an Undead Legacy (Vorbild: Lords Mods/UndeadLegacy/Config, ul.subquake.com), mit eigenen Namen und Texten. Abweichung nur auf Lords Wunsch. Abgabe: Rezeptliste mit Vorbild-Zuordnung je Rezept, Abnahme Game Designer.

## F. Schusswaffen aus Einzelteilen (Lord 8.12. 08:55: „Waffenteilen......bolzen und Feder, Pistolen Gehäuse und Magazin und Schlitten als Rezept zb.....so in der Art bei allen Schusswaffen“; Kapitel 07, 08)
Jede Schusswaffe wird aus Waffenteilen hergestellt (Beispiel Pistole: Gehäuse/Rahmen, Schlitten, Lauf, Magazin, Bolzen und Feder). Teile sind Beute, Händlerware und herstellbar nach E. Gilt für alle Schusswaffen. Teilemodelle passen maßlich zur Waffe (Liste M).

## G. Wetter nach Lords Atmo-Mod (Lord 8.12. 09:06: „sehr stark an dem System aus dem Atmo Mod aus meinem 7 days to die orientiern“; Kapitel 03, 04b, 12)
Wetterzustände, Übergänge, Häufigkeiten je Biom, Wind, Niederschlag, Nebel, Gewitter, Licht- und Klangwirkung folgen sehr stark dem System aus Lords 7DtD-Atmo-Mod (nur lesen, eigene Umsetzung). Abgabe mit Gegenüberstellung Mod ↔ Spiel je Zustand.

## H. Gebäude ohne Grundplatte, nach den Referenzbildern (Lord 8.12. 09:23–09:28: „Die Gebäude stehen jetzt auf so komischen Grundplatten!? … so sein wie im Vorbild 7 days“, „Muss alles nicht exakt so aussehen, aber nach diesen Vorbildern, das gilt für alle Gebäude“; Kapitel 01d, 04d, 04a Referenz)
Gebäude sitzen wie im Vorbild direkt im Gelände: Fundament/Sockel folgt dem Gelände bzw. das Gelände wird an das Gebäude angeglichen; keine sichtbare Grundplatte oder Betonplatte unter Häusern. Gilt für alle Gebäudearten. Prüfung gegen referenz/optik_7days (intern, nichts kopieren).

## I. Hordennacht: alle anderen Zombies abgeschaltet (Lord 8.12. 09:31; Kapitel 10g)
„In den Hordennächten … alle anderen Zombies abschalten … man verteidigt seine Base und lootet nicht.“ Bestätigt D: In der Blutmondnacht sind nur Hordenzombies aktiv, alle übrigen sind vollständig abgeschaltet (kein Takt, nicht gezeichnet, nicht treffbar, kein Wecken, keine Ausnahme); die Weckregel aus NACHTRAG_BLUTMOND_2 (Treffer/Nähe < 3 m) entfällt für die Nacht. Um 4 Uhr alle wieder an ihrem Platz.

## J. Keine Nachladeruckler und Freezes, Vorladen beim Weltstart (Lord 8.12. 09:40/09:41; Kapitel 10d, 10e)
Keine Nachladeruckler oder Freezes, vor allem in der Hordennacht. Prüfregel R in jedem Messlauf L1–L10: p99,9 ≤ 8,33 ms, kein Bild über 13,99 ms (Ruckler, P1), keins über 33,3 ms (Freeze, P1). Neue Läufe L9 Durchquerung (3,6 km mit Sicherung) und L10 Hordenstart. Beim Weltstart wird vorgeladen (Shader/Pipelines, Zombie-Pool, Texturen, Abschnitte); kalt/warm wird gemessen. L8 (längstes Bild ≤ 6,94 ms) bleibt strenger. Umsetzung PR #39.

## K. Undead Legacy als allgemeines Vorbild der Spielmechanik (Lord 8.12. 09:00, 09:44, 09:45; Kapitel 05–09, 11, 12a)
„Rezepte etc sollten sich an undead legacy orientieren“, „Das selbe gilt für loot, exp etc, skills und alles … wie es undead legacy vorgibt ähnlich verhält“, „Sonstiges was undead legacy vorgibt sollte so ähnlich umgesetzt werden, außer ich möchte etwas anders.“
Rezepte, Beute, Erfahrung, Stufen, Skills/Perks, Bücher/Freischaltung, Händler, Stationen und sonstige Mechanik orientieren sich ähnlich an Undead Legacy (Quelle nur lesen: Lords Mods/UndeadLegacy/Config, ul.subquake.com; eigene Namen, Texte, Grafiken). Vorrang: 1. ausdrücklicher Wunsch von Lord, 2. Undead Legacy, 3. 7 Days (Grundspiel), 4. übrige Master-Festlegungen. Steht eine Master-Stelle, die nicht auf Lords ausdrücklichem Wunsch beruht, gegen UL, gilt UL; der Lieferant meldet den Fall im Master-Abgleich, die Ober-QS trägt die Änderung als Nachtrag ein. Jede Mechanik-Abgabe nennt die UL-Entsprechung (Datei/Eintrag) oder „kein UL-Vorbild“.

## L. Alles einstellbar, Hordenzombies je Spieler als Option (Lord 8.12. 09:43; Kapitel 10g, 12, 13)
„Horden Zombies sollten wie beim Original eine Einstellung in den Optionen bekommen, wie viele pro Spieler erscheinen.“ „Generell sollte alles erdenklich mögliche einstellbar sein.“
Spielregeln werden als Einstellungen angeboten (Welt-/Spieloptionen wie im Vorbild, z. B. Blutmond-Häufigkeit und -Gegner je Spieler, Beutemenge, Erfahrung, Schwierigkeit, Tageslänge, Zombie-Tempo, Gegnerzahl). Hordenzombies je Spieler: Option wie im Vorbild; die Leistungsgrenze (AliveMax, 10g) bleibt als Deckel und wird in der Option angezeigt. Neue Werte kommen als Daten mit Standard aus dem Vorbild, nie fest im Code.
Lord 8.12. 10:09/10:09 („Ja lass 64 als Standart …“, korrigiert „150 natürlich“): „Hordenzombies je Spieler“ Standard 64, Höchstwert 150 (Stufen 4/6/8/12/16/24/32/48/64/96/128/150). Gleichzeitig gilt das Kleinste aus Wellenwert × Spieler, Einstellung × Spieler und AliveMax (150). Ausnahme von Prüfliste L (Standard nach Vorbild) auf Lords Wunsch.

## M. Verbindliches Optik-Zielbild (Lord 8.12. 09:51 laut TA: „Das kommt dem sehr nahe, wie ich mir das vorstelle“; Kapitel 04a, 04b)
referenz/optik_ziel/zielbild_01_dorf_abend.jpg (KI-Bild, projektintern) mit Zielen Z1–Z8 (Abendlicht warm/kühle Schatten, Wolkenhimmel, gedeckte Palette, verwittertes Holz, Putz über Ziegel, rissiger Asphalt, Ortsbild mit Zäunen/Masten/Autos). Ergänzt die 7-Days-Referenz R1–R8. Gibt Stimmung und Richtung vor, keine Maße oder Formen; Häuser bleiben aus Blöcken, Maßstab nach MASSSTAB. Umsetzung nach dem Grundgerüst.

## N. Herstellen im Grundgerüst vereinfacht nach UL, volle Kette später (Lord 8.12. 15:01 auf Entscheidungskarte des Game Designers, Option „Vereinfacht jetzt, voll danach“; Kapitel 08, 12a, 13d)
Im Grundgerüst bleiben die vorhandenen Stationen und wenige Grundstoffe; Werte und Rezepte nach Undead Legacy, wo sie passen (R-C1, SPIELREGELN Abschnitt 7). Die volle UL-Herstellkette (Äste, Seil, Steinwerkzeuge, Zimmerei, Brennofen, Ausbau per Hammer, Recycler; BOARD M4-13 bis M4-16) folgt nach dem Grundgerüst. Bis dahin gilt die Vereinfachung als gewollte Abweichung auf Lords Wunsch, nicht als Verstoß gegen K/E.

## O. Waffenklänge aus Lords eigenen Mods (Lord 8.12. 16:11 auf Entscheidungskarte des Sound-Designers „Aus deinem 7 Days / Undead Legacy“, 16:11 „Alle Waffen Sounds aus meinen Mods nehmen für die Waffen“, 16:12 „Geräusche fürs feiern [feuern], nachladen, laufen, bewegen der Waffe wen der Spieler sich bewegt“; Kapitel 03 Lizenzen, Klang, KLANGREGELN)
Alle Waffenklänge (Schuss nah/fern/Dämpfer, Leerklick, Nachladen in Teilen, Verschluss, Feuerwahl, Zielen, Ziehen/Wegstecken, Waffenbewegung beim Laufen) kommen aus Lords 7DtD-/Undead-Legacy-Mods (nur lesend geholt, Katalog I:\LordSurvival\_quellen\sounds\waffen_mods\katalog.csv). Rote Lizenz, privat zulässig (Privatprojekt), in docs/LIZENZEN.md und waffen/LIZENZ_ROT.txt markiert. Anzahl der Varianten je Ereignis wie im Mod (Handhabung 1–4 Clips) – gewollte Abweichung von der Variantenregel der KLANGREGELN auf Lords Wunsch; Pegel/True Peak/Stimmenbegrenzung nach KLANGREGELN gelten weiter. Spieler-Schritte bleiben für ganz zum Schluss. Einbau je Waffe mit ihrer Umwandlung.

## P. Häuser und POIs nicht steril, näher an 7 Days (Lord 8.12. 19:27 Berlin: „da müsste ich jemand nochmal genauer die Referenz Bilder ansehen bzw sich mehr an 7 Days orientieren, die sind immer noch sehr steril und nicht sonderlich ansprechend“; Kapitel 04a, 04b, 04d, 01e)
Jedes Gebäude steht in einem belebten, verwahrlosten Umfeld (Zaun, Zuweg, Streugut, Nebenteile, Bewuchs), mischt Baustoffe, hat gebrochene Fassaden, Fenster-/Dachzustand je Zustandsstufe und Unordnung innen. Verbindlich ist Prüfliste S (S1–S12) in docs/GEGEN_STERIL.md (POI-Designer, 8.12.). Gilt für POI-Designer und alle POI-Bauer ab der nächsten Runde, nur in ls-gen-3.1 (3.0 bleibt eingefroren). Jede POI-Abgabe hakt Liste S im QS_CHECK ab und zeigt je Art ein Bild neben passender 7-Days-Referenz und Zielbild (nur Richtung, nichts nachbauen; Referenzbilder bleiben intern). Streugut/Bewuchs als Instanzen ohne Schatten unter 0,5 m, aus ab 40 m; Liste P und C-Deko gelten weiter. Fehlt ein S-Punkt ohne Begründung = P1 (Ober-QS).
Ergänzung Lord 8.12. 19:31 Berlin: „das ganze soll möglichst authentisch und stimmig wirken, wie es die Vorlage hergibt … es muss sich mehr an die Vorgaben gehalten werden“. Folge: POI-Endfreigabe nur, wenn das Spielbild neben der 7-Days-Referenz in Aufbau, Umfeld, Baustoff und Verfall stimmig wirkt; Abweichung von der Vorlage ohne Lord-Wunsch = P1. Gilt auch für Stadt- und Ortsbild.
Präzisierung Lord 8.12. 19:36 Berlin: „Ohne sie komplett zu kopieren“. Sehr stark an 7 Days orientieren (Aufbau, Umfeld, Baustoff, Verfall, Stimmung), aber keine 1:1-Kopie: keine nachgebauten Grundrisse, Fassaden oder Vorbild-POIs, keine übernommenen Texturen, Modelle oder Namen. Eine erkennbare Kopie eines bestimmten Vorbild-POIs = P1, genauso wie eine sterile Abweichung.
