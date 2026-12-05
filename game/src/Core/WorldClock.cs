using System;

namespace LordSurvival.Core;

/// <summary>
/// Eine Weltuhr für alles (Kapitel 01 "Zeit"): Tageslicht, Wetter, Horden und Ereignisse leiten sich hiervon ab.
/// Die Spielzeit läuft in Spielminuten. Pausen halten die Uhr an; Zeitsprünge laufen über <see cref="Skip"/>.
/// </summary>
public sealed class WorldClock
{
    /// <summary>Reale Minuten pro Spieltag (einstellbar).</summary>
    public double RealMinutesPerDay = 60.0;

    /// <summary>Spielminuten seit Weltbeginn. Start: Tag 1, 07:30.</summary>
    public double GameMinutes = 7.5 * 60.0;

    public bool Paused;

    public double GameMinutesPerRealSecond => 1440.0 / (RealMinutesPerDay * 60.0);

    public int Day => (int)(GameMinutes / 1440.0) + 1;
    public double HourOfDay => (GameMinutes % 1440.0) / 60.0;
    public double TotalHours => GameMinutes / 60.0;

    /// <summary>Tageslicht 0..1 aus dem Sonnenstand (Sonnenaufgang 6 Uhr, Untergang 20 Uhr).</summary>
    public float Daylight
    {
        get
        {
            float s = SunElevation;
            return Math.Clamp((s + 0.08f) / 0.35f, 0f, 1f);
        }
    }

    /// <summary>Sinus der Sonnenhöhe, -1..1.</summary>
    public float SunElevation
    {
        get
        {
            double h = HourOfDay;
            // Tag 06:00 bis 20:00 (14 Stunden)
            double t = (h - 6.0) / 14.0; // 0..1 während des Tages
            if (t >= 0 && t <= 1) return (float)Math.Sin(t * Math.PI) * 0.92f;
            double n = t < 0 ? (t + 24.0 / 14.0) : t; // Nacht
            double nt = (n - 1.0) / (10.0 / 14.0); // 0..1 in der Nacht
            return -(float)Math.Sin(Math.Clamp(nt, 0, 1) * Math.PI) * 0.6f;
        }
    }

    /// <summary>Sonnenrichtung (Azimut) in Radiant: Osten am Morgen, Westen am Abend.</summary>
    public float SunAzimuth => (float)((HourOfDay - 6.0) / 14.0 * Math.PI);

    public bool IsNight => Daylight < 0.15f;

    public void Advance(double realSeconds)
    {
        if (Paused) return;
        GameMinutes += realSeconds * GameMinutesPerRealSecond;
    }

    public void Skip(double gameMinutes) => GameMinutes += Math.Max(0, gameMinutes);

    public string Format()
    {
        double h = HourOfDay;
        int hh = (int)h, mm = (int)((h - hh) * 60);
        return $"Tag {Day} · {hh:00}:{mm:00}";
    }
}
