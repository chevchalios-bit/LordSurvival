using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Vorschau der Großbauten (POI-Bauer 3) in der Spiel-Vorschau-Szene des TA (docs/VORSCHAU.md, --klasse LordSurvival.World.GrossbauVorschau).
/// Die Arten stehen noch nicht in der Welt, daher ein Probebauplatz (<see cref="Grossbau.Probebau"/>) in einer ls-gen-3.1-Welt.
/// LS_GB = Art:Zustand[:Nr], z. B. „Police:Zerstoert:2“. Das Gebäude wird so gedreht, dass die Front nach +z zeigt; Ursprung = Grundrissmitte
/// auf Fußbodenhöhe (Sockel 0,3 m über der Vorschau-Ebene). LS_GB_PUNKT = i,j,s legt stattdessen die lokale Zelle (i entlang der Front,
/// j nach hinten, Geschoss s) auf den Ursprung (Innenbilder: Blick nach −z geht ins Gebäude). Maßstabsfigur 1,80 m an jeder Fassade und innen.
/// </summary>
public partial class GrossbauVorschau : Node3D
{
    private static MeshInstance3D Figur(Vector2 at, float y)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.45f, 0.15f), Roughness = 0.8f };
        return new MeshInstance3D { Mesh = new CapsuleMesh { Height = 1.8f, Radius = 0.23f, Material = mat }, Position = new Vector3(at.X, y + 0.9f, at.Y), Name = "Massstab_180" };
    }

    public override void _Ready()
    {
        var spec = (System.Environment.GetEnvironmentVariable("LS_GB") ?? "Police:Intakt:0").Split(':');
        var kind = Enum.Parse<BuildingKind>(spec[0]);
        var state = spec.Length > 1 ? Enum.Parse<PoiState>(spec[1]) : PoiState.Intakt;
        int nr = spec.Length > 2 ? int.Parse(spec[2]) : 0;
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        var b = Grossbau.Probebau(w, kind, state, nr);
        var s = w.Settlements[0];
        var st = new Structure(77, "POI", 5);
        PoiBlocks.PreviewPlinth = PoiVorschau.Sockel;
        var p = PoiBlocks.Build(st, b, s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, new Rng(Rng.Mix(w.SeedHash, (ulong)nr * 31 + 0xB10C)));
        PoiBlocks.PreviewPlinth = null;
        var info = Grossbau.Letzte;
        var L = new Grossbau.Lage(p, b.DoorSide);
        var root = st.Instantiate();
        AddChild(root);
        // Front nach +z: Außenrichtung der Front auf +z drehen
        var o = L.Aussen;
        var pivot = new Node3D { Basis = new Basis(Vector3.Up, -MathF.Atan2(o.X, o.Y)) };
        RemoveChild(root); pivot.AddChild(root); AddChild(pivot);
        var punkt = System.Environment.GetEnvironmentVariable("LS_GB_PUNKT");
        if (!string.IsNullOrEmpty(punkt))
        {
            // „tuer“: Innenseite der ersten Doppeltür im Erdgeschoss (Innenbild aus der Türlaibung)
            int[] a;
            Vector2 c;
            if (punkt == "tuer")
            {
                var d = info.Ops.Where(kv => kv.Key.s == 0 && kv.Value == Grossbau.Op.Doppeltuer).Select(kv => kv.Key).OrderBy(k => k.x * o.X + k.z * o.Y).First();
                c = new Vector2(d.x + 0.5f, d.z + 0.5f);
                a = new[] { 0, 0, 0 };
                var ij = Enumerable.Range(0, L.W + 1).SelectMany(i => Enumerable.Range(0, L.D + 1).Select(j => (i, j))).First(q => L.Zelle(q.i, q.j) == (d.x, d.z));
                a = new[] { ij.i, ij.j, 0 };
            }
            else
            {
                a = punkt.Split(',').Select(int.Parse).ToArray();
                c = L.Mitte(a[0], a[1]);
            }
            root.Position = new Vector3(-c.X, -(p.Yg + 3 * a[2]) + PoiVorschau.Sockel, -c.Y);
            // Figuren im Blickfeld: geradeaus 3 m, links und rechts davon
            foreach (var (dj, di) in new[] { (3, 0), (2, 2), (2, -2) })
            {
                var f = L.Mitte(a[0] + di, a[1] + dj);
                root.AddChild(Figur(f, p.Yg + 3 * a[2]));
            }
        }
        else
        {
            var fp = info.Fp[0];
            var mid = new Vector2((fp.Min(k => k.x) + fp.Max(k => k.x) + 1) / 2f, (fp.Min(k => k.z) + fp.Max(k => k.z) + 1) / 2f);
            root.Position = new Vector3(-mid.X, -p.Yg + PoiVorschau.Sockel, -mid.Y);
            // Figur neben dem Eingang auf dem Podest, je eine vor den übrigen Fassaden auf dem Gelände
            var door = info.Ops.Where(kv => kv.Key.s == 0 && kv.Value == Grossbau.Op.Doppeltuer).Select(kv => kv.Key).OrderBy(k => k).FirstOrDefault();
            root.AddChild(Figur(new Vector2(door.x + 0.5f, door.z + 0.5f) + o * 1.6f + new Vector2(-o.Y, o.X) * 2.2f, p.Yg));
            int x0 = fp.Min(k => k.x), x1 = fp.Max(k => k.x), z0 = fp.Min(k => k.z), z1 = fp.Max(k => k.z);
            foreach (var (pos, n) in new[] { (new Vector2(x0 - 1.2f, (z0 + z1) / 2f), 0), (new Vector2(x1 + 2.2f, (z0 + z1) / 2f + 1), 1), (new Vector2((x0 + x1) / 2f, z0 - 1.2f), 2), (new Vector2((x0 + x1) / 2f + 1, z1 + 2.2f), 3) })
                if ((pos - mid).Dot(o) < (Math.Abs(o.X) > 0.5f ? (x1 - x0) : (z1 - z0)) * 0.45f) root.AddChild(Figur(pos, p.Yg - PoiVorschau.Sockel));
        }
        // Maßstab M-43: 1,80-m-Figur in der Torebene (Mitte der ersten Torgruppe im Erdgeschoss)
        if (System.Environment.GetEnvironmentVariable("LS_GB_TORFIGUR") == "1")
        {
            var tore = info.Ops.Where(kv => kv.Key.s == 0 && kv.Value == Grossbau.Op.Tor).Select(kv => kv.Key).OrderBy(k => k.x).ThenBy(k => k.z).ToList();
            if (tore.Count > 0)
            {
                var t0 = tore[0];
                var grp = tore.Where(k => Math.Abs(k.x - t0.x) + Math.Abs(k.z - t0.z) <= 5 && (k.x == t0.x || k.z == t0.z)).ToList();
                var tm = new Vector2((float)grp.Average(k => k.x) + 0.5f, (float)grp.Average(k => k.z) + 0.5f);
                root.AddChild(Figur(tm, p.Yg));
                GD.Print($"GrossbauVorschau Torfigur: Tor {grp.Count} × {(info.Ops.ContainsKey((t0.x, t0.z, 1)) && info.Ops[(t0.x, t0.z, 1)] == Grossbau.Op.TorOben ? 4 : 3)} m, Figur 1,80 m in der Torebene");
            }
        }
        // Liste M und Liste P für QS_CHECK
        var fp0 = info.Fp[0];
        int bw = (fp0.Max(k => k.x) - fp0.Min(k => k.x)), bd = (fp0.Max(k => k.z) - fp0.Min(k => k.z));
        bool quer = MathF.Abs(o.X) > 0.5f;
        int top = p.Cells.Where(kv => kv.Value.Part != PoiBlocks.Part.Fundament).Select(kv => kv.Key.y).DefaultIfEmpty(p.Yg).Max() - p.Yg + 1;
        GD.Print($"GrossbauVorschau Maße: {kind} {PoiBlocks.VariantOf(b)} breit {(quer ? bd : bw)} m tief {(quer ? bw : bd)} m (Wandmitten), außen +0,25 m, Höhe {top} m über Fußboden, {info.Geschosse} Geschosse à 3 m, Tür 1 × 2, Doppeltür 2 × 2, Tor 3 × 3 bzw. 4 × 4 / 5 × 4 (Feuerwache)");
        GetTree().CreateTimer(0.3).Timeout += () =>
        {
            int meshes = 0, surf = 0, multi = 0, inst = 0, mmSurf = 0; long tris = 0, mmTris = 0;
            void Walk(Node n)
            {
                if (n.Name.ToString().StartsWith("Massstab")) return;
                if (n is MeshInstance3D mi && mi.Mesh != null && mi.Visible) { meshes++; surf += mi.Mesh.GetSurfaceCount(); tris += mi.Mesh.GetFaces().Length / 3; }
                if (n is MultiMeshInstance3D mm && mm.Multimesh?.Mesh != null)
                {
                    multi++; inst += mm.Multimesh.InstanceCount; mmSurf += mm.Multimesh.Mesh.GetSurfaceCount();
                    mmTris += (long)mm.Multimesh.Mesh.GetFaces().Length / 3 * mm.Multimesh.InstanceCount;
                }
                foreach (var c in n.GetChildren()) Walk(c);
            }
            Walk(root);
            GD.Print($"GrossbauVorschau Liste P Stufen: {ListePStufen.Text(root)}");
            GD.Print($"GrossbauVorschau Liste P: {meshes} Netze mit {surf} Flächen (Draw Calls ohne Instanzen), {tris} Dreiecke; Instanzen: {multi} MultiMesh mit {inst} Stück, {mmSurf} Draw Calls, {mmTris} Dreiecke");
        };
        if (System.Environment.GetEnvironmentVariable("LS_POI_NUR_INFO") == "1") GetTree().CreateTimer(0.6).Timeout += () => GetTree().Quit();
        GD.Print($"GrossbauVorschau: {kind} {state} Nr {nr} ({PoiBlocks.VariantOf(b)}), {p.Cells.Count} Blöcke, {p.Removed} durch Zustand entfernt, {p.Dropped} ohne Halt, {p.Leaves.Count} Türblätter, {p.ExtraCrates.Count} Kisten, {p.Props.Count} Requisiten");
    }
}

/// <summary>Liste P je Entfernungsstufe (Leistungsprüfer 8.12.): Draw Calls und Dreiecke je Stufe aus VisibilityRangeEnd der Netze, dazu die Schattenwerfer.
/// Nah &lt; 40 m, mittel 40–150 m, fern &gt; 150 m; ohne Maßstabsfigur.</summary>
public static class ListePStufen
{
    public static readonly (float d, string n)[] Stufen = { (20f, "nah"), (60f, "mittel"), (200f, "fern") };

    public static (int[] dc, long[] tr, int[] sdc, long[] str) Zaehlen(Node root)
    {
        var dc = new int[3]; var tr = new long[3]; var sdc = new int[3]; var str = new long[3];
        bool detail = System.Environment.GetEnvironmentVariable("LS_LP_DETAIL") == "1";
        void Walk(Node n)
        {
            if (n.Name.ToString().StartsWith("Massstab")) return;
            if (n is GeometryInstance3D gi && gi.Visible)
            {
                Mesh mesh = gi is MeshInstance3D mi ? mi.Mesh : gi is MultiMeshInstance3D mm ? mm.Multimesh?.Mesh : null;
                int count = gi is MultiMeshInstance3D m2 ? m2.Multimesh.InstanceCount : 1;
                if (mesh != null && count > 0)
                {
                    if (detail) GD.Print($"LP {n.GetParent()?.Name}/{n.Name} {mesh.GetSurfaceCount()} Fl ×{count} {mesh.GetFaces().Length / 3} Dr Ende {gi.VisibilityRangeEnd} Schatten {gi.CastShadow}");
                    long t = (long)mesh.GetFaces().Length / 3 * count;
                    for (int i = 0; i < 3; i++)
                    {
                        if (gi.VisibilityRangeEnd > 0 && Stufen[i].d > gi.VisibilityRangeEnd) continue;
                        if (gi.VisibilityRangeBegin > 0 && Stufen[i].d < gi.VisibilityRangeBegin) continue;
                        dc[i] += mesh.GetSurfaceCount(); tr[i] += t;
                        if (gi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) { sdc[i] += mesh.GetSurfaceCount(); str[i] += t; }
                    }
                }
            }
            foreach (var c in n.GetChildren()) Walk(c);
        }
        Walk(root);
        return (dc, tr, sdc, str);
    }

    public static string Text(Node root)
    {
        var (dc, tr, sdc, str) = Zaehlen(root);
        return string.Join("; ", Enumerable.Range(0, 3).Select(i => $"{Stufen[i].n} {dc[i]} Draw Calls / {tr[i]} Dreiecke (Schatten {sdc[i]} / {str[i]})"));
    }
}
