using System;

namespace LordSurvival.Vfx;

/// <summary>Trefferzone am Zombiekörper (Master v17 10 Trefferzonen; Lords Gore-Vorgabe 6.12.).</summary>
public enum HitZone : byte { Head, Jaw, Chest, Belly, ArmL, ArmR, LegL, LegR }

/// <summary>Waffenart entscheidet mit über Wunde und Abtrennen.</summary>
public enum WoundType : byte { Blunt, Blade, Bullet, Buckshot, Explosion }

/// <summary>
/// Gore-Zustand je Zombie: Bitmaske abgetrennter oder aufgerissener Bereiche und Blutmenge am Körper.
/// Beides wird für den VAT-Shader in INSTANCE_CUSTOM.a gepackt (ganzzahliger Teil Maske, Nachkomma Blut),
/// damit es bei einem Draw Call je Variante bleibt (Absprache mit dem Spiel-Thread 6.12.).
/// </summary>
public static class VfxGore
{
    // 12 Bereiche, Bit-Nummern sind auch die Bereichsnummern in den Zombiemodellen (Modell-Pipeline V3)
    public const int Head = 0, Jaw = 1, UpperArmL = 2, LowerArmL = 3, UpperArmR = 4, LowerArmR = 5,
                     ThighL = 6, ShinL = 7, ThighR = 8, ShinR = 9, Belly = 10, Chest = 11;
    public const int RegionCount = 12;
    public const int MaxMask = (1 << RegionCount) - 1;   // 4095

    public static readonly string[] RegionNames =
    {
        "Kopf", "Kiefer", "Oberarm links", "Unterarm links", "Oberarm rechts", "Unterarm rechts",
        "Oberschenkel links", "Unterschenkel links", "Oberschenkel rechts", "Unterschenkel rechts", "Bauch", "Brust",
    };

    /// <summary>Packt Maske (0–4095) und Blut (0–1) in einen Float. Blut wird auf 0–0,99 in Hundertsteln gelegt.</summary>
    public static float Pack(int mask, float blood)
    {
        mask = Math.Clamp(mask, 0, MaxMask);
        float b = MathF.Round(Math.Clamp(blood, 0f, 0.99f) * 100f) / 100f;
        return mask + b;
    }

    public static (int mask, float blood) Unpack(float v)
    {
        int m = (int)MathF.Floor(v + 0.001f);
        float b = MathF.Round((v - m) * 100f) / 100f;
        return (Math.Clamp(m, 0, MaxMask), Math.Clamp(b, 0f, 0.99f));
    }

    /// <summary>Zone aus Trefferhöhe über den Füßen (m, bei Größe 1,8 m) und Seitenversatz (m, + = rechts der Figur).</summary>
    public static HitZone ZoneFromHit(float height, float side, float scale = 1f)
    {
        float h = height / MathF.Max(0.5f, scale);
        if (h > 1.62f) return HitZone.Head;
        if (h > 1.50f) return HitZone.Jaw;
        if (h > 0.95f && MathF.Abs(side) > 0.2f * scale) return side > 0 ? HitZone.ArmR : HitZone.ArmL;
        if (h > 1.18f) return HitZone.Chest;
        if (h > 0.90f) return HitZone.Belly;
        return side >= 0 ? HitZone.LegR : HitZone.LegL;
    }

    /// <summary>
    /// Entscheidet, welcher Bereich bei einem Treffer abgeht oder aufreißt (Stufe V3 nutzt das Ergebnis).
    /// Hängt an Zone, Wucht (Schaden), Waffenart und verbleibenden Lebenspunkten. -1 = nichts trennt ab.
    /// roll ist eine Zufallszahl 0–1.
    /// </summary>
    public static int SeverRegion(HitZone z, WoundType w, float damage, float hpLeftFrac, float lowerPart, float roll, int gore)
    {
        if (gore < 2) return -1;
        float force = damage / 60f * (w switch { WoundType.Blade => 1.3f, WoundType.Buckshot => 1.4f, WoundType.Explosion => 2.5f, WoundType.Bullet => 0.8f, _ => 0.6f });
        float chance = Math.Clamp(force * (1.4f - Math.Clamp(hpLeftFrac, 0f, 1f)), 0f, 0.95f);
        // Rumpf reißt eher bei Schrot, Explosion und Klinge auf als bei stumpfen Schlägen
        if (z is HitZone.Chest or HitZone.Belly && w == WoundType.Blunt) chance *= 0.35f;
        if (roll >= chance) return -1;
        bool lower = lowerPart > 0.5f;
        return z switch
        {
            HitZone.Head => Head,
            HitZone.Jaw => Jaw,
            HitZone.Chest => Chest,
            HitZone.Belly => Belly,
            HitZone.ArmL => lower ? LowerArmL : UpperArmL,
            HitZone.ArmR => lower ? LowerArmR : UpperArmR,
            HitZone.LegL => lower ? ShinL : ThighL,
            HitZone.LegR => lower ? ShinR : ThighR,
            _ => -1,
        };
    }

    /// <summary>Ein Oberarm oder Oberschenkel nimmt den Unterteil mit.</summary>
    public static int WithChildren(int region) => region switch
    {
        UpperArmL => (1 << UpperArmL) | (1 << LowerArmL),
        UpperArmR => (1 << UpperArmR) | (1 << LowerArmR),
        ThighL => (1 << ThighL) | (1 << ShinL),
        ThighR => (1 << ThighR) | (1 << ShinR),
        Head => (1 << Head) | (1 << Jaw),
        _ => region >= 0 ? 1 << region : 0,
    };

    /// <summary>Kriechen ist nötig, sobald ein Bein (Ober- oder Unterschenkel) fehlt.</summary>
    public static bool MustCrawl(int mask) => (mask & ((1 << ThighL) | (1 << ShinL) | (1 << ThighR) | (1 << ShinR))) != 0;
}

/// <summary>Gore-Zustand aller Zombieplätze (Kapazität wie ZombieSim).</summary>
public sealed class GoreState
{
    public readonly ushort[] Mask;
    public readonly float[] Blood;
    public GoreState(int capacity) { Mask = new ushort[capacity]; Blood = new float[capacity]; }
    public void Reset(int i) { Mask[i] = 0; Blood[i] = 0; }
    public float Packed(int i) => VfxGore.Pack(Mask[i], Blood[i]);
    public void AddBlood(int i, float amount) => Blood[i] = MathF.Min(0.99f, Blood[i] + amount);
}
