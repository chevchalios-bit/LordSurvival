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
    public float CollisionDistance = 150f;
    public float TreeDistance = 480f;
    public int MaxUploadsPerFrame = 3;
    public int MaxJobsInFlight = 6;

    private WorldGen _w;
    private Material _terrainMat;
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
    }

    private readonly List<(float pri, int cx, int cz, int lod, bool col, bool trees)> _wanted = new(256);
    private readonly List<(int, int)> _remove = new(64);
    private static readonly Comparison<(float pri, int cx, int cz, int lod, bool col, bool trees)> ByPri = (a, b) => a.pri.CompareTo(b.pri);

    private void Scan(Vector3 p, Vector3 velocity)
    {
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
                int lod = d < NearLodDistance ? 0 : d < 800 ? 1 : 2;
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

    /// <summary>Schürzentiefe: 6 m plus Höhenspanne entlang der Kante (Risse zwischen Detailstufen).</summary>
    public static float SkirtDepth(float span) => 6f + span;
    /// <summary>Fenster in Rasterpunkten, das ein Feld der gröbsten Stufe (8 Punkte) abdeckt.</summary>
    /// <summary>
    /// Normale eines Geländepunkts passend zur Detailstufe: Höhenunterschied über ±step Zellen statt ±1.
    /// Sonst zeigt eine grobe Stufe die 2-m-Normalen einzelner Punkte am Steilhang, und die Felsmischung nach Steigung
    /// springt von Ecke zu Ecke (Bau/Welt-QS 8.12. „Sägezahn am Küsten-Steilhang“). Stufe 1 bleibt unverändert.
    /// </summary>
    public static Vector3 LodNormal(float hl, float hr, float hd, float hu, int step)
        => new Vector3(hl - hr, 2f * Math.Max(1, step) * WorldGen.Cell, hd - hu).Normalized();

    /// <summary>Testhilfe: wie oben, Höhen aus einer Funktion (im Chunk-Bau ohne Delegat, keine Speicheranforderung je Punkt).</summary>
    public static Vector3 LodNormal(Func<int, int, float> h, int gi, int gk, int step)
    {
        int s = Math.Max(1, step);
        return LodNormal(h(gi - s, gk), h(gi + s, gk), h(gi, gk - s), h(gi, gk + s), s);
    }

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
                verts[v] = new Vector3(x, _w.HeightAtIndex(gi, gk), z);
                { int s = Math.Max(1, step);
                  norms[v] = LodNormal(_w.HeightAtIndex(gi - s, gk), _w.HeightAtIndex(gi + s, gk), _w.HeightAtIndex(gi, gk - s), _w.HeightAtIndex(gi, gk + s), s); }
                cols[v] = new Color(_w.DirtMaskAtIndex(gi, gk), _w.RoadMaskAtIndex(gi, gk), _w.WearAtIndex(gi, gk), 1);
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
