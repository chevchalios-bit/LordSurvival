using System;
using System.Text;

namespace LordSurvival.Core;

/// <summary>
/// Speicherbelegung je Spielabschnitt (Leistungsprüfer LP-1, Master 10d: GC-Gen1-Spitzen alle ~42 s).
/// Misst GC.GetAllocatedBytesForCurrentThread zwischen festen Marken im Haupt-Thread und die Gesamtbelegung aller Threads.
/// Selbst belegungsfrei (feste Felder); Bericht nur am Messende. Immer an, Kosten je Marke ~20 ns.
/// </summary>
public static class AllocProbe
{
    public const int Slots = 24;
    private static readonly string[] _names = new string[Slots];
    private static readonly long[] _bytes = new long[Slots];
    private static long _last, _frames, _total0, _main0;
    private static bool _on;

    public static void Start()
    {
        Array.Clear(_bytes);
        _frames = 0; _on = true;
        _total0 = GC.GetTotalAllocatedBytes(false);
        _main0 = GC.GetAllocatedBytesForCurrentThread();
        _last = _main0;
    }

    public static void Stop() => _on = false;

    /// <summary>Beginn eines Abschnitts: Belegung seit der letzten Marke zählt zu „zwischen den Marken“ (Slot 0).</summary>
    public static void Begin()
    {
        if (!_on) return;
        long now = GC.GetAllocatedBytesForCurrentThread();
        _bytes[0] += now - _last; _names[0] ??= "außerhalb der Marken (Godot-Aufrufe, andere Knoten)";
        _last = now;
    }

    /// <summary>Ende eines Abschnitts: Belegung seit der letzten Marke zählt zu diesem Slot.</summary>
    public static void Mark(int slot, string name)
    {
        if (!_on) return;
        long now = GC.GetAllocatedBytesForCurrentThread();
        _bytes[slot] += now - _last; _names[slot] ??= name;
        _last = now;
    }

    public static void Frame() { if (_on) _frames++; }

    public static long MainBytes => GC.GetAllocatedBytesForCurrentThread() - _main0;
    public static long TotalBytes => GC.GetTotalAllocatedBytes(false) - _total0;

    /// <summary>Bericht: KB je Bild je Abschnitt, absteigend.</summary>
    public static string Report()
    {
        long fr = Math.Max(1, _frames);
        var sb = new StringBuilder();
        sb.Append($"Speicherbelegung je Bild (LP-1): alle Threads {TotalBytes / 1024.0 / fr:0.0} KB, Haupt-Thread {MainBytes / 1024.0 / fr:0.0} KB über {fr} Bilder\n");
        var idx = new int[Slots];
        for (int i = 0; i < Slots; i++) idx[i] = i;
        Array.Sort(idx, (a, b) => _bytes[b].CompareTo(_bytes[a]));
        foreach (int i in idx)
            if (_names[i] != null && _bytes[i] > 0)
                sb.Append($"  {_bytes[i] / 1024.0 / fr,8:0.00} KB  {_names[i]}\n");
        return sb.ToString();
    }
}
