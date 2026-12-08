using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Gelände in 64-m-Chunks (Kapitel 10e "Welt und Netzwerk"): Aufbau in Hintergrund-Threads,
/// Vorladen in Bewegungsrichtung, begrenzte Uploads pro Bild, Kollision nur in der Nähe.
/// </summary>
public partial class TerrainManager : Node3D
{
    public const float ChunkSize = 64f;
    public float ViewDistance = 1100f;
    public float NearLodDistance = 300f;
    public float Lod2Distance = 800f;   // ab hier grobe Detailstufe (16 m), gleiche Punkte wie die Fernhülle
    public float CollisionDistance = 150f;
    public float TreeDistance = 480f;
    public int MaxUploadsPerFrame = 3;
    public int MaxJobsInFlight = 6;

    private WorldGen _w;
    private Material _terrainMat;
    private static readonly StringName SpBaumMitte = "baum_mitte", SpBaumWeite = "baum_weite";
    private Mesh _pineMesh, _broadMesh;
    private Mesh[] _pineNear, _broadNear;   // M6: eigene Baummodelle für die nahen Abschnitte, je drei Formen

    private sealed class Chunk
    {
        public int Lod = -1;
        public bool Collision;
        public bool Pending;
        public bool Dirty;
        public MeshInstance3D Mesh;
        public StaticBody3D Body;
        public Node3D Pines, Broads, Stumps;   // Behälter: ferne Stufe ein Bündel, nahe Stufe je Baumform ein Bündel
        public int TreeCount;
    }

    private sealed class Job
    {
        public int Cx, Cz, Lod;
        public bool Collision, Trees;
        public Vector3[] Verts, Normals, Faces;
        public Color[] Colors;
        public int[] Indices;
        public List<Transform3D> Pines, Broads, Stumps;
        public List<long> PineKeys, BroadKeys;
    }

    // ---- Bäume fällen (Kapitel 05, QS-A13): gefällte Bäume bleiben als Stumpf, Zustand gespeichert
    private readonly HashSet<long> _felled = new();
    private readonly object _felledLock = new();
    private Mesh _stumpMesh;
    public IReadOnlyCollection<long> Felled { get { lock (_felledLock) return new List<long>(_felled); } }
    public void SetFelled(IEnumerable<long> keys) { lock (_felledLock) { _felled.Clear(); foreach (var k in keys) _felled.Add(k); } }
    public bool IsFelled(long key) { lock (_felledLock) return _felled.Contains(key); }

    /// <summary>Baum fällen: Abschnitt neu aufbauen (Stumpf statt Baum).</summary>
    public void Fell(long key, Vector3 at)
    {
        lock (_felledLock) _felled.Add(key);
        int cx = (int)((at.X + _w.Half) / ChunkSize), cz = (int)((at.Z + _w.Half) / ChunkSize);
        if (_chunks.TryGetValue((cx, cz), out var c)) { if (c.Pending) c.Dirty = true; else c.Lod = -1; }
        _lastScan = 0;
    }

    private readonly Dictionary<(int, int), Chunk> _chunks = new();
    private readonly ConcurrentQueue<Job> _done = new();
    private int _inFlight;
    public int PendingJobs => _inFlight;
    public int LoadedChunks => _chunks.Count;
    public int TreeInstances { get; private set; }
    public int LastUploads { get; private set; }

    public void Init(WorldGen w, Material terrainMat, Mesh pine, Mesh broad)
    {
        _w = w; _terrainMat = terrainMat; _pineMesh = pine; _broadMesh = broad;
        _pineNear = new Mesh[] { TreeModels.Pine(1), TreeModels.Pine(2), TreeModels.Pine(3) };
        _broadNear = new Mesh[] { TreeModels.Broad(1), TreeModels.Broad(2), TreeModels.Broad(3) };
        BuildFarHull();
    }

    /// <summary>Knoten der Fernhülle (ganze Welt, grob). Die Optik hängt hier ihr Fernmaterial an (Art/terrain).</summary>
    public MeshInstance3D FarHull { get; private set; }

    /// <summary>
    /// Fernhülle: ein grobes Netz über die ganze Welt (16 m Raster, bei großen Welten gröber), damit jenseits der
    /// Ladeweite immer Gelände steht statt grauem Nichts (QS-E Luftbild). Zwei Höhen je Punkt:
    /// nah (wo sicher Abschnitte geladen sind) = Minimum der angrenzenden Rasterzellen − 0,35 m, also überall UNTER dem
    /// echten Gelände und unsichtbar; fern (jenseits der feinen Detailstufen) = genaue Höhe wie die grobe Detailstufe
    /// − 0,15 m. Dort stehen ferne Orte und Bäume auf derselben Höhe wie auf dem Gelände, nichts schwebt
    /// (QS Runde 4: „Unterkante Fern-LOD zu Fernhülle ≤ 0,5 m“). Umgeschaltet wird beim Gehen (alle 48 m).
    /// </summary>
    private void BuildFarHull()
    {
        FarHull?.QueueFree(); FarHull = null;
        int N = _w.N;
        int s = HullStep(_w);
        int n = (N - 1 + s - 1) / s;
        _hullN = n;
        _hullXZ = new Vector2[(n + 1) * (n + 1)];
        _hullSafe = new float[_hullXZ.Length]; _hullExact = new float[_hullXZ.Length];
        // Minimum je Rasterzelle (jeder 2-m-Punkt genau einmal), danach je Eckpunkt über die vier angrenzenden Zellen
        var cellMin = new float[n * n];
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n; a++)
            {
                float lo = float.MaxValue;
                int ka = Math.Min((b + 1) * s, N - 1), ia = Math.Min((a + 1) * s, N - 1);
                for (int gk = b * s; gk <= ka; gk++)
                    for (int gi = a * s; gi <= ia; gi++)
                        lo = MathF.Min(lo, _w.HeightAtIndex(gi, gk));
                cellMin[b * n + a] = lo;
            }
        var exact = FarHullExactGrid(_w);
        _hullCols = new Color[_hullXZ.Length];
        _hullNorms = new Vector3[_hullXZ.Length];
        for (int b = 0; b <= n; b++)
            for (int a = 0; a <= n; a++)
            {
                int gi = Math.Min(a * s, N - 1), gk = Math.Min(b * s, N - 1);
                float lo = float.MaxValue;
                for (int cb = Math.Max(0, b - 1); cb <= Math.Min(n - 1, b); cb++)
                    for (int ca = Math.Max(0, a - 1); ca <= Math.Min(n - 1, a); ca++)
                        lo = MathF.Min(lo, cellMin[cb * n + ca]);
                int v = b * (n + 1) + a;
                _hullXZ[v] = new Vector2(-_w.Half + gi * WorldGen.Cell, -_w.Half + gk * WorldGen.Cell);
                _hullSafe[v] = lo - 0.35f;
                _hullExact[v] = exact[v];
                _hullCols[v] = AvgMask(gi, gk, s / 2);
                // Normale wie in den nahen Abschnitten (aus dem echten Höhenfeld, gemittelt über die Rasterzelle):
                // sonst wirkt die Hülle in der Ferne dunkler/heller als das nahe Gelände (Kanten, „Rechteck“ im Luftbild)
                int hs = Math.Max(1, s / 2);
                float hl = _w.HeightAtIndex(gi - hs, gk), hr = _w.HeightAtIndex(gi + hs, gk);
                float hd = _w.HeightAtIndex(gi, gk - hs), hu = _w.HeightAtIndex(gi, gk + hs);
                _hullNorms[v] = new Vector3(hl - hr, 2f * hs * WorldGen.Cell, hd - hu).Normalized();
            }
        // Walddach der Hülle: vorsichtig (Minimum über Eckpunkt, Nachbarn und Zellmitten), damit die unter den nahen
        // Abschnitten liegende Hülle nie durch das feinere, über Straßen und Lichtungen abgesenkte Walddach sticht.
        var kv = new float[_hullXZ.Length];
        var kc = new float[n * n];
        for (int v = 0; v < kv.Length; v++) kv[v] = Krone(_hullXZ[v].X, _hullXZ[v].Y, _hullCols[v]);
        float cs = s * WorldGen.Cell;
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n; a++)
            {
                float x = -_w.Half + (a + 0.5f) * cs, z = -_w.Half + (b + 0.5f) * cs;
                kc[b * n + a] = Krone(x, z, AvgMask(Math.Min(a * s + s / 2, N - 1), Math.Min(b * s + s / 2, N - 1), s / 2));
            }
        for (int b = 0; b <= n; b++)
            for (int a = 0; a <= n; a++)
            {
                float k = 1f;
                for (int db = -1; db <= 1; db++)
                    for (int da = -1; da <= 1; da++)
                    {
                        int bb = b + db, aa = a + da;
                        if (bb < 0 || aa < 0 || bb > n || aa > n) continue;
                        k = MathF.Min(k, kv[bb * (n + 1) + aa]);
                    }
                for (int cb = Math.Max(0, b - 1); cb <= Math.Min(n - 1, b); cb++)
                    for (int ca = Math.Max(0, a - 1); ca <= Math.Min(n - 1, a); ca++)
                        k = MathF.Min(k, kc[cb * n + ca]);
                _hullCols[b * (n + 1) + a].A = 1f - k;
            }
        _hullIdx = new int[n * n * 6];
        int q = 0;
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n; a++)
            {
                int v0 = b * (n + 1) + a, v1 = v0 + 1, v2 = v0 + n + 1, v3 = v2 + 1;
                _hullIdx[q++] = v0; _hullIdx[q++] = v1; _hullIdx[q++] = v2; _hullIdx[q++] = v1; _hullIdx[q++] = v3; _hullIdx[q++] = v2;
            }
        FarHull = new MeshInstance3D { Name = "Fernhuelle", Mesh = new ArrayMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(FarHull);
        _hullAt = new Vector2(float.NaN, float.NaN);
        RefreshHull(Vector2.Zero);
    }

    float[] _hullSafe, _hullExact; Vector2[] _hullXZ; Color[] _hullCols; Vector3[] _hullNorms; int[] _hullIdx; int _hullN;
    Vector2 _hullAt;
    /// <summary>Absenkung der fernen Hülle unter die genaue Höhe (gegen Flimmern mit der groben Detailstufe).</summary>
    public const float HullExactDrop = 0.15f;
    public static int HullStep(WorldGen w) => Math.Max(8, (int)MathF.Ceiling((w.N - 1) / 256f));

    /// <summary>Ab dieser Entfernung zeigt die Hülle die genaue Höhe (dort gibt es nur noch die grobe Detailstufe oder nichts).</summary>
    float HullExactRadius => MathF.Min(Lod2Distance + ChunkSize * 0.75f, ViewDistance - ChunkSize * 0.75f);

    private void RefreshHull(Vector2 p)
    {
        if (FarHull == null || (!float.IsNaN(_hullAt.X) && _hullAt.DistanceTo(p) < 48f)) return;
        _hullAt = p;
        float r = HullExactRadius, r2 = r * r;
        var verts = new Vector3[_hullXZ.Length];
        for (int v = 0; v < verts.Length; v++)
        {
            var xz = _hullXZ[v];
            verts[v] = new Vector3(xz.X, (xz - p).LengthSquared() > r2 ? _hullExact[v] : _hullSafe[v], xz.Y);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = _hullNorms;
        arrays[(int)Mesh.ArrayType.Color] = _hullCols;
        arrays[(int)Mesh.ArrayType.Index] = _hullIdx;
        var mesh = (ArrayMesh)FarHull.Mesh;
        mesh.ClearSurfaces();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _terrainMat);
    }

    /// <summary>
    /// Höhe der fernen Hülle an (x, z), genau wie das Netz sie zeichnet (gleiche Dreiecksteilung). Für den Test
    /// „ferne Orte stehen auf der Hülle“.
    /// </summary>
    public static float FarHullExactAt(WorldGen w, float x, float z) => HullAt(FarHullExactGrid(w), w, x, z);

    static float HullAt(float[] g, WorldGen w, float x, float z)
    {
        int s = HullStep(w), n = (w.N - 1 + s - 1) / s;
        float fx = (x + w.Half) / (WorldGen.Cell * s), fz = (z + w.Half) / (WorldGen.Cell * s);
        int a = Math.Clamp((int)fx, 0, n - 1), b = Math.Clamp((int)fz, 0, n - 1);
        float u = Math.Clamp(fx - a, 0, 1), v = Math.Clamp(fz - b, 0, 1);
        float h0 = g[b * (n + 1) + a], h1 = g[b * (n + 1) + a + 1], h2 = g[(b + 1) * (n + 1) + a], h3 = g[(b + 1) * (n + 1) + a + 1];
        // Dreiecke (v0, v1, v2) und (v1, v3, v2): Diagonale von (a+1, b) nach (a, b+1)
        return u + v <= 1f ? h0 + u * (h1 - h0) + v * (h2 - h0) : h3 + (1 - u) * (h2 - h3) + (1 - v) * (h1 - h3);
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WorldGen, float[]> _exactGrids = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WorldGen, Dictionary<int, Dictionary<int, float>>> _pins = new();

    /// <summary>
    /// Bauplatz-Stifte je grober Stufe (step in 2-m-Punkten): Liegt ein Bauplatz (Plateau am Hang) zwischen den groben
    /// Rasterpunkten, sinkt die grobe Fläche darunter ab und das Haus stünde in der Ferne bis zu 6 m in der Luft
    /// (gemessen über 20 Seeds). Die Punkte der betroffenen Rasterzelle werden auf die Bauplatzhöhe angehoben
    /// (lieber etwas eingesunken als schwebend). Schlüssel = Index im vollen Raster, Wert = Mindesthöhe.
    /// </summary>
    public static Dictionary<int, float> LodPins(WorldGen w, int step)
    {
        lock (_pins)
        {
            if (!_pins.TryGetValue(w, out var byStep)) { byStep = new(); _pins.AddOrUpdate(w, byStep); }
            if (byStep.TryGetValue(step, out var got)) return got;
            var pins = new Dictionary<int, float>();
            int N = w.N; float cs = WorldGen.Cell * step;
            float V(int gi, int gk) { gi = Math.Min(gi, N - 1); gk = Math.Min(gk, N - 1); float h = w.HeightAtIndex(gi, gk); return pins.TryGetValue(gk * N + gi, out var p) ? MathF.Max(h, p) : h; }
            foreach (var st in w.Settlements)
                foreach (var bd in st.Buildings)
                {
                    var f = bd.Footprint;
                    int nx = Math.Max(1, (int)MathF.Ceiling(f.Size.X / 4f)), nz = Math.Max(1, (int)MathF.Ceiling(f.Size.Y / 4f));
                    for (int iz = 0; iz <= nz; iz++)
                        for (int ix = 0; ix <= nx; ix++)
                        {
                            float px = f.Position.X + f.Size.X * ix / nx, pz = f.Position.Y + f.Size.Y * iz / nz;
                            float want = w.Height(px, pz);
                            float fx = (px + w.Half) / cs, fz = (pz + w.Half) / cs;
                            int a = Math.Max(0, (int)fx), b = Math.Max(0, (int)fz);
                            float u = Math.Clamp(fx - a, 0, 1), v = Math.Clamp(fz - b, 0, 1);
                            int i0 = a * step, k0 = b * step, i1 = (a + 1) * step, k1 = (b + 1) * step;
                            float h0 = V(i0, k0), h1 = V(i1, k0), h2 = V(i0, k1), h3 = V(i1, k1);
                            float lod = u + v <= 1f ? h0 + u * (h1 - h0) + v * (h2 - h0) : h3 + (1 - u) * (h2 - h3) + (1 - v) * (h1 - h3);
                            if (want - lod <= 0.1f) continue;
                            foreach (var (gi, gk) in new[] { (i0, k0), (i1, k0), (i0, k1), (i1, k1) })
                            {
                                int key = Math.Min(gk, N - 1) * N + Math.Min(gi, N - 1);
                                pins[key] = pins.TryGetValue(key, out var old) ? MathF.Max(old, want) : want;
                            }
                        }
                }
            byStep[step] = pins;
            return pins;
        }
    }

    /// <summary>Höhe eines Rasterpunkts in einer groben Stufe (mit Bauplatz-Stiften).</summary>
    public static float LodHeightAtIndex(WorldGen w, int step, int gi, int gk)
    {
        float h = w.HeightAtIndex(gi, gk);
        if (step <= 1) return h;
        int N = w.N; gi = Math.Clamp(gi, 0, N - 1); gk = Math.Clamp(gk, 0, N - 1);
        return LodPins(w, step).TryGetValue(gk * N + gi, out var p) ? MathF.Max(h, p) : h;
    }

    /// <summary>Höhe der groben Stufe an (x, z), genau wie die Abschnitte sie zeichnen (gleiche Dreiecksteilung).</summary>
    public static float LodHeightAt(WorldGen w, int step, float x, float z)
    {
        float cs = WorldGen.Cell * step;
        float fx = (x + w.Half) / cs, fz = (z + w.Half) / cs;
        int a = Math.Max(0, (int)fx), b = Math.Max(0, (int)fz);
        float u = Math.Clamp(fx - a, 0, 1), v = Math.Clamp(fz - b, 0, 1);
        float h0 = LodHeightAtIndex(w, step, a * step, b * step), h1 = LodHeightAtIndex(w, step, (a + 1) * step, b * step);
        float h2 = LodHeightAtIndex(w, step, a * step, (b + 1) * step), h3 = LodHeightAtIndex(w, step, (a + 1) * step, (b + 1) * step);
        return u + v <= 1f ? h0 + u * (h1 - h0) + v * (h2 - h0) : h3 + (1 - u) * (h2 - h3) + (1 - v) * (h1 - h3);
    }

    /// <summary>Ferne Höhen der Hülle: Höhe der groben Stufe (mit Bauplatz-Stiften) − 0,15 m.</summary>
    public static float[] FarHullExactGrid(WorldGen w)
    {
        if (_exactGrids.TryGetValue(w, out var cached)) return cached;
        int s = HullStep(w), N = w.N, n = (N - 1 + s - 1) / s;
        var g = new float[(n + 1) * (n + 1)];
        for (int b = 0; b <= n; b++)
            for (int a = 0; a <= n; a++)
                g[b * (n + 1) + a] = LodHeightAtIndex(w, s, Math.Min(a * s, N - 1), Math.Min(b * s, N - 1)) - HullExactDrop;
        _exactGrids.AddOrUpdate(w, g);
        return g;
    }

    public void Clear()
    {
        foreach (var c in _chunks.Values) Free(c);
        _chunks.Clear();
    }

    private static void Free(Chunk c)
    {
        c.Mesh?.QueueFree(); c.Body?.QueueFree(); c.Pines?.QueueFree(); c.Broads?.QueueFree(); c.Stumps?.QueueFree();
        c.Mesh = null; c.Body = null; c.Pines = null; c.Broads = null; c.Stumps = null;
    }

    /// <summary>Lädt synchron alle Chunks im Umkreis (Start, Teleport), damit der Spieler nicht durch den Boden fällt.</summary>
    public void LoadBlocking(Vector3 p, float radius)
    {
        int r = (int)MathF.Ceiling(radius / ChunkSize);
        var (pcx, pcz) = ChunkOf(p);
        for (int cz = pcz - r; cz <= pcz + r; cz++)
            for (int cx = pcx - r; cx <= pcx + r; cx++)
            {
                if (!InWorld(cx, cz)) continue;
                var job = new Job { Cx = cx, Cz = cz, Lod = 0, Collision = true, Trees = true };
                BuildJob(job);
                if (!_chunks.TryGetValue((cx, cz), out var c)) _chunks[(cx, cz)] = c = new Chunk();
                Apply(c, job);
            }
    }

    private (int, int) ChunkOf(Vector3 p) => ((int)MathF.Floor((p.X + _w.Half) / ChunkSize), (int)MathF.Floor((p.Z + _w.Half) / ChunkSize));
    private bool InWorld(int cx, int cz) { int n = (int)(_w.Cfg.Size / ChunkSize); return cx >= 0 && cz >= 0 && cx < n && cz < n; }

    private (int, int) _lastChunk = (int.MinValue, 0);
    private double _lastScan;

    public void UpdateAround(Vector3 p, Vector3 velocity)
    {
        // Anforderungen nur bei Chunkwechsel oder alle 0,2 s neu berechnen; Uploads jedes Bild
        var cur = ChunkOf(p);
        double t = Time.GetTicksMsec() / 1000.0;
        if (cur != _lastChunk || t - _lastScan > 0.2) { _lastChunk = cur; _lastScan = t; Scan(p, velocity); }
        ApplyDone();
        RefreshHull(new Vector2(p.X, p.Z));
    }

    private readonly List<(float pri, int cx, int cz, int lod, bool col, bool trees)> _wanted = new(256);
    private readonly List<(int, int)> _remove = new(64);
    private static readonly Comparison<(float pri, int cx, int cz, int lod, bool col, bool trees)> ByPri = (a, b) => a.pri.CompareTo(b.pri);

    private void Scan(Vector3 p, Vector3 velocity)
    {
        // Walddach: Mitte der Baumabschnitte und Baumweite an den Geländeshader
        if (_terrainMat is ShaderMaterial tm)
        {
            tm.SetShaderParameter(SpBaumMitte, new Vector2(p.X, p.Z));
            tm.SetShaderParameter(SpBaumWeite, LordSurvival.Env.EnvController.Aus("walddach") ? 0f : TreeDistance);
        }
        // Vorladen in Bewegungsrichtung: Mittelpunkt der Anforderung 4 s voraus
        var ahead = p + new Vector3(velocity.X, 0, velocity.Z) * 4f;
        var (pcx, pcz) = ChunkOf(p);
        int r = (int)MathF.Ceiling(ViewDistance / ChunkSize);
        var wanted = _wanted; wanted.Clear();   // LP-1: Listen wiederverwenden (keine Belegung je Abtastung)
        for (int cz = pcz - r; cz <= pcz + r; cz++)
            for (int cx = pcx - r; cx <= pcx + r; cx++)
            {
                if (!InWorld(cx, cz)) continue;
                var center = new Vector3(-_w.Half + (cx + 0.5f) * ChunkSize, 0, -_w.Half + (cz + 0.5f) * ChunkSize);
                float d = new Vector2(center.X - p.X, center.Z - p.Z).Length();
                if (d > ViewDistance) continue;
                float da = new Vector2(center.X - ahead.X, center.Z - ahead.Z).Length();
                int lod = d < NearLodDistance ? 0 : d < Lod2Distance ? 1 : 2;
                bool col = d < CollisionDistance;
                bool trees = d < TreeDistance;
                _chunks.TryGetValue((cx, cz), out var c);
                if (c != null && (c.Pending || (c.Lod == lod && c.Collision == col && (c.Pines != null) == trees))) continue;
                // Kollision ohne Wartezeit wichtiger als Detailstufe
                float pri = MathF.Min(d, da) - (col && (c == null || !c.Collision) ? 10000 : 0) - (c == null ? 500 : 0);
                wanted.Add((pri, cx, cz, lod, col, trees));
            }
        wanted.Sort(ByPri);
        foreach (var wnt in wanted)
        {
            if (_inFlight >= MaxJobsInFlight) break;
            if (!_chunks.TryGetValue((wnt.cx, wnt.cz), out var c)) _chunks[(wnt.cx, wnt.cz)] = c = new Chunk();
            c.Pending = true;
            _inFlight++;
            var job = new Job { Cx = wnt.cx, Cz = wnt.cz, Lod = wnt.lod, Collision = wnt.col, Trees = wnt.trees };
            Task.Run(() => { try { BuildJob(job); } catch (Exception e) { GD.PushError(e.ToString()); } _done.Enqueue(job); });
        }

        // Entladen jenseits der Sichtweite
        Unload(p);
    }

    private void ApplyDone()
    {
        // Zeitbudget statt fester Anzahl: höchstens ~1 ms Uploads je Bild
        ulong start = Time.GetTicksUsec();
        int uploads = 0;
        LastUploads = 0;
        while (uploads < MaxUploadsPerFrame && Time.GetTicksUsec() - start < 1000 && _done.TryDequeue(out var j))
        {
            _inFlight--;
            if (!_chunks.TryGetValue((j.Cx, j.Cz), out var c)) continue;
            c.Pending = false;
            if (j.Verts == null) continue;
            Apply(c, j);
            if (c.Dirty) { c.Dirty = false; c.Lod = -1; _lastScan = 0; }
            uploads++;
        }
        LastUploads = uploads;
    }

    /// <summary>Gelände um einen geänderten Stützpunkt neu aufbauen (Graben). Der alte Stand bleibt bis zum Austausch sichtbar.</summary>
    public void Invalidate(int gi, int gk)
    {
        int per = (int)(ChunkSize / WorldGen.Cell);
        for (int dx = -1; dx <= 0; dx++)
            for (int dz = -1; dz <= 0; dz++)
            {
                int cx = (gi + dx) / per, cz = (gk + dz) / per;
                if (!_chunks.TryGetValue((cx, cz), out var c)) continue;
                if (c.Pending) c.Dirty = true; else c.Lod = -1;
            }
        _lastScan = 0;
    }

    private void Unload(Vector3 p)
    {
        var remove = _remove; remove.Clear();
        foreach (var (k, c) in _chunks)
        {
            if (c.Pending) continue;
            var center = new Vector2(-_w.Half + (k.Item1 + 0.5f) * ChunkSize, -_w.Half + (k.Item2 + 0.5f) * ChunkSize);
            if (center.DistanceTo(new Vector2(p.X, p.Z)) > ViewDistance + 160) remove.Add(k);
        }
        foreach (var k in remove) { Free(_chunks[k]); _chunks.Remove(k); }
    }

    /// <summary>Bodenmasken (Erde, Straße, Verschleiß) gemittelt über ±r Rasterpunkte, für grobe Detailstufen.</summary>
    private Color AvgMask(int gi, int gk, int r)
    {
        float d = 0, rd = 0, we = 0; int c = 0;
        for (int dk = -r; dk <= r; dk++)
            for (int di = -r; di <= r; di++)
            {
                d += _w.DirtMaskAtIndex(gi + di, gk + dk); rd += _w.RoadMaskAtIndex(gi + di, gk + dk); we += _w.WearAtIndex(gi + di, gk + dk); c++;
            }
        return new Color(d / c, rd / c, we / c, 1);
    }
    /// <summary>Kronendichte 0–1 für das Walddach jenseits der Baumweite: dieselben Ausschlüsse wie die Baumplatzierung.</summary>
    private float Krone(float x, float z, Color mask)
    {
        if (mask.G > 0.02f || mask.R > 0.08f) return 0f;
        float y = _w.Height(x, z);
        if (y > 175f || _w.Slope(x, z) > 0.75f) return 0f;
        if (_w.SettlementAt(x, z, 10f) != null) return 0f;
        // Aus der Ferne decken Bäume mehr als ihre Kronenfläche (Seitenansicht): Deckung kräftiger als die reine Stammdichte
        return Math.Clamp((_w.Forest(x, z) * 0.85f - 0.03f) * 2.4f, 0f, 1f);
    }
    /// <summary>Schürzentiefe: 6 m plus Höhenspanne entlang der Kante (Risse zwischen Detailstufen).</summary>
    public static float SkirtDepth(float span) => 6f + span;
    /// <summary>Fenster in Rasterpunkten, das ein Feld der gröbsten Stufe (8 Punkte) abdeckt.</summary>
    public static int SkirtWin(int step) => Math.Max(1, 8 / step);

    private void BuildJob(Job j)
    {
        int step = j.Lod == 0 ? 1 : j.Lod == 1 ? 4 : 8; // Rasterpunkte (2 m)
        int perChunk = (int)(ChunkSize / WorldGen.Cell);
        int n = perChunk / step;
        int i0 = j.Cx * perChunk, k0 = j.Cz * perChunk;
        int vcount = (n + 1) * (n + 1);
        int skirt = 4 * (n + 1);
        var verts = new Vector3[vcount + skirt];
        var norms = new Vector3[vcount + skirt];
        var cols = new Color[vcount + skirt];
        for (int b = 0; b <= n; b++)
            for (int a = 0; a <= n; a++)
            {
                int gi = i0 + a * step, gk = k0 + b * step;
                float x = -_w.Half + gi * WorldGen.Cell, z = -_w.Half + gk * WorldGen.Cell;
                int v = b * (n + 1) + a;
                verts[v] = new Vector3(x, LodHeightAtIndex(_w, step, gi, gk), z);   // grobe Stufen mit Bauplatz-Stiften (nichts schwebt)
                // Normale und Bodenmasken in groben Stufen über die Rasterzelle gemittelt (Vorfilter):
                // punktweise abgetastet zerfallen Straßen in der Ferne in Striche und Flecken (QS Runde 4, Luftbild)
                int hs = Math.Max(1, step / 2);
                float hl = _w.HeightAtIndex(gi - hs, gk), hr = _w.HeightAtIndex(gi + hs, gk);
                float hd = _w.HeightAtIndex(gi, gk - hs), hu = _w.HeightAtIndex(gi, gk + hs);
                norms[v] = new Vector3(hl - hr, 2f * hs * WorldGen.Cell, hd - hu).Normalized();
                cols[v] = step == 1 ? new Color(_w.DirtMaskAtIndex(gi, gk), _w.RoadMaskAtIndex(gi, gk), _w.WearAtIndex(gi, gk), 1) : AvgMask(gi, gk, hs);
                // Walddach (Alpha = 1 − Kronendichte) nur für grobe Stufen: die volle Stufe liegt immer innerhalb der Baumweite
                if (step > 1) cols[v].A = 1f - Krone(x, z, cols[v]);
            }
        var idx = new List<int>(n * n * 6 + skirt * 6);
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n; a++)
            {
                // offene Zellen (Schacht, gegrabener Durchbruch) nur in voller Auflösung auslassen
                if (step == 1 && _w.IsHole(i0 + a, k0 + b)) continue;
                int v0 = b * (n + 1) + a, v1 = v0 + 1, v2 = v0 + n + 1, v3 = v2 + 1;
                // Godot: Vorderseite im Uhrzeigersinn
                idx.Add(v0); idx.Add(v1); idx.Add(v2);
                idx.Add(v1); idx.Add(v3); idx.Add(v2);
            }
        int mainIdx = idx.Count;
        // Schürzen gegen Risse zwischen Detailstufen
        int sv = vcount;
        void Skirt(Func<int, int> edge, bool flip)
        {
            int start = sv;
            for (int t = 0; t <= n; t++)
            {
                int e = edge(t);
                // Tiefe nach Höhenspanne im Fenster der gröbsten Stufe (16 m): an steilen Bergen
                // weicht die grobe Nachbarkante weit mehr als 6 m ab (Betatest: Himmel durch den Berg).
                float lo = verts[e].Y, hi = lo;
                for (int q = Math.Max(0, t - SkirtWin(step)); q <= Math.Min(n, t + SkirtWin(step)); q++)
                { float y = verts[edge(q)].Y; if (y < lo) lo = y; if (y > hi) hi = y; }
                verts[sv] = verts[e] - new Vector3(0, SkirtDepth(hi - lo), 0); norms[sv] = norms[e]; cols[sv] = cols[e]; sv++;
            }
            for (int t = 0; t < n; t++)
            {
                int e0 = edge(t), e1 = edge(t + 1), s0 = start + t, s1 = start + t + 1;
                if (!flip) { idx.Add(e0); idx.Add(s0); idx.Add(e1); idx.Add(e1); idx.Add(s0); idx.Add(s1); }
                else { idx.Add(e0); idx.Add(e1); idx.Add(s0); idx.Add(e1); idx.Add(s1); idx.Add(s0); }
            }
        }
        // Vorderseite nach außen, damit Risse vom Nachbarn aus verdeckt werden
        Skirt(t => t, false);                      // Nordrand
        Skirt(t => n * (n + 1) + t, true);         // Südrand
        Skirt(t => t * (n + 1), true);             // Westrand
        Skirt(t => t * (n + 1) + n, false);        // Ostrand
        j.Verts = verts; j.Normals = norms; j.Colors = cols; j.Indices = idx.ToArray();

        if (j.Collision)
        {
            var faces = new Vector3[mainIdx];
            int f = 0;
            for (int q = 0; q < mainIdx; q++) faces[f++] = verts[j.Indices[q]];
            j.Faces = faces;
        }
        if (j.Trees) PlaceTrees(j);
    }

    private void PlaceTrees(Job j)
    {
        var r = new Rng(Rng.Mix(_w.SeedHash ^ 0x7EE, (ulong)(j.Cx * 100003L + j.Cz)));
        j.Pines = new List<Transform3D>(); j.Broads = new List<Transform3D>(); j.Stumps = new List<Transform3D>();
        j.PineKeys = new List<long>(); j.BroadKeys = new List<long>();
        float x0 = -_w.Half + j.Cx * ChunkSize, z0 = -_w.Half + j.Cz * ChunkSize;
        for (int t = 0; t < 70; t++)
        {
            float x = x0 + (float)r.Next() * ChunkSize, z = z0 + (float)r.Next() * ChunkSize;
            float forest = _w.Forest(x, z);
            float pick = (float)r.Next();
            if (pick > forest * 0.85f + 0.012f) continue;
            if (_w.RoadMask(x, z) > 0.02f || _w.DirtMask(x, z) > 0.08f) continue;
            if (_w.SettlementAt(x, z, 10f) != null) continue;
            if (_w.Slope(x, z) > 0.75f) continue;
            float y = _w.Height(x, z);
            if (y > 175f) continue;
            float s = r.Range(0.75f, 1.35f);
            var basis = new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(s, s * r.Range(0.9f, 1.15f), s));
            var tr = new Transform3D(basis, new Vector3(x, y - 0.15f, z));
            bool pine = y > 95f ? r.Chance(0.85) : r.Chance(0.45);
            long key = Harvest.TreeKey(j.Cx, j.Cz, t);
            if (IsFelled(key)) { j.Stumps.Add(tr); continue; }
            (pine ? j.Pines : j.Broads).Add(tr);
            (pine ? j.PineKeys : j.BroadKeys).Add(key);
        }
    }

    private void Apply(Chunk c, Job j)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = j.Verts;
        arrays[(int)Mesh.ArrayType.Normal] = j.Normals;
        arrays[(int)Mesh.ArrayType.Color] = j.Colors;
        arrays[(int)Mesh.ArrayType.Index] = j.Indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _terrainMat);
        if (c.Mesh == null) { c.Mesh = new MeshInstance3D(); AddChild(c.Mesh); }
        c.Mesh.Mesh = mesh;
        c.Mesh.CastShadow = j.Lod == 0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        c.Lod = j.Lod;

        if (c.Body != null) { c.Body.QueueFree(); c.Body = null; }
        c.Collision = j.Collision;
        if (j.Collision && j.Faces != null)
        {
            c.Body = new StaticBody3D();
            c.Body.SetMeta(LordSurvival.Core.SN.S("terrain"), true);
            var shape = new ConcavePolygonShape3D();
            shape.SetFaces(j.Faces);
            c.Body.AddChild(new CollisionShape3D { Shape = shape });
            if (j.Pines != null)
                for (int k = 0; k < j.Pines.Count; k++) AddTrunk(c.Body, j.Pines[k], j.PineKeys[k], true);
            if (j.Broads != null)
                for (int k = 0; k < j.Broads.Count; k++) AddTrunk(c.Body, j.Broads[k], j.BroadKeys[k], false);
            if (j.Stumps != null)
                foreach (var t in j.Stumps)
                {
                    var cs = new CollisionShape3D { Shape = Trunk(0.3f * t.Basis.Scale.X, 0.9f) };
                    cs.Position = t.Origin + new Vector3(0, 0.45f, 0);
                    c.Body.AddChild(cs);
                }
            AddChild(c.Body);
        }

        TreeInstances -= c.TreeCount; c.TreeCount = 0;
        c.Pines?.QueueFree(); c.Broads?.QueueFree(); c.Stumps?.QueueFree(); c.Pines = null; c.Broads = null; c.Stumps = null;
        if (j.Pines != null)
        {
            c.Pines = MakeTrees(_pineMesh, _pineNear, j.Pines, j.Lod);
            c.Broads = MakeTrees(_broadMesh, _broadNear, j.Broads, j.Lod);
            c.TreeCount = j.Pines.Count + j.Broads.Count;
            if (j.Stumps != null && j.Stumps.Count > 0 && j.Lod == 0)
            {
                _stumpMesh ??= StumpMesh();
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = _stumpMesh, InstanceCount = j.Stumps.Count };
                for (int k = 0; k < j.Stumps.Count; k++) mm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, k * 1.3f).Scaled(new Vector3(j.Stumps[k].Basis.Scale.X, 1f, j.Stumps[k].Basis.Scale.X)), j.Stumps[k].Origin));
                c.Stumps = new MultiMeshInstance3D { Multimesh = mm };
                AddChild(c.Stumps);
            }
            TreeInstances += c.TreeCount;
        }
    }

    // LP-6: Stammformen je Halbmesser (1 cm) und Höhe teilen statt je Baum neu anlegen (nur im Hauptfaden benutzt)
    private static readonly Dictionary<(int, int), CylinderShape3D> _trunks = new();
    private static CylinderShape3D Trunk(float radius, float height)
    {
        var k = ((int)MathF.Round(radius * 100f), (int)MathF.Round(height * 100f));
        if (!_trunks.TryGetValue(k, out var sh)) _trunks[k] = sh = new CylinderShape3D { Radius = k.Item1 / 100f, Height = k.Item2 / 100f };
        return sh;
    }

    private static void AddTrunk(StaticBody3D body, Transform3D t, long key, bool pine)
    {
        var cs = new CollisionShape3D { Shape = Trunk(0.25f * t.Basis.Scale.X, 6f) };
        cs.Position = t.Origin + new Vector3(0, 3f, 0);
        cs.SetMeta(LordSurvival.Core.SN.S("tree"), key);
        cs.SetMeta(LordSurvival.Core.SN.S("tree_scale"), t.Basis.Scale.X);
        cs.SetMeta(LordSurvival.Core.SN.S("tree_pine"), pine);
        body.AddChild(cs);
    }

    /// <summary>Baumstumpf: kurzer Stamm mit heller Schnittfläche.</summary>
    private static Mesh StumpMesh()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 10; const float rr = 0.28f, h = 0.55f;
        var bark = new Color(0.30f, 0.23f, 0.17f); var cut = new Color(0.72f, 0.58f, 0.40f);
        for (int k = 0; k < n; k++)
        {
            float a0 = k * MathF.Tau / n, a1 = (k + 1) * MathF.Tau / n;
            var p0 = new Vector3(MathF.Cos(a0) * rr, 0, MathF.Sin(a0) * rr); var p1 = new Vector3(MathF.Cos(a1) * rr, 0, MathF.Sin(a1) * rr);
            var b0 = p0 * 1.25f + new Vector3(0, -0.1f, 0); var b1 = p1 * 1.25f + new Vector3(0, -0.1f, 0);
            var t0 = p0 + new Vector3(0, h + 0.05f * MathF.Sin(a0 * 3), 0); var t1 = p1 + new Vector3(0, h + 0.05f * MathF.Sin(a1 * 3), 0);
            st.SetColor(bark);
            st.SetNormal(new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0))); st.AddVertex(b0); st.AddVertex(t1); st.AddVertex(t0);
            st.AddVertex(b0); st.AddVertex(b1); st.AddVertex(t1);
            st.SetColor(cut); st.SetNormal(Vector3.Up);
            st.AddVertex(new Vector3(0, h, 0)); st.AddVertex(t0); st.AddVertex(t1);
        }
        var m = st.Commit();
        m.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled });
        return m;
    }

    /// <summary>Nahe Abschnitte: eigene Baummodelle (drei Formen, Maßstab 0,7 passend zur fernen Stufe); ferne: Grundkörper.</summary>
    private Node3D MakeTrees(Mesh far, Mesh[] near, List<Transform3D> list, int lod)
    {
        var holder = new Node3D();
        var r = new Rng((ulong)list.Count * 31 + 7);
        var groups = new List<Transform3D>[lod == 0 ? near.Length : 1];
        for (int g = 0; g < groups.Length; g++) groups[g] = new List<Transform3D>();
        var colors = new List<Color>[groups.Length];
        for (int g = 0; g < groups.Length; g++) colors[g] = new List<Color>();
        for (int k = 0; k < list.Count; k++)
        {
            float v = r.Range(0.78f, 1.12f);
            var col = new Color(v * r.Range(0.92f, 1.05f), v, v * r.Range(0.85f, 1f));
            int g = lod == 0 ? (int)(Math.Abs(list[k].Origin.X * 7.3f + list[k].Origin.Z * 3.1f) % near.Length) : 0;
            var t = list[k];
            if (lod == 0) t = new Transform3D(t.Basis.Scaled(new Vector3(0.7f, 0.7f, 0.7f)), t.Origin);
            groups[g].Add(t); colors[g].Add(col);
        }
        for (int g = 0; g < groups.Length; g++)
        {
            if (groups[g].Count == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = lod == 0 ? near[g] : far, InstanceCount = groups[g].Count };
            for (int k = 0; k < groups[g].Count; k++) { mm.SetInstanceTransform(k, groups[g][k]); mm.SetInstanceColor(k, colors[g][k]); }
            holder.AddChild(new MultiMeshInstance3D
            {
                Multimesh = mm,
                CastShadow = lod == 0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        AddChild(holder);
        return holder;
    }
}
