# Block-Ist-Zahlen (Block-Bauer, Stand 16.12.2026 01:42)

Quelle: `LORDSURVIVAL_BLOCK_MASTERKATALOG.json` (nur aktive Baublöcke/Zäune/Schienen/Bunker, Status nicht zurückgezogen). Erzeugt von `tools/blockbau_istzahlen.py`.
Zählung: **Blöcke** = Katalogeinträge (jede ID). **Basen** = verschiedene Grundblöcke (ID ohne Zustandssuffix, Größe, Variantenbuchstabe). **Zustände je Basis** = Mittelwert. „Dünn“ = Basen mit nur 1 Zustand (Nachrüstziel: mind. 3 Zustände, mind. 3 Geometrievarianten je häufiger Familie).

Gesamt: **1616 aktive Blöcke**, 0 zurückgezogen (nicht AAA, durch Eigenbau/Fab ersetzt).

| Familie | Blöcke | Basen | Ø Zustände/Basis | Basen nur 1 Zustand | häufigste Zustände |
|---|---:|---:|---:|---:|---|
| Theken/Gastro | 459 | 174 | 2.2 | 27 | heil 161, verwittert 144, beschaedigt 72, offen 66, zerbrochen 12, umgekippt 2 |
| Dach/Fassade/Wand | 290 | 146 | 1.8 | 111 | heil 177, beschaedigt 35, verwittert 35, zerstoert 35, ueberwuchert 7, leer 1 |
| Sonstiges | 181 | 144 | 1.2 | 128 | heil 146, beschaedigt 7, zerstoert 7, ueberwuchert 6, verwittert 6, umgekippt 4 |
| Tueren | 117 | 67 | 1.7 | 29 | heil 67, verwittert 36, beschaedigt 12, offen 2 |
| Industrie/Bau | 80 | 57 | 1.4 | 51 | heil 59, beschaedigt 5, ueberwuchert 5, verwittert 5, zerstoert 5, umgekippt 1 |
| Props/Haushalt | 67 | 60 | 1.1 | 55 | heil 58, umgekippt 3, rostig 2, verwittert 1, verbrannt 1, aufgebrochen 1 |
| Tankstelle/Werkstatt | 65 | 53 | 1.2 | 44 | heil 50, umgekippt 5, verwittert 3, leer 2, offen 1, aufgebrochen 1 |
| Fenster/Glas | 58 | 31 | 1.8 | 19 | heil 32, beschaedigt 7, verwittert 7, zerstoert 7, zerbrochen 3, offen 1 |
| Vordach/Stuetzen | 56 | 40 | 1.2 | 32 | heil 47, beschaedigt 5, schief 3, zerbrochen 1 |
| Zaun/Mauer | 47 | 45 | 1.0 | 43 | heil 45, schief 1, umgekippt 1 |
| Schilder/Embleme | 44 | 34 | 1.3 | 27 | heil 34, schief 5, leer 1, umgefallen 1, umgekippt 1, beschaedigt 1 |
| Grabstein/Friedhof | 35 | 9 | 3.9 | 2 | heil 7, dunkel 7, hell 7, moosig 7, zerstoert 7 |
| Leuchten/Lampen | 34 | 19 | 1.6 | 8 | heil 20, zerbrochen 10, defekt 2, abgehaengt 1, rostig 1 |
| Tore/Rolltore | 33 | 18 | 1.2 | 16 | heil 29, verklemmt 2, ausgerissen 1, halboffen 1 |
| Strasse/Stadt | 25 | 25 | 1.0 | 25 | heil 25 |
| Kirche | 13 | 13 | 1.0 | 13 | heil 13 |
| Natur/Garten | 8 | 8 | 1.0 | 8 | heil 8 |
| Kurbel/Tor-Technik | 4 | 2 | 2.0 | 0 | heil 2, verbogen 2 |

## Zustände gesamt

| Zustand | Blöcke |
|---|---:|
| heil | 980 |
| verwittert | 237 |
| beschaedigt | 144 |
| offen | 71 |
| zerstoert | 61 |
| zerbrochen | 28 |
| ueberwuchert | 18 |
| umgekippt | 17 |
| schief | 11 |
| dunkel | 7 |
| hell | 7 |
| moosig | 7 |
| leer | 5 |
| rostig | 5 |
| verbogen | 3 |
| verklemmt | 2 |
| aufgebrochen | 2 |
| verbrannt | 2 |
| defekt | 2 |
| loch | 1 |
| ausgerissen | 1 |
| halboffen | 1 |
| abgehaengt | 1 |
| aufgeschlitzt | 1 |
| umgefallen | 1 |
| umgeknickt | 1 |

## Dünne Familien (Nachrüstliste, je Basis nur 1 Zustand), Auszug

- **Sonstiges**: 128 von 144 Basen einzeln, z. B. amboss_staender, amt_buergerschalter, arkade_pfeiler_klinker, arkade_pfeiler_putz, automat_getraenke, automat_getraenke_zerschlagen, automat_kaffee, automat_kaffee_zerschlagen, automat_snack, automat_snack_zerschlagen
- **Dach/Fassade/Wand**: 111 von 146 Basen einzeln, z. B. ablaufrinne_ecke, ablaufrinne_gerade, ablaufrinne_t, abschlussprofil_fassade, amt_aktenschrank_wand, attika_aussenecke, attika_ende_links, attika_ende_rechts, attika_gerade, attika_innenecke
- **Props/Haushalt**: 55 von 60 Basen einzeln, z. B. aktenschrank_gruen, bank_dorf, boiler_alt, eimer_holz, einkaufskorb, eistruhe, elektroherd, etagenbett, farbeimer, gericht_richterbank
- **Industrie/Bau**: 51 von 57 Basen einzeln, z. B. abbruchhammer, baustellen_geruest, baustellen_schuttrutsche, baustrom_verteiler, beton_anker, betonmischer, bewehrungsschere, bunker_luke_stahl, foerderband_segment, gleis_beton_bogen45
- **Tankstelle/Werkstatt**: 44 von 53 Basen einzeln, z. B. beton_warnstreifen, brauerei_fasslager, entlueftungsrohr_tank, entlueftungsrohr_tank_geknickt, fass_explosiv, fass_grau, fass_rost_stahl, fass_stahl, fassofen, gas_tank_klein
- **Zaun/Mauer**: 43 von 45 Basen einzeln, z. B. bahnuebergang_schranke_2m, bahnuebergang_schranke_3m, bahnuebergang_schranke_4m, betonzaun_sockel_ecke, betonzaun_sockel_ende, betonzaun_sockel_gerade, elektrozaun_pfosten, gelaender_stahl_ecke, gitterrost_steg, jva_gitterwand
- **Vordach/Stuetzen**: 32 von 40 Basen einzeln, z. B. holz_stuetze, kragarm_konsole, markise_ecke, markise_ende, markise_gerade, markise_laden, stahlstuetze_ipe_abgeknickt, stahlstuetze_kopf_gabel, stahlstuetze_kopf_konsole, stahlstuetze_kopf_platte
- **Tueren**: 29 von 67 Basen einzeln, z. B. automat_getraenke_umgestuerzt, automat_kaffee_umgestuerzt, automat_snack_umgestuerzt, balkontuer_doppel, balkontuer_glas, boden_falltuer_stahl, bunkertuer_doppel, doppeltuer_laden, glasfassade_showroom_tuer, haustuer_holz

## Marke: je Blockstamm mind. 4 Geometrie-Varianten und 3 Zustände (Lord 15.12.)

Blockstamm = erster Namensteil der Basis-ID (Varianten = verschiedene Basen mit diesem Stamm). Aktuell **293 von 303 Stämmen unter der Marke**.

| Familie | Stämme | davon unter Marke | Beispiele (Stamm: Varianten/Zustände) |
|---|---:|---:|---|
| Sonstiges | 78 | 78 | laufsteg: 1/1, panzerglas: 1/1, jalousie: 1/1, bodenluke: 1/1, klappladen: 1/1 |
| Props/Haushalt | 34 | 32 | gericht: 1/1, aktenschrank: 1/1, boiler: 1/1, eimer: 1/1, einkaufskorb: 1/1 |
| Dach/Fassade/Wand | 26 | 26 | giebelfeld: 1/1, lueftungsklappe: 1/1, wartungsklappe: 1/1, geldautomat: 1/1, studio: 1/1 |
| Tankstelle/Werkstatt | 27 | 26 | tankstelle: 1/1, werkstatt: 1/1, fassofen: 1/1, gas: 1/1, generator: 1/1 |
| Industrie/Bau | 21 | 21 | foerderband: 1/1, notleiter: 1/1, silo: 1/1, stahltreppe: 1/1, baustrom: 1/1 |
| Tueren | 20 | 19 | tresortuer: 1/1, doppeltuer: 1/1, haustuer: 1/1, innentuer: 1/1, sicherheitstuer: 1/1 |
| Leuchten/Lampen | 14 | 13 | haengeleuchte: 1/1, leuchtstofflampe: 1/1, schottleuchte: 1/1, strassenlampe: 1/1, warnleuchte: 1/1 |
| Fenster/Glas | 13 | 12 | fensterladen: 1/1, laden: 1/1, schaufenster: 1/1, scheibenwaescher: 1/1, dachfenster: 1/2 |
| Tore/Rolltore | 11 | 11 | scheunentor: 1/1, schiebetor: 1/1, feuerwehr: 1/1, bunkertor: 1/1, hallentor: 1/2 |
| Zaun/Mauer | 11 | 11 | stacheldrahtrolle: 1/1, scherengitter: 1/1, gitterrost: 1/1, stacheldraht: 1/1, elektrozaun: 1/1 |
| Strasse/Stadt | 11 | 10 | muelltonnenbox: 1/1, bushaltestelle: 1/1, muellcontainer: 1/1, parkschein: 1/1, telefonzelle: 1/1 |
| Theken/Gastro | 12 | 10 | supermarkt: 1/1, backofen: 1/1, barhocker: 1/1, tiefkuehl: 1/1, vitrine: 1/1 |
| Schilder/Embleme | 9 | 9 | aushangkasten: 1/1, notausgang: 1/1, preisschild: 1/1, aufsteller: 1/3, pylon: 2/1 |
| Natur/Garten | 8 | 8 | bildstock: 1/1, blumenkasten: 1/1, hecke: 1/1, heuballen: 1/1, holzstapel: 1/1 |
| Vordach/Stuetzen | 3 | 3 | kragarm: 1/1, markise: 4/1, stahlstuetze: 12/2 |
| Kirche | 2 | 2 | holz: 3/1, kirche: 17/2 |
| Grabstein/Friedhof | 2 | 1 | friedhof: 2/1 |
| Kurbel/Tor-Technik | 1 | 1 | tor: 2/2 |
