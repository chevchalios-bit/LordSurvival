# Entwurf Master-Nachtrag (für Ober-QS): Strom, Stromtüren, Fallen und Geschütztürme (Lord 15.12.2026)

Vorschlag Nummer: nächste freie S-Nummer nach S23 (Ober-QS vergibt). Ergänzt Kapitel 11 „Netz“, 10g „Fallen und Geschütze“, 08, 01b, 09b und Nachtrag K.

**Lord 15.12.2026 10:04–10:07:** „Lampen brauchen Strom, sonst aus.“ „Stromsystem wie Undead Legacy übernehmen (Generatoren, Leitungen, Verbraucher), für alles.“ „Bestimmte Türen/Tore nur mit Strom – alle aus Stahl oder sehr dick/schwer (Rolltore, Hallentore, Stahltüren).“ „Gilt auch für elektrische Fallen, Geschütztürme etc.“ „Geschütztürme mit allen 7-Days-Eigenschaften (Munitionsinventar, Strom, Einstellungen, Kamera-Vorschau zum Ausrichten usw.).“

**a) Netz wie Undead Legacy.** Erzeuger (Benzingenerator Stufe 1–7, Solar 5 Größen, Windrad 4 Größen), Batterien (Autobatterie, Batterieblock, Speicherschrank), Leitungen als Baum mit einer Eingangsleitung je Gerät (höchstens 14 m, Relais verlängern), Schalter, Relais, Zeitschaltung, Bewegungsmelder, Druckplatte, Stolperdraht. Alle Quellen eines geschlossenen Teilnetzes bilden einen Topf; reicht er nicht, Strom nach Priorität (Türen, Licht/Sensoren, Fallen/Geschütze, Stationen). Generator nur mit Benzin und eingeschaltet, Verbrauch anteilig zur Last. Batterie lädt aus Überschuss und liefert, wenn Erzeuger nicht reichen. Windleistung nach Lords Mod zz_UL_WindStrom (Wind³-Kurve, Sturmabschaltung, Höhenbonus). Werte: `game/data/strom.json` mit UL-Beleg je Eintrag.

**b) Lampen.** Jede Lampe mit `braucht_strom` leuchtet nur eingeschaltet und versorgt; 5 W je Lampe (UL).

**c) Türen und Tore.** Stahl- und Schwertüren/-tore brauchen Strom (5 W, UL ULM_PoweredDoor). Ohne Strom: Handkurbel, wo der Block `strom_fallback: handkurbel` trägt (Rolltore, Hallen-, Schiebe-, Bunkertore, Zugbrücke; Schnittstelle docs/qs/TOR_KURBEL_SCHNITTSTELLE.md), sonst verschlossen. Holz- und Leichttüren ohne Strom. Gilt für Spielerbauten und POIs.

**d) Geschütztürme mit allen 7-Days-Eigenschaften.** Strom, Munitionsinventar mit 3 Fächern und Einrasten, Zielwahl (Selbst, Verbündete, Fremde, Gegner, Tiere), Reichweite und Schwenkbereich, Kamera-Vorschau im Turmfenster zum Ausrichten (Klick ins Bild) mit Kegelanzeige, Schlafen/Aufwachen, Salve, Abkühlen, Streuung, Kopftreffer, Blockschaden, Block darüber sperrt, Haltbarkeit. Typen: MP-, Schrot- und Gatling-Turm (UL), Rezepte am Ballistiktisch Stufe 2 nach UL. Lords eigene Turm-Modelle als Varianten.

**e) Fallen.** Klingenfalle (3 Stufen), Elektrozaun (3 Stufen, Schock mit Lähmung und Immunität, aus unter 50 HP), Stachelplatte, Flammenfalle, Pfeilfalle mit Munition, Druckmine; Holz-/Eisenstacheln und Draht ohne Strom. Abnutzung je Treffer. Haltbarkeit = Block-HP: Gegner greifen Fallen und Geschütztürme genauso an wie jeden anderen Block (Blockschaden nach Material, Wegsuche nach Haltbarkeit, 10g), ohne Sonderbehandlung (Lord 15.12. 13:47).

**f) Leistung.** Posten „Fallen und Geschütze“ 0,40 ms CPU in L8 bleibt; 0 B Belegung je Bild; Kamera-Vorschau kostet nur bei offenem Fenster. Test `StromTest` mit 100 Zombies, 12 Türmen, 40 Fallen.

**g) Großanlagen-POIs.** Kraftwerk, Umspannwerk, Wind-/Solarpark u. a. sind POI-Netze, die über den Auftrag „Strom wiederherstellen“ (09b) Lampen und Stromtüren im Umkreis versorgen. Umsetzung erst nach Lords Ja.

**h) Modelle.** Je Gerät 4–5 Varianten in ≥ 3 Zuständen (Varianten-Regel Lord 15.12. 11:49), AAA.

**Stand Code 15.12.:** `game/src/Power/` (PowerGrid, TurretSystem, TrapSystem, DoorPower, TurretCameraPreview, PowerWorld), Spielstand-Feld `Power`, Test `StromTest` 15/15. Offen: Einbau in Welt/Blöcke, Fenster (UI), Rezepte/Gegenstände, POI-Netze, Release-Messung. Design: docs/STROM_FALLEN_GESCHUETZE.md.
