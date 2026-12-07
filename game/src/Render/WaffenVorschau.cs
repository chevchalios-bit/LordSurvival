using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.Render;

/// <summary>
/// Waffen für die Spiel-Vorschau-Szene (docs/VORSCHAU.md): lädt eine Waffen-GLB aus game/assets/waffen/&lt;key&gt;/,
/// zeigt die Standardausstattung oder ein einzelnes Anbauteil montiert und legt die Waffe in Augenhöhe (Ich-Sicht) oder auf den Boden.
/// Aufruf: ... spiel_vorschau.tscn -- --klasse LordSurvival.Render.WaffenVorschau --waffe res://assets/waffen/mg42/mg42.glb
///   [--anbau Lauf_MG34]   nur dieses Anbauteil (plus Eltern) statt des Standardteils mit demselben Steckplatz
///   [--drehung Grad]      nur Lage hand: Waffe um die Hochachse drehen (Gegenlicht von der Seite)
///   [--lage hand|boden]   hand = Waffe in 1,5 m Höhe, Lauf nach -Z (Kameras per --kamera); boden = auf der linken Seite liegend
/// Anbauteile erkennt die Klasse an den glTF-extras der Knoten (steckplatz, standard), Marker (extras.marker) bleiben unsichtbar.
/// Zuständig: Waffen-Umwandler. Licht, Himmel, Post und Kamera kommen unverändert aus SpielVorschau.
/// </summary>
public partial class WaffenVorschau : Node3D
{
    public const float HandHoehe = 1.5f;

    public override void _Ready()
    {
        var a = new Dictionary<string, string>();
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length; i++)
            if (args[i].StartsWith("--")) a[args[i][2..]] = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[i + 1] : "1";

        var pfad = a.GetValueOrDefault("waffe", "");
        var ps = GD.Load<PackedScene>(pfad);
        if (ps == null) { GD.PrintErr($"WAFFENVORSCHAU: {pfad} nicht ladbar"); return; }
        var w = ps.Instantiate<Node3D>();
        AddChild(w);

        var knoten = Alle(w).ToList();
        Godot.Collections.Dictionary Ex(Node n) => n.HasMeta("extras") ? n.GetMeta("extras").AsGodotDictionary() : new Godot.Collections.Dictionary();
        bool IstAnbau(Node n) => Ex(n).ContainsKey("steckplatz");
        bool Standard(Node n) => Ex(n).TryGetValue("standard", out var s) && s.AsBool();
        string Platz(Node n) => Ex(n).TryGetValue("steckplatz", out var p) ? p.AsString() : "";

        string gewaehlt = a.GetValueOrDefault("anbau", "");
        Node wahl = gewaehlt == "" ? null : knoten.FirstOrDefault(n => n.Name == gewaehlt);
        if (gewaehlt != "" && wahl == null) GD.PrintErr($"WAFFENVORSCHAU: Anbauteil {gewaehlt} fehlt");

        // Standardausstattung: nicht-standardmäßige Anbauteile aus. Gewähltes Teil (und seine Eltern) an,
        // das Standardteil mit demselben Steckplatz und denselben Eltern aus.
        var an = new HashSet<Node>();
        if (wahl != null) for (Node p = wahl; p != null && p != w; p = p.GetParent()) an.Add(p);
        foreach (var n in knoten.OfType<Node3D>())
        {
            if (Ex(n).TryGetValue("marker", out var m) && m.AsBool()) { n.Visible = false; continue; }
            if (!IstAnbau(n)) continue;
            bool sichtbar = Standard(n);
            if (wahl != null && n != wahl && !an.Contains(n) && Platz(n) == Platz(wahl) && n.GetParent() == wahl.GetParent()) sichtbar = false;
            if (an.Contains(n)) sichtbar = true;
            n.Visible = sichtbar;
        }

        // --knoten-drehen "Name:x,y,z;Name2:..." (Grad, zur Ruhelage addiert): z. B. Hahn im Anschlagbild gespannt (Bild-QS 7.12.)
        if (a.TryGetValue("knoten-drehen", out var kd))
            foreach (var eintrag in kd.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var t = eintrag.Split(':'); var ziel = knoten.OfType<Node3D>().FirstOrDefault(x => x.Name == t[0]);
                if (ziel == null) { GD.PrintErr($"WAFFENVORSCHAU: Knoten {t[0]} fehlt"); continue; }
                var g = t[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                ziel.RotationDegrees += new Vector3(g[0], g[1], g[2]);
            }

        if (a.GetValueOrDefault("lage", "hand") == "boden")
        {
            // auf die linke Seite gelegt (Lauf -Z bleibt), Unterkante auf den Boden
            w.Rotation = new Vector3(0, 0, Mathf.Pi / 2);
            var box = Huelle(w);
            w.Position = new Vector3(0, -box.Position.Y + 0.004f, 0);
        }
        else
        {
            w.Position = new Vector3(0, HandHoehe, 0);
            // --drehung <Grad>: Waffe um die Hochachse drehen, z. B. 90 = Seitenansicht im Gegenlicht für Pistolen (Bild-QS P2)
            if (a.TryGetValue("drehung", out var dr)) w.Rotation = new Vector3(0, Mathf.DegToRad(float.Parse(dr, System.Globalization.CultureInfo.InvariantCulture)), 0);
        }

        var b = Huelle(w);
        GD.Print($"WAFFENVORSCHAU: {pfad} anbau={gewaehlt} huelle={b.Position} .. {b.End}");

        // Maßstabsbild (QS-Prüfliste M, Maßstab-Wächter 6.12.): --massstab legt einen Stab unter die Waffe, ab dem Schaftende nach vorn.
        // Langwaffen: 1 m mit 20-cm-Teilung; Kurzwaffen (Länge < 0,33 m): 20 cm mit 2-cm-Teilung. Der Stab hängt nicht im Inhalt,
        // damit die Kameras (Hülle des Inhalts) genau wie bei „seite“ stehen.
        if (a.ContainsKey("massstab"))
        {
            bool kurz = b.Size.Z < 0.33f;
            float laenge = kurz ? 0.2f : 1f, teil = kurz ? 0.02f : 0.2f, dick = kurz ? 0.004f : 0.012f;
            var stab = new Node3D { Name = "Massstab" };
            var hell = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.85f, 0.82f), Roughness = 0.9f };
            var dunkel = new StandardMaterial3D { AlbedoColor = new Color(0.04f, 0.04f, 0.04f), Roughness = 0.9f };
            int n = Mathf.RoundToInt(laenge / teil);
            for (int i = 0; i < n; i++)
                stab.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(dick, dick, teil) },
                    MaterialOverride = i % 2 == 0 ? dunkel : hell,
                    Position = new Vector3(w.Position.X, b.Position.Y - dick * 3f, b.End.Z - teil * (i + 0.5f)),
                });
            (GetParent()?.GetParent() ?? this).CallDeferred(Node.MethodName.AddChild, stab);
            GD.Print($"WAFFENVORSCHAU: Massstab {laenge} m, Teilung {teil} m");
        }

        // Je Kamera ein anderes Anbauteil (spart je Teil einen Programmstart): --schuesse <json> {"px,py,pz": "Anbauteil" | ""}
        if (a.TryGetValue("schuesse", out var sf))
        {
            var j = Json.ParseString(Godot.FileAccess.GetFileAsString(sf)).AsGodotDictionary();
            foreach (var (k, v) in j)
            {
                var f = k.AsString().Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                _schuesse.Add((new Vector3(f[0], f[1], f[2]), v.AsString()));
            }
            _w = w; _knoten = knoten; _ex = Ex;
        }
    }

    private readonly List<(Vector3 pos, string anbau)> _schuesse = new();
    private Node3D _w; private List<Node> _knoten; private Func<Node, Godot.Collections.Dictionary> _ex;
    private string _aktiv = null;

    public override void _Process(double delta)
    {
        if (_schuesse.Count == 0) return;
        var cam = GetViewport().GetCamera3D(); if (cam == null) return;
        foreach (var (pos, anbau) in _schuesse)
            if (cam.GlobalPosition.DistanceTo(pos) < 0.002f)
            {
                if (_aktiv != anbau) { Zeige(anbau); _aktiv = anbau; GD.Print($"WAFFENVORSCHAU: Schuss {pos} -> {(anbau == "" ? "Standard" : anbau)}"); }
                return;
            }
    }

    /// <summary>Standardausstattung, bei Bedarf mit einem Anbauteil statt des Standardteils desselben Steckplatzes.</summary>
    private void Zeige(string gewaehlt)
    {
        // mehrere Teile mit "+" (z. B. Lampe+Laufklemme): jedes ersetzt das Standardteil seines Steckplatzes
        Godot.Collections.Dictionary Ex(Node n) => _ex(n);
        string Platz(Node n) => Ex(n).TryGetValue("steckplatz", out var p) ? p.AsString() : "";
        var wahl = gewaehlt.Split('+', StringSplitOptions.RemoveEmptyEntries).Select(g => _knoten.FirstOrDefault(n => n.Name == g)).Where(n => n != null).ToList();
        var an = new HashSet<Node>();
        foreach (var w in wahl) for (Node p = w; p != null && p != _w; p = p.GetParent()) an.Add(p);
        foreach (var n in _knoten.OfType<Node3D>())
        {
            if (!Ex(n).ContainsKey("steckplatz")) continue;
            bool sichtbar = Ex(n).TryGetValue("standard", out var st) && st.AsBool();
            if (wahl.Any(w => n != w && Platz(n) == Platz(w) && n.GetParent() == w.GetParent()) && !an.Contains(n)) sichtbar = false;
            if (an.Contains(n)) sichtbar = true;
            n.Visible = sichtbar;
        }
    }

    private static IEnumerable<Node> Alle(Node n)
    {
        yield return n;
        foreach (var c in n.GetChildren()) foreach (var x in Alle(c)) yield return x;
    }

    private static Aabb Huelle(Node3D w)
    {
        Aabb? box = null;
        foreach (var vi in Alle(w).OfType<VisualInstance3D>())
        {
            if (!vi.IsVisibleInTree()) continue;
            var bb = vi.GlobalTransform * vi.GetAabb();
            box = box is Aabb x ? x.Merge(bb) : bb;
        }
        return box ?? new Aabb();
    }
}
