using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Platzhalter-Aussehen je Zombie-Art (Lord 17.12. „mach den besten Platzhalter“; Master v19 Kap. 03 „unterschiedliche Silhouetten und
/// Kleidung, Wiederholungen vermeiden“, Kap. 10e „gleiche Modelle gebündelt“). Daten: game/data/zombie_aussehen.json (eingebettet).
/// Je Art: erlaubte Körper (aus den 8 MakeHuman-VAT-Körpern), Farbe und Muster für Ober-/Unterteil, Kopf (kahl, Helm, Mütze, Maske …),
/// Haut (verbrannt, mutiert, Frost …), Zerfall und Schalter (kurze Hose, Kittel, Reflexstreifen, Brustladung).
/// Umgesetzt im Shader zombie_vat.gdshader über die Teile-Masken (*_teile.png) – keine neuen Netze, kein neues Bündel, ein Material je Körper.
/// EHRLICH: Platzhalter. Formen (Helmkrempe, Weste, Kleid, Kapuze) fehlen, das kommt mit eigenen Netzen (docs/ZOMBIE_AUSSEHEN_PLAN.md).
/// </summary>
public static class ZombieAussehen
{
    public sealed class Teil
    {
        [JsonPropertyName("muster")] public string Muster { get; set; } = "uni";
        [JsonPropertyName("farben")] public string[] Farben { get; set; } = Array.Empty<string>();
    }
    public sealed class Kopf
    {
        [JsonPropertyName("art")] public string Art { get; set; } = "haar";
        [JsonPropertyName("farben")] public string[] Farben { get; set; } = Array.Empty<string>();
    }
    public sealed class Art
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("koerper")] public string[] Koerper { get; set; } = Array.Empty<string>();
        [JsonPropertyName("oben")] public Teil Oben { get; set; } = new();
        [JsonPropertyName("unten")] public Teil Unten { get; set; } = new();
        [JsonPropertyName("kopf")] public Kopf Kopf { get; set; } = new();
        [JsonPropertyName("haut")] public string Haut { get; set; } = "normal";
        [JsonPropertyName("zerfall")] public float Zerfall { get; set; } = 0.5f;
        [JsonPropertyName("beine_kurz")] public float BeineKurz { get; set; }
        [JsonPropertyName("oberteil_aus")] public bool OberteilAus { get; set; }
        [JsonPropertyName("aermel_kurz")] public bool AermelKurz { get; set; }
        [JsonPropertyName("guertel")] public bool Guertel { get; set; }
        [JsonPropertyName("kittel_lang")] public bool KittelLang { get; set; }
        [JsonPropertyName("handschuhe")] public bool Handschuhe { get; set; }
        [JsonPropertyName("brustladung")] public bool Brustladung { get; set; }
        [JsonPropertyName("streifen")] public string Streifen { get; set; } = "keine";
        [JsonPropertyName("notiz")] public string Notiz { get; set; }
    }
    public sealed class Doc
    {
        [JsonPropertyName("platzhalter")] public bool Platzhalter { get; set; } = true;
        [JsonPropertyName("muster")] public string[] Muster { get; set; } = Array.Empty<string>();
        [JsonPropertyName("kopf_arten")] public string[] KopfArten { get; set; } = Array.Empty<string>();
        [JsonPropertyName("haut_arten")] public string[] HautArten { get; set; } = Array.Empty<string>();
        [JsonPropertyName("streifen")] public string[] Streifen { get; set; } = Array.Empty<string>();
        [JsonPropertyName("arten")] public Art[] Arten { get; set; } = Array.Empty<Art>();
    }

    /// <summary>Plätze je Feld im Shader (art_oben/art_unten/art_kopf: 3 Farben je Art, art_haut/art_flag: 1 je Art).</summary>
    public const int MaxArten = 48, Farben = 3;
    // Schalter-Bits in art_flag.x (zombie_vat.gdshader liest dieselben Werte)
    public const int FOberteilAus = 1, FAermelKurz = 2, FGuertel = 4, FKittel = 8, FHandschuhe = 16, FBrustladung = 32;

    private static Doc _doc;
    private static Art[] _bySpecies;
    public static Doc D => _doc ??= Load();

    /// <summary>Aussehen zur Art (Index wie ZombieSpecies.All); fehlt eine Art, gilt Boe (Index 0).</summary>
    public static Art Of(int species)
    {
        if (_bySpecies == null)
        {
            var all = ZombieSpecies.All; var map = D.Arten.ToDictionary(a => a.Id);
            var bs = new Art[all.Length];
            for (int i = 0; i < all.Length; i++) bs[i] = map.TryGetValue(all[i].Id, out var a) ? a : null;
            _bySpecies = bs;
        }
        return (uint)species < (uint)_bySpecies.Length && _bySpecies[species] != null ? _bySpecies[species] : _bySpecies[0];
    }

    private static Doc Load()
    {
        var asm = typeof(ZombieAussehen).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("zombie_aussehen.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    }

    // ---- Packen in INSTANCE_CUSTOM (r = Clip + 32 × Variante, b = Art + Tönung × 0,96); ganzzahlig bis 255 auch in Halbgenauigkeit exakt
    public static float PackClip(int clip, int variant) => clip + 32f * variant;
    public static float PackArt(int species, int tint) => species + (tint & 255) / 255f * 0.96f;
    public static void UnpackClip(float r, out int clip, out int variant) { int k = (int)MathF.Floor(r + 0.5f); clip = k & 31; variant = k >> 5; }
    public static void UnpackArt(float b, out int species, out int tint) { species = (int)MathF.Floor(b); tint = (int)MathF.Round((b - species) / 0.96f * 255f); }

    /// <summary>Körper je Art als Indizes in ZombieVatSet.Variants (Reihenfolge wie in den Daten); ohne Treffer alle Körper.</summary>
    public static int[][] Bodies(ZombieVatSet set)
    {
        var names = set.Variants.Select(v => v.Name).ToList();
        var all = Enumerable.Range(0, names.Count).ToArray();
        var res = new int[ZombieSpecies.All.Length][];
        for (int s = 0; s < res.Length; s++)
        {
            var l = Of(s).Koerper.Select(n => names.IndexOf(n)).Where(i => i >= 0).ToArray();
            res[s] = l.Length > 0 ? l : all;
        }
        return res;
    }

    /// <summary>Körper einer Figur: Tönung wählt unter den erlaubten Körpern der Art (gleiche Wahl für Figur und Leiche).</summary>
    public static int BodyOf(int[][] bodies, int species, int tint)
    {
        var l = bodies[(uint)species < (uint)bodies.Length ? species : 0];
        return l[(tint & 255) % l.Length];
    }

    public static int Index(string[] list, string v) { int i = Array.IndexOf(list, v); return i < 0 ? 0 : i; }

    public static bool TryColor(string hex, out float r, out float g, out float b)
    {
        r = g = b = 0;
        if (hex == null || hex.Length != 7 || hex[0] != '#') return false;
        try
        {
            r = Convert.ToInt32(hex.Substring(1, 2), 16) / 255f; g = Convert.ToInt32(hex.Substring(3, 2), 16) / 255f; b = Convert.ToInt32(hex.Substring(5, 2), 16) / 255f;
            return true;
        }
        catch (FormatException) { return false; }
    }

    /// <summary>Shader-Felder für alle Arten (einmal beim Laden, je Material): Farben linear, w = Muster/Kopfart.</summary>
    public static (float[] oben, float[] unten, float[] kopf, float[] haut, float[] flag) ShaderFelder()
    {
        var d = D; int n = ZombieSpecies.All.Length;
        float[] ob = new float[MaxArten * Farben * 4], un = new float[MaxArten * Farben * 4], ko = new float[MaxArten * Farben * 4], ha = new float[MaxArten * 4], fl = new float[MaxArten * 4];
        static float Lin(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        static void Put(float[] a, int slot, string[] farben, int k, float w, string fallback)
        {
            string h = farben.Length > 0 ? farben[k % farben.Length] : fallback;
            TryColor(h ?? "#808080", out float r, out float g, out float b);
            a[slot * 4] = Lin(r); a[slot * 4 + 1] = Lin(g); a[slot * 4 + 2] = Lin(b); a[slot * 4 + 3] = w;
        }
        for (int s = 0; s < Math.Min(n, MaxArten); s++)
        {
            var a = Of(s);
            for (int k = 0; k < Farben; k++)
            {
                Put(ob, s * Farben + k, a.Oben.Farben, k, Index(d.Muster, a.Oben.Muster), "#808080");
                Put(un, s * Farben + k, a.Unten.Farben, k, Index(d.Muster, a.Unten.Muster), "#808080");
                // Kapuze ohne eigene Farbe trägt die Farbe des Oberteils
                Put(ko, s * Farben + k, a.Kopf.Farben.Length > 0 ? a.Kopf.Farben : a.Oben.Farben, k, Index(d.KopfArten, a.Kopf.Art), "#404040");
            }
            ha[s * 4] = Index(d.HautArten, a.Haut); ha[s * 4 + 1] = Math.Clamp(a.Zerfall, 0f, 1f); ha[s * 4 + 2] = Math.Clamp(a.BeineKurz, 0f, 0.6f); ha[s * 4 + 3] = Index(d.Streifen, a.Streifen);
            fl[s * 4] = (a.OberteilAus ? FOberteilAus : 0) | (a.AermelKurz ? FAermelKurz : 0) | (a.Guertel ? FGuertel : 0) | (a.KittelLang ? FKittel : 0) | (a.Handschuhe ? FHandschuhe : 0) | (a.Brustladung ? FBrustladung : 0);
        }
        return (ob, un, ko, ha, fl);
    }
}
