using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Zombie-Arten als Daten (Roadmap R28, Master v19 Kap. 10; Lord 17.12.): game/data/zombie_arten.json (eingebettet),
/// erzeugt von tools/zombie_arten_aus_vorbild.py aus den Werten von 7 Days to Die und Undead Legacy (nur Zahlen, nichts kopiert).
/// Jede Art hat bis zu fünf Varianten (keine, Feral, Radiated, Charged, Infernal) mit eigenen Werten.
/// Index 0 ist der Normal-Zombie (Boe); der Art-Index steht im Spielstand (ZombieRec.Sa), die Variante in ZombieRec.Sv.
/// </summary>
public static class ZombieSpecies
{
    public sealed class Val
    {
        [JsonPropertyName("leben")] public float Hp { get; set; }
        [JsonPropertyName("tempo")] public float Speed { get; set; }
        [JsonPropertyName("schaden")] public float Damage { get; set; }
        [JsonPropertyName("block")] public float Block { get; set; }
        [JsonPropertyName("regen_hp_s")] public float Regen { get; set; }
    }
    public sealed class Art
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("groesse")] public float Size { get; set; } = 1f;
        [JsonPropertyName("ruestung")] public float Armor { get; set; }
        /// <summary>ok = darf erscheinen; offen = Sonderangriff des Vorbilds noch nicht gebaut, Art erscheint nicht.</summary>
        [JsonPropertyName("sonder")] public string Special { get; set; } = "ok";
        [JsonPropertyName("hinweis")] public string Note { get; set; }
        [JsonPropertyName("werte")] public Dictionary<string, Val> Values { get; set; } = new();
        [JsonPropertyName("gewicht_ort")] public Dictionary<string, float> WeightPlace { get; set; } = new();
        [JsonPropertyName("gewicht_horde")] public Dictionary<string, float> WeightHorde { get; set; } = new();
        [JsonPropertyName("biom")] public Dictionary<string, Dictionary<string, float>> Biome { get; set; } = new();
        public bool Active => Special == "ok";
    }
    public sealed class Variant
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("wahrnehmung")] public float Sense { get; set; } = 1f;
        [JsonPropertyName("tag_wie_nacht")] public bool DayLikeNight { get; set; }
    }
    /// <summary>Fertig gerechnete Werte für Art × Variante (heißer Pfad, keine Allokation). Spiel-Leben = Vorbild-Leben × massstab_leben.</summary>
    public readonly struct Stat
    {
        public readonly float Hp, Speed, Size, Damage, AttackPause, Block, Armor, Sense, Regen, RegenTo;
        public readonly bool DayLikeNight;
        public Stat(Art a, Val v, Variant va, Doc d)
        {
            Hp = v.Hp * d.LifeScale; Speed = v.Speed / d.Ref.Speed; Size = a.Size / d.Arten[0].Size; /* Boe (Index 0) = Maßstab 1 */ Damage = v.Damage / d.Ref.Damage; AttackPause = 1f;
            Block = v.Block / d.Ref.Block; Armor = a.Armor; Sense = va.Sense; Regen = v.Regen * d.LifeScale; RegenTo = 0.8f; DayLikeNight = va.DayLikeNight;
        }
    }
    public sealed class Ref { [JsonPropertyName("leben")] public float Hp { get; set; } = 200f; [JsonPropertyName("tempo")] public float Speed { get; set; } = 1.25f; [JsonPropertyName("schaden")] public float Damage { get; set; } = 10f; [JsonPropertyName("block")] public float Block { get; set; } = 8f; }
    public sealed class Doc
    {
        [JsonPropertyName("massstab_leben")] public float LifeScale { get; set; } = 1.0f;
        [JsonPropertyName("referenz")] public Ref Ref { get; set; } = new();
        [JsonPropertyName("arten")] public Art[] Arten { get; set; } = Array.Empty<Art>();
        [JsonPropertyName("varianten")] public Variant[] Varianten { get; set; } = Array.Empty<Variant>();
    }

    private static Doc _doc; private static Stat[] _stats; private static bool[] _has;
    private static float[] _cumPlace, _cumHorde;
    public static Doc D => _doc ??= Load();
    public static Art[] All => D.Arten;
    public static Variant[] Variants => D.Varianten;
    public static Art Of(int i) => All[(uint)i < (uint)All.Length ? i : 0];
    public static Variant VariantOf(int i) => Variants[(uint)i < (uint)Variants.Length ? i : 0];
    public static bool Exists(int art, int variant) { Build(); return (uint)art < (uint)All.Length && (uint)variant < (uint)Variants.Length && _has[art * Variants.Length + variant]; }

    /// <summary>Werte der Art mit Variante; fehlt die Variante bei dieser Art, gelten die Werte ohne Variante.</summary>
    public static ref readonly Stat StatOf(byte species, byte variant)
    {
        Build();
        int nv = Variants.Length, ai = species < All.Length ? species : 0, vi = variant < nv && _has[ai * nv + variant] ? variant : 0;
        return ref _stats[ai * nv + vi];
    }

    private static void Build()
    {
        if (_stats != null) return;
        var d = D; int nv = d.Varianten.Length;
        var st = new Stat[d.Arten.Length * nv]; var has = new bool[st.Length];
        for (int a = 0; a < d.Arten.Length; a++)
            for (int v = 0; v < nv; v++)
            {
                var art = d.Arten[a];
                if (art.Values.TryGetValue(d.Varianten[v].Id, out var val)) { st[a * nv + v] = new Stat(art, val, d.Varianten[v], d); has[a * nv + v] = true; }
            }
        var cp = new float[st.Length]; var ch = new float[st.Length]; float sp = 0, sh = 0;
        for (int a = 0; a < d.Arten.Length; a++)
            for (int v = 0; v < nv; v++)
            {
                int k = a * nv + v;
                if (has[k] && d.Arten[a].Active)
                {
                    d.Arten[a].WeightPlace.TryGetValue(d.Varianten[v].Id, out var wp); d.Arten[a].WeightHorde.TryGetValue(d.Varianten[v].Id, out var wh);
                    sp += wp; sh += wh;
                }
                cp[k] = sp; ch[k] = sh;
            }
        _has = has; _cumPlace = cp; _cumHorde = ch; _stats = st;
    }

    private static Doc Load()
    {
        var asm = typeof(ZombieSpecies).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("zombie_arten.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    /// <summary>Wählt Art und Variante gewichtet nach den Gruppen des Vorbilds (Ort oder Horde); u = Zufallszahl 0..1 (aus Ortshash, verbraucht keinen Rng).</summary>
    public static byte Pick(float u, bool horde, out byte variant)
    {
        Build(); var cum = horde ? _cumHorde : _cumPlace; variant = 0;
        float total = cum[^1];
        if (total <= 0f) return 0;
        float t = Math.Clamp(u, 0f, 0.99999f) * total;
        int lo = 0, hi = cum.Length - 1;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (cum[mid] > t) hi = mid; else lo = mid + 1; }
        int nv = Variants.Length; variant = (byte)(lo % nv);
        return (byte)(lo / nv);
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
