# LP-20c Möbel erst in Hausnähe laden (TA, Auftrag Ober-QS 15.12.)

Master v19 Kap. 10e (Speicher/VRAM) und 13d (Ladezeit); Liste P, Regel R (keine Nachladeruckler). Basis main eb7183a0.

## Befund (Cloud, headless, warm)
- Deko lädt in der Stadt nur 7 Szenen (GD.Load je Szene gemessen): zusammen 37 ms. LP-20b kann +3,8 s Ladezeit nicht erklären; „Start→Menü“ berührt Deko gar nicht (Cloud 0,7–1,9 s).
- Ursache der +3,8 s / 5,5 s Menü deshalb UNBELEGT. Verdacht: erster Start nach neuem Export mit +355 MB Dateien (kalter Dateicache/Virenscan) — Bitte LP: 2 Läufe hintereinander, 2. Lauf werten; sonst Logzeilen LADEZEIT beider Läufe an mich.
- VRAM-Rest: Möbel (moebel_muster) 139 Karten = 567 MB liegen komplett im VRAM, weil PoiBlocks jedes Möbel beim Stadtbau lädt. Das ist der größte Einzelposten über dem Ziel.

## Änderung
Der zurückgestellte Nachlader (ta_vorrat/moebel_nachladen_hausnaehe.patch) wird auf main gelegt: PoiBlocks legt je Möbel nur einen Anker an, MoebelNachlader lädt ein Haus ab 55 m (Hintergrund-Thread) und gibt es ab 75 m frei. Innenleben ist ab 40 m ohnehin unsichtbar. Schalter LS_AUS=moebelnachladen (Vergleich).
Dateien: src/Render/MoebelNachlader.cs, src/Tests/MoebelNachladerTest.cs, TestRunner.cs (1 Zeile), PoiBlocks.cs.

## Belege
- Test MoebelNachladen grün (angemeldet 0, fern 0, nah 2, 68 m geladen 1, 88 m Cache 0); LS_TEST-Lauf 22/22.
- Build 0 Fehler. Stadt-Messlauf Cloud läuft mit und ohne Schalter (Welt spielbar 19,6 s / 20,0 s, headless, keine VRAM-Aussage).
- NICHT belegt (nur PC): VRAM Stadt R1, Ladezeit, Nachladeruckler (Regel R: kein Hauptfadenstoß >13,99 ms), Pop-in durch Fenster bei 50–60 m. Bild-QS: Fensterbild 50–60 m vor/nach fehlt noch.

## Nachtrag Code-QS P2 (15.12.)
- Cache-Eintrag nach Abbruch: Verwerfe() nimmt Szenen ohne Nutzer aus dem Cache, wenn ein noch ladendes Haus die Reichweite (>75 m) verlässt. Test „Abbruch räumt Cache“: vorher 1, nachher 0.
- Verdrahtungstest „PoiBlocks“ prüft Anmelden-Aufruf und kein direktes Instantiate. Gegenprobe: PoiBlocks auf Instantiate zurück → FEHLER (23/1), wieder zurück → 24/0.

## Nachtrag 15.12. abends: Spitze >13,99 ms im PC-Stadtlauf (29,3 / 33,5 ms, gc0+physik)
- Vermutete Ursache (nicht am PC belegt): Lade() hat alle Teile eines Hauses in einem Bild instanziiert (Allokationsstoß → gc0) und Entlade() alle Knoten in einem Bild freigegeben.
- Änderung: Aufbau höchstens ~0,8 ms je Bild (Rest im nächsten Bild, Takt dann jedes Bild), Freigabe höchstens 3 Knoten je Bild über Warteschlange; halb aufgebaute Häuser entladen sauber (Zähler je angefangenem Teil).
- Test „Aufbau verteilt“: 60 Teile, nicht blockierend → erster Takt 50 von 60, nach 2 Takten alle da, fern → Cache 0. Suite MoebelNachladen 25/0.
- NICHT belegt (nur PC): ob die 29/33-ms-Bilder damit verschwinden; falls nicht, ist die Ursache der GPU-Upload der Möbeltexturen beim ersten Zeichnen → dann Vorwärmen einzelner Möbelarten im Ladebild. Bitte im Nachtlauf 16.12. mit LS_AUS=moebelnachladen gegenmessen.
- Quellenprüfung: kein Eigenbau, nur Änderung des eigenen Nachladers (Godot ResourceLoader.LoadThreadedRequest ist die vorhandene Quelle).
- Eigenbewertung (Regel 9–10): rein technisch, keine Optikänderung; Wirkung auf die Spitze offen → noch keine 9 belegbar, ehrlich 8 bis zum PC-Beleg.
