using System;

namespace LordSurvival.World;

/// <summary>
/// Bodenarten (Lord 18.12.: Bodenphysik wie Dirt Town, Stufe 1 nur die Tabelle). Reine Rechnung ohne Szene, noch nirgends verdrahtet.
/// Je Art: Grundhaftung, Tragkraft und Wasseraufnahme. Nässe 0–1 senkt Haftung und Tragkraft je nach Art.
/// Ergebnisse sind ein Entwurf (Schätzwerte), Abgleich mit <see cref="Vehicles.VierradPhysik.Untergrund"/> und echten Reifen später.
/// </summary>
public static class BodenArten
{
    public enum Art { Humus, Lehm, Sand, Fels }

    /// <summary>Grundhaftung trocken (1 = fest), Tragkraft trocken (1 = trägt alles), Nässeempfindlichkeit (0 = egal, 1 = sehr).</summary>
    public static (float haftung, float trag, float nass) Werte(Art a) => a switch
    {
        Art.Humus => (0.80f, 0.60f, 0.70f),
        Art.Lehm => (0.85f, 0.75f, 1.00f),
        Art.Sand => (0.70f, 0.50f, 0.25f),
        _ => (1.00f, 1.00f, 0.05f),
    };

    public static float Haftung(Art a, float naesse)
    {
        var (h, _, n) = Werte(a);
        return h * (1f - 0.55f * n * Math.Clamp(naesse, 0f, 1f));
    }

    public static float Tragkraft(Art a, float naesse)
    {
        var (_, t, n) = Werte(a);
        return t * (1f - 0.65f * n * Math.Clamp(naesse, 0f, 1f));
    }
}
