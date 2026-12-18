using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>Tierarten als Daten (game/data/tiere.json, Zahlen aus 7DtD entityclasses.xml). Nur Werte: Modelle, KI und Spawn folgen mit der Gegner-KI.</summary>
public static class AnimalSpecies
{
    public sealed class Def
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("verhalten")] public string Behaviour { get; set; } = "";
        [JsonPropertyName("leben")] public float? Health { get; set; }
        [JsonPropertyName("masse")] public float? Mass { get; set; }
        [JsonPropertyName("tempo_gehen")] public float? WalkSpeed { get; set; }
        [JsonPropertyName("tempo_panik")] public float? PanicSpeed { get; set; }
        [JsonPropertyName("tempo_angriff")] public float? AttackSpeed { get; set; }
        [JsonPropertyName("sicht")] public float? Sight { get; set; }
        [JsonPropertyName("erfahrung")] public float? Experience { get; set; }
        [JsonPropertyName("boss")] public bool Boss { get; set; }
        public bool Timid => Behaviour == "scheu";
    }
    private sealed class Doc { [JsonPropertyName("tiere")] public Dictionary<string, Def> Animals { get; set; } = new(); }

    private static Dictionary<string, Def> _all;
    public static IReadOnlyDictionary<string, Def> All => _all ??= Load();
    private static Dictionary<string, Def> Load()
    {
        var asm = typeof(AnimalSpecies).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("tiere.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s).Animals;
    }
}
