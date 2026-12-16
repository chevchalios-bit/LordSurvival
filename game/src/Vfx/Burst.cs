using Godot;

namespace LordSurvival.Vfx;

/// <summary>Gemeinsame Zeichenmaterialien und Formen der vier Teilchenschichten (einmal je Spiel).</summary>
public static class BurstLayers
{
    public static Mesh ChunkMesh, PuffMesh, DropMesh, SparkMesh;
    private static bool _done;

    public static void Init()
    {
        if (_done) return;
        _done = true;
        // Brocken und Splitter: kleine, flache Quader, beleuchtet, mit Teilchenfarbe
        ChunkMesh = new BoxMesh { Size = new Vector3(0.032f, 0.012f, 0.022f), Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.9f } };
        // Staub und Nebel: weiche Billboards, beleuchtet, damit sie zur Szene passen
        PuffMesh = new QuadMesh
        {
            Size = new Vector2(1.0f, 1.0f),
            Material = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true, AlbedoTexture = VfxTextures.SoftPuff,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.PerVertex, ProximityFadeEnabled = true, ProximityFadeDistance = 0.12f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableReceiveShadows = false,
            },
        };
        // Tropfen (Blut, Wasser): längliche Billboards entlang der Flugrichtung, leicht glänzend
        DropMesh = new QuadMesh
        {
            Size = new Vector2(0.034f, 0.1f),
            Material = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true, AlbedoTexture = VfxTextures.Drop, Roughness = 0.25f, Metallic = 0f,
                Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.3f,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, BillboardKeepScale = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
        };
        // Funken: hell, unbeleuchtet, additiv
        SparkMesh = new QuadMesh
        {
            Size = new Vector2(0.02f, 0.09f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.75f, 0.35f), AlbedoTexture = VfxTextures.Spark,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, BillboardKeepScale = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
        };
    }
}

/// <summary>
/// Ein Platz im Partikel-Pool: vier Schichten (Brocken, Staub, Tropfen, Funken) mit fester Höchstmenge.
/// Jede Zündung stellt nur Anteil (AmountRatio), Farbe und Richtung neu ein; Puffer werden nie neu angelegt.
/// </summary>
public partial class Burst : Node3D
{
    public const double Life = 3.0;
    public const int MaxChunks = 24, MaxPuff = 14, MaxDrops = 64, MaxSparks = 32, MaxTrickle = 18;

    private readonly GpuParticles3D _chunks, _puff, _drops, _sparks, _trickle;
    private readonly ParticleProcessMaterial _mc, _mp, _md, _ms, _mt;

    public Burst()
    {
        TopLevel = true;
        Name = "Burst";
        _chunks = Layer(MaxChunks, 1.4f, BurstLayers.ChunkMesh, out _mc, false);
        _puff = Layer(MaxPuff, 1.7f, BurstLayers.PuffMesh, out _mp, false);
        _drops = Layer(MaxDrops, 1.0f, BurstLayers.DropMesh, out _md, true);
        _sparks = Layer(MaxSparks, 0.5f, BurstLayers.SparkMesh, out _ms, true);
        // Nachtropfen aus der Wunde: über 1,6 s verteilt, fallen fast senkrecht (dickes Blut)
        _trickle = Layer(MaxTrickle, 1.6f, BurstLayers.DropMesh, out _mt, true);
        _trickle.Explosiveness = 0f; _trickle.Randomness = 0.6f;
        _mt.Gravity = new Vector3(0, -9.8f, 0); _mt.DampingMin = 0.1f; _mt.DampingMax = 0.3f;
        _mt.ParticleFlagAlignY = true; _mt.EmissionSphereRadius = 0.06f;
        _mt.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact;

        _mc.Gravity = new Vector3(0, -9.8f, 0); _mc.DampingMin = 0.5f; _mc.DampingMax = 1.5f;
        _mc.AngularVelocityMin = -720; _mc.AngularVelocityMax = 720; _mc.ScaleMin = 0.5f; _mc.ScaleMax = 1.6f;
        _mc.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.Rigid; _mc.CollisionBounce = 0.25f; _mc.CollisionFriction = 0.6f;
        _mc.ParticleFlagRotateY = true;

        _mp.Gravity = new Vector3(0, 0.25f, 0); _mp.DampingMin = 3f; _mp.DampingMax = 5f;
        _mp.ScaleMin = 0.6f; _mp.ScaleMax = 1.4f;
        _mp.ScaleCurve = Curve(0f, 0.5f, 1f, 1.8f);
        _mp.AlphaCurve = Curve(0f, 1f, 1f, 0f);
        _mp.AngleMin = 0; _mp.AngleMax = 360;
        // Staub zieht in Schwaden statt als runde Kugel zu stehen (Wandbruch-Rückmeldung 16.12.)
        _mp.TurbulenceEnabled = true; _mp.TurbulenceNoiseStrength = 1.6f; _mp.TurbulenceNoiseScale = 2.2f; _mp.TurbulenceInfluenceMin = 0.05f; _mp.TurbulenceInfluenceMax = 0.3f; _mp.TurbulenceNoiseSpeed = new Vector3(0.2f, 0.3f, 0.2f);

        _md.Gravity = new Vector3(0, -11f, 0); _md.DampingMin = 0.6f; _md.DampingMax = 1.4f;   // zäh: bremst in der Luft, fällt schwer
        _md.ScaleMin = 0.5f; _md.ScaleMax = 1.8f;
        _md.ParticleFlagAlignY = true;
        _md.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact;

        _ms.Gravity = new Vector3(0, -6f, 0); _ms.DampingMin = 1f; _ms.DampingMax = 2f;
        _ms.ScaleMin = 0.5f; _ms.ScaleMax = 1.2f;
        _ms.ParticleFlagAlignY = true;
        _ms.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.Rigid; _ms.CollisionBounce = 0.4f;
    }

    private static CurveTexture Curve(float x0, float y0, float x1, float y1)
    {
        var c = new Curve();
        c.MaxValue = Mathf.Max(1f, Mathf.Max(y0, y1));
        c.AddPoint(new Vector2(x0, y0)); c.AddPoint(new Vector2(x1, y1));
        return new CurveTexture { Curve = c };
    }

    private GpuParticles3D Layer(int amount, float life, Mesh mesh, out ParticleProcessMaterial m, bool shadowsOff)
    {
        m = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.05f,
            Direction = new Vector3(0, 0, -1),
        };
        var p = new GpuParticles3D
        {
            Amount = amount, Lifetime = life, OneShot = true, Explosiveness = 0.92f, Randomness = 0.4f,
            Emitting = false, LocalCoords = false, ProcessMaterial = m, DrawPass1 = mesh,
            FixedFps = 0, Interpolate = true,
            VisibilityAabb = new Aabb(new Vector3(-4, -4, -4), new Vector3(8, 8, 8)),
            CastShadow = shadowsOff ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
        AddChild(p);
        return p;
    }

    /// <summary>Zündet den Ausstoß. dir = Hauptrichtung (Welt), spec = Anteile und Farben.</summary>
    public void Emit(Vector3 at, Vector3 dir, in BurstSpec spec, float amountScale)
    {
        // lokale -Z-Achse zeigt in die Ausstoßrichtung
        var up = Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up;
        Transform = new Transform3D(Basis.LookingAt(dir, up), at);
        Fire(_chunks, _mc, spec.Chunks * amountScale, spec.ChunkColor, spec.Speed * 0.8f, spec.Spread, spec.Size);
        Fire(_puff, _mp, spec.Puff * amountScale, spec.PuffColor, spec.Speed * 0.35f, spec.Spread * 1.3f, spec.Size);
        Fire(_drops, _md, spec.Drops * amountScale, spec.DropColor, spec.Speed, spec.Spread, spec.Size);
        Fire(_sparks, _ms, spec.Sparks * amountScale, new Color(1.6f, 1.1f, 0.6f), spec.Speed * 1.3f, spec.Spread, 1f);
        // Nachtropfen zeigen immer nach unten, unabhängig von der Ausstoßrichtung
        _mt.Direction = (Transform.Basis.Inverse() * Vector3.Down).Normalized();
        Fire(_trickle, _mt, spec.Trickle * amountScale, spec.DropColor, 0.4f, 12f, spec.Size);
    }

    private static void Fire(GpuParticles3D p, ParticleProcessMaterial m, float ratio, Color col, float speed, float spread, float size)
    {
        if (ratio <= 0.01f) { p.Emitting = false; return; }
        p.AmountRatio = Mathf.Clamp(ratio, 0f, 1f);
        m.Color = col;
        m.Spread = spread;
        m.InitialVelocityMin = speed * 0.45f; m.InitialVelocityMax = speed * 1.1f;
        m.ScaleMin = 0.4f * size; m.ScaleMax = 1.6f * size;
        p.Restart();
        p.Emitting = true;
    }

    public int Capacity => MaxChunks + MaxPuff + MaxDrops + MaxSparks + MaxTrickle;
}
