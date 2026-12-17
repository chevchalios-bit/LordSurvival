# QS_CHECK poi-editor-fix (e3c3b4f71 + dieser Eintrag), 17.12.
- Master-Kapitel: Master v19 S21 „POI-Prefab-Format, Katalog und POI-Editor“, Zitat: „Fest im Spiel (13.12.2026, Lord: „Der sollte fest ins Spiel mit eingebaut werden, mit einem Menü dort zum starten“): Im Hauptmenü öffnet der bisher gesperrte Eintrag „Editoren“ ein Untermenü mit „POI-Editor““. 7 Days: Prefab-Editor als Werkzeug im Spiel; UL: kein Vorbild.
- Änderung: nur `PoiKatalog.cs` – `JsonSerializerOptions` mit `TypeInfoResolver = DefaultJsonTypeInfoResolver` (eine statische Instanz statt zwei Ad-hoc-Optionen). Basis: poi-editor-nachsicherung f0d26b26b, unverändert.
- Ursache: `JsonNode.ToJsonString` mit Optionen ohne TypeInfoResolver wirft im Projekt („must specify a TypeInfoResolver“); betraf `--poi-katalog` und `--poi-pruefen`/Katalog-Test.
- Gegenprobe rot: Nachsicherung ohne Fix, `LS_TEST=PoiPrefabTest`: POI-Katalog und POI-Kommandozeile FEHLER „TypeInfoResolver“. Mit Fix beide grün (2357 Formen, 78 Pläne). Alle 4 Editor-Tests grün (Katalog, Kommandozeile, Export aus 78 Plänen, Editor im Spiel).
- Spielnachweis: Test „POI-Editor: fest im Spiel“ prüft Hauptmenü-Szene, Editor-Szene, Menüeintrag Editoren → POI-Editor, Hauptmenü-Knopf + Esc, Rückkehr sperrt Neustart. Kein Spielbild der Oberfläche in dieser Abgabe (nur Serialisierungsfix, keine Optik).
- Quellenprüfung: Eigenbau nur die Optionsinstanz; vorhandene Systemklasse `DefaultJsonTypeInfoResolver`, keine neue Quelle nötig.
- Release-Export-Beleg: NICHT erbracht, hier keine Export-Vorlagen. Offen für den PC-Lauf (Release-Build, `--poi-katalog`); Reflection-Serialisierung ist durch den Resolver ausdrücklich gesetzt.
- Hash/Enum: unberührt (kein Weltcode).
- Selbstnote: 8/10 (Fix belegt und gegengeprobt; Release-Beleg und Oberflächenbild fehlen). Unter 9 wegen fehlendem Release-Beleg – Abgabe an Code-QS mit offenem Punkt, nicht mit Freigabeanspruch.
