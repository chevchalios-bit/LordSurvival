# Block-Ist-Zahlen (Block-Bauer, Stand 15.12.2026 10:34)

Quelle: `LORDSURVIVAL_BLOCK_MASTERKATALOG.json` (nur aktive Baublöcke/Zäune/Schienen/Bunker, Status nicht zurückgezogen). Erzeugt von `tools/blockbau_istzahlen.py`.
Zählung: **Blöcke** = Katalogeinträge (jede ID). **Basen** = verschiedene Grundblöcke (ID ohne Zustandssuffix, Größe, Variantenbuchstabe). **Zustände je Basis** = Mittelwert. „Dünn“ = Basen mit nur 1 Zustand (Nachrüstziel: mind. 3 Zustände, mind. 3 Geometrievarianten je häufiger Familie).

Gesamt: **743 aktive Blöcke**, 109 zurückgezogen (nicht AAA, durch Eigenbau/Fab ersetzt).

| Familie | Blöcke | Basen | Ø Zustände/Basis | Basen nur 1 Zustand | häufigste Zustände |
|---|---:|---:|---:|---:|---|
| Sonstiges | 120 | 114 | 1.0 | 110 | heil 115, beschaedigt 1, zerbrochen 1, schief 1, offen 1, zerstoert 1 |
| Dach/Fassade/Wand | 99 | 97 | 1.0 | 97 | heil 98, leer 1 |
| Vordach/Stuetzen | 56 | 40 | 1.2 | 32 | heil 47, beschaedigt 5, schief 3, zerbrochen 1 |
| Industrie/Bau | 55 | 52 | 1.0 | 51 | heil 54, umgekippt 1 |
| Theken/Gastro | 50 | 38 | 1.3 | 26 | heil 37, zerbrochen 6, offen 6, rostig 1 |
| Zaun/Mauer | 47 | 45 | 1.0 | 43 | heil 45, schief 1, umgekippt 1 |
| Props/Haushalt | 46 | 43 | 1.0 | 42 | heil 41, rostig 2, umgekippt 1, verbrannt 1, verwittert 1 |
| Schilder/Embleme | 44 | 34 | 1.3 | 27 | heil 34, schief 5, umgekippt 1, beschaedigt 1, leer 1, umgefallen 1 |
| Tankstelle/Werkstatt | 34 | 32 | 1.1 | 31 | heil 28, verwittert 3, aufgebrochen 1, leer 1, rostig 1 |
| Tore/Rolltore | 32 | 17 | 1.2 | 15 | heil 28, verklemmt 2, ausgerissen 1, halboffen 1 |
| Leuchten/Lampen | 30 | 17 | 1.6 | 8 | heil 18, zerbrochen 8, defekt 2, abgehaengt 1, rostig 1 |
| Grabstein/Friedhof | 30 | 9 | 3.3 | 2 | dunkel 7, hell 7, moosig 7, zerstoert 7, heil 2 |
| Fenster/Glas | 27 | 22 | 1.2 | 17 | heil 22, zerbrochen 3, loch 1, offen 1 |
| Tueren | 24 | 22 | 1.1 | 20 | heil 22, offen 2 |
| Strasse/Stadt | 24 | 24 | 1.0 | 24 | heil 24 |
| Kirche | 13 | 13 | 1.0 | 13 | heil 13 |
| Natur/Garten | 8 | 8 | 1.0 | 8 | heil 8 |
| Kurbel/Tor-Technik | 4 | 2 | 2.0 | 0 | heil 2, verbogen 2 |

## Zustände gesamt

| Zustand | Blöcke |
|---|---:|
| heil | 638 |
| zerbrochen | 19 |
| schief | 10 |
| offen | 10 |
| zerstoert | 8 |
| beschaedigt | 7 |
| dunkel | 7 |
| hell | 7 |
| moosig | 7 |
| rostig | 5 |
| umgekippt | 4 |
| verwittert | 4 |
| leer | 3 |
| verklemmt | 2 |
| defekt | 2 |
| verbogen | 2 |
| loch | 1 |
| ausgerissen | 1 |
| halboffen | 1 |
| aufgebrochen | 1 |
| abgehaengt | 1 |
| verbrannt | 1 |
| umgefallen | 1 |
| umgeknickt | 1 |

## Dünne Familien (Nachrüstliste, je Basis nur 1 Zustand), Auszug

- **Sonstiges**: 110 von 114 Basen einzeln, z. B. amboss_staender, amt_buergerschalter, arkade_pfeiler_klinker, arkade_pfeiler_putz, automat_getraenke, bodenluke_holz, bohrmaschine, boombox, brauerei_sudkessel, briefkasten_anlage
- **Dach/Fassade/Wand**: 97 von 97 Basen einzeln, z. B. ablaufrinne_ecke, ablaufrinne_gerade, ablaufrinne_t, abschlussprofil_fassade, amt_aktenschrank_wand, attika_aussenecke, attika_ende_links, attika_ende_rechts, attika_gerade, attika_innenecke
- **Industrie/Bau**: 51 von 52 Basen einzeln, z. B. abbruchhammer, baustellen_geruest, baustellen_schuttrutsche, baustrom_verteiler, beton_anker, betonmischer, bewehrungsschere, bunker_luke_stahl, foerderband_segment, gleis_beton_bogen45
- **Zaun/Mauer**: 43 von 45 Basen einzeln, z. B. bahnuebergang_schranke_2m, bahnuebergang_schranke_3m, bahnuebergang_schranke_4m, betonzaun_sockel_ecke, betonzaun_sockel_ende, betonzaun_sockel_gerade, elektrozaun_pfosten, gelaender_stahl_ecke, gitterrost_steg, jva_gitterwand
- **Props/Haushalt**: 42 von 43 Basen einzeln, z. B. aktenschrank_gruen, bank_dorf, boiler_alt, eimer_holz, einkaufskorb, elektroherd, etagenbett, farbeimer, gericht_richterbank, herd_alt
- **Vordach/Stuetzen**: 32 von 40 Basen einzeln, z. B. holz_stuetze, kragarm_konsole, markise_ecke, markise_ende, markise_gerade, markise_laden, stahlstuetze_ipe_abgeknickt, stahlstuetze_kopf_gabel, stahlstuetze_kopf_konsole, stahlstuetze_kopf_platte
- **Tankstelle/Werkstatt**: 31 von 32 Basen einzeln, z. B. beton_warnstreifen, brauerei_fasslager, fass_explosiv, fass_rost_stahl, fass_stahl, fassofen, gas_tank_klein, gasflasche, gasflasche_hoch, generator_tragbar
- **Schilder/Embleme**: 27 von 34 Basen einzeln, z. B. aushangkasten, notausgang_schild_leucht, preismast_blank, preisschild_staender, preisstele_blank, pylon_autohaus, pylon_supermarkt, schild_fassade_ausleger_blau, schild_fassade_ausleger_gelb, schild_fassade_ausleger_gruen
