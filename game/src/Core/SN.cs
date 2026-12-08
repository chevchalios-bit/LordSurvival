using System.Collections.Generic;
using Godot;

namespace LordSurvival.Core;

/// <summary>
/// Zwischengespeicherte StringName (Leistungsprüfer LP-5): Godot wandelt jeden String bei IsActionPressed/SetShaderParameter
/// in einen neuen StringName um – je Aufruf eine Belegung samt GC-Handle. Hier einmal anlegen, danach nur nachschlagen.
/// Nur aus dem Haupt-Thread aufrufen.
/// </summary>
public static class SN
{
    private static readonly Dictionary<string, StringName> _cache = new();

    public static StringName S(string s)
    {
        if (!_cache.TryGetValue(s, out var n)) _cache[s] = n = new StringName(s);
        return n;
    }

    /// <summary>Gürtelplätze „slot1“…„slot10“ ohne Textverkettung je Ereignis.</summary>
    public static readonly StringName[] Slot = Make();

    private static StringName[] Make()
    {
        var a = new StringName[11];
        for (int i = 1; i <= 10; i++) a[i] = new StringName("slot" + i);
        return a;
    }
}
