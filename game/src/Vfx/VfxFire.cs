using System;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// V4 Feuer und Rauch (Master v18 10f, Board M2-29 Kamin): Flammen über den Scheiten, Funken, flackerndes Flammenlicht
/// und Rauch aus dem Schornstein. Alles hängt am Knoten „Glut“ (GlutLicht) der Feuerstelle: dessen Node3D-Kinder sind nur
/// sichtbar, solange LightEnergy &gt; 0 ist, also brennt und raucht es automatisch nur, wenn Feuer ist.
///
/// Einhängepunkt (Spiel-Thread, Fireplace.Build nach dem Anlegen von „glut“):
///   VfxFire.Attach(glut, LogPos(1, gy) mit y auf Scheitmitte, chimneyTop, draws);
///   chimneyTop: fertiger Kamin = Oberkante „Schornsteinzug“ (0, 2.61, −0.1) im Pivot;
///   Blockbau = Mitte der obersten Schornsteinzelle + 1 Zelle, relativ zum Pivot; draws aus Fireplace.Draft(…).
/// Kosten (lavapipe gemessen, PC folgt): 4 Flammenkarten + 14 Funken + 64 Rauchpartikel, zwei Lichter ohne Schatten.
/// Sichtweite: Flammen/Funken 45 m, Rauch 160 m (Rauch über Dächern zeigt bewohnte Häuser, Kap. 01d).
/// </summary>
public static class VfxFire
{
    private static ShaderMaterial _flameMat, _flameTopMat, _smokeMat;
    // LP-5 (Leistungsprüfer): Parameternamen einmal als StringName anlegen statt je Aufruf aus einem String umwandeln
    private static readonly StringName PBaseY = "base_y", PTop = "top";
    private static StandardMaterial3D _sparkMat;

    /// <summary>Flammen, Funken und Flammenlicht über dem Glutbett, Rauch am Schornsteinkopf. Positionen im Elternraum von glut (Pivot).</summary>
    public static Node3D Attach(Node3D glut, Vector3 logCenter, Vector3? chimneyTop, bool draws, float width = 0.42f)
    {
        var root = new Node3D { Name = "VfxFeuer" };
        glut.AddChild(root);
        root.Position = -glut.Position;   // ab hier Koordinaten wie im Pivot
        root.AddChild(Flames(logCenter, width, 0.55f));
        root.AddChild(Sparks(logCenter + new Vector3(0, 0.08f, 0), width));
        root.AddChild(new FlameLight { Name = "Flammenlicht", Position = logCenter + new Vector3(0, 0.22f, 0.12f) });
        // Feuerschein vor der Öffnung: ersetzt das Streulicht von Herdplatte/Boden, damit Front, Sims-Unterseite und Herdplatte
        // nachts nicht schwarz bleiben (Bild-QS P1). Richtung Raum = +Z des Pivots (Öffnung des fertigen Kamins).
        root.AddChild(new FlameLight(0.32f, 3.2f) { Name = "Feuerschein", Position = logCenter + new Vector3(0, 0.3f, 0.6f) });
        if (chimneyTop is Vector3 top && draws)
        {
            var sm = ChimneySmoke(top, new Vector2(0.34f, 0.22f));
            root.AddChild(sm);
            sm.SetInstanceShaderParameter(PBaseY, sm.GlobalPosition.Y);   // Pivot steht beim Bau schon, sonst Spiel-Thread nach dem Platzieren neu setzen
        }
        return root;
    }

    /// <summary>Drei Flammenkarten (drehen sich um die Hochachse zur Kamera, versetzt mit eigenem Rauschen) und eine
    /// Draufsicht-Karte für steilen Blick von oben; Unterkante auf den Scheiten.</summary>
    public static Node3D Flames(Vector3 baseCenter, float width, float height)
    {
        var sh = GD.Load<Shader>("res://shaders/vfx_fire.gdshader");
        _flameMat ??= new ShaderMaterial { Shader = sh };
        if (_flameTopMat == null) { _flameTopMat = new ShaderMaterial { Shader = sh }; _flameTopMat.SetShaderParameter(PTop, 1f); }
        var n = new Node3D { Name = "Flammen", Position = baseCenter };
        var quad = new QuadMesh { Size = new Vector2(width, height), CenterOffset = new Vector3(0, height * 0.5f - 0.03f, 0) };
        for (int k = 0; k < 3; k++)
            n.AddChild(new MeshInstance3D
            {
                Mesh = quad, MaterialOverride = _flameMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3((k - 1) * width * 0.16f, 0, (k - 1) * 0.04f),
                VisibilityRangeEnd = 45f, VisibilityRangeEndMargin = 5f, ExtraCullMargin = height,
            });
        n.AddChild(new MeshInstance3D
        {
            Name = "Draufsicht", Mesh = new QuadMesh { Size = new Vector2(width * 0.95f, width * 0.95f) }, MaterialOverride = _flameTopMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, 0.1f, 0),
            VisibilityRangeEnd = 45f, VisibilityRangeEndMargin = 5f, ExtraCullMargin = width,
        });
        return n;
    }

    /// <summary>Wenige Funken, die aus der Glut steigen und verglühen.</summary>
    public static GpuParticles3D Sparks(Vector3 at, float width)
    {
        _sparkMat ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
            AlbedoColor = new Color(1f, 0.55f, 0.15f), DisableReceiveShadows = true,
        };
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(width * 0.35f, 0.02f, 0.1f),
            Direction = new Vector3(0, 1, 0), Spread = 18f, InitialVelocityMin = 0.5f, InitialVelocityMax = 1.3f,
            Gravity = new Vector3(0, 0.35f, 0), DampingMin = 0.4f, DampingMax = 0.9f,
            TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.6f, TurbulenceNoiseScale = 1.5f,
            ScaleMin = 0.6f, ScaleMax = 1.2f,
            ColorRamp = new GradientTexture1D { Gradient = new Gradient { Offsets = new[] { 0f, 0.5f, 1f }, Colors = new[] { new Color(3f, 1.6f, 0.5f, 1), new Color(1.6f, 0.4f, 0.08f, 1), new Color(0.3f, 0.03f, 0f, 0) } } },
        };
        return new GpuParticles3D
        {
            Name = "Funken", Position = at, Amount = 14, Lifetime = 1.3, Randomness = 0.6f,
            ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = new Vector2(0.008f, 0.008f), Material = _sparkMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-0.5f, -0.1f, -0.5f), new Vector3(1f, 1.6f, 1f)),
            VisibilityRangeEnd = 45f,
        };
    }

    /// <summary>Rauchfahne am Schornsteinkopf: steigt, weitet sich, treibt mit dem Wind ab und löst sich auf.</summary>
    public static GpuParticles3D ChimneySmoke(Vector3 top, Vector2 opening, float strength = 1f)
    {
        _smokeMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vfx_smoke.gdshader") };
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(opening.X * 0.4f, 0.02f, opening.Y * 0.4f),
            Direction = new Vector3(0, 1, 0), Spread = 8f, InitialVelocityMin = 0.7f, InitialVelocityMax = 1.0f,
            Gravity = new Vector3(0.32f, 0.05f, 0.12f),   // Auftrieb lässt nach, Wind trägt ab (VfxSettings-Wind folgt mit dem Wetter)
            DampingMin = 0.08f, DampingMax = 0.15f,
            TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.35f, TurbulenceNoiseScale = 2.5f, TurbulenceInfluenceMin = 0.05f, TurbulenceInfluenceMax = 0.12f,
            AngleMin = -180f, AngleMax = 180f, AngularVelocityMin = -12f, AngularVelocityMax = 12f,
            ScaleMin = 0.8f, ScaleMax = 1.2f,
            ScaleCurve = new CurveTexture { Curve = Curve(0.22f, 1.5f, 3.0f) },
            ColorRamp = new GradientTexture1D { Gradient = new Gradient { Offsets = new[] { 0f, 0.16f, 0.45f, 1f }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.55f * strength), new Color(1, 1, 1, 0.38f * strength), new Color(1, 1, 1, 0) } } },
        };
        return new GpuParticles3D
        {
            Name = "Schornsteinrauch", Position = top, Amount = 64, Lifetime = 7.0, Preprocess = 7.0, Randomness = 0.4f,
            ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = new Vector2(0.6f, 0.6f), Material = _smokeMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-2f, -0.5f, -2f), new Vector3(8f, 9f, 6f)),
            VisibilityRangeEnd = 160f, VisibilityRangeEndMargin = 15f,
        };
    }

    private static Curve Curve(float a, float b, float c)
    {
        var cv = new Curve { MaxValue = 3f };
        cv.AddPoint(new Vector2(0f, a)); cv.AddPoint(new Vector2(0.4f, b)); cv.AddPoint(new Vector2(1f, c));
        return cv;
    }
}

/// <summary>Flackerndes Flammenlicht: warm, ohne Schatten, kurze Reichweite; an, solange das Eltern-Glutlicht an ist (Sichtbarkeit).</summary>
public partial class FlameLight : OmniLight3D
{
    private float _t, _seed, _base;
    public FlameLight() : this(0.9f, 4.5f) { }
    public FlameLight(float energy, float range)
    {
        _base = energy;
        LightColor = new Color(1f, 0.55f, 0.22f); LightEnergy = energy; OmniRange = range; OmniAttenuation = 1.6f; ShadowEnabled = false;
        DistanceFadeEnabled = true; DistanceFadeBegin = 30f; DistanceFadeLength = 10f;
        _seed = (float)GD.RandRange(0.0, 100.0);
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _t += (float)delta;
        float f = 0.5f * MathF.Sin(_t * 11.3f + _seed) + 0.3f * MathF.Sin(_t * 23.7f + _seed * 2f) + 0.2f * MathF.Sin(_t * 5.1f);
        LightEnergy = _base * (1f + f * 0.24f);
    }
}
