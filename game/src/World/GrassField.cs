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

    /// <summary>Grasdichte je Biom (Reihenfolge wie <see cref="Biome"/>): Buchenwald, Aue, Bergwald, Brand, Tagebau, Hochgebirge, Ödland.</summary>
    public static readonly float[] BiomeDensity = { 1.0f, 1.0f, 0.8f, 0.05f, 0.1f, 0.06f, 0.35f };

    /// <summary>Anteil Gras, der im dichten Wald wegfällt (auch für die Spiel-Vorschau).</summary>
    public const float ForestShade = 0.85f;

    /// <summary>Grasdichte auf Erdwegen (Feldweg, Hofzufahrt, Waldweg): dünn, damit die Spur lesbar bleibt.</summary>
    public const float WegGras = 0.12f;

    // Gras auf Asphalt (Ober-QS #77 P1-3, Lord 8.12. 15:37 „Gras in Asphaltrissen“): nur in Rissen, an Flickfugen und am
    // ausgefransten Rand, nach denselben gebackenen Karten wie terrain.gdshader (tools/asphalt_zellen.py), nicht gleichverteilt.
    private static byte[] _rissA, _rissB;
    private static int _rissNa, _rissNb;

    /// <summary>Asphaltkarten für Rissgras setzen (Art.Init, Hauptfaden). Bilder RGBA8 asph_a (64 m) und asph_b (64 m).</summary>
    public static void SetRissKarten(Image a, Image b)
    {
        if (a == null || b == null) return;
        a = (Image)a.Duplicate(); b = (Image)b.Duplicate();
        a.ClearMipmaps(); b.ClearMipmaps();
        if (a.GetFormat() != Image.Format.Rgba8) a.Convert(Image.Format.Rgba8);
        if (b.GetFormat() != Image.Format.Rgba8) b.Convert(Image.Format.Rgba8);
        _rissNa = a.GetWidth(); _rissNb = b.GetWidth();
        _rissA = a.GetData(); _rissB = b.GetData();
    }

    private static int Texel(float x, float z, int n)
    {
        float u = x / 64f, v = z / 64f;
        int i = (int)((u - MathF.Floor(u)) * n) % n, j = (int)((v - MathF.Floor(v)) * n) % n;
        return (j * n + i) * 4;
    }

    /// <summary>Grasdichte auf der Fahrbahn (0..1) bei Verschleiß wear: Risse ab 0,45, Flickfugen ab 0,6. Ohne Karten 0.</summary>
    public static float RissGras(float x, float z, float wear)
    {
        if (_rissA == null || wear < 0.45f) return 0;
        float alt = Mathf.SmoothStep(0.1f, 0.9f, wear);
        int ta = Texel(x, z, _rissNa), tb = Texel(x, z, _rissNb);
        float k1 = MathF.Max(MathF.Abs(_rissA[ta] / 255f - 0.5f) * 0.5f, _rissA[ta + 2] / 255f * 0.25f - 0.02f), sd = _rissA[ta + 1] / 255f - 0.5f;
        float g = 0;
        if (_rissB[tb] / 255f >= 0.72f - 0.45f * alt) g = Math.Clamp(1f - k1 / 0.12f, 0, 1);
        if (wear > 0.6f) g = MathF.Max(g, 0.7f * Math.Clamp(1f - MathF.Abs(sd) / 0.08f, 0, 1));
        return g * Mathf.SmoothStep(0.45f, 0.9f, wear);
    }

    // Ohne Delegaten (Code-QS #77 R5 P1, LP-6): Methodengruppen legten je Grasprobe zwei Delegaten im Hauptfaden an
    private static float RoadBilinear(WorldGen w, float x, float z, bool wear)
    {
        float gx = (x + w.Half) / WorldGen.Cell, gz = (z + w.Half) / WorldGen.Cell;
        int i = (int)MathF.Floor(gx), j = (int)MathF.Floor(gz); float fx = gx - i, fz = gz - j;
        float a = wear ? w.WearAtIndex(i, j) : w.RoadMaskAtIndex(i, j), b = wear ? w.WearAtIndex(i + 1, j) : w.RoadMaskAtIndex(i + 1, j);
        float c = wear ? w.WearAtIndex(i, j + 1) : w.RoadMaskAtIndex(i, j + 1), d = wear ? w.WearAtIndex(i + 1, j + 1) : w.RoadMaskAtIndex(i + 1, j + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
    }

    /// <summary>Straße: Randgras wie edge_grass im Shader (alte Straßen wachsen vom Rand zu) plus Rissgras.</summary>
    private static float StrassenGras(WorldGen w, float x, float z)
    {
        if (w.Obstacles.Inside(x, z, 0.4f)) return 0;
        float rm = RoadBilinear(w, x, z, false), wear = RoadBilinear(w, x, z, true);
        float rand = (1f - Mathf.SmoothStep(0.12f, 0.12f + 0.9f * wear, rm)) * Mathf.SmoothStep(0.3f, 0.7f, wear);
        return MathF.Max(rand, RissGras(x, z, wear));
    }

    /// <summary>Wie dicht das Gras an einer Stelle wächst (0 kein Gras .. 1 voll). Auch für Tests.</summary>
    public static float Density(WorldGen w, float x, float z)
    {
        if (MathF.Abs(x) > w.Half - 4 || MathF.Abs(z) > w.Half - 4) return 0;
        if (w.RoadMask(x, z) > 0.12f) return StrassenGras(w, x, z);
        float dirt = w.DirtMask(x, z);
        bool weg = dirt > 0.5f;   // Erdweg: Gras nur ausgedünnt (Ober-QS 9.12.: nicht ganz kahl)
        if (w.Slope(x, z) > 0.42f) return 0;
        var bm = w.Biomes;
        if (bm == null && w.Height(x, z) > 140f) return 0;
        if (w.Obstacles.Inside(x, z, 0.4f)) return 0;
        float f = weg ? WegGras : 1f - dirt * 1.6f;
        f *= 1f - ForestShade * w.Forest(x, z);   // Optik T3: unter geschlossenem Buchendach kaum Gras (Referenzwald), vorher 0,6
        if (bm != null)
        {
            // Weltplan W2: Dichte je Biom (mit der Optik abgestimmt), weich nach Biomgewichten gemischt; statt der festen
            // 140-m-Grenze (gerade Grasbänder an den Flanken) dünnt das Gras zur Schneegrenze hin aus
            float g = 0, sum = 0;
            var v = BiomVersatz(x, z);   // gleiche Verzahnung wie der Geländeshader (terrain.gdshader biom_versatz)
            for (int b = 0; b < BiomeDensity.Length; b++) { float wt = bm.Weight(x + v.X, z + v.Y, (Biome)b); g += wt * BiomeDensity[b]; sum += wt; }
            if (sum > 1e-4f) f *= g / sum;
            float h = w.Height(x, z), t = Math.Clamp((bm.SnowLine + 10f - h) / 90f, 0f, 1f);
            f *= t * t * (3 - 2 * t);
        }
        return Math.Clamp(f, 0, 1);
    }

    /// <summary>Horste: Gras wächst in lockeren Ballen mit Lücken dazwischen (0,35..1,35), Wertebereich gemittelt ≈ 1.</summary>
    public static float Horst(float x, float z)
    {
        // Wertrauschen statt Sinusprodukt (Bau/Welt Runde 40: Sinus gab ein festes Gitter → Büschel in Reihen wie ein Acker)
        float a = WertRauschen(x * 0.31f + 17.3f, z * 0.31f - 4.1f) * 2f - 1f;    // Ballen ~3 m
        float b = WertRauschen(x * 0.83f - 9.7f, z * 0.83f + 31.9f) * 2f - 1f;    // Lücken ~1,2 m
        return Math.Clamp(0.85f + 0.55f * a + 0.25f * b, 0.35f, 1.35f);
    }

    static float Hash(int x, int z)
    {
        uint h = (uint)x * 0x8DA6B343u ^ (uint)z * 0xD8163841u;
        h ^= h >> 13; h *= 0x5BD1E995u; h ^= h >> 15;
        return (h & 0xFFFFFF) / 16777215f;
    }

    /// <summary>Verschiebung der Biomgrenzen in m (Zungen bis ±19 m), bitgleich zu biom_versatz in terrain.gdshader.</summary>
    public static Vector2 BiomVersatz(float x, float z) =>
        new Vector2(WertRauschen(x * 0.035f + 3.1f, z * 0.035f) - 0.5f, WertRauschen(x * 0.035f + 40.3f, z * 0.035f + 17f) - 0.5f) * 30f
        + new Vector2(WertRauschen(x * 0.11f, z * 0.11f + 7.7f) - 0.5f, WertRauschen(x * 0.11f + 23f, z * 0.11f + 51f) - 0.5f) * 9f;

    /// <summary>Anteil Binsen-Horste in der Aue (gebündelt in feuchten Senken, Ober-QS R40). Platzhalter bis Binsenmodell.</summary>
    public static float Binse(float aue, float x, float z) =>
        aue * 0.85f * Mathf.SmoothStep(0.5f, 0.72f, WertRauschen(x * 0.15f + 61f, z * 0.15f + 2f) * 0.7f + WertRauschen(x * 0.6f, z * 0.6f + 9f) * 0.3f);

    /// <summary>Binse: Grasbüschel hoch und schmal (steife, senkrechte Halme).</summary>
    public static Basis BinsenForm(float yaw, float sc) => new Basis(Vector3.Up, yaw).Scaled(new Vector3(sc * 0.45f, sc * 2.3f, sc * 0.45f));

    /// <summary>Glattes Wertrauschen 0..1 ohne Periode (Gitter gehasht).</summary>
    public static float WertRauschen(float x, float z)
    {
        int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z);
        float fx = x - ix, fz = z - iz;
        fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
        float v0 = Hash(ix, iz) + (Hash(ix + 1, iz) - Hash(ix, iz)) * fx;
        float v1 = Hash(ix, iz + 1) + (Hash(ix + 1, iz + 1) - Hash(ix, iz + 1)) * fx;
        return v0 + (v1 - v0) * fz;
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
                float dry = Math.Clamp((dryR - 0.75f) * 3f + _w.DirtMask(x, z) * 1.2f, 0, 1);
                if (_w.Biomes != null)
                {
                    var bv = BiomVersatz(x, z);
                    if (hue < Binse(_w.Biomes.Weight(x + bv.X, z + bv.Y, Biome.Aue), x, z)) { basis = BinsenForm(yaw, sc); dry = 0f; }
                }
                xf.Add(new Transform3D(basis, new Vector3(x, y, z)));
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
