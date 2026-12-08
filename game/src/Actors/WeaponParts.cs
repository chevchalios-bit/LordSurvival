using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Actors;

/// <summary>
/// Waffenteile und Montage-Rezepte als Daten (game/data/waffenteile.json, eingebettet; Game Designer R-W2, Lord 8.12.).
/// Trägt Gegenstände in Inventory.Defs, Grundwerte in Trade.Value und Rezepte in Craft.All ein.
/// </summary>
public static class WeaponParts
{
    public sealed record Part(string Id, string Name, float Mass, int? Value, string Use);

    public static readonly List<Part> Parts = new();
    public static readonly List<Recipe> Recipes = new();

    static WeaponParts()
    {
        var asm = typeof(WeaponParts).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("waffenteile.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        using var doc = JsonDocument.Parse(s);
        foreach (var e in doc.RootElement.GetProperty("teile").EnumerateArray())
            Parts.Add(new Part(e.GetProperty("id").GetString(), e.GetProperty("name").GetString(), (float)e.GetProperty("masse").GetDouble(),
                e.TryGetProperty("wert", out var w) ? w.GetInt32() : null, e.GetProperty("nutzung").GetString()));
        foreach (var e in doc.RootElement.GetProperty("rezepte").EnumerateArray())
        {
            var ins = e.GetProperty("ein").EnumerateObject().Select(p => (p.Name, p.Value.GetInt32())).ToArray();
            var outA = e.GetProperty("aus");
            Recipes.Add(new Recipe(e.GetProperty("id").GetString(), e.GetProperty("name").GetString(), Enum.Parse<StationKind>(e.GetProperty("station").GetString()),
                ins, (outA[0].GetString(), outA[1].GetInt32()), (float)e.GetProperty("minuten").GetDouble(),
                e.TryGetProperty("wissen", out var k) ? k.GetString() : null, e.GetProperty("kategorie").GetString()));
        }
    }

    public static void AddDefs(Dictionary<string, ItemDef> defs)
    {
        foreach (var p in Parts) defs.TryAdd(p.Id, new ItemDef(p.Id, p.Name, p.Mass, p.Use));
    }

    public static void AddValues(Dictionary<string, int> values)
    {
        foreach (var p in Parts) if (p.Value is int v) values.TryAdd(p.Id, v);
    }
}
