using LordSurvival.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Aktivitäts-Skills („Learning by doing“, Lord 17.12.): Fertigkeiten steigen durch Benutzen, Stufe 0–100.
/// Vorbild Undead Legacy (progression.xml, actionPerk*): XP je Kill/Treffer/Sekunde, Wirkung linear von Stufe 1 bis 100.
/// Daten in game/data/aktivitaetsskills.json. Die XP-Kurve (ULM_SkillUp) steckt in der DLL und ist eine Annahme.
/// Schalter lernen_durch_tun (Standard an; Stufe 0 wirkt neutral), Tempo lernen_tempo (%).
/// </summary>
public sealed class ActionSkills
{
    public sealed class Def
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("attribut")] public string Attribute { get; set; } = "";
        [JsonPropertyName("waffenklassen")] public string[] WeaponClasses { get; set; } = Array.Empty<string>();
        [JsonPropertyName("xp_kill")] public float XpKill { get; set; }
        [JsonPropertyName("xp_treffer")] public float XpHit { get; set; }
        [JsonPropertyName("xp_je_sekunde")] public float XpPerSecond { get; set; }
        [JsonPropertyName("wirkung")] public Dictionary<string, float[]> Effects { get; set; } = new();
    }
    public sealed class Doc
    {
        [JsonPropertyName("xp_naechste_basis")] public float NextBase { get; set; } = 100;
        [JsonPropertyName("xp_naechste_je_stufe")] public float NextPerLevel { get; set; } = 20;
        [JsonPropertyName("stufe_max")] public int MaxLevel { get; set; } = 100;
        [JsonPropertyName("skills")] public Dictionary<string, Def> Skills { get; set; } = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();
    private static Doc Load()
    {
        var asm = typeof(ActionSkills).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("aktivitaetsskills.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip });
    }

    public readonly Dictionary<string, int> Level = new();
    public readonly Dictionary<string, float> Xp = new();

    /// <summary>Gesetzt bei Stufenanstieg und Laden; der Spieler gleicht dann seine Zuschläge ab.</summary>
    public bool Dirty = true;

    public int LevelOf(string id) => Level.TryGetValue(id, out var l) ? l : 0;
    public float XpToNext(string id) => D.NextBase + D.NextPerLevel * LevelOf(id);

    /// <summary>XP gutschreiben; gibt true zurück, wenn dabei eine Stufe erreicht wurde. Ohne Schalter nichts.</summary>
    public bool AddXp(string id, float xp)
    {
        if (GameRules.LearnFactor <= 0f || xp <= 0f || !D.Skills.ContainsKey(id)) return false;
        int lv = LevelOf(id); bool up = false;
        if (lv >= D.MaxLevel) return false;
        float v = (Xp.TryGetValue(id, out var x) ? x : 0f) + xp * GameRules.LearnFactor;
        while (lv < D.MaxLevel && v >= D.NextBase + D.NextPerLevel * lv) { v -= D.NextBase + D.NextPerLevel * lv; lv++; up = true; }
        if (up) Dirty = true;
        Level[id] = lv; Xp[id] = lv >= D.MaxLevel ? 0f : v;
        return up;
    }

    /// <summary>Wirkung eines Skills auf Stufe (linear von Stufe 1 bis 100, Stufe 0 = 0).</summary>
    public float Effect(string id, string effect)
    {
        int lv = LevelOf(id);
        if (lv <= 0 || !D.Skills.TryGetValue(id, out var d) || !d.Effects.TryGetValue(effect, out var r)) return 0f;
        return r[0] + (r[1] - r[0]) * (lv - 1) / 99f;
    }

    /// <summary>Summe der Wirkung über alle Skills, die zur Waffenklasse passen (Klasse leer = alle ohne Waffenbindung).</summary>
    public float EffectForWeapon(string weaponClass, string effect)
    {
        float sum = 0f;
        foreach (var (id, d) in D.Skills)
            if (d.WeaponClasses.Contains(weaponClass)) sum += Effect(id, effect);
        return sum;
    }

    /// <summary>Skills, die für eine Waffenklasse Erfahrung bekommen.</summary>
    public static IEnumerable<string> SkillsFor(string weaponClass) => D.Skills.Where(k => k.Value.WeaponClasses.Contains(weaponClass)).Select(k => k.Key);

    public void OnHit(string weaponClass, bool kill)
    {
        foreach (var id in SkillsFor(weaponClass)) AddXp(id, kill ? D.Skills[id].XpKill : D.Skills[id].XpHit);
    }

    /// <summary>Tätigkeit je Sekunde: Laufen/Gehen/Schleichen/Kälte/Hitze (Athletik 0,1–0,2/s, Schleichen 0,5–0,75/s, Resistenzen 0,1/s).</summary>
    public void OnMove(float dt, bool moving, bool sprinting, bool crouching)
    {
        if (!moving) return;
        if (crouching) AddXp("schleichen", D.Skills["schleichen"].XpPerSecond * (sprinting ? 0.8f : 1f) * dt);
        else AddXp("athletik", D.Skills["athletik"].XpPerSecond * (sprinting ? 1.33f : 0.67f) * dt);
    }

    public void OnClimate(float dt, int coldStage, int heatStage)
    {
        if (coldStage > 0) AddXp("kaelteresistenz", D.Skills["kaelteresistenz"].XpPerSecond * dt);
        if (heatStage > 0) AddXp("hitzeresistenz", D.Skills["hitzeresistenz"].XpPerSecond * dt);
    }

    public void OnHurt() => AddXp("schmerzresistenz", 6.25f);

    public Dictionary<string, (int lv, float xp)> Export() => Level.Keys.Union(Xp.Keys).ToDictionary(k => k, k => (LevelOf(k), Xp.TryGetValue(k, out var x) ? x : 0f));
}
