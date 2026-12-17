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
