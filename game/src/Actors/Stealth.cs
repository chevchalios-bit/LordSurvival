using System;

namespace LordSurvival.Actors;

/// <summary>
/// Verstohlenheit nach Lords Mod (Stand 13.11., Zahlen laut docs/VERGLEICHSLISTE, dort aus der Mod-Übergabe gelesen): Ducken und Stillstehen macht „fast unsichtbar“:
/// Licht ×0,02, Lärm ×0,1, höchstens 5 Minuten, danach 1 Stunde Sperre; endet bei Angriff oder Schaden, kein Hinterhalt-Bonus.
/// Annahmen: Zeiten in Echtzeit-Sekunden; die Sperre gilt nur nach Ablauf der 5 Minuten, nicht nach Bewegen/Angriff/Schaden.
/// Schalter „verstohlenheit“ (Standard aus).
/// </summary>
public sealed class Stealth
{
    public const float LightMul = 0.02f, NoiseMul = 0.1f, MaxSeconds = 300f, LockSeconds = 3600f;
    public float Active, Lock;
    public bool On => Active > 0f;

    /// <summary>Ein Schritt. Gibt true zurück, solange die Tarnung gilt.</summary>
    public bool Tick(float dt, bool enabled, bool crouching, bool still)
    {
        if (Lock > 0f) Lock = MathF.Max(0f, Lock - dt);
        if (!enabled || !crouching || !still || Lock > 0f) { Active = 0f; return false; }
        // Tarnung läuft; Active zählt hoch bis zur Höchstdauer
        Active += dt;
        if (Active >= MaxSeconds) { Active = 0f; Lock = LockSeconds; return false; }
        return true;
    }

    /// <summary>Angriff oder Schaden beendet die Tarnung (ohne Sperre).</summary>
    public void Break() { Active = 0f; }
}
