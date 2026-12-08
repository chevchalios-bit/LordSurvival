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
}
