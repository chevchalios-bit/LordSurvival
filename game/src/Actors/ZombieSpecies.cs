using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Zombie-Arten als Daten (Roadmap R28, Master v19 Kap. 10; Lord 17.12.): game/data/zombie_arten.json (eingebettet).
/// Alle Werte sind Faktoren auf den Grundzombie, damit die Balance ohne Code änderbar ist.
/// Index 0 ist immer der Grundzombie (Schlurfer); der Index steht im Spielstand (ZombieRec.Sa).
/// </summary>
public static class ZombieSpecies
{
    public sealed class Art
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        /// <summary>Anteil an Orts- und Einzelzombies (Gewicht, kein Prozentwert).</summary>
        [JsonPropertyName("gewicht_ort")] public float WeightPlace { get; set; }
        /// <summary>Anteil in Horden und Blutmond.</summary>
        [JsonPropertyName("gewicht_horde")] public float WeightHorde { get; set; }
        [JsonPropertyName("leben")] public float Hp { get; set; } = 100f;
        [JsonPropertyName("tempo")] public float Speed { get; set; } = 1f;
        [JsonPropertyName("groesse")] public float Size { get; set; } = 1f;
        [JsonPropertyName("schaden")] public float Damage { get; set; } = 1f;
        [JsonPropertyName("angriffspause")] public float AttackPause { get; set; } = 1f;
        /// <summary>Faktor auf Hör- und Sichtweite (immer wirksam).</summary>
        [JsonPropertyName("wahrnehmung")] public float Sense { get; set; } = 1f;
        /// <summary>Zusatzfaktor, solange die Einstellung „Wilde Wahrnehmung“ für die Tageszeit aktiv ist.</summary>
        [JsonPropertyName("wild_bonus")] public float WildBonus { get; set; } = 1f;
        /// <summary>Wurf-/Spuck-Angriff aus der Ferne. Lord 17.12.: Rancher und Schneezombie haben keinen; derzeit hat keine Art einen (Test ZombieArten).</summary>
        [JsonPropertyName("fernangriff")] public bool Ranged { get; set; }
        [JsonPropertyName("blockschaden")] public float BlockDamage { get; set; } = 1f;
    }
    private sealed class Doc { [JsonPropertyName("arten")] public Art[] Arten { get; set; } = Array.Empty<Art>(); }

    private static Art[] _all;
    public static Art[] All => _all ??= Load();
    public static Art Of(int i) => All[(uint)i < (uint)All.Length ? i : 0];

    private static Art[] Load()
    {
        var asm = typeof(ZombieSpecies).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("zombie_arten.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        var d = JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return d.Arten;
    }

    /// <summary>Wählt eine Art gewichtet; u = Zufallszahl 0..1 (z. B. aus einem Ortshash, damit Rng-Folgen unberührt bleiben).</summary>
    public static byte Pick(float u, bool horde)
    {
        var a = All; float sum = 0;
        for (int i = 0; i < a.Length; i++) sum += horde ? a[i].WeightHorde : a[i].WeightPlace;
        if (sum <= 0) return 0;
        float t = Math.Clamp(u, 0f, 0.99999f) * sum;
        for (int i = 0; i < a.Length; i++) { t -= horde ? a[i].WeightHorde : a[i].WeightPlace; if (t < 0) return (byte)i; }
        return 0;
    }

    /// <summary>Gleichverteilte Zahl 0..1 aus Ort und Salz, ohne Zufallsgenerator zu verbrauchen.</summary>
    public static float HashU(float x, float z, int salt = 0)
    {
        unchecked
        {
            uint h = (uint)(BitConverter.SingleToInt32Bits(x) * 73856093) ^ (uint)(BitConverter.SingleToInt32Bits(z) * 19349663) ^ (uint)(salt * 83492791);
            h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15; h *= 0x846ca68b; h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }
}
