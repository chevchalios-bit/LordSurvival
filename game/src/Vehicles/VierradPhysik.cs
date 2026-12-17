using System;

namespace LordSurvival.Vehicles;

/// <summary>
/// Rad-Physik-Kern für Fahrzeuge mit vier Rädern (Plan „Fahrzeugphysik à la SnowRunner“, Schritt 3; Master v19 Kap. 11a
/// „Realistische Fahrzeugsteuerung“: Masse, Schwerpunkt, Radstand, Antrieb, Lenkeinschlag, Bremsleistung je Fahrzeug).
/// Reine Rechnung ohne Szene (testbar): Feder/Dämpfer je Rad, Reifenkräfte mit Schräglauf und Reibungskreis,
/// Antrieb mit Leistungs- und Zugkraftgrenze, Bremse, Ackermann-Lenkung. Der Starrkörper selbst ist ein Jolt-RigidBody3D
/// (<see cref="Vehicle"/>, Datei Vehicle.Vierrad.cs), der diese Kräfte je Physiktakt bekommt.
/// </summary>
public static class VierradPhysik
{
    /// <summary>Schräglaufwinkel (rad), bei dem die Seitenkraft ihr Maximum erreicht.</summary>
    public const float SchraeglaufMax = 0.14f;   // ≈ 8°, typisch für Stollen-/Geländereifen
    /// <summary>Rollwiderstand (Anteil der Radlast).</summary>
    public const float RollBeiwert = 0.018f;

    /// <summary>Federrate (N/m) je Rad, sodass das Fahrzeug in Ruhe genau den halben Federweg einfedert.</summary>
    public static float Federrate(VehicleDef d, float masse) => masse * TwoWheelSim.G / 4f / d.Federweg;

    /// <summary>Dämpfung (N·s/m) je Rad aus Dämpfungsmaß ζ.</summary>
    public static float Daempfer(VehicleDef d, float masse) => 2f * d.Daempfung * MathF.Sqrt(Federrate(d, masse) * masse / 4f);

    /// <summary>Normalkraft eines Rads: Feder (Weg ab voll ausgefedert) + Dämpfer + Anschlag; nie negativ (Rad zieht nicht).</summary>
    /// <param name="einfederung">Weg ab voll ausgefedert (m), 0 … 2·Federweg.</param>
    /// <param name="einfederTempo">Änderung je Sekunde (positiv = federt ein).</param>
    public static float Radlast(VehicleDef d, float masse, float einfederung, float einfederTempo)
    {
        float k = Federrate(d, masse);
        float f = k * einfederung + Daempfer(d, masse) * einfederTempo;
        float anschlag = einfederung - 2f * d.Federweg * 0.9f;
        if (anschlag > 0f) f += k * 12f * anschlag;   // Gummianschlag in den letzten 10 %
        return MathF.Max(0f, f);
    }

    /// <summary>Seitenkraft (N) aus Schräglauf: linear bis <see cref="SchraeglaufMax"/>, danach leicht abfallend (Rutschen, 85 %).
    /// Bei kleinem Tempo zusätzlich auf die Kraft begrenzt, die das Quergleiten in einem Takt aufhebt (kein Zittern im Stand).</summary>
    public static float Seitenkraft(float vLaengs, float vQuer, float radlast, float haftung, float masseRad, float dt)
    {
        float alpha = MathF.Atan2(vQuer, MathF.Max(MathF.Abs(vLaengs), 1.0f));
        float a = MathF.Abs(alpha);
        float kurve = a <= SchraeglaufMax ? a / SchraeglaufMax : MathF.Max(0.85f, 1f - (a - SchraeglaufMax) * 0.6f);
        float f = haftung * radlast * kurve;
        float stopp = MathF.Abs(vQuer) * masseRad / dt * 0.8f;
        return -MathF.Sign(vQuer) * MathF.Min(f, stopp);
    }

    /// <summary>Reibungskreis: Längs- und Seitenkraft gemeinsam höchstens Haftung·Radlast. Gibt den Faktor zurück (≤ 1, 1 = Haftung reicht).</summary>
    public static float Reibungskreis(ref float fLaengs, ref float fQuer, float radlast, float haftung)
    {
        float max = haftung * radlast;
        float f = MathF.Sqrt(fLaengs * fLaengs + fQuer * fQuer);
        if (f <= max || f < 1e-4f) return 1f;
        float s = max / f; fLaengs *= s; fQuer *= s; return s;
    }

    /// <summary>Antriebskraft gesamt (N) aus Leistung und Zugkraftgrenze; über der Höchstgeschwindigkeit nimmt das Gas ab (Regler).</summary>
    public static float Antrieb(VehicleDef d, float gas, float vLaengs, bool vollgas, float tempoFaktor = 1f)
    {
        if (gas <= 0f) return 0f;
        float vmax = (vollgas ? d.TempoSprint : d.Tempo) * tempoFaktor;   // überladen: Höchsttempo sinkt (Vehicle.TempoFaktor)
        float regler = Math.Clamp((vmax - vLaengs) / 1.5f, 0f, 1f);
        return gas * regler * MathF.Min(d.Zugkraft, d.LeistungKW * 1000f / MathF.Max(MathF.Abs(vLaengs), 1f));
    }

    /// <summary>Ackermann: Einschlag des linken und rechten Vorderrads (rad, positiv = links) für den mittleren Einschlag.</summary>
    public static (float links, float rechts) Ackermann(float mitte, float radstand, float spur)
    {
        if (MathF.Abs(mitte) < 1e-4f) return (mitte, mitte);
        float r = radstand / MathF.Tan(mitte);                  // Kurvenradius Hinterachsmitte (positiv = Linkskurve)
        return (MathF.Atan(radstand / (r - spur * 0.5f)), MathF.Atan(radstand / (r + spur * 0.5f)));
    }

    /// <summary>Haftung am Untergrund: trocken fest 1,0 … weicher, nasser Boden (Schlamm) 0,45. Weich 0–1, Nässe 0–1.</summary>
    public static float Untergrund(float grund, float weich, float naesse)
        => grund * (1f - 0.25f * weich - 0.12f * naesse - 0.18f * weich * naesse);
}
