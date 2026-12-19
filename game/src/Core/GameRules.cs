using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Core;

/// <summary>
/// Spieleinstellungen als Daten (Lord 8.12.: „Generell sollte alles erdenklich mögliche einstellbar sein“; R-E1 in docs/SPIELREGELN.md).
/// Liste mit Name, Bereich und Standard in game/data/spieleinstellungen.json (eingebettet). Werte des Spielers stehen in
/// user://spieleinstellungen.json und enthalten nur geänderte Schlüssel. Ohne Spielerdatei gilt überall der Standard,
/// und das Spiel verhält sich genau wie vorher (Test R-E1).
/// Heiße Pfade lesen nur die vorab gerechneten Faktoren unten (keine Wörterbuchsuche je Bild).
/// </summary>
public static class GameRules
{
    public sealed class Def
    {
        [JsonPropertyName("schluessel")] public string Key { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("kategorie")] public string Category { get; set; }
        [JsonPropertyName("typ")] public string Type { get; set; }
        [JsonPropertyName("standard")] public JsonElement Default { get; set; }
        [JsonPropertyName("bereich")] public float[] Range { get; set; }
        [JsonPropertyName("optionen")] public string[] Options { get; set; }
        [JsonPropertyName("einheit")] public string Unit { get; set; }
        [JsonPropertyName("eingebaut")] public bool Wired { get; set; }
    }
    public sealed class Graphics
    {
        [JsonPropertyName("quelle")] public string Source { get; set; }
        [JsonPropertyName("standard")] public string Default { get; set; }
        [JsonPropertyName("voreinstellungen")] public string[] Presets { get; set; } = Array.Empty<string>();
        [JsonPropertyName("gruppen")] public string[] Groups { get; set; } = Array.Empty<string>();
    }
    public sealed class DifficultyStep
    {
        [JsonPropertyName("stufe")] public int Step { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        /// <summary>null = Wert aus dem Vorbild noch offen, es gilt Faktor 1 (nichts geraten).</summary>
        [JsonPropertyName("schaden_erhalten")] public float? DamageTaken { get; set; }
        [JsonPropertyName("schaden_gegeben")] public float? DamageGiven { get; set; }
    }
    public sealed class DifficultyTable { [JsonPropertyName("stufen")] public List<DifficultyStep> Steps { get; set; } = new(); }
    public sealed class Doc
    {
        [JsonPropertyName("schwierigkeit_stufen")] public DifficultyTable Difficulty { get; set; } = new();
        [JsonPropertyName("einstellungen")] public List<Def> Settings { get; set; } = new();
        /// <summary>Grafikteil nur als Gliederung; Quelle docs/GRAFIKOPTIONEN.md (Technical Artist), Menü UI/Menu/GameSettings.</summary>
        [JsonPropertyName("grafik")] public Graphics Graphics { get; set; } = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();
    private static readonly Dictionary<string, float> _values = new();

    // Vorab gerechnete Faktoren für heiße Pfade (1 = Standard).
    public static float ZombieSpeedDay = 1f, ZombieSpeedNight = 1f, LootAmount = 1f, HungerRate = 1f, ThirstRate = 1f, DamageGiven = 1f, DamageTaken = 1f, InfectionRate = 1f, RespawnHealth = 60f;
    /// <summary>Wilde Wahrnehmung (0 aus, 1 nur Tag, 2 nur Nacht, 3 immer), Wanderhorden an/aus.</summary>
    public static float WildSense = 0f;
    public static bool Wanderhorden = true;
    /// <summary>Weitere Faktoren (1 = Standard): Zombietempo im Blutmond, Blockschaden (Spieler, Zombies, Zombies im Blutmond), Händlerpreise, Stürme (0 = keine).</summary>
    public static float ZombieSpeedBloodMoon = 1f, BlockDamagePlayer = 1f, BlockDamageZombies = 1f, BlockDamageBloodMoon = 1f, TraderPrice = 1f, StormFreq = 1f;
    public static bool BloodMoonOn = true, DebugMenu = true;
    /// <summary>Tage bis eine durchsuchte Beutekiste neu gefüllt wird (0 = nie), Aufträge je Tag mit Fortschritt (0 = unbegrenzt).</summary>
    public static int LootRespawnDays = 0, QuestDailyLimit = 0;

    private static Doc Load()
    {
        var asm = typeof(GameRules).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("spieleinstellungen.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    public static Def Find(string key) => D.Settings.FirstOrDefault(d => d.Key == key);

    /// <summary>Standardwert als Zahl (Schalter: 1/0, Auswahl: Index der Option).</summary>
    public static float DefaultOf(Def d) => d.Default.ValueKind switch
    {
        JsonValueKind.Number => d.Default.GetSingle(),
        JsonValueKind.True => 1f,
        JsonValueKind.False => 0f,
        JsonValueKind.String => Math.Max(0, Array.IndexOf(d.Options ?? Array.Empty<string>(), d.Default.GetString())),
        _ => 0f,
    };

    /// <summary>Aktueller Wert (Spielerwert, sonst Standard).</summary>
    public static float Get(string key) => _values.TryGetValue(key, out var v) ? v : Find(key) is { } d ? DefaultOf(d) : throw new KeyNotFoundException(key);

    /// <summary>Setzt einen Wert, auf den Bereich begrenzt; gibt den übernommenen Wert zurück.</summary>
    public static float Set(string key, float value)
    {
        var d = Find(key) ?? throw new KeyNotFoundException(key);
        if (d.Range is { Length: 2 }) value = Math.Clamp(value, d.Range[0], d.Range[1]);
        _values[key] = value;
        Recalc();
        return value;
    }

    public static void ResetAll() { _values.Clear(); Recalc(); }

    /// <summary>Liest user://spieleinstellungen.json (nur geänderte Schlüssel). Unbekannte Schlüssel werden übergangen.</summary>
    public static string LoadUser(string json)
    {
        try
        {
            var m = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
            foreach (var (k, v) in m)
            {
                if (Find(k) == null) continue;
                float f = v.ValueKind switch { JsonValueKind.Number => v.GetSingle(), JsonValueKind.True => 1f, JsonValueKind.False => 0f, _ => float.NaN };
                if (!float.IsNaN(f)) Set(k, f);
            }
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    public static string SaveUser() => JsonSerializer.Serialize(_values, new JsonSerializerOptions { WriteIndented = true });

    /// <summary>Hat der Spieler diesen Schlüssel geändert? (Nur dann überschreibt er z. B. blutmond.json.)</summary>
    public static bool IsSet(string key) => _values.ContainsKey(key);

    /// <summary>Einstellung hordenzombies_je_spieler als Zahl (Option 4 … 150).</summary>
    public static int HordePerPlayer() { var d = Find("hordenzombies_je_spieler"); int i = (int)Get("hordenzombies_je_spieler"); return int.Parse(d.Options[Math.Clamp(i, 0, d.Options.Length - 1)]); }

    /// <summary>Einstellung beenden_verlust als Text (nichts / Gürtel / Rucksack / alles).</summary>
    public static string QuitLossMode() { var d = Find("beenden_verlust"); int i = (int)Get("beenden_verlust"); return d.Options[Math.Clamp(i, 0, d.Options.Length - 1)]; }

    /// <summary>Einstellung tod_verlust als Text (nichts / Gürtel / Rucksack / alles / alles löschen).</summary>
    public static string DeathLossMode() { var d = Find("tod_verlust"); int i = (int)Get("tod_verlust"); return d.Options[Math.Clamp(i, 0, d.Options.Length - 1)]; }

    private static void Recalc()
    {
        ZombieSpeedDay = Get("zombie_tempo_tag") / 100f;
        ZombieSpeedNight = Get("zombie_tempo_nacht") / 100f;
        LootAmount = Get("beute_menge") / 100f;
        HungerRate = Get("hunger_faktor") / 100f;
        ThirstRate = Get("durst_faktor") / 100f;
        WildSense = Get("zombie_wahrnehmung");
        Wanderhorden = Get("wanderhorden") > 0.5f;
        var ds = D.Difficulty.Steps.FirstOrDefault(x => x.Step == (int)Get("schwierigkeit"));   // Schwierigkeit: Faktoren aus der Tabelle, null = offen = 1
        DamageGiven = Get("spielerschaden_gegeben") / 100f * (ds?.DamageGiven ?? 1f);
        DamageTaken = Get("spielerschaden_erhalten") / 100f * (ds?.DamageTaken ?? 1f);
        InfectionRate = Get("infektion_faktor") / 100f;
        RespawnHealth = Get("wiedereinstieg_gesundheit");
        ZombieSpeedBloodMoon = Get("zombie_tempo_blutmond") / 100f;
        BlockDamagePlayer = Get("blockschaden_spieler") / 100f;
        BlockDamageZombies = Get("blockschaden_zombies") / 100f;
        BlockDamageBloodMoon = Get("blockschaden_blutmond") / 100f;
        TraderPrice = Get("haendler_preise") / 100f;
        StormFreq = Get("sturm_haeufigkeit") / 100f;
        BloodMoonOn = Get("blutmond_an") > 0.5f;
        DebugMenu = Get("debug_menue") > 0.5f;
        LootRespawnDays = (int)Get("beute_respawn");
        QuestDailyLimit = (int)Get("auftraege_je_tag");
    }

    /// <summary>Überträgt geänderte Werte auf Uhr und Blutmond (Standardwerte lassen alles, wie es ist).</summary>
    public static void Apply(WorldClock clock, LordSurvival.Actors.BloodMoonSettings bm)
    {
        if (clock != null && IsSet("tageslaenge")) clock.RealMinutesPerDay = Get("tageslaenge");
        if (clock != null && IsSet("tageslicht")) clock.DaylightHours = Get("tageslicht");
        if (IsSet("hordenzombies_je_spieler")) LordSurvival.Actors.BloodMoon.EnemyCount = HordePerPlayer();
        if (bm == null) return;
        if (IsSet("blutmond_intervall")) bm.Interval = (int)Get("blutmond_intervall");
        if (IsSet("blutmond_fenster")) bm.Window = (int)Get("blutmond_fenster");
        if (IsSet("blutmond_warnung")) bm.WarnHour = (int)Get("blutmond_warnung");
        if (IsSet("blutmond_gegner_max")) bm.AliveMax = (int)Get("blutmond_gegner_max");
    }
}
