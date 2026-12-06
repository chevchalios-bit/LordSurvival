using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>Bewegungszustand der Spielfigur, den die Waffe in der Hand mitmacht.</summary>
public interface IWeaponMotion
{
    Vector3 Velocity { get; }
    bool OnFloor { get; }
    bool Sprinting { get; }
    bool Crouching { get; }
    /// <summary>Klettern, Leiter oder Schwimmen: Waffe wird weggenommen.</summary>
    bool HandsBusy { get; }
}

/// <summary>
/// Waffe und Arme in der Ich-Sicht (Waffen-Plan W1). Hängt an der Kamera.
/// Feste Haltelage je Waffe aus data/waffen.json, darüber eine prozedurale Schicht aus gedämpften Federn:
/// Nachziehen bei Mausbewegung, Wippen im Schritttakt, Sprinthaltung, Seitenneigung, Fallen und Einsacken bei der Landung,
/// Ducken, Atmen, Ziehen/Wegstecken und der Schwung je Waffenart. Die Hände greifen per IK an die Griffmarker der Waffe.
/// Kosten: ein Skelett mit ~60 Knochen, 2 Meshes, keine Schatten.
/// </summary>
public partial class WeaponRig : Node3D
{
    public const string ArmsScene = "res://assets/waffen/arme/spieler_arme.glb";
    public const string VmShader = "res://assets/waffen/viewmodel.gdshader";

    /// <summary>Liefert die Gegenstands-Id der Waffe in der Hand (null = Fäuste).</summary>
    public Func<string> ItemProvider;
    public IWeaponMotion Motion;
    /// <summary>Stärke von Wippen und Nachziehen (Menü, 0–1,5).</summary>
    public float MotionScale = 1f;
    /// <summary>Nur Vorschau: Haltelage ersetzen (Nahaufnahme der Hände).</summary>
    public Vector3? DebugHalt;
    public Vector3? DebugRot;

    public WeaponDef Def { get; private set; } = new();
    public bool Swinging => _swingT >= 0;
    /// <summary>Fortschritt des laufenden Schwungs 0–1, sonst -1.</summary>
    public float? DebugPhase;
    public BoneAttachment3D HandGizmo;
    public float GripErrL;   // Rest-Abstand linke Hand zum Griff (m), Prüfwert
    /// <summary>Prüfhilfe: Griffrahmen, wie ihn der gerenderte Handknochen (global) vorgibt.</summary>
    public Transform3D HandAxisFromBone(Transform3D handGlobal)
    {
        _ik.R.Poses.TryGetValue(Def.Griff ?? "", out var gp);
        var gr = gp?.GripRest ?? _ik.R.GripRest; var palm = gp?.Palm ?? _ik.R.Palm;
        var m = handGlobal.Basis.Orthonormalized() * (_sk.GlobalTransform.Basis * _ik.R.GHand.Basis).Orthonormalized().Inverse();
        return new Transform3D(m * _sk.GlobalTransform.Basis.Orthonormalized() * gr, handGlobal.Origin + m * (_sk.GlobalTransform.Basis * (palm - _ik.R.GHand.Origin)));
    }
    public float SwingPhase => DebugPhase ?? (_swingT < 0 ? -1f : Math.Clamp(_swingT / MathF.Max(0.05f, Def.Dauer), 0f, 1f));

    private Node3D _arms; private Skeleton3D _sk; private ArmRig _ik;
    private readonly Node3D _weapon = new() { Name = "Waffe" };
    private Node3D _model, _gripR, _gripL;
    /// <summary>Griffmarker der Hände (für Vorschau und spätere Effekte), GripL null bei einhändig.</summary>
    public Node3D GripR => _gripR; public Node3D GripL => _gripL;
    /// <summary>Gewünschte Handgelenk-Abwinkelung der letzten Lösung (Grad, vor Begrenzung) für Prüfungen.</summary>
    public float WristR, WristL, WristRWunsch, WristLWunsch;   // gesetzter Handgelenkwinkel (begrenzt) und ungebremster Wunsch
    public Vector3? DebugLageStiel, DebugLageFlaeche;
    public float? DebugDrehung;
    /// <summary>Lage der Waffe relativ zum Rig nach der Lösung (für das Einmessen der Haltelagen).</summary>
    public Transform3D WeaponLocal => _weapon.Transform;
    private readonly Node3D _virtR = new() { Name = "FaustR" }, _virtL = new() { Name = "FaustL" }, _restL = new() { Name = "RuheL" };
    private string _curId = "\0", _wantId;
    private float _equip = 0f;     // 0 weg, 1 bereit
    private float _swingT = -1f;
    private int _punchSide;

    // Federn
    private Spring3 _swayPos, _swayRot, _movePos, _moveRot, _land;
    private float _bobPhase, _sprintBlend, _crouchBlend, _airBlend, _time;
    private Basis _prevCam; private bool _hasPrev;
    private bool _wasFloor = true; private float _prevVy;

    private static Shader _shader;
    private static readonly Dictionary<string, PackedScene> _scenes = new();

    public override void _Ready()
    {
        ProcessPriority = -100;   // vor dem Skelett rechnen, damit Hand und Waffe im selben Bild stehen
        Name = "WeaponRig";
        AddChild(_weapon); AddChild(_virtL); AddChild(_restL);
        _weapon.AddChild(_virtR);
        _restL.Position = new Vector3(-0.30f, -0.70f, -0.02f);
        _restL.Basis = Basis.FromEuler(new Vector3(0, 0, Mathf.DegToRad(-90)));
        _shader ??= GD.Load<Shader>(VmShader);
        var ps = GD.Load<PackedScene>(ArmsScene);
        if (ps != null)
        {
            _arms = ps.Instantiate<Node3D>();
            AddChild(_arms);
            // Modell blickt nach +Z → umdrehen; Augenpunkt der Spielerfigur (0, 1,618, 0,137) liegt auf der Kamera
            _arms.Basis = new Basis(Vector3.Up, Mathf.Pi);
            _arms.Position = new Vector3(0f, -1.66f, 0.10f);   // Augenhöhe Spielerfigur v2 (1,80 m)
            _sk = FindSkeleton(_arms);
            if (OS.HasEnvironment("LS_HANDACHSE") && _sk != null)
            {
                // Prüfhilfe: roter Stab am Handknochen entlang der erwarteten Stielachse
                var ba = new BoneAttachment3D { BoneName = "hand_r" }; _sk.AddChild(ba); HandGizmo = ba;
            }
            if (_sk != null) { _ik = new ArmRig(_sk); LoadClipGrips(_ik); }
            Prepare(_arms);
        }
        WeaponDefs.Load();
    }

    private static Skeleton3D FindSkeleton(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) { var r = FindSkeleton(c); if (r != null) return r; }
        return null;
    }

    /// <summary>Materialien auf den Ich-Sicht-Shader umstellen, keine Schatten.</summary>
    private static void Prepare(Node n)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
        {
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mi.ExtraCullMargin = 2f;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var sm = new ShaderMaterial { Shader = _shader };
                if (OS.GetEnvironment("LS_VM_TIEFE") is { Length: > 0 } vt) sm.SetShaderParameter("depth_scale", float.Parse(vt, System.Globalization.CultureInfo.InvariantCulture));
                if (mi.GetActiveMaterial(i) is BaseMaterial3D b)
                {
                    sm.SetShaderParameter("albedo", b.AlbedoColor);
                    if (b.AlbedoTexture != null) sm.SetShaderParameter("albedo_tex", b.AlbedoTexture);
                    if (b.NormalEnabled && b.NormalTexture != null) { sm.SetShaderParameter("normal_tex", b.NormalTexture); sm.SetShaderParameter("use_normal", true); }
                    if (b.RoughnessTexture != null) sm.SetShaderParameter("rough_tex", b.RoughnessTexture);
                    sm.SetShaderParameter("roughness", b.Roughness);
                    sm.SetShaderParameter("metallic", b.Metallic);
                }
                mi.SetSurfaceOverrideMaterial(i, sm);
            }
        }
        foreach (var c in n.GetChildren()) Prepare(c);
    }

    private static Node3D FindNode(Node n, string name)
    {
        if (n is Node3D a && a.Name == name) return a;
        foreach (var c in n.GetChildren()) { var r = FindNode(c, name); if (r != null) return r; }
        return null;
    }

    private void SetWeapon(string id)
    {
        _curId = id;
        Def = WeaponDefs.Get(id);
        _model?.QueueFree(); _model = null; _gripR = _virtR; _gripL = null;
        if (!string.IsNullOrEmpty(Def.Modell))
        {
            if (!_scenes.TryGetValue(Def.Modell, out var ps)) _scenes[Def.Modell] = ps = GD.Load<PackedScene>(Def.Modell);
            if (ps != null)
            {
                _model = ps.Instantiate<Node3D>();
                _weapon.AddChild(_model);
                Prepare(_model);
                _gripR = FindNode(_model, "Hand_R") ?? _virtR;
                _gripL = Def.Haende >= 2 ? FindNode(_model, "Hand_L") : null;
            }
        }
        else if (Def.Klasse == "faust") _gripL = _virtL;
        // Faust: Griff liegt im Handrücken-Rahmen, Faust zeigt nach vorn
        _virtR.Transform = new Transform3D(FistBasis(-1f), Vector3.Zero);
        _virtL.Transform = new Transform3D(FistBasis(1f), FistL);
    }

    private static readonly Vector3 FistL = new(-0.17f, -0.09f, -0.27f);
    /// <summary>Faust: Zeigefinger vorn oben, Handfläche zur Mitte (side -1 rechts, +1 links).</summary>
    private static Basis FistBasis(float side)
    {
        // Knöchellinie fast senkrecht (Zeigefinger oben, leicht zur Mitte), Handfläche zur Mitte: Finger zeigen nach vorn
        var y = new Vector3(0.3f * side, 0.95f, 0.1f).Normalized();
        var z = new Vector3(side, 0f, 0f); z = (z - y * z.Dot(y)).Normalized();
        return new Basis(y.Cross(z), y, z);
    }

    /// <summary>Startet einen Schwung. Gibt false zurück, wenn noch einer läuft oder die Waffe nicht bereit ist.</summary>
    public bool Swing()
    {
        if (_swingT >= 0 || _equip < 0.8f) return false;
        _swingT = 0f;
        if (Def.Klasse == "faust") _punchSide ^= 1;
        return true;
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.05f);
        _time += dt;
        bool busy = Motion?.HandsBusy ?? false;
        _wantId = busy ? "\u0001" : (ItemProvider?.Invoke() is { } it && WeaponDefs.Has(it) ? it : "faust");

        // Ziehen und Wegstecken
        if (_wantId != _curId)
        {
            _equip = MathF.Max(0f, _equip - dt / 0.18f);
            if (_equip <= 0f) { if (_wantId == "\u0001") { _curId = _wantId; Def = WeaponDefs.Get("faust"); _model?.QueueFree(); _model = null; } else SetWeapon(_wantId); _swingT = -1; }
        }
        else if (_curId != "\u0001") _equip = MathF.Min(1f, _equip + dt / 0.28f);
        Visible = _curId != "\u0001" || _equip > 0f;

        if (_swingT >= 0) { _swingT += dt; if (_swingT >= Def.Dauer) _swingT = -1; }

        UpdateMotion(dt);
        ApplyPose();
        SolveArms();
    }

    private void UpdateMotion(float dt)
    {
        // Blick: Drehung der Kamera seit dem letzten Bild
        var cam = GetParent<Node3D>()?.GlobalBasis ?? Basis.Identity;
        Vector2 look = Vector2.Zero;
        if (_hasPrev)
        {
            var d = (_prevCam.Inverse() * cam).GetEuler();
            look = new Vector2(Wrap(d.Y), Wrap(d.X)) / MathF.Max(dt, 1e-4f);   // rad/s
        }
        _prevCam = cam; _hasPrev = true;
        look = look.LimitLength(12f) * MotionScale;

        var vel = Motion?.Velocity ?? Vector3.Zero;
        var yawB = new Basis(Vector3.Up, cam.GetEuler().Y);
        var lv = yawB.Inverse() * vel;
        float speed = new Vector2(lv.X, lv.Z).Length();
        bool floor = Motion?.OnFloor ?? true;
        bool sprint = (Motion?.Sprinting ?? false) && speed > 3f && _swingT < 0;

        // Nachziehen: Waffe bleibt hinter der Blickbewegung zurück
        var swayPosT = new Vector3(-look.X * 0.0045f, look.Y * 0.004f, 0).LimitLength(0.035f);
        var swayRotT = new Vector3(look.Y * 0.035f, look.X * 0.045f, look.X * 0.03f).LimitLength(0.25f);
        _swayPos.Step(swayPosT, 9f, 0.55f, dt);
        _swayRot.Step(swayRotT, 8f, 0.5f, dt);

        // Schritt-Wippen: Phase folgt der zurückgelegten Strecke (zwei Schritte = 2π)
        if (floor) _bobPhase += speed * dt * (sprint ? 1.55f : 1.3f);
        float amp = floor ? Math.Clamp(speed / 4.4f, 0f, 1.7f) * MotionScale : 0f;
        _sprintBlend = Mathf.MoveToward(_sprintBlend, sprint ? 1f : 0f, dt * 5f);
        _crouchBlend = Mathf.MoveToward(_crouchBlend, (Motion?.Crouching ?? false) ? 1f : 0f, dt * 6f);
        _airBlend = Mathf.MoveToward(_airBlend, floor ? 0f : 1f, dt * 4f);
        float bx = MathF.Sin(_bobPhase) * 0.011f * amp, by = -MathF.Abs(MathF.Cos(_bobPhase)) * 0.009f * amp;
        float s = _sprintBlend;
        var movePosT = new Vector3(bx * (1 + s), by * (1 + s * 1.3f), 0)
                     + new Vector3(-0.03f, -0.05f, 0.05f) * s
                     + new Vector3(-0.012f, -0.018f, 0.01f) * _crouchBlend
                     + new Vector3(0, Math.Clamp(-vel.Y * 0.006f, -0.03f, 0.04f), 0) * _airBlend
                     + new Vector3(0, MathF.Sin(_time * 1.7f) * 0.0022f, 0) * (1f - Math.Min(1f, speed / 2f));
        var moveRotT = new Vector3(Mathf.DegToRad(-18f) * s + MathF.Cos(_bobPhase * 2f) * 0.012f * amp,
                                   Mathf.DegToRad(32f) * s + bx * 1.2f,
                                   -lv.X * 0.02f * MotionScale + Mathf.DegToRad(-12f) * s + Mathf.DegToRad(5f) * _crouchBlend + bx * 2.2f);
        _movePos.Step(movePosT, 10f, 0.7f, dt);
        _moveRot.Step(moveRotT, 9f, 0.7f, dt);

        // Landung: Stoß nach unten, federt nach
        if (floor && !_wasFloor && _prevVy < -2f) _land.V += new Vector3(0, Math.Clamp(_prevVy * 0.09f, -1.6f, 0), 0);
        _wasFloor = floor; _prevVy = vel.Y;
        _land.Step(Vector3.Zero, 7f, 0.42f, dt);
    }

    private static float Wrap(float a) { while (a > Mathf.Pi) a -= Mathf.Tau; while (a < -Mathf.Pi) a += Mathf.Tau; return a; }

    // Schwungabläufe: (Zeit 0–1, Lage, Drehung in Grad Nicken/Gieren/Rollen)
    internal static readonly Dictionary<string, (float t, Vector3 p, Vector3 r)[]> Swings = new()
    {
        ["quer"] = new[] { (0f, Vector3.Zero, Vector3.Zero), (0.30f, new Vector3(0.03f, 0.02f, 0.03f), new Vector3(10, -25, -30)), (0.46f, new Vector3(-0.09f, -0.02f, -0.20f), new Vector3(-20, 10, 50)), (0.62f, new Vector3(-0.18f, -0.04f, -0.08f), new Vector3(-20, 40, 65)), (1f, Vector3.Zero, Vector3.Zero) },
        ["schraeg"] = new[] { (0f, Vector3.Zero, Vector3.Zero), (0.28f, new Vector3(0.02f, 0.04f, 0.03f), new Vector3(15, -15, -25)), (0.44f, new Vector3(-0.09f, -0.04f, -0.20f), new Vector3(-25, 20, 30)), (0.6f, new Vector3(-0.16f, -0.12f, -0.08f), new Vector3(-40, 30, 55)), (1f, Vector3.Zero, Vector3.Zero) },
        ["oben"] = new[] { (0f, Vector3.Zero, Vector3.Zero), (0.34f, new Vector3(0.0f, 0.02f, -0.02f), new Vector3(18, 0, 0)), (0.52f, new Vector3(-0.03f, -0.10f, -0.25f), new Vector3(-95, 4, 0)), (0.66f, new Vector3(-0.03f, -0.20f, -0.18f), new Vector3(-125, 5, 4)), (1f, Vector3.Zero, Vector3.Zero) },
        ["stoss"] = new[] { (0f, Vector3.Zero, Vector3.Zero), (0.25f, new Vector3(0.02f, -0.02f, 0.07f), new Vector3(4, 0, 0)), (0.42f, new Vector3(-0.09f, 0.07f, -0.34f), new Vector3(-6, 8, 0)), (0.58f, new Vector3(-0.09f, 0.06f, -0.32f), new Vector3(-6, 8, 0)), (1f, Vector3.Zero, Vector3.Zero) },
    };

    private static (Vector3 p, Vector3 r) Sample((float t, Vector3 p, Vector3 r)[] k, float u)
    {
        for (int i = 1; i < k.Length; i++)
            if (u <= k[i].t)
            {
                float f = (u - k[i - 1].t) / MathF.Max(1e-4f, k[i].t - k[i - 1].t);
                f = f * f * (3 - 2 * f);
                return (k[i - 1].p.Lerp(k[i].p, f), k[i - 1].r.Lerp(k[i].r, f));
            }
        return (k[^1].p, k[^1].r);
    }

    private void ApplyPose()
    {
        var pos = DebugHalt ?? Def.HaltPos; var rotDeg = DebugRot ?? Def.HaltRot;
        Vector3 sp = Vector3.Zero, sr = Vector3.Zero;
        if ((_swingT >= 0 || DebugPhase != null) && Swings.TryGetValue(Def.Schwung, out var keys))
        {
            (sp, sr) = Sample(keys, SwingPhase);
            if (Def.Klasse == "faust" && _punchSide == 1) { sp.X = -sp.X; }
        }
        float e = 1f - _equip; e *= e;
        var offP = _swayPos.X + _movePos.X + _land.X + sp + new Vector3(0.03f, -0.32f, 0.05f) * e;
        var offR = _swayRot.X + _moveRot.X + new Vector3(Mathf.DegToRad(sr.X), Mathf.DegToRad(sr.Y), Mathf.DegToRad(sr.Z)) + new Vector3(Mathf.DegToRad(-55f), Mathf.DegToRad(10f), 0) * e;
        var hold = Basis.FromEuler(new Vector3(Mathf.DegToRad(rotDeg.X), Mathf.DegToRad(rotDeg.Y), Mathf.DegToRad(rotDeg.Z)));
        var lageS = DebugLageStiel ?? Def.GriffStiel; var lageF = DebugLageFlaeche ?? Def.GriffFlaeche;
        if (DebugRot == null && lageS is Vector3 st && lageF is Vector3 fl)
        {
            // Lage über die Hand vorgeben: Griffrahmen (Y Stiel, Z Handfläche → Stiel), Waffe = Rahmen · Marker⁻¹
            var y = st.Normalized(); var z = (fl - y * fl.Dot(y)).Normalized();
            var frame = new Basis(y.Cross(z), y, z);
            var marker = (_weapon.GlobalBasis.Orthonormalized().Inverse() * _gripR.GlobalBasis.Orthonormalized()).Orthonormalized();
            hold = frame * marker.Inverse();
        }
        _weapon.Transform = new Transform3D(Basis.FromEuler(offR) * hold, pos + offP);
        if (!_weapon.Transform.IsFinite()) GD.PrintErr($"WAFFE NaN offP={offP} offR={offR} sway={_swayPos.X}/{_swayRot.X} move={_movePos.X}/{_moveRot.X} land={_land.X} sp={sp}");
        // linke Faust bewegt sich mit, beim Schlag der linken Faust führt sie
        if (Def.Klasse == "faust")
        {
            var lp = FistL + _swayPos.X + _movePos.X * new Vector3(-1, 1, 1) + _land.X + new Vector3(0.03f, -0.32f, 0.05f) * e;
            var lr = _swayRot.X + _moveRot.X * new Vector3(1, -1, -1) + new Vector3(Mathf.DegToRad(-55f), 0, 0) * e;
            if (_punchSide == 1 && _swingT >= 0) { lp += new Vector3(-sp.X, sp.Y, sp.Z); }
            _virtL.Transform = new Transform3D(Basis.FromEuler(lr) * FistFrameL(), lp);
            if (_punchSide == 1 && _swingT >= 0) _weapon.Transform = new Transform3D(Basis.FromEuler(_swayRot.X + _moveRot.X) * hold, pos + _swayPos.X + _movePos.X + _land.X);
        }
    }

    /// <summary>Griffposen 1:1 aus Clips der Animations-Regie (data/griffe.json, Abschnitt "clips").</summary>
    public static void LoadClipGrips(ArmRig ik)
    {
        using var f = FileAccess.Open("res://data/griffe.json", FileAccess.ModeFlags.Read);
        if (f == null) return;
        using var doc = System.Text.Json.JsonDocument.Parse(f.GetAsText());
        if (!doc.RootElement.TryGetProperty("clips", out var clips)) return;
        foreach (var c in clips.EnumerateObject())
        {
            string datei = c.Value.GetProperty("datei").GetString(), clip = c.Value.GetProperty("clip").GetString();
            float zeit = c.Value.TryGetProperty("zeit", out var z) ? z.GetSingle() : 0f;
            if (!ResourceLoader.Exists(datei)) { GD.PrintErr($"Griff-Clip fehlt: {datei}"); continue; }
            var root = GD.Load<PackedScene>(datei).Instantiate();
            var aps = root.FindChildren("*", "AnimationPlayer", true, false);
            var sks = root.FindChildren("*", "Skeleton3D", true, false);
            if (aps.Count > 0 && aps[0] is AnimationPlayer ap && ap.HasAnimation(clip) && sks.Count > 0)
            {
                ik.AddClipPose(c.Name, (Skeleton3D)sks[0], ap.GetAnimation(clip), zeit);
                // optional: Stielrahmen je Seite {"r": {"mitte": [..], "achse": [..], "normale": [..]}}
                foreach (var side in new[] { "r", "l" })
                    if (c.Value.TryGetProperty(side, out var fr))
                        ik.SetGripFrame(c.Name, side, V(fr, "mitte"), V(fr, "achse"), V(fr, "normale"));
            }
            else GD.PrintErr($"Griff-Clip {clip} nicht in {datei}");
            root.Free();
        }
    }

    private static Vector3 V(System.Text.Json.JsonElement e, string k)
    {
        var a = e.GetProperty(k); return new Vector3(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());
    }

    /// <summary>Linke Faust: gespiegelte Soll-Lage der rechten (griff_lage), sonst die alte Faustlage.</summary>
    private Basis FistFrameL()
    {
        if (Def.GriffStiel is not Vector3 st || Def.GriffFlaeche is not Vector3 fl) return FistBasis(1f);
        var y = new Vector3(-st.X, st.Y, st.Z).Normalized(); var z0 = new Vector3(-fl.X, fl.Y, fl.Z);
        var z = (z0 - y * z0.Dot(y)).Normalized();
        return new Basis(y.Cross(z), y, z);
    }

    private void SolveArms()
    {
        if (_ik == null || _sk == null) return;
        var inv = _sk.GlobalTransform.AffineInverse();
        float curl = Def.Klasse == "faust" ? 68f : 62f;
        string pose = Def.Griff;
        _ik.ExtraTwistDeg = DebugDrehung ?? Def.Drehung;
        // Ruhe: Handgelenk fast gerade (≤ 25°); im Schwung darf es bis 50° abwinkeln (Beugung/Streckung, anatomisch bis ~70°)
        float sph = SwingPhase; float sw = sph >= 0f ? MathF.Sin(MathF.PI * sph) : 0f;
        _ik.WristLimitDeg = 25f + (Def.Haende == 2 ? 25f : 0f) * sw;
        // Beidhändig: erreicht die linke Hand ihren Griff nicht (Reichweite/Handgelenk), rückt die Waffe zur linken Hand nach,
        // dann folgt die rechte erneut. Drei Durchgänge reichen (Fehler < 5 mm).
        int passes = _gripL != null && Def.Haende >= 2 ? 3 : 1;
        Transform3D actualL = default; Node3D l = _gripL ?? _restL;
        for (int pass = 0; pass < passes; pass++)
        {
            var actualR = _ik.Solve(_ik.R, inv * _gripR.GlobalTransform, curl, pose);
            // Handgelenk begrenzt: Waffe folgt der Hand (Griffmarker auf die erreichte Lage)
            var want = _sk.GlobalTransform * actualR;
            var markerInWeapon = _weapon.GlobalTransform.AffineInverse() * _gripR.GlobalTransform;
            _weapon.GlobalTransform = want * markerInWeapon.AffineInverse();
            WristR = _ik.LastWristDegClamped; WristRWunsch = _ik.LastWristDeg;
            if (ArmRig.DebugOut || OS.HasEnvironment("LS_GRIFFACHSE"))
            {
                _sk.ForceUpdateAllBoneTransforms();
                var hb = _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
                _ik.R.Poses.TryGetValue(Def.Griff ?? "", out var gpp); var gr = gpp?.GripRest ?? _ik.R.GripRest;
                var expY = (_sk.GlobalTransform.Basis * _sk.GetBoneGlobalPose(_ik.R.Hand).Basis.Orthonormalized() * _ik.R.GHand.Basis.Orthonormalized().Inverse() * gr).Y.Normalized();
                GD.Print($"GRIFFACHSE {Def.Id} Winkel Stiel(Waffe) zu Stiel(Hand) {Mathf.RadToDeg(expY.AngleTo(_gripR.GlobalBasis.Y.Normalized())):0.0}° swing {SwingPhase:0.00}"); GD.Print($"GRIFFLAGE {Def.Id} actual-hand {(want.Origin - hb.Origin).Length():0.000} marker-actual {(_gripR.GlobalPosition - want.Origin).Length():0.000} sk-scale {_sk.GlobalTransform.Basis.Scale}");
            }
            _ik.ExtraTwistDeg = Def.DrehungL != 0 ? Def.DrehungL : -Def.Drehung;
            actualL = _ik.Solve(_ik.L, inv * l.GlobalTransform, _gripL == null ? 25f : curl, _gripL == null ? null : pose);
            WristL = _ik.LastWristDegClamped; WristLWunsch = _ik.LastWristDeg;
            _ik.ExtraTwistDeg = 0f;

            if (pass + 1 < passes)
            {
                var err = (_sk.GlobalTransform * actualL).Origin - l.GlobalPosition;
                if (err.Length() < 0.005f) break;
                _weapon.GlobalPosition += err;
            }
        }
        GripErrL = _gripL != null ? ((_sk.GlobalTransform * actualL).Origin - _gripL.GlobalPosition).Length() : 0f;
        if (l == _virtL) _virtL.GlobalTransform = _sk.GlobalTransform * actualL;   // linke Faust folgt der begrenzten Hand
        _sk.ForceUpdateAllBoneTransforms();   // Haut im selben Bild wie die Waffe (sonst hängt die Hand ein Bild hinterher)
        if (OS.HasEnvironment("LS_WAFFEN_DEBUG") && Engine.GetProcessFrames() % 30 == 0) GD.Print("FINGER ", Def.Id, " ", _ik.Debug(_ik.R));
    }

    /// <summary>Gedämpfte Feder für drei Kanäle (implizites Euler-Verfahren, bei jeder Bildzeit stabil).</summary>
    private struct Spring3
    {
        public Vector3 X, V;
        public void Step(Vector3 target, float freq, float zeta, float dt)
        {
            float w = Mathf.Tau * freq;
            // implizit: bei jeder Bildzeit stabil
            V = (V - dt * w * w * (X - target)) / (1f + 2f * zeta * w * dt + w * w * dt * dt);
            X += V * dt;
        }
    }
}

/// <summary>Verbindet die Spielfigur mit der Waffe in der Hand.</summary>
public sealed class PlayerWeaponMotion : IWeaponMotion
{
    private readonly Actors.Player _p;
    public PlayerWeaponMotion(Actors.Player p) { _p = p; }
    public Vector3 Velocity => _p.Velocity;
    public bool OnFloor => _p.IsOnFloor() || _p.OnLadder;
    public bool Sprinting => _p.Sprinting;
    public bool Crouching => _p.Crouching;
    public bool HandsBusy => _p.Climbing || _p.OnLadder || _p.Swimming;
}
