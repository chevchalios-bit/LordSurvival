using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;

namespace LordSurvival.Core;

/// <summary>
/// Messhilfe (LS_MESS_ALLOC=1, Leistungsprüfer/Wandbruch 18.12.): zählt die Speicherbelegung nach Typ über die
/// GCAllocationTick-Ereignisse der Laufzeit (je ~100 KB eine Stichprobe, alle Fäden), getrennt kleine/große (LOH)/angeheftete Felder,
/// und dazu, in welchem Bild sie fielen. Nur zum Messen, kostet selbst etwas.
/// </summary>
public sealed class BelegungNachTyp : EventListener
{
    public static BelegungNachTyp I { get; private set; }
    private readonly Dictionary<string, long> _je = new();
    private readonly Dictionary<string, long> _jeFaden = new();
    public static void Start() { if (I == null) I = new BelegungNachTyp(); }

    protected override void OnEventSourceCreated(EventSource es)
    {
        if (es.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(es, EventLevel.Verbose, (EventKeywords)0x1);
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventName == null || !e.EventName.StartsWith("GCAllocationTick")) return;
        int ti = e.PayloadNames.IndexOf("TypeName"), ki = e.PayloadNames.IndexOf("AllocationKind");
        int art = ki >= 0 ? Convert.ToInt32(e.Payload[ki]) : 0;
        string k = (art == 1 ? "LOH " : art == 2 ? "POH " : "") + (ti >= 0 ? e.Payload[ti]?.ToString() : "?");
        bool haupt = Environment.CurrentManagedThreadId == HauptFaden;
        lock (_je)
        {
            _je.TryGetValue(k, out var v); _je[k] = v + 1;
            string f = haupt ? "Hauptfaden" : "andere Fäden";
            _jeFaden.TryGetValue(f, out var w); _jeFaden[f] = w + 1;
        }
    }

    public static int HauptFaden;

    /// <summary>Grobe Summe in MB (Stichproben × 0,1 MB) je Typ, die größten n.</summary>
    public string Bericht(int n = 25)
    {
        lock (_je)
            return "Fäden: " + string.Join(", ", _jeFaden.Select(kv => $"{kv.Key} {kv.Value * 0.1:0} MB")) + "\n"
                + string.Join("\n", _je.OrderByDescending(kv => kv.Value).Take(n).Select(kv => $"  {kv.Value * 0.1,8:0.0} MB  {kv.Key}"));
    }
}
