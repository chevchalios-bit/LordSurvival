using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Weapons;

/// <summary>Ein Zielfernrohr aus data/zielfernrohre.json (Master v19 S19.1).</summary>
public sealed record ScopeDef(string Id, string Name, float Zoom, float LinseM, float LaengeM, int Absehen, int Aufloesung, int Wert);

/// <summary>Daten und Rechnung der Bild-in-Bild-Zielfernrohre, ohne Grafik testbar.</summary>
public static class ScopeDefs
{
    public static readonly Dictionary<string, ScopeDef> All = new();
    /// <summary>Abstand Auge–Linse beim Zielen (m), siehe WeaponRig.AimEye.</summary>
    public const float AugeAbstand = 0.45f;

    static ScopeDefs()
    {
        var asm = typeof(ScopeDefs).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("zielfernrohre.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        using var doc = JsonDocument.Parse(s);
        foreach (var p in doc.RootElement.GetProperty("zielfernrohre").EnumerateObject())
        {
            var e = p.Value;
            int ab = e.GetProperty("absehen").GetString() switch { "punkt" => 0, "duplex" => 2, _ => 1 };
            All[p.Name] = new ScopeDef(p.Name, e.GetProperty("name").GetString(), (float)e.GetProperty("zoom").GetDouble(),
                (float)e.GetProperty("linse_m").GetDouble(), (float)e.GetProperty("laenge_m").GetDouble(), ab, e.GetProperty("aufloesung").GetInt32(), e.GetProperty("wert").GetInt32());
        }
    }

    /// <summary>Slot-Typ, in den Zielfernrohre und Visiere passen.</summary>
    public const string SlotTyp = "visier";

    /// <summary>Grundwerte für den Handel (Regel R-H1).</summary>
    public static void AddValues(Dictionary<string, int> values) { foreach (var d in All.Values) values.TryAdd(d.Id, d.Wert); }

    public static ScopeDef Get(string id) => id != null && All.TryGetValue(id, out var d) ? d : null;

    /// <summary>Sichtwinkel (Grad), den die Linse im Auge des Spielers einnimmt.</summary>
    public static float LinsenWinkel(ScopeDef d) => 2f * MathF.Atan(d.LinseM / AugeAbstand) * 180f / MathF.PI;

    /// <summary>Öffnungswinkel der zweiten Kamera (Grad): Die Linse zeigt den Bildausschnitt, den das bloße Auge an dieser Stelle sähe, um den Zoom enger.</summary>
    public static float KameraFov(ScopeDef d)
    {
        float halb = MathF.Tan(LinsenWinkel(d) * 0.5f * MathF.PI / 180f) / d.Zoom;
        return 2f * MathF.Atan(halb) * 180f / MathF.PI;
    }

    /// <summary>Wahre Vergrößerung: Verhältnis von Linsenwinkel zu Kameraöffnung (Tangens), muss dem Zoom entsprechen.</summary>
    public static float Vergroesserung(ScopeDef d)
        => MathF.Tan(LinsenWinkel(d) * 0.5f * MathF.PI / 180f) / MathF.Tan(KameraFov(d) * 0.5f * MathF.PI / 180f);
}
