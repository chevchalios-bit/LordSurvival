# Block-Ist-Zahlen (Block-Bauer, Stand 15.12.2026 14:48)

Quelle: `LORDSURVIVAL_BLOCK_MASTERKATALOG.json` (nur aktive Baublöcke/Zäune/Schienen/Bunker, Status nicht zurückgezogen). Erzeugt von `tools/blockbau_istzahlen.py`.
Zählung: **Blöcke** = Katalogeinträge (jede ID). **Basen** = verschiedene Grundblöcke (ID ohne Zustandssuffix, Größe, Variantenbuchstabe). **Zustände je Basis** = Mittelwert. „Dünn“ = Basen mit nur 1 Zustand (Nachrüstziel: mind. 3 Zustände, mind. 3 Geometrievarianten je häufiger Familie).

Gesamt: **1249 aktive Blöcke**, 229 zurückgezogen (nicht AAA, durch Eigenbau/Fab ersetzt).

| Familie | Blöcke | Basen | Ø Zustände/Basis | Basen nur 1 Zustand | häufigste Zustände |
|---|---:|---:|---:|---:|---|
| Theken/Gastro | 449 | 167 | 2.2 | 23 | heil 154, verwittert 144, beschaedigt 72, offen 66, zerbrochen 12, rostig 1 |
| Dach/Fassade/Wand | 144 | 106 | 1.3 | 94 | heil 108, beschaedigt 12, verwittert 12, zerstoert 12 |
| Sonstiges | 117 | 112 | 1.0 | 109 | heil 113, beschaedigt 1, zerbrochen 1, offen 1, zerstoert 1 |
| Tueren | 108 | 58 | 1.8 | 20 | heil 58, verwittert 36, beschaedigt 12, offen 2 |
| Vordach/Stuetzen | 56 | 40 | 1.2 | 32 | heil 47, beschaedigt 5, schief 3, zerbrochen 1 |
| Industrie/Bau | 51 | 49 | 1.0 | 49 | heil 51 |
| Props/Haushalt | 43 | 42 | 1.0 | 42 | heil 40, rostig 2, verwittert 1 |
| Fenster/Glas | 39 | 25 | 1.6 | 17 | heil 25, zerbrochen 3, beschaedigt 3, verwittert 3, zerstoert 3, loch 1 |
| Zaun/Mauer | 36 | 36 | 1.0 | 36 | heil 36 |
| Schilder/Embleme | 36 | 29 | 1.2 | 24 | heil 29, schief 4, leer 1, umgefallen 1, umgeknickt 1 |
| Tore/Rolltore | 32 | 17 | 1.2 | 15 | heil 28, verklemmt 2, ausgerissen 1, halboffen 1 |
| Tankstelle/Werkstatt | 31 | 31 | 1.0 | 31 | heil 27, verwittert 3, rostig 1 |
| Grabstein/Friedhof | 30 | 9 | 3.3 | 2 | dunkel 7, hell 7, moosig 7, zerstoert 7, heil 2 |
| Leuchten/Lampen | 28 | 16 | 1.6 | 8 | heil 17, zerbrochen 7, defekt 2, abgehaengt 1, rostig 1 |
| Strasse/Stadt | 24 | 24 | 1.0 | 24 | heil 24 |
| Kirche | 13 | 13 | 1.0 | 13 | heil 13 |
| Natur/Garten | 8 | 8 | 1.0 | 8 | heil 8 |
| Kurbel/Tor-Technik | 4 | 2 | 2.0 | 0 | heil 2, verbogen 2 |

## Zustände gesamt

| Zustand | Blöcke |
|---|---:|
| heil | 782 |
| verwittert | 199 |
| beschaedigt | 105 |
| offen | 70 |
| zerbrochen | 24 |
| zerstoert | 23 |
| schief | 7 |
| dunkel | 7 |
| hell | 7 |
| moosig | 7 |
| rostig | 5 |
| verklemmt | 2 |
| defekt | 2 |
| verbogen | 2 |
| loch | 1 |
| ausgerissen | 1 |
| halboffen | 1 |
| abgehaengt | 1 |
| leer | 1 |
| umgefallen | 1 |
| umgeknickt | 1 |

## Dünne Familien (Nachrüstliste, je Basis nur 1 Zustand), Auszug

- **Sonstiges**: 109 von 112 Basen einzeln, z. B. amboss_staender, amt_buergerschalter, arkade_pfeiler_klinker, arkade_pfeiler_putz, automat_getraenke, bodenluke_holz, bohrmaschine, boombox, brauerei_sudkessel, briefkasten_anlage
- **Dach/Fassade/Wand**: 94 von 106 Basen einzeln, z. B. ablaufrinne_ecke, ablaufrinne_gerade, ablaufrinne_t, abschlussprofil_fassade, amt_aktenschrank_wand, attika_aussenecke, attika_ende_links, attika_ende_rechts, attika_gerade, attika_innenecke
- **Industrie/Bau**: 49 von 49 Basen einzeln, z. B. abbruchhammer, baustellen_geruest, baustellen_schuttrutsche, baustrom_verteiler, beton_anker, betonmischer, bewehrungsschere, bunker_luke_stahl, foerderband_segment, gleis_beton_bogen45
- **Props/Haushalt**: 42 von 42 Basen einzeln, z. B. aktenschrank_gruen, bank_dorf, boiler_alt, eimer_holz, einkaufskorb, elektroherd, etagenbett, farbeimer, gericht_richterbank, herd_alt
- **Zaun/Mauer**: 36 von 36 Basen einzeln, z. B. bahnuebergang_schranke_2m, bahnuebergang_schranke_3m, bahnuebergang_schranke_4m, betonzaun_sockel_ecke, betonzaun_sockel_ende, betonzaun_sockel_gerade, elektrozaun_pfosten, gelaender_stahl_ecke, gitterrost_steg, jva_gitterwand
- **Vordach/Stuetzen**: 32 von 40 Basen einzeln, z. B. holz_stuetze, kragarm_konsole, markise_ecke, markise_ende, markise_gerade, markise_laden, stahlstuetze_ipe_abgeknickt, stahlstuetze_kopf_gabel, stahlstuetze_kopf_konsole, stahlstuetze_kopf_platte
- **Tankstelle/Werkstatt**: 31 von 31 Basen einzeln, z. B. beton_warnstreifen, brauerei_fasslager, fass_explosiv, fass_rost_stahl, fass_stahl, fassofen, gas_tank_klein, gasflasche, gasflasche_hoch, generator_tragbar
- **Schilder/Embleme**: 24 von 29 Basen einzeln, z. B. aushangkasten, notausgang_schild_leucht, preisschild_staender, pylon_autohaus, pylon_supermarkt, schild_fassade_ausleger_blau, schild_fassade_ausleger_gelb, schild_fassade_ausleger_gruen, schild_fassade_ausleger_weiss, schild_fassade_wand_gelb

## Marke: je Blockstamm mind. 4 Geometrie-Varianten und 3 Zustände (Lord 15.12.)

Blockstamm = erster Namensteil der Basis-ID (Varianten = verschiedene Basen mit diesem Stamm). Aktuell **275 von 279 Stämmen unter der Marke**.

| Familie | Stämme | davon unter Marke | Beispiele (Stamm: Varianten/Zustände) |
|---|---:|---:|---|
| Sonstiges | 71 | 71 | laufsteg: 1/1, panzerglas: 1/1, jalousie: 1/1, bodenluke: 1/1, klappladen: 1/1 |
| Props/Haushalt | 31 | 31 | gericht: 1/1, schreibtisch: 1/1, truhe: 1/1, eimer: 1/1, elektroherd: 1/1 |
| Dach/Fassade/Wand | 25 | 25 | giebelfeld: 1/1, lueftungsklappe: 1/1, wartungsklappe: 1/1, geldautomat: 1/1, studio: 1/1 |
| Tankstelle/Werkstatt | 23 | 23 | tankstelle: 1/1, werkstatt: 1/1, fassofen: 1/1, gas: 1/1, generator: 1/1 |
| Industrie/Bau | 20 | 20 | foerderband: 1/1, notleiter: 1/1, silo: 1/1, stahltreppe: 1/1, baustrom: 1/1 |
| Tueren | 17 | 17 | tresortuer: 1/1, doppeltuer: 1/1, haustuer: 1/1, innentuer: 1/1, sicherheitstuer: 1/1 |
| Leuchten/Lampen | 14 | 13 | laterne: 1/1, strassenlampe: 1/1, leuchtstofflampe: 1/1, haengeleuchte: 1/1, schottleuchte: 1/1 |
| Fenster/Glas | 12 | 11 | fensterladen: 1/1, laden: 1/1, schaufenster: 1/1, oberlicht: 1/2, dachfenster: 1/2 |
| Strasse/Stadt | 11 | 11 | muelltonnenbox: 1/1, bushaltestelle: 1/1, muellcontainer: 1/1, parkschein: 1/1, telefonzelle: 1/1 |
| Tore/Rolltore | 11 | 11 | scheunentor: 1/1, schiebetor: 1/1, feuerwehr: 1/1, bunkertor: 1/1, hallentor: 1/2 |
| Zaun/Mauer | 11 | 11 | stacheldrahtrolle: 1/1, scherengitter: 1/1, gitterrost: 1/1, stacheldraht: 1/1, elektrozaun: 1/1 |
| Theken/Gastro | 10 | 9 | supermarkt: 1/1, barhocker: 1/1, backofen: 1/1, diner: 1/1, muelleimer: 1/1 |
| Natur/Garten | 8 | 8 | wachturm: 1/1, bildstock: 1/1, blumenkasten: 1/1, hecke: 1/1, heuballen: 1/1 |
| Schilder/Embleme | 7 | 7 | aushangkasten: 1/1, notausgang: 1/1, preisschild: 1/1, aufsteller: 1/3, pylon: 2/1 |
| Vordach/Stuetzen | 3 | 3 | kragarm: 1/1, markise: 4/1, stahlstuetze: 12/2 |
| Kirche | 2 | 2 | holz: 3/1, kirche: 17/2 |
| Grabstein/Friedhof | 2 | 1 | friedhof: 2/1 |
| Kurbel/Tor-Technik | 1 | 1 | tor: 2/2 |
