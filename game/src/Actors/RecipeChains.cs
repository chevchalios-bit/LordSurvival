using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Actors;

/// <summary>
/// Rezeptketten als Daten (game/data/rezepte_ketten.json, eingebettet): Erze, Barren, Legierungen, Baustoffe, Glas, Leder, Pökeln,
/// neue Stationen (Brennofen, Schmelzofen, Mörser, Gerbstation, Pökelfass, Kochstelle). Lord 18./19.12.: Rezepte, Stationen und Ketten wie
/// Undead Legacy; Schrott bleibt als Rohstoff und lässt sich einschmelzen. Gleiches Muster wie <see cref="WeaponParts"/> (R-W2).
/// </summary>
public static class RecipeChains
{
    public sealed record Item(string Id, string Name, float Mass, int? Value, string Use, string Station);

    public static readonly List<Item> Items = new();
    public static readonly List<Recipe> Recipes = new();
    /// <summary>Wissen dieser Ketten (Metallurgie, Baustoffkunde); Quelle wie die übrigen: Forschungsunterlagen lesen.</summary>
    public static readonly Dictionary<string, (string name, string source)> Knowledge = new();
    /// <summary>Bausätze für Stationen aus den Daten.</summary>
    public static IEnumerable<(string kit, StationKind st)> Kits => Items.Where(p => p.Station != null).Select(p => (p.Id, Enum.Parse<StationKind>(p.Station)));

    static RecipeChains()
    {
        var asm = typeof(RecipeChains).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("rezepte_ketten.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        using var doc = JsonDocument.Parse(s);
        if (doc.RootElement.TryGetProperty("wissen", out var wi))
            foreach (var k in wi.EnumerateObject()) Knowledge[k.Name] = (k.Value.GetProperty("name").GetString(), k.Value.GetProperty("quelle").GetString());
        foreach (var e in doc.RootElement.GetProperty("items").EnumerateArray())
            Items.Add(new Item(e.GetProperty("id").GetString(), e.GetProperty("name").GetString(), (float)e.GetProperty("masse").GetDouble(),
                e.TryGetProperty("wert", out var w) ? w.GetInt32() : null, e.GetProperty("nutzung").GetString(),
                e.TryGetProperty("station", out var sk) ? sk.GetString() : null));
        foreach (var e in doc.RootElement.GetProperty("rezepte").EnumerateArray())
        {
            var ins = e.GetProperty("ein").EnumerateObject().Select(p => (p.Name, p.Value.GetInt32())).ToArray();
            var outA = e.GetProperty("aus");
            Recipes.Add(new Recipe(e.GetProperty("id").GetString(), e.GetProperty("name").GetString(), Enum.Parse<StationKind>(e.GetProperty("station").GetString()),
                ins, (outA[0].GetString(), outA[1].GetInt32()), (float)e.GetProperty("minuten").GetDouble(),
                e.TryGetProperty("wissen", out var k) ? k.GetString() : null, e.GetProperty("kategorie").GetString(),
                e.TryGetProperty("werkzeug", out var t) ? t.GetString() : null, e.TryGetProperty("stufe", out var lv) ? lv.GetInt32() : 1));
        }
    }

    public static void AddDefs(Dictionary<string, ItemDef> defs)
    {
        foreach (var p in Items) defs.TryAdd(p.Id, new ItemDef(p.Id, p.Name, p.Mass, p.Use));
    }

    public static void AddValues(Dictionary<string, int> values)
    {
        foreach (var p in Items) if (p.Value is int v) values.TryAdd(p.Id, v);
    }
}
