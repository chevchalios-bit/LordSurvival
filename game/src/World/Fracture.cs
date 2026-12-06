using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Zerstörungsstufen mit echten Kratern (Lord 6.12. 15:48, Master v18 04d): Ein beschädigter Block wird als Distanzfeld
/// beschrieben (Form aus Kästen/Keilen minus zufällige Krater-Vielflächner mit leichtem Rauschen) und mit Surface Nets
/// neu vernetzt. Das Netz ist dadurch geschlossen (wasserdicht), ohne Selbstüberschneidung und bleibt in der Blockhülle.
/// Bruchflächen tragen UV2.x = 1 (Innenmaterial im Blockshader, Technical Artist), Normalen kommen aus dem Feld:
/// heile Flächen bleiben eben, Bruchflächen weich schattiert. Bruchbild aus Blockposition und Kennung → nach dem Laden gleich.
/// Kosten: nur beim Stufenwechsel im Hintergrund-Neuaufbau, etwa 1–3 Tsd. Dreiecke je beschädigtem 1-m-Block.
/// </summary>
public static class Fracture
{
    private const float Snap = 0f;
    /// <summary>Nur für Tests: letztes Netz mit Punktindizes (Topologie-Prüfung).</summary>
    [ThreadStatic] public static List<Vector3> DebugVerts;
    [ThreadStatic] public static List<(int a, int b, int c)> DebugTris;
    public static bool Debug;
    /// <summary>Konvexer Körper als Ebenen (Normale nach außen, Abstand) oder als achsparalleler/gedrehter Kasten.</summary>
    internal sealed class Solid
    {
        public bool IsBox; public Vector3 C, H; public Basis InvRot = Basis.Identity;
        public (Vector3 n, float d)[] Planes;
        public float Sdf(Vector3 q)
        {
            if (IsBox)
            {
                var l = InvRot * (q - C);
                var e = new Vector3(MathF.Abs(l.X) - H.X, MathF.Abs(l.Y) - H.Y, MathF.Abs(l.Z) - H.Z);
                var o = new Vector3(MathF.Max(e.X, 0), MathF.Max(e.Y, 0), MathF.Max(e.Z, 0));
                return o.Length() + MathF.Min(MathF.Max(e.X, MathF.Max(e.Y, e.Z)), 0);
            }
            float m = float.MinValue;
            foreach (var (n, d) in Planes) m = MathF.Max(m, n.Dot(q) - d);
            return m;
        }
    }

    public sealed class Field
    {
        internal readonly List<Solid> Parts = new();
        internal readonly List<(Vector3 pc, Vector3[] m, float[] r)> Craters = new();
        internal uint Seed;
        public Vector3 Min, Max;
        /// <summary>Dünnstes Teil der Form (m): das Gitter wird so fein, dass mindestens gut zwei Zellen hineinpassen.</summary>
        public float MinFeature = float.MaxValue;
        public float ShapeSdf(Vector3 q) { float s = float.MaxValue; foreach (var p in Parts) s = MathF.Min(s, p.Sdf(q)); return s; }
        /// <summary>Abstand zum Kraterinneren (negativ = im Krater), mit Rauschen für unregelmäßige Bruchkanten.</summary>
        public float CraterSdf(Vector3 q)
        {
            float best = float.MaxValue;
            foreach (var (pc, m, r) in Craters)
            {
                float c = float.MinValue;
                for (int i = 0; i < m.Length; i++) c = MathF.Max(c, (q - pc).Dot(m[i]) - r[i]);
                best = MathF.Min(best, c);
            }
            return best == float.MaxValue ? best : best + 0.02f * Noise(q * 7f);
        }
        public float Sdf(Vector3 q) { float s = ShapeSdf(q); return Craters.Count == 0 ? s : MathF.Max(s, -CraterSdf(q)); }
        public bool IsBreak(Vector3 q) => Craters.Count > 0 && -CraterSdf(q) >= ShapeSdf(q) - 1e-4f;

        private float Noise(Vector3 p)
        {
            int x0 = (int)MathF.Floor(p.X), y0 = (int)MathF.Floor(p.Y), z0 = (int)MathF.Floor(p.Z);
            float fx = p.X - x0, fy = p.Y - y0, fz = p.Z - z0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float H(int x, int y, int z) { uint h = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791) ^ Seed; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFF) / 32767.5f - 1f; }
            float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(H(x0, y0, z0), H(x0 + 1, y0, z0), fx), L(H(x0, y0 + 1, z0), H(x0 + 1, y0 + 1, z0), fx), fy),
                     L(L(H(x0, y0, z0 + 1), H(x0 + 1, y0, z0 + 1), fx), L(H(x0, y0 + 1, z0 + 1), H(x0 + 1, y0 + 1, z0 + 1), fx), fy), fz);
        }
    }

    /// <summary>Feld eines geformten Blocks (Kästen und Keile aus dem Blockkatalog).</summary>
    public static Field ForShape(int shape, Vector3 origin, int rot)
    {
        var f = new Field();
        var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); var mx = -mn;
        foreach (var p in Blocks.Shapes[shape])
        {
            if (p.IsBox)
            {
                var (a, b) = Blocks.BoxWorld(p, origin, rot);
                f.Parts.Add(new Solid { IsBox = true, C = (a + b) / 2, H = (b - a) / 2 });
                mn = mn.Min(a); mx = mx.Max(b);
                continue;
            }
            foreach (var q in Blocks.WorldPoints(p, origin, rot)) { mn = mn.Min(q); mx = mx.Max(q); }
            f.Parts.Add(new Solid { Planes = Blocks.Planes(p, origin, rot) });
        }
        f.Min = mn; f.Max = mx;
        f.MinFeature = shape < Blocks.Count ? Blocks.All[shape].MinThick : float.MaxValue;
        return f;
    }

    /// <summary>Feld eines (gedrehten) Kastens.</summary>
    public static Field ForBox(Vector3 c, Vector3 size, Basis rot)
    {
        var f = new Field();
        f.Parts.Add(new Solid { IsBox = true, C = c, H = size / 2, InvRot = rot.Inverse() });
        var ext = (rot.Column0 * size.X).Abs() / 2 + (rot.Column1 * size.Y).Abs() / 2 + (rot.Column2 * size.Z).Abs() / 2;
        f.Min = c - ext; f.Max = c + ext;
        return f;
    }

    /// <summary>Zufällige Krater je Stufe (1, 2, 3, 5) an Ecken, Kanten und Flächen.</summary>
    public static void AddCraters(Field f, Vector3 center, int stage, int seed)
    {
        uint hs = (uint)(seed * 2654435761u) ^ (uint)(int)(center.X * 97f) * 73856093u ^ (uint)(int)(center.Y * 89f) * 19349663u ^ (uint)(int)(center.Z * 83f) * 83492791u;
        if (hs == 0) hs = 1;
        float Rs() { hs ^= hs << 13; hs ^= hs >> 17; hs ^= hs << 5; return (hs & 0xFFFFFF) / 16777215f; }
        f.Seed = hs * 2246822519u;
        int craters = stage switch { 1 => 1, 2 => 2, 3 => 3, _ => 5 };
        var size = f.Max - f.Min;
        float maxDim = MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        float inner = MathF.Max(0.02f, -f.ShapeSdf(center));   // halbe Dicke an der Mitte
        float rMin = stage switch { 1 => 0.14f, 2 => 0.18f, 3 => 0.22f, _ => 0.26f }, rMax = stage switch { 1 => 0.22f, 2 => 0.28f, 3 => 0.34f, _ => 0.4f };
        for (int k = 0; k < craters; k++)
        {
            var d = new Vector3(Rs() < 0.5f ? -1 : 1, Rs() < 0.5f ? -1 : 1, Rs() < 0.5f ? -1 : 1) * new Vector3(0.2f + Rs(), 0.2f + Rs(), 0.2f + Rs());
            float t = Rs();
            if (t < 0.25f) d.X *= 0.15f; else if (t < 0.5f) d.Z *= 0.15f; else if (t < 0.62f) { d.X *= 0.15f; d.Z *= 0.15f; } else if (t < 0.72f) { d.Y *= 0.15f; d.Z *= 0.15f; }
            d = d.Normalized();
            // Oberflächenpunkt entlang d suchen
            float step = 0.02f, tt = 0; var pc = center;
            for (int i = 0; i < 400; i++) { tt += step; pc = center + d * tt; if (f.ShapeSdf(pc) >= 0) break; }
            float rad = MathF.Max(0.05f, MathF.Min(maxDim * (rMin + (rMax - rMin) * Rs()), MathF.Max(inner * 1.6f, 0.08f)));
            const int nf = 8;
            var m = new Vector3[nf]; var r = new float[nf];
            for (int i = 0; i < nf; i++) { m[i] = new Vector3(Rs() * 2 - 1, Rs() * 2 - 1, Rs() * 2 - 1).Normalized(); r[i] = rad * (0.6f + 0.6f * Rs()); }
            f.Craters.Add((pc, m, r));
        }
    }

    /// <summary>Surface Nets über das Feld; schreibt Dreiecke, Normalen, Farbe und UV2 (Bruch) in den Baukasten.</summary>
    public static int Mesh(MeshBuilder b, Field f, Color col)
    {
        var size = f.Max - f.Min;
        float maxDim = MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        float h = MathF.Max(1f / 12f, maxDim / 30f);
        if (f.MinFeature < 2.2f * h) h = MathF.Max(f.MinFeature / 2.2f, 0.035f);
        var o = f.Min - new Vector3(h, h, h) * 1.5f;
        int nx = (int)MathF.Ceiling((size.X + 3 * h) / h) + 1, ny = (int)MathF.Ceiling((size.Y + 3 * h) / h) + 1, nz = (int)MathF.Ceiling((size.Z + 3 * h) / h) + 1;
        var s = new float[nx * ny * nz];
        int I(int x, int y, int z) => (z * ny + y) * nx + x;
        Vector3 P(int x, int y, int z) => o + new Vector3(x, y, z) * h;
        for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) s[I(x, y, z)] = f.Sdf(P(x, y, z));
        // Werte sehr nahe 0 (Gitterpunkt liegt fast auf einer Formfläche) nach außen schieben: sonst entstehen entartete, umgeklappte Splitterdreiecke
        for (int k = 0; k < s.Length; k++) if (MathF.Abs(s[k]) < 1e-5f) s[k] = 1e-5f;
        // Marching Tetrahedra (Kuhn-Zerlegung, an Nachbarwürfeln deckungsgleich): eindeutig, daher immer geschlossen und mannigfaltig.
        var verts = new List<Vector3>();
        var edgeV = new Dictionary<long, int>();
        int EV(int ia, int ib)
        {
            if (ia > ib) (ia, ib) = (ib, ia);
            long key = (long)ia * s.Length + ib;
            if (edgeV.TryGetValue(key, out int vi)) return vi;
            int ax = ia % nx, ay = ia / nx % ny, az = ia / (nx * ny), bx = ib % nx, by = ib / nx % ny, bz = ib / (nx * ny);
            float t = s[ia] / (s[ia] - s[ib]);
            // Schnitt nahe an einem Gitterpunkt: auf den Punkt legen und mit allen Kanten dort teilen (keine Splitter)
            if (t < Snap || t > 1 - Snap)
            {
                int g = t < Snap ? ia : ib;
                long gk = -1 - g;
                if (!edgeV.TryGetValue(gk, out vi)) { vi = verts.Count; verts.Add(t < Snap ? P(ax, ay, az) : P(bx, by, bz)); edgeV[gk] = vi; }
                edgeV[key] = vi;
                return vi;
            }
            vi = verts.Count; verts.Add(P(ax, ay, az).Lerp(P(bx, by, bz), t)); edgeV[key] = vi;
            return vi;
        }
        var tetra = new[] { (0, 1, 3, 7), (0, 3, 2, 7), (0, 2, 6, 7), (0, 6, 4, 7), (0, 4, 5, 7), (0, 5, 1, 7) };
        var triList = new List<(int a, int b, int c)>();
        Span<int> ci = stackalloc int[8];
        Span<int> tin = stackalloc int[4]; Span<int> tout = stackalloc int[4];
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int inside = 0;
            for (int k = 0; k < 8; k++) { ci[k] = I(x + (k & 1), y + ((k >> 1) & 1), z + ((k >> 2) & 1)); if (s[ci[k]] < 0) inside++; }
            if (inside == 0 || inside == 8) continue;
            foreach (var (t0, t1, t2, t3) in tetra)
            {
                int ni = 0, no = 0;
                foreach (int c in new[] { ci[t0], ci[t1], ci[t2], ci[t3] }) { if (s[c] < 0) tin[ni++] = c; else tout[no++] = c; }
                if (ni == 0 || ni == 4) continue;
                var cin = Vector3.Zero; var cout = Vector3.Zero;
                for (int k = 0; k < ni; k++) cin += P(tin[k] % nx, tin[k] / nx % ny, tin[k] / (nx * ny));
                for (int k = 0; k < no; k++) cout += P(tout[k] % nx, tout[k] / nx % ny, tout[k] / (nx * ny));
                var dir = cout / no - cin / ni;
                void Add(int a, int bb, int c)
                {
                    var fn = (verts[c] - verts[a]).Cross(verts[bb] - verts[a]);   // Godot: Uhrzeigersinn vorne
                    if (a == bb || bb == c || c == a) return;   // auf Gitterpunkt zusammengefallen
                    if (fn.Dot(dir) < 0) (bb, c) = (c, bb);
                    triList.Add((a, bb, c));
                }
                if (ni == 1) Add(EV(tin[0], tout[0]), EV(tin[0], tout[1]), EV(tin[0], tout[2]));
                else if (ni == 3) Add(EV(tout[0], tin[0]), EV(tout[0], tin[1]), EV(tout[0], tin[2]));
                else
                {
                    int q0 = EV(tin[0], tout[0]), q1 = EV(tin[0], tout[1]), q2 = EV(tin[1], tout[1]), q3 = EV(tin[1], tout[0]);
                    Add(q0, q1, q2); Add(q0, q2, q3);
                }
            }
        }
        // Normalen aus dem Feld, Bruchmarke je Punkt
        var nrm = new Vector3[verts.Count]; var brk = new bool[verts.Count];
        float e = h * 0.5f;
        for (int i = 0; i < verts.Count; i++)
        {
            var q = verts[i];
            var g = new Vector3(f.Sdf(q + new Vector3(e, 0, 0)) - f.Sdf(q - new Vector3(e, 0, 0)), f.Sdf(q + new Vector3(0, e, 0)) - f.Sdf(q - new Vector3(0, e, 0)), f.Sdf(q + new Vector3(0, 0, e)) - f.Sdf(q - new Vector3(0, 0, e)));
            nrm[i] = g.LengthSquared() > 1e-12f ? g.Normalized() : Vector3.Up;
            brk[i] = f.IsBreak(q);
        }
        var fresh = new Color(MathF.Min(1, col.R * 1.08f), MathF.Min(1, col.G * 1.06f), MathF.Min(1, col.B * 1.02f), col.A);
        foreach (var (ta, tb, tc) in triList)
            foreach (var k in new[] { ta, tb, tc })
            {
                b.V.Add(verts[k]); b.N.Add(nrm[k]); b.C.Add(brk[k] ? fresh : col);
                b.U2.Add(new Vector2(brk[k] ? 1f : 0f, 0f));
            }
        int tris = triList.Count;
        if (Debug) { DebugVerts = verts; DebugTris = triList; }
        return tris;
    }

    /// <summary>Beschädigtes Teil komplett erzeugen (Netz statt Würfel). start = Index, ab dem das Teil im Baukasten steht.</summary>
    public static void Replace(MeshBuilder b, int start, Field f, Vector3 center, int stage, int seed, Color col)
    {
        b.V.RemoveRange(start, b.V.Count - start); b.N.RemoveRange(start, b.N.Count - start); b.C.RemoveRange(start, b.C.Count - start);
        b.U2 ??= new List<Vector2>();
        if (b.U2.Count > start) b.U2.RemoveRange(start, b.U2.Count - start);
        while (b.U2.Count < start) b.U2.Add(Vector2.Zero);
        AddCraters(f, center, stage, seed);
        Mesh(b, f, col);
    }
}
