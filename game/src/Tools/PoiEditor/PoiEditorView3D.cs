using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.World;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.Tools.PoiEditor;

/// <summary>Y-Schnitt der Ansicht.</summary>
public enum PoiSliceMode { Alle, BisY, NurY }

/// <summary>
/// 3D-Ansicht des POI-Editors: Blöcke mit den echten Spielformen (Blocks.Mesh, Lage rot) und Spielmaterialien (Art.BlockMaterial je BMat), 1-m-Raster bei y = 0,
/// Umriss der Größe, Pfeil zur Haustür (+z), 1,80-m-Figur, Marker für Türen, Kisten, Schläfer, Deko und Bodenanker, rot pulsierend Zellen ohne Halt,
/// Geistervorschau an der Zielzelle, Y-Schnitt und Flug-/Orbitkamera.
/// </summary>
public partial class PoiEditorView3D : Node3D
{
    public Camera3D Cam { get; private set; }
    public PoiSliceMode Slice = PoiSliceMode.Alle;
    public int SliceY;
    public bool ShowFigure = true;
    public float MoveSpeed = 8f;

    Node3D _blocks, _markers, _overlay, _guides;
    MeshInstance3D _ghost, _figure;
    StandardMaterial3D _redMat, _ghostMat, _lineMat;
    float _yaw = -0.6f, _pitch = -0.55f, _time;
    public int BlockMeshes { get; private set; }

    public override void _Ready()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.16f, 0.19f, 0.22f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.78f, 0.82f), AmbientLightEnergy = 0.7f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        var sun = new DirectionalLight3D { LightEnergy = 1.1f, ShadowEnabled = true };
        AddChild(sun);
        sun.RotationDegrees = new Vector3(-55, -35, 0);
        Cam = new Camera3D { Current = true, Fov = 60, Near = 0.05f, Far = 2000 };
        AddChild(Cam);
        _blocks = new Node3D { Name = "Bloecke" }; _markers = new Node3D { Name = "Marker" }; _overlay = new Node3D { Name = "OhneHalt" }; _guides = new Node3D { Name = "Hilfen" };
        AddChild(_blocks); AddChild(_markers); AddChild(_overlay); AddChild(_guides);
        _redMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.1f, 0.1f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true };
        _ghostMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.3f, 0.85f, 1f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        _lineMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true };
        _ghost = new MeshInstance3D { Name = "Geist", Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_ghost);
        _figure = new MeshInstance3D { Name = "Figur180", Mesh = new CapsuleMesh { Radius = 0.25f, Height = 1.8f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.75f, 0.3f) } };
        AddChild(_figure);
    }

    public void SetView(string name, int w, int d, int h)
    {
        var c = new Vector3(w / 2f, Math.Min(h, 8) / 2f, d / 2f);
        float r = Math.Max(Math.Max(w, d), 8) * 1.3f;
        switch (name)
        {
            case "N": _yaw = MathF.PI; _pitch = -0.35f; break;          // Blick von −z
            case "O": _yaw = MathF.PI / 2; _pitch = -0.35f; break;      // von +x
            case "S": _yaw = 0; _pitch = -0.35f; break;                 // von +z (Haustür)
            case "W": _yaw = -MathF.PI / 2; _pitch = -0.35f; break;     // von −x
            case "Oben": _yaw = 0; _pitch = -1.5f; break;
            default: _yaw = -0.6f; _pitch = -0.55f; break;
        }
        var back = new Basis(Vector3.Up, _yaw) * new Basis(Vector3.Right, _pitch) * Vector3.Back;
        Cam.Position = c + back * r;
        ApplyCam();
    }
    void ApplyCam() => Cam.Basis = new Basis(Vector3.Up, _yaw) * new Basis(Vector3.Right, _pitch);
    public void Look(Vector2 rel) { _yaw -= rel.X * 0.005f; _pitch = Math.Clamp(_pitch - rel.Y * 0.005f, -1.55f, 1.55f); ApplyCam(); }
    public void Fly(Vector3 local, float dt, bool fast) => Cam.Position += Cam.Basis * local * MoveSpeed * (fast ? 3f : 1f) * dt;

    public bool Visible3((int x, int y, int z) c) => Slice switch { PoiSliceMode.BisY => c.y <= SliceY, PoiSliceMode.NurY => c.y == SliceY, _ => true };

    static void Clear(Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }

    /// <summary>Alles neu aufbauen (nach Änderung).</summary>
    public void Rebuild(Plan p, PoiEditorState.CheckResult check, int w, int d, int h, int under)
    {
        Clear(_blocks); Clear(_markers); Clear(_overlay); Clear(_guides);
        BlockMeshes = 0;
        var byMat = new Dictionary<BMat, MeshBuilder>();
        MeshBuilder Mb(BMat m) { if (!byMat.TryGetValue(m, out var b)) byMat[m] = b = new MeshBuilder(); return b; }
        foreach (var (k, cell) in p.Cells)
            if (Visible3(k)) Blocks.Mesh(Mb(cell.Mat), (int)cell.Shape, new Vector3(k.x, k.y, k.z), cell.Rot, Colors.White);
        foreach (var (k, cell) in p.Extra)
            if (Visible3(k)) Blocks.Mesh(Mb(cell.Mat), (int)cell.Shape, new Vector3(k.x, k.y, k.z), cell.Rot, Colors.White);
        foreach (var (x, z, s, rot, m) in p.Rubble)
            if (Visible3((x, p.Yg, z))) Blocks.Mesh(Mb(m), (int)s, new Vector3(x, p.Yg, z), rot, Colors.White);
        foreach (var (m, b) in byMat)
            if (b.Count > 0) { _blocks.AddChild(new MeshInstance3D { Mesh = b.Commit(Art.BlockMaterial(m)) }); BlockMeshes++; }
        // Requisiten und Kleinkram als graue Kästen
        var props = new MeshBuilder();
        foreach (var (c, s, _, _) in p.Props.Concat(p.Litter)) props.Box(c, s, new Color(0.6f, 0.55f, 0.5f));
        if (props.Count > 0) _blocks.AddChild(new MeshInstance3D { Mesh = props.Commit(new StandardMaterial3D { VertexColorUseAsAlbedo = true }) });

        // Marker
        var mk = new MeshBuilder();
        foreach (var g in check?.EffectiveGround ?? new HashSet<(int x, int y, int z)>())
            if (Visible3(g)) mk.Box(new Vector3(g.x + 0.5f, g.y + 0.02f, g.z + 0.5f), new Vector3(0.8f, 0.04f, 0.8f), new Color(0.2f, 0.4f, 1f));
        foreach (var (pos, dir, y, open) in p.Leaves)
        {
            var c = new Vector3(pos.X, y + 1f, pos.Y);
            var across = new Vector3(dir.Y, 0, -dir.X);
            mk.Box(c, Abs(across * 0.9f + new Vector3(0, 2f, 0) + new Vector3(dir.X, 0, dir.Y) * 0.06f), new Color(0.1f, 0.9f, 0.95f));
        }
        foreach (var (pos, _) in p.ExtraCrates) mk.Box(pos + new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.6f, 0.55f), new Color(0.95f, 0.75f, 0.2f));
        foreach (var (pos, dir, set) in p.Deko) { mk.Box(pos + new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.5f, 0.3f), new Color(0.2f, 0.85f, 0.3f)); mk.Box(pos + new Vector3(dir.X * 0.3f, 0.1f, dir.Y * 0.3f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.2f, 0.85f, 0.3f)); }
        if (mk.Count > 0) _markers.AddChild(new MeshInstance3D { Mesh = mk.Commit(new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (var (pos, art) in p.Sleepers)
            _markers.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.7f }, Position = pos + new Vector3(0, 0.85f, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.15f, 0.15f) } });
        foreach (var (pos, table) in p.ExtraCrates)
            _markers.AddChild(new Label3D { Text = table ?? "?", Position = pos + new Vector3(0, 1.0f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.006f, FontSize = 40, Modulate = new Color(1f, 0.85f, 0.3f) });

        // Zellen ohne Halt
        if (check != null && check.Unsupported.Count > 0)
        {
            var ov = new MeshBuilder();
            foreach (var u in check.Unsupported) if (Visible3(u)) ov.Box(new Vector3(u.x + 0.5f, u.y + 0.5f, u.z + 0.5f), new Vector3(1.04f, 1.04f, 1.04f), Colors.White);
            if (ov.Count > 0) _overlay.AddChild(new MeshInstance3D { Mesh = ov.Commit(_redMat), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        // Raster, Umriss, Türpfeil
        var im = new ImmediateMesh();
        im.SurfaceBegin(Mesh.PrimitiveType.Lines, _lineMat);
        void L(Vector3 a, Vector3 b, Color c) { im.SurfaceSetColor(c); im.SurfaceAddVertex(a); im.SurfaceSetColor(c); im.SurfaceAddVertex(b); }
        var grid = new Color(0.45f, 0.5f, 0.55f);
        float gy = Slice == PoiSliceMode.Alle ? 0 : SliceY;
        for (int x = 0; x <= w; x++) L(new Vector3(x, gy, 0), new Vector3(x, gy, d), x % 5 == 0 ? grid.Lightened(0.3f) : grid);
        for (int z = 0; z <= d; z++) L(new Vector3(0, gy, z), new Vector3(w, gy, z), z % 5 == 0 ? grid.Lightened(0.3f) : grid);
        var bc = new Color(1f, 0.8f, 0.2f);
        var lo = new Vector3(0, -under, 0); var hi = new Vector3(w, h, d);
        foreach (var (a, b) in BoxEdges(lo, hi)) L(a, b, bc);
        // Pfeil +z (Haustür)
        var ac = new Color(0.2f, 1f, 0.4f); float mx = w / 2f;
        L(new Vector3(mx, 0.05f, d + 0.3f), new Vector3(mx, 0.05f, d + 2.5f), ac);
        L(new Vector3(mx, 0.05f, d + 2.5f), new Vector3(mx - 0.7f, 0.05f, d + 1.7f), ac);
        L(new Vector3(mx, 0.05f, d + 2.5f), new Vector3(mx + 0.7f, 0.05f, d + 1.7f), ac);
        im.SurfaceEnd();
        _guides.AddChild(new MeshInstance3D { Mesh = im, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _guides.AddChild(new Label3D { Text = "Haustür +z", Position = new Vector3(mx, 0.6f, d + 2.8f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.008f, FontSize = 40, Modulate = ac });
        _figure.Position = new Vector3(w / 2f + 1.6f, 0.9f, d + 1.2f);
        _figure.Visible = ShowFigure;
    }

    static Vector3 Abs(Vector3 v) => new(MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z));
    static IEnumerable<(Vector3, Vector3)> BoxEdges(Vector3 a, Vector3 b)
    {
        var c = new[] { new Vector3(a.X, a.Y, a.Z), new Vector3(b.X, a.Y, a.Z), new Vector3(b.X, a.Y, b.Z), new Vector3(a.X, a.Y, b.Z) };
        for (int i = 0; i < 4; i++)
        {
            var u = c[i]; var v = c[(i + 1) & 3];
            yield return (u, v);
            yield return (u + new Vector3(0, b.Y - a.Y, 0), v + new Vector3(0, b.Y - a.Y, 0));
            yield return (u, u + new Vector3(0, b.Y - a.Y, 0));
        }
    }

    /// <summary>Geist an der Zielzelle: Form und Lage der Auswahl (Modus Block), sonst ein Würfelrahmen.</summary>
    public void SetGhost((int x, int y, int z)? cell, int shape, int rot)
    {
        if (cell is not { } c) { _ghost.Visible = false; return; }
        var mb = new MeshBuilder();
        if (shape >= 0) Blocks.Mesh(mb, shape, new Vector3(c.x, c.y, c.z), rot, Colors.White);
        else mb.Box(new Vector3(c.x + 0.5f, c.y + 0.5f, c.z + 0.5f), new Vector3(1.02f, 1.02f, 1.02f), Colors.White);
        _ghost.Mesh = mb.Count > 0 ? mb.Commit(_ghostMat) : null;
        _ghost.Visible = true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        float a = 0.3f + 0.25f * (0.5f + 0.5f * MathF.Sin(_time * 5f));
        _redMat.AlbedoColor = new Color(1f, 0.1f, 0.1f, a);
    }
}
