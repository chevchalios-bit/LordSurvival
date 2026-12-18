using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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

    /// <summary>
    /// Bauauftrag eines Abschnitts. LP-P1 (gc1 9.12.): Aufträge samt Puffern werden wiederverwendet (Pool im Hauptfaden),
    /// der Hintergrundbau legt nach dem Aufwärmen keine Felder, Listen, Lambdas oder Tasks mehr an.
    /// Ausgabe steht in den ersten VertCount/IndexCount/FaceCount Einträgen; Godot bekommt Spans.
    /// </summary>
    private sealed class Job : IThreadPoolWorkItem
    {
        public TerrainManager Owner;
        public int Cx, Cz, Lod;
        public bool Collision, Trees, Ok, HasTrees;
        public Vector3[] Verts, Normals, Faces;
        public Color[] Colors;
        /// <summary>Waldstreu (Lord 18.12.): UV.x = Walddichte WorldGen.Forest für terrain.gdshader (Nadel-/Laubteppich unter Bäumen).</summary>
        public Vector2[] Uvs;
        public int[] Indices;
        public int VertCount, IndexCount, FaceCount;
        public readonly List<Transform3D> Pines = new(80), Broads = new(80), Stumps = new(16);
        public readonly List<(Transform3D tr, bool pine, int t)> Orte = new(70);   // Zwischenliste für PlaceTrees (ohne Belegung je Auftrag)
        public readonly List<long> PineKeys = new(80), BroadKeys = new(80);
        public void Execute()
        {
            try { Owner.BuildJob(this); } catch (Exception e) { GD.PushError(e.ToString()); }
            Owner._done.Enqueue(this);
        }
    }

    private readonly Stack<Job> _jobPool = new();
    /// <summary>Auftrag aus dem Pool (nur Hauptfaden).</summary>
    private Job RentJob(int cx, int cz, int lod, bool col, bool trees)
    {
        var j = _jobPool.Count > 0 ? _jobPool.Pop() : new Job { Owner = this };
        j.Cx = cx; j.Cz = cz; j.Lod = lod; j.Collision = col; j.Trees = trees;
        j.Ok = false; j.HasTrees = false; j.VertCount = j.IndexCount = j.FaceCount = 0;
        j.Pines.Clear(); j.Broads.Clear(); j.Stumps.Clear(); j.PineKeys.Clear(); j.BroadKeys.Clear();
        return j;
    }
    private void ReturnJob(Job j) => _jobPool.Push(j);
    public int PooledJobs => _jobPool.Count;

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
    /// <summary>Abschnitte, die bei der letzten Abtastung noch fehlten oder die falsche Stufe hatten (0 = Sichtweite fertig).</summary>
    public int LastWanted { get; private set; } = -1;
    /// <summary>Upload-Zeitbudget je Bild in µs (Spiel 1000; im Ladebild höher, LP-17).</summary>
    public ulong UploadBudgetUs = 1000;
    /// <summary>
    /// LP-17 (Leistungsprüfer 9.12., Regel R): im Ladebild die ganze Sichtweite aufbauen und hochladen, damit die ersten
    /// Spielsekunden keine Abschnitt-Uploads mehr tragen. Gibt true zurück, wenn nichts mehr fehlt.
    /// </summary>
    public bool PreloadStep(Vector3 p)
    {
        _lastScan = 0;   // jede Runde neu abtasten
        UpdateAround(p, Vector3.Zero);
        return LastWanted == 0 && _inFlight == 0 && _done.IsEmpty;
    }

    public void Init(WorldGen w, Material terrainMat, Mesh pine, Mesh broad)
    {
        _w = w; _terrainMat = terrainMat; _pineMesh = pine; _broadMesh = broad;
        _pineNear = new Mesh[] { TreeModels.Pine(1), TreeModels.Pine(2), TreeModels.Pine(3) };
        _broadNear = new Mesh[] { TreeModels.Broad(1), TreeModels.Broad(2), TreeModels.Broad(3) };
        // Stufe 5 (Code-QS R1 P1-1): Birken, Texturen und Impostor beim Welt-Start laden, nicht beim ersten Abschnitt (78 ms kalt)
        if (!LordSurvival.Env.EnvController.Aus("birken")) TreeModels.Vorwaermen();
        if (w.Land != null && w.Land.SoftRim) AddChild(BuildFarRing(w, terrainMat));
    }

    /// <summary>
    /// ab ls-gen-3.2: Fernkulisse hinter dem Weltrand bis 4 km hinaus (Lord 9.12.: wie das Vorbild, dahinter sichtbares Gelände bis zum Horizont).
    /// Ein Netz, 64-m-Raster, ohne Kollision und ohne Schatten; am Rand 1 m unter dem tiefsten Gelände der Umgebung (die Schürzen der Chunks verdecken die Fuge).
    /// Innen liegt es als Fernhülle unter dem Gelände (Bild-QS 9.12.: sonst Himmelsstreifen zwischen geladenen Chunks und Fernkulisse).
    /// </summary>
    public static double LastFarRingMs;

    public static MeshInstance3D BuildFarRing(WorldGen w, Material mat, float reach = 4096f, float step = 64f, float innerStep = 32f, float win = 32f)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var L = w.Land; float H = w.Half;
        // Fernhülle unter dem echten Gelände: Minimum im Fenster ±win − 1 m. Innen füllt sie Lücken jenseits der Chunk-Sichtweite
        // (feines Raster, kleines Fenster: Berge behalten Grate statt Kegelform), außen läuft sie von der Randhöhe in die Fernkulisse aus.
        float Hull(float x, float z, float wnd)
        {
            float cx = Math.Clamp(x, -H, H), cz = Math.Clamp(z, -H, H), m = float.MaxValue;
            float sd = 8f;
            for (float dz = -wnd; dz <= wnd; dz += sd)
                for (float dx = -wnd; dx <= wnd; dx += sd)
                    m = MathF.Min(m, w.Height(Math.Clamp(cx + dx, -H, H), Math.Clamp(cz + dz, -H, H)));
            return m - 1f;
        }
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var idx = new List<int>();
        void Grid(float o, int n, float st, Func<float, float, float> hgt, Func<float, float, bool> skipCell)
        {
            var hf = new float[(n + 1) * (n + 1)];
            System.Threading.Tasks.Parallel.For(0, n + 1, j => { for (int i = 0; i <= n; i++) hf[j * (n + 1) + i] = hgt(o + i * st, o + j * st); });
            float HF(int i, int j) => hf[Math.Clamp(j, 0, n) * (n + 1) + Math.Clamp(i, 0, n)];
            int b0 = verts.Count;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    var nr = new Vector3(HF(i - 1, j) - HF(i + 1, j), 2f * st, HF(i, j - 1) - HF(i, j + 1)).Normalized();
                    verts.Add(new Vector3(o + i * st, HF(i, j), o + j * st)); norms.Add(nr);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    if (skipCell(o + i * st, o + j * st)) continue;
                    int a = b0 + j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    idx.Add(a); idx.Add(b); idx.Add(c); idx.Add(b); idx.Add(d); idx.Add(c);
                }
        }
        // außen: 64-m-Raster bis 4 km, Zellen innerhalb der Welt ausgelassen
        Grid(-H - reach, (int)((2 * (H + reach)) / step), step,
            (x, z) => x > -H && x < H && z > -H && z < H ? Hull(x, z, win) : L.FarHeight(x, z, Hull(x, z, step)),
            (x0, z0) => x0 >= -H && x0 + step <= H && z0 >= -H && z0 + step <= H);
        // innen: feines Raster
        Grid(-H, (int)(2 * H / innerStep), innerStep, (x, z) => Hull(x, z, win), (x0, z0) => false);
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arr[(int)Mesh.ArrayType.Normal] = norms.ToArray();
        arr[(int)Mesh.ArrayType.Color] = Enumerable.Repeat(new Color(0, 0, 0, 1), verts.Count).ToArray();
        arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); mesh.SurfaceSetMaterial(0, mat);
        LastFarRingMs = sw.Elapsed.TotalMilliseconds;
        return new MeshInstance3D { Name = "Fernkulisse", Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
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
                var job = RentJob(cx, cz, 0, true, true);
                BuildJob(job);
                if (!_chunks.TryGetValue((cx, cz), out var c)) _chunks[(cx, cz)] = c = new Chunk();
                Apply(c, job);
                ReturnJob(job);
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
        LastWanted = wanted.Count;
        foreach (var wnt in wanted)
        {
            if (_inFlight >= MaxJobsInFlight) break;
            if (!_chunks.TryGetValue((wnt.cx, wnt.cz), out var c)) _chunks[(wnt.cx, wnt.cz)] = c = new Chunk();
            c.Pending = true;
            _inFlight++;
            ThreadPool.UnsafeQueueUserWorkItem(RentJob(wnt.cx, wnt.cz, wnt.lod, wnt.col, wnt.trees), false);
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
        while (uploads < MaxUploadsPerFrame && Time.GetTicksUsec() - start < UploadBudgetUs && _done.TryDequeue(out var j))
        {
            _inFlight--;
            if (!_chunks.TryGetValue((j.Cx, j.Cz), out var c)) { ReturnJob(j); continue; }
            c.Pending = false;
            if (!j.Ok) { ReturnJob(j); continue; }
            Apply(c, j);
            ReturnJob(j);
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

    /// <summary>
    /// Testhilfe (LP-P1 gc1): baut einen Abschnitt im aufrufenden Faden mit einem Pool-Auftrag.
    /// Gibt die Belegung des Baus in Byte und eine Prüfsumme über Punkte, Normalen, Farben, Indizes, Kollisionsflächen und Bäume zurück.
    /// </summary>
    public (long bytes, ulong sum, int verts, int indices) BuildForTest(int cx, int cz, int lod, bool col, bool trees)
    {
        var j = RentJob(cx, cz, lod, col, trees);
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        BuildJob(j);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - a0;
        ulong h = 1469598103934665603UL;
        void Mix(float f) { h ^= (ulong)BitConverter.SingleToUInt32Bits(f); h *= 1099511628211UL; }
        for (int i = 0; i < j.VertCount; i++)
        {
            Mix(j.Verts[i].X); Mix(j.Verts[i].Y); Mix(j.Verts[i].Z); Mix(j.Normals[i].X); Mix(j.Normals[i].Y); Mix(j.Normals[i].Z);
            Mix(j.Colors[i].R); Mix(j.Colors[i].G); Mix(j.Colors[i].B);
        }
        for (int i = 0; i < j.IndexCount; i++) { h ^= (ulong)j.Indices[i]; h *= 1099511628211UL; }
        for (int i = 0; i < j.FaceCount; i++) { Mix(j.Faces[i].X); Mix(j.Faces[i].Y); Mix(j.Faces[i].Z); }
        foreach (var t in j.Pines) Mix(t.Origin.X);
        foreach (var t in j.Broads) Mix(t.Origin.Z);
        foreach (var t in j.Stumps) Mix(t.Origin.Y);
        h ^= (ulong)(j.Pines.Count * 7 + j.Broads.Count * 131 + j.Stumps.Count * 9973 + (j.Ok ? 1 : 0));
        var res = (bytes, h, j.VertCount, j.IndexCount);
        ReturnJob(j);
        return res;
    }

    private static int EdgeVert(int side, int t, int n) => side switch
    {
        0 => t,                    // Nordrand
        1 => n * (n + 1) + t,      // Südrand
        2 => t * (n + 1),          // Westrand
        _ => t * (n + 1) + n,      // Ostrand
    };

    private void BuildJob(Job j)
    {
        int step = j.Lod == 0 ? 1 : j.Lod == 1 ? 4 : 8; // Rasterpunkte (2 m)
        int perChunk = (int)(ChunkSize / WorldGen.Cell);
        int n = perChunk / step;
        int i0 = j.Cx * perChunk, k0 = j.Cz * perChunk;
        int vcount = (n + 1) * (n + 1);
        int skirt = 4 * (n + 1);
        // Puffer auf die feinste Stufe ausgelegt, einmal je Auftrag im Pool
        int maxN = perChunk, maxV = (maxN + 1) * (maxN + 1) + 4 * (maxN + 1), maxI = maxN * maxN * 6 + 4 * maxN * 6;
        if (j.Verts == null || j.Verts.Length < vcount + skirt)
        { j.Verts = new Vector3[maxV]; j.Normals = new Vector3[maxV]; j.Colors = new Color[maxV]; j.Uvs = new Vector2[maxV]; j.Indices = new int[maxI]; }
        var verts = j.Verts; var norms = j.Normals; var cols = j.Colors; var uvs = j.Uvs; var idx = j.Indices;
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
                uvs[v] = new Vector2(_w.Forest(x, z), 0f);
            }
        int ic = 0;
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n; a++)
            {
                // offene Zellen (Schacht, gegrabener Durchbruch) nur in voller Auflösung auslassen
                if (step == 1 && _w.IsHole(i0 + a, k0 + b)) continue;
                int v0 = b * (n + 1) + a, v1 = v0 + 1, v2 = v0 + n + 1, v3 = v2 + 1;
                // Godot: Vorderseite im Uhrzeigersinn
                idx[ic++] = v0; idx[ic++] = v1; idx[ic++] = v2;
                idx[ic++] = v1; idx[ic++] = v3; idx[ic++] = v2;
            }
        int mainIdx = ic;
        // Schürzen gegen Risse zwischen Detailstufen; Vorderseite nach außen, damit Risse vom Nachbarn aus verdeckt werden
        int sv = vcount;
        int win = SkirtWin(step);
        for (int side = 0; side < 4; side++)
        {
            bool flip = side == 1 || side == 2;
            int start = sv;
            for (int t = 0; t <= n; t++)
            {
                int e = EdgeVert(side, t, n);
                // Tiefe nach Höhenspanne im Fenster der gröbsten Stufe (16 m): an steilen Bergen
                // weicht die grobe Nachbarkante weit mehr als 6 m ab (Betatest: Himmel durch den Berg).
                float lo = verts[e].Y, hi = lo;
                for (int q = Math.Max(0, t - win); q <= Math.Min(n, t + win); q++)
                { float y = verts[EdgeVert(side, q, n)].Y; if (y < lo) lo = y; if (y > hi) hi = y; }
                verts[sv] = verts[e] - new Vector3(0, SkirtDepth(hi - lo), 0); norms[sv] = norms[e]; cols[sv] = cols[e]; uvs[sv] = uvs[e]; sv++;
            }
            for (int t = 0; t < n; t++)
            {
                int e0 = EdgeVert(side, t, n), e1 = EdgeVert(side, t + 1, n), s0 = start + t, s1 = start + t + 1;
                if (!flip) { idx[ic++] = e0; idx[ic++] = s0; idx[ic++] = e1; idx[ic++] = e1; idx[ic++] = s0; idx[ic++] = s1; }
                else { idx[ic++] = e0; idx[ic++] = e1; idx[ic++] = s0; idx[ic++] = e1; idx[ic++] = s1; idx[ic++] = s0; }
            }
        }
        j.VertCount = sv; j.IndexCount = ic;

        if (j.Collision)
        {
            if (j.Faces == null) j.Faces = new Vector3[maxN * maxN * 6];
            var faces = j.Faces;
            for (int q = 0; q < mainIdx; q++) faces[q] = verts[idx[q]];
            j.FaceCount = mainIdx;
        }
        if (j.Trees) PlaceTrees(j);
        j.Ok = true;
    }

    /// <summary>Baumstandorte eines Abschnitts (vor dem Fällen), dieselbe Folge wie PlaceTrees: (Transform, Nadelbaum, Index t).
    /// Auch für Bildkameras (Main, Waldinnen-Bilder), damit sie Abstand zu Stämmen halten.</summary>
    public static void BaumOrte(WorldGen w, int cx, int cz, List<(Transform3D tr, bool pine, int t)> aus)
    {
        var r = new Rng(Rng.Mix(w.SeedHash ^ 0x7EE, (ulong)(cx * 100003L + cz)));
        float x0 = -w.Half + cx * ChunkSize, z0 = -w.Half + cz * ChunkSize;
        for (int t = 0; t < 70; t++)
        {
            float x = x0 + (float)r.Next() * ChunkSize, z = z0 + (float)r.Next() * ChunkSize;
            float forest = w.Forest(x, z);
            float pick = (float)r.Next();
            if (pick > forest * 0.85f + 0.012f) continue;
            if (w.RoadMask(x, z) > 0.02f || w.DirtMask(x, z) > 0.08f) continue;
            if (w.SettlementAt(x, z, 10f) != null) continue;
            if (w.Slope(x, z) > 0.75f) continue;
            float y = w.Height(x, z);
            if (y > 175f) continue;
            float s = r.Range(0.75f, 1.35f);
            var basis = new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(s, s * r.Range(0.9f, 1.15f), s));
            var tr = new Transform3D(basis, new Vector3(x, y - 0.15f, z));
            bool pine = y > 95f ? r.Chance(0.85) : r.Chance(0.45);
            aus.Add((tr, pine, t));
        }
    }

    private void PlaceTrees(Job j)
    {
        j.HasTrees = true;
        j.Orte.Clear();
        BaumOrte(_w, j.Cx, j.Cz, j.Orte);
        foreach (var (tr, pine, t) in j.Orte)
        {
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
        arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(j.Verts.AsSpan(0, j.VertCount));
        arrays[(int)Mesh.ArrayType.Normal] = Variant.CreateFrom(j.Normals.AsSpan(0, j.VertCount));
        arrays[(int)Mesh.ArrayType.Color] = Variant.CreateFrom(j.Colors.AsSpan(0, j.VertCount));
        arrays[(int)Mesh.ArrayType.TexUV] = Variant.CreateFrom(j.Uvs.AsSpan(0, j.VertCount));
        arrays[(int)Mesh.ArrayType.Index] = Variant.CreateFrom(j.Indices.AsSpan(0, j.IndexCount));
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _terrainMat);
        if (c.Mesh == null) { c.Mesh = new MeshInstance3D(); AddChild(c.Mesh); }
        c.Mesh.Mesh = mesh;
        c.Mesh.CastShadow = j.Lod == 0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        c.Lod = j.Lod;

        if (c.Body != null) { c.Body.QueueFree(); c.Body = null; }
        c.Collision = j.Collision;
        if (j.Collision && j.FaceCount > 0)
        {
            c.Body = new StaticBody3D();
            c.Body.SetMeta(LordSurvival.Core.SN.S("terrain"), true);
            var shape = new ConcavePolygonShape3D();
            shape.SetFaces(new ReadOnlySpan<Vector3>(j.Faces, 0, j.FaceCount));
            c.Body.AddChild(new CollisionShape3D { Shape = shape });
            if (j.HasTrees)
            {
                for (int k = 0; k < j.Pines.Count; k++) AddTrunk(c.Body, j.Pines[k], j.PineKeys[k], true);
                for (int k = 0; k < j.Broads.Count; k++) AddTrunk(c.Body, j.Broads[k], j.BroadKeys[k], false);
            }
            if (j.HasTrees)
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
        if (j.HasTrees)
        {
            var mitte = new Vector3(-_w.Half + (j.Cx + 0.5f) * ChunkSize, 0, -_w.Half + (j.Cz + 0.5f) * ChunkSize);
            c.Pines = MakeNadel(j.Pines, j.Lod, mitte);
            c.Broads = MakeLaub(j.Broads, j.Lod, mitte);
            c.TreeCount = j.Pines.Count + j.Broads.Count;
            if (j.Stumps.Count > 0 && j.Lod == 0)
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

    /// <summary>Stufe 5 Endgrafik: Laubbäume als Scan-Birken (LS_AUS=birken = alte Laubbäume, Vorher-Bild).</summary>
    public static bool BirkenAktiv => !LordSurvival.Env.EnvController.Aus("birken") && TreeModels.Birke(TreeModels.BirkenNamen[0]) != null;
    /// <summary>Bis zu diesem Abstand (Kamera – Abschnittsmitte) volle Birken, dahinter Impostor.</summary>
    public static float BirkeNahM = 140f;
    /// <summary>Fichten wechseln früher zum Impostor (Liste P 18.12.: volle Fichten bis 140 m +0,14 ms GPU, p99 +0,6 ms).
    /// LS_AUS=nadelnah = wie Birken 140 m.</summary>
    public static float NadelNahM => LordSurvival.Env.EnvController.Aus("nadelnah") ? BirkeNahM : 110f;

    /// <summary>Laubbäume eines Abschnitts: Scan-Birken (Stufe 5) oder mit LS_AUS=birken die alten Laubbäume. Test BaumScanTest.</summary>
    internal Node3D MakeLaub(List<Transform3D> list, int lod, Vector3 center)
        => BirkenAktiv ? MakeBirken(list, lod, center) : MakeTrees(_broadMesh, _broadNear, list, lod);

    /// <summary>Stufe 5b: Nadelbäume als Scan-Fichten/-Kiefern (LS_AUS=nadel = alte Fichten, Vorher-Bild).</summary>
    public static bool NadelAktiv => !LordSurvival.Env.EnvController.Aus("nadel") && TreeModels.Birke(TreeModels.NadelNamen[0]) != null;

    /// <summary>Nadelbäume eines Abschnitts: Scan-Fichte/-Kiefer (Stufe 5b) oder mit LS_AUS=nadel die alten Fichten. Test BaumScanTest.</summary>
    internal Node3D MakeNadel(List<Transform3D> list, int lod, Vector3 center)
    {
        if (!NadelAktiv) return MakeTrees(_pineMesh, _pineNear, list, lod);
        var holder = TreeModels.NadelHalter(list, lod, center, NadelNahM);
        AddChild(holder);
        return holder;
    }

    private Node3D MakeBirken(List<Transform3D> list, int lod, Vector3 center)
    {
        var holder = TreeModels.BirkenHalter(list, lod, center, BirkeNahM);
        AddChild(holder);
        return holder;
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
