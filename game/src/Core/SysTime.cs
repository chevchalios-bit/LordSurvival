using System.Diagnostics;

namespace LordSurvival.Core;

/// <summary>
/// Zeiten je System für die Leistungsmessung nach 10d (Budget je System in docs/LEISTUNG.md).
/// Nur während eines Messlaufs aktiv (On), sonst kostet jeder Aufruf nur einen Vergleich.
/// Die Werte sammeln sich über ein Bild und werden vom Messlauf je Bild abgeholt und zurückgesetzt.
/// </summary>
public static class SysTime
{
    public static bool On;
    public static double KiMs, KlangMs, VfxMs, LogikMs, PhysikSkriptMs;

    public static long Start() => On ? Stopwatch.GetTimestamp() : 0;

    private static double Since(long t0) => (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;

    public static void Ki(long t0) { if (t0 != 0) KiMs += Since(t0); }
    public static void Klang(long t0) { if (t0 != 0) KlangMs += Since(t0); }
    public static void Vfx(long t0) { if (t0 != 0) VfxMs += Since(t0); }

    public static void Logik(long t0) { if (t0 != 0) LogikMs += Since(t0); }
    public static void PhysikSkript(long t0) { if (t0 != 0) PhysikSkriptMs += Since(t0); }

    public static void Reset() { KiMs = 0; KlangMs = 0; VfxMs = 0; LogikMs = 0; PhysikSkriptMs = 0; }
}
