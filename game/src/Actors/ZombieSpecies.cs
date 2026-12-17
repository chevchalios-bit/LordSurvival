using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Zombie-Arten als Daten (Roadmap R28, Master v19 Kap. 10; Lord 17.12.): game/data/zombie_arten.json (eingebettet).
/// Arten und Varianten wie im Vorbild (7 Days to Die / Undead Legacy): Körpertypen, Sonderzombies, dazu Feral, Radiated, Charged, Infernal.
/// Alle Werte sind Faktoren auf den Grundzombie. Der Index der Art steht im Spielstand (ZombieRec.Sa), die Variante in ZombieRec.Sv.
/// </summary>
public static class ZombieSpecies
{
    public sealed class Art
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("koerper")] public string Body { get; set; } = "normal";
        /// <summary>Anteil an Orts- und Einzelzombies (Gewicht, kein Prozentwert); 0 = Sonderverhalten noch nicht gebaut oder biomgebunden.</summary>
        [JsonPropertyName("gewicht_ort")] public float WeightPlace { get; set; }
        /// <summary>Anteil in Horden und Blutmond.</summary>
        [JsonPropertyName("gewicht_horde")] public float WeightHorde { get; set; }
        [JsonPropertyName("leben")] public float Hp { get; set; } = 100f;
        [JsonPropertyName("tempo")] public float Speed { get; set; } = 1f;
        [JsonPropertyName("groesse")] public float Size { get; set; } = 1f;
        [JsonPropertyName("schaden")] public float Damage { get; set; } = 1f;
        [JsonPropertyName("angriffspause")] public float AttackPause { get; set; } = 1f;
        [JsonPropertyName("blockschaden")] public float BlockDamage { get; set; } = 1f;
        /// <summary>Anteil des Waffenschadens, der abgezogen wird (0,5 = Soldat).</summary>
        [JsonPropertyName("ruestung")] public float Armor { get; set; }
        [JsonPropertyName("besonderheit")] public string Note { get; set; }
    }
    public sealed class Variant
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("gewicht_ort")] public float WeightPlace { get; set; }
        [JsonPropertyName("gewicht_horde")] public float WeightHorde { get; set; }
        [JsonPropertyName("nur_koerper")] public string[] OnlyBodies { get; set; }
        [JsonPropertyName("leben")] public float Hp { get; set; } = 1f;
        [JsonPropertyName("tempo")] public float Speed { get; set; } = 1f;
        [JsonPropertyName("schaden")] public float Damage { get; set; } = 1f;
        [JsonPropertyName("blockschaden")] public float BlockDamage { get; set; } = 1f;
        [JsonPropertyName("wild_bonus")] public float WildBonus { get; set; } = 1f;
        /// <summary>Feral-Linie: läuft auch am Tag im Nachttempo.</summary>
        [JsonPropertyName("tag_wie_nacht")] public bool DayLikeNight { get; set; }
        /// <summary>Lebenspunkte je Sekunde (Grundzombie-Skala), bis regen_bis × Höchstleben.</summary>
        [JsonPropertyName("regen")] public float Regen { get; set; }
        [JsonPropertyName("regen_bis")] public float RegenTo { get; set; } = 1f;
    }
    /// <summary>Fertig gerechnete Werte für Art × Variante (heißer Pfad, keine Allokation).</summary>
    public readonly struct Stat
    {
        public readonly float Hp, Speed, Size, Damage, AttackPause, Block, Armor, Sense, Regen, RegenTo;
        public readonly bool DayLikeNight;
        public Stat(Art a, Variant v)
        {
            Hp = a.Hp * v.Hp; Speed = a.Speed * v.Speed; Size = a.Size; Damage = a.Damage * v.Damage; AttackPause = a.AttackPause;
            Block = a.BlockDamage * v.BlockDamage; Armor = a.Armor; Sense = v.WildBonus; Regen = v.Regen; RegenTo = v.RegenTo; DayLikeNight = v.DayLikeNight;
        }
    }
    private sealed class Doc
    {
        [JsonPropertyName("arten")] public Art[] Arten { get; set; } = Array.Empty<Art>();
        [JsonPropertyName("varianten")] public Variant[] Varianten { get; set; } = Array.Empty<Variant>();
    }

    private static Doc _doc; private static Stat[] _stats;
    public static Art[] All => D.Arten;
    public static Variant[] Variants => D.Varianten;
    private static Doc D => _doc ??= Load();
    public static Art Of(int i) => All[(uint)i < (uint)All.Length ? i : 0];
    public static Variant VariantOf(int i) => Variants[(uint)i < (uint)Variants.Length ? i : 0];

    /// <summary>Werte der Art mit Variante; Sinn-Prüfung: Variante nur bei erlaubtem Körper, sonst ohne.</summary>
    public static ref readonly Stat StatOf(byte species, byte variant)
    {
        if (_stats == null) { var d = D; _stats = new Stat[d.Arten.Length * d.Varianten.Length]; for (int a = 0; a < d.Arten.Length; a++) for (int v = 0; v < d.Varianten.Length; v++) _stats[a * d.Varianten.Length + v] = new Stat(d.Arten[a], d.Varianten[v]); }
        int vi = variant < D.Varianten.Length ? variant : 0, ai = species < D.Arten.Length ? species : 0;
        return ref _stats[ai * D.Varianten.Length + vi];
    }

    private static Doc Load()
    {
        var asm = typeof(ZombieSpecies).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("zombie_arten.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    /// <summary>Wählt Art und Variante gewichtet; u, uv = Zufallszahlen 0..1 (aus Ortshash, verbraucht keinen Rng).</summary>
    public static byte Pick(float u, float uv, bool horde, out byte variant)
    {
        var a = All; float sum = 0;
        for (int i = 0; i < a.Length; i++) sum += horde ? a[i].WeightHorde : a[i].WeightPlace;
        byte sp = 0;
        if (sum > 0)
        {
            float t = Math.Clamp(u, 0f, 0.99999f) * sum;
            for (int i = 0; i < a.Length; i++) { t -= horde ? a[i].WeightHorde : a[i].WeightPlace; if (t < 0) { sp = (byte)i; break; } }
        }
        var vs = Variants; float vsum = 0; string body = a[sp].Body;
        for (int i = 0; i < vs.Length; i++) if (vs[i].OnlyBodies == null || vs[i].OnlyBodies.Contains(body)) vsum += horde ? vs[i].WeightHorde : vs[i].WeightPlace;
        variant = 0;
        if (vsum > 0)
        {
            float t = Math.Clamp(uv, 0f, 0.99999f) * vsum;
            for (int i = 0; i < vs.Length; i++)
            {
                if (vs[i].OnlyBodies != null && !vs[i].OnlyBodies.Contains(body)) continue;
                t -= horde ? vs[i].WeightHorde : vs[i].WeightPlace; if (t < 0) { variant = (byte)i; break; }
            }
        }
        return sp;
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
