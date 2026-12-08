using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LordSurvival.Core;

namespace LordSurvival.Actors;

/// <summary>Zustand des Gebäudes, aus dem eine Kiste stammt (Lord 6.12.: jede POI-Art in drei Zuständen; R-L2).</summary>
public enum LootState { Normal, GutErhalten, Zerstoert, VoelligZerstoert }

/// <summary>
/// Beutetabellen als Daten (game/data/beute.json, als Ressource ins Programm eingebettet, damit der Export sie immer enthält).
/// Game Designer 7.12., docs/SPIELREGELN.md R-L1–R-L3. Ohne Zustand würfelt RollLoot genau wie die alte Fassung im Code.
/// </summary>
public static class LootData
{
    public sealed class Entry { [JsonPropertyName("id")] public string Id { get; set; } [JsonPropertyName("gewicht")] public float W { get; set; } [JsonPropertyName("min")] public int Min { get; set; } [JsonPropertyName("max")] public int Max { get; set; } }
    public sealed class Table { [JsonPropertyName("eintraege")] public List<Entry> Entries { get; set; } = new(); [JsonPropertyName("pflicht")] public Dictionary<string, int> Required { get; set; } }
    public sealed class State
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("wuerfe_plus")] public int RollsAdd { get; set; }
        [JsonPropertyName("nichts")] public float Nothing { get; set; }
        [JsonPropertyName("gruppen_faktor")] public Dictionary<string, float> GroupFactor { get; set; } = new();
    }
    public sealed class Doc
    {
        [JsonPropertyName("wuerfe")] public int[] Rolls { get; set; } = { 1, 3 };
        [JsonPropertyName("nichts")] public float Nothing { get; set; } = 20f;
        [JsonPropertyName("gruppen")] public Dictionary<string, List<string>> Groups { get; set; } = new();
        [JsonPropertyName("zustaende")] public Dictionary<string, State> States { get; set; } = new();
        [JsonPropertyName("tabellen")] public Dictionary<string, Table> Tables { get; set; } = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();

    public static string StateKey(LootState s) => s switch { LootState.GutErhalten => "gut_erhalten", LootState.Zerstoert => "zerstoert", LootState.VoelligZerstoert => "voellig_zerstoert", _ => null };

    private static Doc Load()
    {
        var asm = typeof(LootData).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("beute.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    public static Table TableOf(string table) => D.Tables.TryGetValue(table, out var t) ? t : D.Tables["_standard"];

    private static Dictionary<string, string> _groupOf;
    /// <summary>Gruppe eines Gegenstands (vorrat, arznei, werkstoff, werkzeug, wertsachen) oder null; Wörterbuch einmal beim ersten Zugriff.</summary>
    public static string GroupOf(string id)
    {
        if (_groupOf == null)
        {
            var m = new Dictionary<string, string>();
            foreach (var (g, ids) in D.Groups) foreach (var i in ids) m.TryAdd(i, g);
            _groupOf = m;
        }
        return _groupOf.TryGetValue(id, out var gr) ? gr : null;
    }

    /// <summary>Gewichte je Eintrag und Gesamtgewicht (mit „nichts“) je Tabelle und Zustand, einmal gerechnet (Code-QS P2, Liste P).</summary>
    private static readonly Dictionary<(Table, LootState), (float[] w, float total)> _weights = new();
    private static (float[] w, float total) WeightsOf(Table t, LootState state)
    {
        lock (_weights)
        {
            if (_weights.TryGetValue((t, state), out var c)) return c;
            var st = StateKey(state) is { } k && D.States.TryGetValue(k, out var s) ? s : null;
            var w = t.Entries.Select(e => st != null && GroupOf(e.Id) is { } g && st.GroupFactor.TryGetValue(g, out var f) ? e.W * f : e.W).ToArray();
            c = (w, w.Sum() + (st?.Nothing ?? D.Nothing));
            _weights[(t, state)] = c;
            return c;
        }
    }

    public static Dictionary<string, int> Roll(ulong seed, string table, LootState state = LootState.Normal)
    {
        var r = new Rng(seed);
        var t = TableOf(table);
        var st = StateKey(state) is { } k && D.States.TryGetValue(k, out var s) ? s : null;
        var res = new Dictionary<string, int>();
        if (t.Required != null) foreach (var (id, n) in t.Required) res[id] = n;
        var (w, total) = WeightsOf(t, state);
        int rolls = r.Int(D.Rolls[0], D.Rolls[1] + 1) + (st?.RollsAdd ?? 0);
        for (int k2 = 0; k2 < rolls; k2++)
        {
            float x = r.Range(0, total), acc = 0;
            for (int i = 0; i < w.Length; i++)
            {
                acc += w[i];
                if (x < acc) { var e = t.Entries[i]; res[e.Id] = (res.TryGetValue(e.Id, out var c) ? c : 0) + Amount(r.Int(e.Min, e.Max + 1), r); break; }
            }
        }
        return res;
    }

    /// <summary>Beutemenge (R-E1, 7DtD „LootAbundance“): Stückzahl × Faktor, Rest zufällig gerundet, mindestens 1. Bei 100 % unverändert und ohne zusätzlichen Wurf.</summary>
    private static int Amount(int n, Rng r)
    {
        float f = GameSettings.LootAmount;
        if (f == 1f) return n;
        float x = n * f; int k = (int)x;
        if (r.Range(0, 1) < x - k) k++;
        return Math.Max(1, k);
    }
}
