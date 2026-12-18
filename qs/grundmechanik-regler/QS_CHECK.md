# QS_CHECK Grund-Spielmechanik: Überlebensregler verdrahtet (Spiel-Thread Sparmodus, 16.12.)

**A (Anspruch):** Master v19 Kap. 02 „Versorgung/Zustände/Tod“: „Erfahrungsmalus“ beim Tod (Zitat Kap. 02 Tod: „Bettplatz, alternativen Wiedereinstieg, Verlustregeln, Erfahrungsmalus, Rucksackmarker und Wiederaufnahme berücksichtigen“). Die Regler im Einstellungskatalog (`spieleinstellungen.json`) waren für Schaden gegeben/erhalten, Infektion, Gesundheit nach dem Tod nur Attrappen (`eingebaut: false`), Roadmap G5.

**G (Gebaut):**
- `GameRules`: DamageGiven, DamageTaken, InfectionRate, RespawnHealth (vorgerechnet, 0 B je Bild).
- `Survival.Damage` × spielerschaden_erhalten; `Survival.Tick` Infektion × infektion_faktor; `ApplyRespawn` Gesundheit nach wiedereinstieg_gesundheit.
- `Player` Nahkampf und Schuss × spielerschaden_gegeben.
- Neu `PlayerXp.DeathPenalty` + Einstellung `tod_erfahrungsmalus` (0–50 %, **Standard 0 %**, nimmt Prozent der Erfahrung der laufenden Stufe, nie eine Stufe); `Main.Die` wendet es an, Todesbild zeigt „Erfahrungsmalus“ und die echte Wiedereinstiegs-Gesundheit.

**M (Messung/Test):** Test `Regel G5` (GameDesignTest): Standardwerte ändern nichts (10 Schaden → 90, Verlust 0, Wiedereinstieg 60); 200 % Schaden → 80, Infektion ×3, Wiedereinstieg 100, 10 % Malus −1000 von 10000, Stufe bleibt. `SettingsValid` prüft die neue Liste eingebauter Schlüssel. GameDesignTest 45/45 grün (Cloud, `LS_TEST=GameDesignTest`). Volle Suite und Rauchtest: NICHT gelaufen, vor Merge nötig (Spiel-Thread).

**Nachtrag 17.12.:** `tod_verlust` verdrahtet (nichts / alles / alles löschen; Gürtel und Rucksack wirken wie alles, bis es Gürtelgruppen gibt), Standard „alles“ = bisheriges Verhalten; im Test G5 mitgeprüft.

**P (Leistung):** Nur statische Float-Felder und je ein Multiplikator in Tick/Damage; keine Belegung, kein neuer Pfad je Bild. Messung vorher/nachher nicht nötig (kein Rendern, kein neues Objekt); Release-Messung im nächsten PC-Tageslauf.

**V (Vergleich Vorbild):** 7DtD DeathPenalty / DifficultyOptions, UL Infektion. Standardwerte = bisheriges Verhalten (Spielstände und Welt-Hashes unberührt, kein Weltgenerator geändert).

**Master-Abgleich / Annahmen (Lord prüfen):** Höhe des Erfahrungsmalus (Standard 0 %) und das Fallenlassen beim Tod (`tod_verlust`, bleibt unverdrahtet) sind Lords Entscheid. Offen: Spielnachweis im echten Spiel (Liste W) am PC.

**Nachtrag 17.12. (Vorbildwerte):** Quelle /mnt/project-files/spielgefuehl/WERTE_7DTD_SPIELER.md (UL vor 7DtD). Schalter `ausdauer_wie_vorbild` (Sprint netto −3,5/s, Erholung +10/s, Sprung 20, Nahkampf je Waffe: Keule 17, Rohr 16, Machete 12, Axt 18, Vorschlaghammer 30, Spitzhacke 18, Schaufel 16; Axt/Hammer/Hacke/Schaufel sind Vanilla- bzw. Nachbar-Annahmen) und `tod_wie_vorbild` (Schutz 6,5 s, Essen/Wasser min. 90), beide Standard AN, ausschaltbar = altes Verhalten. Schwierigkeitsfaktoren und Erholungspause sind Annahmen (Programmcode, nicht lesbar). `sprint_momentum` Standard aus. Test G5 deckt alles ab; RespawnProtect- und Überlebenstests angepasst. GameDesignTest + RespawnProtect/SurvivalRates/SurvivalSave grün. Cloud-Lauf `LS_TEST=Waffen` rot, weil Modelle/Arme im Cloud-Import fehlen (kein Bezug zur Änderung); volle Suite nach vollständigem Import beim Spiel-Thread.

**Nachtrag 18.12. (Kraftangriff, Standard AUS):** Schalter `kraftangriff`: Rechtsklick mit Nahkampfwaffe in der Hand (statt Gürtel benutzen) = Kraftangriff: Ausdauer ×2, Schaden ×1,5 (ANNAHME), Regenerationspause 0,4–2 s nach Ausdauerstand (UL). Logik in `Actors/PowerAttack.cs` + Test G5; Rig spielt noch den normalen Schlag (`FP_*_FireHeavy` nicht verdrahtet). **PC-Liste (mit BB1 bündeln):** Schalter anmachen, Rechtsklick mit Axt/Keule, prüfen: Ausdauerabzug doppelt, Pause, kein Gürtel-Verbrauch, Schlag sichtbar; danach FireHeavy-Clip anbinden. Nachtrag Parkour: Schalter `rutschen_kosten` = Rutschen 10 Ausdauer/1,2 s Pause, Landerolle 5 Ausdauer/30 % Restschaden, Vault 6 Ausdauer bis 1,15 m.

**Probe Kraftangriff (für Leistungsprüfer/PC):** Env `LS_KRAFTPROBE=1` vor dem Start (Release oder Debug): schaltet „Kraftangriff“ ohne Menü an und schreibt je Kraftangriff eine Zeile `KRAFTPROBE <waffe>: Kosten X (normal Y), Ausdauer danach Z, Pause P s, Schadensfaktor F` ins Log. Ablauf: Spiel starten, Axt oder Keule in die Hand, Rechtsklick (Ausdauer voll, dann bei ~50 %, ~10 %). Soll: Kosten = 2× normal (Axt 36, Keule 34), Pause 0,4 s bei voll, 1,2 s bei 50 %, 2,0 s bei 10 %, Faktor 1,5; im Ego-Bild ist ein normaler Schlag sichtbar (Heavy-Clip offen); Gürtel wird nicht verbraucht. Ohne die Env-Variable bleibt alles aus.
