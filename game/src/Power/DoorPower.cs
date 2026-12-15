using System;

namespace LordSurvival.Power;

/// <summary>
/// Stromregel für Türen und Tore (Lord 15.12. 10:06: „bestimmte Türen/Tore nur mit Strom – alle aus Stahl oder sehr dick/schwer“;
/// UL: ULM_PoweredDoor, RequiredPower 5). Datenquelle je Block: Index neue_bloecke.json (braucht_strom, strom_fallback,
/// kurbel.umdrehungen_gesamt), Schnittstelle docs/qs/TOR_KURBEL_SCHNITTSTELLE.md (Block-Bauer).
/// </summary>
public static class DoorPower
{
    public enum Mode : byte { Frei, NurStrom, StromOderKurbel }
    public enum Drive : byte { Hand, Motor, Kurbel, Gesperrt }

    /// <summary>Holz-/Leichttüren: Frei. braucht_strom ohne Kurbel: NurStrom. braucht_strom + strom_fallback "handkurbel": StromOderKurbel.</summary>
    public static Mode FromIndex(bool brauchtStrom, string stromFallback)
        => !brauchtStrom ? Mode.Frei : stromFallback == "handkurbel" ? Mode.StromOderKurbel : Mode.NurStrom;

    /// <summary>Wie lässt sich die Tür gerade bewegen? Mit Strom fährt der Motor; ohne Strom Kurbel (wenn vorhanden), sonst gesperrt.</summary>
    public static Drive Resolve(Mode m, bool powered) => m switch
    {
        Mode.Frei => Drive.Hand,
        _ when powered => Drive.Motor,
        Mode.StromOderKurbel => Drive.Kurbel,
        _ => Drive.Gesperrt,
    };

    /// <summary>Kurbeln (Schnittstelle §5.3): Δφ im Uhrzeigersinn öffnet, Gegenrichtung schließt. Ergebnis 0 = zu, 1 = offen.</summary>
    public static float Crank(float progress, float deltaRadClockwise, float turnsTotal)
        => Math.Clamp(progress + deltaRadClockwise / (2f * MathF.PI * MathF.Max(turnsTotal, 1f)), 0f, 1f);

    /// <summary>Motorfahrt: Torposition je Sekunde (strom.json tueren.motor_s_je_meter, Torhöhe in m).</summary>
    public static float MotorStep(float progress, bool open, float dt, float doorHeightM)
    {
        float speed = 1f / MathF.Max(0.1f, PowerData.D.Doors.MotorSecPerMeter * MathF.Max(doorHeightM, 1f));
        return Math.Clamp(progress + (open ? speed : -speed) * dt, 0f, 1f);
    }
}
