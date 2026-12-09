using System;
using System.Collections.Generic;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Abbau (Master v17 Kapitel 05 Z.311, QS-A13): Holz, Stein, Lehm und Schrott nach Material, Werkzeugklasse, Qualität und Menge auszahlen.
/// Bäume fällen (Axt am besten, Machete schwächer, sonst kaum), zerschlagene Bauteile, Möbel und Trümmer geben Werkstoff.
/// </summary>
public static class Harvest
{
    // ---- Bäume
    public static float TreeHp(float scale) => 150f * scale * scale;
    public static int TreeWood(float scale, bool pine) => Math.Max(4, (int)MathF.Round((pine ? 9f : 11f) * scale * scale));
    public static float TreeDamage(string tool) => tool switch
    {
        "axt" => 40f, "machete" => 16f, "spitzhacke" => 10f, "vorschlaghammer" => 9f, "schaufel" => 6f, "rohr" => 4f, "keule" => 4f, _ => 2f,
    };
    /// <summary>Anteil des Holzes, den das Werkzeug einbringt (Axt sauber, sonst Splitter und Verlust).</summary>
    public static float WoodShare(string tool) => tool switch { "axt" => 1f, "machete" => 0.6f, _ => 0.35f };
    /// <summary>Werkzeug für Bäume: das beste vorhandene.</summary>
    public static readonly string[] TreeTools = { "axt", "machete", "spitzhacke", "vorschlaghammer", "schaufel", "rohr", "keule" };

    // ---- Bauteile
    public enum ToolClass { None, Wood, Stone, Metal }
    public static ToolClass ClassFor(Mat m) => m switch
    {
        Mat.Wood or Mat.Roof or Mat.Carpet => ToolClass.Wood,
        Mat.Plaster or Mat.Brick or Mat.Concrete or Mat.Glass => ToolClass.Stone,   // Glas: stumpfe Schläge (M2-27h)
        Mat.Steel => ToolClass.Metal,
        _ => ToolClass.None,
    };
    // ---- Blockschaden nach Vorbild (Lord 8.12.: „Haltbarkeit und Trefferpunkte von 7 days ableiten“, items.xml)
    /// <summary>Takt eines Nahkampfschlags im Spiel (Player._attackCd).</summary>
    public const float SwingSec = 0.55f;
    /// <summary>Vorbildwerte je Werkzeug: Blockschaden je Treffer und Schläge je Minute. Vorschlaghammer = meleeWpnSledgeT1IronSledgehammer (52, 34),
    /// Axt = meleeToolAxeT1IronFireaxe (47, 65), Spitzhacke = meleeToolPickT1IronPickaxe (42, 65), Stahlrohr/Keule/Machete = Schlagwaffen T1
    /// (meleeWpnClubT1BaseballBat 18, 52), ohne Werkzeug = meleeHandPlayer (2,2, 80).</summary>
    public static (float dmg, float apm) VorbildTool(string tool) => tool switch
    {
        "vorschlaghammer" => (52f, 34f), "axt" => (47f, 65f), "spitzhacke" => (42f, 65f), "rohr" or "keule" or "machete" => (18f, 52f), _ => (2.2f, 80f),
    };
    /// <summary>DamageModifier des Vorbilds je Werkstoffklasse (perc_add): Axt Stein/Metall −75 %, Spitzhacke Holz −80 %, Schlagwaffe/Hand Stein/Metall −50 %.</summary>
    public static float VorbildMod(string tool, ToolClass c) => (tool, c) switch
    {
        ("axt", ToolClass.Stone or ToolClass.Metal) => 0.25f,
        ("spitzhacke", ToolClass.Wood) => 0.2f,
        ("vorschlaghammer", _) => 1f,
        (_, ToolClass.Stone or ToolClass.Metal) when tool != "axt" && tool != "spitzhacke" => 0.5f,
        _ => 1f,
    };
    /// <summary>Schaden je Schlag im Spiel: gleicher Schaden je Sekunde wie im Vorbild (Vorbild-Treffer × Takt-Verhältnis), damit Zeiten bis zum Bruch passen.</summary>
    public static float BlockDamage(string tool, ToolClass c)
    {
        var (d, apm) = VorbildTool(tool);
        return d * VorbildMod(tool, c) * SwingSec / (60f / apm);
    }
    /// <summary>Bestes vorhandenes Werkzeug für die Werkstoffklasse (meister Schaden je Sekunde).</summary>
    public static readonly string[] BlockTools = { "vorschlaghammer", "spitzhacke", "axt", "rohr" };

    /// <summary>Wie gut ein Werkzeug zur Materialklasse passt (Ausbeute-Faktor).</summary>
    public static float Fit(ToolClass c, string tool) => c switch
    {
        ToolClass.Wood => tool switch { "axt" => 1f, "machete" => 0.8f, "vorschlaghammer" => 0.6f, "spitzhacke" => 0.6f, _ => 0.4f },
        ToolClass.Stone => tool switch { "vorschlaghammer" => 1f, "spitzhacke" => 0.9f, _ => 0.35f },
        ToolClass.Metal => tool switch { "vorschlaghammer" => 0.8f, "spitzhacke" => 0.6f, _ => 0.3f },
        _ => 0.5f,
    };

    /// <summary>Ausbeute eines zerstörten Bauteils (Volumen in m³). quality: Wirkfaktor des Werkzeugs (Qualität/Zustand).</summary>
    public static List<(string id, int n)> PieceYield(Mat m, float volume, string tool, float quality, Rng r)
    {
        var o = new List<(string, int)>();
        float f = Fit(ClassFor(m), tool) * Math.Clamp(quality, 0.5f, 1.5f);
        float v = Math.Clamp(volume, 0.05f, 4f);
        void Add(string id, float perM3)
        {
            float x = v * perM3 * f;
            int n = (int)MathF.Floor(x) + (r.Next() < x - MathF.Floor(x) ? 1 : 0);
            n = Math.Min(n, 12);
            if (n > 0) o.Add((id, n));
        }
        switch (m)
        {
            case Mat.Wood: Add("holz", 4f); break;
            case Mat.Roof: Add("holz", 1.5f); Add("schrott", 0.8f); break;
            case Mat.Plaster: Add("stein", 1.6f); Add("lehm", 1f); break;
            case Mat.Brick: Add("stein", 2.6f); break;
            case Mat.Concrete: Add("stein", 2f); Add("schrott", 0.6f); break;
            case Mat.Steel: Add("schrott", 5f); break;
            case Mat.Carpet: Add("stoff", 6f); break;
        }
        return o;
    }

    public static long TreeKey(int cx, int cz, int t) => ((long)(cx & 0xFFFFF) << 40) | ((long)(cz & 0xFFFFF) << 20) | (long)(t & 0xFFFFF);
}
