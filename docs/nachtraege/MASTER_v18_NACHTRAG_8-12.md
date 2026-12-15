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
Ergänzung Lord 8.12. 19:46 Berlin („Nochmals Referenzen, auch zur Inneneinrichtung“, 16 weitere 7-Days-Bilder, nur intern unter referenz/optik_7days/lord_8-12/, nie Discord): Liste S um Innenräume S13–S18 erweitert (Raumart je Raum, Möblierung je Raumart, ≥ 2 Wandbeläge, Dielen/Fliesen + großer Teppich, Lampe je Raum, Verfall innen). Lampenlicht nur nah und ohne Schatten, mit Abschaltung nach Entfernung (Liste P). Tapete und Holzvertäfelung als Blockmaterial: Block-Designer + TA.

## Q. Nahkampf-Griffe nur vorläufig (Lord 8.12. 19:52 Berlin zu Griffe R5 Rohr/Machete/Axt: „Da ist erstmal ok, aber für später absolut inakzeptabel“; ergänzt Lord 10:38 „Griffe/Animationen viel genauer“; Kapitel 05, Liste D)
Die Griffe aus #58 (9b2007f3) gelten nur als Stand fürs Grundgerüst. Für die finale Fassung sind sie nicht abnahmefähig. Gefordert sind Griffe und Schwünge auf Referenzniveau: Faust geschlossen um den Stiel, kein Hautdreieck, Finger einzeln aufliegend, natürliche Schwungbahn mit Körpereinsatz. Abgleich mit Foto- oder Videobelegen echter Haltung und mit dem Vorbild (UL/7 Days), jede Phase einzeln. Endfreigabe fürs Finale nur, wenn Lord die Griffe ausdrücklich abnimmt. Zuständig sind die Animations-Regie und der Waffen-Designer, nach dem Grundgerüst.

## R. Treppen bis auf den Boden (Lord 8.12. 20:26 Berlin: „Nur wichtig das die Treppe auch wirklich bis auf den Boden geht und nicht vorher aufhört“; Kapitel 04d, MASSSTAB)
Jede Treppe, Stufe und Außentreppe (Eingang, Veranda, Keller, Geschoss, Feuertreppe) endet unten auf begehbarem Boden: unterste Stufe aufliegend, Spalt zum Gelände/Boden ≤ 2 cm, letzte Steigung ≤ Stufenhöhe nach MASSSTAB, kein schwebendes Treppenende, kein Absatz ins Leere – auch am Hang, auf Fundament/Sockel und in jedem Zustand (intakt/zerstört/Ruine; zerstörte Treppe nur mit sichtbarem Bruch und Schutt, nicht schwebend). Ausgleich nur mit gemauerten Stufen/Sockel (FreeSlabEdges), nie mit Luft. Prüfung: Code-Test je POI-Art (unterste Stufe ↔ Gelände-/Bodenhöhe) + Bild seitlich auf Bodenhöhe. Verstoß = P1.
Ergänzung Lord 8.12. 20:27 Berlin: „Sie sollte auch nicht total abstehen und unnatürlich aussehen“. Treppen fügen sich ins Gebäude ein: angelehnt an Wand, Veranda oder Sockel, mit Wange, Unterbau oder Pfosten bis zum Boden (keine offene, schwebende Unterseite); natürliches Stufenmaß nach dem Blockraster des Vorbilds (Stufenzahl/-höhe wie 7-Days-Blocktreppen, Steigung ≤ MASSSTAB; Schrittmaß 59–65 cm nur Richtwert P2, kein Umbau bestehender Treppenformen – Korrektur Ober-QS 20:30, das Schrittmaß war Ober-QS-Zusatz, nicht Lords Vorgabe); keine lange freistehende Treppe, die weit vor die Fassade ragt – größere Höhen am Hang über Podest, Sockel oder gemauerte Stufen ausgleichen. Bild-QS beurteilt zusätzlich „wirkt natürlich, wie im Vorbild?“; unnatürlich abstehend = P1.

## S. Zäune und Geländer an allen Ecken verbunden (Lord 9.12. 05:50 Berlin: „der Zaun braucht noch Ecke Stücke, so daß er an allen Ecken verbunden ist.....sowas sollte auch die QS sehen“)
Zäune, Geländer, Brüstungen, Mauern und Leisten schließen an jeder Ecke, jedem Richtungswechsel, an Toren/Pforten und an Wänden geschlossen an: Eckpfosten oder Eckstück, Spalt ≤ 2 cm, keine offenen oder überstehenden Enden. Jede Abgabe zeigt alle Ecken (Draufsicht/Rundumbild) und ein Nahbild je Eckart. Verstoß = P1 (Prüfliste S-Anschluss).
Ergänzung Lord 9.12. 05:50 Berlin: „Und schweben sollte der Zaun auch nicht, sondern auf dem Boden stehen“. Zäune und alle Außenobjekte stehen auf dem Boden, Spalt ≤ 2 cm, auch am Hang (Pfosten/Felder folgen dem Gelände). Seitenbild Zaunfuß auf Bodenhöhe Pflicht. Verstoß = P1.

## S2. Wandmöbel an die Wand (Lord 9.12. 05:54 Berlin: „Möbel wie Schränke und Kamine sollten nicht mitten im Raum stehen, das macht absolut keinen Sinn, außer die Schränke sind als Raumtrenner gedacht“)
Schränke, Regale, Kommoden, Kamine, Öfen und andere Wandmöbel stehen an einer Wand (Rückseite ≤ 5 cm, Kamin bündig an Wand/Schornstein). Frei stehende Schränke nur als erkennbarer Raumteiler. Gilt auch für Asset-Vorschaubilder. Verstoß = P1 (Prüfliste S-Stellung).
Ergänzung Lord 9.12. 05:55 Berlin: „Auch sonst, Möbel nur sinnvoll verteilen, wie es realistisch ist“. Möbel passen zur Raumfunktion, Laufwege ≥ 0,8 m frei, Türen/Fenster nicht verstellt, sinnvolle Gruppen; Grundriss-Draufsicht je Geschoss im QS_CHECK. Verstoß = P1.

## S3. Abwechslung statt gleicher Ausstattung (Lord 9.12. 06:00 Berlin: „Einige Dubletten waren ok, es sollten nicht in jedem Haus die selben Bilder, Bücher pflanzen oder Deko stehen, das darf sich alles gerne hier und da wieder holen, aber mehr Abwechslung ist schöner, das gilt auch für Möbel und sonstiges“)
Varianten derselben Art sind erwünscht (kein Dubletten-Sperrgrund). Häuser gleicher Art bekommen unterschiedliche Auswahl aus Varianten-Pools; Wiederholung vereinzelt ok, überall dasselbe Teil/dieselbe Anordnung = P1 (Prüfliste S-Vielfalt).
Ergänzung Lord 9.12. 06:01 Berlin: „Das gilt auch für Lampen, Teppiche Tapeten etc.......“ – S3 gilt für alle Ausstattung einschließlich Lampen, Teppiche, Tapeten und Beläge.


## S4. Ausrichtung zur Straße (Lord 9.12. 06:03 Berlin: „Gebäude sollten so ausgerichtet sein, das Haustüren, Einfahrten, Parkplätze an der Straßen Seite anliegen“)
Haustür/Haupteingang, Einfahrt, Garage/Tor und Parkplätze liegen an der Straßenseite und sind mit der Straße verbunden. Test je Art über mehrere Seeds + Lageplan im QS_CHECK. Verstoß = P1 (Prüfliste S-Straße).

## S5. Feuer im Kamin muss möglich sein (Lord 9.12. 06:06 Berlin: „Solche Muster Kamine, sollten die Ausmaße und colliosion besitzen das man in der Öffnung später wirklich ein Feuer platzieren kann“)
Brennraum hohl in Geometrie und Kollision, Präzisierung Lord 06:06 „Feuer 1x1 Block, wie in der Vorlage“: der Brennraum ist eine ganze freie Blockzelle (1 × 1 × 1 m, im Raster), ebener Zellenboden, keine Kollision darin; ein Feuer-Block muss sich dort setzen lassen. Verstoß = P1 (Prüfliste S-Feuerstelle).

## S6 Griff-Zielbild Nahkampf (9.12. 08:55 Berlin, Ober-QS nach Lord)
Lord 9.12.: „vor allem die Griff/Handposition geht gar nicht“. Für Nahkampf in Ruhe/Halten gilt Lords Zielbild (referenz/griffe_ziel_lord_8-12/, nahkampf_griff_lord_8-12/): Hand voll im Bild, Fingerkuppen sichtbar am Stiel, Handfläche zur Kamera bis +0,7 bei geschlossener Faust, Handgelenk ≤25°. Ersetzt für Nahkampf-Ruhe die Prüfregel „Handfläche < 0“ (Liste D, D-Zielbild).

## S7 Bauweise wie Vorbild (9.12. 09:18/09:19 Berlin, Lord)
Straßen werden wie in 7 Days aus dem Gelände mit Textur erzeugt, keine eigenen 3D-Modelle. Allgemein: Der technische Aufbau jeder Sache folgt dem 7-Days-Vorbild und dem Master (Gelände/Splat, Blöcke, Prefabs aus Blöcken). Die QS prüft das selbst bei jeder Abgabe (Prüfliste V) und lässt Abweichungen anpassen.
- S6 Ergänzung (Lord 9.12. 08:53Z zur Probe „Arme 1:1“, über Regie): „sieht gut aus“, aber mehr Hände/Arme im Bild als in 7 Days, wie bei der Pistole auf den KI-Zielbildern. Daraus: 7DtD-Griffe und Bahnen 1:1 als Basis; Hände in Ruhe und beim Ausholen weiter im Bild (D-Zielbild 35–45 % über Unterkante); Axt und Vorschlaghammer beidhändig; Maßstab-Auflagen (Auge 1,66, Waffen 1:1, FOV 55°, Hand 0,18–0,20 m, Blick nach unten ohne Bruch).

## S8 Merge nach Ober-QS-Endfreigabe ohne Push-Ja (Lord 9.12. 11:22 Berlin: „2 und 3 bitte“ auf den Vorschlag des Koordinators)
- Stände mit ENDFREIGABE Ober-QS gehen ohne Lords Push-Ja auf main; der Spiel-Thread mergt direkt, Lord wird nur informiert. Die Endfreigabe der Ober-QS ist damit das letzte Tor.
- Endfreigabe gilt nur für den genannten Commit. Merge-Prüfung bleibt Pflicht: merge-tree (first-parent) gegen den freigegebenen Commit, kein Beifang; Abweichung = Revert.
- Ausdrückliche Abnahmen durch Lord selbst bleiben bestehen (z. B. Musterhaus: Merge erst nach Lords Abnahme). Löschen von Discord-Nachrichten und andere nicht rückholbare Schritte außerhalb des Repos brauchen weiter Lords eigenes Ja.
- Punkt 3: dauerhafte PC-Erlaubnis für Epic Launcher und Blender in der Claude-App (Lord), ändert keine QS-Regel.

## S9 Weltrand wie 7 Days (Lord 9.12. 10:15 UTC „Klingt gut“ auf Welt-Plan plan_weltrand/PLAN.md)
- Keine Randwand: Gelände läuft in den letzten 256 m flach aus (Böschung ≤1:1, Täler offen nach außen), dahinter Fernkulisse bis zum Horizont, Sichtgrenze über Dunst (ls-gen-3.2; 2.5–3.1 bleiben bit-gleich).
- Strahlungszone 128 m vor dem Rand (gilt in allen Weltversionen, auch alten Ständen mit Randwall): Schaden steigt quadratisch bis 20/s an der harten Grenze, Schub zur Mitte bis 3 m/s (unter Gehgeschwindigkeit), Meldung alle 6 s; harte Grenze (KeepInWorld) 40 m vor dem Rand bleibt.
- Später nach Grundgerüst: Strahlungsanzeige im HUD (UI), Geigerzähler-Klang (Sound), Dunst/Farbstich der Zone (TA).
- S6-Ergänzung (Ober-QS 9.12. 12:00, Folge aus Lord 09:53 „Griffe/Bahnen 7DtD 1:1“): Im Ausholen über Schulter/Kopf darf die geschlossene Faust ihre Innenseite zur Kamera zeigen, wie im 7DtD-Original (Regie misst HK 0,6–0,98 im Clip pur). Bedingung: Faust geschlossen, keine gespreizten Finger, keine Risse/Durchdringung, Waffe bleibt in der Hand (Liste D „D-Ausholen 7DtD“).

## S10 Weltboden ohne sichtbare Wiederholung (Lord 9.12. 13:42/13:44 Berlin, über Asset-Thread)
- Bodentexturen dürfen sich nicht sichtbar wiederholen (kein Kachelmuster, auch nicht aus der Höhe/Ferne).
- Viele verschiedene Bodentexturen sind erwünscht; Übergänge sehr sauber und gründlich über Höhen-/Mischmasken, keine harten Linien.
- Quelle Scans: lordsurvival/assets/texturen/materialien/boden_cc0/ (15 CC0-Böden, Asset-Thread); Shader: TA. Prüfung: Liste E/A – Fernbild und Schrägbild aus Höhe Pflicht, sichtbare Wiederholung oder harte Übergangslinie = P1.

## S11 Möbel im Blockraster des Vorbilds (Lord 9.12. 14:30 Berlin, FESTE REGEL)
- Jedes Möbel und jede Station belegt eine Stellfläche in ganzen Blöcken wie das 7-Days-Vorbild: Doppelbett 2×2 (Lord 14:35 bestätigt Vorbild bed02 statt Beispiel 2×3), Stuhl 1×1, Tisch 1×1 oder 1×3 je nach Tisch; ebenso Badewanne, Schränke, Sessel, Theken usw. Maßgeblich ist die Blockbelegung des Vorbilds (Lords 7DtD-Config, blocks.xml multiBlockDim; Maßstab-Wächter liest nur).
- Das Modell füllt seine Blockfläche stimmig aus (nicht winzig in großer Zelle, nicht über die Zelle hinaus); Lage, Drehen und Kollision rasten auf das Blockraster.
- Asset-Verteiler führt im Katalog je Möbel die Stellfläche B×T(×H) in Blöcken + Vorbildbeleg. Inneneinrichter und POI-Bauer setzen Möbel nur auf ganze Blockzellen.
- Prüfung: Liste M – Stellfläche in Blöcken ≠ Vorbild oder Modell passt nicht in seine Zellen = P1. Gilt auch für schon freigegebene Möbel (Neuprüfung vor Einbau).

## S12 Räume passen zum Haus (Lord 9.12. 14:28 Berlin, über Koordinator/POI-Designer, FESTE REGEL)
- „Die Räume sollten sich ans Haus anpassen oder anders herum, so dass es immer Sinn ergibt.“ Ausformulierung BAUANLEITUNG §8: Wohnhaus ab ~8×10 m mit OG → oben ≥2 Schlafzimmer + Bad + Flur (OG als Einraum = P1); Schlafzimmer/Bad nie Durchgangszimmer (P1); jedes Wohn-/Schlafzimmer mit Fenster (P1); Mindestgrößen Schlaf 3×3, Kind 2,5×3, Bad 2×2,5, Flur 1 m (P2). Grundrissbild je Geschoss Pflicht (sonst UNGEPRÜFT).

## S13 Geschosshöhe 4 Blöcke (Lord 9.12. 16:15 Berlin, Karte Option B)
- Wohn-/Kleingebäude: Geschoss zu Geschoss 4 Blöcke = 3 Blöcke lichte Raumhöhe + 1 Block Decke (Platz für Balkenlage, Lampen, Leitungen). Ersetzt EG+3,25 aus MASSSTAB 3.2. Treppen über 4 Blöcke Steigung; Musterhaus, Treppen, Fassaden anpassen. Lord 16:17: gilt ebenso für alle Gebäudearten (Läden, Höfe, Großbauten): Geschosshöhe nach Art und Stil, angelehnt ans Vorbild, mit Decke im Blockraster.
- Lord 16:16 Ergänzung: Geschosshöhe darf je Haus variieren (4 Blöcke = Regelfall, keine starre Pflicht; z.B. 4–5 wie im Vorbild). Innerhalb eines Hauses stimmig (Treppe passt, Fassade/Fenster sauber). Lord 16:16: Geschosshöhe passt zum Stil des Hauses (z.B. Altbau/Villa höher, schlichtes Siedlungshaus niedriger); unpassend zum Stil = P1 (Bildvergleich mit Vorbild).
- Prüfung Liste M: Raum unter 3 Blöcken lichte Höhe in Wohnräumen, Treppe passt nicht zur Geschosshöhe oder unstimmige Geschosse = P1; Variation zwischen Häusern ist erwünscht (S-Vielfalt).

## S14 Kamine und Anbauten verdecken keine Öffnungen (Lord 10.12., FESTE REGEL, BAUANLEITUNG §12)
- Kamine, Schornsteine, Anbauten, Vordächer usw. dürfen keine Fenster, Türen oder Läden verdecken oder anschneiden. Verstoß = P1 (Bau/Welt + Bild-QS, Draufsicht und Fassadenbild). Offen: Musterhaus-Rückgiebel (zurückgestellt, Gameplay-Loop zuerst).

- Lord 10.12. 13:20 (Kamin-Freigabe beanstandet): Abstand jeder Öffnung inkl. Laden zu Kamin/Sockel/Anbau ≥ 1 volle Blockzelle freie Wand; Kamin ohne sichtbar versetzte Stufen (zweistufig = P1). Messwert im Bild Pflicht.

## S15 Vielfalt der Zufallswelt (Lord 10.12., FESTE REGEL)
- Zufallswelt, Landschaft und Gebäude unterscheiden sich sehr stark voneinander (je Seed und innerhalb einer Welt).
- Gebäude dürfen sich wiederholen, gleiche Gebäude aber nicht nah beieinander (Mindestabstand im Generator, Test). Von möglichst vielen Gebäuden möglichst viele Varianten (Fassade, Grundriss, Einrichtung, Zustand).
- Prüfung: 2 Seeds vergleichen (S-Vielfalt); gleiches Gebäude im Sichtbereich/Nachbargrundstück = P1.

## S16 Vorgemerkt für später (Lord 10.12., Roadmap)
- Weltgrößen 6K, 8K, 10K, 12K, 16K wählbar, ohne FPS-Verlust (Liste P gilt je Größe).
- Obstbäume mit Früchten, mit E durchsuchbar; Bäume bleiben fällbar.
- Wasser-Meilenstein Januar: Regen läuft sichtbar von Dächern und Dachrinnen ab; Regentonne unter dem Fallrohr sammelt Wasser, abgekocht = Trinkwasser. Keine echte Fluidsimulation.

## S17 Arbeitsregeln aus der Projekt-Memory (Stand 10.12., gesammelt)
- Rangfolge: Lord > Undead Legacy (Rezepte, Beute, EXP, Skills, UI) > 7 Days > Rest. Master strikt, Abweichung nur auf Lords Wunsch (Ober-QS trägt am selben Tag nach). Optik „wie 7 Days, nur realistischer“, KI-Zielbilder lordsurvival/referenz/optik_ziel/.
- Nur Gratis-Assets, keine Käufe; Lizenzen in docs/LIZENZEN*.md.
- Gebäude nur aus Blöcken, stark ans Vorbild angelehnt, nicht kopiert; Zustände heil/zerstört/völlig zerstört; Grundriss passt zum Haus; Möbel im Blockraster (Doppelbett 2×2); Wandmöbel an Wänden; Zäune geschlossen, nichts schwebt; Tür/Einfahrt zur Straße; Kamine um 1×1-Feuerzelle; Geschoss Regelfall 4 Blöcke (3+1), je Stil variabel; 7-Days-POI-Auswertung = Richtwerte. Kollision nach Form. Straßen = Geländetextur. Welt stark überwuchert, viel Streugut.
- Leistung: 144 echte FPS, Hordennacht ≥100 Zombies mit Zerstörung/Fallen (Standard 64 je Spieler, max 150), keine Ruckler, LOD/Culling für alles, Polygone nur ohne sichtbaren Verlust reduzieren; alles einstellbar (Effekte einzeln in Stufen). PC-Leistungsläufe 1× täglich gebündelt + 3-Uhr-Nachtlauf.
- Ablauf: Endfreigabe nur Ober-QS, danach Merge auf main ohne Push-Ja (S8); Musterhaus/Lord-Abnahmen weiter mit Lords Ja. Vor jedem main-Merge volle Testsuite nach frischem Import (seit 10.12.).
- Discord: jede ENDFREIGABE-Bildrunde sofort an Lords Kanal, Betatest-/Leistungstest-Bilder als „ungeprüft“ gekennzeichnet; nie Referenz-/Fremdspielbilder.
- Token sparen: QS nur bei Abgabe, 2–3 Prüfbilder je Abgabe, Lord-Updates alle 2–3 h gesammelt (Dringendes sofort); Vollgas nur auf Lords Wort mit Endzeit. Lord 10.12. 07:55: vorerst nur Arbeit für den Gameplay-Loop.
- Stand 10.12.: Musterhaus von Lord abgenommen und auf main (#88 + Deko #63); Grundgerüst-Abnahme am PC ab 10.12.

## S18 Gebäude auf ebenem Grundstück mit weicher Böschung (Lord 10.12. 08:20, FESTE REGEL, ersetzt Nachtrag H)
- Jedes Gebäude steht samt Grundstück auf einer ebenen, flachen Fläche; das Gelände passt sich mit einer weichen, natürlichen Böschung an (Höhenunterschied mit Rauschen, keine geraden Stufen, Stützmauer erst ab ca. 1,5 m). Ersetzt Nachtrag H „keine ganzen Lots einebnen“ und das Prüfbild FreeSlabEdges.
- Prüfung (Bau/Welt + Bild-QS): Grundstück eben (≤2 cm), Böschung ohne Kante/Treppenstufen/Klippe, Seitenbild am Hang; harte Kante oder schief stehendes Grundstück = P1. Umsetzung Welt-Designer nach dem Grundgerüst (nächste Generatorversion).
- Lord 10.12. 08:21: gilt für alle Gebäude, Straßen usw.: Fahrbahnen quer eben und sauber geglättet, Gelände daneben natürlich angeböscht, keine Felswände/Stufen an Einschnitten (Altbefund Felswand am Straßeneinschnitt) = P1.

## S19 Nahkampf 7 Days 1:1 (Lord 10.12. 15:01, FESTE REGEL, Lord-Abweichung von Liste D)
Lord: „Warum nicht direkt so? Das war doch so besprochen.“ Der Nahkampf in der Ich-Sicht nutzt die 7DtD-Arm-Clips 1:1 mit den 7DtD-Fingerkurven. Es gibt keine IK, keine eigene Faust (R4b), keine Drehungen und keine Bahn-Neuberechnung. Die Waffe hängt als Kind am rechten Handknochen, mit dem Griffversatz aus dem 7DtD-Prefab bzw. aus Lords Mods. Die Arme passen sich dem 7DtD-Original an (Handform, Fingerlängen, Proportionen), nicht umgekehrt. Kamerapunkt und Sichtfeld kommen aus 7DtD.
Für diese Clips fallen die Liste-D-Grenzen für das Handgelenk weg (Ruhe 25°, Einhand-Schlag 30°, Zweihand-Schlag 45/50°). Stattdessen prüft die QS den Abgleich mit dem 7DtD-Original in derselben Ich-Sicht und mit Lords Zielbildern vom 10.12. (referenz/griffe_ziel_lord_10-12/, nie an Discord). Sichtbare Abweichung = P1. Der Daumen liegt über Zeige- und Mittelfinger. Faust offen oder Waffe neben der Hand bleibt P1. Ein PC-Release-Bild ist Pflicht.
Lizenz: Die 7DtD-Clips und ein 7DtD-Armnetz als Zwischenschritt sind ROT. Sie gehören in LIZENZEN.md und sind nur privat erlaubt. PR #92 ist damit verworfen.
Lord 10.12. 15:34 (Karte): Wo das 7DtD-Original selbst vom Zielbild abweicht, bleibt es wie in 7 Days. Das betrifft die Machete in Ruhe mit offener linker Hand, den Hammer in Ruhe ohne Hand im Bild und den Axt-Schlag mit der Hand am Rand. Die Tests führen diese Fälle als benannte Ausnahme (Clip 1:1 belegt), nie als stilles Grün.
Lord 10.12. 17:12 (Karte): Ausnahme davon: Beim Machetenschlag bleibt die rechte Faust geschlossen um den Griff (nur Fingerkurven übersteuert, Arm/Bahn 1:1). Linke Faust bei Axt/Hammer am Stiel über den 7DtD-Waffenknochen RightWeapon7 (Lord-Reklamation 16:50). Lord 17:35 (Karte): Machete-Schlag 0,35–0,42 Handrolle/Griffsitz leicht nachstellen erlaubt, damit der Griff in der Handfläche liegt (Abweichung in cm/Grad nennen, Arm/Bahn sonst 1:1).

## S20 Werkzeug- und Technikentscheidungen (Lord 15.12. 08:52 „Ja, aber alles andere was für uns etwas wäre auch“)
- Physik: Jolt bleibt (in Godot 4.7 eingebaut). Ragdolls nur für die nächsten Zombies mit Obergrenze; Trümmer mit Schlafmodus; die Horde läuft ohne Physikkörper.
- Wegfindung: Horden-Wegfindung als gemeinsames Flussfeld auf dem Blockraster statt Navmesh (Kap. KI/Weg bleibt, Umsetzung Gegner-KI).
- Asset-Pipeline: gltfpack/meshoptimizer (MIT) für Möbel- und POI-GLBs (TA, nach Stufe 6 R2, mit Vorher/Nachher Dreiecke/VRAM/Bild, Eintrag LIZENZEN.md); Impostor für Bäume (seit Stufe 5, Erweiterung Fichten/Rotbuche, Schalter in GRAFIKOPTIONEN); Material Maker als Texturwerkzeug (Block-Bauer).
- VFX: Effekseer nur als Editor; Effekte als Bildfolgen für unser VFX-System, kein Laufzeit-Plugin. Animation: Mixamo-Retarget/IK nur mit Godot-Bordmitteln (Lizenz je Clip in LIZENZEN.md prüfen).
- Abgelehnt: Terrain3D, Voxel Tools (für W7 Höhlen später GDExtension-Probe), Roh-Recast, Motion Matching, eigene Engine. Alles Genannte gratis (MIT/zlib).
- Prüfung: Ober-QS prüft jede Umsetzung nach Liste P (Ragdoll-Obergrenze, Schlafmodus, Flussfeld ≤ Budget, Horde 100+ ohne Physikkörper) und Liste Z (Kapitel+Zitat).

## S20b Werkzeug-Nachtrag (Lord 15.12. 08:54 „Auch was für Fahrzeuge, Animation etc. … absolut alles was uns nutzen kann“)
- Übernommen: Godot-IK (TwoBoneIK3D, FABRIK3D, LookAt, ab 4.6), SpringBoneSimulator3D, Mixamo-Retarget mit Bordmitteln, OpenVAT (Blender, GPL, nur Werkzeug, Ergebnis eigen), Shader-Vorkompilieren (Leistungsprüfer), Asset-Werkzeuge Auto-Kollision/Goblend/Instant Meshes/License Manager (Asset-Verteiler), Godot-AdvancedVehicle als Vorlage (Fahrrad-Thread), Tracy/RenderDoc (Leistungsprüfer), FSR 2 (Endgrafik, als Option).
- Später vorgemerkt: LimboAI (Tiere/Händler/Banditen), Steamworks.NET/GodotSteam (Koop-Lobby; Koop sonst Godot-ENet), Shift Advanced Vehicle Physics (Autos), Verdeckungs-Culling in Städten neu messen, DLSS/XeSS über Streamline, Voxel Tools für W7.
- Abgelehnt: Mesh-Slicer zur Laufzeit, netfox, Beehave, friflo ECS, ProtonScatter/Spatial Gardener, Lua-Modding.
- Prüfung: jede Übernahme mit Lizenzzeile (Liste Z/LIZENZEN.md, Eingaben und Werkzeug getrennt), Messung nach Liste P; GPL-Werkzeuge (OpenVAT) nur als Werkzeug, nie ins Spiel.

## S21 Lampen (Lord 15.12. 09:04, FESTE REGEL)
- Lampenschirme und -gläser sind durchsichtig, leicht verschmutzt (Staub/Fliegenschmutz, kein undurchsichtiges Weiß); im Inneren sind Birne bzw. Röhre, Fassung und Kabel sichtbar. Die Lampen leuchten (Lichtquelle, Hohlraumregel/Fülllicht und Liste P beachten) und brauchen später Strom (Stromsystem vormerken: Leitungen/Generator/Schalter; bis dahin Zustand „Strom an/aus“ als Datenfeld je Lampe, nicht fest verdrahtet).
- Prüfung (Bild-QS + Block/Asset-Prüfung): jede neue Lampe/Leuchte (Decke, Wand, Steh-, Tisch-, Straßen-, Neonröhren) mit Nahbild: Schirm durchscheinend, Birne/Röhre erkennbar, leichter Schmutz, kein weiß ausgebrannter Körper; fehlende Durchsicht/Birne = P1. Leuchten auch im Dunkeln mit Licht prüfen (Lichtkegel, Blendung, Schatten ≥35 %-Regel).
- Umsetzung: Block-Bauer rüstet die bestehenden Leuchten nach; Stromsystem als Vormerkung in der Roadmap (Game Designer).

## S22 Stromsystem aus Undead Legacy, Strom für Tore (Lord 15.12. 09:06, FESTE REGEL, ergänzt S21)
- Das Stromsystem wird aus Undead Legacy übernommen (Rangfolge Lord > UL > 7 Days): Generatoren, Leitungen, Schalter, Verbraucher, für ALLES (Lampen S21, Stationen, Geräte, Tore). Regeln und Werte aus UL, nicht kopieren (eigene Umsetzung, eigene Grafiken, Master 12a „Dateien aus UL nicht übernehmen“).
- Türen und Tore aus Stahl oder sehr dick und schwer funktionieren nur mit Strom: Rolltore, Hallentore, Stahltüren, Tresor-/Bunkertüren. Diese Gebäude-/Blockteile tragen einen Marker „braucht Strom“ (Datenfeld) und lassen sich ohne Strom nicht öffnen/schließen (Notöffnung/Aufbrechen später per Regel). Gewöhnliche Holztüren und leichte Tore bleiben ohne Strom.
- Prüfung: Marker je betroffenem Block/Tor im QS_CHECK der Block-/POI-Abgabe (Zeile Zitat S22), Verhalten im Test (ohne Strom zu, mit Strom auf), Liste P für Leitungsnetz (Flussfeld/Graph, keine Bildkosten). Fehlt der Marker bei Stahl-/Rolltoren neuer Abgaben = P1. Umsetzung des Netzes: Game Designer/Code (Stromsystem), Block-Bauer setzt Marker bei den bestehenden Toren.

- Lord 15.12. 09:06 Ergänzung: Strom gilt auch für Fallen, Geschütztürme und alle Verteidigungsanlagen, die in Undead Legacy Strom brauchen (Marker „braucht Strom“ wie bei Toren; ohne Strom inaktiv). Umsetzung des Stromsystems später auf Lords Wort.

## S23 Geschütztürme (Lord 15.12. 09:07, FESTE REGEL, ergänzt S22)
- Geschütztürme bekommen alle Eigenschaften aus 7 Days: Munitionsinventar (Munition einlegen/entnehmen, Anzeige), Stromanschluss (S22, ohne Strom inaktiv), Einstellungen (Ziele, Reichweite, Feuermodus, Freund/Feind nach 7-Days-Muster), Kamera-Vorschau zum Ausrichten, Besitz/Bedienung, Schaden und Reparatur. Wo Undead Legacy abweicht, hat UL Vorrang (Rangfolge Lord > UL > 7 Days).
- Prüfung: je Eigenschaft ein Test (Munition verbraucht und nachfüllbar, ohne Strom/Munition kein Schuss, Einstellungen wirken, Vorschau-Kamera nur beim Ausrichten, Speichern/Laden), Liste G-Wirkung (Treffer bis Hp/Kill über Spielweg), Liste P (mehrere Türme + Horde 100+). QS_CHECK mit Zitat S23 und 7-Days-/UL-Vergleichsbild der Bedienung. Umsetzung später auf Lords Wort.
