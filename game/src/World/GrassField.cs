using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Gras um den Spieler (M6-04, Kapitel 04a). Quadratische Felder von 16 m mit Halmbüscheln als MultiMesh,
/// Platzierung fest je Seed und Feld (gleiche Stelle, gleiches Gras). Kein Gras auf Straßen, Wegen,
/// Erdflächen, Fels, in Gebäuden und über der Schneegrenze; im Wald lichter.
/// Nahe Felder voll, weitere halb so dicht; der Shader blendet zum Rand aus.
/// </summary>
public partial class GrassField : Node3D
{
    public const float CellSize = 16f;
    public float Radius = 42f;
    public float Spacing = 0.42f;          // Rasterabstand der Büschel
    public int MaxBuildsPerFrame = 2;
    public ShaderMaterial Mat;
    /// <summary>Zusätzlich grasfreie Stellen (z. B. Feuerzelle des Lagerfeuers, Bild-QS 9.12.). Nur beim Aufbau eines Feldes gefragt.</summary>
    public Func<float, float, bool> Cleared;
    public int Instances { get; private set; }
    public int Cells => _cells.Count;

    private WorldGen _w;
    private Mesh _mesh;
    private readonly Dictionary<(int, int), (MultiMeshInstance3D node, int lod)> _cells = new();
    private readonly List<(int, int)> _drop = new();

    public void Init(WorldGen w)
    {
        _w = w;
        Mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/grass.gdshader") };
        Mat.SetShaderParameter("fade_start", Radius - 12f);
        Mat.SetShaderParameter("fade_end", Radius);
        _mesh = BuildClump();
    }

    public void SetRadius(float r)
    {
        Radius = r;
        Mat.SetShaderParameter("fade_start", Radius - 12f);
        Mat.SetShaderParameter("fade_end", Radius);
        Clear();
    }

    /// <summary>Büschel aus 11 Halmen, je Halm 3 Dreiecke; UV.y = 0 an der Wurzel, 1 an der Spitze.</summary>
    public static Mesh BuildClump()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var r = new Rng(0x6A55);
        for (int b = 0; b < 11; b++)
        {
            float a = (float)r.Next() * MathF.Tau;
            float rad = (float)r.Next() * 0.2f;
            var root = new Vector3(MathF.Cos(a) * rad, 0, MathF.Sin(a) * rad);
            float face = (float)r.Next() * MathF.Tau;
            var side = new Vector3(MathF.Cos(face), 0, MathF.Sin(face));
            var lean = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (0.15f + (float)r.Next() * 0.4f);
            float h = 0.22f + (float)r.Next() * 0.3f, w = 0.012f + (float)r.Next() * 0.01f;
            var n = side.Cross(Vector3.Up).Normalized();
            Vector3 P(float t, float s) => root + side * (s * w * (1 - t * 0.85f)) + Vector3.Up * (h * t) + lean * (t * t) * h;
            var p0 = P(0, -1); var p1 = P(0, 1); var p2 = P(0.55f, -1); var p3 = P(0.55f, 1); var p4 = P(1, 0);
            void V(Vector3 p, float t) { st.SetNormal(n); st.SetUV(new Vector2(0, t)); st.AddVertex(p); }
            V(p0, 0); V(p2, 0.55f); V(p1, 0);
            V(p1, 0); V(p2, 0.55f); V(p3, 0.55f);
            V(p2, 0.55f); V(p4, 1); V(p3, 0.55f);
        }
        return st.Commit();
    }

    public void Clear()
    {
        foreach (var c in _cells.Values) c.node.QueueFree();
        _cells.Clear();
        Instances = 0;
    }

    /// <summary>Gelände verändert (Graben): betroffene Felder neu aufbauen.</summary>
    public void Invalidate(float x, float z)
    {
        var k = ((int)MathF.Floor(x / CellSize), (int)MathF.Floor(z / CellSize));
        if (_cells.TryGetValue(k, out var c)) { Instances -= c.node.Multimesh.InstanceCount; c.node.QueueFree(); _cells.Remove(k); }
    }

    public void UpdateAround(Vector3 p, bool blocking = false)
    {
        if (_w == null) return;
        int r = (int)MathF.Ceiling(Radius / CellSize);
        int cx0 = (int)MathF.Floor(p.X / CellSize), cz0 = (int)MathF.Floor(p.Z / CellSize);
        _drop.Clear();
        foreach (var kv in _cells)
        {
            float d = CellDist(kv.Key, p);
            if (d > Radius + 4f || Lod(d) != kv.Value.lod) _drop.Add(kv.Key);
        }
        foreach (var k in _drop) { Instances -= _cells[k].node.Multimesh.InstanceCount; _cells[k].node.QueueFree(); _cells.Remove(k); }
        int built = 0;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                var k = (cx0 + dx, cz0 + dz);
                if (_cells.ContainsKey(k)) continue;
                float d = CellDist(k, p);
                if (d > Radius) continue;
                if (!blocking && built >= MaxBuildsPerFrame) return;
                Build(k, Lod(d));
                built++;
            }
    }

    private static float CellDist((int, int) k, Vector3 p)
    {
        float x0 = k.Item1 * CellSize, z0 = k.Item2 * CellSize;
        float dx = MathF.Max(0, MathF.Max(x0 - p.X, p.X - (x0 + CellSize)));
        float dz = MathF.Max(0, MathF.Max(z0 - p.Z, p.Z - (z0 + CellSize)));
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    private static int Lod(float d) => d < 18f ? 0 : 1;

    /// <summary>Wie dicht das Gras an einer Stelle wächst (0 kein Gras .. 1 voll). Auch für Tests.</summary>
    public static float Density(WorldGen w, float x, float z)
    {
        if (MathF.Abs(x) > w.Half - 4 || MathF.Abs(z) > w.Half - 4) return 0;
        if (w.RoadMask(x, z) > 0.12f) return 0;
        float dirt = w.DirtMask(x, z);
        if (dirt > 0.5f) return 0;
        if (w.Slope(x, z) > 0.42f) return 0;
        if (w.Height(x, z) > 140f) return 0;
        if (w.Obstacles.Inside(x, z, 0.4f)) return 0;
        float f = 1f - dirt * 1.6f;
        f *= 1f - 0.6f * w.Forest(x, z);
        return Math.Clamp(f, 0, 1);
    }

    /// <summary>Horste: Gras wächst in lockeren Ballen mit Lücken dazwischen (0,35..1,35), Wertebereich gemittelt ≈ 1.</summary>
    public static float Horst(float x, float z)
    {
        float a = MathF.Sin(x * 1.37f + MathF.Sin(z * 0.91f) * 1.7f) * MathF.Cos(z * 1.21f - MathF.Sin(x * 0.77f) * 1.3f);
        float b = MathF.Sin(x * 3.1f + z * 2.3f + MathF.Sin(x * 1.9f - z * 0.7f));
        return Math.Clamp(0.85f + 0.4f * a + 0.15f * b, 0.35f, 1.35f);
    }

    private readonly List<Transform3D> _xf = new(4096);
    private readonly List<Color> _cd = new(4096);

    private void Build((int, int) k, int lod)
    {
        float x0 = k.Item1 * CellSize, z0 = k.Item2 * CellSize;
        float sp = lod == 0 ? Spacing : Spacing * 1.45f;
        int n = (int)(CellSize / sp);
        var rng = new Rng(_w.SeedHash ^ (ulong)(k.Item1 * 73856093) ^ (ulong)(k.Item2 * 19349663) ^ 0x6A55);
        var xf = _xf; var cd = _cd; xf.Clear(); cd.Clear();   // LP-6: Listen wiederverwenden (vorher bis ~80 KB je neuer Zelle im Hauptfaden)
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                // Kein Raster (QS: Reihen sichtbar): Versatz über bis zu zwei Rasterweiten, dazu Horste (Büschel ballen sich)
                float x = x0 + (i + 0.5f + ((float)rng.Next() - 0.5f) * 2.2f) * sp, z = z0 + (j + 0.5f + ((float)rng.Next() - 0.5f) * 2.2f) * sp;
                float horst = Horst(x, z);
                float yaw = (float)rng.Next() * MathF.Tau, sc = 0.7f + (float)rng.Next() * 0.6f;
                float pick = (float)rng.Next(), hue = (float)rng.Next(), dryR = (float)rng.Next();
                // großflächige Flecken: mal dichte Wiese, mal kurz und licht
                float patch = 0.5f + 0.5f * MathF.Sin(x * 0.045f + MathF.Sin(z * 0.031f) * 2.1f) * MathF.Cos(z * 0.052f - x * 0.017f);
                float dens = Cleared != null && Cleared(x, z) ? 0 : Density(_w, x, z) * (0.55f + 0.45f * patch) * horst;
                if (pick > dens) continue;
                float y = _w.Height(x, z) - 0.03f;
                var basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(sc, sc * (0.6f + 0.6f * patch), sc));
                xf.Add(new Transform3D(basis, new Vector3(x, y, z)));
                float dry = Math.Clamp((dryR - 0.75f) * 3f + _w.DirtMask(x, z) * 1.2f, 0, 1);
                cd.Add(new Color(hue, dry, 0, 0));
            }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = _mesh, InstanceCount = xf.Count };
        for (int q = 0; q < xf.Count; q++) { mm.SetInstanceTransform(q, xf[q]); mm.SetInstanceCustomData(q, cd[q]); }
        var node = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = LordSurvival.Vfx.VfxSystem.LayerNoDecal };   // keine Blutlachen auf Halmen
        AddChild(node);
        _cells[k] = (node, lod);
        Instances += xf.Count;
    }
}
