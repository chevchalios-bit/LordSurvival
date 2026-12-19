using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Bodenarten (Plan Graben/Bodenphysik 18.12., Paket G1; Master v20 Kap. 04/04a, Wetter „Nasser Boden“): Humus, Lehm, Sand, Fels.
/// Tabelle Tragkraft/Haftung je Nässe (Daten, kalibrierbar), Schichtprofil nur BERECHNET aus der fertigen Welt (nie gespeichert,
/// ändert kein Gelände, alte Seeds bleiben bit-gleich). Noch nicht in Fahrzeug oder Graben eingehängt (G2/G3).
/// </summary>
// UNGEPRÜFT (Lord 19.12.: nichts raten): ALLE Zahlen in dieser Datei sind Entwurfswerte von Claude, keine belegten Fakten – Haftung/Tragkraft/Härte/Einsturz,
// Schichtdicken, Erz-Tiefen/-Häufigkeiten/-Gewichte, Items je m³, Biom-Zuordnung der Erze. Dass Kohle, Eisen, Blei, Nitrat und Ölschiefer in 7 Days vorkommen,
// ist aus dem Gedächtnis und NICHT gegen die Spieldateien geprüft (Vorbild7Days-Markierung heißt „vermutet“). Abgleich mit Lord/7-Days-/UL-Dateien offen.
public enum BodenArt : byte { Humus = 0, Lehm = 1, Sand = 2, Fels = 3, Kies = 4 }

public static class Boden
{
    /// <summary>Tragkraft 0–1 (1 = trägt alles) und Haftung 0–1 je Art, trocken und nass; Graben-Härte (1 = leicht), Einsturzneigung (Stufe 3).</summary>
    public readonly record struct Werte(float TragTrocken, float TragNass, float GripTrocken, float GripNass, float Haerte, float Einsturz);

    // Plan Teil 2 A: Humus mittel→sehr niedrig, Lehm hoch→niedrig (schmierig), Sand mittel→mittel (trocken lose), Fels unabhängig.
    private static readonly Werte[] Tabelle =
    {
        new(0.55f, 0.15f, 0.90f, 0.50f, 1.00f, 0.5f),   // Humus
        new(0.80f, 0.25f, 0.75f, 0.30f, 0.70f, 0.2f),   // Lehm
        new(0.50f, 0.50f, 0.80f, 0.80f, 1.00f, 0.9f),   // Sand
        new(1.00f, 1.00f, 1.00f, 0.95f, 0.15f, 0.0f),   // Fels
        new(0.85f, 0.80f, 0.90f, 0.85f, 0.80f, 0.6f),   // Kies (Haftung gut, Einsinken gering, rieselt)
    };

    // Ressource je Bodenart (Lord 18.12.: Bodenarten als Spielressourcen für Graben, Rezepte, Aufschütten). Item-IDs; „stein“ und „lehm“ gibt es
    // schon (Inventory.Defs), „erde“, „sand“ und „kies“ legt G2 an. Menge: Items je 1 m³ abgetragenem Volumen (Aufschütten verbraucht gleich viel, wie in 7 Days).
    private static readonly string[] ItemIds = { "erde", "lehm", "sand", "stein", "kies" };
    private static readonly float[] ItemJeKubikmeter = { 4f, 4f, 4f, 2f, 3f };
    public static string ItemId(BodenArt a) => ItemIds[(int)a];
    public static float ItemMenge(BodenArt a, float kubikmeter) => ItemJeKubikmeter[(int)a] * MathF.Max(0f, kubikmeter);
    /// <summary>Umkehr für Aufschütten: Bodenart des Items, sonst null (z. B. „kies“ später als eigene Art).</summary>
    public static BodenArt? ArtVonItem(string id) { for (int i = 0; i < ItemIds.Length; i++) if (ItemIds[i] == id) return (BodenArt)i; return null; }

    public static Werte Von(BodenArt a) => Tabelle[(int)a];
    public static float Tragkraft(BodenArt a, float naesse) { var w = Tabelle[(int)a]; return Mathf.Lerp(w.TragTrocken, w.TragNass, Math.Clamp(naesse, 0f, 1f)); }
    public static float Haftung(BodenArt a, float naesse) { var w = Tabelle[(int)a]; return Mathf.Lerp(w.GripTrocken, w.GripNass, Math.Clamp(naesse, 0f, 1f)); }

    // ------------------------------------------------------------ Schichtprofil nach Tiefe (Lord 18.12. 21:37/21:45, Plan Teil 6)
    // Von oben nach unten: Humus, Lehm, Sand, Kies, darunter Fels bis zum Grundgestein. Dicken je Geländetyp (m), je 16-m-Zelle ±30 % verschieden.
    // Nur berechnet aus der fertigen Welt (nie gespeichert, ändert kein Gelände, Seeds bit-gleich). Typen Dünen/Moor folgen mit den Biomdaten (G1b).
    public enum Profil : byte { Wald, Hang, Berg, Tal }
    private static readonly float[][] Dicke =   // Humus, Lehm, Sand, Kies
    {
        new[] { 0.40f, 2.50f, 0f, 3.00f },   // Wald/Wiese flach
        new[] { 0.25f, 1.50f, 0f, 2.00f },   // Hang
        new[] { 0.10f, 0.50f, 0f, 0.00f },   // Berg/Steilhang
        new[] { 0.30f, 1.00f, 2f, 4.00f },   // Tal/offenes Flachland
    };
    private static readonly BodenArt[] Reihe = { BodenArt.Humus, BodenArt.Lehm, BodenArt.Sand, BodenArt.Kies };

    /// <summary>Abstand zum nächsten Gewässer (Fluss, See, Teich) in m, grob, ab 50 m = „weit“ (Lord 18.12.: mehr Kies und Sand am Wasser).</summary>
    public static float GewaesserAbstand(WorldGen w, float x, float z)
    {
        float d = MathF.Max(0f, w.RiverBankDistance(x, z));
        if (d <= 1f) return 0f;
        if (w.PondAt(x, z) != null || w.LakeIndex(x, z) >= 0) return 0f;
        for (int r = 12; r <= 36 && d > r; r += 12)
            for (int k = 0; k < 4; k++)
            {
                float px = x + (k == 0 ? r : k == 1 ? -r : 0), pz = z + (k == 2 ? r : k == 3 ? -r : 0);
                if (w.PondAt(px, pz) != null || w.LakeIndex(px, pz) >= 0) { d = MathF.Min(d, r); break; }
            }
        return MathF.Min(d, 50f);
    }

    public static Profil ProfilAn(WorldGen w, float x, float z)
    {
        float s = w.Slope(x, z);
        if (s > 0.60f) return Profil.Berg;
        if (GewaesserAbstand(w, x, z) < 50f && s < 0.45f) return Profil.Tal;   // Aue/Ufer: dicke Sand- und Kiesschichten
        if (s > 0.28f) return Profil.Hang;
        return w.Forest(x, z) > 0.35f ? Profil.Wald : Profil.Tal;
    }

    private static float Streuung(WorldGen w, float x, float z)   // 0,7 … 1,3 je 16-m-Zelle
    {
        ulong h = Rng.Mix(w.SeedHash ^ 0xB0DE17, (ulong)(((long)MathF.Floor((x + w.Half) / 16f) << 20) ^ (long)MathF.Floor((z + w.Half) / 16f)));
        return 0.7f + 0.6f * (float)((h >> 11) * (1.0 / (1UL << 53)));
    }

    /// <summary>Dicken (Humus, Lehm, Sand, Kies) an der Stelle in m: Profil × Streuung, am Ufer weniger Humus/Lehm und mehr Sand/Kies.</summary>
    public static float[] Schichtdicken(WorldGen w, float x, float z)
    {
        var d = Dicke[(int)ProfilAn(w, x, z)]; float f = Streuung(w, x, z);
        float ufer = 1f - GewaesserAbstand(w, x, z) / 50f;   // 1 am Wasser … 0 ab 50 m
        return new[] { d[0] * f * (1f - 0.8f * ufer), d[1] * f * (1f - 0.8f * ufer), d[2] * f * (1f + 2f * ufer) + (d[2] == 0f ? 2.5f * ufer : 0f), d[3] * f * (1f + 1f * ufer) + (d[3] == 0f ? 1.5f * ufer : 0f) };
    }

    /// <summary>Bodenart in der Tiefe t (m unter der ursprünglichen Oberfläche).</summary>
    public static BodenArt SchichtAm(WorldGen w, float x, float z, float tiefe)
    {
        var d = Schichtdicken(w, x, z); float acc = 0f;
        for (int i = 0; i < Reihe.Length; i++) { acc += d[i]; if (tiefe < acc) return Reihe[i]; }
        return BodenArt.Fels;
    }

    /// <summary>Dicke der Schicht (m) an dieser Stelle, 0 wenn sie hier nicht vorkommt; Fels = unbegrenzt.</summary>
    public static float Dicken(WorldGen w, float x, float z, BodenArt a)
        => a == BodenArt.Fels ? float.PositiveInfinity : Schichtdicken(w, x, z)[Array.IndexOf(Reihe, a)];

    /// <summary>
    /// Oberfläche für Fahrzeuge und Schritte: Schicht in 0,35 m Tiefe (dünne Humusauflage zählt nicht), Steilhang = Felsaustritt.
    /// </summary>
    public static BodenArt An(WorldGen w, float x, float z) => ProfilAn(w, x, z) == Profil.Berg && w.Slope(x, z) > 0.80f ? BodenArt.Fels : SchichtAm(w, x, z, 0.35f);

    // ------------------------------------------------------------ Erze (alles was 7 Days nutzt plus mehr, Lord 18.12.)
    /// <summary>Erz/Rohstoff: Wirtsschicht, Tiefenbereich (m unter Oberfläche), Anteil Adernzellen (0–1), Gewicht je Stück, Biome mit Vorkommen und Mindeststufe des Bioms
    /// (Lord 18.12.: nicht jedes Erz in jedem Biom, schwere Biome mit besseren Erzen; Biomstufen 1 Buchenwald … 5 Ödland wie <see cref="BiomeMap.Tier"/>).</summary>
    public sealed record Erz(string Id, string Name, BodenArt Wirt, float TiefeMin, float TiefeMax, float Anteil, float Gewicht, bool Vorbild7Days, Biome[] Biome, int MinStufe);

    private const Biome Bu = Biome.Buchenwald, Au = Biome.Aue, Bw = Biome.Bergwald, Br = Biome.Brandgebiet, Ta = Biome.Tagebau, Ho = Biome.Hochgebirge, Oe = Biome.Oedland;

    public static readonly Erz[] Erze =
    {
        // aus 7 Days (Kohle, Eisen, Blei, Nitrat, Ölschiefer; Biom-Verteilung nach dem Vorbild noch gegen die Spieldateien prüfen)
        new("kohle",       "Kohle",        BodenArt.Fels,  2f,  70f, 0.060f, 1.0f, true,  new[] { Bu, Au, Bw, Br },      1),
        new("eisenerz",    "Eisenerz",     BodenArt.Fels,  4f,  90f, 0.050f, 2.0f, true,  new[] { Bu, Bw, Ta, Ho },      1),
        new("bleierz",     "Bleierz",      BodenArt.Fels,  5f,  80f, 0.035f, 2.2f, true,  new[] { Bw, Ta, Ho },          2),
        new("salpeter",    "Salpeter",     BodenArt.Sand,  1f,  30f, 0.080f, 1.0f, true,  new[] { Ta, Oe, Br },          3),
        new("oelschiefer", "Ölschiefer",   BodenArt.Fels,  3f,  50f, 0.030f, 1.5f, true,  new[] { Ta, Oe, Br },          3),
        // zusätzlich
        new("kupfererz",   "Kupfererz",    BodenArt.Fels,  6f, 100f, 0.030f, 2.0f, false, new[] { Bw, Ho, Ta },          2),
        new("zinnerz",     "Zinnerz",      BodenArt.Fels,  6f,  90f, 0.020f, 2.0f, false, new[] { Au, Bw, Ho },          2),
        new("zinkerz",     "Zinkerz",      BodenArt.Fels,  8f, 100f, 0.020f, 2.0f, false, new[] { Ho, Ta, Oe },          3),
        new("bauxit",      "Bauxit",       BodenArt.Lehm,  2f,  45f, 0.030f, 1.5f, false, new[] { Au, Ta },              2),
        new("golderz",     "Golderz",      BodenArt.Fels, 25f, 220f, 0.010f, 3.0f, false, new[] { Ho, Oe },              4),
        new("silbererz",   "Silbererz",    BodenArt.Fels, 18f, 180f, 0.012f, 2.5f, false, new[] { Ho, Oe, Ta },          4),
        new("schwefel",    "Schwefel",     BodenArt.Fels, 10f, 130f, 0.025f, 1.0f, false, new[] { Br, Oe, Ho },          3),
        new("salz",        "Salz",         BodenArt.Lehm,  3f,  50f, 0.030f, 1.0f, false, new[] { Ta, Au, Oe },          2),   // Lord 18.12.: erst ab Stufe 2 (nicht im Buchenwald)
        new("quarz",       "Quarz",        BodenArt.Sand,  2f,  60f, 0.050f, 1.0f, false, new[] { Ta, Bu, Au },          1),
        new("kalkstein",   "Kalkstein",    BodenArt.Fels,  1f,  50f, 0.060f, 1.5f, false, new[] { Bu, Bw, Au },          1),
    };

    /// <summary>Hauptbiom an der Stelle (Welten ohne Landschaft: Buchenwald).</summary>
    public static Biome BiomAn(WorldGen w, float x, float z) => w.Biomes != null ? w.Biomes.At(x, z) : Biome.Buchenwald;

    /// <summary>Erzader an Ort und Tiefe: 6-m-Zellen (4 m hoch), je Zelle und Erz deterministisch aus Seed. Nur in der Wirtsschicht und im Tiefenbereich.</summary>
    public static Erz ErzAm(WorldGen w, float x, float z, float tiefe)
    {
        if (tiefe < 1f) return null;
        var wirt = SchichtAm(w, x, z, tiefe);
        var bio = BiomAn(w, x, z); int stufe = BiomeMap.Tier[(int)bio];
        long cx = (long)MathF.Floor((x + w.Half) / 6f), cz = (long)MathF.Floor((z + w.Half) / 6f), cy = (long)MathF.Floor(tiefe / 4f);
        for (int i = 0; i < Erze.Length; i++)
        {
            var e = Erze[i];
            if (e.Wirt != wirt || tiefe < e.TiefeMin || tiefe > e.TiefeMax || stufe < e.MinStufe || Array.IndexOf(e.Biome, bio) < 0) continue;
            ulong h = Rng.Mix(Rng.Mix(w.SeedHash ^ 0xE2D0 ^ (ulong)i, (ulong)(cx * 73856093L ^ cz * 19349663L)), (ulong)cy + 0x9E37);
            if ((h >> 11) * (1.0 / (1UL << 53)) < e.Anteil) return e;
        }
        return null;
    }
}
