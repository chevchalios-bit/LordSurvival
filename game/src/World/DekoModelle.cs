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
    /// <summary>Zweiter Index (Block-Bauer, Master v19 S21): nur „teile“, gleiches Format, ändert keine Weltgenerierung. IDs, die schon im Hauptindex stehen, werden ignoriert.</summary>
    public const string NeueBloeckeIndex = "res://assets/neue_bloecke/neue_bloecke.json";
    static readonly HashSet<string> _neue = new();
    static Dictionary<string, List<(string id, int w)>> _names;
    static Dictionary<string, (string path, Vector3 size)> _parts;
    static readonly Dictionary<string, PackedScene> _scenes = new();
    /// <summary>Optionales Index-Feld "varianten": [Pfad, ...] (Variantenmuster, Master v19 Kap. 13d). Gleiche ID, mehrere GLB mit anderem Ausbruchmuster;
    /// der Pfad der Hauptdatei bleibt Pflichtfeld. Gewaehlt wird nur beim Platzieren (VariantenWahl), nie je Bild.</summary>
    static Dictionary<string, string[]> _varianten = new();
    static readonly Dictionary<string, string[]> _variantenDa = new();

    /// <summary>Wandteile: Vorderseite +Z zeigt vom Haus weg.</summary>
    public static readonly HashSet<string> WallParts = new() { "Brett vernagelt", "Bretter", "Palette", "Bilderrahmen" };

    static bool Load()
    {
        if (_names != null) return _names.Count > 0;
        _names = new(); _parts = new(); _neue.Clear(); _varianten = new(); _variantenDa.Clear();
        if (!Godot.FileAccess.FileExists(Index)) return false;
        using var f = Godot.FileAccess.Open(Index, Godot.FileAccess.ModeFlags.Read);
        using var doc = JsonDocument.Parse(f.GetAsText());
        foreach (var kv in doc.RootElement.GetProperty("poi_namen").EnumerateObject())
            _names[kv.Name] = kv.Value.EnumerateArray().Select(e => (e[0].GetString(), (int)Math.Round(e[1].GetDouble()))).ToList();
        foreach (var kv in doc.RootElement.GetProperty("teile").EnumerateObject())
        {
            var m = kv.Value.GetProperty("masse_m").EnumerateArray().Select(x => x.GetSingle()).ToArray();
            _parts[kv.Name] = (kv.Value.GetProperty("pfad").GetString(), new Vector3(m[0], m[1], m[2]));
            VariantenLesen(kv.Name, kv.Value);
        }
        if (Godot.FileAccess.FileExists(NeueBloeckeIndex))
        {
            try
            {
                using var f2 = Godot.FileAccess.Open(NeueBloeckeIndex, Godot.FileAccess.ModeFlags.Read);
                using var doc2 = JsonDocument.Parse(f2.GetAsText());
                foreach (var kv in doc2.RootElement.GetProperty("teile").EnumerateObject())
                {
                    if (_parts.ContainsKey(kv.Name)) continue;   // Doppel-IDs: der Hauptindex gewinnt
                    var m = kv.Value.GetProperty("masse_m").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                    if (m.Length < 3) continue;
                    _parts[kv.Name] = (kv.Value.GetProperty("pfad").GetString(), new Vector3(m[0], m[1], m[2]));
                    _neue.Add(kv.Name);
                    VariantenLesen(kv.Name, kv.Value);
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException) { GD.PushWarning("DekoModelle: neue_bloecke.json nicht lesbar: " + e.Message); }
        }
        return _names.Count > 0;
    }

    static void VariantenLesen(string id, JsonElement e)
    {
        if (!e.TryGetProperty("varianten", out var v) || v.ValueKind != JsonValueKind.Array) return;
        var l = v.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrEmpty(x)).ToArray();
        if (l.Length > 0) _varianten[id] = l;
    }

    /// <summary>Variantenpfade einer ID laut Index (leer ohne Feld "varianten"). Nur zum Pruefen.</summary>
    public static IReadOnlyList<string> VariantenPfade(string id) => Load() && _varianten.TryGetValue(id, out var l) ? l : Array.Empty<string>();

    /// <summary>
    /// Modellpfad einer ID an einer Zelle: ohne "varianten" der Hauptpfad (wie bisher); sonst Variante nach Welt-Hash der Zellposition
    /// (gleiche Hash-Methode wie die Klinker-Steinwahl, WandsetStein.VariantenIndex). Es zaehlen nur Varianten, deren GLB im Projekt liegt
    /// (Liste wird je ID einmal bestimmt); fehlt jede, bleibt der Hauptpfad. Kein Zufall, kein Zustand: gleiche Zelle = gleiche Variante.
    /// </summary>
    internal static string PfadFuer(string id, string hauptPfad, Vector3 zelle)
    {
        if (!_varianten.TryGetValue(id, out var alle)) return hauptPfad;
        if (!_variantenDa.TryGetValue(id, out var da)) { da = alle.Where(p => ResourceLoader.Exists(p)).ToArray(); _variantenDa[id] = da; }
        if (da.Length == 0) return hauptPfad;
        return da[WandsetStein.VariantenIndex(zelle, da.Length)];
    }

    /// <summary>IDs aus dem zweiten Index (neue_bloecke.json), auch wenn die GLB (noch) nicht im Spielprojekt liegt.</summary>
    public static IReadOnlyCollection<string> NeueBloeckeIds() { Load(); return _neue; }
    /// <summary>Liegt die GLB zum Teil im Spielprojekt? Fehlt sie, bleibt PlaceId/Place still bei null (kein Absturz).</summary>
    public static bool IstVorhanden(string id) => Load() && _parts.TryGetValue(id, out var p) && ResourceLoader.Exists(p.path);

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
        part.path = PfadFuer(id, part.path, foot);
        if (!_scenes.TryGetValue(part.path, out var sc)) { sc = ResourceLoader.Exists(part.path) ? GD.Load<PackedScene>(part.path) : null; _scenes[part.path] = sc; }
        if (sc == null) return null;
        var n = sc.Instantiate<Node3D>();
        KollisionsnetzeAusblenden(n);
        n.Name = $"Deko_{id}";
        n.Position = foot + new Basis(Vector3.Up, yaw) * n.Position;
        n.Rotation = new Vector3(0, yaw, 0);
        parent.AddChild(n);
        return n;
    }

    /// <summary>Bestimmtes Teil (Schlüssel in „teile“) am Fußpunkt, yaw in Bogenmaß (0 = Vorderseite nach +Z). null, wenn es fehlt.</summary>
    public static Node3D PlaceId(Node3D parent, string id, Vector3 foot, float yaw)
    {
        if (!Load() || !_parts.TryGetValue(id, out var part)) return null;
        part.path = PfadFuer(id, part.path, foot);
        if (!_scenes.TryGetValue(part.path, out var sc)) { sc = ResourceLoader.Exists(part.path) ? GD.Load<PackedScene>(part.path) : null; _scenes[part.path] = sc; }
        if (sc == null) return null;
        var n = sc.Instantiate<Node3D>();
        KollisionsnetzeAusblenden(n);
        n.Name = $"Deko_{id}"; n.Position = foot + new Basis(Vector3.Up, yaw) * n.Position; n.Rotation = new Vector3(0, yaw, 0);   // Lage _vorn/_hinten steckt als Verschiebung in der GLB-Wurzel
        foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false)) { var gi = (GeometryInstance3D)g; gi.VisibilityRangeEnd = 40f; if (part.size.Y < 0.5f) gi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }   // Innenleben ab 40 m aus, Kleinkram < 0,5 m ohne Schatten (Liste P)
        parent.AddChild(n);
        WandsetStein.SockelSetzen(n);      // erst jetzt steht der Block an seinem Platz (Anwenden lief noch am Ursprung)
        return n;
    }

    /// <summary>Godot lässt bei GLB-Knoten „…-col“ das (materialose, weiße) Netz sichtbar und legt nur die Kollision an. Hier ausblenden; StaticBody und Kollision bleiben (Block-Bauer 16.12.).</summary>
    public static void KollisionsnetzeAusblenden(Node root)
    {
        DrahtAlphaFerne(root);      // Maschendraht: Alpha-Maske bleibt in der Ferne sichtbar (A2 BB2)
        WandsetStein.Anwenden(root);      // Klinker-Wandsets: Steinwahl im Shader nach Weltposition (gleiche Aufrufstellen wie das Ausblenden)
        WandsetStein.LaibungNachbarn(root);      // Fensterbloecke: Laibungs-Slot bekommt das Material des Nachbar-Wandblocks
        // Der Godot-Import entfernt das Suffix: aus „x-col“ wird ein MeshInstance3D „x“ mit StaticBody3D-Kind. Kollisionsnetz = solches Netz, das ein sichtbares Geschwister-Netz hat.
        foreach (var c in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            bool hatKoerper = false;
            foreach (var k in mi.GetChildren()) if (k is StaticBody3D) { hatKoerper = true; break; }
            if (!hatKoerper) continue;
            var par = mi.GetParent(); bool geschwister = false;
            if (par != null) foreach (var g in par.GetChildren()) if (g is MeshInstance3D m2 && m2 != mi && !IstKollisionsnetz(m2)) { geschwister = true; break; }
            if (geschwister) mi.Visible = false;
        }
    }
    /// <summary>Maschendraht/Geflecht (Alpha-Maske, GLB-extras alpha_ferne="alpha_to_coverage" oder Material „…draht…/…geflecht…“): Das Spiel läuft ohne MSAA (project.godot: nur FXAA),
    /// Alpha-to-Coverage würde dort wie harter Scissor wirken und die dünnen Drähte in den Mips wegfressen; AlphaHash allein flimmert aber ab ~8 m als Punktrauschen.
    /// Darum ein kleiner Shader (assets/materials/draht_ferne.gdshader): nah die Drahtmaske selbst, ab 8 m weich in einen Schleier mit Deckung = mittlere Alpha der Maske (Mip), kein Hash in der Ferne.
    /// Material wird einmal je Resource umgestellt (Nachfolger ist ein ShaderMaterial, wird beim nächsten Aufruf übersprungen).</summary>
    public static void DrahtAlphaFerne(Node root)
    {
        foreach (var c in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c; var mesh = mi.Mesh; if (mesh == null) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
                if (mesh.SurfaceGetMaterial(s) is BaseMaterial3D bm && IstDrahtMaterial(bm))
                    mesh.SurfaceSetMaterial(s, DrahtFerne(bm));
        }
    }
    static readonly Dictionary<ulong, ShaderMaterial> _draht = new();
    static ShaderMaterial DrahtFerne(BaseMaterial3D bm)
    {
        if (_draht.TryGetValue(bm.GetInstanceId(), out var m) && GodotObject.IsInstanceValid(m)) return m;
        m = new ShaderMaterial { ResourceName = bm.ResourceName, Shader = GD.Load<Shader>("res://assets/materials/draht_ferne.gdshader") };
        m.SetShaderParameter("alb", bm.AlbedoTexture);
        m.SetShaderParameter("farbe", bm.AlbedoColor);
        m.SetShaderParameter("rau", bm.Roughness);
        m.SetShaderParameter("met", bm.Metallic);
        return _draht[bm.GetInstanceId()] = m;
    }
    /// <summary>
    /// Draht-Material fuer den Fern-Schleier: (1) extras alpha_ferne gesetzt (ausdruecklicher Hinweis des Bauers), oder (2) das Material hat wirklich Alpha
    /// (glTF alphaMode MASK/BLEND = Transparenz aktiv, nicht Disabled) UND „draht“/„geflecht“ im Namen. Der Name allein reicht NICHT:
    /// deckende Metallzaeune (z. B. ls_zhm_draht, BB2 Hof-Metallzaun) bleiben unveraendert. Laub (Scissor ohne Hinweis/Namen) bleibt Scissor.
    /// </summary>
    internal static bool IstDrahtMaterial(BaseMaterial3D bm)
    {
        if (bm.HasMeta("extras") && bm.GetMeta("extras").VariantType == Variant.Type.Dictionary)
        { var d = bm.GetMeta("extras").AsGodotDictionary(); if (d.ContainsKey("alpha_ferne")) return true; }
        if (bm.Transparency == BaseMaterial3D.TransparencyEnum.Disabled) return false;      // deckend: Name zaehlt nicht
        string n = bm.ResourceName?.ToLowerInvariant() ?? "";
        return n.Contains("draht") || n.Contains("geflecht");
    }

    static bool IstKollisionsnetz(MeshInstance3D m) { foreach (var k in m.GetChildren()) if (k is StaticBody3D) return true; return false; }

    /// <summary>Geladene Szenen freigeben (Tests über tausende Blöcke: sonst bleiben alle Texturen im RAM).</summary>
    internal static void CacheLeeren()
    {
        foreach (var s in _scenes.Values) s?.Dispose();
        _scenes.Clear(); GC.Collect(); GC.WaitForPendingFinalizers();
    }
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
