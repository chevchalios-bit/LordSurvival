using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Vorschau der ländlichen POIs (POI-Bauer 1) für die Spiel-Vorschau-Szene (docs/VORSCHAU.md, --klasse LordSurvival.World.LandVorschau).
/// LS_LAND = Art:Zustand[:Seed], LS_LAND_VAR = Variantenname (PoiBlocks.VariantOf), Welt ls-gen-3.1.
/// Gebäude: Grundrissmitte am Ursprung, Torseite/Türseite nach +z (auch ohne Tür, z. B. Unterstand), Sockel 0,3 m über der Ebene,
/// Maßstabsfigur 1,80 m an jeder Fassade und drei im Inneren. LS_LAND_HOF=1: ganzer Hof (alle Gebäude, Zaun) auf echtem Gelände,
/// Hofmitte am Ursprung, Tor nach +z (mit --boden keiner).
/// </summary>
public partial class LandVorschau : Node3D
{
    private static MeshInstance3D Figur(Vector2 at, float y) =>
        new() { Mesh = new CapsuleMesh { Height = 1.8f, Radius = 0.23f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.45f, 0.15f), Roughness = 0.8f } }, Position = new Vector3(at.X, y + 0.9f, at.Y), Name = "Massstab_180" };

    private static Vector2 Dir(int side) => side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };

    public override void _Ready()
    {
        var spec = (System.Environment.GetEnvironmentVariable("LS_LAND") ?? "Barn:Intakt").Split(':');
        var kind = Enum.Parse<BuildingKind>(spec[0]);
        var state = spec.Length > 1 ? Enum.Parse<PoiState>(spec[1]) : PoiState.Intakt;
        string seed = spec.Length > 2 ? spec[2] : "LORD-16";
        string want = System.Environment.GetEnvironmentVariable("LS_LAND_VAR") ?? "";
        bool hof = System.Environment.GetEnvironmentVariable("LS_LAND_HOF") == "1";
        int seite = int.TryParse(System.Environment.GetEnvironmentVariable("LS_LAND_SEITE"), out int sd0) ? sd0 : -1;   // nur Gebäude mit dieser Haustürseite (gedrehte Bauernhäuser, Bau/Welt R76)
        WorldGen w = null; (Settlement s, Building b, int i) pick = default;
        foreach (var sd in new[] { seed, "LORD-16", "E5", "F6", "G7", "H8", "K9" }.Distinct())
        {
            w = new WorldGen(new WorldConfig { Seed = sd, Generator = "ls-gen-3.1" });
            var ww = w;
            pick = w.Settlements.Where(s => !hof || s.Type == SettlementType.Farm).OrderBy(s => s.Type == SettlementType.Farm ? 0 : 1).ThenBy(s => s.Id)
                .SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                .Where(x => x.b.Kind == kind && x.b.State == state && (want.Length == 0 || PoiBlocks.VariantOf(x.b).Contains(want))
                    && (seite < 0 || x.b.DoorSide == seite)
                    && !ww.Bunkers.Any(bk => bk.Settlement == ww.Settlements.IndexOf(x.s) && bk.Building == x.i))
                .FirstOrDefault();
            if (pick.b != null) { seed = sd; break; }
        }
        if (pick.b == null) { GD.PrintErr($"LandVorschau: kein {kind} {state} {want}"); return; }
        var st = new Structure(77, "POI", 5);
        var root = new Node3D();
        var b0 = pick.b;
        if (hof)
        {
            // ganzer Hof auf echtem Gelände: alle Gebäude des Hofs, Zaun mit dem Bauernhaus
            PoiBlocks.PreviewPlinth = null;
            var house = pick.s.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Farmhouse) ?? b0;
            var yard = house.Yard.Size != Vector2.Zero ? house.Yard : house.Footprint.Grow(12);
            for (int i = 0; i < pick.s.Buildings.Count; i++)
                PoiBlocks.Build(st, pick.s.Buildings[i], pick.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, new Rng(Rng.Mix(w.SeedHash, (ulong)(pick.s.Id * 1000 + i) + 0xB10C)));
            var inst = st.Instantiate();
            root.AddChild(inst);
            root.AddChild(Gelaende(w, yard.Grow(30)));
            var c = yard.GetCenter();
            float h0 = w.Height(c.X, c.Y);
            foreach (var b in pick.s.Buildings) { var d = b.Openings.FirstOrDefault(o => o.Door); if (d.Door) root.AddChild(Figur(d.Outside + d.Out * 1.5f, w.Height(d.Outside.X, d.Outside.Y))); }
            int gate = house.YardGate >= 0 ? house.YardGate : 2;
            root.Position = new Vector3(-c.X, -h0, -c.Y);
            var pivot = new Node3D { Basis = new Basis(Vector3.Up, -MathF.Atan2(Dir(gate).X, Dir(gate).Y)) };
            pivot.AddChild(root); AddChild(pivot);
            GD.Print($"LandVorschau Hof {pick.s.Name} ({seed}): Lot {yard.Size.X}×{yard.Size.Y} m, Tor Seite {gate}, Gebäude {string.Join(", ", pick.s.Buildings.Select(b => $"{b.Kind} {PoiBlocks.VariantOf(b)} {b.State} {b.Size.X}×{b.Size.Y}"))}");
            return;
        }
        PoiBlocks.PreviewPlinth = PoiVorschau.Sockel;
        b0.YardGate = -1;   // Einzelbild: Hofzaun nur in der Hofansicht (LS_LAND_HOF=1)
        var p = PoiBlocks.Build(st, b0, pick.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, new Rng(Rng.Mix(w.SeedHash, (ulong)(pick.s.Id * 1000 + pick.i) + 0xB10C)));
        root.AddChild(st.Instantiate());
        var fc = b0.Footprint.GetCenter();
        var o = Dir(b0.DoorSide);
        root.Position = new Vector3(-fc.X, -p.Yg + PoiVorschau.Sockel, -fc.Y);
        var piv = new Node3D { Basis = new Basis(Vector3.Up, -MathF.Atan2(o.X, o.Y)) };
        piv.AddChild(root); AddChild(piv);
        // Figuren: an jeder Fassade auf der Ebene, drei innen auf dem Boden
        var plot = b0.Plot;
        foreach (int side in new[] { 0, 1, 2, 3 })
        {
            var so = Dir(side);
            var mid = plot.GetCenter() + so * ((side is 0 or 2 ? plot.Size.Y : plot.Size.X) / 2 + 0.6f) + new Vector2(-so.Y, so.X) * 1.6f;
            root.AddChild(Figur(mid, p.Yg - PoiVorschau.Sockel));
        }
        var inner = b0.Interior.Grow(-0.6f);
        foreach (var (fu, fv) in new[] { (0.25f, 0.35f), (0.7f, 0.5f), (0.45f, 0.8f) })
            root.AddChild(Figur(new Vector2(inner.Position.X + inner.Size.X * fu, inner.Position.Y + inner.Size.Y * fv), p.Yg));
        var keys = p.Cells.Where(kv => kv.Value.Part is not (PoiBlocks.Part.Fundament or PoiBlocks.Part.Vordach)).Select(kv => kv.Key).ToList();
        bool quer = MathF.Abs(o.X) > 0.5f;
        float breit = quer ? b0.Size.Y : b0.Size.X, tief = quer ? b0.Size.X : b0.Size.Y;
        GD.Print($"LandVorschau: {kind} {PoiBlocks.VariantOf(b0)} {state} in {pick.s.Name} ({seed}), Seite {b0.DoorSide}; {p.Cells.Count} Blöcke, {p.Removed} durch Zustand entfernt, {p.Dropped} ohne Halt");
        if (keys.Count > 0)
            GD.Print($"LandVorschau Liste M: Wandmitten {breit} × {tief} m (Front × Tiefe), mit Anbau/Veranda {(quer ? plot.Size.Y : plot.Size.X)} × {(quer ? plot.Size.X : plot.Size.Y)} m, Höhe Boden bis First {keys.Max(k => k.y) - p.Yg + 1} Zellen, Tür 1 × 2, Tore {string.Join(" ", b0.Openings.Where(q => q.Door).Skip(1).Select(q => "ja"))}");
        GetTree().CreateTimer(0.3).Timeout += () =>
        {
            int meshes = 0, surf = 0; long tris = 0;
            void Walk(Node n)
            {
                if (n.Name.ToString().StartsWith("Massstab")) return;
                if (n is MeshInstance3D mi && mi.Mesh != null && mi.Visible) { meshes++; surf += mi.Mesh.GetSurfaceCount(); tris += mi.Mesh.GetFaces().Length / 3; }
                foreach (var c in n.GetChildren()) Walk(c);
            }
            Walk(root);
            GD.Print($"LandVorschau Liste P: {meshes} Netze mit {surf} Flächen (Draw Calls), {tris} Dreiecke");
        };
    }

    /// <summary>Gelände der Welt (nach PadBuildings) als Netz, 0,5-m-Raster, Geländematerial des Spiels.</summary>
    private static MeshInstance3D Gelaende(WorldGen w, Rect2 r)
    {
        var stt = new SurfaceTool(); stt.Begin(Mesh.PrimitiveType.Triangles);
        const float d = 0.5f;
        int nx = (int)(r.Size.X / d), nz = (int)(r.Size.Y / d);
        Vector3 V(int i, int k) { float x = r.Position.X + i * d, z = r.Position.Y + k * d; return new Vector3(x, w.Height(x, z), z); }
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                var a = V(i, k); var b = V(i + 1, k); var c = V(i, k + 1); var e = V(i + 1, k + 1);
                foreach (var v in new[] { a, b, c, b, e, c }) { stt.SetUV(new Vector2(v.X, v.Z) * 0.25f); stt.AddVertex(v); }
            }
        stt.GenerateNormals();
        return new MeshInstance3D { Mesh = stt.Commit(), MaterialOverride = (Material)Art.Terrain ?? new StandardMaterial3D { AlbedoColor = new Color(0.33f, 0.38f, 0.22f) }, Name = "Gelaende" };
    }
}
