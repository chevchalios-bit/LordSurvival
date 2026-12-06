using System;
using System.IO;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vorschau-Szene Wasser (Optik T7, assets/materials/wasser_vorschau.tscn), unabhängig von Main:
/// Weiher mit flachem Ufer und Steinen, ein Fluss mit Strömung (UV2), eine Figur, die durch den Weiher watet
/// (Bug- und Heckwelle über WaterSim.Koerper) und ein Steinwurf (WaterSim.Stoss). Bilder nach tests/results/bilder/wasser/.
/// Start (Cloud): VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24"
///   godot --rendering-driver vulkan --fixed-fps 60 --path game res://assets/materials/wasser_vorschau.tscn
/// </summary>
public partial class WasserVorschau : Node3D
{
    private Camera3D _cam;
    private string _out;
    private WaterSim _sim;
    private MeshInstance3D _walker;
    private DirectionalLight3D _sun;
    private int _frame, _shot;
    private const float Level = 0f;
    private const float PondR = 11f;
    private static readonly Vector2 PondC = new(0, 0);
    private const float RiverZ = 22f, RiverW = 6f;

    // Name, Bild-Nr. (Warten in Bildern), Kamera, Blickpunkt, Sonnenhöhe
    private readonly (string name, int at, Vector3 eye, Vector3 look, float sunPitch)[] _shots =
    {
        ("weiher", 200, new Vector3(-13f, 2.2f, -9f), new Vector3(2f, -0.5f, 2f), -40f),
        ("watend", 320, new Vector3(-4f, 1.7f, -6.5f), new Vector3(1f, -0.4f, 0.5f), -40f),
        ("steinwurf", 400, new Vector3(5f, 2.4f, -7f), new Vector3(3f, -0.3f, 3f), -40f),
        ("ufer_kaustik", 460, new Vector3(9.5f, 1.1f, -3.5f), new Vector3(7.5f, -0.6f, 0.5f), -55f),
        ("fluss", 520, new Vector3(-8f, 3.0f, RiverZ - 7f), new Vector3(4f, -0.5f, RiverZ), -40f),
        ("abend", 580, new Vector3(-13f, 2.2f, -9f), new Vector3(2f, -0.5f, 2f), -9f),
    };

    public override void _Ready()
    {
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "wasser"));
        Directory.CreateDirectory(_out);
        GetWindow().Size = new Vector2I(1600, 900);

        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.30f, 0.45f, 0.70f), SkyHorizonColor = new Color(0.66f, 0.72f, 0.78f), GroundHorizonColor = new Color(0.45f, 0.43f, 0.40f), GroundBottomColor = new Color(0.2f, 0.19f, 0.17f) } };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f,
            SsaoEnabled = true, SsrEnabled = true, SsrMaxSteps = 48,
        };
        AddChild(new WorldEnvironment { Environment = env });
        _sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.6f, LightColor = new Color(1f, 0.96f, 0.9f), DirectionalShadowMaxDistance = 80f };
        _sun.RotationDegrees = new Vector3(-40f, 150f, 0f);
        AddChild(_sun);

        _sim = new WaterSim();
        AddChild(_sim);

        // Gelände: Mulde für den Weiher, Rinne für den Fluss, sonst flache Wiese (Farbe nach Höhe: Schlamm, Sand, Gras)
        AddChild(new MeshInstance3D { Mesh = Gelaende(), CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
        // Steine im Weiher und im Fluss (Schaum an Hindernissen)
        var stone = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.35f, 0.33f), Roughness = 0.85f };
        foreach (var (p, r) in new[] { (new Vector3(4.5f, -0.35f, 2.5f), 0.7f), (new Vector3(-2.5f, -0.6f, 5.5f), 0.9f), (new Vector3(2f, -0.2f, RiverZ + 1f), 0.6f), (new Vector3(-3f, -0.3f, RiverZ - 1.2f), 0.5f) })
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = r * 1.4f, Material = stone }, Position = p });

        // Wasser: Weiher als feines Netz (0,25 m), Fluss als Band mit Strömung in UV2
        var water = Art.Water;
        var pond = new MeshInstance3D { Mesh = WasserNetz(-PondR - 1.5f, PondR + 1.5f, -PondR - 1.5f, PondR + 1.5f, 0.25f, false), MaterialOverride = water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        pond.SetInstanceShaderParameter("depth", 1.8f);
        AddChild(pond);
        var river = new MeshInstance3D { Mesh = WasserNetz(-30f, 30f, RiverZ - RiverW / 2 - 0.8f, RiverZ + RiverW / 2 + 0.8f, 0.5f, true), MaterialOverride = water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        river.SetInstanceShaderParameter("depth", 1.2f);
        AddChild(river);

        _walker = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.8f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.30f, 0.26f), Roughness = 0.9f } } };
        AddChild(_walker);
        _cam = new Camera3D { Fov = 65f, Current = true };
        AddChild(_cam);
        SetShot(0);
    }

    private static float GroundY(float x, float z)
    {
        float d = new Vector2(x, z).DistanceTo(PondC) / PondR;
        float pond = d < 1.15f ? -1.8f * (1f - MathF.Pow(MathF.Min(d, 1f), 2.2f)) + 0.25f * Math.Clamp((d - 0.9f) / 0.25f, 0, 1) : 0.25f;
        float rd = MathF.Abs(z - RiverZ) / (RiverW / 2);
        float river = rd < 1.3f ? -1.2f * (1f - MathF.Min(rd, 1f) * MathF.Min(rd, 1f)) + 0.25f * Math.Clamp((rd - 0.9f) / 0.4f, 0, 1) : 0.25f;
        float h = MathF.Min(pond, river);
        h += 0.05f * MathF.Sin(x * 1.7f) * MathF.Cos(z * 1.3f) + 0.03f * MathF.Sin(x * 4.1f + z * 3.3f);
        return h + Level;
    }

    private static Mesh Gelaende()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const float step = 0.5f; const int n = 120;   // 60 × 60 m
        Vector3 P(int i, int j) { float x = -30 + i * step, z = -20 + j * step; return new Vector3(x, GroundY(x, z), z); }
        Color C(float y)
        {
            var mud = new Color(0.20f, 0.17f, 0.12f); var sand = new Color(0.42f, 0.37f, 0.27f); var grass = new Color(0.20f, 0.27f, 0.10f);
            return y < -0.25f ? mud : y < 0.15f ? mud.Lerp(sand, (y + 0.25f) / 0.4f) : sand.Lerp(grass, Math.Clamp((y - 0.15f) / 0.12f, 0, 1));
        }
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var a = P(i, j); var b = P(i + 1, j); var c = P(i + 1, j + 1); var d = P(i, j + 1);
                foreach (var v in new[] { a, b, d, b, c, d })
                {
                    const float e = 0.05f;
                    var nn = new Vector3(GroundY(v.X - e, v.Z) - GroundY(v.X + e, v.Z), 2f * e, GroundY(v.X, v.Z - e) - GroundY(v.X, v.Z + e)).Normalized();
                    st.SetColor(C(v.Y)); st.SetNormal(nn); st.AddVertex(v);
                }
            }
        var m = st.Commit();
        m.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.95f });
        return m;
    }

    /// <summary>Wasserfläche als Gitter; UV.x = Ufernähe (1 = Ufer), UV2 = Strömung (Fluss: 1,3 m/s in der Mitte, am Ufer 40 %).</summary>
    private static Mesh WasserNetz(float x0, float x1, float z0, float z1, float step, bool river)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int nx = (int)MathF.Ceiling((x1 - x0) / step), nz = (int)MathF.Ceiling((z1 - z0) / step);
        void V(int i, int j)
        {
            float x = x0 + i * step, z = z0 + j * step;
            float s = river ? MathF.Abs(z - RiverZ) / (RiverW / 2) : new Vector2(x, z).DistanceTo(PondC) / PondR;
            st.SetNormal(Vector3.Up);
            st.SetUV(new Vector2(Math.Clamp(s, 0f, 1.2f), 0));
            st.SetUV2(river ? new Vector2(1.3f * (1f - 0.6f * Math.Clamp(s, 0f, 1f) * Math.Clamp(s, 0f, 1f)), 0f) : Vector2.Zero);
            st.AddVertex(new Vector3(x, Level, z));
        }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++) { V(i, j); V(i + 1, j); V(i, j + 1); V(i + 1, j); V(i + 1, j + 1); V(i, j + 1); }
        return st.Commit();
    }

    private void SetShot(int k)
    {
        var s = _shots[k];
        _cam.GlobalPosition = s.eye;
        _cam.LookAt(s.look, Vector3.Up);
        _sun.RotationDegrees = new Vector3(s.sunPitch, 150f, 0f);
        _sun.LightColor = s.sunPitch > -15f ? new Color(1f, 0.72f, 0.48f) : new Color(1f, 0.96f, 0.9f);
        _sun.LightEnergy = s.sunPitch > -15f ? 0.9f : 1.6f;
    }

    public override void _Process(double delta)
    {
        _frame++;
        // Figur watet quer durch den Weiher (1,2 m/s), Eintauchtiefe aus dem Grund
        float t = _frame / 60f;
        var pos = new Vector3(-8f + MathF.Min(t, 12f) * 1.2f, 0, -1.5f + MathF.Sin(t * 0.4f) * 1.0f);
        float g = GroundY(pos.X, pos.Z);
        pos.Y = g + 0.9f;
        var vel = new Vector3(1.2f, 0, 0.4f * MathF.Cos(t * 0.4f));
        _walker.Position = pos;
        _sim.Follow(new Vector3(0, 0, 0));
        _sim.Koerper(new Vector3(pos.X, Level, pos.Z), vel, 0.35f, Level - g);
        // Steinwurf kurz vor dem Bild „steinwurf“
        if (_frame == 352) _sim.Stoss(new Vector3(3f, Level, 3f), 0.3f, -0.12f);
        if (_frame is > 352 and < 358) _sim.Stoss(new Vector3(3f, Level, 3f), 0.15f, 0.03f);

        var s = _shots[_shot];
        if (_frame == s.at - 3) SetShot(_shot);
        if (_frame < s.at) return;
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng(Path.Combine(_out, s.name + ".png"));
        GD.Print("BILD: " + s.name);
        _shot++;
        if (_shot >= _shots.Length) GetTree().Quit();
    }
}
