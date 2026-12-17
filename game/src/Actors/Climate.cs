using LordSurvival.Env;
using System;

namespace LordSurvival.Actors;

/// <summary>Eingaben für die Körpertemperatur (aus Weltuhr, Wetter und Standort der Figur).</summary>
public struct ClimateInput
{
    public float Hour;            // 0..24 Weltuhr
    public WeatherKind Weather;
    public bool Indoors;
    public bool NearFire;         // Feuerzelle/Lagerfeuer in Reichweite
    public float Insulation;      // Kleidung 0..1 (0 = nichts, 1 = Winterkleidung); Kleidungssystem folgt, bis dahin 0
    public float BiomeOffset;     // °C auf die Außentemperatur (Brandgebiet +, Hochgebirge −)
}

/// <summary>
/// Kälte, Hitze und Wetterbelastung (Master v19 Kap. 02 Überleben, GD-03, Lücke aus VERGLEICHSLISTE_7DTD_UL).
/// Rein rechnend, ohne Szene, damit testbar. Alle Zahlen sind ANNAHMEN: Undead Legacy führt die Kerntemperatur
/// (`ulmTempCore`, Hitze Stufe 1 bei 4 &lt; Wert &lt; 8, Buff `buffStatusCheck01`), die Werte liegen aber in UndeadLegacy.dll
/// und sind aus den XML-Dateien nicht lesbar. Übernommen ist nur das Prinzip (Kernwert mit Stufen für Kälte und Hitze,
/// Wetter und Nässe wirken, Kleidung schützt). Alles hängt am Schalter „temperatur“ (Standard aus) und am Regler „temperatur_staerke“.
/// </summary>
public static class Climate
{
    public const float Normal = 37f;

    /// <summary>Außentemperatur in °C (Annahme): Tagesgang mit Tiefpunkt 4 Uhr und Höchstwert 15 Uhr, Wetter senkt.</summary>
    public static float Outdoor(float hour, WeatherKind w, float biomeOffset)
    {
        float cyc = 0.5f - 0.5f * MathF.Cos((hour - 4f) / 24f * MathF.PI * 2f);   // 0 bei 4 Uhr, 1 bei 16 Uhr
        float t = 5f + 15f * cyc + biomeOffset;
        t += w switch { WeatherKind.Bewoelkt => -2f, WeatherKind.Regen => -4f, WeatherKind.Nebel => -3f, WeatherKind.Gewitter => -5f, _ => 0f };
        return t;
    }

    /// <summary>Gefühlte Temperatur: Gebäude puffern, Feuer wärmt, Kleidung schützt (nur gegen Kälte), Nässe kühlt.</summary>
    public static float Felt(in ClimateInput c, float bodyWet)
    {
        float t = Outdoor(c.Hour, c.Weather, c.BiomeOffset);
        if (c.Indoors) t = t + (18f - t) * 0.6f;               // drinnen Annäherung an 18 °C
        if (c.NearFire) t += 14f;
        if (t < 18f) t = MathF.Min(18f, t + c.Insulation * 14f);   // Schutz hebt höchstens auf 18 °C
        t -= bodyWet * 8f * (t < 22f ? 1f : 0.5f);              // Nässe kühlt, bei Hitze weniger
        return t;
    }

    /// <summary>Kerntemperatur, zu der der Körper strebt (Komfortbereich 10–30 °C gefühlt = 37).</summary>
    public static float Target(float felt)
    {
        if (felt < 10f) return MathF.Max(30f, Normal - (10f - felt) * 0.35f);
        if (felt > 30f) return MathF.Min(42f, Normal + (felt - 30f) * 0.3f);
        return Normal;
    }

    /// <summary>Nässe des Körpers 0..1: steigt im Regen im Freien, trocknet sonst (Annahme: voll nass in ~10 Spielminuten Regen).</summary>
    public static float WetStep(float wet, WeatherKind w, bool indoors, bool nearFire, float gameMinutes)
    {
        bool rain = !indoors && (w == WeatherKind.Regen || w == WeatherKind.Gewitter);
        if (rain) return MathF.Min(1f, wet + gameMinutes * (w == WeatherKind.Gewitter ? 0.14f : 0.1f));
        return MathF.Max(0f, wet - gameMinutes * (nearFire ? 0.08f : indoors ? 0.03f : 0.015f));
    }

    public static int ColdStage(float core) => core < 33f ? 3 : core < 35f ? 2 : core < 36f ? 1 : 0;
    public static int HeatStage(float core) => core > 40.5f ? 3 : core > 39f ? 2 : core > 38f ? 1 : 0;
}
