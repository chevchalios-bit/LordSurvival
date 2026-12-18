using System;

namespace LordSurvival.Actors;

/// <summary>
/// Kraftangriff (Sekundärschlag) nach Undead Legacy (WERTE_7DTD_SPIELER.md, Abschnitt UL): Ausdauerkosten doppelt,
/// danach Regenerationspause als Zähler 0,4 s plus 0,4 s je unterschrittener Schwelle (80/60/40/20 % Ausdauer), höchstens 2 s.
/// Schadensfaktor ist eine ANNAHME (kein Wert in den Dateien). Noch nicht in Eingabe und Rig verdrahtet (braucht PC-Prüfung).
/// </summary>
public static class PowerAttack
{
    public const float CostFactor = 2f, DamageFactor = 1.5f;
    public static float Cost(float primaryCost) => primaryCost * CostFactor;

    /// <summary>Pause ohne Regeneration in Sekunden; staminaFraction 0..1 zum Zeitpunkt des Schlags.</summary>
    public static float StunSeconds(float staminaFraction)
    {
        float s = 0.4f;
        foreach (float th in new[] { 0.8f, 0.6f, 0.4f, 0.2f }) if (staminaFraction < th) s += 0.4f;
        return MathF.Min(2f, s);
    }
}
