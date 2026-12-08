# Nachtrag Master v18 – Kapitel 10g Blutmond und Hordennacht (Ober-QS, 7.12.2026)

Anlass: Lord 7.12. 06:08 „Im Masterdokument sollte alles zum Blutmond/Hordennächten stehen“. Bisher steht in Kapitel 10 nur ein Absatz (Intervall, Warnung, Budget getrennt führen) und in 10c „Blutmond separat budgetieren“. Es fehlen Ablauf, Stärke, Zusammensetzung, Spawnregeln, Zielsuche, Blockzerstörung, Verteidigung, Beute, Schwierigkeit und Leistungsziel.
Vorbild: 7 Days to Die (Ablauf und Einstellungen nach 7daystodie.wiki.gg „Blood Moon Horde“, Stand 1.x). Alle Zahlen sind einstellbare Startwerte in data/blutmond.json. Sie stammen nicht aus dem Original und werden im Beta abgestimmt.

**Änderungsliste (neue Zeile):** 10, 10c und neu 10g: Blutmond und Hordennacht vollständig beschrieben: Rhythmus, Ablauf, Wellen nach Gruppenstufe, Zusammensetzung, Spawnregeln, Zielsuche zur Basis, Blockzerstörung durch Zombies, Fallen und Geschütze, Beute, Schwierigkeit, Koop und Leistungsziel (Lord 7.12.2026).

## 10g Blutmond und Hordennacht · neu in v18

**Rhythmus.** Standard alle 7 Tage, Zufallsfenster ±1 Tag. Der Abstand wird ab der letzten Nacht gezählt und ist deterministisch aus Seed und Tag. Häufigkeit (0 = aus, 1–30 Tage) und Fenster (0–3) sind im Menü „Neues Spiel“ einstellbar. Tod, Laden, spätes Beitreten und Zeitsprung lösen die Nacht weder doppelt aus noch holen sie sie nach.

**Ablauf.** Tag der Nacht: die Tageszahl in der Oberfläche wird ab 8 Uhr rot. Um 18 Uhr kommen Donner und Wetterumschwung, der Himmel färbt sich langsam rot. Um 21 Uhr ist der Himmel tiefrot, Sturm und Nebel. Um 22 Uhr setzt ein richtungsloser Schrei ein, und die erste Welle beginnt. Die Nacht endet um 4 Uhr. Danach wird der Himmel klar, übrige Blutmondzombies werden normale Zombies mit Wahrnehmung nach 10, und eingesetztes Wetter klingt aus. Warnzeit, Beginn und Ende sind einstellbar. Klang nach 12 (Horden-Bus, Schrei, Donner, Wind), Licht nach 04a (rotes Mond- und Himmelslicht, Lesbarkeit der Nacht bleibt erhalten).

**Stärke und Wellen.** Die Gruppenstufe wird beim Beginn festgelegt, aus überlebten Tagen, Kills und Aufträgen. Im Koop gilt die Stufe der Gruppe vor Ort. Jede Nacht hat ein Gesamtbudget und läuft in Wellen. Die nächste Welle beginnt, wenn die laufende auf einen einstellbaren Anteil geschrumpft ist. Die Wellen sind endlich: Wer die letzte Welle räumt, hat Ruhe bis 4 Uhr. Wahlweise gibt es eine endlose letzte Welle. Getrennt geführt werden: Budget der Nacht, gleichzeitig lebende Gegner je Spieler und eine harte Obergrenze für die ganze Welt (Startwerte: Budget 12 + 3 × Stufe bis 400, gleichzeitig 8 + Stufe/2 je Spieler, Obergrenze 64, einstellbar bis mindestens 128). Natürliche Zombies zählen zur Obergrenze. Zähigkeit steigt mit der Stufe.

**Zusammensetzung.** Gegnergruppen je Stufenband als Daten. Früh Schlurfer und Hunde, später mehr Läufer, Wilde (Feral), Verstrahlte (gestärkt), Sondergegner (Spucker, Schreier, Bomber, Schwergewicht) und Flieger (Geier). Feste Anteile je Band, keine reine Zufallsliste. Sondergegner höchstens mit einstellbarem Anteil je Welle.

**Spawnregeln.** Erste Welle und Nachschub erscheinen außerhalb der Sicht, 38–60 m vom Ziel entfernt, auf begehbarem Gelände im Freien. Sie erscheinen nicht in geschlossenen Räumen, nicht in Wasser, nicht in Schutzgebieten der Händler und nicht in fremden Grundstücksschutzzonen. Abgehängte Gegner werden ab 140 m näher neu gesetzt, ohne doppelt zu zählen. Im Koop werden die Gegner je Spieler beziehungsweise je Spielergruppe verteilt. Spieler weit auseinander bekommen getrennte Wellen.

**Zielsuche zur Basis.** Blutmondgegner kennen die Position jedes Spielers, unabhängig von Lautstärke, Wänden oder Tiefe. Die Wegsuche bewertet Blöcke nach Haltbarkeit (Weg des geringsten Widerstands). Wenn kein Laufweg existiert, wählen die Gegner den schwächsten Durchbruch und greifen dort Blöcke an. Sie klettern, springen und stapeln sich nicht durch Wände. Gegner, die nicht vorankommen, wechseln das Ziel auf den nächsten Block oder das nächste Bauteil. Kein Durchqueren geschlossener Wände.

**Blockzerstörung.** Zombies beschädigen Blöcke, Türen, Luken, Fenster und Bauteile nach Material (Haltbarkeit aus 04d). Schaden zeigt sich in den vier Stufen aus 04d. Bauteile verlieren den Halt nach der Statik aus 04. Graben durch Erde und Fels ist langsamer als durch Holz. Sondergegner (Bomber, Schwergewicht, Spucker) verursachen Flächenschaden an Blöcken. Alle Schäden werden gespeichert und im Koop vom Server verwaltet.

**Fallen und Geschütze.** Verteidigung aus 08 und Strom aus Kapitel „Strom“: Holz- und Eisenstacheln, Stacheldraht, Klingenfalle, Elektrozaun, Pfeilfalle, Flammenfalle, Selbstschussanlagen (Schrot, Automatik) und Minen. Sie nutzen sich ab, brauchen Strom bzw. Munition, und Gegner können sie angreifen. Gegner meiden bekannte Fallen nicht vollständig. Freund-Feind-Regeln im Koop nach Weltregel.

**Beute und Erfahrung.** Blutmondgegner geben normale Erfahrung, Sondergegner mehr. Beutebeutel fallen in der Nacht seltener als am Tag (Schutz vor Beute-Farmen), Wahrscheinlichkeit und Qualität nach Gruppenstufe. Die Werte stehen als Daten bei der Beute (beute.json).

**Schwierigkeit.** Eigene Einstellungen: Häufigkeit, Fenster, Warnzeit, Gegner je Spieler, Obergrenze, Tempo der Blutmondgegner (gehen bis rennen), Zähigkeit. Voreinstellungen je Schwierigkeitsgrad. Wer stirbt, steigt wieder ein, ohne die Nacht neu zu starten.

**Speichern.** Gespeichert werden die nächste Nacht, die laufende Nacht, die Gruppenstufe, das Budget, die erzeugten und getöteten Gegner, die Welle, die Ersatzspawns und die Blockschäden. Laden während der Nacht setzt die Nacht nahtlos fort.

**Leistungsziel (Lord 7.12.).** Eine Hordennacht mit mindestens 100 nahen Gegnern an einer Basis hält 144 echte FPS bei 1440p mit voller Endoptik: p99 ≤ 6,94 ms, 1-%-Low ≥ 144, keine Sekunde unter 144, das längste Bild wird ausgewiesen. Dabei laufen Gebäudezerstörung, Wegsuche zur Basis, animierte Fallen, feuernde Geschütze und Trefferreaktionen. Feste Messstrecke L8 in docs/LEISTUNG.md, CPU-Budget dort mit eigenen Posten für Zerstörung (0,5 ms) und Fallen/Geschütze (0,4 ms). Der Lastfall Obergrenze 128 wird zusätzlich dokumentiert. Ob 10d insgesamt von 143 auf 144 FPS geht, entscheidet Lord.

**Probe.** Erstens dieselbe Nacht allein und zu zweit, zur Halbzeit neu verbinden. Zweitens eine Basis aus Holz, Beton und Stahl: Durchbruch am schwächsten Block, keine Gegner in Wänden, Fallen und Geschütze wirken. Drittens Laden während der Nacht. Viertens 10.000 Nächte ohne Grafik für Budget, Wellen und Zusammensetzung. Fünftens ein Leistungslauf mit 100 und 128 Gegnern.

**Stand Code (7.12.):** BloodMoon.cs hat Rhythmus, Warnung, Budget, Wellen, Gruppenstufe, Ersatzspawns, Speichern und Kenntnis der Spielerposition. Es fehlen Blockzerstörung durch Zombies und Wegsuche nach Haltbarkeit, Fallen und Geschütze, die Zusammensetzung je Stufenband, Sondergegner, roter Himmel und Schrei, die Beuteregel der Nacht und der Leistungslauf mit 100 Gegnern.
