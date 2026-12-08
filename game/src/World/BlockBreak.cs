using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Zerstörungsstufen 1–4 für dünne und kleine Formen (Leisten, Stangen, Gitter, Sprossen), für die ein Krater nichts übrig ließe
/// (Master v18 04d „verlieren echte Stücke“, Bau-QS Runde 3): jedes Teil bricht entlang seiner Längsachse segmentweise ab,
/// mit schräger, gezackter Bruchkante (zwei gegeneinander geneigte Schnitte) und Splittern, die aus der Bruchfläche stehen.
/// Alles bleibt innerhalb des ursprünglichen Teils, daher keine Überstände und keine Durchsicht durch Fugen.
/// Bruchflächen bekommen UV2.x = 1 (Innenmaterial im Blockshader, wie bei Fracture).
/// </summary>
public static class BlockBreak
{
    private static readonly float[] Lost = { 0f, 0.14f, 0.3f, 0.46f, 0.62f };

    /// <summary>Teile der beschädigten Form in Zellkoordinaten und die Bruchebenen (für UV2).</summary>
    public static List<(BlockPoly p, List<(Vector3 n, float d)> cuts)> Parts(int shape, int stage, int seed)
    {
        var res = new List<(BlockPoly, List<(Vector3, float)>)>();
        var parts = Blocks.Shapes[shape];
        var rng = new Random(seed * 7919 + shape * 31 + stage);
        // ab Stufe 3 fallen bei mehrteiligen Formen ganze Teile weg (mindestens eines bleibt)
        int drop = parts.Length > 2 && stage >= 3 ? (int)MathF.Floor(parts.Length * (stage == 3 ? 0.2f : 0.4f)) : 0;
        var gone = new HashSet<int>();
        while (gone.Count < drop) gone.Add(rng.Next(parts.Length));
        for (int pi = 0; pi < parts.Length; pi++)
        {
            if (gone.Contains(pi)) continue;
            var p = parts[pi];
            var size = p.Max - p.Min;
            int ax = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            float len = size[ax];
            var axis = Vector3.Zero; axis[ax] = 1;
            bool fromMax = ax == 1 || rng.Next(2) == 0;   // senkrechte Teile brechen oben ab, sonst schwebt der Rest
            var dir = fromMax ? axis : -axis;          // Seite, die abbricht
            // zwei Querachsen für die Neigung der Bruchschnitte
            var t1 = Vector3.Zero; t1[(ax + 1) % 3] = 1;
            var t2 = Vector3.Zero; t2[(ax + 2) % 3] = 1;
            float a1 = 0.35f + (float)rng.NextDouble() * 0.5f, a2 = 0.2f + (float)rng.NextDouble() * 0.4f;
            var tA = rng.Next(2) == 0 ? t1 : t2;
            var mid = (p.Min + p.Max) / 2;
            var n1 = (dir + tA * a1).Normalized(); var n2 = (dir - tA * a2).Normalized();
            // Bruchkante so legen, dass das Teil den Anteil Lost[stage] seines Volumens verliert (Halbierungssuche entlang der Achse)
            float pv = p.Volume(), target = pv * (1 - Lost[stage]);
            List<(Vector3, float)> CutsAt(float x)
            {
                var a = mid; a[ax] = x;
                return new List<(Vector3, float)> { (n1, n1.Dot(a)), (n2, n2.Dot(a - tA * 0.04f)) };
            }
            BlockPoly Cut(List<(Vector3, float)> cs) { var r = p; foreach (var (n, d) in cs) r = SafeClip(r, n, d); return r; }
            float lo = p.Min[ax] - len, hi = p.Max[ax] + len;   // fromMax: kleineres x = weniger Rest
            for (int it = 0; it < 18; it++)
            {
                float m = (lo + hi) / 2;
                var r = Cut(CutsAt(fromMax ? m : -m + p.Min[ax] + p.Max[ax]));
                float v = r?.Volume() ?? 0;
                if (v > target) hi = m; else lo = m;
            }
            float xs = fromMax ? (lo + hi) / 2 : -(lo + hi) / 2 + p.Min[ax] + p.Max[ax];
            var at = mid; at[ax] = xs;
            var cuts = CutsAt(xs);
            var q = Cut(cuts);
            if (q == null || q.Volume() < 1e-5f) continue;
            res.Add((q, cuts));
            // Splitter: schmaler Span des alten Teils, der ein Stück über die Bruchkante hinaussteht
            if (stage >= 1 && len > 0.2f)
            {
                float ext = MathF.Min(0.08f, len * 0.12f);
                var tB = tA == t1 ? t2 : t1;
                float w = MathF.Max(0.01f, MathF.Min(size[(ax + 1) % 3], size[(ax + 2) % 3]) * 0.3f);
                float off = ((float)rng.NextDouble() - 0.5f) * size[Array.IndexOf(new[] { t1, t2 }, tB) == 0 ? (ax + 1) % 3 : (ax + 2) % 3] * 0.5f;
                var c = mid + tB * off;
                var nS = (dir + tA * 0.9f).Normalized();
                var s = SafeClip(SafeClip(SafeClip(SafeClip(SafeClip(p, dir, dir.Dot(at) + ext), -dir, -dir.Dot(at) + 0.02f),
                    tB, tB.Dot(c) + w / 2), -tB, -tB.Dot(c) + w / 2), nS, nS.Dot(at + dir * 0.015f));
                if (s != null && s.Volume() > 1e-6f) res.Add((s, new List<(Vector3, float)> { (dir, dir.Dot(at) + ext), ((dir + tA * 0.9f).Normalized(), (dir + tA * 0.9f).Normalized().Dot(at + dir * 0.015f)) }));
            }
        }
        // nichts schwebt (Lord 6.12.): nur Stücke, die über Berührung mit einem Stück auf dem Zellboden der Form verbunden sind, bleiben
        if (res.Count > 1)
        {
            float floor = float.MaxValue; foreach (var p in parts) floor = MathF.Min(floor, p.Min.Y);
            var keep = new bool[res.Count]; var queue = new Queue<int>();
            for (int i = 0; i < res.Count; i++) if (res[i].Item1.Min.Y <= floor + 0.02f) { keep[i] = true; queue.Enqueue(i); }
            static bool Touch(BlockPoly a, BlockPoly b) => a.Min.X <= b.Max.X + 0.01f && b.Min.X <= a.Max.X + 0.01f && a.Min.Y <= b.Max.Y + 0.01f && b.Min.Y <= a.Max.Y + 0.01f && a.Min.Z <= b.Max.Z + 0.01f && b.Min.Z <= a.Max.Z + 0.01f;
            while (queue.Count > 0) { int i = queue.Dequeue(); for (int j = 0; j < res.Count; j++) if (!keep[j] && Touch(res[i].Item1, res[j].Item1)) { keep[j] = true; queue.Enqueue(j); } }
            if (keep.Any(k => k)) res = res.Where((_, i) => keep[i]).ToList();
        }
        if (res.Count == 0)
        {
            // Stufe 4 bei sehr kleinen Formen: ein Rest bleibt stehen, damit der Block noch zu sehen ist
            var p = parts[0];
            var r = p.Clip(Vector3.Up, p.Min.Y + (p.Max.Y - p.Min.Y) * 0.35f);
            if (r != null) res.Add((r, new List<(Vector3, float)> { (Vector3.Up, p.Min.Y + (p.Max.Y - p.Min.Y) * 0.35f) }));
        }
        return res;
    }

    /// <summary>Schnitt, der ein geschlossenes Teil liefert: liegt die Ebene fast auf einer Ecke, wird sie minimal verschoben.</summary>
    private static BlockPoly SafeClip(BlockPoly p, Vector3 n, float d)
    {
        if (p == null) return null;
        for (int t = 0; t < 4; t++)
        {
            var r = p.Clip(n, d + t * 0.0017f * n.Length());
            if (r == null || Closed(r)) return r;
        }
        return null;
    }

    public static bool Closed(BlockPoly p)
    {
        var edges = new HashSet<(int, int)>();
        foreach (var f in p.F) for (int k = 0; k < f.Length; k++) if (!edges.Add((f[k], f[(k + 1) % f.Length]))) return false;
        foreach (var (a, b) in edges) if (!edges.Contains((b, a))) return false;
        return true;
    }

    /// <summary>Obergrenze an Dreiecken je beschädigtem Block (Code-QS 6.12., Stand 0.41 max 7.856).</summary>
    public const int MaxTris = 8000;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, bool> _dense = new();

    /// <summary>Beschädigte Form ab start: Krater, wo die Form dick genug ist; sonst – oder wenn der Krater mehr als MaxTris Dreiecke
    /// bräuchte (die Form wird dann gemerkt) – Bruchstücke. Gibt die Zahl der Dreiecke zurück.</summary>
    public static int Damaged(MeshBuilder b, int start, int shape, Vector3 origin, int rot, Vector3 center, int stage, int seed, Color col, Fracture.Break kind, byte held = 0b1111)
    {
        if (Blocks.CraterOk(shape) && !_dense.ContainsKey(shape))
        {
            var fs = Fracture.ForShape(shape, origin, rot); fs.Held = held;
            Fracture.Replace(b, start, fs, center, stage, seed, col, kind);
            int n = (b.Count - start) / 3;
            if (n <= MaxTris) return n;
            _dense[shape] = true;
        }
        Replace(b, start, shape, origin, rot, stage, seed, col);
        return (b.Count - start) / 3;
    }

    /// <summary>Ersetzt das ab start geschriebene Netz durch die beschädigte Fassung.</summary>
    public static void Replace(MeshBuilder b, int start, int shape, Vector3 origin, int rot, int stage, int seed, Color col)
    {
        b.V.RemoveRange(start, b.V.Count - start); b.N.RemoveRange(start, b.N.Count - start); b.C.RemoveRange(start, b.C.Count - start);
        b.U2 ??= new List<Vector2>();
        if (b.U2.Count > start) b.U2.RemoveRange(start, b.U2.Count - start);
        while (b.U2.Count < start) b.U2.Add(Vector2.Zero);
        bool mir = Blocks.Mirrored(rot);
        foreach (var (p, cuts) in Parts(shape, stage, seed))
        {
            var w = Blocks.WorldPoints(p, origin, rot);
            for (int fi = 0; fi < p.F.Length; fi++)
            {
                var f = p.F[fi];
                var n = p.Normal(fi);
                bool brk = false;
                foreach (var (cn, cd) in cuts) if (n.Dot(cn) > 0.999f && MathF.Abs(cn.Dot(p.P[f[0]]) - cd) < 2e-3f) { brk = true; break; }
                for (int k = 1; k + 1 < f.Length; k++)
                {
                    if (!mir) b.Tri(w[f[0]], w[f[k + 1]], w[f[k]], col, false);
                    else b.Tri(w[f[0]], w[f[k]], w[f[k + 1]], col, false);
                    for (int z = 0; z < 3; z++) b.U2.Add(new Vector2(brk ? 1 : 0, 0));
                }
            }
        }
    }
}
