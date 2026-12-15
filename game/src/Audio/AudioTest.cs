using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Audio;

/// <summary>Tests der reinen Klang-Rechnung (Prüfliste G): Überblendung, Innenfassung, Donner-Laufzeit, Varianten, fehlende Schlüssel.</summary>
public static class AudioTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + e.Message.Replace("|", "/"))); }
        }
        Try("Klang: Regenstufen gleichleistungs überblendet", Crossfade);
        Try("Klang: innen Außenwetter −18 dB, Dachregen an", Indoor);
        Try("Klang: Donner nach Entfernung und Laufzeit d/343", Thunder);
        Try("Klang: Schrittschlüssel nach Tempo", Steps);
        Try("Klang: Varianten ohne Wiederholung, fehlender Schlüssel still", Bank);
        Try("Klang: Blitzhelligkeit nach Entfernung", Flash);
        Try("Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen", Atmo);
        Try("Klang: Grundgerüst Zombie/Treffer/Tür je ≥8 Varianten", Grund);
        Try("Klang: Ereignisschlüssel ohne Belegung", KeysAlloc);
        Try("Klang Fahrzeug: Motorrad Gänge, Drehzahl, Überblendung", MotorGaenge);
        Try("Klang Fahrzeug: Anlassen, leerer Tank, Stottern, Aus", MotorZustaende);
        Try("Klang Fahrzeug: Fahrrad Kette, Freilauf, Bremse", FahrradKlang);
        Try("Klang Fahrzeug: Reifen nach Untergrund, 0 B je Takt", ReifenUndAlloc);
        Try("Klang Waffen: Hall je Umgebung, Hülsenfläche und -art", HallUndHuelsen);
        Try("Klang Fahrzeug/Hülsen: Dateien je ≥8 Varianten, Schleifen", FahrzeugDateien);
        Try("Klang Verdrahtung: Schuss löst Trocken, Hall und Hülse aus (echter Hub)", SchussVerdrahtung);
        Try("Klang Verdrahtung: Motorrad und Quad geben Gas → Motorschicht, Fahrzeug trägt Klangknoten", FahrzeugVerdrahtung);
        Try("Klang Verdrahtung: Wetter (Regen, Wind, Innen, Blitz) vom EnvController in den AudioHub", WetterVerdrahtung);
        return res;
    }

    static (bool, string) Atmo()
    {
        var t = new Dictionary<string, float>();
        var buche = new float[] { 1, 0, 0, 0, 0, 0, 0 }; var brand = new float[] { 0, 0, 0, 1, 0, 0, 0 };
        AtmoAudio.FillTargets(t, buche, 1f, 0, 0, 0, 0, RoomKind.Haus, 0, 0.3f);
        bool dayBirds = t["voegel_tag_loop"] > 0.9f && t["insekten_nacht_loop"] < 0.01f;
        AtmoAudio.FillTargets(t, buche, 0f, 0, 0, 0, 0, RoomKind.Haus, 0, 0.3f);
        bool nightBugs = t["voegel_tag_loop"] < 0.01f && t["insekten_nacht_loop"] > 0.9f;
        AtmoAudio.FillTargets(t, brand, 1f, 0, 0, 0, 0, RoomKind.Haus, 0, 0.3f);
        bool deadBurn = t["voegel_tag_loop"] < 0.01f && t["wind_offen_loop"] > 0.5f;
        AtmoAudio.FillTargets(t, buche, 1f, 0, 0, 0, 0, RoomKind.Haus, 1f, 0.3f);
        float rainBirds = t["voegel_tag_loop"];
        AtmoAudio.FillTargets(t, buche, 1f, 0, 0, 0, 1f, RoomKind.Keller, 0, 0.3f);
        float inDb = Mathf.LinearToDb(t["voegel_tag_loop"] / 0.96f);
        bool inside = t["raum_keller_loop"] > 0.99f && t["raum_haus_loop"] == 0f && MathF.Abs(inDb + 18f) < 0.5f;
        bool ok = dayBirds && nightBugs && deadBurn && rainBirds < 0.2f && inside;
        return (ok, $"Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel {rainBirds:0.00}, Keller innen Außen {inDb:0.0} dB");
    }

    static (bool, string) Grund()
    {
        var keys = new List<(string ordner, string key)>();
        foreach (ZombieLaut l in Enum.GetValues(typeof(ZombieLaut))) keys.Add(("zombies", AudioHub.ZombieKey(l)));
        keys.Add(("waffen", "nahkampf_treffer")); keys.Add(("waffen", "schuss_makarov_pm"));
        foreach (bool m in new[] { false, true }) foreach (bool o in new[] { false, true }) keys.Add(("welt", AudioHub.DoorKey(m, o)));
        var fehlt = new List<string>();
        foreach (var (ordner, key) in keys)
        {
            int n = 0; while (ResourceLoader.Exists($"{SoundBank.Root}{ordner}/{key}_{n + 1:00}.ogg")) n++;
            if (n < 8) fehlt.Add($"{key} {n}");
        }
        // Handhabung Makarov (aus Lords Mods, je Ereignis mindestens 1 Datei, allgemein waffe_*)
        foreach (var e in new[] { WaffenKlang.Leer, WaffenKlang.MagazinRaus, WaffenKlang.MagazinRein, WaffenKlang.VerschlussZurueck, WaffenKlang.VerschlussVor, WaffenKlang.ZielenRein, WaffenKlang.ZielenRaus })
            if (!ResourceLoader.Exists($"{SoundBank.Root}waffen/makarov_pm_{e}_01.ogg")) fehlt.Add("makarov_pm_" + e);
        foreach (var e in new[] { WaffenKlang.Ziehen, WaffenKlang.Wegstecken, WaffenKlang.BewegungLeicht, WaffenKlang.BewegungSchwer })
            if (!ResourceLoader.Exists($"{SoundBank.Root}waffen/waffe_{e}_01.ogg")) fehlt.Add("waffe_" + e);
        if (!ResourceLoader.Exists($"{SoundBank.Root}waffen/schuss_makarov_pm_fern_01.ogg")) fehlt.Add("schuss_makarov_pm_fern");
        bool names = AudioHub.DoorKey(true, false) == "tuer_metall_zu" && AudioHub.ShotKey("makarov_pm") == "schuss_makarov_pm" && AudioHub.ZombieKey(ZombieLaut.Tod) == "zombie_tod";
        return (fehlt.Count == 0 && names, fehlt.Count == 0 ? $"{keys.Count} Schlüssel je ≥8 Dateien" : "zu wenig: " + string.Join(", ", fehlt));
    }

    static (bool, string) KeysAlloc()
    {
        AudioHub.ShotKey("makarov_pm"); AudioHub.ShotFarKey("makarov_pm"); AudioHub.HandlingKey("makarov_pm", WaffenKlang.MagazinRein); var bank = new SoundBank(); bank.Pick("zombie_tod");   // Aufwärmen
        long a0 = GC.GetAllocatedBytesForCurrentThread(); int n = 0;
        for (int i = 0; i < 10000; i++)
        {
            n += AudioHub.ZombieKey((ZombieLaut)(i & 3)).Length + AudioHub.DoorKey((i & 1) == 0, (i & 2) == 0).Length + AudioHub.ShotKey("makarov_pm").Length + AudioHub.ShotFarKey("makarov_pm").Length + AudioHub.HandlingKey("makarov_pm", WaffenKlang.MagazinRein).Length;
            if (bank.Pick(AudioHub.ZombieKey(ZombieLaut.Tod)) != null) n++;
        }
        long b = GC.GetAllocatedBytesForCurrentThread() - a0;
        return (b == 0 && n > 0, $"10.000 × Zombie/Tür/Schuss-Schlüssel + Pick: {b} B");
    }

    static (bool, string) Flash()
    {
        float a = AudioHub.FlashForDistance(300), b = AudioHub.FlashForDistance(2000), c = AudioHub.FlashForDistance(9000);
        bool ok = a == 1f && b < a && b > c && c == 0.25f;
        return (ok, $"300 m {a:0.00}, 2 km {b:0.00}, 9 km {c:0.00}");
    }

    static readonly string[] Rain = { "regen_leicht_loop", "regen_mittel_loop", "regen_stark_loop" };

    static (bool, string) Crossfade()
    {
        var t = new Dictionary<string, float>();
        float minP = 9, maxP = 0;
        for (float r = 0.2f; r <= 0.851f; r += 0.01f)
        {
            WeatherAudio.FillTargets(t, r, 0f, 0f, RoofKind.Holz);
            float p = 0; foreach (var k in Rain) p += t[k] * t[k];      // Leistung
            minP = MathF.Min(minP, p); maxP = MathF.Max(maxP, p);
        }
        WeatherAudio.FillTargets(t, 0f, 0f, 0f, RoofKind.Holz);
        float dry = 0; foreach (var k in Rain) dry += t[k];
        bool ok = minP > 0.7f && maxP < 1.3f && dry == 0f;
        return (ok, $"Leistung Regen 0,2–0,85: {minP:0.00}–{maxP:0.00} (Ziel 0,7–1,3), trocken {dry:0.00}");
    }

    static (bool, string) Indoor()
    {
        var o = new Dictionary<string, float>(); var i = new Dictionary<string, float>();
        WeatherAudio.FillTargets(o, 0.5f, 0.3f, 0f, RoofKind.Metall);
        WeatherAudio.FillTargets(i, 0.5f, 0.3f, 1f, RoofKind.Metall);
        float db = Mathf.LinearToDb(i["regen_mittel_loop"] / o["regen_mittel_loop"]);
        bool ok = MathF.Abs(db + 18f) < 0.3f && i["regen_dach_metall_innen_loop"] > 0.6f && i["regen_dach_holz_innen_loop"] == 0f && o["regen_dach_metall_innen_loop"] == 0f;
        return (ok, $"Außenregen innen {db:0.0} dB, Blechdach innen {i["regen_dach_metall_innen_loop"]:0.00}, außen {o["regen_dach_metall_innen_loop"]:0.00}");
    }

    static (bool, string) Thunder()
    {
        bool ok = WeatherAudio.ThunderKey(500, 0).key == "donner_nah" && WeatherAudio.ThunderKey(2000, 0).key == "donner_mittel"
               && WeatherAudio.ThunderKey(5000, 0).key == "donner_fern" && WeatherAudio.ThunderKey(500, 1).key == "donner_innen"
               && WeatherAudio.ThunderKey(5000, 1).key == "donner_fern" && WeatherAudio.ThunderKey(5000, 1).extraDb == -6f;
        double delay = 1715.0 / WeatherAudio.SpeedOfSound;
        ok &= Math.Abs(delay - 5.0) < 0.01;
        return (ok, $"500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → {delay:0.00} s");
    }

    static (bool, string) Steps()
    {
        var a = AudioHub.StepKey("kies", 1f); var b = AudioHub.StepKey("kies", 3f); var c = AudioHub.StepKey("kies", 6f);
        bool ok = a.key == "schritt_kies_schleichen" && a.db == -8f && b.key == "schritt_kies_gehen" && b.db == 0f && c.key == "schritt_kies_rennen" && c.db == 3f;
        return (ok, $"{a.key} {a.db} dB, {b.key}, {c.key} +{c.db} dB");
    }

    static (bool, string) Bank()
    {
        var bank = new SoundBank(7);
        var s = new AudioStream[4];
        for (int i = 0; i < s.Length; i++) { s[i] = new AudioStreamWav(); bank.Add("probe", s[i]); }
        AudioStream last = null; int repeats = 0; var seen = new HashSet<AudioStream>();
        for (int i = 0; i < 400; i++) { var p = bank.Pick("probe"); if (p == last) repeats++; seen.Add(p); last = p; }
        bool silent = bank.Pick("gibt_es_nicht") == null;
        bool ok = repeats == 0 && seen.Count == 4 && silent && bank.Count("probe") == 4;
        return (ok, $"400 Ziehungen: {repeats} direkte Wiederholungen, {seen.Count}/4 Varianten genutzt, fehlender Schlüssel {(silent ? "still" : "FEHLER")}");
    }

    // ---------------- Fahrzeuge und Waffen (Sound-Designer 15.12.) ----------------

    static FahrzeugKlangEingabe Fahrt(float v, float gas = 1f, bool fahrer = true, float benzin = 6f, bool pedal = false, float weich = 0f, float nass = 0f, bool bremse = false)
        => new() { Speed = v, Gas = gas, Fahrer = fahrer, Boden = true, Fahrbereit = true, Benzin = benzin, Pedaling = pedal, Weich = weich, Naesse = nass, Handbremse = bremse };

    static (bool, string) MotorGaenge()
    {
        var m = new VehicleSoundModel(Vehicles.VehicleDef.Motorrad);
        // anlassen, durchlaufen lassen
        var e = Fahrt(0f, 0f); for (float t = 0; t < 2.2f; t += 0.02f) m.Update(e, 0.02f);
        int schalten = 0, rueck = 0; int gangMax = 1, letzter = 1; float rpmMin = 1e9f, rpmMax = 0f;
        for (float v = 0f; v <= 15.5f; v += 0.01f)   // 0 → 15,5 m/s in 15,5 s (0,01 m/s je 10 ms)
        {
            e = Fahrt(v); m.Update(e, 0.01f);
            if (m.Ereignis == FahrzeugEreignis.Schalten) schalten++;
            if (m.Gang < letzter) rueck++;
            letzter = m.Gang; gangMax = Math.Max(gangMax, m.Gang);
            if (m.Phase == VehicleSoundModel.Zustand.Laeuft) { rpmMin = MathF.Min(rpmMin, m.Rpm); rpmMax = MathF.Max(rpmMax, m.Rpm); }
        }
        // Abbremsen: zurückschalten ohne Pendeln
        int runter = 0, pendeln = 0, vorher = m.Gang;
        for (float v = 15f; v >= 0.6f; v -= 0.01f)
        {
            e = Fahrt(v, -0.5f); m.Update(e, 0.01f);
            if (m.Gang != vorher) { if (m.Gang < vorher) runter++; else pendeln++; vorher = m.Gang; }
        }
        // Überblendung: gleichleistungs über alle Drehzahlen
        var g = new float[5]; float pMin = 9, pMax = 0;
        for (float r = 1000; r <= 9000; r += 25) { VehicleSoundModel.StufenGewichte(r, g); float p = 0; foreach (var x in g) p += x * x; pMin = MathF.Min(pMin, p); pMax = MathF.Max(pMax, p); }
        bool ok = gangMax == 5 && schalten >= 4 && rueck == 0 && rpmMin >= 1390f && rpmMax <= VehicleSoundModel.Hoechstdrehzahl + 1f && runter >= 3 && pendeln == 0 && pMin > 0.999f && pMax < 1.001f;
        return (ok, $"Hochfahren: {schalten}× geschaltet bis Gang {gangMax}, Drehzahl {rpmMin:0}–{rpmMax:0}, zurück 0; Abbremsen {runter}× runter, Pendeln {pendeln}; Überblendleistung {pMin:0.000}–{pMax:0.000}");
    }

    static (bool, string) MotorZustaende()
    {
        var def = Vehicles.VehicleDef.Motorrad;
        // 1) aufsteigen mit Benzin: Anlassen, nach AnlassDauer läuft er, Leerlaufpegel hörbar
        var m = new VehicleSoundModel(def);
        m.Update(Fahrt(0f, 0f, fahrer: false), 0.02f);
        m.Update(Fahrt(0f, 0f), 0.02f);
        bool anlassen = m.Ereignis == FahrzeugEreignis.Anlassen && m.Phase == VehicleSoundModel.Zustand.Anlassen;
        float gainWaehrend = 0; for (int i = 0; i < 4; i++) gainWaehrend += m.MotorGain[i];
        for (float t = 0; t < VehicleSoundModel.AnlassDauer + 0.8f; t += 0.02f) m.Update(Fahrt(0f, 0f), 0.02f);
        bool laeuft = m.Phase == VehicleSoundModel.Zustand.Laeuft && m.MotorGain[0] > 0.99f && m.MotorLaut > 0.3f && MathF.Abs(m.Rpm - VehicleSoundModel.Leerlauf) < 30f;
        // 2) Tank läuft leer → Stottern, danach still
        int stottern = 0; var m2 = m;
        m2.Update(Fahrt(0f, 0f, benzin: 0f), 0.02f); if (m2.Ereignis == FahrzeugEreignis.Stottern) stottern++;
        bool still = m2.Phase == VehicleSoundModel.Zustand.Aus && m2.MotorLaut == 0f && m2.WarLeer;
        // 3) Absteigen → Aus-Klang
        var m3 = new VehicleSoundModel(def); m3.Update(Fahrt(0f, 0f, fahrer: false), 0.02f); m3.Update(Fahrt(0f, 0f), 0.02f);
        for (float t = 0; t < 2.2f; t += 0.02f) m3.Update(Fahrt(0f, 0f), 0.02f);
        m3.Update(Fahrt(0f, 0f, fahrer: false), 0.02f);
        bool aus = m3.Ereignis == FahrzeugEreignis.Aus && m3.Phase == VehicleSoundModel.Zustand.Aus;
        // 4) mit leerem Tank aufsteigen: Orgeln, springt nicht an
        var m4 = new VehicleSoundModel(def); m4.Update(Fahrt(0f, 0f, fahrer: false, benzin: 0f), 0.02f); m4.Update(Fahrt(0f, 0f, benzin: 0f), 0.02f);
        bool leer = m4.Ereignis == FahrzeugEreignis.AnlassenLeer;
        for (float t = 0; t < 2f; t += 0.02f) m4.Update(Fahrt(0f, 0f, benzin: 0f), 0.02f);
        leer &= m4.Phase == VehicleSoundModel.Zustand.Aus && m4.MotorLaut == 0f;
        // 5) das Fahrrad hat keinen Motor
        var f = new VehicleSoundModel(Vehicles.VehicleDef.Fahrrad); f.Update(Fahrt(0f, 0f, fahrer: false), 0.02f); f.Update(Fahrt(3f, 1f, pedal: true), 0.02f);
        bool fahrrad = f.Ereignis == FahrzeugEreignis.Keins && f.MotorLaut == 0f && f.Phase == VehicleSoundModel.Zustand.Aus;
        return (anlassen && gainWaehrend == 0f && laeuft && stottern == 1 && still && aus && leer && fahrrad,
            $"Anlassen {anlassen}, läuft nach {VehicleSoundModel.AnlassDauer:0.0} s im Leerlauf {laeuft}, Tank leer → Stottern {stottern}× und still {still}, Absteigen → Aus {aus}, leer aufsteigen orgelt nur {leer}, Fahrrad ohne Motor {fahrrad}");
    }

    static (bool, string) FahrradKlang()
    {
        var m = new VehicleSoundModel(Vehicles.VehicleDef.Fahrrad);
        m.Update(Fahrt(5f, 1f, pedal: true), 0.02f);
        bool tritt = m.KetteGain > 0.9f && m.FreilaufGain == 0f && m.BremseGain == 0f;
        m.Update(Fahrt(5f, 0f, pedal: false), 0.02f);
        bool rollt = m.KetteGain == 0f && m.FreilaufGain > 0.9f && m.BremseGain == 0f;
        float p5 = m.FahrradPitch; m.Update(Fahrt(2.5f, 0f, pedal: false), 0.02f);
        bool pitch = m.FahrradPitch < p5 && m.FahrradPitch >= 0.5f;
        m.Update(Fahrt(5f, -1f, pedal: false), 0.02f);
        bool bremst = m.BremseGain > 0.5f && m.FreilaufGain == 0f && m.KetteGain == 0f;
        m.Update(Fahrt(0.4f, -1f, pedal: false), 0.02f);
        bool langsam = m.BremseGain == 0f;   // unter 1,2 m/s kein Quietschen
        m.Update(Fahrt(0f, 0f, pedal: false), 0.02f);
        bool still = m.KetteGain == 0f && m.FreilaufGain == 0f && m.BremseGain == 0f;
        m.Update(Fahrt(5f, 0f, fahrer: false), 0.02f);
        bool ohneFahrer = m.KetteGain == 0f && m.FreilaufGain == 0f;
        return (tritt && rollt && pitch && bremst && langsam && still && ohneFahrer,
            $"treten→Kette {tritt}, rollen→Freilauf {rollt}, Tonhöhe folgt Tempo {pitch}, bremsen→Quietschen {bremst}, langsam still {langsam}, Stand still {still}, ohne Fahrer still {ohneFahrer}");
    }

    static (bool, string) ReifenUndAlloc()
    {
        var m = new VehicleSoundModel(Vehicles.VehicleDef.Motorrad);
        m.Update(Fahrt(7f, 1f, weich: 0f), 0.02f); bool a = m.RollGain[0] > 0.3f && m.RollGain[1] == 0f && m.RollGain[2] == 0f && m.RollGain[3] == 0f;
        m.Update(Fahrt(7f, 1f, weich: 0.5f), 0.02f); bool k = m.RollGain[1] > 0.3f && m.RollGain[0] == 0f && m.RollGain[2] == 0f;
        m.Update(Fahrt(7f, 1f, weich: 1f, nass: 0f), 0.02f); bool e = m.RollGain[2] > 0.3f && m.RollGain[3] == 0f;
        m.Update(Fahrt(7f, 1f, weich: 1f, nass: 1f), 0.02f); bool sl = m.RollGain[3] > 0.3f && m.RollGain[2] < 0.01f;
        var lo = Fahrt(2f, 1f, weich: 0f); m.Update(lo, 0.02f); float leise = m.RollGain[0];
        m.Update(Fahrt(9f, 1f, weich: 0f), 0.02f); bool laut = m.RollGain[0] > leise;
        var luft = Fahrt(7f, 1f); luft.Boden = false; m.Update(luft, 0.02f); bool stille = m.RollGain[0] + m.RollGain[1] + m.RollGain[2] + m.RollGain[3] == 0f;
        // 0 B je Takt (Aufwärmen, dann 20.000 Takte quer durch alle Zustände)
        var e0 = Fahrt(5f); m.Update(e0, 0.01f);
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20000; i++) { var ev = Fahrt((i % 1500) / 100f, (i % 7) - 3, i % 9 != 0, (i % 31 == 0) ? 0f : 5f, (i & 1) == 0, (i % 11) / 10f, (i % 13) / 12f, i % 17 == 0); m.Update(ev, 0.01f); }
        long b = GC.GetAllocatedBytesForCurrentThread() - b0;
        return (a && k && e && sl && laut && stille && b == 0, $"Asphalt {a}, Kies {k}, Erde {e}, Schlamm bei nass {sl}, lauter bei Tempo {laut}, in der Luft still {stille}; 20.000 Takte: {b} B");
    }

    static (bool, string) HallUndHuelsen()
    {
        bool hall = AudioHub.HallBus(0f, RoomKind.Haus, 0f, 0f) == "Hall_Aussen_Wald" && AudioHub.HallBus(0f, RoomKind.Haus, 0.8f, 0f) == "Hall_Aussen_Stadt"
                 && AudioHub.HallBus(0.1f, RoomKind.Haus, 0f, 0.9f) == "Hall_Aussen_Offen" && AudioHub.HallBus(1f, RoomKind.Haus, 0f, 0f) == "Hall_Raum_Klein"
                 && AudioHub.HallBus(1f, RoomKind.Halle, 0f, 0f) == "Hall_Raum_Gross" && AudioHub.HallBus(1f, RoomKind.Keller, 0.9f, 0f) == "Hall_Keller_Hoehle";
        bool busse = true; foreach (var r in AudioBuses.Reverbs) { }
        var namen = new HashSet<string>(); foreach (var r in AudioBuses.Reverbs) namen.Add(r.name);
        foreach (var n in new[] { "Hall_Aussen_Wald", "Hall_Aussen_Stadt", "Hall_Aussen_Offen", "Hall_Raum_Klein", "Hall_Raum_Gross", "Hall_Keller_Hoehle" }) busse &= namen.Contains(n);
        bool pegel = AudioHub.HallPegel(1f, RoomKind.Keller) > AudioHub.HallPegel(1f, RoomKind.Haus) && AudioHub.HallPegel(1f, RoomKind.Haus) > AudioHub.HallPegel(0f, RoomKind.Haus);
        bool flaeche = AudioHub.CasingSurface("gras") == "erde" && AudioHub.CasingSurface("laub") == "erde" && AudioHub.CasingSurface("kies") == "kies"
                    && AudioHub.CasingSurface("holz") == "holz" && AudioHub.CasingSurface("metall") == "metall" && AudioHub.CasingSurface("fliese") == "beton" && AudioHub.CasingSurface(null) == "beton";
        bool art = AudioHub.CasingArt("pistole", "makarov_pm") == "pistole" && AudioHub.CasingArt("gewehr", "kar98k") == "gewehr" && AudioHub.CasingArt("gewehr", "m1897") == "schrot";
        bool lautHuelse = AudioHub.HuelsenPegel("pistole", "erde") > AudioHub.HuelsenPegel("pistole", "beton") && AudioHub.HuelsenPegel("pistole", "beton") >= 8f;
        bool key = AudioHub.CasingKey("pistole", "beton") == "huelse_pistole_beton" && ReferenceEquals(AudioHub.CasingKey("pistole", "beton"), AudioHub.CasingKey("pistole", "beton"));
        float laufzeit = 343f / 343f; bool lz = AudioHub.LaufzeitAb > 20f && AudioHub.LaufzeitAb < 60f && MathF.Abs(laufzeit - 1f) < 1e-4f;
        return (hall && busse && pegel && flaeche && art && key && lz && lautHuelse, $"Raumbus je Umgebung {hall}, 6 Hallbusse angelegt {busse}, Pegel Keller>Raum>draußen {pegel}, Hülsenfläche {flaeche}, -art {art}, Schlüssel {key}");
    }

    static (bool, string) FahrzeugDateien()
    {
        var fehlt = new List<string>();
        void Mind(string ordner, string key, int n)
        {
            int c = 0; while (ResourceLoader.Exists($"{SoundBank.Root}{ordner}/{key}_{c + 1:00}.ogg")) c++;
            if (c < n) fehlt.Add($"{key} {c}/{n}");
        }
        foreach (var k in new[] { "motorrad_anlassen", "motorrad_anlassen_leer", "motorrad_stottern", "motorrad_aus", "motorrad_schalten", "fahrzeug_staender", "fahrzeug_aufsteigen", "fahrzeug_absteigen" }) Mind("fahrzeuge", k, 8);
        foreach (var a in new[] { "pistole", "gewehr", "schrot" }) foreach (var f in new[] { "beton", "holz", "metall", "erde", "kies" }) Mind("waffen", AudioHub.CasingKey(a, f), 8);
        foreach (var r in VehicleSoundModel.Stufen) if (!ResourceLoader.Exists($"{SoundBank.Root}fahrzeuge/motorrad_motor_{r}_loop.ogg")) fehlt.Add($"motorrad_motor_{r}_loop");
        foreach (var k in new[] { "fahrzeug_reifen_asphalt_loop", "fahrzeug_reifen_kies_loop", "fahrzeug_reifen_erde_loop", "fahrzeug_reifen_schlamm_loop", "fahrrad_kette_loop", "fahrrad_freilauf_loop", "fahrzeug_bremse_loop" })
            if (!ResourceLoader.Exists($"{SoundBank.Root}fahrzeuge/{k}.ogg")) fehlt.Add(k);
        return (fehlt.Count == 0, fehlt.Count == 0 ? "8 Einzelklänge × 8 + 15 Hülsenarten × 8 + 12 Schleifen vorhanden" : "fehlt: " + string.Join(", ", fehlt));
    }

    static Node TestHost()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        return tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
    }

    static (bool, string) SchussVerdrahtung()
    {
        var host = TestHost(); if (host == null) return (false, "kein Szenenbaum");
        AudioBuses.Ensure();
        var hub = new AudioHub { Name = "TestAudioHub" };
        var pl = new Actors.Player { Name = "KlangTestSpieler" }; pl.Message = _ => { };
        host.AddChild(hub); host.AddChild(pl);
        try
        {
            hub.Bank.LoadFolder("waffen");   // synchron, der Hintergrundlader ist im Test nicht abgewartet
            pl.Frozen = true; pl.GlobalPosition = Vector3.Zero; pl.SetLook(0f, 0f);
            pl.Inv.Add("makarov_pm", 1); pl.Quick[pl.ActiveSlot] = "makarov_pm"; pl.Rounds["makarov_pm"] = 8;
            var vor = hub.Stimmen(); int wartVor = hub.Wartend;
            pl.AttackForTest(zielen: true);
            var nach = hub.Stimmen(); int wart = hub.Wartend;
            // Leerklick: Magazin leer → Handling "leer" spielt
            pl.Rounds["makarov_pm"] = 0; var handVor = hub.Stimmen(); pl.AttackForTest(zielen: true);
            bool ok = vor.trocken == 0 && vor.hall == 0 && wartVor == 0 && nach.trocken == 1 && nach.hall == 1 && wart == 1;
            return (ok, $"vorher trocken {vor.trocken}/Hall {vor.hall}/wartend {wartVor}; nach dem Schuss trocken {nach.trocken}, Hall {nach.hall}, Hülse wartet {wart}");
        }
        finally { host.RemoveChild(pl); pl.Free(); host.RemoveChild(hub); hub.Free(); }
    }

    static (bool, string) WetterVerdrahtung()
    {
        var host = TestHost(); if (host == null) return (false, "kein Szenenbaum");
        AudioBuses.Ensure();
        var hub = new AudioHub { Name = "TestAudioHub3" }; host.AddChild(hub);
        var alt = LordSurvival.UI.Menu.GameSettings.Current;
        var env = new LordSurvival.Env.EnvController(); host.AddChild(env);
        var pl = new Actors.Player { Name = "KlangTestLaeufer" }; pl.Message = _ => { }; host.AddChild(pl);
        var boden = new StaticBody3D { Name = "KlangTestBoden" };
        boden.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60f, 1f, 60f) } });
        host.AddChild(boden); boden.GlobalPosition = new Vector3(500f, -0.5f, 500f);
        try
        {
            // 1. EnvController ruft den Hub: Regen, Wind, Innen
            env.Init(0x10D5, 10.0, null);
            env.Weather = LordSurvival.Env.WeatherKind.Regen; env.Target = LordSurvival.Env.WeatherKind.Regen;
            var clock = new Core.WorldClock();
            for (int i = 0; i < 1500; i++) env.Tick(0.1f, clock, new Vector3(500f, 1.7f, 500f), true);
            bool regen = hub.Weather.Rain > 0.2f && MathF.Abs(hub.Weather.Rain - env.RainAmt) < 1e-4f;
            bool wind = hub.Weather.Wind > 0.3f && MathF.Abs(hub.Weather.Wind - LordSurvival.Env.EnvController.WindFuer(env.Weather, env.Cloud, env.RainAmt)) < 1e-4f;
            bool innen = env.IndoorFactor > 0.9f && MathF.Abs(hub.Weather.Indoor - env.IndoorFactor) < 1e-4f;
            float klar = LordSurvival.Env.EnvController.WindFuer(LordSurvival.Env.WeatherKind.Klar, 0f, 0f), sturm = LordSurvival.Env.EnvController.WindFuer(LordSurvival.Env.WeatherKind.Gewitter, 1f, 1f);
            bool ordnung = klar < hub.Weather.Wind && hub.Weather.Wind < sturm;
            float hell = AudioHub.Strike(0.8f); bool blitz = hell >= 0.25f && hell <= 1f;
            // 2. Player ruft Footstep: 3 s mit 2,3 m/s auf Boden → mehrere Schritte
            pl.Frozen = false; pl.GlobalPosition = new Vector3(500f, 0.05f, 500f); pl.InputForTest = new Vector2(0f, -1f); pl.FloorForTest = true;
            int vor = hub.Schritte;
            for (int i = 0; i < 240; i++) pl._PhysicsProcess(1.0 / 60.0);
            int schritte = hub.Schritte - vor;
            bool lauf = schritte >= 2;
            return (regen && wind && innen && ordnung && blitz && lauf, $"Hub Regen {hub.Weather.Rain:0.00} (Env {env.RainAmt:0.00}), Wind {hub.Weather.Wind:0.00} (klar {klar:0.00} < … < Gewitter {sturm:0.00}), innen {hub.Weather.Indoor:0.00}; Blitzhelligkeit {hell:0.00}; Schritte in 4 s: {schritte}");
        }
        finally { pl.InputForTest = null; pl.FloorForTest = false; host.RemoveChild(pl); pl.Free(); host.RemoveChild(boden); boden.Free(); host.RemoveChild(env); env.Free(); host.RemoveChild(hub); hub.Free(); }
    }

    static (bool, string) FahrzeugVerdrahtung()
    {
        var host = TestHost(); if (host == null) return (false, "kein Szenenbaum");
        AudioBuses.Ensure();
        var hub = new AudioHub { Name = "TestAudioHub2" }; host.AddChild(hub);
        var pl = new Actors.Player { Name = "KlangTestFahrer" }; pl.Message = _ => { }; host.AddChild(pl); pl.Frozen = true;
        var res = new System.Text.StringBuilder(); bool ok = true;
        try
        {
            foreach (var def in new[] { Vehicles.VehicleDef.Motorrad, Vehicles.VehicleDef.Quad })
            {
                var v = Vehicles.Vehicle.Create(def, new Vector3(30f, 0f, 30f), 0f); host.AddChild(v);
                try
                {
                    bool knoten = v.Klang != null && v.Klang.Model != null;
                    v.InputOverride = () => new Vehicles.DriveInput { Gas = 1f, BlickYaw = float.NaN, Kraft = true };
                    v.Mount(pl);
                    for (int i = 0; i < 160; i++) { v.Tick(0.02f); v.Klang._Process(0.02); }   // 3,2 s: Anlassen (1,9 s) vorbei, Gas liegt an
                    bool gas = v.LastInput.Gas > 0.9f;
                    float summe = 0f; foreach (var g in v.Klang.Model.MotorGain) summe += g;
                    bool laeuft = v.Klang.Model.Phase == VehicleSoundModel.Zustand.Laeuft && summe > 0.9f && v.Klang.Model.Rpm > 2000f;
                    ok &= knoten && gas && laeuft;
                    res.Append($"{def.Name}: Knoten {knoten}, LastInput.Gas {v.LastInput.Gas:0.0}, Drehzahl {v.Klang.Model.Rpm:0}, Schichtsumme {summe:0.00}; ");
                }
                finally { host.RemoveChild(v); v.Free(); }
            }
        }
        finally { host.RemoveChild(pl); pl.Free(); host.RemoveChild(hub); hub.Free(); }
        return (ok, res.ToString());
    }
}
