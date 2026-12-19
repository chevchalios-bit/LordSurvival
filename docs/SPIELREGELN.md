# Spielregeln, Beute und Balance (Game Designer)

Stand 7.12.2026, Rolle Game Designer. Grundlage: Masterdokument v18, Kapitel 02, 05–09, 09a, 09b.
Jede Regel hat eine Kennung (R-…) und einen Test in `game/src/Tests/GameDesignTest.cs` (Bericht: `tests/results/testbericht_M1.md`, Zeilen „Regel R-…“).
Alle Zahlen sind Startwerte für die Balance und werden im Beta-Test angepasst (Master 09a).

## 1. Regeln

| Kennung | Regel | Wo im Code | Test |
|---|---|---|---|
| R-H1 | Jeder handelbare Gegenstand hat einen Grundwert in Tauschmarken. Nie handelbar: Tauschmarken, Auftragsgut, Teichwasser. | `World/Traders.cs` `Trade.Value`, `Trade.NotTradable` | Regel R-H1 |
| R-H2 | Hergestellte Gegenstände ohne festen Grundwert (Bauteile, Bausätze, Ziegel, Mörtel, Betonmischung) bekommen Zutatenwert × 1,15 je Stück. Das billigste Rezept zählt, Zerlegen zählt nicht. | `Trade` (statischer Konstruktor), `Trade.Derived` | Regel R-H2/R-H3 |
| R-H3 | Händler kaufen Herstellbares höchstens zum Herstellwert an. Was nach Ankauf unter 1 Marke fällt, nehmen sie nicht. Zutaten kaufen, herstellen und verkaufen bringt bei keinem Händler und keinem Ruf Gewinn. | `Trade.BuyBase`, `Trade.BuyPrice`, `Trade.Sell` | Regel R-H2/R-H3 |
| R-B1 | Die drei Belohnungen einer Auftragsstufe sind nach Grundwert gleichwertig (±15 % um ihren Mittelwert). Der Mittelwert steigt je Stufe um mindestens 30 %. Dazu kommen 10 + 15 × Stufe Tauschmarken. Niedrige Stufen enthalten ein einfaches Werkzeug (Master 09b). | `World/Quests.cs` `QuestGen.RewardsFor` | Regel R-B1 |
| R-V2 | Abkochen ist Reinigung (Brunnen- und Teichwasser zu Trinkwasser), kein Kochgewinn. | `Actors/Crafting.cs` | – (Herstellungstest) |
| R-V3 | Kochen am Lagerfeuer bringt 0 bis 40 % mehr Nährwert (Hunger + Durst) als die Zutaten. | `Survival.Nutrition`, Rezept `eintopf` | Regel R-V3 |
| R-V4 | Warme Mahlzeit (Eintopf) macht 10 Minuten „satt“: Heilung × 1,5 (Master 02: zeitlich verteilte Nahrungseffekte). | `Survival.WellFedSeconds`, `Player.Use` | Regel R-V4 |
| R-L1 | Beutetabellen nennen nur bekannte Gegenstände mit Grundwert (außer Tauschmarken). | `Inventory.RollLoot` | Regel R-L1 |
| R-L2 | Beute steht als Daten in `game/data/beute.json` (eingebettet), aufgebaut wie Undead Legacy (Ober-QS M4-10): Raum des Generators → Kistenart → Teile mit Wahrscheinlichkeitsvorlage (UL force_prob: sehr selten 5 %, selten 20 %, eher selten 35 %, mittel 50 %, eher oft 63 %, oft 75 %, sicher 100 %) → Beutegruppen (gewichtete Ziehung, verschachtelt) → Gegenstand. Jede Kistenart nennt ihre UL-Entsprechung. Gleicher Samen = gleiche Kiste. | `Actors/LootData.cs` | Regel R-L2 |
| R-L3 | Der Gebäudezustand ändert die Beute: gut erhalten (fluchtartig verlassen) Teil-Wahrscheinlichkeit × 1,3, mehr Vorrat und Arznei; zerstört × 0,9, mehr Werkstoff; völlig zerstört × 0,6, vor allem Werkstoff (UL: kaputte Varianten geben meist Müll). Pflichtfunde bleiben immer. Heute: Häuser ohne Ruine = gut erhalten, Ruinen = zerstört, Bunker = normal. | `beute.json` „zustaende“, `ContainerInfo.State` | Regel R-L3 |
| R-L4 | Kistenarten wie UL loot_containers.xml (19): Küchenschrank, Kühlschrank, Arzneischrank (immer Arznei), Werkzeugkiste, Mülltonne (1–2 Durchgänge, Junk 1–3), Kleiderschrank, Nachttisch, Regal, Vorratsregal, Ladenregal, Kasse, Scheunenkiste, Technikschrank, Laborschrank, Aktenschrank, kleiner Tresor und Waffentresor (Qualität +1, Tresor immer mit Waffe), Polizeiwagen, Zombie-Beutel, Apothekenregal. Gewerbe-Räume (POI-Bauer 2, ls-gen-3.1): `apotheke` (Apothekenregal, Arzneischrank, Kasse), `baeckerei` (Küchenschrank, Vorratsregal, Kasse), `supermarkt` (Ladenregal, Kühlschrank, Regal, Kasse), `autowerkstatt` (Werkzeugkiste, Technikschrank, Mülltonne). Mehl, Hefe, Backwaren, Zucker, Öl, Reifen, Batterie und verdorbene Lebensmittel gibt es noch nicht als Gegenstände; sie kommen mit M4-13/Fahrzeugen. Großbauten (POI-Bauer 3): `feuerwehr` (Feuerwehrspind mit Werkzeug, Sanitätszeug und Schutzkleidung), `schule` (Schreibtisch, Aktenschrank), `schule_labor` (Laborschrank), `krankenhaus` (Arzneischrank, Apothekenregal), `krankenhaus_apotheke` (Endraum: Apothekenregal, Laborschrank). Jeder Raum wählt seine Kistenart fest nach Kistensamen (Küche: Küchenschrank 60 %, Kühlschrank 40 %). Zombie-Beutel: 10 % je Kill (UL entityclasses; Vanilla 4 %), Boss 40 %, Blutmondnacht 3 % (Master 10c: seltener), immer Munition. | `beute.json` „kisten“, „tabellen“, `LootData.KindOf`, `BagDrops`, `Main.DropZombieBag` | Regel R-L4 |
| R-L5 | Beutestufe wirkt wie UL: Einträge mit Tier 1–6 werden mit der UL-Tier-Kurve gewichtet (Tier 1: 10 % bei Beutestufe 0–2, 100 % bei 20–60, danach 5 %; Tier 2 ab 10, Tier 3 ab 49, Tier 4 ab 89, Tier 5 ab 129, Tier 6 ab 169). Fundqualität nach UL qualBaseTemplate: Obergrenze 20 + 10 je 10 Beutestufen (bis 90), Untergrenze steigt mit, umgerechnet auf unsere Stufen 1–6 (je 15 UL-Punkte), Tresore +1. Die Beutestufe gilt beim ersten Öffnen (Spielerstufe, Biom, Bunkerstufe). Heute mit Tier: Vorschlaghammer und Machete (Tier 1); weitere Zuordnung wächst mit den Gegenständen. | `LootData.TierFactor`, `LootData.Quality`, `Containers.Loot(info, lootStage)`, `Main.LootStageAt` | Regel R-L5 |
| R-S1 | Lauftempo: Ducken 1,3 m/s (vorher 2,2), Gehen 4,4 m/s, Sprint 7,2 m/s. Schleichen ist deutlich langsamer und damit eine echte Entscheidung. Mit der Animations-Regie abgestimmt: Der Duckclip läuft bis zu einem schnelleren Clip mit Faktor 1,6. | `Player.CrouchSpeed`, `WalkSpeed`, `SprintSpeed` | Regel R-S1 |
| R-W1 | Woher Waffen kommen (Makarov, 8.12.): Patronen 9×18 in etwa 3–12 % der Kisten (Haus, Schlafzimmer, Keller, Laden, Bunker), die Makarov in 0,2–1,5 % (Schlafzimmer, Bunkerlager, Geheimraum). Händler ab Stufe 2: Patronen 10–30 (70 %), Makarov 15 %, ab Stufe 3 35 %. Zustände: gut erhalten ×1,2, zerstört ×0,7, völlig zerstört ×0,4. | `beute.json` Gruppe „waffen“, `Trade.RollStock` | Regel R-W1/R-W3 |
| R-W2 | Schusswaffen entstehen aus Teilen (Lord 8.12., ausdrücklich Einzelteile statt des UL-Teilesatzes). Teile je Waffenklasse in `game/data/waffenteile.json`: Pistolenrahmen 35, Schlitten 40, Lauf 40, Magazin 20, Schlagbolzen und Federsatz 8 Marken. Der Federsatz ist für alle Schusswaffen gemeinsam und wie in UL nur als Fund oder beim Händler zu haben. Die Makarov wird am **Ballistiktisch** montiert (Teile + 6 Nägel, 45 min, Wissen „Pistolenbau“), Herstellwert 171 ≤ Grundwert 180 (R-H3). Teile liegen in Werkstatt und Bunker, das Magazin auch im Schlafzimmer, beim Händler ab Stufe 2. Die Tabellen „polizei“ und „waffenschrank“ sind vorbereitet. | `Actors/WeaponParts.cs`, `beute.json`, `Trade.RollStock` | Regel R-W2 |
| R-W3 | Rezepte nach Undead Legacy 2.7 (Lord 8.12. 09:00, Dauerregel). Der Ballistiktisch ist eine eigene Station (Bausatz an der Werkbank, Wissen „Grundlagen Schusswaffen“). Patronen (10) = 10 Geschossspitzen + 10 Schießpulver + 10 Hülsen am Ballistiktisch. Schießpulver (5) = 2 Holzkohle + 1 Salpeter + 1 Schwefel an der Chemiestation (Wissen „Schießpulver“). Spitzen (10) bzw. Hülsen (10) = 2 Blei- bzw. Messingschrott + 1 Holzkohle an der Schmiede. Patrone 5 Marken. Abweichung von UL: kein Schmelzofen mit Barren und kein Kohlepulver, solange es diese Stationen nicht gibt. Freischaltung über Forschungsunterlagen statt UL-Forschungsbaum. | `waffenteile.json`, `StationKind.Ballistik` | Regel R-W1/R-W3 |
| R-E1 | Spieleinstellungen stehen als Daten in `game/data/spieleinstellungen.json` (Schlüssel, Name, Kategorie, Typ, Standard, Bereich, Vorbild, eingebaut). Standard = heutiges Spiel bzw. Vorbild 7DtD/UL. Spielerwerte in `user://spieleinstellungen.json`, nur geänderte Schlüssel, auf den Bereich begrenzt. Grafikoptionen stehen nur als Gliederung in der Liste (8 Gruppen, Voreinstellung Hoch), Quelle ist `docs/GRAFIKOPTIONEN.md` des Technical Artist. Seit 0.44 sind 17 weitere eingebaut (Tageslicht, Blutmond an/aus, Hordenzombies, Blutmond-Tempo, Beute neu, Luftabwurf samt Marke, Verlust beim Beenden, Blockschaden ×3, Landanspruch ×2, Aufträge je Tag, Händlerpreise, Stürme, Debug), Schwierigkeit hat den Mechanismus mit offenen Werten, Biom-Gefahren sind offen (`qs/menue-einstellungen/QS_CHECK.md`). Davor waren eingebaut 11 von 37: Erfahrung, Tageslänge, Blutmond-Abstand/-Fenster/-Warnung/-Gegnerzahl, Zombietempo Tag/Nacht, Beutemenge, Hunger, Durst. Die übrigen kommen mit ihrem System. Grafik und Tasten: UI-/TA-Thread. | `Core/GameRules.cs` (Spielregeln; Menü-Einstellungen bleiben `UI/Menu/GameSettings`). „Hordenzombies je Spieler“ steht in der Liste, gebaut von der Gegner-KI (PR #40), `Main.LoadSettings` | Regel R-E1 (3 Tests) |
| R-X1 | Erfahrung und Stufen wie Undead Legacy (progression.xml): Stufe 1→2 braucht 18.473 Erfahrung, jede Stufe × 1,0405, ab Stufe 60 gleichbleibend (≈ 192.000), höchstens Stufe 300, 1 Skillpunkt je Stufe. Alte Spielstände ohne Erfahrung bekommen sie aus den Kills nachgerechnet. | `data/fortschritt.json`, `Actors/Progression.cs` (`PlayerXp`), `SaveData.Xp` | Regel R-X1 |
| R-X2 | Erfahrungsquellen: Zombie 500 (UL/Vanilla „normal“, ≈ 37 Kills bis Stufe 2), Blutmondzombie 500 (Master 10c: normale Erfahrung), Aufträge nach Stufe 1.000/2.500/5.000/7.500/10.000/15.000 (UL quests.xml 1.000–20.000). Alles × Einstellung „Erfahrung“. Herstellen, Abbau, Reparatur und Heilen folgen mit den UL-Tätigkeitsskills. | `Progression.KillXp`, `QuestXp`, `Main.GainXp` | Regel R-X2 |
| R-X3 | Beutestufe (getrennt von der Gegnerstufe, Master 06): Stufe × (1 + Biom-% + Ort-%) + Biom-Plus + Ort-Plus. Biom wie UL: Buchenwald/Aue/Bergwald 0, Brandgebiet +5/+50 %, Tagebau +10/+100 %, Hochgebirge +15/+150 %, Ödland +20/+200 %. Ort-Stufe 1–5: +3…+15 und +5…+25 %. Die Beutetabellen nutzen sie, sobald Einträge Stufen haben (nächster Schritt). | `Progression.LootStage` | Regel R-X3 |
| R-Z1 | Abbauzeiten wie im Vorbild 7 Days (PR #37, Lord 8.12. 08:06), höchstens ±20 % Abweichung: Axt/Holzblock 10,2 s, Vorschlaghammer/Beton 171 s, Spitzhacke/Beton 111 s, Schlagwaffe/Ziegel 155 s. Das passende Werkzeug ist schneller. | `Harvest.BlockDamage`, `BaseBuilder.MatHp` | Regel R-Z1 |
| R-Z2 | Belagerung in der Blutmondnacht, 4 Zombies an einem Block (8 Schaden je 1,25 s): Holz 15–30 s, Beton 2,5–4,3 min, Stahl 5–8,7 min. | `ZombieSim.BlockDamage`, `BlockHitSec` | Regel R-Z2 |
| R-Z3 | Haltbarkeit steigt mit dem Baustoff (Holz < Blech < Ziegel < Beton < Stahl), auch je Tauschmarke. Ein Reparaturteil stellt 50 % her und ist je Trefferpunkt günstiger als ein neuer Block. | `BaseBuilder.MatHp`, `Cost`, `RepairItem`, `Repair` | Regel R-Z3 |
| R-C1 | Grundrezepte nach Undead Legacy, im Grundgerüst vereinfacht (Abschnitt 7): Verband 2 Stoff, Hand, 5 s (UL medicalBandage). Lagerfeuer aus der Hand. Abkochen nur mit Kochtopf. Dosen erwärmen gibt es nicht (UL hat kein Rezept), Konserven isst man direkt. Steht ein entferntes Rezept noch in einer gespeicherten Warteschlange, kommen die bezahlten Zutaten zurück. | `Actors/Crafting.cs`, `Craft.Tick` | Regel R-C1 |

### Nährwerte (eine Quelle: `Survival.Nutrition`)

| Gegenstand | Hunger | Durst | Hinweis |
|---|---|---|---|
| Konserve | +35 | – | |
| Wasserflasche | – | +40 | gibt die leere Flasche zurück |
| Eintopf | +60 | +15 | macht satt (R-V4) |
| Brunnenwasser | – | +30 | Ruhr 33 % |
| Teichwasser | – | +25 | Ruhr 50 % |

### Belohnungswerte je Stufe (Grundwert ohne Marken)

| Stufe | Angebot 1 | Angebot 2 | Angebot 3 |
|---|---|---|---|
| 1 | Vorräte 66 | Verbandszeug 64 | Schaufel 69 |
| 2 | Vorräte 146 | Arznei 153 | Grabwerkzeug 155 |
| 3 | Vorräte 204 | Arznei 228 | Vorschlaghammer 200 |
| 4 | Großer Vorrat 320 | Arzneikoffer 339 | Schweres Werkzeug 315 |
| 5 | Wintervorrat 480 | Lazarettkiste 478 | Werkzeugsatz 477 |
| 6 | Notlager 687 | Feldlazarett 678 | Bautrupp 671 |

## 2. Änderungen in diesem Schritt (7.12.)

1. **Händler:** 27 Gegenstände hatten keinen Grundwert, der Händler nahm z. B. Machete, Eintopf, Bauteile und Bausätze nicht an. Jetzt gelten R-H1 und R-H2. Nägel kosten 1 statt 3 Marken (10 Nägel aus 1 Schrott).
2. **Handelsgewinn geschlossen:** Ein Vorschlaghammer kostete 44 Marken Zutaten und brachte 63 Marken beim Ankauf. Jetzt gilt R-H3 (Ankauf ≈ 23 Marken). Der Händlertest verkauft deshalb bis zu 40 statt 10 Hämmer, um die Ankaufsgrenze zu erreichen.
3. **Belohnungen ausgeglichen:** Ab Stufe 4 war die Arznei-Wahl doppelt so viel wert wie die Vorräte (z. B. Stufe 6: 828 gegen 408), und Stufe 1 „Werkstoff“ war nur halb so viel wert. Jetzt gilt R-B1.
4. **Kochen:** „Konserve erhitzen“ machte aus einer Konserve (35) einen Eintopf (75), das Eintopf-Rezept war dadurch sinnlos. Jetzt: Eintopf aus 2 Konserven und 1 Wasser ergibt 2 Eintöpfe (+36 %), „Konserve mit Wasser erhitzen“ ergibt 1 Eintopf (±0 %).
5. **Satt:** Der Zustand „Satt“ war angelegt, wurde aber nie gesetzt. Jetzt setzt ihn der Eintopf (R-V4).

## 3. Offene Befunde gegen das Masterdokument

| Kennung | Prio | Befund | Master | Nächster Schritt |
|---|---|---|---|---|
| GD-01 | P1 | Teilweise erledigt: Zustände wirken (R-L2, R-L3). Offen: „völlig zerstört“ liefert der Generator noch nicht, keine Beutestufe getrennt von der Gegnerstufe, keine Qualitätsbereiche je Tabelle (Qualität kommt nur aus dem Kistenseed), keine Wiederauffüllung und keine Suchzeit. Räume Wohnen, Halle und Gastraum haben keine eigene Tabelle (Gastraum nutzt Küche). | 06 Beute, Lord 6.12. (Zustände) | Raumtabellen mit Welt-/POI-Thread abstimmen, Beutestufe |
| GD-02 | P1 | Beute ist jetzt Daten (R-L2). Übrige Werte stehen noch im C#-Code verteilt (Inventory, Crafting, Traders, Quests, Player). | 06/08/09 „datengetrieben“ | Datendateien unter `game/data/`, Lader, Gleichheitstest |
| GD-03 | P2 | Zustände Umweltbelastung (Hitze/Kälte) und Rückfall fehlen. | 02 Zustände | nach Wetter-Temperatur (Welt-Designer) |
| GD-04 | P2 | Fortschritt kennt nur drei Wissenseinträge (Schmieden durch Übung, Arznei und Elektrik durch Forschungsunterlagen), keine Erfahrung, keine Stufen, kein Erfahrungsmalus beim Tod. | 07, 02 Tod | Fortschrittsplan als eigener Vorschlag an Lord |
| GD-05 | P2 | Machete und Stahlrohr kommen in keiner Beutetabelle vor. Werkstoffe Nägel, Bretter, Blech, Holzkohle, Lehm, Zement kommen nie als Beute. | 06 Beute | mit GD-01 |
| GD-06 | P2 | Bunker-Krankenstation (≈ 143 Marken je Kiste) ist ergiebiger als Bunker-Lager (≈ 47). Geheimraum ≈ 360. Hauskiste ≈ 24. | 06, 01b | mit GD-01 ausgleichen |

## 4. Abnahmen des Game Designers (Board, Spalte „Abnahme durch“)

Geprüft am 7.12. durch Lesen von Code und Zahlen gegen das Masterdokument und durch die Testberichte, nicht durch Spielen am PC. Die Spielprobe bleibt beim Beta-Tester.
„Abgenommen“ heißt: Regeln und Zahlen passen zum Master. „Mit Auflage“ heißt: Abnahme gilt, der genannte Befund wird als eigener Punkt nachgezogen.

| Board | Ergebnis | Begründung |
|---|---|---|
| M1-05 Versorgung, Zustände, Tod | mit Auflage GD-03, GD-04 | Gesundheit/Ausdauer aktuell und maximal getrennt, Hunger 2 Tage, Durst 1,5 Tage, Blutung, Bruch, Verstauchung, Erschöpfung, Ruhr, Infektion mit Quelle, Restzeit, Stapelregel, Behandlung. Satt jetzt wirksam (R-V4). |
| M1-06 Ortszombies nach Dichte | abgenommen | Zielbereiche exakt nach 10a (Wildnis 5–15 … Innenstadt 200–300). |
| M1-07 Wanderhorden | abgenommen | Klassen 40–79/80–149/150–249/250–400 mit 55/30/12/3 %, Abstand 6–24 Spielstunden nach 10b. |
| M4-01 Herstellung und Wissen | abgenommen | Hand im Rucksack, Bauteile nur an Stationen, Schmiedebestand, Brennstoff. Kochfehler behoben (R-V3). Wissen siehe GD-04. |
| M4-02 Bauen | abgenommen | Kosten je Material steigen Holz < Blech < Beton, Aufwerten und Rückbau stimmig. Bauteile jetzt handelbar (R-H2). |
| M4-03 Versorgung (Infektion, Graben) | abgenommen | Infektion 0→100 % in 30 min, +8 je Biss, Antibiotika −60, ab 50 % weniger Ausdauer. |
| M4-04 Gegenstände und Tod | mit Auflage GD-04 | Qualität 1–6 mit Faktor 0,93–1,30, Verschleiß nach Haltbarkeit, Rucksack an der Todesstelle. Erfahrungsmalus fehlt mangels Erfahrung. |
| M5-01 Händler | abgenommen | Öffnungszeit, Schutzgebiet, Ankaufsgrenze 120 + 80 × Stufe, Bestandswechsel 3 Tage. Grundwerte vervollständigt (R-H1–R-H3). |
| M5-02 Händlerruf und Vermittlung | abgenommen | Rufstufen 0/3/8/15/25, je Stufe 4 %, doppelte Marken bei Händleraufträgen. |
| M5-03 Automaten | abgenommen | 40 % über Grundwert, kein Ankauf, nie aufgefüllt. |
| M5-04 Schatzkarten, Herausforderungen | abgenommen | Karte als seltene Beute in Haus, Schlafzimmer, Keller, Bunker. |
| M5-05 Blutmond | abgenommen | 7 ± 1 Tage, 22–4 Uhr, Budget 12 + 3 × Gruppenstufe, gleichzeitig 8 + Stufe/2 (max. 64). Feinabstimmung im Beta. |
| M2-03 Bunkerstufen 1–3 | mit Auflage GD-06 | Räume mit eigener Beute, Pflichtfund Sicherung vor der Stromsperre. |
| M2-04 Verborgene Zugänge | abgenommen | aus Spielsicht keine Einwände. |
| M2-05 Hinweise | abgenommen | aus Spielsicht keine Einwände. |
| M2-06 Stufe 3 Strom | abgenommen | Sicherung als Pflichtfund vor der Sperre (R-L1 geprüft). |
| M2-10 Stollen | abgenommen | aus Spielsicht keine Einwände. |
| M2-13 Aufträge am Aushang | abgenommen | Belohnungswahl jetzt gleichwertig (R-B1). |
| M2-15 Aufträge an Gebäudearten | abgenommen | Stufen nach 09a exakt (Hütte/Wohnhaus/Raststätte 1, Hof/Scheune 2, Rest 3, Kleinstadt +1, Stadt 4, Kern 6, Ruine +1; Bunker 2/3/5/6), Wächter 3/5/8/12/18/26, Zähigkeit 1/1/1,2/1,4/1,7/2. |
| M2-16 Weitere Auftragsvariationen | abgenommen | Eil- und Kombiaufträge nach 09b. |
| M2-20a Innenräume Teil 2a | mit Auflage GD-01 | Küche, Schlafzimmer, Lager, Werkstatt haben eigene Beute; Wohnen, Laden, Halle, Gastraum noch nicht. |
| M2-20b Keller, Obergeschoss | abgenommen | Kellerbeute eigene Tabelle. |
| M2-21 Bunkerstufen 4 und 5 | mit Auflage GD-06 | Labor, Archiv, Geheimraum mit Forschungsunterlagen; Geheimraum deutlich am ergiebigsten (gewollt). |
| M2-22 Straßennetz | abgenommen | aus Spielsicht keine Einwände. |
| M2-23 Ortsaufbau | abgenommen | aus Spielsicht keine Einwände. |
| M2-26 Gewässer | abgenommen | Teich 50 %, Brunnen 33 % Ruhr, Abkochen mit Kochtopf (R-V2). |
| M2-27a Abbau | abgenommen | Holz je Werkzeug 100/60/35 %, Werkstoff je Material, höchstens 12 je Teil. |
| M2-14, M3-01 … M3-06 | noch nichts abzunehmen | Status „geplant“. |

## 5. Leistung (Prüfliste P)

Beute wird nur beim ersten Öffnen einer Kiste gewürfelt, nie je Bild. Messung am 7.12. in der Cloud (Release, .NET 8, 200.000 Kisten über 6 Tabellen und alle Zustände):

| Stand | Zeit je Kistenöffnung | Zuweisungen je Kiste |
|---|---|---|
| vorher (61bbb7a, Gruppe per LINQ je Eintrag und Ziehung) | 3,09 µs | 1.937 B |
| nachher (Wörterbuch id → Gruppe, Gewichte je Tabelle und Zustand vorab, Summe einmal) | 0,50 µs | 245 B (Ergebnis-Wörterbuch und Zufallsgenerator) |

Die Würfelfolge ist gleich geblieben, R-L2 vergleicht weiterhin 8.500 Kisten mit der alten Fassung. Die Beutedatei wird einmal beim ersten Zugriff geladen (eingebettete Ressource, keine Dateizugriffe im Spiel).

### R-E1 Einstellungen (8.12.)

Heiße Pfade (Zombie-Jagdtempo je Bild, Hunger/Durst je Schritt, Beute je Fund) lesen nur fünf vorab gerechnete statische Faktoren: eine Multiplikation mehr, keine Wörterbuchsuche, keine Zuweisung. Bei Beutemenge 100 % wird kein zusätzlicher Wurf gemacht, die Würfelfolge bleibt gleich. Die Datei wird einmal beim Start gelesen.

### R-X1–R-X3 Erfahrung (8.12.)

Erfahrung wird nur bei einem Kill oder einer Auftragsabgabe gutgeschrieben, nie je Bild. Die Erfahrungskurve wird einmal als Tabelle mit 301 Einträgen gerechnet (2,4 KB), danach ist jeder Aufstieg ein Feldzugriff ohne Zuweisung.

## 6. Abgleich mit Undead Legacy (Lord 8.12.: Beute, Erfahrung, Skills, Fortschritt wie UL)

Gelesen in UL 2.7 auf Lords PC (nur lesend): progression.xml, Custom/loot_templates.xml, loot_groups.xml, loot_containers.xml, qualityinfo.xml, entityclasses.xml, quests.xml, Custom/recipes_skills.xml, recipes_research.xml.

| Bereich | UL | Bei uns | Stand |
|---|---|---|---|
| Erfahrung, Stufen | 18.473 × 1,0405, Deckel 60, max. 300, 1 Punkt je Stufe | gleich (R-X1) | übernommen |
| Erfahrung je Zombie | normal 500, Feral 800+, Radiated 1.100+ | 500 für alle (nur eine Art) | übernommen, Sonderarten mit der Gegner-KI |
| Beutestufe | Spielerstufe + Biom + POI-Stufe + Skill/Bücher | Spielerstufe, Biom, Bunkerstufe (R-X3, R-L5); Skill/Bücher mit M4-11/12 | übernommen bis auf Spielerboni |
| Beuteaufbau | verschachtelte Gruppen, Wahrscheinlichkeitsvorlagen (5–100 %), Tier 1–6 nach Beutestufe, Qualität 1–90 | gleicher Aufbau (R-L2, R-L5), Qualität auf 6 Stufen umgerechnet | übernommen |
| Kistenarten | eigene Liste je Kiste (Küchenschrank, Kühlschrank, Arzneischrank, Werkzeugkiste, Müll 1–2, Waffentresor Q+1 …) | 19 Kistenarten (R-L4), Raum wählt die Art; Modell bleibt vorerst die Beutekiste | übernommen |
| Zustände | kaputte Varianten mit eigenen Listen (meist Müll) | Zustand ändert Gruppenfaktoren (R-L3) | ähnlich |
| Zombie-Beutel | 10 % je Kill (Boss 40 %) | 10 %, Blutmond 3 % (Master 10c), Platzhalter-Beutel | übernommen |
| Skills | Tätigkeitsskills (31, je 100 Stufen, Learn by Doing), Skillbaum 630 Knoten mit Punkten | Skillpunkte werden gesammelt, noch keine Verwendung | **Abweichung**, nach Grundgerüst |
| Wissen | Bücher (19 Reihen), Forschung an 3 Stationsstufen mit Forschungspunkten | Lesen einer Forschungsakte schaltet ein Wissen frei | **Abweichung**, nach Grundgerüst |
| Beutemenge/Respawn | Spieloptionen von 7DtD | Einstellungen R-E1 | übernommen |
| Waffen aus Teilen | ein Pistolenteilesatz | Einzelteile | Ausnahme auf Lords Wunsch (8.12. 08:55) |

### R-L2–R-L5 Beute nach UL (8.12.)

Gewürfelt wird nur beim ersten Öffnen einer Kiste und beim Tod eines Zombies (Beutel), nie je Bild. Gewichte von Gruppen ohne Tier-Einträge werden je Zustand einmal gerechnet und an der Gruppe gemerkt. Messung in der Cloud (Release, .NET 8, 200.000 Kisten über 16 Räume und alle Zustände, je 3 Läufe):

| Stand | Zeit je Kiste | Zuweisungen je Kiste |
|---|---|---|
| vorher (flache Tabellen, 16984ef4) | 0,79–0,89 µs | 251 B |
| nachher (Raum → Kistenart → Teile → Gruppen) | 0,83–1,07 µs | 232 B |

Der tiefere Aufbau kostet etwa 0,1 µs je Kiste mehr und spart 19 B. Beim Öffnen einer Kiste ist das nicht messbar.

## 7. Abgleich Herstellen mit Undead Legacy (8.12.)

Gelesen auf Lords PC (nur lesend): recipes.xml (ersetzt alle Vanilla-Rezepte), Custom/recipes_research.xml, recipes_upgrades.xml, blocks_terrain.xml, recipes_recycler.xml. UL hat über 900 Rezepte mit vielen Zwischenstoffen. Im Grundgerüst gilt die vereinfachte Fassung: UL-Struktur und UL-Werte, wo wir die Stoffe schon haben. Die volle Kette kommt danach (BOARD M4-13 bis M4-16).

Maßstab: Unsere Werkstoffe sind gröber gestückelt als UL. 1 Schrott entspricht etwa 10 UL-ScrapIron, 1 Holz etwa einem UL-Lumber oder 5 Ästen. Mengen werden deshalb nach Verhältnis übernommen, nicht nach Stückzahl.

| Bereich | UL | Bei uns | Stand |
|---|---|---|---|
| Verband | Hand, 2 Stoff, 5 s | gleich | übernommen |
| Schiene | Hand, 2 Stoff, 4 Äste, 1 Klebeband | Hand, 1 Holz, 1 Stoff | ähnlich; Äste/Klebeband mit M4-13 |
| Lagerfeuer | Hand, 15 Steine, 10 Äste | Hand, 3 Stein, 4 Holz | ähnlich (Maßstab) |
| Abkochen | Lagerfeuer mit Kochtopf | gleich | übernommen |
| Kochen | Eintöpfe mit Kochtopf, meist per Forschung | Eintopf aus Konserven, Kochtopf | ähnlich; Dosen-Erwärmen entfernt |
| Holzkohle | Brennofen, 2 Feuerholz, Forschung | Lagerfeuer, 3 Holz | Abweichung bis Brennofen (M4-14) |
| Erste Station | Zimmerei aus der Hand (Holz, Äste, Harz, Schrott) | Werkbank aus der Hand (Holz, Schrott) | ähnlich |
| Esse/Schmiede | an der Kunsthandwerksbank, mit Barren, Forschung | an der Werkbank aus Stein, Schrott, Brett | Abweichung bis M4-14 |
| Chemie, Betonmischer | Forschung, Werkstoffe aus der Esse; Mischer ungebaut nur als Fund | Bausatz an der Werkbank | Abweichung bis M4-14 |
| Werkzeuge | Start: Steinaxt/-hacke/-schaufel aus der Hand; dann Schrotteisen (Hand), Eisen (Esse, Forschung) | Axt, Hacke, Schaufel, Hammer an der Schmiede | **Abweichung**, Steinwerkzeuge M4-13 |
| Nägel | Zimmerei 1 Schrott → 1, Esse 1 Barren → 20 | Schmiede 1 Schrott → 10 | ähnlich (Maßstab) |
| Bauen | Rahmen per Hammer ausbauen: Holz → Bruchstein → Ziegel → Beton → Stahl, je 5 Einheiten; direkte Rezepte per Forschung | Bauteile je Baustoff an Stationen | **Abweichung**, Ausbau per Hammer M4-15 |
| Verschrotten | Werkzeuge nur im Recycler (Strom, Forschung) | Zerlegen an der Werkbank | Abweichung bis M4-16 |
| Freischaltung | Forschung an Forschungsstation 1–3 | Übung (Schmieden), Forschungsakten | siehe M4-12 |
