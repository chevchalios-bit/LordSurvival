using System;
using System.Runtime.InteropServices;

namespace LordSurvival.Core;

/// <summary>
/// CPU-Zeit des aufrufenden Threads in ms (Hauptfaden), ohne Speicherbelegung.
/// Für die Ruckler-Zuordnung (LP-13): Ist ein langes Bild deutlich länger als die CPU-Zeit des Hauptfadens,
/// hat der Hauptfaden gewartet (GPU/Treiber, Sperre, Physik-Hilfsfäden) oder Windows hat ihn verdrängt.
/// </summary>
public static class ThreadCpu
{
    [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentThread();
    // GetThreadTimes zählt unter Windows nur in 15,625-ms-Schritten (PC-Lauf O 8.12.) → Taktzähler des Threads, einmal geeicht
    [DllImport("kernel32.dll")] private static extern bool QueryThreadCycleTime(IntPtr h, out ulong cycles);
    private static double _zyklenJeMs = -1;

    [StructLayout(LayoutKind.Sequential)] private struct TimeSpec { public long Sec; public long Nsec; }
    [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int ClockGetTime(int clk, out TimeSpec ts);
    private const int ClockThreadCputimeId = 3;

    private static readonly bool Win = OperatingSystem.IsWindows();
    private static bool _kaputt;

    /// <summary>Takte je ms des Threads: 20 ms voll rechnen und Takte gegen die Uhr stellen (beim ersten Aufruf, vor der Messung).</summary>
    private static void Eichen()
    {
        var h = GetCurrentThread();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (!QueryThreadCycleTime(h, out ulong c0)) { _zyklenJeMs = 0; return; }
        double x = 0;
        while ((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency < 20) x += Math.Sqrt(x + 1);
        QueryThreadCycleTime(h, out ulong c1);
        double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        _zyklenJeMs = x >= 0 && ms > 0 ? (c1 - c0) / ms : 0;
    }

    /// <summary>Eicht einmal beim Laden (Main._Ready), damit die 20 ms nie in ein Spielbild fallen (Code-QS P2, Regel R).</summary>
    public static void Vorbereiten() => Ms();

    /// <summary>CPU-Zeit (Nutzer + Kern) des aktuellen Threads in ms; −1, wenn nicht verfügbar.</summary>
    public static double Ms()
    {
        if (_kaputt) return -1;
        try
        {
            if (Win)
            {
                if (_zyklenJeMs < 0) Eichen();
                return _zyklenJeMs > 0 && QueryThreadCycleTime(GetCurrentThread(), out ulong c) ? c / _zyklenJeMs : -1;
            }
            return ClockGetTime(ClockThreadCputimeId, out var ts) == 0 ? ts.Sec * 1000.0 + ts.Nsec / 1e6 : -1;
        }
        catch (Exception) { _kaputt = true; return -1; }
    }
}
