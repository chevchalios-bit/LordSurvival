using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Actors;

/// <summary>
/// Erfahrung, Stufen, Skillpunkte und Beutestufe nach Undead Legacy (Lord 8.12. 09:44; Master 07 und 06 „Beutestufe von Gegnerstufe trennen“).
/// Werte in game/data/fortschritt.json (eingebettet). docs/SPIELREGELN.md R-X1–R-X3.
/// </summary>
public static class Progression
{
    public sealed class XpSources
    {
        [JsonPropertyName("zombie")] public int Zombie { get; set; } = 500;
        [JsonPropertyName("zombie_blutmond")] public int ZombieBloodMoon { get; set; } = 500;
        [JsonPropertyName("auftrag_je_stufe")] public int[] QuestByTier { get; set; } = { 1000 };
    }
    public sealed class LootStageDef
    {
        [JsonPropertyName("biom")] public Dictionary<string, int[]> Biome { get; set; } = new();
        [JsonPropertyName("ort_stufe_plus")] public int[] TierPlus { get; set; } = Array.Empty<int>();
        [JsonPropertyName("ort_stufe_prozent")] public int[] TierPercent { get; set; } = Array.Empty<int>();
    }
    public sealed class Doc
    {
        [JsonPropertyName("stufe_max")] public int MaxLevel { get; set; } = 300;
        [JsonPropertyName("erfahrung_stufe2")] public double XpLevel2 { get; set; } = 18473;
        [JsonPropertyName("faktor_je_stufe")] public double Factor { get; set; } = 1.0405;
        [JsonPropertyName("deckel_ab_stufe")] public int CapLevel { get; set; } = 60;
        [JsonPropertyName("skillpunkte_je_stufe")] public int PointsPerLevel { get; set; } = 1;
        [JsonPropertyName("erfahrung")] public XpSources Xp { get; set; } = new();
        [JsonPropertyName("beutestufe")] public LootStageDef LootStage { get; set; } = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();
    private static long[] _need;

    private static Doc Load()
    {
        var asm = typeof(Progression).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("fortschritt.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    /// <summary>Erfahrung von Stufe <paramref name="level"/> zur nächsten (UL: 18.473 × 1,0405^(Stufe−1), ab Stufe 60 gleich).</summary>
    public static long XpToNext(int level)
    {
        if (_need == null)
        {
            var n = new long[D.MaxLevel + 1];
            for (int l = 1; l <= D.MaxLevel; l++) n[l] = (long)Math.Round(D.XpLevel2 * Math.Pow(D.Factor, Math.Min(l, D.CapLevel) - 1));
            _need = n;
        }
        return _need[Math.Clamp(level, 1, D.MaxLevel)];
    }

    /// <summary>Erfahrung einer Quelle mit Einstellung „erfahrung_faktor“ (R-E1).</summary>
    public static int Scaled(int xp) => (int)MathF.Round(xp * GameRules.Get("erfahrung_faktor") / 100f);
    public static int KillXp(bool bloodMoon) => Scaled(bloodMoon ? D.Xp.ZombieBloodMoon : D.Xp.Zombie);
    public static int QuestXp(int tier) { var a = D.Xp.QuestByTier; return Scaled(a[Math.Clamp(tier, 1, a.Length) - 1]); }

    /// <summary>Beutestufe (UL/7DtD): Stufe × (1 + Biom-% + Ort-%) + Biom-Plus + Ort-Plus. Ort-Stufe 0 = keine.</summary>
    public static int LootStage(int level, Biome biome, int placeTier = 0)
    {
        var ls = D.LootStage;
        int bp = 0, bpc = 0;
        if (ls.Biome.TryGetValue(biome.ToString(), out var b) && b.Length == 2) { bp = b[0]; bpc = b[1]; }
        int t = Math.Clamp(placeTier, 0, ls.TierPlus.Length);
        int tp = t > 0 ? ls.TierPlus[t - 1] : 0, tpc = t > 0 && t <= ls.TierPercent.Length ? ls.TierPercent[t - 1] : 0;
        return (int)MathF.Floor(Math.Max(1, level) * (1f + (bpc + tpc) / 100f)) + bp + tp;
    }
}

/// <summary>Erfahrungsstand eines Spielers (im Spielstand). Stufe 1 ist der Start.</summary>
public sealed class PlayerXp
{
    public int Level = 1;
    public long Xp;          // Erfahrung innerhalb der laufenden Stufe
    public int SkillPoints;

    /// <summary>Alter Spielstand ohne Erfahrung (vor R-X1): Erfahrung aus den Kills nachrechnen (Standard-Erfahrung je Zombie, ohne Einstellungsfaktor).</summary>
    public static PlayerXp FromLegacy(int kills)
    {
        var p = new PlayerXp();
        long xp = (long)Math.Max(0, kills) * Progression.D.Xp.Zombie;
        while (xp > 0) { int step = (int)Math.Min(xp, int.MaxValue); p.Add(step); xp -= step; }
        return p;
    }

    /// <summary>Erfahrungsverlust beim Tod (Master 02 Tod): nimmt Prozent der Erfahrung der laufenden Stufe, nie eine Stufe. Gibt den verlorenen Betrag zurück.</summary>
    public long DeathPenalty(float percent)
    {
        if (percent <= 0f || Xp <= 0) return 0;
        long lost = (long)(Xp * Math.Clamp(percent, 0f, 100f) / 100f);
        Xp -= lost; return lost;
    }

    /// <summary>Fügt Erfahrung hinzu und gibt die Zahl der Stufenaufstiege zurück.</summary>
    public int Add(int xp)
    {
        if (xp <= 0) return 0;
        Xp += xp; int ups = 0;
        while (Level < Progression.D.MaxLevel && Xp >= Progression.XpToNext(Level))
        {
            Xp -= Progression.XpToNext(Level); Level++; ups++; SkillPoints += Progression.D.PointsPerLevel;
        }
        if (Level >= Progression.D.MaxLevel) Xp = 0;
        return ups;
    }
}
