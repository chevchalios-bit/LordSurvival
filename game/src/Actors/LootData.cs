using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LordSurvival.Core;

namespace LordSurvival.Actors;

/// <summary>Zustand des Gebäudes, aus dem eine Kiste stammt (Lord 6.12.: jede POI-Art in drei Zuständen; R-L3).</summary>
public enum LootState { Normal, GutErhalten, Zerstoert, VoelligZerstoert }

/// <summary>
/// Beute nach Undead Legacy (Lord 8.12., Ober-QS M4-10; docs/SPIELREGELN.md R-L1–R-L5): game/data/beute.json, eingebettet.
/// Raum (Tabelle des Generators) → Kistenart (UL loot_containers) → Teile mit Wahrscheinlichkeitsvorlage (UL force_prob)
/// → Beutegruppen (gewichtete Ziehung, verschachtelt, UL loot_groups) → Gegenstand. Einträge mit Tier werden nach Beutestufe
/// gewichtet (UL Tier1–6), Qualität nach Beutestufe (UL qualBaseTemplate). Gewürfelt wird nur beim ersten Öffnen einer Kiste.
/// </summary>
public static class LootData
{
    public sealed class Entry
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("gruppe")] public string Group { get; set; }
        [JsonPropertyName("gewicht")] public float W { get; set; }
        [JsonPropertyName("min")] public int Min { get; set; } = 1;
        [JsonPropertyName("max")] public int Max { get; set; } = 1;
        [JsonPropertyName("tier")] public int Tier { get; set; }
    }
    public sealed class LootGroup
    {
        [JsonPropertyName("anzahl")] public int[] Count { get; set; } = { 1, 1 };
        [JsonPropertyName("nichts")] public float Nothing { get; set; }
        [JsonPropertyName("eintraege")] public List<Entry> Entries { get; set; } = new();
        [JsonIgnore] public bool? Tiered;
        [JsonIgnore] public readonly (float[] w, float total)[] Cache = new (float[], float)[4];
    }
    public sealed class Kind
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("ul")] public string Ul { get; set; }
        [JsonPropertyName("anzahl")] public int[] Count { get; set; } = { 1, 1 };
        [JsonPropertyName("qualitaet_plus")] public int QualityPlus { get; set; }
        [JsonPropertyName("teile")] public List<JsonElement[]> PartsRaw { get; set; } = new();
        [JsonIgnore] public (string group, float chance)[] Parts;
    }
    public sealed class Table
    {
        [JsonPropertyName("kisten")] public Dictionary<string, float> Kinds { get; set; } = new();
        [JsonPropertyName("pflicht")] public Dictionary<string, int> Required { get; set; }
    }
    public sealed class State
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("teil_faktor")] public float PartFactor { get; set; } = 1f;
        [JsonPropertyName("gruppen_faktor")] public Dictionary<string, float> GroupFactor { get; set; } = new();
    }
    public sealed class QualityDef
    {
        [JsonPropertyName("grenze_start")] public float CapStart { get; set; } = 20;
        [JsonPropertyName("grenze_je_10")] public float CapPer10 { get; set; } = 10;
        [JsonPropertyName("grenze_max")] public float CapMax { get; set; } = 90;
        [JsonPropertyName("untergrenze_je_stufe")] public float FloorPerStage { get; set; } = 0.4f;
        [JsonPropertyName("untergrenze_anteil_max")] public float FloorShareMax { get; set; } = 0.6f;
        [JsonPropertyName("je_stufe")] public float PerRank { get; set; } = 15;
    }
    public sealed class BagDef
    {
        [JsonPropertyName("chance")] public float Chance { get; set; } = 0.1f;
        [JsonPropertyName("chance_boss")] public float ChanceBoss { get; set; } = 0.4f;
        [JsonPropertyName("chance_blutmond")] public float ChanceBloodMoon { get; set; } = 0.03f;
    }
    public sealed class Doc
    {
        [JsonPropertyName("version")] public int Version { get; set; }
        [JsonPropertyName("gruppen")] public Dictionary<string, List<string>> Groups { get; set; } = new();
        [JsonPropertyName("zustaende")] public Dictionary<string, State> States { get; set; } = new();
        [JsonPropertyName("vorlagen")] public Dictionary<string, JsonElement> TemplatesRaw { get; set; } = new();
        [JsonPropertyName("tier_kurven")] public Dictionary<string, JsonElement> TierRaw { get; set; } = new();
        [JsonPropertyName("qualitaet")] public QualityDef Quality { get; set; } = new();
        [JsonPropertyName("beutegruppen")] public Dictionary<string, LootGroup> LootGroups { get; set; } = new();
        [JsonPropertyName("kisten")] public Dictionary<string, JsonElement> KindsRaw { get; set; } = new();
        [JsonPropertyName("zombie_beutel")] public BagDef Bag { get; set; } = new();
        [JsonPropertyName("tabellen")] public Dictionary<string, Table> Tables { get; set; } = new();

        [JsonIgnore] public Dictionary<string, float> Templates = new();
        [JsonIgnore] public Dictionary<int, float[][]> Tiers = new();
        [JsonIgnore] public Dictionary<string, Kind> Kinds = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();

    public static string StateKey(LootState s) => s switch { LootState.GutErhalten => "gut_erhalten", LootState.Zerstoert => "zerstoert", LootState.VoelligZerstoert => "voellig_zerstoert", _ => null };

    private static Doc Load()
    {
        var asm = typeof(LootData).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("beute.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        var o = new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var d = JsonSerializer.Deserialize<Doc>(s, o);
        foreach (var (k, v) in d.TemplatesRaw) if (v.ValueKind == JsonValueKind.Number) d.Templates[k] = v.GetSingle() / 100f;
        foreach (var (k, v) in d.TierRaw) if (int.TryParse(k, out int t)) d.Tiers[t] = v.Deserialize<float[][]>();
        foreach (var (k, v) in d.KindsRaw)
        {
            if (v.ValueKind != JsonValueKind.Object) continue;
            var kind = v.Deserialize<Kind>(o);
            kind.Parts = kind.PartsRaw.Select(p => (p[0].GetString(), p[1].ValueKind == JsonValueKind.Number ? p[1].GetSingle() / 100f : d.Templates.GetValueOrDefault(p[1].GetString(), float.NaN))).ToArray();
            d.Kinds[k] = kind;
        }
        return d;
    }

    public static Table TableOf(string table) => D.Tables.TryGetValue(table, out var t) ? t : D.Tables["_standard"];

    private static Dictionary<string, string> _groupOf;
    /// <summary>Gegenstandsart (vorrat, arznei, werkstoff, werkzeug, wertsachen, waffen) oder null; Wörterbuch einmal beim ersten Zugriff.</summary>
    public static string GroupOf(string id)
    {
        if (_groupOf == null)
        {
            var m = new Dictionary<string, string>();
            foreach (var (g, ids) in D.Groups) foreach (var i in ids) m.TryAdd(i, g);
            _groupOf = m;
        }
        return id != null && _groupOf.TryGetValue(id, out var gr) ? gr : null;
    }

    /// <summary>Tier-Faktor 0..1 eines Eintrags bei dieser Beutestufe (UL Tier-Vorlagen, linear zwischen den Punkten). Tier 0 = immer 1.</summary>
    public static float TierFactor(int tier, int lootStage)
    {
        if (tier <= 0 || !D.Tiers.TryGetValue(tier, out var pts) || pts.Length == 0) return 1f;
        if (lootStage <= pts[0][0]) return pts[0][1] / 100f;
        for (int i = 1; i < pts.Length; i++)
            if (lootStage <= pts[i][0])
            {
                float a = pts[i - 1][0], b = pts[i][0], t = b > a ? (lootStage - a) / (b - a) : 1f;
                return (pts[i - 1][1] + (pts[i][1] - pts[i - 1][1]) * t) / 100f;
            }
        return pts[^1][1] / 100f;
    }

    /// <summary>Kistenart einer Kiste: fest aus Tabelle und Kistensamen (auch vor dem Öffnen gleich, z. B. für den Titel).</summary>
    public static string KindOf(ulong seed, string table)
    {
        var t = TableOf(table);
        float total = 0; foreach (var w in t.Kinds.Values) total += w;
        float x = (float)(Rng.Mix(seed, 0x4B1D) % 1_000_000UL) / 1_000_000f * total, acc = 0;
        string last = null;
        foreach (var (k, w) in t.Kinds) { acc += w; last = k; if (x < acc) return k; }
        return last;
    }

    public static Dictionary<string, int> Roll(ulong seed, string table, LootState state = LootState.Normal, int lootStage = 1)
    {
        var r = new Rng(seed);
        var t = TableOf(table);
        var st = StateKey(state) is { } k && D.States.TryGetValue(k, out var s) ? s : null;
        var res = new Dictionary<string, int>();
        if (t.Required != null) foreach (var (id, n) in t.Required) res[id] = n;
        var kind = D.Kinds[KindOf(seed, table)];
        int passes = r.Int(kind.Count[0], kind.Count[^1] + 1);
        float pf = st?.PartFactor ?? 1f;
        for (int p = 0; p < passes; p++)
            foreach (var (g, chance) in kind.Parts)
                if (r.Range(0, 1) < chance * pf) RollGroup(g, r, st, (int)state, lootStage, res, 0);
        return res;
    }

    private static void RollGroup(string name, Rng r, State st, int si, int lootStage, Dictionary<string, int> res, int depth)
    {
        if (depth > 8 || !D.LootGroups.TryGetValue(name, out var g)) return;
        int picks = r.Int(g.Count[0], g.Count[^1] + 1);
        var es = g.Entries;
        var (w, total) = WeightsOf(g, st, si, lootStage);
        if (total <= 0) return;
        for (int n = 0; n < picks; n++)
        {
            float x = r.Range(0, total), acc = 0;
            for (int i = 0; i < es.Count; i++)
            {
                acc += w[i];
                if (x >= acc) continue;
                var e = es[i];
                if (e.Group != null) RollGroup(e.Group, r, st, si, lootStage, res, depth + 1);
                else res[e.Id] = (res.TryGetValue(e.Id, out var c) ? c : 0) + Amount(r.Int(e.Min, e.Max + 1), r);
                break;
            }
        }
    }

    /// <summary>Gewichte je Gruppe und Zustand; ohne Tier-Einträge einmal gerechnet und an der Gruppe gemerkt (Liste P), mit Tier je Beutestufe neu.</summary>
    private static (float[] w, float total) WeightsOf(LootGroup g, State st, int si, int lootStage)
    {
        g.Tiered ??= g.Entries.Exists(e => e.Tier > 0);
        if (g.Tiered == false && g.Cache[si].w != null) return g.Cache[si];
        var w = new float[g.Entries.Count]; float total = g.Nothing;
        for (int i = 0; i < w.Length; i++)
        {
            var e = g.Entries[i]; float f = e.W * TierFactor(e.Tier, lootStage);
            if (st != null && GroupOf(e.Id) is { } cat && st.GroupFactor.TryGetValue(cat, out var sf)) f *= sf;
            w[i] = f; total += f;
        }
        if (g.Tiered == false) g.Cache[si] = (w, total);
        return (w, total);
    }

    /// <summary>Fundqualität 1–6 nach Beutestufe (UL qualBaseTemplate, umgerechnet: UL 1–90 → 6 Stufen) und Kistenart (Tresor +1).</summary>
    public static int Quality(ulong seed, string table, int lootStage)
    {
        var q = D.Quality;
        float cap = MathF.Min(q.CapMax, q.CapStart + q.CapPer10 * (Math.Max(0, lootStage) / 10));
        float floor = MathF.Min(lootStage * q.FloorPerStage, cap * q.FloorShareMax);
        float x = (float)(Rng.Mix(seed, 0x9A11) % 1_000_000UL) / 1_000_000f;
        float ul = floor + (cap - floor) * x * x;   // wie UL: niedrige Werte häufiger, Untergrenze steigt mit der Beutestufe
        int rank = Math.Clamp((int)MathF.Ceiling(MathF.Max(1f, ul) / q.PerRank), 1, 6);
        return Math.Clamp(rank + D.Kinds[KindOf(seed, table)].QualityPlus, 1, 6);
    }

    /// <summary>Fällt ein Beutel beim Tod eines Zombies? (UL 10 %, Boss 40 %, Blutmondnacht seltener nach Master 10c.)</summary>
    public static bool BagDrops(ulong seed, bool bloodMoon, bool boss = false)
    {
        float c = boss ? D.Bag.ChanceBoss : bloodMoon ? D.Bag.ChanceBloodMoon : D.Bag.Chance;
        return (float)(Rng.Mix(seed, 0xBA6) % 1_000_000UL) / 1_000_000f < c;
    }

    /// <summary>Beutemenge (R-E1, 7DtD „LootAbundance“): Stückzahl × Faktor, Rest zufällig gerundet, mindestens 1. Bei 100 % unverändert und ohne zusätzlichen Wurf.</summary>
    private static int Amount(int n, Rng r)
    {
        float f = GameRules.LootAmount;
        if (f == 1f) return n;
        float x = n * f; int k = (int)x;
        if (r.Range(0, 1) < x - k) k++;
        return Math.Max(1, k);
    }
}
