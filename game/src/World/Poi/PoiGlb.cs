using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Eigene GLB-Blöcke im POI-Prefab-Format ls-poi (Lord 15.12., Q15–Q17 des Gebäude-Prompts: Regenrinnen, Schilder, Billboards, neue Blöcke aus dem
/// neue_bloecke-Index). Ein Deko-Eintrag mit Set-Name <c>glb:&lt;name&gt;[:&lt;drehung°&gt;[:&lt;zustand&gt;]]</c> setzt das Modell <c>&lt;name&gt;.glb</c> aus einem der
/// <see cref="Dirs"/> (Ursprung unten mittig, Vorderseite +Z wie bei "m:"), Blickrichtung aus dem Deko-Eintrag (nx, nz), dazu optional eine Zusatzdrehung in Grad
/// um die Hochachse und ein Zustand: <c>auto</c> (Standard: folgt dem POI-Zustand, Intakt → intakt, Zerstört → beschädigt, Ruine → zerstört), <c>intakt</c>,
/// <c>beschaedigt</c> (leicht verkippt), <c>zerstoert</c> (stark verkippt und abgesackt), <c>fehlt</c> (nicht gesetzt). Reine Zusatzdatei: ls-gen-3.0 bleibt unberührt.
/// </summary>
public static class PoiGlb
{
    public const string Vorsilbe = "glb:";
    /// <summary>Suchreihenfolge der Modellordner (erster Treffer gilt).</summary>
    public static readonly string[] Dirs = { "res://assets/fab_ts", "res://assets/neue_bloecke", "res://assets/bloecke_glb", "res://assets/moebel_muster" };
    public static readonly string[] Zustaende = { "auto", "intakt", "beschaedigt", "zerstoert", "fehlt" };

    public readonly record struct Eintrag(string Name, float Grad, string Zustand);

    /// <summary>"glb:name[:grad[:zustand]]" lesen; false mit Fehlertext bei falschem Aufbau (Name nur a–z, 0–9, _ und -).</summary>
    public static bool TryParse(string set, out Eintrag e, out string fehler)
    {
        e = default; fehler = null;
        if (set == null || !set.StartsWith(Vorsilbe, StringComparison.Ordinal)) { fehler = "kein glb:-Eintrag"; return false; }
        var t = set[Vorsilbe.Length..].Split(':');
        string name = t[0];
        if (name.Length == 0 || !name.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' or '-' || (c is >= 'A' and <= 'Z')))
        { fehler = $"Modellname '{name}' ungültig (erlaubt: Buchstaben, Ziffern, _ und -)"; return false; }
        float grad = 0; string zust = "auto";
        if (t.Length > 3) { fehler = "zu viele Teile (glb:<name>[:<grad>[:<zustand>]])"; return false; }
        if (t.Length > 1 && t[1].Length > 0 && (!float.TryParse(t[1], NumberStyles.Float, CultureInfo.InvariantCulture, out grad) || !float.IsFinite(grad) || grad < -360 || grad > 360))
        { fehler = $"Drehung '{t[1]}' ist keine Zahl zwischen −360 und 360 Grad"; return false; }
        if (t.Length > 2 && t[2].Length > 0) zust = t[2].ToLowerInvariant();
        if (!Zustaende.Contains(zust)) { fehler = $"Zustand '{zust}' unbekannt ({string.Join(", ", Zustaende)})"; return false; }
        e = new Eintrag(name, grad, zust); return true;
    }

    /// <summary>Modellpfad (res://…/name.glb) oder null, wenn in keinem Ordner vorhanden.</summary>
    public static string Find(string name)
    {
        foreach (var d in Dirs)
        {
            string p = $"{d}/{name}.glb";
            if (ResourceLoader.Exists(p)) return p;
        }
        return null;
    }

    /// <summary>Alle verfügbaren Modellnamen (für Katalog und Editor), sortiert, ohne Doppelte.</summary>
    public static List<string> Namen()
    {
        var s = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var d in Dirs)
        {
            using var dir = DirAccess.Open(d);
            if (dir == null) continue;
            foreach (var f in dir.GetFiles())
            {
                string n = f.EndsWith(".import") ? f[..^7] : f.EndsWith(".remap") ? f[..^6] : f;
                if (n.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) s.Add(n[..^4]);
            }
        }
        return s.ToList();
    }

    /// <summary>Wirksamer Zustand: "auto" folgt dem POI-Zustand.</summary>
    public static string Wirksam(string zustand, PoiState poi) => zustand != "auto" ? zustand : poi switch { PoiState.Intakt => "intakt", PoiState.Zerstoert => "beschaedigt", _ => "zerstoert" };

    /// <summary>Kippung (Grad um X, Grad um Z, Absenkung in m) je Zustand; Richtung der Kippung folgt der Lage (fester Wert aus der Position, kein Zufall).</summary>
    public static (float kippX, float kippZ, float runter) Kippung(string wirksam, Vector3 pos)
    {
        if (wirksam is "intakt" or "fehlt") return (0, 0, 0);
        float s = ((int)MathF.Floor(pos.X * 4) + (int)MathF.Floor(pos.Z * 4)) % 2 == 0 ? 1f : -1f;
        return wirksam == "beschaedigt" ? (4f * s, 3f, 0.02f) : (-18f * s, 12f, 0.1f);
    }

    static readonly Dictionary<string, PackedScene> _cache = new();
    /// <summary>Sichtweite der GLB-Blöcke (m): darüber ausgeblendet, mit Übergang (Leistung, Liste P).</summary>
    public const float Sichtweite = 90f;
    static void SichtweiteSetzen(Node n)
    {
        if (n is GeometryInstance3D g) { g.VisibilityRangeEnd = Sichtweite; g.VisibilityRangeEndMargin = 8f; g.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self; }
        foreach (var c in n.GetChildren()) SichtweiteSetzen(c);
    }

    /// <summary>Modell setzen; false, wenn nichts gesetzt wurde (Zustand fehlt oder Modell nicht gefunden).</summary>
    public static bool Setzen(Node3D wurzel, string set, Vector3 pos, Vector2 dir, PoiState poi)
    {
        if (!TryParse(set, out var e, out _)) return false;
        string w = Wirksam(e.Zustand, poi);
        if (w == "fehlt") return false;
        string pfad = Find(e.Name);
        if (pfad == null) { GD.PushWarning($"PoiGlb: Modell '{e.Name}' nicht gefunden ({string.Join(", ", Dirs)})"); return false; }
        if (!_cache.TryGetValue(pfad, out var ps)) _cache[pfad] = ps = GD.Load<PackedScene>(pfad);   // je Modell nur einmal laden
        var mod = ps.Instantiate<Node3D>();
        SichtweiteSetzen(mod);
        var (kx, kz, runter) = Kippung(w, pos);
        mod.Position = pos - new Vector3(0, runter, 0);
        mod.Rotation = new Vector3(Mathf.DegToRad(kx), MathF.Atan2(dir.X, dir.Y) + Mathf.DegToRad(e.Grad), Mathf.DegToRad(kz));
        mod.Name = e.Name;
        wurzel.AddChild(mod);
        return true;
    }
}
