using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Deko-Modelle statt Platzhalter-Kästen (Deko-Set-Thread, PR #63, res://assets/deko/deko_musterhaus.json): je POI-Name eine gewichtete
/// Liste von Modellen. Fehlt der Index (Satz nicht im Stand), bleibt es beim Kasten. Fußpunkt der Modelle: Ursprung unten Mitte.
/// </summary>
public static class DekoModelle
{
    const string Index = "res://assets/deko/deko_musterhaus.json";
    static Dictionary<string, List<(string id, int w)>> _names;
    static Dictionary<string, (string path, Vector3 size)> _parts;
    static readonly Dictionary<string, PackedScene> _scenes = new();

    /// <summary>Wandteile: Vorderseite +Z zeigt vom Haus weg.</summary>
    public static readonly HashSet<string> WallParts = new() { "Brett vernagelt", "Bretter", "Palette", "Bilderrahmen" };

    static bool Load()
    {
        if (_names != null) return _names.Count > 0;
        _names = new(); _parts = new();
        if (!Godot.FileAccess.FileExists(Index)) return false;
        using var f = Godot.FileAccess.Open(Index, Godot.FileAccess.ModeFlags.Read);
        using var doc = JsonDocument.Parse(f.GetAsText());
        foreach (var kv in doc.RootElement.GetProperty("poi_namen").EnumerateObject())
            _names[kv.Name] = kv.Value.EnumerateArray().Select(e => (e[0].GetString(), (int)Math.Round(e[1].GetDouble()))).ToList();
        foreach (var kv in doc.RootElement.GetProperty("teile").EnumerateObject())
        {
            var m = kv.Value.GetProperty("masse_m").EnumerateArray().Select(x => x.GetSingle()).ToArray();
            _parts[kv.Name] = (kv.Value.GetProperty("pfad").GetString(), new Vector3(m[0], m[1], m[2]));
        }
        return _names.Count > 0;
    }

    public static bool Has(string name) => Load() && _names.ContainsKey(name);

    /// <summary>Modell zu einem POI-Namen am Fußpunkt; yaw in Bogenmaß (0 = Vorderseite nach +Z). Gibt null zurück, wenn es keins gibt.</summary>
    public static Node3D Place(Node3D parent, string name, Vector3 foot, float yaw, ulong seed)
    {
        if (!Load() || !_names.TryGetValue(name, out var list) || list.Count == 0) return null;
        int total = list.Sum(t => t.w);
        int pick = (int)(seed % (ulong)Math.Max(1, total));
        string id = list[0].id;
        foreach (var (lid, lw) in list) { if (pick < lw) { id = lid; break; } pick -= lw; }
        if (!_parts.TryGetValue(id, out var part)) return null;
        if (!_scenes.TryGetValue(part.path, out var sc)) { sc = ResourceLoader.Exists(part.path) ? GD.Load<PackedScene>(part.path) : null; _scenes[part.path] = sc; }
        if (sc == null) return null;
        var n = sc.Instantiate<Node3D>();
        n.Name = $"Deko_{id}";
        n.Position = foot;
        n.Rotation = new Vector3(0, yaw, 0);
        parent.AddChild(n);
        return n;
    }

    /// <summary>Bestimmtes Teil (Schlüssel in „teile“) am Fußpunkt, yaw in Bogenmaß (0 = Vorderseite nach +Z). null, wenn es fehlt.</summary>
    public static Node3D PlaceId(Node3D parent, string id, Vector3 foot, float yaw)
    {
        if (!Load() || !_parts.TryGetValue(id, out var part)) return null;
        if (!_scenes.TryGetValue(part.path, out var sc)) { sc = ResourceLoader.Exists(part.path) ? GD.Load<PackedScene>(part.path) : null; _scenes[part.path] = sc; }
        if (sc == null) return null;
        var n = sc.Instantiate<Node3D>();
        n.Name = $"Deko_{id}"; n.Position = foot; n.Rotation = new Vector3(0, yaw, 0);
        foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false)) { var gi = (GeometryInstance3D)g; gi.VisibilityRangeEnd = 40f; if (part.size.Y < 0.5f) gi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }   // Innenleben ab 40 m aus, Kleinkram < 0,5 m ohne Schatten (Liste P)
        parent.AddChild(n);
        return n;
    }

    /// <summary>Teil für die Torprobe eintragen (Index des Block-Bauers liegt noch nicht auf main).</summary>
    internal static void RegisterTest(string id, string path, Vector3 size) { if (!Load() && _parts == null) { _names = new(); _parts = new(); } _parts[id] = (path, size); }

    /// <summary>Gibt es das Teil im Deko-Satz?</summary>
    public static bool HasId(string id) => Load() && _parts.ContainsKey(id);
    /// <summary>Alle Teile mit Maß (B × H × T): Varianten-Tausch für S-Vielfalt (Bauernhaus nach Musterhaus, POI-Bauer 1).</summary>
    internal static IEnumerable<(string id, Vector3 size)> Teile() => Load() ? _parts.Select(kv => (kv.Key, kv.Value.size)) : Enumerable.Empty<(string, Vector3)>();

    /// <summary>Maße des Modells, das Place für diesen Namen und Seed nähme (für Kollision/Abstand), sonst null.</summary>
    public static Vector3? SizeOf(string name, ulong seed)
    {
        if (!Load() || !_names.TryGetValue(name, out var list) || list.Count == 0) return null;
        int total = list.Sum(t => t.w); int pick = (int)(seed % (ulong)Math.Max(1, total));
        foreach (var (lid, lw) in list) { if (pick < lw) return _parts.TryGetValue(lid, out var p) ? p.size : null; pick -= lw; }
        return null;
    }
}
