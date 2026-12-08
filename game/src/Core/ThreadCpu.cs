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
    [DllImport("kernel32.dll")] private static extern bool GetThreadTimes(IntPtr h, out long creation, out long exit, out long kernel, out long user);

    [StructLayout(LayoutKind.Sequential)] private struct TimeSpec { public long Sec; public long Nsec; }
    [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int ClockGetTime(int clk, out TimeSpec ts);
    private const int ClockThreadCputimeId = 3;

    private static readonly bool Win = OperatingSystem.IsWindows();
    private static bool _kaputt;

    /// <summary>CPU-Zeit (Nutzer + Kern) des aktuellen Threads in ms; −1, wenn nicht verfügbar.</summary>
    public static double Ms()
    {
        if (_kaputt) return -1;
        try
        {
            if (Win) return GetThreadTimes(GetCurrentThread(), out _, out _, out long k, out long u) ? (k + u) / 10000.0 : -1;
            return ClockGetTime(ClockThreadCputimeId, out var ts) == 0 ? ts.Sec * 1000.0 + ts.Nsec / 1e6 : -1;
        }
        catch (Exception) { _kaputt = true; return -1; }
    }
}
