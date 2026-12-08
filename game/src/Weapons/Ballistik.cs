using System;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>
/// Schusswaffen-Grundregeln (Grundgerüst Makarov, Lord 8.12.): Treffer per Strahl, Streuung je Haltung, Schadensabfall,
/// Magazin und Nachladen. Reine Rechenfunktionen ohne Szene, damit sie getestet werden können.
/// Echte Geschosse mit Flugzeit und Fall folgen in W4; bei Pistolenentfernungen bis 45 m ist der Fall kleiner als 2 cm.
/// </summary>
public static class Ballistik
{
    /// <summary>Schaden nach Entfernung: voll bis abfall_ab, danach linear bis 50 % an der Höchstreichweite, dahinter 0.</summary>
    public static float Damage(WeaponDef d, float dist)
    {
        if (dist > d.Reichweite) return 0f;
        if (dist <= d.AbfallAb || d.Reichweite <= d.AbfallAb) return d.Schaden;
        float f = (dist - d.AbfallAb) / (d.Reichweite - d.AbfallAb);
        return d.Schaden * (1f - 0.5f * f);
    }

    /// <summary>Streuwinkel in Grad (Kegel-Halbwinkel) je Haltung, nach Lords Werten (Gehen 1,5×, Rennen 2,2×, Ducken 0,8×, Zielen 0,38×)
    /// und Folgeschüssen (bis zum Faktor SerienFaktor, klingt mit der Kadenz ab).</summary>
    public static float Spread(WeaponDef d, bool moving, bool running, bool crouching, bool aiming, float serie)
    {
        float m = running ? 2.2f : moving ? 1.5f : 1f;
        if (crouching) m *= 0.8f;
        if (aiming) m *= 0.38f;
        return d.Streuung * m * (1f + (d.SerienFaktor - 1f) * Math.Clamp(serie, 0f, 1f));
    }

    /// <summary>Schussrichtung mit Streuung: gleichmäßig über die Kreisfläche des Kegels (rnd liefert zwei Werte 0–1).</summary>
    public static Vector3 Scatter(Vector3 fwd, float deg, float u, float v)
    {
        fwd = fwd.Normalized();
        var side = MathF.Abs(fwd.Y) > 0.95f ? Vector3.Right : fwd.Cross(Vector3.Up).Normalized();
        var up = side.Cross(fwd).Normalized();
        float r = MathF.Tan(Mathf.DegToRad(deg)) * MathF.Sqrt(u), a = MathF.Tau * v;
        return (fwd + side * (r * MathF.Cos(a)) + up * (r * MathF.Sin(a))).Normalized();
    }

    /// <summary>Nachladen: wie viele Patronen aus dem Vorrat ins Magazin gehen.</summary>
    /// <summary>Geladener Magazinstand aus einem Spielstand: nie unter 0 und nie über die Magazingröße (Master 13b, P2 Ober-QS 8.12.).</summary>
    public static int SavedRounds(int gespeichert, int magazin) => Math.Clamp(gespeichert, 0, Math.Max(0, magazin));
    public static int ReloadCount(int imMagazin, int magazin, int vorrat) => Math.Max(0, Math.Min(magazin - imMagazin, vorrat));

    /// <summary>Kürzester Abstand zwischen zwei Schüssen (s) aus der Kadenz (Schuss/min).</summary>
    public static float ShotInterval(WeaponDef d) => d.Kadenz > 0 ? 60f / d.Kadenz : d.Dauer;
}
