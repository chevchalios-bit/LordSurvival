# Neue BuildingKinds (Vorschlag Planer 15.12., Lord 11:31/11:32: „Ja, auch Kraftwerke etc.“)

Nur am Enum-Ende anhängen, vergibt der POI-Designer. Bis zur Anlage gilt die Ersatzart. Alle Gebäude Vollblock. Strom-Bezug (Stromsystem, Game-Designer-Thread): Kinds mit Netz-Rolle sind markiert **[Strom]**; Lore nennt kein Spiel-Stromnetz, Netz-Rolle ist [Plan].

## A. Aus Lore-Blättern (belegt)
| Neue Art | Ersatzart | Blätter |
|---|---|---|
| Station (Bahnhof, Haltepunkt) | Shop | 18, 56 |
| BusStation | Shelter | 55 |
| Amt (Landratsamt, Ordnungsamt, Bürgeramt) | CityBlock | 27, 55 |
| Court (Amtsgericht) | CityBlock | 70 |
| Kino / Stadthalle | Shop | 31 |
| Hotel | CityBlock | 39, 62 (62 = Inn) |
| Campsite | Hut | 40, 64 |
| Mine (Bergwerk) | Warehouse | 66 |
| Quarry (Steinbruch, Kalk/Basalt) | Warehouse | 45, 65 |
| WaterWorks (Wasserwerk, Klärwerk) **[Strom]** | Warehouse | 57, 76 |
| PowerPlant (Kraftwerk) **[Strom]** | Warehouse | 58 |
| Substation (Umspannwerk) **[Strom]** | Shed | 58 |
| Airfield (Verkehrslandeplatz) | Warehouse | 75 |
| AmusementPark | CityBlock | 38 |
| Pool (Freibad, Therme) | Shed | 39, 63 |
| Stadium / SportsHall | Shed | 74 |
| Office (Büro, Kanzlei, Verlag, Architekten) | Shop | 26, 31, 61 |
| ClubHouse (Vereinsheim, Schützenheim) | Hut | 37 |
| RescueStation (Rettungswache, THR) | FireStation | 52, 53 |
| Broadcast (Radio, TV) **[Strom]** | Shop | 71, 72 |
| Silo (Landhandel, Getreidesilo) | Warehouse | 35, 77 |
| FuelDepot (Brennstoffe, Tanklager) | Warehouse | 35 |
| Chemical (Chemiewerk) | MilitaryBase | 46 |
| Kindergarten | School | 68 |
| PostOffice | Shop | 59 |
| Sawmill (Holzhof) | Warehouse | 41 |
| Quarantine/Collection (Sammelpunkt) | Shelter | 54 |

## B. Großzügige Erweiterung (generische Typen, [Plan], kein Lore-Name erfinden; Bau-Blatt + Fehlliste siehe unten)
| Neue Art | Typ-Merkmal | Variationen |
|---|---|---|
| Factory (Fabrikhalle, Produktion) | Halle 30×18, Sheddach, Schornstein, Kantine | 5 |
| Warehouse2 → LogisticsHub (Lager-/Logistikzentrum) | Rampenreihe, Hochregal | 5 |
| Harbor / Pier (Binnenhafen am Rabenbach) | Kai, Kran, Lagerhalle, Boote | 3 |
| Dam / Pumpwerk **[Strom]** | Staumauer, Turbinenhaus | 3 |
| WindFarm / SolarFarm **[Strom]** | Windrad-Segmente, Panelfeld, Trafostation | 3 |
| HeatingPlant (Heizwerk, Fernwärme) **[Strom]** | Kessel, Schornstein, Kohlelager | 3 |
| Refinery / TankFarm | Tankbehälter, Rohrbrücken | 3 |
| Depot (Bus-/Straßenbahndepot) | Hallen, Waschstraße | 3 |
| Mall2 → Market (Markthalle) | Halle, Stände | 3 |
| Cemetery (Friedhof mit Kapelle) | Kapelle, Gräber, Mauer | 5 |
| Laundry / Utilities | Wäscherei, Müllverbrennung | 2 |
| TrainShed (Lokschuppen, Werkstatt Bahn) | Rundhaus, Drehscheibe | 3 |
| Warehouse Cold (Kühlhaus) | Kühlhalle, Rampen | 2 |
| TelecomTower / DataCenter **[Strom]** | Mast, Rechenzentrum klein | 2 |

## C. Bau-Blatt-Rahmen für Typ-Blätter (B), je 1 Blatt später
Jedes Typ-Blatt: Raumprogramm, Maße (ganzzahlig), Lampen je Raum, Schilder (generischer Name, Lore-neutral), eigene Blöcke (Familien aus FEHLLISTE_FAMILIEN), Fehlliste mit Zuständen/Varianten. Spezialfamilien neu: Turbine/Generator/Trafo (EV-*), Kühlturm, Windrad-Segment (Mast 40 m, Rotor 3 Blätter, Zustände stehend/gebrochen), Solarfeld-Reihe (HW-02), Kai/Poller/Hafenkran, Staumauer-Segment, Wehr-Schütz, Lokschuppen-Rundhaus mit Drehscheibe (BF-05), Fabrikhallen-Shed-Dach, Hochregal, Kühlzellentür, Friedhofsmauer/Kapelle/Grabsteine (5 Formen, Zustände).
**Stromsystem-Hinweis:** Blöcke mit [Strom] erhalten Anschluss-Metadaten (Verbraucher/Erzeuger/Leitung) erst nach Spezifikation des Game Designers; Planer liefert nur die Blockform.

## D. Reihenfolge (Lord 15.12. 11:32)
1. **Früh:** Lagerhallen und Ähnliches: Factory, LogisticsHub (Lager/Logistik), Industriehalle, Kühlhaus, Silo, FuelDepot, Depot, Sawmill; danach Station, Amt, Kraftwerk/Umspannwerk/Wasserwerk [Strom], Hotel, Kino.
2. **Mitte:** Rest aus Teil A und B (Friedhof, Lokschuppen, Wind-/Solarpark, Heizwerk, Staudamm usw.).
3. **Ganz am Ende:** Harbor/Pier (Hafen), eventuell unnötig; erst anlegen, wenn Lord es will.
