using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Wasser aus beschädigten Hydranten (Marker im GLB: `wasser_austritt` = zerstört, kräftiger Bogenstrahl; `wasser_tropfen` = beschädigt, Tropfen und Rieseln).
/// Kein Fluid-Sim: ein Schlauchnetz auf der Wurfparabel (Shader vfx_wasser_strahl), Gischt aus gepoolten GPU-Partikeln, Schaumring, Ringwellen und
/// ein wachsender nasser Fleck (Shader vfx_wasser_pfuetze). Alles liegt in festen Pools; nur Marker innerhalb von WaterDistance (Standard 40 m) bekommen
/// einen Platz, ab MaxStrong/MaxLight Plätzen die nächsten. Zum Abschalten: VfxSettings.WaterLeaks = false oder VfxWasser.Enabled = false.
/// Markererkennung: Knotenname beginnt mit „wasser_austritt“ / „wasser_tropfen“ oder die GLB-extras (Meta „extras“) nennen den Schlüssel. Strahlrichtung:
/// extras „richtung“ (x,y,z, Welt am Marker) oder sonst die Vorwärtsachse des Markers (−Z in Godot).
/// </summary>
public partial class VfxWasser : Node3D
{
    public const int KindNone = 0, KindLight = 1, KindStrong = 2;
    public static bool Enabled = true;
    public const float Gravity = 9.81f;

    /// <summary>Markerart aus Knotenname und GLB-extras (Schlüssel und Werte als Text). Rein, ohne Szenenbaum, für Tests.</summary>
    public static int Classify(string name, IEnumerable<string> extras = null)
    {
        int k = FromText(name);
        if (k == KindNone && extras != null) foreach (var e in extras) { k = FromText(e); if (k != KindNone) break; }
        return k;
    }
    private static int FromText(string s)
    {
        if (string.IsNullOrEmpty(s)) return KindNone;
        if (s.StartsWith("wasser_austritt", StringComparison.OrdinalIgnoreCase)) return KindStrong;
        if (s.StartsWith("wasser_tropfen", StringComparison.OrdinalIgnoreCase)) return KindLight;
        return KindNone;
    }

    /// <summary>Flugzeit bis der Strahl die Höhe groundY erreicht (positive Lösung von y0 + vy t − g t²/2 = groundY). 0, wenn der Marker schon am Boden ist.</summary>
    public static float FlightTime(float y0, float vy, float groundY, float g = Gravity)
    {
        float h = y0 - groundY;
        float disc = vy * vy + 2f * g * h;
        if (disc < 0f) return 0f;
        float t = (vy + MathF.Sqrt(disc)) / g;
        return MathF.Max(0f, t);
    }

    /// <summary>Welche Marker (Abstand² je Marker, Art) bekommen einen Platz? Nächste zuerst, getrennt je Art; schreibt true in take[i].</summary>
    public static int Assign(float[] dist2, int[] kind, int count, float maxDist, int maxStrong, int maxLight, bool[] take)
    {
        int taken = 0, ns = 0, nl = 0;
        for (int i = 0; i < count; i++) take[i] = false;
        float lim = maxDist * maxDist;
        while (true)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (take[i] || dist2[i] > lim || dist2[i] >= bd) continue;
                if (kind[i] == KindStrong ? ns >= maxStrong : nl >= maxLight) continue;
                best = i; bd = dist2[i];
            }
            if (best < 0) break;
            take[best] = true; taken++;
            if (kind[best] == KindStrong) ns++; else nl++;
        }
        return taken;
    }

    // ------------------------------------------------------------------ Laufzeit

    private sealed class Marker { public Node3D Node; public int Kind; public int Slot = -1; }

    private readonly VfxSettings _cfg;
    private readonly List<Marker> _markers = new();
    private Fx[] _strong, _light;
    private float[] _d2 = Array.Empty<float>(); private int[] _kinds = Array.Empty<int>(); private bool[] _take = Array.Empty<bool>();
    private double _tick, _now;
    private static ShaderMaterial _jetMat, _poolMat, _foamMat;

    public int MarkerCount => _markers.Count;
    public int ActiveCount { get { int c = 0; foreach (var m in _markers) if (m.Slot >= 0) c++; return c; } }

    public VfxWasser(VfxSettings cfg) { _cfg = cfg ?? new VfxSettings(); Name = "VfxWasser"; }

    public override void _Ready()
    {
        Build();
        GetTree().NodeAdded += OnNodeAdded;
        foreach (var n in GetTree().Root.FindChildren("wasser_*", "Node3D", true, false)) OnNodeAdded(n);   // schon vorhandene Marker
    }
    public override void _ExitTree() { if (GetTree() != null) GetTree().NodeAdded -= OnNodeAdded; }

    /// <summary>Legt beide Pools an (einmal). Auch ohne Szenenbaum aufrufbar (Tests).</summary>
    public void Build()
    {
        if (_strong != null) return;
        VfxTextures.Init(); BurstLayers.Init();
        _jetMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vfx_wasser_strahl.gdshader") };
        _poolMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vfx_wasser_pfuetze.gdshader") };
        _foamMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vfx_smoke.gdshader") };
        _foamMat.SetShaderParameter("smoke_color", new Color(0.93f, 0.96f, 0.98f));
        _foamMat.SetShaderParameter("density", 0.8f);
        _strong = new Fx[_cfg.WaterMaxStrong]; _light = new Fx[_cfg.WaterMaxLight];
        for (int i = 0; i < _strong.Length; i++) { _strong[i] = new Fx(true, _cfg, _jetMat, _poolMat, _foamMat); AddChild(_strong[i]); }
        for (int i = 0; i < _light.Length; i++) { _light[i] = new Fx(false, _cfg, _jetMat, _poolMat, _foamMat); AddChild(_light[i]); }
    }

    private void OnNodeAdded(Node n)
    {
        if (n is not Node3D n3 || n.Name.ToString().Length < 14) return;
        List<string> ex = null;
        string nm = n.Name;
        int k = Classify(nm);
        if (k == KindNone && n.HasMeta("extras") && n.GetMeta("extras").Obj is Godot.Collections.Dictionary d)
        {
            ex = new List<string>();
            foreach (var key in d.Keys) { ex.Add(key.AsString()); ex.Add(d[key].AsString()); }
            k = Classify(nm, ex);
        }
        if (k != KindNone) Register(n3, k);
    }

    public void Register(Node3D node, int kind)
    {
        foreach (var m in _markers) if (m.Node == node) return;
        var mk = new Marker { Node = node, Kind = kind };
        _markers.Add(mk);
        node.TreeExiting += () => Unregister(mk);
        EnsureArrays();
    }

    private void Unregister(Marker m)
    {
        Release(m);
        _markers.Remove(m);
    }

    private void EnsureArrays()
    {
        if (_d2.Length >= _markers.Count) return;
        int n = Math.Max(16, _markers.Count * 2);
        _d2 = new float[n]; _kinds = new int[n]; _take = new bool[n];
    }

    public override void _Process(double delta)
    {
        _now += delta;
        _tick -= delta;
        if (_tick > 0) return;
        _tick = 0.25;
        Update();
    }

    /// <summary>Alle 0,25 s: Abstände prüfen, Plätze neu vergeben (kein Speicher je Bild).</summary>
    public void Update(Vector3? eye = null)
    {
        if (_strong == null) return;
        if (!Enabled || !_cfg.WaterLeaks) { foreach (var m in _markers) Release(m); return; }
        Vector3 cam;
        if (eye.HasValue) cam = eye.Value;
        else { var c = GetViewport()?.GetCamera3D(); if (c == null) return; cam = c.GlobalPosition; }
        int n = _markers.Count;
        for (int i = 0; i < n; i++)
        {
            var m = _markers[i];
            _d2[i] = m.Node.IsInsideTree() ? cam.DistanceSquaredTo(m.Node.GlobalPosition) : float.MaxValue;
            _kinds[i] = m.Kind;
        }
        // Hysterese: bereits aktive Marker dürfen 5 m weiter weg bleiben
        for (int i = 0; i < n; i++) if (_markers[i].Slot >= 0) { float r = MathF.Max(0f, MathF.Sqrt(_d2[i]) - 5f); _d2[i] = r * r; }
        Assign(_d2, _kinds, n, _cfg.WaterDistance, _strong.Length, _light.Length, _take);
        for (int i = 0; i < n; i++) if (!_take[i] && _markers[i].Slot >= 0) Release(_markers[i]);
        for (int i = 0; i < n; i++) if (_take[i] && _markers[i].Slot < 0) Acquire(_markers[i]);
    }

    private void Acquire(Marker m)
    {
        var pool = m.Kind == KindStrong ? _strong : _light;
        for (int i = 0; i < pool.Length; i++)
            if (!pool[i].Busy) { pool[i].Start(m.Node, GetWorld3D()?.DirectSpaceState); m.Slot = i; return; }
    }

    private void Release(Marker m)
    {
        if (m.Slot < 0) return;
        (m.Kind == KindStrong ? _strong : _light)[m.Slot].Stop();
        m.Slot = -1;
    }

    // ------------------------------------------------------------------ ein Effektplatz

    /// <summary>Strahl (oder Rieseln), Tropfen im Flug, Gischt, Schaum und nasser Fleck eines Markers. Knoten stehen fest, nur Werte wechseln.</summary>
    private sealed partial class Fx : Node3D
    {
        private readonly bool _strong;
        private readonly MeshInstance3D _jet, _pool;
        private readonly GpuParticles3D _flight, _spray, _foam;
        private readonly ParticleProcessMaterial _pf, _ps;
        private readonly ParticleProcessMaterial _pfoam;
        private double _t0;
        public bool Busy { get; private set; }

        public Fx(bool strong, VfxSettings cfg, ShaderMaterial jetMat, ShaderMaterial poolMat, ShaderMaterial foamMat)
        {
            _strong = strong; TopLevel = true; Visible = false; Name = strong ? "Strahl" : "Tropfen";
            float far = cfg.WaterDistance;
            _jet = new MeshInstance3D { Mesh = JetMesh(strong ? 18 : 10, strong ? 8 : 5), MaterialOverride = jetMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 12f, VisibilityRangeEnd = far + 8f };
            AddChild(_jet);
            _pool = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(2f, 2f) }, MaterialOverride = poolMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = far + 8f };
            AddChild(_pool);
            float sc = cfg.AmountScale;
            // Tropfen, die dem Strahl folgen (gleiche Wurfparabel) bzw. beim Rieseln einzeln fallen
            _pf = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = strong ? 0.03f : 0.01f,
                Spread = strong ? 5f : 25f, Gravity = new Vector3(0, -Gravity, 0), ScaleMin = strong ? 0.12f : 0.25f, ScaleMax = strong ? 0.45f : 0.55f,
                Color = new Color(0.95f, 0.97f, 1f, 0.85f), ParticleFlagAlignY = true,
            };
            _flight = Particles("Flug", strong ? Math.Max(8, (int)(70 * sc)) : Math.Max(3, (int)(10 * sc)), 1.0, BurstLayers.DropMesh, _pf, 0.2f);
            // Gischt am Aufprall
            _ps = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = 0.18f, EmissionRingInnerRadius = 0.05f, EmissionRingHeight = 0.02f,
                Direction = Vector3.Up, Spread = 55f, InitialVelocityMin = strong ? 1.2f : 0.4f, InitialVelocityMax = strong ? 3.4f : 1.0f,
                Gravity = new Vector3(0, -Gravity, 0), ScaleMin = 0.15f, ScaleMax = 0.6f, Color = new Color(0.95f, 0.97f, 1f, 0.85f), ParticleFlagAlignY = true,
            };
            _spray = Particles("Gischt", strong ? Math.Max(10, (int)(56 * sc)) : Math.Max(3, (int)(8 * sc)), strong ? 0.8 : 0.5, BurstLayers.DropMesh, _ps, 0.4f);
            // Schaumnebel
            _pfoam = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = 0.22f, EmissionRingInnerRadius = 0.0f, EmissionRingHeight = 0.02f,
                Direction = Vector3.Up, Spread = 40f, InitialVelocityMin = 0.2f, InitialVelocityMax = 0.7f, Gravity = new Vector3(0, 0.2f, 0), DampingMin = 1f, DampingMax = 2f,
                ScaleMin = 0.5f, ScaleMax = 1.0f, AngleMin = 0, AngleMax = 360,
                ScaleCurve = new CurveTexture { Curve = Ramp(0.4f, 1.3f) }, AlphaCurve = new CurveTexture { Curve = Ramp(1f, 0f) },
            };
            _foam = Particles("Schaum", strong ? Math.Max(6, (int)(18 * sc)) : 0, 1.3, new QuadMesh { Size = new Vector2(0.55f, 0.55f), Material = foamMat }, _pfoam, 0.6f);
            if (!strong) _foam.Visible = false;
        }

        private GpuParticles3D Particles(string name, int amount, double life, Mesh mesh, ParticleProcessMaterial pm, float aabb)
        {
            var p = new GpuParticles3D
            {
                Name = name, Amount = Math.Max(1, amount), Lifetime = life, Randomness = 0.5f, Emitting = false, ProcessMaterial = pm, DrawPass1 = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-8, -8, -8), new Vector3(16, 16, 16)),
                Explosiveness = 0f, FixedFps = 0,
            };
            AddChild(p);
            return p;
        }

        private static Curve Ramp(float a, float b) { var c = new Curve { MaxValue = 2f }; c.AddPoint(new Vector2(0, a)); c.AddPoint(new Vector2(1, b)); return c; }

        /// <summary>Schlauch: Winkel (UV.x 0..1) × Länge (UV.y 0..1); die Form entsteht im Shader auf der Wurfparabel.</summary>
        private static ArrayMesh JetMesh(int along, int around)
        {
            var verts = new Vector3[(along + 1) * (around + 1)]; var uv = new Vector2[verts.Length]; var norm = new Vector3[verts.Length];
            var idx = new int[along * around * 6];
            for (int i = 0; i <= along; i++)
                for (int j = 0; j <= around; j++) { int v = i * (around + 1) + j; uv[v] = new Vector2(j / (float)around, i / (float)along); norm[v] = Vector3.Up; }
            int k = 0;
            for (int i = 0; i < along; i++)
                for (int j = 0; j < around; j++)
                {
                    int a = i * (around + 1) + j, b = a + 1, c = a + around + 1, d = c + 1;
                    idx[k++] = a; idx[k++] = c; idx[k++] = b; idx[k++] = b; idx[k++] = c; idx[k++] = d;
                }
            var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = verts; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Normal] = norm; arr[(int)Mesh.ArrayType.Index] = idx;
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            m.CustomAabb = new Aabb(new Vector3(-12, -12, -12), new Vector3(24, 24, 24));
            return m;
        }

        public void Start(Node3D marker, PhysicsDirectSpaceState3D space)
        {
            var o = marker.GlobalPosition;
            Vector3 dir = Direction(marker);
            float speed = _strong ? 5.2f : 0.35f;
            if (!_strong) dir = (dir * 0.4f + Vector3.Down).Normalized();   // Tropfen: aus der Öffnung nach unten laufen lassen
            float gy = o.Y - 0.8f;
            if (space != null)
            {
                var q = PhysicsRayQueryParameters3D.Create(o + Vector3.Up * 0.3f, o + Vector3.Down * 30f);
                var r = space.IntersectRay(q);
                if (r.Count > 0) gy = ((Vector3)r["position"]).Y;
            }
            float tEnd = Math.Clamp(FlightTime(o.Y, dir.Y * speed, gy), 0.12f, 3f);
            Vector3 land = o + dir * speed * tEnd; land.Y = gy;
            GlobalPosition = o;
            Transform = new Transform3D(Basis.Identity, o);
            _jet.SetInstanceShaderParameter("jet_dir", dir);
            _jet.SetInstanceShaderParameter("speed", speed);
            _jet.SetInstanceShaderParameter("t_end", tEnd);
            _jet.SetInstanceShaderParameter("radius0", _strong ? 0.045f : 0.007f);
            _jet.SetInstanceShaderParameter("seed", (float)(GD.Randf() * 20.0));
            _pool.GlobalTransform = new Transform3D(Basis.Identity, land + Vector3.Up * 0.012f);
            _pool.SetInstanceShaderParameter("strong", _strong ? 1f : 0f);
            _pool.SetInstanceShaderParameter("seed", (float)(GD.Randf() * 20.0));
            _pool.SetInstanceShaderParameter("grow", _strong ? 0.55f : 0.35f);
            _pool.Scale = _strong ? Vector3.One : new Vector3(0.45f, 1f, 0.45f);
            // Partikel: Flug entlang des Strahls (Quelle am Marker), Gischt am Aufprallpunkt
            _flight.Position = Vector3.Zero; _flight.Lifetime = tEnd;
            _pf.Direction = dir; _pf.InitialVelocityMin = speed * 0.92f; _pf.InitialVelocityMax = speed * 1.05f;
            _spray.GlobalPosition = land + Vector3.Up * 0.03f; _foam.GlobalPosition = land + Vector3.Up * 0.03f;
            _flight.Emitting = true; _spray.Emitting = true; if (_strong) _foam.Emitting = true;
            _flight.Restart(); _spray.Restart(); if (_strong) _foam.Restart();
            _t0 = Time.GetTicksMsec() / 1000.0;
            Visible = true; Busy = true;
        }

        public void Stop()
        {
            _flight.Emitting = false; _spray.Emitting = false; _foam.Emitting = false;
            Visible = false; Busy = false;
        }

        private static Vector3 Direction(Node3D m)
        {
            if (m.HasMeta("extras") && m.GetMeta("extras").Obj is Godot.Collections.Dictionary d && d.ContainsKey("richtung"))
            {
                var s = d["richtung"].AsString().Trim('[', ']', '(', ')').Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (s.Length == 3 && float.TryParse(s[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)
                    && float.TryParse(s[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)
                    && float.TryParse(s[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z))
                { var v = new Vector3(x, y, z); if (v.LengthSquared() > 1e-6f) return v.Normalized(); }
            }
            var f = -m.GlobalBasis.Z;
            return f.LengthSquared() > 1e-6f ? f.Normalized() : Vector3.Up;
        }
    }
}
