using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum PondKind { Teich, Weiher, Loeschteich }

/// <summary>Stehendes Gewässer: Mulde im Gelände mit Wasserspiegel (Kapitel 01: Wasser im Generator).</summary>
public sealed class Pond
{
    public int Id;
    public PondKind Kind;
    public Vector2 Center;
    public float R;          // mittlerer Radius
    public float Level;      // Wasserspiegel (Weltkoordinate Y)
    public float Depth;      // tiefste Stelle unter dem Spiegel
    public float Stretch, Angle;
    public int Settlement = -1;
}

public sealed partial class WorldGen
{
    public readonly List<Pond> Ponds = new();

    /// <summary>Randradius in Richtung des Punkts (elliptisch, leicht unregelmäßig).</summary>
    public float PondEdge(Pond p, float x, float z)
    {
        var d = new Vector2(x, z) - p.Center;
        float a = MathF.Atan2(d.Y, d.X) - p.Angle;
        float wob = 1f + 0.13f * MathF.Sin(a * 3f + p.Id * 1.7f) + 0.07f * MathF.Sin(a * 5f + p.Id * 0.6f);
        float ell = 1f / MathF.Sqrt(MathF.Cos(a) * MathF.Cos(a) / (p.Stretch * p.Stretch) + MathF.Sin(a) * MathF.Sin(a));
        return p.R * ell * wob;
    }

    /// <summary>Gewässer an einer Stelle (Wasserspiegel über dem Grund), sonst null.</summary>
    public Pond PondAt(float x, float z, float margin = 0)
    {
        foreach (var p in Ponds)
        {
            float dx = x - p.Center.X, dz = z - p.Center.Y;
            float lim = p.R * MathF.Max(p.Stretch, 1f) * 1.25f + margin;
            if (dx * dx + dz * dz > lim * lim) continue;
            if (MathF.Sqrt(dx * dx + dz * dz) <= PondEdge(p, x, z) + margin) return p;
        }
        return null;
    }

    /// <summary>Wassertiefe am Punkt (0 = trocken).</summary>
    public float WaterDepth(float x, float z)
    {
        var p = PondAt(x, z, 1.5f);
        if (p != null || Land == null) return p == null ? 0f : MathF.Max(0, p.Level - Height(x, z));
        float lv = WaterLevelAt(x, z);
        return float.IsNaN(lv) ? 0f : MathF.Max(0, lv - Height(x, z));
    }

    /// <summary>
    /// Teiche und Weiher im offenen Gelände (fern von Straßen, Häusern, Anlagen), Löschteiche am Dorfrand.
    /// Mulde ins Höhenfeld (Wasserspiegel knapp unter dem niedrigsten Uferpunkt, damit nichts überläuft), schlammige Ufer.
    /// </summary>
    private void PlacePonds(Rng r)
    {
        Ponds.Clear();
        var want = new List<(PondKind kind, float rMin, float rMax, int settlement)>();
        int open = (int)MathF.Round(Half * 2f / 3072f * (Half * 2f / 3072f) * r.Int(8, 13));
        for (int k = 0; k < open; k++) want.Add(r.Chance(0.3) ? (PondKind.Weiher, 22f, 38f, -1) : (PondKind.Teich, 9f, 18f, -1));
        for (int si = 0; si < Settlements.Count; si++)
            if (Settlements[si].Type == SettlementType.Village && r.Chance(0.6)) want.Add((PondKind.Loeschteich, 6f, 8.5f, si));
        foreach (var (kind, rMin, rMax, si) in want)
        {
            for (int tries = 0; tries < (kind == PondKind.Weiher ? 900 : 300); tries++)
            {
                Vector2 c;
                if (si >= 0)
                {
                    var s = Settlements[si];
                    float a = r.Range(0, MathF.Tau), d = r.Range(s.Radius * 0.45f, s.Radius * 1.1f);
                    c = s.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
                }
                else c = new Vector2(r.Range(-Half + 120, Half - 120), r.Range(-Half + 120, Half - 120));
                float R = r.Range(rMin, rMax), st = r.Range(1.0f, kind == PondKind.Weiher ? 1.7f : 1.35f);
                float reach = R * st + (si >= 0 ? 15f : 25f);   // Wasser plus flache Böschung (14 m)
                if (!SiteFree(c, reach, si >= 0)) continue;
                if (Slope(c.X, c.Y) > (si >= 0 ? 0.12f : 0.1f)) continue;
                if (Height(c.X, c.Y) > 130f) continue;
                if (Ponds.Any(p => p.Center.DistanceTo(c) < p.R * p.Stretch + reach + 30f)) continue;
                var pond = new Pond
                {
                    Id = Ponds.Count, Kind = kind, Center = c, R = R, Stretch = st, Angle = r.Range(0, MathF.PI), Settlement = si,
                    Depth = kind == PondKind.Loeschteich ? 1.1f : kind == PondKind.Weiher ? r.Range(1.2f, 1.6f) : r.Range(0.8f, 1.2f),
                };
                // Wasserspiegel: niedrigster Uferpunkt minus 0,3 m
                float rim = float.MaxValue, rimMax = float.MinValue;
                for (int k = 0; k < 48; k++)
                {
                    float a = k * MathF.Tau / 48f;
                    var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                    float e = PondEdge(pond, c.X + dir.X * 100f, c.Y + dir.Y * 100f);
                    var q = c + dir * (e + 1.5f);
                    float hq = Height(q.X, q.Y);
                    rim = MathF.Min(rim, hq); rimMax = MathF.Max(rimMax, hq);
                }
                // Wasser sammelt sich in Mulden: nur fast ebene Ufer (sonst entstünde am Hang eine Abbruchkante)
                if (rimMax - rim > (si >= 0 ? 1.2f : 2.2f)) continue;
                pond.Level = rim - 0.3f;
                Carve(pond);
                Ponds.Add(pond);
                break;
            }
        }
        Log.AppendLine($"Gewässer: {Ponds.Count(p => p.Kind == PondKind.Teich)} Teiche, {Ponds.Count(p => p.Kind == PondKind.Weiher)} Weiher, {Ponds.Count(p => p.Kind == PondKind.Loeschteich)} Löschteiche");
    }

    private bool SiteFree(Vector2 c, float reach, bool village)
    {
        int steps = 16;
        for (int ring = 0; ring <= 3; ring++)
            for (int k = 0; k < (ring == 0 ? 1 : steps); k++)
            {
                float a = k * MathF.Tau / steps, d = reach * ring / 3f;
                float x = c.X + MathF.Cos(a) * d, z = c.Y + MathF.Sin(a) * d;
                if (MathF.Abs(x) > Half - 40 || MathF.Abs(z) > Half - 40) return false;
                if (Obstacles.Inside(x, z, village ? 4f : 12f)) return false;
                if (RoadMask(x, z) > 0.0f) return false;
                if (Land != null && (LakeIndex(x, z) >= 0 || RiverBankDistance(x, z) < 8f)) return false;
                if (!village && SettlementAt(x, z, 25f) != null) return false;
                if (Bunkers.Any(b => b.Bounds.Grow(15f).HasPoint(new Vector3(x, b.Bounds.GetCenter().Y, z)))) return false;
            }
        if (DistanceToRoad(c, out var rd) < reach + (rd?.Width ?? 0) / 2 + 4f) return false;
        return true;
    }

    private void Carve(Pond p)
    {
        float maxR = p.R * MathF.Max(p.Stretch, 1f) * 1.25f + 15f;
        int i0 = (int)((p.Center.X - maxR + Half) / Cell), i1 = (int)((p.Center.X + maxR + Half) / Cell) + 1;
        int j0 = (int)((p.Center.Y - maxR + Half) / Cell), j1 = (int)((p.Center.Y + maxR + Half) / Cell) + 1;
        for (int j = Math.Max(0, j0); j <= Math.Min(N - 1, j1); j++)
            for (int i = Math.Max(0, i0); i <= Math.Min(N - 1, i1); i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                float d = new Vector2(x, z).DistanceTo(p.Center);
                float e = PondEdge(p, x, z);
                int k = j * N + i;
                if (d < e)
                {
                    float t = d / e;
                    float bottom = p.Level - p.Depth * (1f - t * t) * (1f - t * t) - 0.25f * (1f - t);
                    _h[k] = MathF.Min(_h[k], bottom);
                    _dirt[k] = 255;
                }
                else if (d < e + 14f)
                {
                    // Uferböschung flach (höchstens etwa 1:4) zum Wasser, schlammiger Saum in den ersten 6 m
                    float w0 = d - e;
                    float bank = p.Level + 0.05f + w0 * 0.25f;
                    if (_h[k] > bank)
                    {
                        float blend = Math.Clamp((w0 - 8f) / 6f, 0f, 1f);   // ab 8 m sanft ins ursprüngliche Gelände
                        _h[k] = Mathf.Lerp(bank, _h[k], blend * blend);
                    }
                    if (w0 < 6f) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(255 * (1f - w0 / 6f) * 0.75f));
                }
            }
    }
}

/// <summary>Wasserflächen als Polar-Netz je Gewässer; UV.x = Abstand zum Ufer (0 Mitte, 1 Ufer).</summary>
public static class WaterMesh
{
    public static ShaderMaterial Mat;

    public static Node3D Build(WorldGen w)
    {
        Mat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
        var root = new Node3D { Name = "Gewaesser" };
        foreach (var p in w.Ponds)
        {
            const int rings = 8, seg = 56;
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            var verts = new Vector3[rings + 1, seg];
            var uvs = new float[rings + 1, seg];
            for (int k = 0; k < seg; k++)
            {
                float a = k * MathF.Tau / seg;
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                float e = w.PondEdge(p, p.Center.X + dir.X * 100f, p.Center.Y + dir.Y * 100f);
                for (int r = 0; r <= rings; r++)
                {
                    float f = r / (float)rings;
                    float rad = (e + 1.2f) * f;
                    verts[r, k] = new Vector3(dir.X * rad, 0, dir.Y * rad);
                    uvs[r, k] = rad / e;
                }
            }
            void V(int r, int k) { st.SetNormal(Vector3.Up); st.SetUV(new Vector2(uvs[r, k], 0)); st.AddVertex(verts[r, k]); }
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < seg; k++)
                {
                    int k2 = (k + 1) % seg;
                    V(r, k); V(r + 1, k2); V(r + 1, k);
                    if (r > 0) { V(r, k); V(r, k2); V(r + 1, k2); }
                }
            var mi = new MeshInstance3D
            {
                Mesh = st.Commit(), MaterialOverride = Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(p.Center.X, p.Level, p.Center.Y), VisibilityRangeEnd = 1200f,
            };
            mi.SetInstanceShaderParameter("depth", p.Depth);
            root.AddChild(mi);
        }
        return root;
    }
}
