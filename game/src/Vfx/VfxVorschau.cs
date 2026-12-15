using System.Collections.Generic;
using System;
using System.IO;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Vfx;

/// <summary>
/// Eigene Vorschau-Szene der VFX-Rolle (assets/vfx/vfx_vorschau.tscn), unabhängig von Main:
/// zeigt Treffer-Blut, Spritzer, Lache und Abbau-Effekte und speichert Bilder nach tests/results/bilder/vfx.
/// Start (Cloud): xvfb-run -a godot --rendering-driver vulkan --fixed-fps 60 --path game res://assets/vfx/vfx_vorschau.tscn
/// </summary>
public partial class VfxVorschau : Node3D
{
    private VfxSystem _vfx;
    private Camera3D _cam;
    private string _out;
    private int _frame;
    private Action[] _steps;
    private int _step = -1;
    private int _wait;
    private MultiMeshInstance3D _zombie;

    public override void _Ready()
    {
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "vfx"));
        Directory.CreateDirectory(_out);
        if (OS.GetEnvironment("VFX_TEST") != "") { foreach (var (n, ok, d) in VfxTest.Run()) GD.Print($"TEST {(ok ? "OK  " : "FEHL")} {n}: {d}"); GetTree().Quit(); return; }
        GetWindow().Size = new Vector2I(1600, 900);

        var env = new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.38f, 0.52f, 0.7f), SkyHorizonColor = new Color(0.72f, 0.74f, 0.72f), GroundBottomColor = new Color(0.2f, 0.18f, 0.15f), GroundHorizonColor = new Color(0.5f, 0.48f, 0.42f) } },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.8f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic, SsaoEnabled = true,
            },
        };
        AddChild(env);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, -35, 0), LightEnergy = 1.6f, ShadowEnabled = true, LightColor = new Color(1f, 0.95f, 0.86f) });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20, 150, 0), LightEnergy = 0.35f, ShadowEnabled = false, LightColor = new Color(0.8f, 0.86f, 1f) });   // Gegenlicht/Aufhellung

        // Boden (Erde) und Wand (Putz), Holzbalken, Betonblock, Blechplatte
        Box(new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), new Color(0.36f, 0.31f, 0.24f), 0.95f, 0, Surface.Earth);
        // Blut-Physik: Betonplatte als Boden vor der Wand, Metallkiste mit Kante, schräges Blech
        Box(new Vector3(4.5f, 0.02f, -2f), new Vector3(3f, 0.04f, 2.2f), new Color(0.55f, 0.55f, 0.53f), 0.8f, 0, Surface.Concrete);
        Box(new Vector3(4.0f, 0.45f, -1.5f), new Vector3(0.9f, 0.9f, 0.7f), new Color(0.35f, 0.38f, 0.4f), 0.45f, 0.7f, Surface.Metal);
        Box(new Vector3(1.5f, 1.5f, -3f), new Vector3(11, 3, 0.25f), new Color(0.82f, 0.80f, 0.75f), 0.9f, 0, Surface.Plaster);
        Box(new Vector3(-3.2f, 0.5f, 1.2f), new Vector3(1.2f, 1f, 0.3f), new Color(0.58f, 0.44f, 0.28f), 0.8f, 0, Surface.Wood);
        Box(new Vector3(-1.4f, 0.5f, 1.2f), new Vector3(1.2f, 1f, 0.3f), new Color(0.6f, 0.6f, 0.58f), 0.95f);
        Box(new Vector3(0.4f, 0.5f, 1.2f), new Vector3(1.2f, 1f, 0.3f), new Color(0.55f, 0.28f, 0.2f), 0.9f);
        Box(new Vector3(2.2f, 0.5f, 1.2f), new Vector3(1.2f, 1f, 0.05f), new Color(0.45f, 0.47f, 0.5f), 0.4f, 0.8f);

        _vfx = new VfxSystem(null, new VfxSettings { ParticleCollision = true, PlaceholderParts = true });
        AddChild(_vfx);

        _zombie = MakeZombie(new Vector3(0, 0, -1.6f));
        _cam = new Camera3D { Fov = 60, Current = true };
        AddChild(_cam);

        _steps = new Action[]
        {
            () => { if (OS.GetEnvironment("NUR_PHYSIK") != "") _step = 9; if (OS.GetEnvironment("NUR_GORE") != "") _step = 13; if (OS.GetEnvironment("NUR_WAND") != "") _step = _wandStart - 1; },
            () => { Look(new Vector3(2.2f, 1.6f, 0.4f), new Vector3(-0.3f, 1.2f, -2f)); Hit(new Vector3(0, 1.35f, -1.6f), 0.8f); _wait = 9; Shot("01_treffer_blut_flug"); },
            () => { _wait = 30; Shot("01b_nachtropfen"); },
            () => { Hit(new Vector3(0.1f, 1.5f, -1.6f), 1f); Hit(new Vector3(-0.1f, 1.1f, -1.6f), 0.8f); _wait = 90; Shot("02_spritzer_wand_boden"); },
            () => { if (_zombie != null) _zombie.Visible = false; Halme(new Vector3(0.6f, 0, -0.4f)); _vfx.ZombieDeath(new Vector3(0.6f, 0, -0.4f)); _vfx.ZombieDeath(new Vector3(-1.4f, 0, -0.9f), 0.8f); Look(new Vector3(0.2f, 2.6f, 1.6f), new Vector3(0, 0, -1.2f)); _wait = 60 * 3; Shot("03a_lache_3s"); },
            () => { _wait = 60 * 9; Shot("03b_lache_12s"); },
            () => { _wait = 60 * 28; Shot("03_blutlache"); },
            () => { Look(new Vector3(-0.5f, 1.4f, 3.6f), new Vector3(-0.5f, 0.6f, 1.2f)); Abbau(); _wait = 6; Shot("04_abbau_splitter_staub"); },
            () => { Abbau(); _wait = 25; Shot("05_abbau_nach_0_4s"); },
            () => { Look(new Vector3(-1.6f, 1.6f, 4f), new Vector3(-1.4f, 0.6f, 1.2f)); _vfx.Break(new Vector3(-1.4f, 0.6f, 1.3f), Surface.Concrete, 1.4f); _vfx.Break(new Vector3(-3.2f, 0.6f, 1.3f), Surface.Wood, 1.2f); _wait = 10; Shot("06_bauteil_bricht"); },
            () => { Look(new Vector3(3.2f, 1.7f, 1.4f), new Vector3(4.3f, 0.7f, -2.4f)); PhysikTreffer(); _wait = 60 * 4; Shot("10a_blut_physik_4s"); },
            () => { _wait = 60 * 16; Shot("10b_blut_physik_20s"); },
            () => { _wait = 60 * 25; Shot("10c_blut_physik_45s"); },
            () => { _vfx.DebugDump(new Vector3(4.0f, 0.45f, -1.15f), 0.8f); GD.Print("WAND"); _vfx.DebugDump(new Vector3(4.5f, 1.0f, -2.87f), 1.2f); GD.Print($"started {_vfx.RivuletsStarted} steps {_vfx.RivuletSteps} riv {_vfx.ActiveRivulets} drips {_vfx.Drips} dripPools {_vfx.DripPools} rays {_vfx.RaysCast}"); if (OS.GetEnvironment("NUR_PHYSIK") != "") GetTree().Quit(); },
            () => { BloodRow(); Look(new Vector3(0.75f, 1.3f, 5.2f), new Vector3(0.75f, 0.95f, 2.6f)); _wait = 4; Shot("07_blut_am_koerper"); },
            () => { if (!GoreRow()) { _step++; return; } Look(new Vector3(0.3f, 1.4f, -3.6f), new Vector3(0.0f, 1.0f, -6.2f)); _wait = 4; Shot("08_gore_bereiche"); },
            () => { Look(new Vector3(0.75f, 1.55f, -4.9f), new Vector3(0.0f, 1.35f, -6.2f)); _wait = 4; Shot("09_gore_stumpf_nah"); },
            // QS: Nahaufnahmen 1600×900 – Halsstumpf, Armstumpf, Schrägansicht (Bildpunkte aus 09 auf die Figur zurückgerechnet)
            // QS F2: Nahaufnahmen 1600×900 direkt auf die Gelenke der Figuren (Skelett), Blick entlang der Schnittrichtung
            () => { StumpCam(1, "neck_01", "head", 0.42f, 0.0f, 1.3f); _wait = 4; Shot("09c_stumpf_hals_nah"); },
            () => { StumpCam(2, "upperarm_r", "lowerarm_r", 0.55f, 0.9f, 0.6f); _wait = 4; Shot("09d_stumpf_arm_nah"); },
            () => { StumpCam(1, "neck_01", "head", 0.5f, 0.0f, 0.6f); _wait = 4; Shot("09e_stumpf_schraeg"); },
            () => { AlongCam(2, "thigh_r", "calf_r", 0.6f, 0.3f); _wait = 4; Shot("09f_stumpf_bein_nah"); },
            () => { AlongCam(1, "lowerarm_l", "hand_l", 0.35f, 0.5f); _wait = 4; Shot("09g_stumpf_unterarm_nah"); _cam.Fov = 60; },
            () => { Look(new Vector3(-2.4f, 1.9f, 6.4f), new Vector3(-5.0f, 0.3f, 2.8f)); GoreFlug(); _wait = 12; Shot("11a_gore_teile_flug"); },
            () => { _wait = 60 * 5; Shot("11b_gore_teile_liegen"); GD.Print($"Teile {_vfx.PartsSpawned} aktiv {_vfx.ActiveParts} Lachen {_vfx.PartPools}"); },
            () => GetTree().Quit(),
        };
        _wandStart = _steps.Length;
        var wand = new List<Action>();
        void W(string name, Vector3 at, Surface sf, bool bew, float e, World.EinschlagArt art, bool durch, int warte, float x)
        {
            wand.Add(() => { _zombie.Visible = false; Look(new Vector3(x + 0.6f, 1.7f, 2.2f), new Vector3(x, 1.3f, -3f)); _vfx.WandBruch(at, Vector3.Back, Vector3.Forward, sf, bew, e, art, durch, art == World.EinschlagArt.Explosion ? 1.2f : 0.2f, new Vector3(at.X, 0.05f, at.Z + 0.5f)); _wait = warte; Shot(name); });
        }
        W("12a_wand_ziegel_dynamit_0_1s", new Vector3(-3f, 1.4f, -2.875f), Surface.Brick, false, 40f, World.EinschlagArt.Explosion, true, 6, -3f);
        wand.Add(() => { _wait = 40; Shot("12b_wand_ziegel_dynamit_0_7s"); });
        W("13_wand_beton_zombieschlag", new Vector3(1.5f, 1.3f, -2.875f), Surface.Concrete, false, 1f, World.EinschlagArt.Schlag, false, 6, 1.5f);
        W("14a_wand_stahlbeton_hammer", new Vector3(4f, 1.3f, -2.875f), Surface.Concrete, true, 3f, World.EinschlagArt.Schlag, false, 6, 4f);
        W("14b_wand_holz_schlag", new Vector3(6f, 1.3f, -2.875f), Surface.Wood, false, 3f, World.EinschlagArt.Schlag, false, 6, 6f);
        W("14c_wand_blech_schuss", new Vector3(7.5f, 1.3f, -2.875f), Surface.Metal, false, 3f, World.EinschlagArt.Projektil, false, 6, 7.5f);
        wand.Add(() => GetTree().Quit());
        var all = new List<Action>(_steps); all.AddRange(wand); _steps = all.ToArray();
    }
    private int _wandStart;

    private void Hit(Vector3 at, float s)
    {
        var from = _cam.GlobalPosition;
        var dir = (at - from).Normalized();
        _vfx.Impact(at, -dir, dir, Surface.Flesh, s);
        var r = new Core.Rng((ulong)(at.Y * 1000));
        for (int k = 0; k < 6; k++)
        {
            var jitter = new Vector3(r.Range(-0.5f, 0.5f), r.Range(-0.7f, 0.3f), r.Range(-0.5f, 0.5f)) * 0.7f;
            if (k == 0) QueueSplat(at, dir, 0.4f + s * 0.7f);
            else if (k == 1) QueueSplat(at, (dir * 0.5f + Vector3.Down * 0.8f + jitter).Normalized(), 0.3f + s * 0.45f);
            else QueueSplat(at, (dir * 0.35f + Vector3.Down + jitter * 1.4f).Normalized(), r.Range(0.1f, 0.28f));
        }
    }

    private void QueueSplat(Vector3 from, Vector3 dir, float size) => _vfx.Splash(from, dir, size);

    /// <summary>Treffer an der Wand und auf der Metallkiste: Läufe an der Wand, Lache am Wandfuß, Abtropfen an der Kistenkante.</summary>
    private void PhysikTreffer()
    {
        var src = new Vector3(4.6f, 1.4f, -1.9f);
        for (int k = 0; k < 5; k++) _vfx.Splash(src, (new Vector3(-0.1f + k * 0.08f, 0.05f, -1f)).Normalized(), 0.55f + k * 0.05f);
        // dicke Lache oben auf der Kiste nahe der Kante (Kante zur Kamera hin)
        _vfx.Splash(new Vector3(4.15f, 1.6f, -1.3f), Vector3.Down, 0.5f);
        _vfx.ZombieDeath(new Vector3(4.15f, 0.9f, -1.3f), 0.45f);
        Hit(src + new Vector3(0, 0, -0.4f), 1f);
    }

    private void Abbau()
    {
        var d = Vector3.Forward;
        _vfx.Harvest(new Vector3(-3.2f, 0.7f, 1.36f), Vector3.Back, d, Surface.Wood, 0.9f);
        _vfx.Harvest(new Vector3(-1.4f, 0.7f, 1.36f), Vector3.Back, d, Surface.Concrete, 0.9f);
        _vfx.Harvest(new Vector3(0.4f, 0.7f, 1.36f), Vector3.Back, d, Surface.Brick, 0.9f);
        _vfx.Harvest(new Vector3(2.2f, 0.7f, 1.23f), Vector3.Back, d, Surface.Metal, 0.9f);
        _vfx.Harvest(new Vector3(4.0f, 0.02f, 1.4f), Vector3.Up, Vector3.Down, Surface.Earth, 0.9f);
    }

    /// <summary>Grashalme auf der Ebene ohne Decals (wie GrassField): dürfen nicht dunkel eingefärbt werden.</summary>
    private void Halme(Vector3 c)
    {
        var r = new Core.Rng(3);
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.5f, 0.2f), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        for (int k = 0; k < 60; k++)
        {
            var p = c + new Vector3(r.Range(-0.7f, 0.7f), 0.12f, r.Range(-0.7f, 0.7f));
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.25f, 0.004f), Material = mat }, Position = p, RotationDegrees = new Vector3(r.Range(-15, 15), r.Range(0, 180), 0), Layers = VfxSystem.LayerNoDecal });
        }
    }

    private void Look(Vector3 from, Vector3 to) { _cam.Fov = 60; _cam.GlobalPosition = from; _cam.LookAt(to, Vector3.Up); }

    private readonly List<Node3D> _goreFigs = new();
    /// <summary>Kamera vor einen Stumpf: Gelenk (Knochenkopf) als Ziel, Blick aus Richtung des abgetrennten Teils, leicht seitlich.</summary>
    private void StumpCam(int fig, string bone, string next, float dist, float side, float up = 0.15f)
    {
        // Figuren stehen bei z = -6,2 und schauen zur Kamera (+z); "side" = nach außen (von der Körpermitte weg), "up" = Höhe
        if (fig >= _goreFigs.Count || FindSkel(_goreFigs[fig]) is not { } sk) return;
        int b = sk.FindBone(bone);
        if (b < 0) return;
        var h = sk.GlobalTransform * sk.GetBoneGlobalPose(b).Origin;
        float sx = Mathf.Abs(h.X - _goreFigs[fig].GlobalPosition.X) < 0.03f ? 0f : Mathf.Sign(h.X - _goreFigs[fig].GlobalPosition.X);
        var off = new Vector3(sx * side, up, 1f - Mathf.Abs(side) * 0.5f).Normalized() * dist;
        Zoom(h + off, h, 30f);
    }
    /// <summary>Kamera entlang der Gliedrichtung (vom abgetrennten Teil her) auf den Stumpf, leicht von vorn.</summary>
    private void AlongCam(int fig, string bone, string next, float dist, float front)
    {
        if (fig >= _goreFigs.Count || FindSkel(_goreFigs[fig]) is not { } sk) return;
        int b = sk.FindBone(bone), nb = sk.FindBone(next);
        if (b < 0 || nb < 0) return;
        var h = sk.GlobalTransform * sk.GetBoneGlobalPose(b).Origin;
        var t = sk.GlobalTransform * sk.GetBoneGlobalPose(nb).Origin;
        var d = (t - h).Normalized();
        Zoom(h + (d + new Vector3(0, 0, front)).Normalized() * dist, h, 32f);
    }

    private static Skeleton3D FindSkel(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) if (FindSkel(c) is { } r) return r;
        return null;
    }
    private void Zoom(Vector3 from, Vector3 to, float fov) { _cam.GlobalPosition = from; _cam.LookAt(to, Vector3.Up); _cam.Fov = fov; }

    private string _pending;
    private void Shot(string name) => _pending = name;

    public override void _Process(double delta)
    {
        _frame++;
        if (_frame < 20) return;   // Laden, Schatten
        if (_wait > 0) { _wait--; return; }
        if (_pending != null)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(_out, _pending + ".png"));
            GD.Print("VFX-Bild: " + _pending);
            _pending = null;
            return;
        }
        _step++;
        if (_step < _steps.Length) _steps[_step]();
    }

    private StaticBody3D Box(Vector3 c, Vector3 s, Color col, float rough, float metal = 0, Surface surf = Surface.Concrete)
    {
        var body = new StaticBody3D { Position = c };
        body.SetMeta("vfx_surface", (int)surf);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = s } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = s, Material = new StandardMaterial3D { AlbedoColor = col, Roughness = rough, Metallic = metal } } });
        AddChild(body);
        return body;
    }

    /// <summary>
    /// Gore-Probe mit dem AAB-Körper (Bereiche je Dreieck in COLOR.r, Stumpfkappen im Mesh), nur wenn die Testdatei
    /// lokal unter assets/vfx/_test liegt (92 MB, nicht im Repo). Drei Figuren: unversehrt mit Blut, Kopf+Unterarm L ab, Oberschenkel R + Oberarm R ab.
    /// </summary>
    private bool GoreRow()
    {
        // QS A33: lieber die animierte Fassung (Skelett + Clips) in Lauf-/Angriffshaltung statt A-Pose
        const string fa = "res://assets/vfx/_test/gore_vat_test.glb";
        string f = ResourceLoader.Exists(fa) ? fa : "res://assets/vfx/_test/gore_koerper_bereiche.glb";
        if (!ResourceLoader.Exists(f)) return false;
        string[] clips = { "gehen", "angriff", "kriechen" };   // Figur 3 ohne Bein kriecht (VfxGore.MustCrawl): Stümpfe liegen waagerecht im Licht
        float[] at = { 0.45f, 0.5f, 0.5f };
        var scene = GD.Load<PackedScene>(f);
        var shader = GD.Load<Shader>("res://assets/vfx/_test/gore_test.gdshader");
        int[] masks =
        {
            0,
            VfxGore.WithChildren(VfxGore.Head) | (1 << VfxGore.LowerArmL),
            VfxGore.WithChildren(VfxGore.ThighR) | VfxGore.WithChildren(VfxGore.UpperArmR),
        };
        float[] blood = { 0.5f, 0.7f, 0.85f };
        for (int k = 0; k < 3; k++)
        {
            var n = scene.Instantiate<Node3D>();
            AddChild(n);
            n.Position = new Vector3(-1.1f + k * 1.1f, 0, -6.2f);
            _goreFigs.Add(n);
            ApplyGore(n, shader, VfxGore.Pack(masks[k], blood[k]));
            HideLod1(n);
            if (FindPlayer(n) is { } ap && ap.HasAnimation(clips[k]))
            {
                ap.Play(clips[k]);
                ap.Seek(ap.GetAnimation(clips[k]).Length * at[k], true);
                ap.Pause();
            }
        }
        return true;
    }

    /// <summary>V3: Kopf, Arm und Bein fliegen nach Treffern von rechts davon, dazu Brocken aus dem Bauch.</summary>
    private void GoreFlug()
    {
        var feet = new Vector3(-3.4f, 0, 3.4f);
        var dir = new Vector3(-1, 0.1f, -0.3f).Normalized();
        _vfx.SpawnPart(VfxGore.Head, feet, 0.4f, 1f, dir, 0.9f);
        _vfx.SpawnPart(VfxGore.UpperArmR, feet, 0.4f, 1f, dir, 0.7f);
        _vfx.SpawnPart(VfxGore.ShinL, feet + new Vector3(0.6f, 0, 0), 0.4f, 1f, dir, 0.6f);
        _vfx.SpawnGibs(feet + new Vector3(0, 1.0f, 0), dir, 6, 0.8f);
    }

    private static AnimationPlayer FindPlayer(Node n)
    {
        if (n is AnimationPlayer ap) return ap;
        foreach (var c in n.GetChildren()) if (FindPlayer(c) is { } r) return r;
        return null;
    }

    private static void HideLod1(Node n)
    {
        if (n is MeshInstance3D mi && (mi.Name.ToString().Contains("LOD1") || (mi.Mesh?.ResourceName ?? "").Contains("LOD1") || mi.Name.ToString().EndsWith("001"))) mi.Visible = false;
        foreach (var c in n.GetChildren()) HideLod1(c);
    }

    private static void ApplyGore(Node n, Shader shader, float packed)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                var src = mi.GetActiveMaterial(s) as BaseMaterial3D;
                var m = new ShaderMaterial { Shader = shader };
                m.SetShaderParameter("tex", src?.AlbedoTexture);
                // volle PBR-Daten des Modells (Lord: Vorschau wirkte flach) – Normalkarte und AO/Rauheit/Metall
                if (src?.NormalTexture != null) { m.SetShaderParameter("nrm", src.NormalTexture); m.SetShaderParameter("has_nrm", true); }
                var ormTex = (src as OrmMaterial3D)?.OrmTexture ?? src?.RoughnessTexture ?? src?.AOTexture;
                if (ormTex != null) { m.SetShaderParameter("orm", ormTex); m.SetShaderParameter("has_orm", true); }
                m.SetShaderParameter("packed", packed);
                mi.SetSurfaceOverrideMaterial(s, m);
            }
        foreach (var c in n.GetChildren()) ApplyGore(c, shader, packed);
    }

    /// <summary>Vier Zombies mit wachsender Blutmenge (0, 0,3, 0,6, 0,95) über INSTANCE_CUSTOM.a.</summary>
    private void BloodRow()
    {
        float[] b = { 0f, 0.3f, 0.6f, 0.95f };
        for (int k = 0; k < 4; k++) MakeZombie(new Vector3(-0.9f + k * 1.1f, 0, 2.6f), VfxGore.Pack(0, b[k]), k % 2);
    }

    private MultiMeshInstance3D MakeZombie(Vector3 at, float gore = 0f, int variant = 0)
    {
        try
        {
            var set = ZombieVatSet.Load();
            if (set == null) return null;
            var v = set.Variants[Math.Min(variant, set.Variants.Count - 1)];
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = v.Lods[0].Mesh, InstanceCount = 1 };
            mm.SetInstanceTransform(0, new Transform3D(Basis.Identity.Scaled(Vector3.One * v.Norm), at));
            mm.SetInstanceCustomData(0, new Color(set.ClipOf(v, "idle"), 0.4f, 0.3f, gore));
            var mi = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = v.Lods[0].Mat };
            AddChild(mi);
            // Kollision für Strahlen: grobe Kapsel (Zombies liegen später auf eigener Ebene)
            return mi;
        }
        catch (Exception e) { GD.Print("Zombie für Vorschau nicht geladen: " + e.Message); return null; }
    }
}
