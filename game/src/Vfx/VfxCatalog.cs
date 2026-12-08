using Godot;
using LordSurvival.World;

namespace LordSurvival.Vfx;

/// <summary>Oberfläche eines Treffers: bestimmt Splitter, Staub, Funken und Klang (Master v17 05, Z. 669).</summary>
public enum Surface : byte { Wood, Bark, Stone, Earth, Brick, Concrete, Plaster, Metal, Glass, Flesh, Water, Foliage }

/// <summary>Einstellungen eines Partikel-Ausstoßes: Anteile der vier Schichten und Farben.</summary>
public struct BurstSpec
{
    public float Chunks, Puff, Drops, Sparks, Trickle;   // 0–1 Anteil der Höchstmenge je Schicht
    public Color ChunkColor, PuffColor, DropColor;
    public float Speed;                         // Grundgeschwindigkeit m/s
    public float Size;                          // Größenfaktor
    public float Spread;                        // Streuwinkel in Grad
    public string Sound;                        // Klangschlüssel für den Sound Artist
}

public static class VfxCatalog
{
    public static readonly Color BloodDark = new(0.17f, 0.012f, 0.01f);       // altes, dunkles Zombieblut
    public static readonly Color BloodMist = new(0.26f, 0.03f, 0.025f, 0.7f);

    public static Surface FromMat(Mat m) => m switch
    {
        Mat.Wood or Mat.Roof => Surface.Wood,
        Mat.Brick => Surface.Brick,
        Mat.Concrete or Mat.Facade => Surface.Concrete,
        Mat.Plaster => Surface.Plaster,
        Mat.Steel => Surface.Metal,
        Mat.Carpet => Surface.Foliage,
        Mat.Glass => Surface.Glass,   // Glasblock M2-27h (Ober-QS P2-3)
        _ => Surface.Stone,
    };

    /// <summary>Ausstoß für einen Schlag oder Abbau auf eine Oberfläche; strength 0–1 (Wucht).</summary>
    public static BurstSpec Impact(Surface s, float strength)
    {
        float k = Mathf.Clamp(0.35f + strength * 0.65f, 0.2f, 1f);
        return s switch
        {
            Surface.Wood => new BurstSpec { Chunks = 0.7f * k, Puff = 0.25f * k, ChunkColor = new(0.62f, 0.48f, 0.30f), PuffColor = new(0.55f, 0.47f, 0.36f, 0.49f), Speed = 3.2f, Size = 1f, Spread = 55f, Sound = "abbau_holz" },
            Surface.Bark => new BurstSpec { Chunks = 0.8f * k, Puff = 0.2f * k, ChunkColor = new(0.33f, 0.25f, 0.18f), PuffColor = new(0.42f, 0.36f, 0.28f, 0.42f), Speed = 3.0f, Size = 1.1f, Spread = 50f, Sound = "abbau_baum" },
            Surface.Stone => new BurstSpec { Chunks = 0.6f * k, Puff = 0.7f * k, Sparks = 0.15f * k, ChunkColor = new(0.45f, 0.44f, 0.42f), PuffColor = new(0.58f, 0.57f, 0.54f, 0.70f), Speed = 3.6f, Size = 0.9f, Spread = 60f, Sound = "abbau_stein" },
            Surface.Earth => new BurstSpec { Chunks = 0.8f * k, Puff = 0.6f * k, ChunkColor = new(0.30f, 0.22f, 0.14f), PuffColor = new(0.42f, 0.33f, 0.22f, 0.63f), Speed = 2.4f, Size = 1.1f, Spread = 45f, Sound = "abbau_erde" },
            Surface.Brick => new BurstSpec { Chunks = 0.6f * k, Puff = 0.7f * k, ChunkColor = new(0.55f, 0.27f, 0.18f), PuffColor = new(0.62f, 0.43f, 0.34f, 0.70f), Speed = 3.4f, Size = 0.9f, Spread = 60f, Sound = "abbau_ziegel" },
            Surface.Concrete => new BurstSpec { Chunks = 0.5f * k, Puff = 0.9f * k, Sparks = 0.1f * k, ChunkColor = new(0.55f, 0.55f, 0.53f), PuffColor = new(0.68f, 0.68f, 0.66f, 0.77f), Speed = 3.6f, Size = 0.85f, Spread = 65f, Sound = "abbau_beton" },
            Surface.Plaster => new BurstSpec { Chunks = 0.4f * k, Puff = 0.9f * k, ChunkColor = new(0.85f, 0.83f, 0.78f), PuffColor = new(0.86f, 0.84f, 0.80f, 0.77f), Speed = 2.8f, Size = 0.8f, Spread = 65f, Sound = "abbau_putz" },
            Surface.Metal => new BurstSpec { Chunks = 0.08f * k, Puff = 0.1f * k, Sparks = 0.9f * k, ChunkColor = new(0.4f, 0.4f, 0.42f), PuffColor = new(0.5f, 0.5f, 0.5f, 0.28f), Speed = 5.5f, Size = 0.6f, Spread = 70f, Sound = "abbau_metall" },
            Surface.Glass => new BurstSpec { Chunks = 0.9f * k, Puff = 0.05f, ChunkColor = new(0.75f, 0.85f, 0.85f), PuffColor = new(0.8f, 0.8f, 0.8f, 0.21f), Speed = 3.5f, Size = 0.7f, Spread = 70f, Sound = "glas_bruch" },
            Surface.Foliage => new BurstSpec { Chunks = 0.6f * k, Puff = 0.1f * k, ChunkColor = new(0.30f, 0.36f, 0.16f), PuffColor = new(0.4f, 0.4f, 0.3f, 0.28f), Speed = 2.2f, Size = 1.2f, Spread = 70f, Sound = "abbau_laub" },
            Surface.Water => new BurstSpec { Drops = 0.9f * k, Puff = 0.4f * k, DropColor = new(0.75f, 0.82f, 0.85f, 0.7f), PuffColor = new(0.85f, 0.9f, 0.92f, 0.49f), Speed = 4.0f, Size = 1f, Spread = 35f, Sound = "wasser_spritzer" },
            _ => Flesh(strength),
        };
    }

    /// <summary>Blut beim Treffer am Zombie: Tropfen in Schlagrichtung, feiner Nebel, kaum Brocken.</summary>
    public static BurstSpec Flesh(float strength, float bloodScale = 1f)
    {
        float k = Mathf.Clamp(0.3f + strength * 0.7f, 0.2f, 1f) * bloodScale;
        return new BurstSpec
        {
            Drops = Mathf.Min(1f, 1.0f * k), Puff = 0.3f * k, Chunks = strength > 0.8f ? 0.15f * k : 0f,
            Trickle = strength > 0.35f ? Mathf.Min(1f, 0.5f + strength * 0.5f) * bloodScale : 0f,
            DropColor = BloodDark, PuffColor = BloodMist, ChunkColor = new(0.32f, 0.08f, 0.07f),
            Speed = 2.6f + strength * 2.2f, Size = 1.1f, Spread = 32f, Sound = "treffer_fleisch",
        };
    }

    /// <summary>Ein Bauteil bricht: viel Staub und größere Brocken.</summary>
    public static BurstSpec Break(Surface s)
    {
        var b = Impact(s, 1f);
        b.Chunks = Mathf.Min(1f, b.Chunks * 1.6f + 0.2f); b.Puff = 1f; b.Size *= 1.8f; b.Speed *= 0.8f; b.Spread = 85f;
        b.Sound = "bruch_" + s.ToString().ToLowerInvariant();
        return b;
    }
}
