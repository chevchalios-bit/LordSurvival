using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>
/// Vorschau der Waffen-Rolle (scenes/waffen_vorschau.tscn), unabhängig von Main:
/// Standbilder je Waffe (Haltung, Ausholen, Treffpunkt) und eine Bildfolge für einen Clip (Stehen, Gehen, Sprinten,
/// Umschauen, Sprung mit Landung, Schläge, Waffenwechsel). Bilder nach tests/results/bilder/waffen/.
/// Start (Cloud): VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24"
///   godot --rendering-driver vulkan --fixed-fps 30 --path game res://scenes/waffen_vorschau.tscn [-- --nur-bilder]
/// </summary>
public partial class WaffenVorschau : Node3D
{
    private sealed class Fake : IWeaponMotion
    {
        public Vector3 Velocity { get; set; }
        public bool OnFloor { get; set; } = true;
        public bool Sprinting { get; set; }
        public bool Crouching { get; set; }
        public bool HandsBusy { get; set; }
    }

    private Camera3D _cam; private WeaponRig _rig; private readonly Fake _m = new();
    private string _out, _item = "rohr";
    private float _yaw, _pitch = -0.08f, _y = 1.66f, _vy;
    private Vector3 _pos = new(0, 0, 6);
    private int _frame;
    private readonly List<(int at, Action a)> _steps = new();
    private int _step;
    private bool _clip, _nurBilder;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        _nurBilder = Array.IndexOf(args, "--nur-bilder") >= 0;
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "waffen"));
        Directory.CreateDirectory(_out); Directory.CreateDirectory(Path.Combine(_out, "clip"));
        GetWindow().Size = new Vector2I(1600, 900);

        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.32f, 0.46f, 0.68f), SkyHorizonColor = new Color(0.68f, 0.72f, 0.76f), GroundHorizonColor = new Color(0.45f, 0.43f, 0.40f), GroundBottomColor = new Color(0.2f, 0.19f, 0.17f) } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, SsaoEnabled = true,
        } });
        var sun = _sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.5f, LightColor = new Color(1f, 0.95f, 0.88f) };
        sun.RotationDegrees = new Vector3(-40f, 140f, 0f); AddChild(sun);
        var ground = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80, 80) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.34f, 0.36f, 0.26f), Roughness = 0.95f } };
        AddChild(ground);
        var wallMat = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.52f, 0.48f), Roughness = 0.9f };
        foreach (var (p, s) in new[] { (new Vector3(0, 1.5f, -6), new Vector3(10, 3, 0.4f)), (new Vector3(-5, 1.5f, -2), new Vector3(0.4f, 3, 8)), (new Vector3(3, 0.5f, -2), new Vector3(1, 1, 1)), (new Vector3(-2, 0.6f, 2), new Vector3(1.2f, 1.2f, 1.2f)) })
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = s }, Position = p, MaterialOverride = wallMat });

        _cam = new Camera3D { Fov = 80f, Near = 0.05f, Current = true };
        AddChild(_cam);
        _rig = new WeaponRig { Motion = _m, ItemProvider = () => _item };
        _cam.AddChild(_rig);
        if (OS.GetEnvironment("LS_ZIELEN") is { Length: > 0 }) { _rig.Aim = 1f; _cam.Fov = 64f; }
        Plan();
    }

    private DirectionalLight3D _sun;
    private Camera3D _obs;
    private int T(float s) => (int)MathF.Round(s * 30f);
    private void At(float s, Action a) => _steps.Add((T(s), a));
    private void Shot(string name) => GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_out, name + ".png"));

    /// <summary>Schlüsselphasen ausholen/treffen/durchziehen: aus dem Clip (Trefferzeit) oder aus der Schwungtabelle.</summary>
    private static float[] KeyPhases(WeaponDef d)
    {
        if (OS.GetEnvironment("LS_PHASEN") is { Length: > 0 } lp) return lp.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (d.SchwungClip != null) return new[] { d.Treffer * 0.55f, d.Treffer, MathF.Min(0.9f, d.Treffer + 0.2f) };
        return WeaponRig.Swings[d.Schwung][1..4].Select(k => k.t).ToArray();
    }

    private void Plan()
    {
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--erste-bilder") >= 0)
        {
            // Ober-QS 10.12.: Vorwärmen darf nichts aufblitzen lassen → die ersten Bilder ab Start (Waffe LS_WAFFEN, sonst Makarov) speichern
            _item = OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } ew ? ew : "makarov_pm"; _clip = true;
            At(1.0f, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--phase-fest") >= 0)
        {
            // Schwungphase einfrieren: zeigt, ob Hand und Waffe ohne Bewegung zusammenpassen
            _obs = new Camera3D { Fov = 40f, Near = 0.02f }; AddChild(_obs);
            float n = 0.3f;
            foreach (var id in (OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } lw ? lw.Split(',') : new[] { "rohr", "machete", "axt" }))
                foreach (var ph in (OS.GetEnvironment("LS_RUHE") == "1" ? new[] { -1f } : Array.Empty<float>()).Concat(KeyPhases(WeaponDefs.Get(id))))
                {
                    var w = id; var p = ph;
                    At(n, () => { _item = w; _rig.DebugPhase = null; });
                    At(n + 1.0f, () => _rig.DebugPhase = p);
                    At(n + 1.5f, () =>
                    {
                        if (_rig.HandGizmo == null) return;
                        foreach (var c in _rig.HandGizmo.GetChildren()) c.QueueFree();
                        var yW = _rig.GripR.GlobalBasis.Y.Normalized();
                        var mi = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.4f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Red, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true } };
                        AddChild(mi); mi.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, yW)), _rig.GripR.GlobalPosition);
                        var yH = _rig.HandAxisFromBone(_rig.HandGizmo.GlobalTransform);
                        var mi2 = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.4f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Lime, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true } };
                        _rig.HandGizmo.AddChild(mi2); mi2.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, yH.Basis.Y.Normalized())), yH.Origin);
                        GD.Print($"GIZMO {w} {p} hand {_rig.HandGizmo.GlobalPosition} grip {_rig.GripR.GlobalPosition}");
                    });
                    At(n + 1.6f, () => { GD.Print($"FEST {w} {p:0.00} links-Abstand {_rig.GripErrL * 1000f:0} mm Handgelenk R {_rig.WristR:0} L {_rig.WristL:0} Clip-Gewicht {_rig.ClipGewicht:0.00} Rest Handgelenk {_rig.ClipRestWrist * 1000f:0} mm Achse {_rig.ClipRestAchse:0.0}° links {_rig.ClipRestWristL * 1000f:0} mm rechts bei {_rig.ClipSchub * 1000f:0} mm, links längs {_rig.ClipDClip * 1000f:0} quer {_rig.ClipLinksQuer * 1000f:0} mm Griff(Kamera) {_cam.ToLocal(_rig.GripR.GlobalPosition)} Rig {_rig.Transform.Origin} Kamera-FOV {_cam.Fov}"); GD.Print("SICHT " + w + " " + p.ToString("0.00") + " Griffmitte " + _rig.GriffMitteMm.ToString("0") + " mm " + _rig.SichtWerte(_cam).text); Shot($"fest_{w}_{p:0.00}"); });
                    At(n + 1.65f, () =>
                    {
                        var t = (OS.GetEnvironment("LS_SEITE_L") == "1" && _rig.GripL != null ? _rig.GripL : _rig.GripR).GlobalPosition; var b = _cam.GlobalBasis;
                        _obs.GlobalTransform = Transform3D.Identity.Translated(t + b * new Vector3(0.6f, 0.15f, -0.5f).Normalized() * 0.35f).LookingAt(t, b * Vector3.Up);
                        _obs.Current = true;
                    });
                    At(n + 1.75f, () => { Shot($"fest_{w}_{p:0.00}_seite"); _cam.Current = true; });
                    n += 1.9f;
                }
            At(n, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--uebergang") >= 0)
        {
            // 9.12.: Übergang Ruhe → Schlag Bild für Bild (Überblendung 0,12 s), Armkipp gegen die Ruhe in Grad
            float n = 0.3f;
            foreach (var id in (OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } lw ? lw.Split(',') : new[] { "axt", "vorschlaghammer" }))
            {
                var w = id; Transform3D ruhe = default;
                At(n, () => _item = w);
                At(n + 2.0f, () => { ruhe = _rig.ArmeLage ?? default; Shot($"uebergang_{w}_0"); });
                At(n + 2.0f + 1f / 30f, () => _rig.Swing());
                for (int k = 1; k <= 8; k++)
                {
                    int kk = k;
                    At(n + 2.0f + (kk + 1) / 30f, () =>
                    {
                        var a = _rig.ArmeLage ?? default; float grad = Mathf.RadToDeg(ruhe.Basis.GetRotationQuaternion().AngleTo(a.Basis.GetRotationQuaternion()));
                        GD.Print($"UEBERGANG {w} Bild {kk} ({kk / 30f:0.000} s) Arme gegen Ruhe {grad:0.0}° Versatz {(a.Origin - ruhe.Origin).Length() * 1000f:0} mm Überblendung {_rig.ClipBlend:0.00}");
                        Shot($"uebergang_{w}_{kk}");
                    });
                }
                n += 2.0f + 10f / 30f + 0.5f;
            }
            At(n, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--ziehen") >= 0)
        {
            // 9.12.: Ziehen/Wegstecken-Clips in Echtzeit: von der Faust zur Waffe und zurück, Bilder alle 0,1 s
            float n = 0.3f;
            foreach (var id in (OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } lw ? lw.Split(',') : new[] { "rohr", "axt" }))
            {
                var w = id;
                At(n, () => _item = "faust");
                n += 1.0f;
                At(n, () => _item = w);
                for (int k = 1; k <= 9; k++) { int kk = k; At(n + kk * 0.1f, () => { GD.Print($"ZIEHEN {w} {kk * 0.1f:0.0} s Gewicht {_rig.ClipGewicht:0.00} Rest {_rig.ClipRestWrist * 1000f:0} mm"); Shot($"ziehen_{w}_{kk}"); }); }
                n += 1.5f;
                At(n, () => _item = "faust");
                for (int k = 1; k <= 3; k++) { int kk = k; At(n + kk * 0.067f, () => Shot($"wegstecken_{w}_{kk}")); }
                n += 0.8f;
            }
            At(n, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--masstab") >= 0)
        {
            // Maßstab (QS-Liste M): Waffen aufrecht neben 1-m-Block und 1,80-m-Spieler, Seitenansicht orthografisch
            _rig.QueueFree();
            foreach (var ch in GetChildren()) if (ch is MeshInstance3D bm && bm.Mesh is BoxMesh) bm.Visible = false;   // Kulisse aus
            var mat = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.72f, 0.66f), Roughness = 0.9f };
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One }, Position = new Vector3(-1.2f, 0.5f, 0f), MaterialOverride = mat });
            AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.22f, Height = 1.8f }, Position = new Vector3(-0.3f, 0.9f, 0f), MaterialOverride = mat });
            if (OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } lwf && WeaponDefs.Get(lwf.Split(',')[0]) is { Fern: true } fd)
            {
                // Schusswaffe: reine Seitenansicht (Kamera senkrecht zur Laufachse), 20-cm-Latte mit Zentimeterteilung, Ecke des 1-m-Blocks
                foreach (var ch in GetChildren()) if (ch is MeshInstance3D cm && cm.Mesh is CapsuleMesh) cm.Visible = false;
                var g = GD.Load<PackedScene>(fd.Modell).Instantiate<Node3D>(); AddChild(g);
                foreach (var n in g.FindChildren("Magazin_Lang", "", true, false)) ((Node3D)n).Visible = false;
                g.RotationDegrees = new Vector3(0, 90, 0);
                var bb = new Aabb(); bool f0 = true;
                foreach (var mi in g.FindChildren("*", "MeshInstance3D", true, false)) { if (!((Node3D)mi).IsVisibleInTree()) continue; var w = ((Node3D)mi).GlobalTransform * ((MeshInstance3D)mi).GetAabb(); bb = f0 ? w : bb.Merge(w); f0 = false; }
                g.Position += new Vector3(-bb.Position.X, 1.0f + 0.03f - bb.Position.Y, -bb.GetCenter().Z);
                GD.Print($"MASSSTAB {fd.Id} Länge {bb.Size.X:0.000} Höhe {bb.Size.Y:0.000} Breite {bb.Size.Z:0.000} m (ohne Anbauteile)");
                var dunkel = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.1f, 0.1f) }; var hell = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.95f, 0.9f) };
                for (int ci = 0; ci < 20; ci++)
                    AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.01f, ci % 5 == 4 ? 0.012f : 0.008f, 0.004f) }, Position = new Vector3(ci * 0.01f + 0.005f, 1.0f + 0.012f, 0.05f), MaterialOverride = ci % 2 == 0 ? dunkel : hell });
                foreach (var ch in GetChildren()) if (ch is MeshInstance3D bm2 && bm2.Mesh is BoxMesh { Size.X: 1f }) bm2.Position = new Vector3(-0.5f - 0.03f, 0.5f, 0f);
                var mc = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 0.36f, Position = new Vector3(0.10f, 1.08f, 2f) };
                AddChild(mc); mc.Current = true;   // eigene Kamera: die Vorschau-Kamera wird jedes Bild bewegt
                At(1.0f, () => Shot($"masstab_{fd.Id}"));
                At(1.2f, () => GetTree().Quit());
                return;
            }
            float x = 0.4f;
            foreach (var id in new[] { "rohr", "machete", "axt", "keule", "vorschlaghammer", "spitzhacke", "schaufel" })
            {
                var m = GD.Load<PackedScene>(WeaponDefs.Get(id).Modell).Instantiate<Node3D>();
                AddChild(m);
                var aabb = new Aabb(); bool first = true;
                foreach (var mi in m.FindChildren("*", "MeshInstance3D", true, false))
                {
                    var b = ((MeshInstance3D)mi).GetAabb(); var tr = ((Node3D)mi).GlobalTransform;
                    var w = tr * b; aabb = first ? w : aabb.Merge(w); first = false;
                }
                // längste Achse nach oben stellen
                var sz = aabb.Size;
                if (sz.Z >= sz.Y && sz.Z >= sz.X) m.RotationDegrees = new Vector3(-90, 0, 0);
                else if (sz.X > sz.Y) m.RotationDegrees = new Vector3(0, 0, 90);
                Aabb Box() { var bb = new Aabb(); bool f1 = true; foreach (var mi in m.FindChildren("*", "MeshInstance3D", true, false)) { var w = ((Node3D)mi).GlobalTransform * ((MeshInstance3D)mi).GetAabb(); bb = f1 ? w : bb.Merge(w); f1 = false; } return bb; }
                var bz = Box(); if (bz.Size.Z > bz.Size.X) m.RotateY(Mathf.Pi * 0.5f);   // breite Seite zur Kamera
                var aabb2 = new Aabb(); first = true;
                foreach (var mi in m.FindChildren("*", "MeshInstance3D", true, false))
                {
                    var w = ((Node3D)mi).GlobalTransform * ((MeshInstance3D)mi).GetAabb(); aabb2 = first ? w : aabb2.Merge(w); first = false;
                }
                m.Position += new Vector3(x - aabb2.Position.X, -aabb2.Position.Y, -aabb2.GetCenter().Z);
                GD.Print($"MASSSTAB {id} B {aabb2.Size.X:0.000} H {aabb2.Size.Y:0.000} T {aabb2.Size.Z:0.000} m");
                x += aabb2.Size.X + 0.18f;
            }
            _cam.Projection = Camera3D.ProjectionType.Orthogonal; _cam.KeepAspect = Camera3D.KeepAspectEnum.Width; _cam.Size = x + 2.6f;
            _cam.Position = new Vector3((x - 1.8f) * 0.5f + 0.35f, (x + 2.6f) * 9f / 32f - 0.05f, 6f); _cam.Rotation = Vector3.Zero;
            At(1.0f, () => Shot("masstab_nahkampf"));
            At(1.2f, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--lage-suchen") >= 0)
        {
            // Stielrichtung und Handfläche suchen, bei denen das Handgelenk (rechts, dann links) fast gerade bleibt
            float n1 = 0.3f;
            foreach (var id in (OS.GetEnvironment("LS_LAGE") is { Length: > 0 } ll ? ll.Split(",") : new[] { "faust", "rohr", "axt" }))
            {
                var w = id;
                At(n1, () => { _item = w; _rig.DebugHalt = null; _rig.DebugRot = null; });
                n1 += 0.6f;
                for (int a = 0; a < 12; a++)
                    for (int b = 0; b < 5; b++)
                        for (int cc = 0; cc < 6; cc++)
                        {
                            float az = a * Mathf.Tau / 12f, el = Mathf.DegToRad(10 + b * 18), rr = cc * Mathf.Tau / 6f;
                            var st = new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az));
                            var t1 = st.Cross(Vector3.Forward).Normalized(); var t2 = st.Cross(t1);
                            var fl = t1 * Mathf.Cos(rr) + t2 * Mathf.Sin(rr);
                            At(n1, () => { _rig.DebugLageStiel = st; _rig.DebugLageFlaeche = fl; });
                            At(n1 + 0.05f, () => GD.Print($"LAGE {w} stiel [{st.X:0.00}, {st.Y:0.00}, {st.Z:0.00}] flaeche [{fl.X:0.00}, {fl.Y:0.00}, {fl.Z:0.00}] R {_rig.WristRWunsch:0} L {_rig.WristLWunsch:0} WZ {_rig.WeaponLocal.Basis.Z.Normalized().Z:0.00} WY {_rig.WeaponLocal.Basis.Y.Normalized().Y:0.00} ABZUG {_rig.TriggerGap * 1000f:0}"));
                            n1 += 0.0667f;
                        }
                At(n1, () => { _rig.DebugLageStiel = null; _rig.DebugLageFlaeche = null; });
                n1 += 0.2f;
            }
            At(n1, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--halt-einmessen") >= 0)
        {
            // Haltelage so einmessen, dass das Handgelenk gerade bleibt: Waffe folgt der begrenzten Hand, Ergebnis übernehmen
            float n0 = 0.3f;
            foreach (var id in new[] { "faust", "keule", "rohr", "machete", "axt", "vorschlaghammer", "spitzhacke", "schaufel" })
            {
                var w = id;
                At(n0, () => { _item = w; _rig.DebugHalt = null; _rig.DebugRot = null; });
                for (int k = 0; k < 6; k++)
                    At(n0 + 0.5f + k * 0.25f, () =>
                    {
                        var t = _rig.WeaponLocal;
                        var e = t.Basis.Orthonormalized().GetEuler() * (180f / Mathf.Pi);
                        _rig.DebugRot = e; _rig.DebugHalt = t.Origin;
                    });
                At(n0 + 2.2f, () => { var t = _rig.WeaponLocal; var e = t.Basis.Orthonormalized().GetEuler() * (180f / Mathf.Pi);
                    GD.Print($"HALT {w} pos [{t.Origin.X:0.000}, {t.Origin.Y:0.000}, {t.Origin.Z:0.000}] rot [{e.X:0}, {e.Y:0}, {e.Z:0}] handgelenk R {_rig.WristR:0} L {_rig.WristL:0}"); });
                n0 += 2.5f;
            }
            At(n0, () => GetTree().Quit());
            return;
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--nah") >= 0)
        {
            // Nahaufnahmen der rechten Hand aus vier Richtungen (Griffprüfung)
            float n = 0.3f;
            // Beobachterkamera: Hände in ihrer echten Haltelage von außen ansehen (QS: Ego, seitlich, unten)
            var obs = new Camera3D { Fov = 40f, Near = 0.02f };
            AddChild(obs);
            void View(string w, string v, Vector3 dirCam, Vector3 upCam)
            {
                var b = _cam.GlobalBasis;
                var t = _rig.GripR.GlobalPosition;
                float dist = 0.3f;
                if (_rig.GripL != null) { t = (t + _rig.GripL.GlobalPosition) * 0.5f; dist = 0.5f; }
                var pos = t + b * dirCam.Normalized() * dist;
                obs.GlobalTransform = Transform3D.Identity.Translated(pos).LookingAt(t, b * upCam);
                obs.Current = true;
            }
            foreach (var id in (OS.GetEnvironment("LS_WAFFEN") is { Length: > 0 } lw2 ? lw2.Split(',') : new[] { "faust", "rohr", "machete", "axt" }))
            {
                var w = id;
                At(n, () => { _item = w; _rig.DebugHalt = null; _rig.DebugRot = null; _cam.Current = true; });
                if (OS.GetEnvironment("LS_NACHLADEN") is { Length: > 0 }) At(n + 0.58f, () => _rig.Reload(WeaponDefs.Get(w).Nachladen, true));   // Ego bei 25 %, Seite 30 %, innen 39 %, unten 49 %, Gegenlicht 63 %
                At(n + 1.0f, () => ArmRig.DebugOut = true); At(n + 1.04f, () => ArmRig.DebugOut = false);
                At(n + 1.1f, () => { GD.Print($"AUGE-GRIFF {w} {(_rig.GripR.GlobalPosition - _cam.GlobalPosition).Length():0.000} m ABZUG {_rig.TriggerGap * 1000f:0.0} mm WAFFE-Z {_rig.WeaponLocal.Basis.Z} Y {_rig.WeaponLocal.Basis.Y} GRIFF-Y {(_rig.GlobalBasis.Inverse() * _rig.GripR.GlobalBasis).Y} Z {(_rig.GlobalBasis.Inverse() * _rig.GripR.GlobalBasis).Z}"); GD.Print($"VISIER {w} Zielen {_rig.Aim:0.0} Abstand Visierlinie {_rig.SightOffset() * 1000f:0.0} mm Korrektur {_rig.AimCorr}"); GD.Print($"HANDGELENK {w} ruhe R {_rig.WristR:0} L {_rig.WristL:0} (Wunsch {_rig.WristRWunsch:0}/{_rig.WristLWunsch:0})"); Shot($"nah_{w}_ego"); });
                At(n + 1.2f, () => View(w, "seite", new Vector3(1f, 0.2f, -0.9f), Vector3.Up));
                At(n + 1.3f, () => Shot($"nah_{w}_seite"));
                At(n + 1.4f, () => View(w, "innen", new Vector3(-1f, 0.25f, -0.2f), Vector3.Up));
                At(n + 1.5f, () => Shot($"nah_{w}_innen"));
                At(n + 1.6f, () => View(w, "unten", new Vector3(0.1f, -1f, -0.15f), Vector3.Forward));
                At(n + 1.7f, () => Shot($"nah_{w}_unten"));
                At(n + 1.8f, () => { _cam.Current = true; _sun.RotationDegrees = new Vector3(-20f, 180f, 0f); });   // Gegenlicht: Sonne von vorn
                At(n + 1.9f, () => Shot($"nah_{w}_gegenlicht"));
                At(n + 1.95f, () => _sun.RotationDegrees = new Vector3(-40f, 140f, 0f));
                n += 2.1f;
            }
            At(n, () => GetTree().Quit());
            return;
        }
        // Standbilder je Waffe
        float t = 0.5f;
        foreach (var id in new[] { "faust", "keule", "rohr", "machete", "axt", "vorschlaghammer", "spitzhacke", "schaufel" })
        {
            var w = id; var def = WeaponDefs.Get(w);
            At(t, () => _item = w);
            At(t + 1.0f, () => Shot($"halt_{w}"));
            At(t + 1.05f, () => _rig.Swing());
            float d = def.Dauer;
            var keys = KeyPhases(def);
            At(t + 1.05f + d * keys[0], () => { GD.Print($"HANDGELENK {w} ausholen R {_rig.WristR:0} L {_rig.WristL:0} (Wunsch {_rig.WristRWunsch:0}/{_rig.WristLWunsch:0})"); Shot($"schwung_{w}_1_ausholen"); });
            At(t + 1.05f + d * keys[1] - 0.04f, () => ArmRig.DebugOut = true); At(t + 1.05f + d * keys[1], () => { ArmRig.DebugOut = false; GD.Print($"HANDGELENK {w} treffen R {_rig.WristR:0} L {_rig.WristL:0} (Wunsch {_rig.WristRWunsch:0}/{_rig.WristLWunsch:0})"); Shot($"schwung_{w}_2_treffen"); });
            At(t + 1.05f + d * keys[2], () => Shot($"schwung_{w}_3_durchziehen"));
            t += 2.0f + d;
        }
        if (_nurBilder) { At(t, () => GetTree().Quit()); return; }
        // Clip mit Stahlrohr und Axt
        float c = t;
        At(c, () => { _item = "rohr"; _clip = true; _pos = new Vector3(0, 0, 6); _yaw = 0; });
        At(c + 1.5f, () => _m.Velocity = new Vector3(0, 0, -4.4f));
        At(c + 3.5f, () => { _m.Velocity = new Vector3(0, 0, -7.2f); _m.Sprinting = true; });
        At(c + 5.5f, () => { _m.Velocity = Vector3.Zero; _m.Sprinting = false; _pos = new Vector3(0, 0, 6); });
        At(c + 6.0f, () => _look = 1);
        At(c + 7.6f, () => _look = 0);
        At(c + 8.0f, () => { _vy = 5.4f; _m.OnFloor = false; });
        At(c + 9.6f, () => _rig.Swing());
        At(c + 10.4f, () => _rig.Swing());
        At(c + 11.4f, () => _item = "axt");
        At(c + 12.4f, () => _rig.Swing());
        At(c + 13.4f, () => _m.Velocity = new Vector3(-2.5f, 0, -3f));
        At(c + 15.0f, () => { _m.Velocity = Vector3.Zero; _item = "faust"; });
        At(c + 16.0f, () => _rig.Swing());
        At(c + 16.6f, () => _rig.Swing());
        At(c + 17.6f, () => GetTree().Quit());
    }

    private int _look;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        while (_step < _steps.Count && _steps[_step].at <= _frame) { _steps[_step].a(); _step++; }
        if (_look == 1) { _yaw = MathF.Sin((_frame % 48) / 48f * Mathf.Tau) * 0.6f; _pitch = -0.08f + MathF.Sin((_frame % 32) / 32f * Mathf.Tau) * 0.15f; }
        if (!_m.OnFloor)
        {
            _vy -= 20f * dt; _y += _vy * dt;
            if (_y <= 1.66f) { _y = 1.66f; _m.OnFloor = true; _vy = 0; }
            _m.Velocity = new Vector3(_m.Velocity.X, _vy, _m.Velocity.Z);
        }
        else if (_m.Velocity.Y != 0) _m.Velocity = new Vector3(_m.Velocity.X, 0, _m.Velocity.Z);
        _pos += new Vector3(_m.Velocity.X, 0, _m.Velocity.Z).Rotated(Vector3.Up, _yaw) * dt;
        float hv = new Vector2(_m.Velocity.X, _m.Velocity.Z).Length();
        float bob = _m.OnFloor ? MathF.Sin(_frame * dt * hv * 1.6f * 2f) * 0.025f * Math.Min(1f, hv / 4f) : 0;
        _cam.GlobalTransform = new Transform3D(new Basis(Vector3.Up, _yaw) * new Basis(Vector3.Right, _pitch), _pos + new Vector3(0, _y + bob, 0));
        if (_clip) GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_out, "clip", $"{_frame:00000}.png"));
        _frame++;
    }
}
