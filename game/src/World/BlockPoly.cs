using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Konvexer Körper für den Blockkatalog (M2-27b): Punkte und Flächen (Vielecke, gegen den Uhrzeigersinn von außen gesehen).
/// Entsteht aus einem Kasten, der mit Halbräumen beschnitten wird. Daraus kommen Netz, Kollision (Kasten oder konvexe Hülle)
/// und Ebenen für das Distanzfeld der Krater (Fracture). Alle Maße in der lokalen Zelle [0, 1]³.
/// </summary>
public sealed class BlockPoly
{
    public Vector3[] P;
    public int[][] F;
    public bool IsBox;
    public Vector3 Min, Max;

    private const float Eps = 1e-5f;

    public static BlockPoly Box(Vector3 a, Vector3 b)
    {
        var p = new[]
        {
            new Vector3(a.X, a.Y, a.Z), new Vector3(b.X, a.Y, a.Z), new Vector3(b.X, a.Y, b.Z), new Vector3(a.X, a.Y, b.Z),
            new Vector3(a.X, b.Y, a.Z), new Vector3(b.X, b.Y, a.Z), new Vector3(b.X, b.Y, b.Z), new Vector3(a.X, b.Y, b.Z),
        };
        // gegen den Uhrzeigersinn von außen
        var f = new[]
        {
            new[] { 0, 1, 2, 3 },   // unten (-y)
            new[] { 4, 7, 6, 5 },   // oben (+y)
            new[] { 0, 4, 5, 1 },   // -z
            new[] { 3, 2, 6, 7 },   // +z
            new[] { 0, 3, 7, 4 },   // -x
            new[] { 1, 5, 6, 2 },   // +x
        };
        return new BlockPoly { P = p, F = f, IsBox = true, Min = a, Max = b };
    }

    public static BlockPoly Box(float x0, float y0, float z0, float x1, float y1, float z1) => Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
    public static BlockPoly Cell() => Box(Vector3.Zero, Vector3.One);

    /// <summary>Behält den Teil mit n·p ≤ d. Gibt null zurück, wenn nichts übrig bleibt.</summary>
    public BlockPoly Clip(Vector3 n, float d)
    {
        float len = n.Length(); n /= len; d /= len;
        var dist = new float[P.Length];
        bool anyOut = false, anyIn = false;
        for (int i = 0; i < P.Length; i++) { dist[i] = n.Dot(P[i]) - d; if (dist[i] > Eps) anyOut = true; if (dist[i] < -Eps) anyIn = true; }
        if (!anyOut) return this;
        if (!anyIn) return null;
        var pts = new List<Vector3>();
        var map = new Dictionary<long, int>();
        int Keep(int i) { long k = -1 - i; if (!map.TryGetValue(k, out int j)) { j = pts.Count; pts.Add(P[i]); map[k] = j; } return j; }
        int Cut(int i, int j)
        {
            long k = i < j ? ((long)i << 20) | (uint)j : ((long)j << 20) | (uint)i;
            if (!map.TryGetValue(k, out int r))
            {
                float t = dist[i] / (dist[i] - dist[j]);
                r = pts.Count; pts.Add(P[i] + (P[j] - P[i]) * t); map[k] = r;
            }
            return r;
        }
        var faces = new List<int[]>();
        var capEdges = new List<(int a, int b)>();
        foreach (var f in F)
        {
            var o = new List<int>();
            for (int k = 0; k < f.Length; k++)
            {
                int i = f[k], j = f[(k + 1) % f.Length];
                bool ii = dist[i] <= Eps, jj = dist[j] <= Eps;
                if (ii) o.Add(Keep(i));
                if ((dist[i] < -Eps && dist[j] > Eps) || (dist[i] > Eps && dist[j] < -Eps)) o.Add(Cut(i, j));
            }
            var oo = Dedup(o);
            if (oo.Count >= 3) faces.Add(oo.ToArray());
        }
        // Deckfläche: alle Punkte auf der Schnittebene, um die Normale sortiert
        var on = new List<int>();
        for (int i = 0; i < pts.Count; i++) if (MathF.Abs(n.Dot(pts[i]) - d) <= 1e-4f) on.Add(i);
        if (on.Count >= 3)
        {
            var c = Vector3.Zero; foreach (int i in on) c += pts[i]; c /= on.Count;
            var u = (MathF.Abs(n.X) < 0.9f ? Vector3.Right : Vector3.Up).Cross(n).Normalized();
            var v = n.Cross(u);
            on.Sort((a, b) => MathF.Atan2((pts[a] - c).Dot(v), (pts[a] - c).Dot(u)).CompareTo(MathF.Atan2((pts[b] - c).Dot(v), (pts[b] - c).Dot(u))));
            var cap = Dedup(on);
            if (cap.Count >= 3) faces.Add(cap.ToArray());
        }
        var r = new BlockPoly { F = faces.ToArray(), IsBox = false };
        r.P = pts.ToArray();
        r.Compact();
        return r.F.Length >= 4 ? r : null;
    }

    public BlockPoly Clip(float nx, float ny, float nz, float d) => Clip(new Vector3(nx, ny, nz), d);

    /// <summary>Nur unter einer Linie in der y-z-Ebene: y ≤ y0 + (y1 − y0)·z (Rampe steigt nach +z).</summary>
    public BlockPoly BelowZ(float y0, float y1) => Clip(new Vector3(0, 1, -(y1 - y0)), y0);
    public BlockPoly AboveZ(float y0, float y1) => Clip(new Vector3(0, -1, (y1 - y0)), -y0);

    private static List<int> Dedup(List<int> o)
    {
        var r = new List<int>();
        foreach (int i in o) if (r.Count == 0 || r[^1] != i) r.Add(i);
        while (r.Count > 1 && r[0] == r[^1]) r.RemoveAt(r.Count - 1);
        return r;
    }

    /// <summary>Doppelte Punkte zusammenlegen, ungenutzte entfernen, Min/Max setzen.</summary>
    private void Compact()
    {
        var uniq = new List<Vector3>();
        var remap = new int[P.Length];
        for (int i = 0; i < P.Length; i++)
        {
            int f = -1;
            for (int j = 0; j < uniq.Count; j++) if (uniq[j].DistanceSquaredTo(P[i]) < 1e-9f) { f = j; break; }
            if (f < 0) { f = uniq.Count; uniq.Add(P[i]); }
            remap[i] = f;
        }
        var faces = new List<int[]>();
        foreach (var f in F)
        {
            var l = new List<int>(); foreach (int i in f) l.Add(remap[i]);
            var d = Dedup(l);
            if (d.Count >= 3 && Area(uniq, d) > 1e-7f) faces.Add(d.ToArray());
        }
        P = uniq.ToArray(); F = faces.ToArray();
        Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); Max = -Min;
        foreach (var q in P) { Min = Min.Min(q); Max = Max.Max(q); }
    }

    private static float Area(List<Vector3> p, List<int> f)
    {
        var s = Vector3.Zero;
        for (int k = 1; k + 1 < f.Count; k++) s += (p[f[k]] - p[f[0]]).Cross(p[f[k + 1]] - p[f[0]]);
        return s.Length() * 0.5f;
    }

    /// <summary>Außennormale einer Fläche (Newell).</summary>
    public Vector3 Normal(int face)
    {
        var f = F[face]; var n = Vector3.Zero;
        for (int k = 0; k < f.Length; k++) { var a = P[f[k]]; var b = P[f[(k + 1) % f.Length]]; n += new Vector3((a.Y - b.Y) * (a.Z + b.Z), (a.Z - b.Z) * (a.X + b.X), (a.X - b.X) * (a.Y + b.Y)); }
        return n.Normalized();
    }

    public float Volume()
    {
        float v = 0; var o = P[0];
        foreach (var f in F)
            for (int k = 1; k + 1 < f.Length; k++) v += (P[f[0]] - o).Dot((P[f[k]] - o).Cross(P[f[k + 1]] - o));
        return MathF.Abs(v) / 6f;
    }

    /// <summary>Verschieben/Skalieren (für Teilstücke, z. B. halbe Breite).</summary>
    public BlockPoly Map(Func<Vector3, Vector3> m, bool flips = false)
    {
        var r = new BlockPoly { P = Array.ConvertAll(P, x => m(x)), IsBox = IsBox };
        r.F = flips ? Array.ConvertAll(F, f => { var g = (int[])f.Clone(); Array.Reverse(g); return g; }) : F;
        r.Min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); r.Max = -r.Min;
        foreach (var q in r.P) { r.Min = r.Min.Min(q); r.Max = r.Max.Max(q); }
        return r;
    }

    /// <summary>Konvexes Prisma aus einem Vieleck in der x-z-Ebene (gegen den Uhrzeigersinn von oben), Höhe y0..y1.</summary>
    public static BlockPoly PrismY(IList<Vector2> xz, float y0, float y1)
    {
        var b = Box(-1, y0, -1, 2, y1, 2);
        var c = Vector2.Zero; foreach (var q in xz) c += q; c /= xz.Count;
        for (int i = 0; i < xz.Count; i++)
        {
            var a = xz[i]; var e = xz[(i + 1) % xz.Count] - a;
            var n = new Vector3(e.Y, 0, -e.X);
            if (n.LengthSquared() < 1e-12f) continue;
            n = n.Normalized();
            if (n.Dot(new Vector3(c.X - a.X, 0, c.Y - a.Y)) > 0) n = -n;
            b = b?.Clip(n, n.Dot(new Vector3(a.X, 0, a.Y)));
        }
        return b;
    }
}
