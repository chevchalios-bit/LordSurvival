using System.IO;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Vorschau Hydranten-Wasser (eigene Szene, ohne Main): Boden, Hydrant-Attrappe, ein Strahl-Marker und ein Tropf-Marker.
/// Bilder nach tests/results/bilder/wasser_hydrant. Aufruf (Cloud): VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a godot --rendering-driver vulkan --fixed-fps 60 --path game res://assets/vfx/wasser_vorschau.tscn
/// </summary>
public partial class VfxWasserVorschau : Node3D
{
    private string _out;
    private Camera3D _cam;
    private int _frame;
    private VfxWasser _w;
    private readonly (string name, Vector3 pos, Vector3 look, int at)[] _shots =
    {
        ("strahl_seite", new Vector3(2.6f, 0.9f, 1.4f), new Vector3(0.4f, 0.3f, 0), 150),
        ("strahl_nah", new Vector3(1.3f, 0.5f, 0.9f), new Vector3(0.45f, 0.2f, 0), 190),
        ("strahl_aufprall", new Vector3(1.6f, 0.6f, 1.2f), new Vector3(0.75f, 0.0f, 0), 230),
        ("tropfen_nah", new Vector3(-5.3f, 0.9f, 1.3f), new Vector3(-6.4f, 0.3f, 0), 270),
    };

    public override void _Ready()
    {
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "wasser_hydrant"));
        Directory.CreateDirectory(_out);
        GetWindow().Size = new Vector2I(1280, 720);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.38f, 0.52f, 0.7f), SkyHorizonColor = new Color(0.72f, 0.74f, 0.72f), GroundBottomColor = new Color(0.2f, 0.18f, 0.15f), GroundHorizonColor = new Color(0.5f, 0.48f, 0.42f) } },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.8f, TonemapMode = Godot.Environment.ToneMapper.Filmic,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-40, -50, 0), LightEnergy = 1.7f, ShadowEnabled = true, LightColor = new Color(1f, 0.95f, 0.86f) });
        var ground = new StaticBody3D();
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60, 1, 60) }, Position = new Vector3(0, -0.5f, 0) });
        ground.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(60, 1, 60), Material = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.43f, 0.4f), Roughness = 0.9f } }, Position = new Vector3(0, -0.5f, 0) });
        AddChild(ground);
        Hydrant(Vector3.Zero, "wasser_austritt", new Vector3(1, 0.25f, 0));
        Hydrant(new Vector3(-6.5f, 0, 0), "wasser_tropfen", new Vector3(1, 0, 0));
        _w = new VfxWasser(new VfxSettings());
        AddChild(_w);
        _cam = new Camera3D { Fov = 55 };
        AddChild(_cam);
        _cam.MakeCurrent();
        PlaceCam(0);
    }

    private void Hydrant(Vector3 at, string marker, Vector3 dir)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.7f, 0.12f, 0.08f), Roughness = 0.5f, Metallic = 0.4f };
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.14f, Height = 0.75f, Material = mat }, Position = at + new Vector3(0, 0.375f, 0) });
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f, Material = mat }, Position = at + new Vector3(0, 0.78f, 0) });
        var m = new Node3D { Name = marker, Position = at + new Vector3(0.12f, 0.55f, 0) };
        AddChild(m);
        m.LookAt(m.GlobalPosition + dir.Normalized(), Vector3.Up);   // −Z = Strahlrichtung
    }

    private void PlaceCam(int i) { _cam.GlobalPosition = _shots[i].pos; _cam.LookAt(_shots[i].look, Vector3.Up); }

    public override void _Process(double delta)
    {
        _frame++;
        for (int i = 0; i < _shots.Length; i++)
        {
            if (_frame == _shots[i].at - 20) PlaceCam(i);
            if (_frame == _shots[i].at) GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_out, _shots[i].name + ".png"));
        }
        if (_frame == 140) { GD.Print($"WASSER Marker {_w.MarkerCount} aktiv {_w.ActiveCount}"); }
        if (_frame > _shots[^1].at + 5) GetTree().Quit();
    }
}
