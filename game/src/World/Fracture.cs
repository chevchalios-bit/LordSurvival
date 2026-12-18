using System;
using System.Collections.Generic;
using System.Linq;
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
    [ThreadStatic] public static int DebugThin;
    [ThreadStatic] public static int DebugBreakEdges;
    [ThreadStatic] public static List<List<(int r, int st, bool through)>> DebugBricks;
    /// <summary>Konvexer Körper als Ebenen (Normale nach außen, Abstand) oder als achsparalleler/gedrehter Kasten.</summary>
    internal sealed class Solid
    {
        public bool IsBox; public Vector3 C, H; public Basis InvRot = Basis.Identity;
        public (Vector3 n, float d)[] Planes;
        /// <summary>Umschließender Kasten (Leistung, Master v18 10e): weit entfernte Punkte ohne vollen Sdf abweisen.</summary>
        public Vector3 BMin = new(-1e9f, -1e9f, -1e9f), BMax = new(1e9f, 1e9f, 1e9f);
        public void Bounds()
        {
            if (IsBox)
            {
                var r = InvRot.Transposed();
                var e = new Vector3(MathF.Abs(r.X.X) * H.X + MathF.Abs(r.Y.X) * H.Y + MathF.Abs(r.Z.X) * H.Z,
                                    MathF.Abs(r.X.Y) * H.X + MathF.Abs(r.Y.Y) * H.Y + MathF.Abs(r.Z.Y) * H.Z,
                                    MathF.Abs(r.X.Z) * H.X + MathF.Abs(r.Y.Z) * H.Y + MathF.Abs(r.Z.Z) * H.Z);
                BMin = C - e; BMax = C + e;
                return;
            }
            BMin = new Vector3(-1e9f, -1e9f, -1e9f); BMax = -BMin;
            foreach (var (n, d) in Planes)   // achsparallele Ebenen begrenzen den Kasten
            {
                if (n.X > 0.999f) BMax.X = MathF.Min(BMax.X, d); else if (n.X < -0.999f) BMin.X = MathF.Max(BMin.X, -d);
                else if (n.Y > 0.999f) BMax.Y = MathF.Min(BMax.Y, d); else if (n.Y < -0.999f) BMin.Y = MathF.Max(BMin.Y, -d);
                else if (n.Z > 0.999f) BMax.Z = MathF.Min(BMax.Z, d); else if (n.Z < -0.999f) BMin.Z = MathF.Max(BMin.Z, -d);
            }
        }
        /// <summary>Kopie mit anderen Ebenen (Hülle wird in Prepare neu bestimmt).</summary>
        public Solid MitEbenen((Vector3 n, float d)[] pl) { var s = (Solid)MemberwiseClone(); s.Planes = pl; return s; }
        /// <summary>Abstand zum umschließenden Kasten (untere Schranke für Sdf), ohne Wurzel.</summary>
        public float BoxDist(Vector3 q)
        {
            float dx = MathF.Max(BMin.X - q.X, q.X - BMax.X), dy = MathF.Max(BMin.Y - q.Y, q.Y - BMax.Y), dz = MathF.Max(BMin.Z - q.Z, q.Z - BMax.Z);
            return MathF.Max(dx, MathF.Max(dy, dz));
        }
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

    /// <summary>Gitter der Krater (Wandbruch: einige hundert Steine je Block). Je Zelle die Krater, deren Hülle näher als Rand liegt.
    /// Nur ab vielen Kratern benutzt; die alten Schadensstufen rechnen unverändert (gleiche Netze).</summary>
    internal sealed class KraterGitter
    {
        public readonly Vector3 O; public readonly float H, Rand; public readonly int X, Y, Z;
        // Zellen als eine Liste mit Startindex je Zelle (vorher eine Liste und ein Feld je Zelle: tausende kleine Felder je Block,
        // Leistungsprüfer 18.12.); Reihenfolge je Zelle unverändert (aufsteigend nach Krater).
        private readonly int[] _start, _ids;
        public KraterGitter(List<Solid> k, Vector3 mn, Vector3 mx, float rand, float h = 0.12f)
        {
            Rand = rand; H = h; O = mn - Vector3.One * (rand + h);
            var sz = mx - mn + Vector3.One * 2 * (rand + h);
            if (!(sz.X < 60f && sz.Y < 60f && sz.Z < 60f)) { h = MathF.Max(h, MathF.Max(sz.X, MathF.Max(sz.Y, sz.Z)) / 300f); H = h; }   // unbegrenzte Hülle: grob bleiben
            X = Math.Clamp((int)MathF.Ceiling(sz.X / h), 1, 400); Y = Math.Clamp((int)MathF.Ceiling(sz.Y / h), 1, 400); Z = Math.Clamp((int)MathF.Ceiling(sz.Z / h), 1, 400);
            _start = new int[X * Y * Z + 1];
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    int sum = 0;
                    for (int c = 0; c < _start.Length; c++) { int n = _start[c]; _start[c] = sum; sum += n; }
                    _ids = new int[sum];
                }
                var fuell = pass == 1 ? (int[])_start.Clone() : null;
                for (int i = 0; i < k.Count; i++)
                {
                    var a = k[i].BMin - Vector3.One * rand; var b = k[i].BMax + Vector3.One * rand;
                    int x0 = Math.Clamp((int)MathF.Floor((a.X - O.X) / h), 0, X - 1), x1 = Math.Clamp((int)MathF.Floor((b.X - O.X) / h), 0, X - 1);
                    int y0 = Math.Clamp((int)MathF.Floor((a.Y - O.Y) / h), 0, Y - 1), y1 = Math.Clamp((int)MathF.Floor((b.Y - O.Y) / h), 0, Y - 1);
                    int z0 = Math.Clamp((int)MathF.Floor((a.Z - O.Z) / h), 0, Z - 1), z1 = Math.Clamp((int)MathF.Floor((b.Z - O.Z) / h), 0, Z - 1);
                    if (b.X < O.X || b.Y < O.Y || b.Z < O.Z || a.X > O.X + X * h || a.Y > O.Y + Y * h || a.Z > O.Z + Z * h) continue;
                    for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        int c = (z * Y + y) * X + x;
                        if (pass == 0) _start[c]++; else _ids[fuell[c]++] = i;
                    }
                }
            }
        }
        /// <summary>Kandidaten am Punkt; false = außerhalb des Gitters (kein Krater näher als Rand).</summary>
        public bool An(Vector3 q, out ReadOnlySpan<int> ks)
        {
            int x = (int)MathF.Floor((q.X - O.X) / H), y = (int)MathF.Floor((q.Y - O.Y) / H), z = (int)MathF.Floor((q.Z - O.Z) / H);
            if (x < 0 || y < 0 || z < 0 || x >= X || y >= Y || z >= Z) { ks = default; return false; }
            int c = (z * Y + y) * X + x;
            ks = new ReadOnlySpan<int>(_ids, _start[c], _start[c + 1] - _start[c]);
            return true;
        }
    }

    public sealed class Field
    {
        internal readonly List<Solid> Parts = new();
        /// <summary>Herausgenommene Körper (Krater, Bretter, Steine, Löcher).</summary>
        internal readonly List<Solid> Craters = new();
        /// <summary>Dellen (Blech/Stahl): Mittelpunkt, Radius, Tiefe – Fläche weicht glatt nach innen.</summary>
        internal readonly List<(Vector3 pc, float r, float a)> Dents = new();
        /// <summary>Holzsplitter: Fuß, Richtung (in den Ausbruch), halbe Breite, Länge, halbe Dicke, Flächennormale.</summary>
        internal readonly List<(Vector3 at, Vector3 dir, float w, float len, float t, Vector3 n)> Splinters = new();
        internal uint Seed;
        /// <summary>Baustoff des Bruchs (Replace setzt ihn): Ziegel rastet Abbruchflächen auf Steine und Fugen.</summary>
        public Break Kind = Break.Beton;
        /// <summary>Krater folgen schon den echten Fugen (Wandbruch: Steine aus der Fugenkarte der Textur) – das alte feste Steinraster nicht anwenden.</summary>
        public bool EigeneFugen;
        /// <summary>Tiefe einer Bruchstelle unter der ursprünglichen Wandfläche (Wandbruch). Ohne: Abstand zur Blockhülle – an inneren Blockgrenzen
        /// wäre das 0 und der Shader malte dort einen hellen Bruchrand mitten ins Loch.</summary>
        public Func<Vector3, float> BruchTiefe;
        /// <summary>Wandbruch: liegt der Punkt in einem anderen stehenden Teil derselben Wand? Dann ist eine freiliegende Teilgrenzfläche
        /// innen (Mauerwerk geht dort weiter) und wird als Bruch schattiert statt als Wandfläche (helle Naht an Blockgrenzen).</summary>
        public Func<Vector3, bool> Innen;
        /// <summary>Wandbruch: ist unter dem Punkt ein Nachbarteil, dessen Stoff dort herausgesprengt ist? Dann trägt der Blockboden an dieser
        /// Stelle nicht (sonst schwebten Brettstummel und Steine über dem Loch des unteren Blocks). null = Blockboden trägt immer.</summary>
        public Func<Vector3, bool> UntenOffen;
        /// <summary>Wandbruch-LOD: zweites, gröberes Netz für die Ferne (Bruchflächen mit Abweichung ≤ FernTol ausgedünnt), null = keins.</summary>
        public MeshBuilder Fern;
        public float FernTol = 0.015f;
        public Vector3 Min, Max;
        /// <summary>Dünnstes Teil der Form (m): das Gitter wird so fein, dass mindestens gut zwei Zellen hineinpassen.</summary>
        public float MinFeature = float.MaxValue;
        public float ShapeSdf(Vector3 q)
        {
            float s = float.MaxValue;
            foreach (var p in Parts)
            {
                if (p.BoxDist(q) >= s) continue;
                float v = p.Sdf(q);
                if (v < s) s = v;
            }
            return s;
        }
        /// <summary>Abstand zum Inneren der herausgenommenen Körper (negativ = herausgenommen).</summary>
        internal KraterGitter Gitter;
        public float CraterSdf(Vector3 q)
        {
            float best = float.MaxValue;
            if (Gitter != null)
            {
                if (!Gitter.An(q, out var ks)) return Gitter.Rand;
                best = Gitter.Rand;
                foreach (int i in ks)
                {
                    var c = Craters[i];
                    if (c.BoxDist(q) >= best) continue;
                    float v = c.Sdf(q);
                    if (v < best) best = v;
                }
                return best;
            }
            foreach (var c in Craters)
            {
                float lb = c.BoxDist(q);   // Leistung: weit entfernte Krater ohne vollen Sdf (Ober-QS 7.12., Master v18 10e)
                if (lb >= best) continue;
                float v = c.Sdf(q);
                if (v < best) best = v;
            }
            return best;
        }
        internal float Dent(Vector3 q)
        {
            float d = 0;
            foreach (var (pc, r, a) in Dents) { float t = 1 - (q - pc).LengthSquared() / (r * r); if (t > 0) d += a * t * t; }
            return d;
        }
        /// <summary>Umschließende Kästen aller Körper neu berechnen (vor dem Vernetzen).</summary>
        internal void Prepare() { foreach (var p in Parts) p.Bounds(); foreach (var c in Craters) c.Bounds(); }
        /// <summary>Wandbruch, dünne Platte (Blech-Wandset) mit Beulen: das Blech biegt in Schlagrichtung (beide Seiten gemeinsam), statt
        /// auszudünnen. Vernetzt wird die ebene Platte (Löcher, Halt, Einrasten wie bei Holz), danach verschiebt Biegung jeden Punkt.
        /// Vorher zog die Beule die Platte auch seitlich zusammen → Spalt zum Nachbarblock; starke Beulen im Feld zerrissen das Netz.</summary>
        internal bool Biegt => Dents.Count > 0 && EigeneFugen && Parts.Count == 1 && Parts[0].IsBox && Parts[0].H.X + Parts[0].H.Y + Parts[0].H.Z > 0
                               && MathF.Min(Parts[0].H.X, MathF.Min(Parts[0].H.Y, Parts[0].H.Z)) < 0.05f;
        /// <summary>Dellen stecken im Abstandsfeld (Vollblock); bei biegenden Platten ist das Feld eben.</summary>
        internal bool DellenImFeld => Dents.Count > 0 && !Biegt;
        internal Vector3 Biegung(Vector3 q)
        {
            var b = Parts[0];
            int ax = b.H.X <= b.H.Y && b.H.X <= b.H.Z ? 0 : b.H.Y <= b.H.Z ? 1 : 2;
            float w = 0;
            foreach (var (pc, r, a) in Dents)
            {
                float t = 1 - (q - pc).LengthSquared() / (r * r);
                if (t <= 0) continue;
                var lp = b.InvRot * (pc - b.C);
                w -= MathF.Sign(ax == 0 ? lp.X : ax == 1 ? lp.Y : lp.Z) * a * t * t;   // Beulenmitte liegt vor der getroffenen Fläche: weg von ihr
            }
            return b.InvRot.Transposed() * (ax == 0 ? Vector3.Right : ax == 1 ? Vector3.Up : Vector3.Back) * w;
        }
        public float Sdf(Vector3 q)
        {
            float s;
            if (Biegt) s = ShapeSdf(q);   // dünne Platte: die Beule biegt das fertige Netz (Biegung), das Feld bleibt eben
            else
            {
                s = ShapeSdf(q);
                if (Dents.Count > 0) s += Dent(q);
            }
            return Craters.Count == 0 ? s : MathF.Max(s, -CraterSdf(q));
        }
        /// <summary>Seiten mit tragendem Nachbarn (Bild-QS 0.42: Rest aus Stufe 4 schwebt): Bit 0 −X, 1 +X, 2 −Z, 3 +Z.
        /// Nur an diesen Seiten darf der Rest am Nachbarn hängen; ohne Nachbarn muss er von unten getragen sein.</summary>
        public byte Held = 0b1111;
        internal bool[] Grid, GridSolid; internal Vector3 GridO; internal float GridH; internal int GX, GY, GZ;
        /// <summary>Bleibt der Punkt nach Halt-/Zackenprüfung stehen? (nächster Gitterpunkt nicht abgefallen; vor dem Netz: Sdf)</summary>
        public bool Kept(Vector3 q, bool near = false)
        {
            if (Sdf(q) >= 0) return false;
            if (Grid == null) return true;
            var g = (q - GridO) / GridH;
            int x = Math.Clamp((int)MathF.Round(g.X), 0, GX - 1), y = Math.Clamp((int)MathF.Round(g.Y), 0, GY - 1), z = Math.Clamp((int)MathF.Round(g.Z), 0, GZ - 1);
            if (Grid[(z * GY + y) * GX + x]) return false;
            if (near) return GridSolid[(z * GY + y) * GX + x];   // Splitter: nächster Gitterpunkt ist stehendes Holz
            // und mindestens eine Ecke der Gitterzelle steht noch (sonst liegt der Punkt in einer Haut, die nicht ins Netz kam)
            int x0 = Math.Clamp((int)MathF.Floor(g.X), 0, GX - 2), y0 = Math.Clamp((int)MathF.Floor(g.Y), 0, GY - 2), z0 = Math.Clamp((int)MathF.Floor(g.Z), 0, GZ - 2);
            for (int k = 0; k < 8; k++) if (GridSolid[((z0 + (k >> 2)) * GY + y0 + ((k >> 1) & 1)) * GX + x0 + (k & 1)]) return true;
            return false;
        }
        public bool IsBreak(Vector3 q) => Craters.Count > 0 && -CraterSdf(q) >= ShapeSdf(q) + (DellenImFeld ? Dent(q) : 0) - 1e-4f;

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

    /// <summary>Bruchverhalten je Baustoff (Vorschlag Technical Artist 6.12. 17:24, QS/Bild-QS 17:36).</summary>
    internal static bool NoEdgeKeep;   // nur Test: alter Stand zum Vergleich
    public enum Break : byte { Holz, Ziegel, Beton, Metall, Stahlbeton }
    public static Break BreakOf(BMat m) => m switch { BMat.Holz => Break.Holz, BMat.Ziegel => Break.Ziegel, BMat.Blech or BMat.Stahl => Break.Metall, BMat.Stahlbeton => Break.Stahlbeton, _ => Break.Beton };
    public static Break BreakOf(Mat m) => m switch { Mat.Wood => Break.Holz, Mat.Brick => Break.Ziegel, Mat.Steel or Mat.Roof => Break.Metall, _ => Break.Beton };

    // Raster wie im Blockshader (schaden_stein): Ziegelreihe 0,105 m, Stein 0,25 m, Läuferverband; Bretter 0,25 m
    public const float BrickRow = 2f / 19f, BrickLen = 0.25f, Board = 1f / 6f;

    private static Vector3 Axis(Vector3 n)
    {
        var a = n.Abs();
        return a.X >= a.Y && a.X >= a.Z ? new Vector3(MathF.Sign(n.X), 0, 0) : a.Y >= a.Z ? new Vector3(0, MathF.Sign(n.Y), 0) : new Vector3(0, 0, MathF.Sign(n.Z));
    }

    private static Solid Box(Vector3 mn, Vector3 mx) => new() { IsBox = true, C = (mn + mx) / 2, H = (mx - mn) / 2 };
    private static Solid Poly(List<(Vector3 n, float d)> pl) => new() { Planes = pl.ToArray() };

    /// <summary>Zufällige Ausbrüche je Stufe nach Baustoff: Holz verliert Brettstücke, Ziegel ganze Steine, Beton kantige Krater, Metall bekommt Dellen und Löcher.</summary>
    public static void AddCraters(Field f, Vector3 center, int stage, int seed, Break kind = Break.Beton)
    {
        uint hs = (uint)(seed * 2654435761u) ^ (uint)(int)(center.X * 97f) * 73856093u ^ (uint)(int)(center.Y * 89f) * 19349663u ^ (uint)(int)(center.Z * 83f) * 83492791u;
        if (hs == 0) hs = 1;
        float Rs() { hs ^= hs << 13; hs ^= hs >> 17; hs ^= hs << 5; return (hs & 0xFFFFFF) / 16777215f; }
        f.Seed = hs * 2246822519u;
        int craters = stage switch { 1 => 1, 2 => 2, 3 => 3, _ => 5 };
        var size = f.Max - f.Min;
        float maxDim = MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        float inner = MathF.Max(0.02f, -f.ShapeSdf(center));
        float big = maxDim + 1f;
        for (int k = 0; k < craters; k++)
        {
            var d = new Vector3(Rs() < 0.5f ? -1 : 1, Rs() < 0.5f ? -1 : 1, Rs() < 0.5f ? -1 : 1) * new Vector3(0.2f + Rs(), 0.2f + Rs(), 0.2f + Rs());
            float t = Rs();
            if (t < 0.25f) d.X *= 0.15f; else if (t < 0.5f) d.Z *= 0.15f; else if (t < 0.62f) { d.X *= 0.15f; d.Z *= 0.15f; } else if (t < 0.72f) { d.Y *= 0.15f; d.Z *= 0.15f; }
            d = d.Normalized();
            float tt = 0; var pc = center;
            for (int i = 0; i < 400; i++) { tt += 0.02f; pc = center + d * tt; if (f.ShapeSdf(pc) >= 0) break; }
            // Außenfläche am Treffpunkt
            const float e = 0.01f;
            var g = new Vector3(f.ShapeSdf(pc + new Vector3(e, 0, 0)) - f.ShapeSdf(pc - new Vector3(e, 0, 0)), f.ShapeSdf(pc + new Vector3(0, e, 0)) - f.ShapeSdf(pc - new Vector3(0, e, 0)), f.ShapeSdf(pc + new Vector3(0, 0, e)) - f.ShapeSdf(pc - new Vector3(0, 0, e)));
            var n = Axis(g.LengthSquared() > 1e-12f ? g : d);
            // waagerechte Richtung entlang der Fläche (Faser/Reihe)
            var u = MathF.Abs(n.X) > 0.5f ? Vector3.Back : Vector3.Right;
            switch (kind)
            {
                case Break.Holz:
                {
                    // Brettstück (TA 0.41: SENKRECHTE Bretter, 1/6 m breit, Fugen bei Wandkoordinate mod 1/6): ganze Brettbreite,
                    // ein Stück der Länge herausgebrochen, Enden schräg abgesplittert. Auf Deckflächen läuft die Faser entlang u.
                    bool top = MathF.Abs(n.Y) > 0.5f;
                    var along = top ? (MathF.Abs(u.X) > 0.5f ? Vector3.Back : Vector3.Right) : u;   // quer zur Faser
                    var fiber = top ? u : Vector3.Up;                                                 // Faserrichtung
                    float a0 = pc.Dot(along) - n.Dot(along) * 0.01f;
                    int bi = (int)MathF.Floor(a0 / Board);
                    int boards = stage >= 4 && Rs() < 0.5f ? 2 : 1;
                    float len = MathF.Min(maxDim, (0.35f + 0.65f * Rs()) * (0.6f + 0.15f * stage));
                    float f0 = pc.Dot(fiber) - len * Rs(), f1 = f0 + len;
                    var pl = new List<(Vector3, float)>
                    {
                        (-along, -(bi * Board - 0.002f)), (along, (bi + boards) * Board + 0.002f),
                    };
                    // Tiefe: Stufe 1–2 halbe Dicke, ab 3 durch (Durchblick)
                    float depth = stage >= 3 ? big : MathF.Max(0.06f, inner * (0.6f + 0.5f * Rs()));
                    float face = pc.Dot(n);
                    pl.Add((n, face + 0.05f)); pl.Add((-n, -(face - depth)));
                    // Splitterenden: Ebenen leicht in Tiefe und quer gekippt
                    var e0 = (-fiber + n * (Rs() - 0.5f) * 1.2f + along * (Rs() - 0.5f) * 0.6f).Normalized();
                    var e1 = (fiber + n * (Rs() - 0.5f) * 1.2f + along * (Rs() - 0.5f) * 0.6f).Normalized();
                    pl.Add((e0, e0.Dot(pc + fiber * (f0 - pc.Dot(fiber)))));
                    pl.Add((e1, e1.Dot(pc + fiber * (f1 - pc.Dot(fiber)))));
                    f.Craters.Add(Poly(pl));
                    // Splitter an beiden Brettenden (B41-4): feine Holzspieße ragen vom stehenden Brett in den Ausbruch.
                    // Feiner als das Rechenraster, daher als eigene Geometrie (Replace → Splinters), Lage hier ausgewürfelt.
                    foreach (var (fe, dirF) in new[] { (f0, fiber), (f1, -fiber) })
                    {
                        int nsp = 3 + (int)(Rs() * 4);   // mehr Ansätze: nur die am stehenden Holz bleiben (Field.Kept)
                        for (int q = 0; q < nsp; q++)
                        {
                            float ac = (bi + Rs() * boards) * Board;
                            float dd = 0.02f + MathF.Min(depth, 0.06f) * (0.15f + 0.7f * Rs());
                            var basePt = along * ac + fiber * fe + n * (face - dd) + Vector3.Zero;
                            basePt += (pc - pc.Dot(along) * along - pc.Dot(fiber) * fiber - pc.Dot(n) * n);   // vierte Achse (keine) – Lage bleibt in Weltkoordinaten
                            f.Splinters.Add((basePt, dirF, 0.008f + 0.014f * Rs(), 0.05f + 0.09f * Rs(), 0.006f + 0.01f * Rs(), n));
                        }
                    }
                    break;
                }
                case Break.Ziegel:
                {
                    // ganze Steine im Läuferverband, als Gruppe um den Treffpunkt
                    int count = stage switch { 1 => 2 + (int)(Rs() * 2), 2 => 4 + (int)(Rs() * 3), 3 => 6 + (int)(Rs() * 5), _ => 10 + (int)(Rs() * 7) };
                    float face = pc.Dot(n);
                    var taken = new HashSet<(int, int)>();
                    int row = (int)MathF.Floor((pc.Y - n.Y * 0.01f) / BrickRow);
                    int Stone(float uu, int r) => (int)MathF.Floor(uu / BrickLen + 0.5f * (((r % 2) + 2) % 2));
                    var open = new List<(int r, int s)> { (row, Stone(pc.Dot(u), row)) };
                    var bricks = new List<(int r, int st, float deep)>();
                    while (taken.Count < count && open.Count > 0)
                    {
                        int pick = (int)(Rs() * open.Count) % open.Count;
                        var (r, st) = open[pick]; open.RemoveAt(pick);
                        if (!taken.Add((r, st))) continue;
                        float off = 0.5f * (((r % 2) + 2) % 2);
                        float su0 = (st - off) * BrickLen;
                        bricks.Add((r, st, stage >= 4 && Rs() < 0.4f ? big : 0.12f + 0.02f * Rs()));
                        open.Add((r, st - 1)); open.Add((r, st + 1)); open.Add((r + 1, Stone(su0 + 0.1f, r + 1))); open.Add((r - 1, Stone(su0 + 0.1f, r - 1)));
                    }
                    // Verband (B41-4, Bau/Welt-QS: keine frei auskragenden Ziegel): liegt ein Stein auf zwei durchgebrochenen Steinen,
                    // fällt er mit heraus, Reihe um Reihe nach oben (bei waagerechter Fläche entfällt das)
                    if (MathF.Abs(n.Y) < 0.5f)
                    {
                        var through = new HashSet<(int, int)>(bricks.Where(q => q.deep >= big).Select(q => (q.r, q.st)));
                        for (int pass = 0; pass < 24 && through.Count > 0; pass++)
                        {
                            bool added = false;
                            foreach (var (r, st) in through.ToList())
                            {
                                float off = 0.5f * (((r % 2) + 2) % 2);
                                float su0 = (st - off) * BrickLen;
                                foreach (float probe in new[] { su0 + 0.01f, su0 + BrickLen - 0.01f })
                                {
                                    int up = Stone(probe, r + 1);
                                    if (through.Contains((r + 1, up))) continue;
                                    float offU = 0.5f * ((((r + 1) % 2) + 2) % 2);
                                    float a0 = (up - offU) * BrickLen;
                                    // die zwei Steine darunter
                                    int b0 = Stone(a0 + 0.01f, r), b1 = Stone(a0 + BrickLen - 0.01f, r);
                                    if (!through.Contains((r, b0)) || !through.Contains((r, b1))) continue;
                                    if ((r + 1) * BrickRow > f.Max.Y + 0.01f) continue;
                                    through.Add((r + 1, up)); bricks.RemoveAll(q => q.r == r + 1 && q.st == up); bricks.Add((r + 1, up, big)); added = true;
                                }
                            }
                            if (!added) break;
                        }
                    }
                    if (Debug && MathF.Abs(n.Y) < 0.5f) (DebugBricks ??= new()).Add(bricks.Select(q => (q.r, q.st, q.deep >= big)).ToList());
                    foreach (var (r, st, deep) in bricks)
                    {
                        float off = 0.5f * (((r % 2) + 2) % 2);
                        float su0 = (st - off) * BrickLen, su1 = su0 + BrickLen;
                        // Kasten in Weltachsen: u-Bereich, Reihe, Tiefe ab der Fläche
                        var lo = new Vector3(float.MinValue, r * BrickRow - 0.002f, float.MinValue); var hi = new Vector3(float.MaxValue, (r + 1) * BrickRow + 0.002f, float.MaxValue);
                        if (u.X != 0) { lo.X = su0 - 0.002f; hi.X = su1 + 0.002f; } else { lo.Z = su0 - 0.002f; hi.Z = su1 + 0.002f; }
                        float dIn = face - deep, dOut = face + 0.05f;
                        if (n.X > 0.5f) { lo.X = dIn; hi.X = dOut; } else if (n.X < -0.5f) { lo.X = -dOut; hi.X = -dIn; }
                        else if (n.Z > 0.5f) { lo.Z = dIn; hi.Z = dOut; } else if (n.Z < -0.5f) { lo.Z = -dOut; hi.Z = -dIn; }
                        else if (n.Y > 0.5f) { lo.Y = MathF.Max(lo.Y, dIn); hi.Y = dOut; } else { hi.Y = MathF.Min(hi.Y, -dIn); lo.Y = -dOut; }
                        lo = lo.Max(f.Min - Vector3.One); hi = hi.Min(f.Max + Vector3.One);
                        if (lo.X < hi.X && lo.Y < hi.Y && lo.Z < hi.Z) f.Craters.Add(Box(lo, hi));
                    }
                    break;
                }
                case Break.Metall:
                {
                    // glatte Delle nach innen, ab Stufe 3 Loch mit Rand
                    // Bau-QS 0.41: Beulen deutlich sichtbar (tiefer als eine Gitterzelle), je Stufe mehrere, dazu Knickfalten
                    float r = MathF.Min(maxDim * (0.12f + 0.04f * stage + 0.06f * Rs()), 0.45f);
                    float depthD = MathF.Min(0.07f + 0.035f * stage * (0.6f + 0.6f * Rs()), inner * 0.9f);
                    f.Dents.Add((pc + n * r * 0.1f, r, depthD));
                    for (int j = 0; j < stage; j++)
                    {
                        var off = (u * (Rs() - 0.5f) + Vector3.Up * (MathF.Abs(n.Y) > 0.5f ? 0 : Rs() - 0.5f) + (MathF.Abs(n.Y) > 0.5f ? n.Cross(u) * (Rs() - 0.5f) : Vector3.Zero)) * r * 1.6f;
                        f.Dents.Add((pc + off + n * r * 0.1f, r * (0.35f + 0.3f * Rs()), depthD * (0.4f + 0.4f * Rs())));
                    }
                    if (stage >= 3 && Rs() < 0.6f)
                    {
                        float hr = 0.04f + 0.05f * Rs() * (stage - 2);
                        var pl = new List<(Vector3, float)>();
                        for (int i = 0; i < 9; i++)
                        {
                            float ang = i / 9f * MathF.Tau + Rs() * 0.3f;
                            var v = MathF.Cos(ang) * u + MathF.Sin(ang) * Vector3.Up * (MathF.Abs(n.Y) > 0.5f ? 0 : 1) + (MathF.Abs(n.Y) > 0.5f ? MathF.Sin(ang) * n.Cross(u) : Vector3.Zero);
                            v = v.Normalized();
                            pl.Add((v, v.Dot(pc) + hr * ((i & 1) == 0 ? 0.6f + 0.3f * Rs() : 1.0f + 0.5f * Rs())));   // gerissen: Zacken abwechselnd
                        }
                        pl.Add((n, pc.Dot(n) + 0.05f)); pl.Add((-n, -(pc.Dot(n) - big)));
                        f.Craters.Add(Poly(pl));
                    }
                    break;
                }
                default:
                {
                    // Beton/Putz: kantiger Ausbruch aus 5–6 ebenen Bruchflächen, Grund flach
                    float rMin = stage switch { 1 => 0.14f, 2 => 0.18f, 3 => 0.22f, _ => 0.26f }, rMax = stage switch { 1 => 0.22f, 2 => 0.28f, 3 => 0.34f, _ => 0.4f };
                    float rad = MathF.Max(0.05f, MathF.Min(maxDim * (rMin + (rMax - rMin) * Rs()), MathF.Max(inner * 1.6f, 0.08f)));
                    var pl = new List<(Vector3, float)>();
                    int nf = 5 + (int)(Rs() * 2);
                    for (int i = 0; i < nf; i++)
                    {
                        var m = new Vector3(Rs() * 2 - 1, Rs() * 2 - 1, Rs() * 2 - 1);
                        m -= n * MathF.Max(0, m.Dot(n)) * 0.5f;   // Seitenwände eher quer zur Fläche
                        m = m.Normalized();
                        pl.Add((m, m.Dot(pc) + rad * (0.6f + 0.6f * Rs())));
                    }
                    pl.Add((-n, -(pc.Dot(n) - rad * (0.5f + 0.4f * Rs()))));   // flacher Grund
                    f.Craters.Add(Poly(pl));
                    break;
                }
            }
        }
    }

    /// <summary>Surface Nets über das Feld; schreibt Dreiecke, Normalen, Farbe und UV2 (Bruch) in den Baukasten.</summary>
    // Werkbank je Faden (Leistungsprüfer 18.12.: Belegung je Rakete → GC-Pausen): Listen behalten ihre Größe, Gitterfelder werden bei gleicher
    // Länge (gleiche Blockform, gleiches Raster) wiederverwendet und genullt. Nichts davon verlässt Mesh (außer im Debug-Fall).
    [ThreadStatic] private static List<Vector3> _wbVerts;
    [ThreadStatic] private static List<(int a, int b, int c)> _wbTris, _wbGrob;
    [ThreadStatic] private static Dictionary<long, int> _wbKanten;
    [ThreadStatic] private static float[] _wbS, _wbRaw, _wbS0;
    [ThreadStatic] private static bool[] _wbEr, _wbOp1, _wbOp2, _wbCore, _wbDrop, _wbEdge;
    [ThreadStatic] private static int[] _wbLab;
    [ThreadStatic] private static byte[] _wbSup;
    [ThreadStatic] private static bool[] _wbFallen, _wbRim, _wbBrk, _wbLebt, _wbEben, _wbEbenFern;
    [ThreadStatic] private static Vector3[] _wbTmp, _wbPre, _wbOrig, _wbRt, _wbAlt, _wbNrm, _wbSchub, _wbFn;
    [ThreadStatic] private static float[] _wbFehler;
    [ThreadStatic] private static (int a, int b, int c)[] _wbT;
    [ThreadStatic] private static List<int>[] _wbNb, _wbRnb;
    [ThreadStatic] private static ListenVorrat _wbNbV, _wbRnbV;
    /// <summary>Feld mit mindestens n Plätzen, ganz genullt (Punktfelder: nur Indexzugriffe bis n, Rest bleibt 0/false/null).</summary>
    private static T[] Puffer<T>(ref T[] slot, int n) { if (slot == null || slot.Length < n) slot = new T[Math.Max(Math.Max(n, WerkbankMin), (slot?.Length ?? 0) * 3 / 2)]; else Array.Clear(slot); return slot; }
    /// <summary>Mindestgröße der Werkbankfelder je Faden (Runde 6: weniger Wachstumsschritte je Pool-Faden).</summary>
    private const int WerkbankMin = 1 << 15;
    private static Vector3[] Kopie(ref Vector3[] slot, List<Vector3> v) { var a = Puffer(ref slot, v.Count); v.CopyTo(a); return a; }
    /// <summary>Listen je Punkt aus einem Vorrat: Neu() gibt eine geleerte Liste, Zurueck() gibt alle wieder frei.</summary>
    private sealed class ListenVorrat
    {
        private readonly List<List<int>> _l = new(); private int _n;
        public void Zurueck() => _n = 0;
        public List<int> Neu() { if (_n == _l.Count) _l.Add(new List<int>(8)); var x = _l[_n++]; x.Clear(); return x; }
    }
    /// <summary>Gitterfeld mit mindestens n Plätzen, die ersten n genullt (Runde 5: vorher genau n lang = fast jedes Lochteil ein neues Feld,
    /// weil die Gittergröße je Teil wechselt). Nur bis n lesen; die Länge des Felds ist nicht die Gittergröße.</summary>
    private static T[] Leih<T>(ref T[] slot, int n) { if (slot == null || slot.Length < n) slot = new T[Math.Max(Math.Max(n, WerkbankMin), (slot?.Length ?? 0) * 3 / 2)]; else Array.Clear(slot, 0, n); return slot; }
    private static (int u, int w) Kante(int q, int a, int b, int c) => q == 0 ? (a, b) : q == 1 ? (b, c) : (c, a);
    public static int Mesh(MeshBuilder b, Field f, Color col)
    {
        f.Prepare();
        var size = f.Max - f.Min;
        float maxDim = MathF.Max(size.X, MathF.Max(size.Y, size.Z));
        float h = MathF.Max(1f / 12f, maxDim / 30f);
        if (f.MinFeature < 2.2f * h) h = MathF.Max(f.MinFeature / 2.2f, 0.035f);
        f.Gitter = f.EigeneFugen && f.Craters.Count > 24 ? new KraterGitter(f.Craters, f.Min, f.Max, 3f * h) : null;
        var o = f.Min - new Vector3(h, h, h) * 1.5f;
        int nx = (int)MathF.Ceiling((size.X + 3 * h) / h) + 1, ny = (int)MathF.Ceiling((size.Y + 3 * h) / h) + 1, nz = (int)MathF.Ceiling((size.Z + 3 * h) / h) + 1;
        int ng = nx * ny * nz;   // Gittergröße (Felder aus der Werkbank können länger sein)
        var s = Leih(ref _wbS, ng);
        int I(int x, int y, int z) => (z * ny + y) * nx + x;
        Vector3 P(int x, int y, int z) => o + new Vector3(x, y, z) * h;
        for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) s[I(x, y, z)] = f.Sdf(P(x, y, z));
        var raw = Leih(ref _wbRaw, ng); Array.Copy(s, raw, ng);
        // Dünne Reste (unter etwa zwei Gitterzellen, ~10–15 cm) fallen weg, wo die heile Form dort dick ist (Bild-QS 17:36):
        // Öffnung (Erodieren + Dilatieren um eine Zelle) der beschädigten Form gegen die der heilen Form.
        float[] s0 = null;   // heile Form je Gitterpunkt, einmal gerechnet (Halt/Zacken fragten sie vorher je Nachbar neu ab)
        float S0(int x, int y, int z) => s0 != null ? s0[I(x, y, z)] : f.ShapeSdf(P(x, y, z));
        if (f.Craters.Count > 0 || f.Dents.Count > 0)
        {
            s0 = Leih(ref _wbS0, ng);
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) s0[I(x, y, z)] = f.ShapeSdf(P(x, y, z));
            bool[] Open(float[] a, ref bool[] opSlot)
            {
                var er = Leih(ref _wbEr, ng); var op = Leih(ref opSlot, ng);
                for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                {
                    int i = I(x, y, z);
                    er[i] = a[i] < 0 && a[i - 1] < 0 && a[i + 1] < 0 && a[i - nx] < 0 && a[i + nx] < 0 && a[i - nx * ny] < 0 && a[i + nx * ny] < 0;
                }
                for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                {
                    int i = I(x, y, z);
                    op[i] = a[i] < 0 && (er[i] || er[i - 1] || er[i + 1] || er[i - nx] || er[i + nx] || er[i - nx * ny] || er[i + nx * ny]);
                }
                return op;
            }
            var opNow = Open(s, ref _wbOp1); var opOrig = Open(s0, ref _wbOp2);
            for (int i = 0; i < ng; i++) if (s[i] < 0 && !opNow[i] && opOrig[i]) s[i] = h * 0.5f;
            // Lose Bruchstücke (schwebende Bretter, Stücke auf dünnen Beinen, hängende Zungen) fallen ab (Bild-QS 0.41):
            // Kern = um eine Zelle erodiertes Inneres. Kernstücke werden verbunden; es bleibt das größte Kernstück, das auf dem
            // Boden der heilen Form steht (sonst das größte), samt einer Zelle Rand. Dünne Stege trennen so ihre Last ab.
            var core = Leih(ref _wbCore, ng);
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                int i = I(x, y, z);
                core[i] = s[i] < 0 && s[i - 1] < 0 && s[i + 1] < 0 && s[i - nx] < 0 && s[i + nx] < 0 && s[i - nx * ny] < 0 && s[i + nx * ny] < 0;
            }
            int floorY = ny;
            for (int y = 0; y < ny && floorY == ny; y++) for (int z = 0; z < nz && floorY == ny; z++) for (int x = 0; x < nx; x++) if (s0[I(x, y, z)] < 0) { floorY = y; break; }
            var lab = Leih(ref _wbLab, ng); var sizes = new List<int> { 0 }; var grounded = new List<bool> { false }; var stack = new Stack<int>();
            for (int i0 = 0; i0 < ng; i0++)
            {
                if (!core[i0] || lab[i0] != 0) continue;
                int id = sizes.Count, cnt = 0; bool gr = false; lab[i0] = id; stack.Push(i0);
                while (stack.Count > 0)
                {
                    int i = stack.Pop(); cnt++;
                    int y = i / nx % ny;
                    if (y <= floorY + 2) gr = true;
                    void Visit(int j) { if (core[j] && lab[j] == 0) { lab[j] = id; stack.Push(j); } }
                    Visit(i - 1); Visit(i + 1); Visit(i - nx); Visit(i + nx); Visit(i - nx * ny); Visit(i + nx * ny);
                }
                sizes.Add(cnt); grounded.Add(gr);
            }
            if (sizes.Count > 2)
            {
                int best = 0;
                for (int k = 1; k < sizes.Count; k++) if (grounded[k] && (best == 0 || sizes[k] > sizes[best])) best = k;
                if (best == 0 || sizes[best] * 8 < sizes.Max()) { best = 1; for (int k = 2; k < sizes.Count; k++) if (sizes[k] > sizes[best]) best = k; }
                var drop = Leih(ref _wbDrop, ng); var edge = Leih(ref _wbEdge, ng);
                for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                {
                    int i = I(x, y, z);
                    if (s[i] >= 0) continue;
                    bool keep = lab[i] == best || lab[i - 1] == best || lab[i + 1] == best || lab[i - nx] == best || lab[i + nx] == best || lab[i - nx * ny] == best || lab[i + nx * ny] == best;
                    if (!keep) drop[i] = true;
                }
                // Außenkanten und Ecken der heilen Form liegen zwei Zellen (diagonal) vom Kern: dort einen Schritt weiter halten,
                // sonst fällt die Kantenreihe ab und das Gitter zeigt eine Fase als Sägezahn (Bild-QS 0.42 R2 P1, Holz s4)
                for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
                {
                    int i = I(x, y, z);
                    if (!drop[i] || s0[i] < -h * 1.2f) continue;
                    for (int q = 0; q < 6; q++)
                    {
                        int j = q switch { 0 => i - 1, 1 => i + 1, 2 => i - nx * ny, 3 => i + nx * ny, 4 => i - nx, _ => i + nx };   // ohne Feld je Zelle (Speicher, Leistungsprüfer 18.12.)
                        if (s[j] < 0 && !drop[j] && s0[j] >= -h * 1.2f) { edge[i] = true; break; }
                    }
                }
                for (int i = 0; i < ng; i++) if (drop[i] && (!edge[i] || NoEdgeKeep)) s[i] = h * 0.5f;
            }
        }
        // Halt von unten (TA/Bau-QS 0.41: keine auskragenden oder schräg in die Luft ragenden Brocken bei Stufe 4):
        // von unten nach oben bleibt ein Punkt nur, wenn unter ihm Material ist oder ein Nachbar auf gleicher Höhe getragen wird
        // (höchstens 2 Zellen Auskragung). Punkte, die in der heilen Form ganz außen liegen, tragen die Nachbarblöcke mit.
        // Hornbrocken (Bau/Welt-QS 0.41, B41-4): dünne Säulen und Zacken, die im Bruch frei nach oben stehen, brechen ab.
        // Ein Punkt fällt, wenn auf seiner Höhe höchstens 2 der 8 Nachbarn noch Material sind, die heile Form dort aber mindestens 5 hätte.
        int ThinCount(float[] arr)
        {
            int n = 0;
            for (int y = 2; y < ny - 1; y++) for (int z = 1; z < nz - 1; z++) for (int x = 1; x < nx - 1; x++)
            {
                int i = I(x, y, z);
                if (arr[i] >= 0) continue;
                int now = 0, orig = 0;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int j = i + dx + dz * nx * ny;
                    if (arr[j] < 0) now++;
                    if (S0(x + dx, y, z + dz) < 0) orig++;
                }
                if (now <= 2 && orig >= 5) { n++; if (arr == s) s[i] = h * 0.5f; }
            }
            return n;
        }
        void Support()
        {
            var sup = Leih(ref _wbSup, ng);   // 0 = nicht getragen, 1..3 = Abstand zur Stütze + 1
            int fy = -1;
            for (int y = 0; y < ny && fy < 0; y++) for (int z = 0; z < nz && fy < 0; z++) for (int x = 0; x < nx; x++) if (S0(x, y, z) < 0) { fy = y; break; }
            // je Säule einmal: Boden über einem Loch im unteren Nachbarn trägt nicht (0 = ungeprüft, 1 = trägt, 2 = offen)
            var offen = f.UntenOffen != null && fy >= 0 ? new byte[nx * nz] : null;
            bool Offen(int x, int z)
            {
                if (offen == null) return false;
                ref byte o = ref offen[x + z * nx];
                if (o == 0) o = f.UntenOffen(P(x, fy, z) - new Vector3(0, h * 1.5f, 0)) ? (byte)2 : (byte)1;
                return o == 2;
            }
            for (int y = 1; y < ny - 1; y++)
            {
                for (int z = 1; z < nz - 1; z++) for (int x = 1; x < nx - 1; x++)
                {
                    int i = I(x, y, z);
                    if (s[i] >= 0) continue;
                    // Außenhaut trägt nur an Seiten mit Nachbarblock (Field.Held); frei stehend zählt allein der Boden
                    bool wall = f.Held != 0 && S0(x, y, z) > -h * 1.2f && ((f.Held & 1) != 0 && S0(x - 1, y, z) >= 0 || (f.Held & 2) != 0 && S0(x + 1, y, z) >= 0
                                || (f.Held & 4) != 0 && S0(x, y, z - 1) >= 0 || (f.Held & 8) != 0 && S0(x, y, z + 1) >= 0);
                    if (y <= fy + 1 && !Offen(x, z) || sup[i - nx] > 0 || wall) sup[i] = 1;
                }
                for (int pass = 0; pass < 2; pass++)
                    for (int z = 1; z < nz - 1; z++) for (int x = 1; x < nx - 1; x++)
                    {
                        int i = I(x, y, z);
                        if (s[i] >= 0 || sup[i] > 0) continue;
                        int best = 9;
                        for (int q = 0; q < 4; q++) { int j = q switch { 0 => i - 1, 1 => i + 1, 2 => i - nx * ny, _ => i + nx * ny }; if (sup[j] > 0) best = Math.Min(best, sup[j]); }
                        if (best < 3) sup[i] = (byte)(best + 1);
                    }
                for (int z = 1; z < nz - 1; z++) for (int x = 1; x < nx - 1; x++) { int i = I(x, y, z); if (s[i] < 0 && sup[i] == 0) s[i] = h * 0.5f; }
            }
        }
        // abwechselnd: Zacken weg, dann Halt prüfen (das Wegnehmen kann neue Zacken oder Überhänge freilegen)
        if (f.Craters.Count > 0)
            for (int round = 0; round < 4; round++)
            {
                int removed = 0;
                for (int pass = 0; pass < 3; pass++) { int n = ThinCount(s); removed += n; if (n == 0) break; }
                Support();
                if (removed == 0 && round > 0) break;
            }
        if (Debug) { var chk = (float[])s.Clone(); DebugThin = f.Craters.Count > 0 ? ThinCountReadOnly(chk) : 0; }
        int ThinCountReadOnly(float[] arr)
        {
            int n = 0;
            for (int y = 2; y < ny - 1; y++) for (int z = 1; z < nz - 1; z++) for (int x = 1; x < nx - 1; x++)
            {
                int i = I(x, y, z);
                if (arr[i] >= 0) continue;
                int now = 0, orig = 0;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    if (arr[i + dx + dz * nx * ny] < 0) now++;
                    if (S0(x + dx, y, z + dz) < 0) orig++;
                }
                if (now <= 2 && orig >= 5) n++;
            }
            return n;
        }
        // Werte sehr nahe 0 (Gitterpunkt liegt fast auf einer Formfläche) nach außen schieben: sonst entstehen entartete, umgeklappte Splitterdreiecke
        for (int k = 0; k < ng; k++) if (MathF.Abs(s[k]) < 1e-5f) s[k] = 1e-5f;
        f.Grid = new bool[ng]; f.GridSolid = new bool[ng]; for (int k = 0; k < ng; k++) { f.Grid[k] = raw[k] < 0 && s[k] > 0; f.GridSolid[k] = s[k] < 0; }   // abgefallen (Halt, Zacken, dünne Reste)
        f.GridO = o; f.GridH = h; f.GX = nx; f.GY = ny; f.GZ = nz;
        // Marching Tetrahedra (Kuhn-Zerlegung, an Nachbarwürfeln deckungsgleich): eindeutig, daher immer geschlossen und mannigfaltig.
        var verts = Debug ? new List<Vector3>() : (_wbVerts ??= new List<Vector3>(1 << 15)); verts.Clear();
        var edgeV = Debug ? new Dictionary<long, int>() : (_wbKanten ??= new Dictionary<long, int>(1 << 16)); edgeV.Clear();
        int EV(int ia, int ib)
        {
            if (ia > ib) (ia, ib) = (ib, ia);
            long key = (long)ia * ng + ib;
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
        var triList = Debug ? new List<(int a, int b, int c)>() : (_wbTris ??= new List<(int a, int b, int c)>(1 << 16)); triList.Clear();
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
                for (int q = 0; q < 4; q++) { int c = ci[q switch { 0 => t0, 1 => t1, 2 => t2, _ => t3 }]; if (s[c] < 0) tin[ni++] = c; else tout[no++] = c; }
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
        // Abgefallenes Material (Halt/Zacken/dünne Reste) hinterlässt Flächen mitten im Beton entlang des Rechengitters:
        // Bild-QS 0.42 „Bruchfläche stufig wie Voxel“. Diese Punkte sind Bruch und werden geglättet (Nachbarmittel, Rand fest).
        var fallen = Puffer(ref _wbFallen, verts.Count);
        // nur, wo wirklich Gitterpunkte abgefallen sind: Kantenpunkte der heilen Form liegen vor dem Einrasten bis ~h/2 innen
        // und galten sonst als „abgefallen“ → Rillen entlang aller Blockkanten (Wandbruch 15.12., Beton-Nahbild)
        bool NebenAbfall(Vector3 q)
        {
            var g = (q - f.GridO) / f.GridH;
            int x0 = Math.Clamp((int)MathF.Floor(g.X), 0, f.GX - 2), y0 = Math.Clamp((int)MathF.Floor(g.Y), 0, f.GY - 2), z0 = Math.Clamp((int)MathF.Floor(g.Z), 0, f.GZ - 2);
            for (int k = 0; k < 8; k++) if (f.Grid[((z0 + (k >> 2)) * f.GY + y0 + ((k >> 1) & 1)) * f.GX + x0 + (k & 1)]) return true;
            return false;
        }
        for (int i = 0; i < verts.Count; i++) fallen[i] = f.Craters.Count > 0 && f.Sdf(verts[i]) < -0.01f && (!f.EigeneFugen || NebenAbfall(verts[i]));
        if (fallen.Contains(true))
        {
            var nb = Puffer(ref _wbNb, verts.Count); var nbV = _wbNbV ??= new ListenVorrat(); nbV.Zurueck();
            foreach (var (ta, tb, tc) in triList)
                for (int q3 = 0; q3 < 3; q3++) if (Kante(q3, ta, tb, tc) is var (u, w))
                {
                    if (fallen[u]) (nb[u] ??= nbV.Neu()).Add(w);
                    if (fallen[w]) (nb[w] ??= nbV.Neu()).Add(u);
                }
            var tmp = Kopie(ref _wbTmp, verts); var pre = Kopie(ref _wbPre, verts);
            if (f.Kind == Break.Ziegel && !f.EigeneFugen)
            {
                // Ziegel (Bau/Welt R44 P1 „Lehmklumpen“): Abbruch entlang Lager- und Stoßfugen, Stufen aus ganzen und halben Steinen
                for (int i = 0; i < verts.Count; i++)
                {
                    if (!fallen[i]) continue;
                    var q = verts[i];
                    int row = (int)MathF.Round(q.Y / BrickRow);
                    float y = row * BrickRow;
                    int rr = (int)MathF.Floor(q.Y / BrickRow);
                    float off = 0.5f * (((rr % 2) + 2) % 2) * BrickLen;
                    float Joint(float u) => MathF.Round((u + off) / BrickLen) * BrickLen - off;
                    var x = q;
                    if (MathF.Abs(q.Y - y) < h * 0.6f) x.Y = y;
                    if (MathF.Abs(q.X - Joint(q.X)) < h * 0.6f) x.X = Joint(q.X);
                    if (MathF.Abs(q.Z - Joint(q.Z)) < h * 0.6f) x.Z = Joint(q.Z);
                    if (f.ShapeSdf(x) < -1e-3f) verts[i] = x;
                }
            }
            else for (int it = 0; it < 8; it++)
            {
                for (int i = 0; i < verts.Count; i++)
                {
                    if (!fallen[i] || nb[i] == null) continue;
                    var avg = Vector3.Zero; foreach (int j in nb[i]) avg += verts[j];
                    var x = verts[i].Lerp(avg / nb[i].Count, 0.6f);
                    tmp[i] = f.ShapeSdf(x) < -1e-3f ? x : verts[i];
                }
                for (int i = 0; i < verts.Count; i++) if (fallen[i]) verts[i] = tmp[i];
            }
            if (f.Kind is Break.Beton or Break.Stahlbeton)
            {
                // raue Betonbruchfläche statt glatter Milchglas-Fläche (Bild-QS 0.42 R2): kleine Körnung je Punkt, ±7 mm, ortsfest
                for (int i = 0; i < verts.Count; i++)
                {
                    if (!fallen[i]) continue;
                    var q = verts[i];
                    uint hsh = (uint)((int)MathF.Round(q.X * 1000) * 73856093 ^ (int)MathF.Round(q.Y * 1000) * 19349663 ^ (int)MathF.Round(q.Z * 1000) * 83492791);
                    hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                    var jit = new Vector3((hsh & 255) / 127.5f - 1f, ((hsh >> 8) & 255) / 127.5f - 1f, ((hsh >> 16) & 255) / 127.5f - 1f) * 0.007f;
                    if (f.ShapeSdf(q + jit) < -1e-3f) verts[i] = q + jit;
                }
            }
            for (int pass = 0; pass < 4; pass++)
            {
                bool any = false;
                foreach (var (ta, tb, tc) in triList)
                {
                    var n0 = (pre[tc] - pre[ta]).Cross(pre[tb] - pre[ta]);
                    var n1 = (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]);
                    if (n1.Dot(n0) >= -1e-6f * n0.LengthSquared()) continue;
                    for (int q3 = 0; q3 < 3; q3++) if ((q3 == 0 ? ta : q3 == 1 ? tb : tc) is var k) if (verts[k] != pre[k]) { verts[k] = pre[k]; any = true; }
                }
                if (!any) break;
            }
            DebugFallen = fallen.Count(v => v);
        }
        // Scharfe Kanten (Bau/Welt-QS, Ober-QS P1 „Kissenkanten“, TA-Vorschlag): Marching Tetrahedra rundet 90°-Kanten um etwa eine Zelle ab.
        // Heile Eckpunkte nahe der ursprünglichen Hülle auf deren Ebenen legen (1 Ebene = Fläche, 2 = Kante, 3 = Ecke), wie Sharp-Feature-Snapping bei Dual Contouring.
        if (f.Craters.Count > 0 || f.Dents.Count > 0)
        {
            var planes = new List<(Vector3 n, float d, int part)>();
            for (int pi = 0; pi < f.Parts.Count; pi++)
            {
                var sp = f.Parts[pi];
                if (sp.IsBox)
                {
                    var rot = sp.InvRot.Transposed();
                    for (int ax = 0; ax < 3; ax++)
                    {
                        var la = ax == 0 ? Vector3.Right : ax == 1 ? Vector3.Up : Vector3.Back;
                        float he = ax == 0 ? sp.H.X : ax == 1 ? sp.H.Y : sp.H.Z;
                        foreach (float sg in new[] { 1f, -1f }) { var n = (rot * la * sg).Normalized(); planes.Add((n, n.Dot(sp.C) + he, pi)); }
                    }
                }
                else foreach (var (n, d) in sp.Planes) planes.Add((n, d, pi));
            }
            var cand = new List<(Vector3 n, float d)>(6);
            var orig = Kopie(ref _wbOrig, verts);
            // Bruchflächen ebenso (B41-5 Bild-QS: Treppenrand/Facetten an Lochrändern und Ausbrüchen): Punkte auf die Ebenen
            // der Krater-Körper legen, an deren Kanten auf zwei Ebenen, an der Kante zur heilen Fläche zusätzlich auf die Hülle.
            var cplanes = new List<(Vector3 n, float d, int ci)>();
            var planeStart = new int[f.Craters.Count + 1];
            for (int kc = 0; kc < f.Craters.Count; kc++)
            {
                planeStart[kc] = cplanes.Count;
                var cs = f.Craters[kc];
                if (cs.IsBox)
                {
                    var rot = cs.InvRot.Transposed();
                    for (int ax = 0; ax < 3; ax++)
                    {
                        var la = ax == 0 ? Vector3.Right : ax == 1 ? Vector3.Up : Vector3.Back;
                        float he = ax == 0 ? cs.H.X : ax == 1 ? cs.H.Y : cs.H.Z;
                        foreach (float sg in new[] { 1f, -1f }) { var n = (rot * la * sg).Normalized(); cplanes.Add((n, n.Dot(cs.C) + he, kc)); }
                    }
                }
                else foreach (var (n, d) in cs.Planes) cplanes.Add((n, d, kc));
            }
            planeStart[f.Craters.Count] = cplanes.Count;
            var bc = new List<(Vector3 n, float d, bool crater)>(8);
            // Krater-Abstand je Punkt nur einmal je Krater rechnen (vorher je Ebene: 6× bei Kasten-Kratern)
            var kSdf = new float[f.Craters.Count]; var kStempel = new int[f.Craters.Count]; int stempel = 0;
            void SnapBreak(int i)
            {
                var q = verts[i];
                if (f.DellenImFeld && f.Dent(q) > 1e-4f) return;   // Blech: in Dellen ist die Fläche gekrümmt, dort nicht auf Ebenen legen
                bc.Clear();
                stempel++;
                void Ebene(Vector3 n, float d, int kc)
                {
                    float sd = -(n.Dot(q) - d);   // Abstand nach außen aus Sicht des Kraters (Material liegt außerhalb des Kraters)
                    if (MathF.Abs(sd) >= h * 1.05f) return;
                    if (kStempel[kc] != stempel) { kStempel[kc] = stempel; kSdf[kc] = f.Craters[kc].Sdf(q); }
                    if (kSdf[kc] > -h * 1.05f) bc.Add((n, d, true));
                }
                if (f.Gitter != null)
                {
                    if (f.Gitter.An(q, out var ks)) foreach (int kc in ks) for (int pi2 = planeStart[kc]; pi2 < planeStart[kc + 1]; pi2++) { var (n, d, _) = cplanes[pi2]; Ebene(n, d, kc); }
                }
                else foreach (var (n, d, kc) in cplanes) Ebene(n, d, kc);
                if (bc.Count == 0) return;
                foreach (var (n, d, pi) in planes)
                    if (MathF.Abs(n.Dot(q) - d) < h * 0.6f && f.Parts[pi].Sdf(q) > -h * 0.6f) bc.Add((n, d, false));
                for (int u = bc.Count - 1; u >= 0; u--)
                    for (int w = 0; w < bc.Count; w++)
                        if (w != u && bc[u].n.Dot(bc[w].n) < -0.5f && MathF.Abs(bc[u].n.Dot(q) - bc[u].d) > MathF.Abs(bc[w].n.Dot(q) - bc[w].d)) { bc.RemoveAt(u); break; }
                if (bc.Count > 3)
                {
                    if (bc.Count <= 16)
                    {
                        // wie List.Sort bei ≤ 16 Einträgen (Einfügesortierung, gleiche Reihenfolge), ohne Lambda/Closure je Punkt (Belegung)
                        for (int i0 = 0; i0 < bc.Count - 1; i0++)
                        {
                            var tt = bc[i0 + 1]; float kt = MathF.Abs(tt.n.Dot(q) - tt.d); int j0 = i0;
                            while (j0 >= 0 && kt.CompareTo(MathF.Abs(bc[j0].n.Dot(q) - bc[j0].d)) < 0) { bc[j0 + 1] = bc[j0]; j0--; }
                            bc[j0 + 1] = tt;
                        }
                    }
                    else { var qq = q; bc.Sort((A, B) => MathF.Abs(A.n.Dot(qq) - A.d).CompareTo(MathF.Abs(B.n.Dot(qq) - B.d))); }
                    bc.RemoveRange(3, bc.Count - 3);
                }
                bool GoodB(Vector3 v) => MathF.Abs(f.Sdf(v)) < 2e-3f && (v - q).Length() < h * 1.6f;
                var x = q;
                for (int it = 0; it < 24; it++) foreach (var (n, d, _) in bc) x -= n * (n.Dot(x) - d);
                if (!GoodB(x))
                {
                    // erstes Minimum wie OrderBy(...).First() (stabil), ohne Belegung
                    var best = bc[0]; float bk = MathF.Abs(best.n.Dot(q) - best.d);
                    for (int i0 = 1; i0 < bc.Count; i0++) { float k0 = MathF.Abs(bc[i0].n.Dot(q) - bc[i0].d); if (k0 < bk) { bk = k0; best = bc[i0]; } }
                    x = q - best.n * (best.n.Dot(q) - best.d);
                    if (!GoodB(x)) return;
                }
                verts[i] = x;
                if (bc.Count >= 2) DebugBreakEdges++;
            }
            // Ziegel (Bau/Welt-QS R45): Bruchflächen rasten auf das Fugenraster – am Rand stehen nur ganze oder halbe Steine
            void SnapJoint(int i)
            {
                var q = verts[i];
                int rr = (int)MathF.Floor((q.Y + 1e-4f) / BrickRow);
                float off = 0.5f * (((rr % 2) + 2) % 2) * BrickLen;
                float Joint(float v) => MathF.Round((v + off) / BrickLen) * BrickLen - off;
                float Row(float v) => MathF.Round(v / BrickRow) * BrickRow;
                float tol = MathF.Abs(f.ShapeSdf(q)) < 2e-3f ? h * 1.6f : h * 0.95f;   // auf der Außenfläche (Ausbruchrand) stärker rasten
                var x = q;
                float dy = Row(q.Y) - q.Y, dx = Joint(q.X) - q.X, dz = Joint(q.Z) - q.Z;
                // nur quer zur Bruchfläche rasten lassen, die Tiefe bleibt
                if (MathF.Abs(dy) < tol) x.Y += dy;
                if (MathF.Abs(dx) < tol) x.X += dx;
                if (MathF.Abs(dz) < tol) x.Z += dz;
                if (x == q) return;
                if (MathF.Abs(f.ShapeSdf(q)) < 2e-3f)
                {
                    // Randpunkt bleibt auf der Außenfläche: die Achse quer zur Fläche nicht verschieben
                    if (MathF.Abs(x.X - q.X) > 1e-6f && MathF.Abs(f.ShapeSdf(new Vector3(x.X, q.Y, q.Z))) > 2e-3f) x.X = q.X;
                    if (MathF.Abs(x.Y - q.Y) > 1e-6f && MathF.Abs(f.ShapeSdf(new Vector3(q.X, x.Y, q.Z))) > 2e-3f) x.Y = q.Y;
                    if (MathF.Abs(x.Z - q.Z) > 1e-6f && MathF.Abs(f.ShapeSdf(new Vector3(q.X, q.Y, x.Z))) > 2e-3f) x.Z = q.Z;
                }
                if (x != q && f.ShapeSdf(x) < 1e-3f) verts[i] = x;
            }
            for (int i = 0; i < verts.Count; i++)
            {
                var q = verts[i];
                if (f.IsBreak(q)) { SnapBreak(i); if (f.Kind == Break.Ziegel && !f.EigeneFugen) SnapJoint(i); continue; }
                cand.Clear();
                foreach (var (n, d, pi) in planes)
                    if (MathF.Abs(n.Dot(q) - d) < h * 1.05f && f.Parts[pi].Sdf(q) > -h * 1.05f) cand.Add((n, d));
                if (cand.Count == 0) continue;
                // gegenüberliegende Ebenen näher als eine Zelle (Geländer, Sprossen): nur die nähere nehmen, sonst zieht das Teil zusammen
                for (int u = cand.Count - 1; u >= 0; u--)
                    for (int w = 0; w < cand.Count; w++)
                        if (w != u && cand[u].n.Dot(cand[w].n) < -0.5f && MathF.Abs(cand[u].n.Dot(q) - cand[u].d) > MathF.Abs(cand[w].n.Dot(q) - cand[w].d)) { cand.RemoveAt(u); break; }
                var x = q;
                for (int it = 0; it < 24; it++) foreach (var (n, d) in cand) x -= n * (n.Dot(x) - d);
                bool Good(Vector3 v) => MathF.Abs(f.ShapeSdf(v)) < 2e-3f && (v - q).Length() < h * 1.6f && f.CraterSdf(v) > 1e-4f && (!f.DellenImFeld || f.Sdf(v) > -1e-3f && f.Sdf(v) < 1e-3f);
                if (!Good(x))
                {
                    // nur die nächste Ebene (Fläche statt Kante)
                    var (bn, bd) = cand[0]; float best = float.MaxValue;
                    foreach (var (n, d) in cand) { float dd = MathF.Abs(n.Dot(q) - d); if (dd < best) { best = dd; bn = n; bd = d; } }
                    x = q - bn * (bn.Dot(q) - bd);
                    if (!Good(x)) continue;
                }
                verts[i] = x;
            }
            // Rand der Abbruchfläche auf der heilen Außenfläche (Bild-QS 0.42 R2 P1 „Rastertreppe aus 8 gleichen Stufen“):
            // die Umrisslinie innerhalb der Fläche glätten (nur Nachbarn am selben Rand), danach wieder auf die Ebene legen
            {
                var rim = Puffer(ref _wbRim, verts.Count);
                var rnb = Puffer(ref _wbRnb, verts.Count); var rnbV = _wbRnbV ??= new ListenVorrat(); rnbV.Zurueck();
                foreach (var (ta, tb, tc) in triList)
                    for (int q3 = 0; q3 < 3; q3++) if (Kante(q3, ta, tb, tc) is var (u, w))
                    {
                        if (fallen[u] && !fallen[w]) rim[w] = true;
                        if (fallen[w] && !fallen[u]) rim[u] = true;
                    }
                for (int i = 0; i < verts.Count; i++) if (rim[i] && (f.IsBreak(verts[i]) || MathF.Abs(f.ShapeSdf(verts[i])) > 2e-3f)) rim[i] = false;
                foreach (var (ta, tb, tc) in triList)
                    for (int q3 = 0; q3 < 3; q3++) if (Kante(q3, ta, tb, tc) is var (u, w))
                        if (rim[u] && rim[w]) { (rnb[u] ??= rnbV.Neu()).Add(w); (rnb[w] ??= rnbV.Neu()).Add(u); }
                var rt = Kopie(ref _wbRt, verts);
                for (int it = 0; it < 6; it++)
                {
                    for (int i = 0; i < verts.Count; i++)
                    {
                        if (!rim[i] || rnb[i] == null || rnb[i].Count < 2) continue;
                        var avg = Vector3.Zero; foreach (int j in rnb[i]) avg += verts[j];
                        var x = verts[i].Lerp(avg / rnb[i].Count, 0.5f);
                        // zurück auf die nächste Hüllebene
                        float best = float.MaxValue; var bn = Vector3.Zero; float bd = 0;
                        foreach (var (n, d, _) in planes) { float dd = MathF.Abs(n.Dot(x) - d); if (dd < best) { best = dd; bn = n; bd = d; } }
                        x -= bn * (bn.Dot(x) - bd);
                        rt[i] = MathF.Abs(f.ShapeSdf(x)) < 2e-3f && (x - verts[i]).Length() < h ? x : verts[i];
                    }
                    for (int i = 0; i < verts.Count; i++) if (rim[i]) verts[i] = rt[i];
                }
            }
            // Dreiecke, die durch das Einrasten umklappen oder entarten, behalten ihre ursprünglichen Punkte
            for (int pass = 0; pass < 4; pass++)
            {
                bool any = false;
                foreach (var (ta, tb, tc) in triList)
                {
                    var n0 = (orig[tc] - orig[ta]).Cross(orig[tb] - orig[ta]);
                    var n1 = (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]);
                    if (n1.Dot(n0) >= -1e-6f * n0.LengthSquared()) continue;   // entartet (Fase fällt auf die Kante) ist erlaubt, umgeklappt nicht
                    for (int q3 = 0; q3 < 3; q3++) if ((q3 == 0 ? ta : q3 == 1 ? tb : tc) is var k) if (verts[k] != orig[k]) { verts[k] = orig[k]; any = true; }
                }
                if (!any) break;
            }
            // Sicherung: Gesamtvolumen muss positiv bleiben (dünne Teile wie Geländer), sonst ohne Einrasten
            double v0 = 0, v1 = 0;
            foreach (var (ta, tb, tc) in triList) { v0 += orig[ta].Dot(orig[tc].Cross(orig[tb])); v1 += verts[ta].Dot(verts[tc].Cross(verts[tb])); }
            if (v1 <= 0.5 * v0) for (int i = 0; i < verts.Count; i++) verts[i] = orig[i];
        }
        // Normalen aus dem Feld, Bruchmarke je Punkt
        var nrm = Puffer(ref _wbNrm, verts.Count); var brk = Puffer(ref _wbBrk, verts.Count);
        float e = h * 0.5f;
        // Wandbruch ohne Dellen: Bruchpunkte werden kantig schattiert (Flächennormale), ihr Feldgradient (6 Sdf-Abfragen) wird nicht gebraucht
        bool kantig = f.EigeneFugen && !f.DellenImFeld && triList.Count > 64;
        for (int i = 0; i < verts.Count; i++)
        {
            var q = verts[i];
            // IsBreak ausgeschrieben, damit Krater- und Formabstand nur einmal gerechnet werden (gleiche Formel)
            float kq = f.Craters.Count > 0 ? f.CraterSdf(q) : float.MaxValue, sq = f.ShapeSdf(q);
            brk[i] = f.Craters.Count > 0 && -kq >= sq + (f.DellenImFeld ? f.Dent(q) : 0) - 1e-4f || fallen[i];
            if (kantig && brk[i]) { nrm[i] = Vector3.Up; continue; }
            // Weit genug vom Krater (Abstand ist 1-lipschitz) gilt an allen 6 Proben Sdf = ShapeSdf exakt: Krater dort nicht abfragen
            bool nurForm = !f.DellenImFeld && MathF.Abs(sq) <= 0.002f && kq > 2f * e + 0.003f;
            float F(Vector3 x) => nurForm ? f.ShapeSdf(x) : f.Sdf(x);   // kein Delegat je Punkt (Belegung)
            var g = new Vector3(F(q + new Vector3(e, 0, 0)) - F(q - new Vector3(e, 0, 0)), F(q + new Vector3(0, e, 0)) - F(q - new Vector3(0, e, 0)), F(q + new Vector3(0, 0, e)) - F(q - new Vector3(0, 0, e)));
            nrm[i] = g.LengthSquared() > 1e-12f ? g.Normalized() : Vector3.Up;
            var na = nrm[i].Abs();
            if (!brk[i] && f.Innen != null && f.Craters.Count > 0 && MathF.Max(na.X, MathF.Max(na.Y, na.Z)) > 0.95f)   // nur Flächenpunkte der Teilgrenze, keine Kantenpunkte (deren schräge Normale zeigte von der Außenfläche in den Nachbarn → dunkles Kreuz)
            {
                var qa = q + nrm[i] * 0.02f;   // knapp hinter der Teilgrenze: Nachbar-Mauerwerk, dort ausgebrochen?
                if (f.Innen(qa) && f.CraterSdf(qa) < h) brk[i] = true;   // erst der billige Hüllentest
            }
        }
        // dünne Blechplatte: jetzt biegen (Punkte verschieben), Normalen der verschobenen Punkte aus den Dreiecken
        if (f.Biegt)
        {
            var schub = Puffer(ref _wbSchub, verts.Count); bool any = false;
            for (int i = 0; i < verts.Count; i++) { schub[i] = f.Biegung(verts[i]); if (schub[i] != Vector3.Zero) any = true; }
            if (any)
            {
                var alt = Kopie(ref _wbAlt, verts);
                var fn = Puffer(ref _wbFn, verts.Count);
                for (int i = 0; i < verts.Count; i++) verts[i] += schub[i];
                foreach (var (ta, tb, tc) in triList)
                {
                    var n = (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]);
                    var n0 = (alt[tc] - alt[ta]).Cross(alt[tb] - alt[ta]);
                    if (n.Dot(n0) < 0) n = -n;   // Umlaufsinn wie vorher
                    fn[ta] += n; fn[tb] += n; fn[tc] += n;
                }
                for (int i = 0; i < verts.Count; i++)
                    if (schub[i] != Vector3.Zero && !(kantig && brk[i]) && fn[i].LengthSquared() > 1e-14f)
                    {
                        var n = fn[i].Normalized();
                        nrm[i] = n.Dot(nrm[i]) < 0 ? -n : n;
                    }
            }
        }
        // Wandbruch: ebene heile Flächen ausdünnen (sonst ~10 000 Dreiecke je Lochblock auf glatten Außenflächen, Hordennacht-Budget)
        bool[] eben = null;
        if (f.EigeneFugen && triList.Count > 64) eben = EbenAusduennen(verts, triList, brk);
        var fresh = new Color(MathF.Min(1, col.R * 1.08f), MathF.Min(1, col.G * 1.06f), MathF.Min(1, col.B * 1.02f), col.A);
        if (f.Fern != null)
        {
            // Fern-Netz: alle Flächen kantig, Bruchflächen mit begrenzter Abweichung zusammengefasst; Grenze heil/Bruch bleibt exakt
            var grob = _wbGrob ??= new List<(int a, int b, int c)>(); grob.Clear(); grob.AddRange(triList);
            Ausduennen(verts, grob, brk, f.FernTol);
            var fb = f.Fern;
            fb.U2Holen();
            while (fb.U2.Count < fb.V.Count) fb.U2.Add(Vector2.Zero);
            foreach (var (ta, tb, tc) in grob)
            {
                var fn = (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]);
                fn = fn.LengthSquared() > 1e-14f ? fn.Normalized() : nrm[ta];
                for (int q3 = 0; q3 < 3; q3++) if ((q3 == 0 ? ta : q3 == 1 ? tb : tc) is var k)
                {
                    fb.V.Add(verts[k]); fb.N.Add(fn); fb.C.Add(brk[k] ? fresh : col);
                    fb.U2.Add(new Vector2(brk[k] ? 1f : 0f, brk[k] ? Math.Clamp((f.BruchTiefe != null ? f.BruchTiefe(verts[k]) : -f.ShapeSdf(verts[k])) / 0.25f, 0f, 1f) : 0f));
                }
            }
        }
        foreach (var (ta, tb, tc) in triList)
        {
            // Bruchflächen kantig (Flächennormale), heile Flächen und Dellen weich (Feldgradient); ausgedünnte ebene Flächen kantig
            // (große Dreiecke würden die gerundete Kantennormale über die ganze Fläche ziehen; heile Nachbarblöcke sind ebenfalls kantig).
            // Wandbruch ohne Dellen: heile Flächen immer kantig – Feldgradient-Normalen am Kraterrand und an Blockgrenzen kippten und
            // machten im Schatten weiche dunkle Flecken und ein Kreuz an der Blockecke (Beton 16.12.).
            bool flat = brk[ta] && brk[tb] && brk[tc] || eben != null && (!f.DellenImFeld || (eben[ta] || eben[tb] || eben[tc]) && (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]).Length() > 2f * h * h);
            var fn = flat ? (verts[tc] - verts[ta]).Cross(verts[tb] - verts[ta]) : Vector3.Zero;
            if (flat) fn = fn.LengthSquared() > 1e-14f ? fn.Normalized() : nrm[ta];
            for (int q3 = 0; q3 < 3; q3++) if ((q3 == 0 ? ta : q3 == 1 ? tb : tc) is var k)
            {
                b.V.Add(verts[k]); b.N.Add(flat ? fn : nrm[k]); b.C.Add(brk[k] ? fresh : col);
                // UV2: x = 1 Bruchfläche, y = Tiefe im Krater (0 Rand … 1 Grund, 25 cm)
                b.U2.Add(new Vector2(brk[k] ? 1f : 0f, brk[k] ? Math.Clamp((f.BruchTiefe != null ? f.BruchTiefe(verts[k]) : -f.ShapeSdf(verts[k])) / 0.25f, 0f, 1f) : 0f));
            }
        }
        int tris = triList.Count;
        if (Debug) { DebugVerts = verts; DebugTris = triList; }
        return tris;
    }

    /// <summary>Halbkanten-Kollaps heiler Punkte: ein Punkt wird auf einen Nachbarn gezogen, wenn jedes verbleibende Dreieck in seiner
    /// Ebene bleibt, nicht umklappt und nicht entartet. Die Form bleibt exakt (Ebenen bleiben eben, Kanten gerade, Bruchpunkte stehen). Gibt je Punkt zurück, ob er Ziel eines Kollapses war (seine großen Dreiecke werden kantig schattiert).</summary>
    internal static bool[] EbenAusduennen(List<Vector3> verts, List<(int a, int b, int c)> tris, bool[] brk) => Ausduennen(verts, tris, brk, 0f);

    /// <summary>Wie <see cref="EbenAusduennen"/>; mit tol &gt; 0 (Fern-Netz) auch Bruchpunkte, deren Ring ganz Bruch ist, und Abweichung
    /// bis tol (aufsummiert je Punkt), Dreiecke kippen höchstens ~25°. Die Grenze heil/Bruch bleibt stehen.</summary>
    [ThreadStatic] private static int[] _wbAnKopf, _wbAnEnde, _wbKnD, _wbKnN;
    [ThreadStatic] private static List<int> _wbInc, _wbRingK, _wbRingN;
    internal static bool[] Ausduennen(List<Vector3> verts, List<(int a, int b, int c)> tris, bool[] brk, float tol)
    {
        bool grob = tol > 0f;
        float[] fehler = grob ? Puffer(ref _wbFehler, verts.Count) : null;
        float eps = grob ? tol : 1e-5f, minDot = grob ? 0.9f : 0.999f;
        int nv = verts.Count, nt = tris.Count;
        var t = Puffer(ref _wbT, nt); tris.CopyTo(t);
        var lebt = Puffer(ref _wbLebt, nt); Array.Fill(lebt, true, 0, nt);
        // Dreiecke je Punkt als verkettete Listen in flachen Feldern der Werkbank (Runde 6, PC a11415ab: die Listen je Punkt wuchsen
        // weiter, ~40 MB je Messlauf); Reihenfolge wie vorher (anhängen hinten, tote Einträge beim Lesen aushängen).
        var kopf = Puffer(ref _wbAnKopf, nv); var ende = Puffer(ref _wbAnEnde, nv);
        Array.Fill(kopf, -1, 0, nv);
        var knD = _wbKnD ??= new int[1 << 18]; var knN = _wbKnN ??= new int[1 << 18]; int nk = 0;
        void Anh(int v, int i)
        {
            if (nk == knD.Length) { Array.Resize(ref _wbKnD, knD.Length * 2); Array.Resize(ref _wbKnN, knN.Length * 2); knD = _wbKnD; knN = _wbKnN; }
            knD[nk] = i; knN[nk] = -1;
            if (kopf[v] < 0) kopf[v] = nk; else knN[ende[v]] = nk;
            ende[v] = nk++;
        }
        for (int i = 0; i < nt; i++) { var (a, b, c) = t[i]; Anh(a, i); Anh(b, i); Anh(c, i); }
        var inc = _wbInc ??= new List<int>(64);
        Vector3 Nrm(in (int a, int b, int c) x) => (verts[x.c] - verts[x.a]).Cross(verts[x.b] - verts[x.a]);
        var eben = grob ? Puffer(ref _wbEbenFern, nv) : Puffer(ref _wbEben, nv);   // Rückgabe gilt bis zum nächsten Aufruf auf diesem Faden
        // Ring als Listen in Einfügereihenfolge (wie vorher die Dictionary-Aufzählung, aber ohne Hashing)
        var ringK = _wbRingK ??= new List<int>(32); var ringN = _wbRingN ??= new List<int>(32);
        void Ring(int u) { int k = ringK.IndexOf(u); if (k < 0) { ringK.Add(u); ringN.Add(1); } else ringN[k]++; }
        for (int pass = 0; pass < 12; pass++)
        {
            int weg = 0;
            for (int v = 0; v < nv; v++)
            {
                if ((brk[v] && !grob) || kopf[v] < 0) continue;
                inc.Clear();
                for (int k = kopf[v], vor = -1; k >= 0; k = knN[k])
                {
                    if (!lebt[knD[k]]) { if (vor < 0) kopf[v] = knN[k]; else knN[vor] = knN[k]; if (ende[v] == k) ende[v] = vor; continue; }
                    inc.Add(knD[k]); vor = k;
                }
                if (inc.Count < 3) continue;
                ringK.Clear(); ringN.Clear();
                foreach (int i in inc)
                {
                    var (a, b, c) = t[i];
                    if (a != v) Ring(a);
                    if (b != v) Ring(b);
                    if (c != v) Ring(c);
                }
                bool ok = true;
                for (int k = 0; k < ringK.Count; k++) if (ringN[k] != 2 || brk[ringK[k]] != brk[v]) { ok = false; break; }   // nur geschlossene Ringe (Netz ist dicht); neben Bruchpunkten nicht (sonst ziehen große Dreiecke die Bruchschattierung über die heile Wand)
                if (!ok) continue;
                // Ziel: jedes verbleibende Dreieck bleibt in seiner eigenen Ebene (Punkt u liegt darin), klappt nicht um, entartet nicht.
                // So bleiben Flächen exakt eben und Kanten (zwei Ebenen) nur entlang ihrer Linie kollabierbar.
                int ziel = -1; float zielFehler = 0f;
                foreach (int u in ringK)
                {
                    bool gut = true; float dmax = 0f;
                    foreach (int i in inc)
                    {
                        var (a, b, c) = t[i];
                        if (a == u || b == u || c == u) continue;   // fällt weg
                        var alt = Nrm(t[i]);
                        var neuT = (a == v ? u : a, b == v ? u : b, c == v ? u : c);
                        if (alt.LengthSquared() < 1e-12f)
                        {
                            // Splitter (Fläche ~0, vom Einrasten): darf mitwandern, solange er nicht zu einer echten Fläche aufgeht
                            if (Nrm(neuT).LengthSquared() > 1e-8f) { gut = false; break; }
                            continue;
                        }
                        alt = alt.Normalized();
                        float dist = MathF.Abs(alt.Dot(verts[u] - verts[v]));
                        if (grob) { dist += fehler[v]; dmax = MathF.Max(dmax, dist); }
                        if (dist > eps) { gut = false; break; }
                        var neu = Nrm(neuT);
                        if (neu.LengthSquared() < 1e-12f || neu.Normalized().Dot(alt) < minDot) { gut = false; break; }
                    }
                    if (gut) { ziel = u; zielFehler = dmax; break; }
                }
                if (ziel < 0) continue;
                eben[ziel] = true;
                if (grob) fehler[ziel] = MathF.Max(fehler[ziel], zielFehler);
                foreach (int i in inc)
                {
                    var (a, b, c) = t[i];
                    if (a == ziel || b == ziel || c == ziel) { lebt[i] = false; continue; }
                    t[i] = (a == v ? ziel : a, b == v ? ziel : b, c == v ? ziel : c);
                    Anh(ziel, i);
                }
                kopf[v] = -1;
                weg++;
            }
            if (weg == 0) break;
        }
        tris.Clear();
        for (int i = 0; i < nt; i++) if (lebt[i]) tris.Add(t[i]);
        return eben;
    }

    /// <summary>Kraterebenen, die fast in einer Außenfläche liegen (Bretter enden 2 mm hinter der Blockkante), um 3 cm nach außen schieben:
    /// sonst bleibt eine Haut von 1–2 mm, die das Rechengitter als regelmäßige Sägezahnreihe zeigt (Bild-QS 0.42 R2 P1, Holz s4).</summary>
    private static void PushCoplanar(Field f)
    {
        var hull = new List<(Vector3 n, float d)>();
        foreach (var sp in f.Parts)
        {
            if (sp.IsBox)
            {
                var rot = sp.InvRot.Transposed();
                for (int ax = 0; ax < 3; ax++)
                {
                    var la = ax == 0 ? Vector3.Right : ax == 1 ? Vector3.Up : Vector3.Back;
                    float he = ax == 0 ? sp.H.X : ax == 1 ? sp.H.Y : sp.H.Z;
                    foreach (float sg in new[] { 1f, -1f }) { var n = (rot * la * sg).Normalized(); hull.Add((n, n.Dot(sp.C) + he)); }
                }
            }
            else foreach (var pl in sp.Planes) hull.Add(pl);
        }
        // Krater nicht verändern, sondern je Feld kopieren: Wandbruch-Krater gehören dem Loch und werden von allen Nachbarblöcken
        // geteilt; vorher verschob der erste Block die Ebene für alle folgenden (Netz hing von der Baureihenfolge ab, Neubau ≠ Erstbau).
        for (int ci = 0; ci < f.Craters.Count; ci++)
        {
            var c = f.Craters[ci];
            if (c.IsBox || c.Planes == null) continue;
            (Vector3 n, float d)[] neu = null;
            for (int k = 0; k < c.Planes.Length; k++)
                foreach (var (hn, hd) in hull)
                    if (c.Planes[k].n.Dot(hn) > 0.999f && MathF.Abs(c.Planes[k].d - hd) < 0.012f) { neu ??= ((Vector3 n, float d)[])c.Planes.Clone(); neu[k] = (c.Planes[k].n, hd + 0.03f); break; }
            if (neu != null) f.Craters[ci] = c.MitEbenen(neu);
        }
    }

    /// <summary>Beschädigtes Teil komplett erzeugen (Netz statt Würfel). start = Index, ab dem das Teil im Baukasten steht.</summary>
    public static void Replace(MeshBuilder b, int start, Field f, Vector3 center, int stage, int seed, Color col, Break kind = Break.Beton)
    {
        b.V.RemoveRange(start, b.V.Count - start); b.N.RemoveRange(start, b.N.Count - start); b.C.RemoveRange(start, b.C.Count - start);
        b.U2Holen();
        if (b.U2.Count > start) b.U2.RemoveRange(start, b.U2.Count - start);
        while (b.U2.Count < start) b.U2.Add(Vector2.Zero);
        f.Kind = kind;
        AddCraters(f, center, stage, seed, kind);
        PushCoplanar(f);
        // Ohne Nachbarn kann bei Stufe 4 alles abfallen (Block unsichtbar, Kollision bliebe): dann mit milderem Ausbruch neu
        while (Mesh(b, f, col) == 0 && f.Held != 0b1111 && stage > 1)
        {
            stage--;
            f.Craters.Clear(); f.Dents.Clear(); f.Splinters.Clear(); f.Grid = null; f.GridSolid = null;
            AddCraters(f, center, stage, seed, kind);
            PushCoplanar(f);
        }
        int meshEnd = b.V.Count;
        if (kind == Break.Stahlbeton && stage >= 2) Rebar(b, f);
        if (f.Splinters.Count > 0) Splinters(b, f, col, start, meshEnd);
    }

    /// <summary>Teil mit fertig gesetzten Kratern vernetzen (Wandbruch: Krater kommen aus WandBruch, nicht aus AddCraters).
    /// Gibt das Ende des geschlossenen Bruchnetzes zurück (danach folgen Bewehrung und Splitter, die nicht in die Kollision gehören).</summary>
    public static int Carve(MeshBuilder b, int start, Field f, Color col, Break kind)
    {
        b.V.RemoveRange(start, b.V.Count - start); b.N.RemoveRange(start, b.N.Count - start); b.C.RemoveRange(start, b.C.Count - start);
        b.U2Holen();
        if (b.U2.Count > start) b.U2.RemoveRange(start, b.U2.Count - start);
        while (b.U2.Count < start) b.U2.Add(Vector2.Zero);
        f.Kind = kind;
        PushCoplanar(f);
        Mesh(b, f, col);
        int meshEnd = b.V.Count;
        if (kind == Break.Stahlbeton) Rebar(b, f, 400);
        if (f.Splinters.Count > 0) Splinters(b, f, col, start, meshEnd);
        return meshEnd;
    }

    public static float TriDist(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        // Abstand Punkt–Dreieck (Ericson, Real-Time Collision Detection 5.1.5)
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = ab.Dot(ap), d2 = ac.Dot(ap); if (d1 <= 0 && d2 <= 0) return ap.Length();
        Vector3 bp = p - b; float d3 = ab.Dot(bp), d4 = ac.Dot(bp); if (d3 >= 0 && d4 <= d3) return bp.Length();
        float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return (p - (a + ab * (d1 / (d1 - d3)))).Length();
        Vector3 cp = p - c; float d5 = ab.Dot(cp), d6 = ac.Dot(cp); if (d6 >= 0 && d5 <= d6) return cp.Length();
        float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return (p - (a + ac * (d2 / (d2 - d6)))).Length();
        float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return (p - (b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))))).Length();
        float den = 1f / (va + vb + vc); return (p - (a + ab * (vb * den) + ac * (vc * den))).Length();
    }

    [ThreadStatic] public static int DebugSplinters;

    /// <summary>Holzsplitter als spitze Keile vom Brettende in den Ausbruch; nur wo der Fuß im stehenden Holz und die Spitze im Ausbruch liegt.</summary>
    private static void Splinters(MeshBuilder b, Field f, Color col, int m0, int m1)
    {
        int n = 0;
        foreach (var (at, dir, w, len, t, fn) in f.Splinters)
        {
            var side = dir.Cross(fn).Normalized();
            var foot = at - dir * 0.02f;   // 2 cm im Holz verankert
            var tip = at + dir * len + side * (w * 0.6f) - fn * t;   // leicht verdreht und nach innen gebogen
            if (!f.Kept(foot) || !(f.CraterSdf(at + dir * len * 0.5f) < 0) || f.ShapeSdf(tip) > 0) continue;
            var c = new[] { foot + side * w + fn * t, foot - side * w + fn * t, foot - side * w - fn * t, foot + side * w - fn * t };
            if (c.Any(q => f.ShapeSdf(q) > 0)) continue;   // Fuß ragte aus der Außenfläche
            // Fuß muss am erzeugten Holznetz sitzen (Bild-QS 0.42: Splitter lagen ohne Holz am Boden)
            bool near = false;
            for (int k = m0; k + 2 < m1 && !near; k += 3)
                if ((b.V[k] - foot).LengthSquared() < 0.09f && TriDist(foot, b.V[k], b.V[k + 1], b.V[k + 2]) < 0.04f) near = true;
            if (!near) continue;
            for (int k = 0; k < 4; k++)
            {
                var p0 = c[k]; var p1 = c[(k + 1) % 4];
                var nn = (p1 - p0).Cross(tip - p0).Normalized();
                if (nn.Dot((p0 + p1) * 0.5f - foot) < 0) { (p0, p1) = (p1, p0); nn = -nn; }
                foreach (var v in new[] { p0, tip, p1 }) { b.V.Add(v); b.N.Add(nn); b.C.Add(col); b.U2.Add(new Vector2(1f, 0.2f)); }
            }
            n++;
        }
        DebugSplinters = n;
    }

    public const float RebarCover = 0.05f, RebarStep = 0.2f, RebarHalf = 0.007f;   // Ø 14 mm, 5 cm Überdeckung, 20 cm Abstand
    [ThreadStatic] public static int DebugRebar, DebugFallen;

    /// <summary>Bewehrung (B41-4, Bau/Welt-QS: „Bewehrung ohne Tiefe“): Stäbe im Raster 20 cm, 5 cm hinter jeder Außenfläche.
    /// Sichtbar wird nur, was im Ausbruch frei liegt (Beton weg, Form noch da), je Stück 3 cm in den Beton hinein.
    /// UV2 = (0, −1) markiert Stahl für den Blockshader (Technical Artist), Farbe Rost.</summary>
    private static void Rebar(MeshBuilder b, Field f, int maxSegs = 160)
    {
        int segs = 0;
        var rust = new Color(0.33f, 0.2f, 0.13f, 1f);
        // Teil-Lage (Code-QS 0.42 P1): gedrehte Kästen bekommen die Stäbe entlang ihrer eigenen Achsen; Formblöcke drehen in 90°-Schritten
        // und liegen achsparallel, dort gilt die Hülle f.Min/f.Max. Alles unten rechnet in Teilkoordinaten, W/D bilden in die Welt ab.
        var R = Basis.Identity; var O = Vector3.Zero; var mn = f.Min; var mx = f.Max;
        if (f.Parts.Count == 1 && f.Parts[0].IsBox) { R = f.Parts[0].InvRot.Transposed(); O = f.Parts[0].C; mn = -f.Parts[0].H; mx = f.Parts[0].H; }
        Vector3 W(Vector3 l) => O + R * l;
        Vector3 D(Vector3 l) => R * l;
        bool Inside(Vector3 q) => f.ShapeSdf(q) < -(RebarHalf * 1.5f);   // ganzer Stabquerschnitt in der Form
        // ganzer Stab in der Form (Ober-QS 9.12. P1: Ruinenformen mit Einschnitten, Stäbe ragten 2–24 mm heraus, weil nur Enden und Mitte geprüft wurden):
        // Achse alle 5 mm, Abstand zur Hülle mindestens Querschnitt plus halber Prüfschritt
        bool SegInside(Vector3 a, Vector3 c)
        {
            var d = c - a; float len = d.Length();
            if (len < 1e-5f) return Inside(a);
            var dir = d / len;
            var s1 = MathF.Abs(dir.Y) < 0.9f ? dir.Cross(Vector3.Up).Normalized() * RebarHalf : dir.Cross(Vector3.Right).Normalized() * RebarHalf;
            var s2 = dir.Cross(s1).Normalized() * RebarHalf;
            int n = Math.Max(1, (int)MathF.Ceiling(len / 0.005f));
            for (int i = 0; i <= n; i++)
            {
                var q = a + d * (i / (float)n);
                // Achse und alle vier Kanten des Stabquerschnitts (die Eckpunkte des Netzes liegen darauf)
                if (f.ShapeSdf(q) >= -RebarHalf || f.ShapeSdf(q + s1 + s2) >= -0.001f || f.ShapeSdf(q + s1 - s2) >= -0.001f
                    || f.ShapeSdf(q - s1 - s2) >= -0.001f || f.ShapeSdf(q - s1 + s2) >= -0.001f) return false;
            }
            return true;
        }
        bool Exposed(Vector3 q) => f.ShapeSdf(q) < -RebarCover * 0.5f && !f.Kept(q);   // Beton weg: Krater oder ohne Halt abgefallen
        void Rod(Vector3 a, Vector3 c)
        {
            var dir = (c - a).Normalized();
            var s1 = MathF.Abs(dir.Y) < 0.9f ? dir.Cross(Vector3.Up).Normalized() * RebarHalf : dir.Cross(Vector3.Right).Normalized() * RebarHalf;
            var s2 = dir.Cross(s1).Normalized() * RebarHalf;
            var ring = new[] { s1 + s2, s1 - s2, -s1 - s2, -s1 + s2 };
            for (int k = 0; k < 4; k++)
            {
                var p0 = ring[k]; var p1 = ring[(k + 1) % 4];
                var nn = (p0 + p1).Normalized();
                foreach (var v in new[] { a + p0, c + p0, c + p1, a + p0, c + p1, a + p1 }) { b.V.Add(v); b.N.Add(nn); b.C.Add(rust); b.U2.Add(new Vector2(0f, -1f)); }
            }
            segs++;
        }
        // drei Richtungen, je Stablage parallel zu zwei Flächenpaaren
        for (int axis = 0; axis < 3 && segs < maxSegs; axis++)
        {
            Vector3 ax = axis == 0 ? Vector3.Right : axis == 1 ? Vector3.Up : Vector3.Back;
            Vector3 o1 = axis == 0 ? Vector3.Up : Vector3.Right, o2 = axis == 2 ? Vector3.Up : Vector3.Back;
            float a0 = mn.Dot(ax), a1 = mx.Dot(ax);
            foreach (float c1 in Layers(mn.Dot(o1), mx.Dot(o1)))
                foreach (float c2 in Layers(mn.Dot(o2), mx.Dot(o2)))
                {
                    // nur Stäbe nahe einer Außenfläche (Bewehrungskorb), nicht im Kern
                    bool nearFace = MathF.Abs(c1 - mn.Dot(o1) - RebarCover) < 1e-3f || MathF.Abs(mx.Dot(o1) - c1 - RebarCover) < 1e-3f
                                 || MathF.Abs(c2 - mn.Dot(o2) - RebarCover) < 1e-3f || MathF.Abs(mx.Dot(o2) - c2 - RebarCover) < 1e-3f;
                    if (!nearFace) continue;
                    var basePt = o1 * c1 + o2 * c2;
                    // nach innen (zur Blockmitte) für jede nahe Außenfläche: freiliegende Stäbe liegen auf dem Bruch auf, kein Korb in der Luft
                    // (Bau/Welt-QS R43 P1: „Gitterkäfig vor dem Block“)
                    Vector3 in1 = MathF.Abs(c1 - mn.Dot(o1) - RebarCover) < 1e-3f ? o1 : MathF.Abs(mx.Dot(o1) - c1 - RebarCover) < 1e-3f ? -o1 : Vector3.Zero;
                    Vector3 in2 = MathF.Abs(c2 - mn.Dot(o2) - RebarCover) < 1e-3f ? o2 : MathF.Abs(mx.Dot(o2) - c2 - RebarCover) < 1e-3f ? -o2 : Vector3.Zero;
                    var win1 = D(in1); var win2 = D(in2);
                    bool Backed(Vector3 q)
                    {
                        for (float k = 0.03f; k <= 0.15f; k += 0.04f)
                            if (in1 != Vector3.Zero && f.Kept(q + win1 * k) || in2 != Vector3.Zero && f.Kept(q + win2 * k)) return true;
                        return false;
                    }
                    Vector3 Pt(float t) => W(basePt + ax * t);
                    var wax = D(ax);
                    float run = float.NaN;
                    for (float t = a0 + RebarCover; t <= a1 - RebarCover + 1e-4f; t += 0.025f)
                    {
                        bool ex = Exposed(Pt(t)) && Backed(Pt(t));
                        if (ex && float.IsNaN(run)) run = t;
                        if ((!ex || t + 0.025f > a1 - RebarCover + 1e-4f) && !float.IsNaN(run))
                        {
                            float end = ex ? t : t - 0.025f;
                            // mindestens ein Ende steckt im Beton (Bau/Welt-QS: kein Stab frei in der Luft)
                            float t0 = MathF.Max(a0 + RebarCover, run - 0.03f), t1 = MathF.Min(a1 - RebarCover, end + 0.03f);
                            // Verlängerung in den Beton an der Hülle kappen (Formblöcke mit Schrägen)
                            while (t0 < run && !Inside(Pt(t0))) t0 += 0.005f;
                            while (t1 > end && !Inside(Pt(t1))) t1 -= 0.005f;
                            bool anchored = f.Kept(Pt(t0 - 0.01f)) || f.Kept(Pt(t1 + 0.01f)) || f.Kept(Pt(t0 + 0.005f)) || f.Kept(Pt(t1 - 0.005f));
                            bool inside = Inside(Pt(t0)) && Inside(Pt(t1)) && Inside(Pt((t0 + t1) * 0.5f));
                            if (end - run >= 0.04f && anchored && inside && segs + 3 <= maxSegs && SegInside(Pt(t0), Pt(t1)))
                            {
                                var pa = Pt(t0); var pb = Pt(t1);
                                Rod(pa, pb);
                                // freies Ende abgerissen und nach außen verbogen (QS: „verbogene oder abgerissene Enden“), nur innerhalb der Hülle
                                var outw = -D((in1 + in2).Normalized());
                                bool k0 = f.Kept(pa - wax * 0.01f) || f.Kept(pa + wax * 0.005f), k1 = f.Kept(pb + wax * 0.01f) || f.Kept(pb - wax * 0.005f);
                                float bend = 0.035f + 0.03f * (MathF.Abs(MathF.Sin(c1 * 37.1f + c2 * 11.3f + t0 * 5.7f)));
                                if (!k0 && SegInside(pa, pa - wax * bend + outw * bend * 0.6f)) Rod(pa, pa - wax * bend + outw * bend * 0.6f);
                                if (!k1 && SegInside(pb, pb + wax * bend + outw * bend * 0.6f)) Rod(pb, pb + wax * bend + outw * bend * 0.6f);
                            }
                            run = float.NaN;
                        }
                    }
                }
        }
        DebugRebar = segs;
    }

    private static IEnumerable<float> Layers(float lo, float hi)
    {
        float a = lo + RebarCover, z = hi - RebarCover;
        if (z <= a) yield break;
        int n = Math.Max(1, (int)MathF.Round((z - a) / RebarStep));
        for (int i = 0; i <= n; i++) yield return a + (z - a) * i / n;
    }
}
