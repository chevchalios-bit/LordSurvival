using System;

namespace LordSurvival.Vehicles;

/// <summary>Eingaben eines Fahrers in einem Physiktakt.</summary>
public struct DriveInput
{
    /// <summary>−1 (bremsen/rückwärts) bis 1 (treten/Gas).</summary>
    public float Gas;
    /// <summary>−1 links bis 1 rechts (Tasten).</summary>
    public float Lenken;
    /// <summary>Gewünschte Fahrtrichtung aus dem Blick (Gierwinkel), NaN = keine; lenkt wie im Vorbild mit der Maus.</summary>
    public float BlickYaw;
    public bool Sprint, Handbremse;
    /// <summary>Springen (Leertaste in Fahrt, 7 Days hopForce): nur im Takt des Drückens.</summary>
    public bool Springen;
    /// <summary>Steigung in Fahrtrichtung (Sinus, positiv = bergauf).</summary>
    public float Steigung;
    /// <summary>Darf gesprintet werden (Ausdauer vorhanden).</summary>
    public bool Kraft;
}

/// <summary>
/// Fahrmodell für Zweiräder (Master v19 Kap. 11a „Realistische Fahrzeugsteuerung“): kinematisches Einspurmodell mit Radstand und
/// Lenkeinschlag, Anfahren/Bremsen/Rollen, Hangabtrieb, Kurvenneigung aus Querbeschleunigung, Rad- und Kurbeldrehung
/// (Freilauf: Kurbel steht beim Rollen). Ohne Szene testbar, fester Zeitschritt; wird von <see cref="Vehicle"/> genutzt.
/// </summary>
public sealed class TwoWheelSim
{
    public const float G = 9.81f;
    public readonly VehicleDef Def;
    /// <summary>Geschwindigkeit längs (m/s, negativ = rückwärts schieben).</summary>
    public float Speed;
    /// <summary>Gierwinkel (rad, Godot: 0 = Blick nach −Z).</summary>
    public float Yaw;
    /// <summary>Lenkwinkel (rad), Neigung (rad, positiv = nach rechts).</summary>
    public float Steer, Lean;
    /// <summary>Raddrehung (rad), Kurbeldrehung (rad).</summary>
    public float WheelAngle, CrankAngle;
    public bool Sprinting { get; private set; }
    /// <summary>Tritt gerade (Kurbel dreht mit).</summary>
    public bool Pedaling { get; private set; }
    /// <summary>Gepäck: Antrieb × Lastfaktor, Höchsttempo × TempoFaktor (1 = leer), vom Fahrzeug je Takt gesetzt.</summary>
    public float Lastfaktor = 1f, TempoFaktor = 1f;

    public TwoWheelSim(VehicleDef def) { Def = def; }

    private static float Wrap(float a)
    {
        while (a > MathF.PI) a -= 2 * MathF.PI;
        while (a < -MathF.PI) a += 2 * MathF.PI;
        return a;
    }

    /// <summary>Ein Takt. Gibt die Gierrate zurück (rad/s).</summary>
    public float Step(in DriveInput inp, float dt)
    {
        var d = Def;
        Sprinting = inp.Sprint && inp.Gas > 0.3f && inp.Kraft;
        float vmax = (Sprinting ? d.TempoSprint : d.Tempo) * TempoFaktor;
        float a = 0f;
        Pedaling = false;
        if (inp.Handbremse)
            a = -MathF.Sign(Speed) * d.Bremsen * 1.2f;
        else if (inp.Gas > 0.05f)
        {
            if (Speed < -0.05f) a = d.Bremsen;                         // rückwärts → erst anhalten
            else if (Speed < vmax)
            {
                // Antrieb nimmt zur Höchstgeschwindigkeit hin ab (Trittleistung begrenzt): am Hang stellt sich ein
                // langsameres Gleichgewicht ein (10 % Steigung ≈ 70 % Reisetempo), Sprint zieht stärker
                float k = 1f - Speed / vmax;
                a = inp.Gas * d.Beschleunigung * (Sprinting ? 1.4f : 1f) * k * Lastfaktor;
                Pedaling = true;
            }
            else { a = -d.Rollen * 2f; Pedaling = true; }               // über Soll (bergab): weiter treten, leicht bremsen
        }
        else if (inp.Gas < -0.05f)
        {
            if (Speed > 0.05f) a = -d.Bremsen * -inp.Gas;               // bremsen
            else a = Speed > -d.TempoRueck ? -1.5f : 0f;                // rückwärts schieben
        }
        else a = -MathF.Sign(Speed) * d.Rollen;                         // rollen lassen

        a -= G * inp.Steigung * 0.9f;                                   // Hangabtrieb (Masse kürzt sich, Fahrer + Rad)
        float before = Speed;
        Speed += a * dt;
        // Bremsen und Rollen kehren die Richtung nicht um (nur auf ebener Strecke; am Hang rollt das Rad zurück)
        bool aktiv = (inp.Gas > 0.05f && Speed > 0) || (inp.Gas < -0.05f && before <= 0.05f);
        if (!aktiv && before != 0 && MathF.Sign(before) != MathF.Sign(Speed) && MathF.Abs(inp.Steigung) < 0.02f) Speed = 0f;
        Speed = Math.Clamp(Speed, -d.TempoRueck, d.TempoSprint * 1.8f);
        if (MathF.Abs(Speed) < 0.02f && MathF.Abs(inp.Gas) < 0.05f && MathF.Abs(inp.Steigung) < 0.05f) Speed = 0f;

        // Lenkung: Tasten direkt, sonst zur Blickrichtung (wie im Vorbild); bei Tempo weniger Einschlag (stabil)
        float max = d.LenkMax * MathF.PI / 180f;
        // Einschlag bei Tempo durch die größte Schräglage begrenzt (Querbeschleunigung g·tan(NeigungMax)), wie ein echter Fahrer:
        // Fahrrad 24 km/h → ~7°, Radius ~9 m; Motorrad 44 km/h → ~5°, Radius ~17 m (vorher 2°/35 m: Lord 15.12. „lenkt keins wirklich“)
        float ayMax = G * MathF.Tan(MathF.Max(15f, d.NeigungMax) * MathF.PI / 180f);
        float speedLimit = MathF.Min(max, MathF.Atan(ayMax * d.Radstand / MathF.Max(1f, Speed * Speed)));
        float want;
        if (MathF.Abs(inp.Lenken) > 0.05f) want = -inp.Lenken * speedLimit;
        else if (!float.IsNaN(inp.BlickYaw) && MathF.Abs(Speed) > 0.1f)
        {
            float diff = Wrap(inp.BlickYaw - Yaw);
            // nötiger Einschlag, um die Abweichung in ~0,6 s abzubauen
            float yawRateWant = diff / 0.6f;
            want = MathF.Atan(yawRateWant * d.Radstand / MathF.Max(1f, MathF.Abs(Speed)));
            if (Speed < 0) want = -want;
            want = Math.Clamp(want, -speedLimit, speedLimit);
        }
        else want = 0f;
        float rate = d.LenkRate * MathF.PI / 180f * dt;
        Steer += Math.Clamp(want - Steer, -rate, rate);

        float yawRate = Speed * MathF.Tan(Steer) / d.Radstand;
        Yaw = Wrap(Yaw + yawRate * dt);

        // Kurvenneigung: tan(Neigung) = v·ω / g, geglättet; im Stand leicht zur Seite (Fuß am Boden)
        float leanWant = MathF.Atan(Speed * yawRate / G);
        float lmax = d.NeigungMax * MathF.PI / 180f;
        leanWant = Math.Clamp(-leanWant, -lmax, lmax);
        Lean += (leanWant - Lean) * MathF.Min(1f, dt * 6f);

        WheelAngle = Wrap(WheelAngle + Speed / d.Radradius * dt);
        if (Pedaling && d.Kurbel > 0) CrankAngle = Wrap(CrankAngle + Speed / d.Radradius * d.Kurbel * dt);
        return yawRate;
    }
}
