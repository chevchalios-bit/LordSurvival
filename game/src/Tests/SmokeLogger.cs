using System;
using System.Collections.Generic;
using System.Threading;
using Godot;

namespace LordSurvival;

/// <summary>Regel G-Rauch (Code-QS 8.12. P1): zählt jede vom Motor gemeldete Ausnahme und jeden Fehler während des Rauchtests,
/// auch aus _Process anderer Knoten. Fehlende importierte Dateien (Cloud ohne vollständigen Import) zählen getrennt als Umgebung.
/// Kann aus jedem Faden gerufen werden.</summary>
public partial class SmokeLogger : Logger
{
    public int Errors, Environment;
    private readonly List<string> _first = new();
    private readonly object _lock = new();
    public IReadOnlyList<string> First { get { lock (_lock) return _first.ToArray(); } }

    private static readonly string[] EnvMarks = { "Unable to open file", "Failed loading resource", "Error loading resource", "Cannot open file" };

    /// <summary>Einordnung einer Motormeldung: 0 = zählt nicht (Warnung), 1 = Fehler, 2 = Umgebung (fehlender Import).</summary>
    public static int Classify(string code, string rationale, int errorType)
    {
        string text = (code ?? "") + " " + (rationale ?? "");
        if (text.Contains("Exception", StringComparison.Ordinal)) return 1;   // Ausnahmen zählen immer
        if (errorType == 1) return 0;                                         // Warnung
        foreach (var m in EnvMarks) if (text.Contains(m, StringComparison.Ordinal)) return 2;
        return 1;
    }

    /// <summary>Zählen fehlende Importdateien als Fehlschlag? Windows (Lords PC) ja, sonst nein; LS_RAUCH_STRENG=1/0 übersteuert.</summary>
    public static bool StrictEnvironment(string osName, string env) => env == "1" || (env != "0" && osName == "Windows");

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        int c = Classify(code, rationale, errorType);
        if (c == 2) { Interlocked.Increment(ref Environment); return; }
        if (c == 0) return;
        if (Interlocked.Increment(ref Errors) <= 10)
        {
            string t = (string.IsNullOrEmpty(rationale) ? code : rationale) ?? "";
            if (t.Length > 200) t = t[..200];
            lock (_lock) _first.Add($"{t} ({System.IO.Path.GetFileName(file)}:{line})");
        }
    }

    public override void _LogMessage(string message, bool error) { }
}
