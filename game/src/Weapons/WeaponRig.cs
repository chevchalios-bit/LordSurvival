using System;
using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Pfad der Arme; Tests setzen einen fehlenden Pfad, um den Betrieb ohne Arme zu prüfen (LP-12).</summary>
    internal static string ArmsPath = ArmsScene;
    static bool _armeFehlerGemeldet;
    internal static bool ArmeFehlerGemeldet => _armeFehlerGemeldet;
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
    /// <summary>Messlauf (LS_MESS_START_FAUST=1): mit leeren Händen starten, bis die Messstrecke den ersten Wechsel macht (Beleg Regel R
    /// für Spieler, die nicht mit einer Ego7-Waffe starten).</summary>
    public bool ErzwingeFaust = OS.GetEnvironment("LS_MESS_START_FAUST") == "1" && OS.GetEnvironment("LS_MESS_WAFFEN") is { Length: > 0 };   // nur im Waffen-Messlauf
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
    public Node3D WeaponNode => _weapon;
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
    internal static void ScenesLeeren() => _scenes.Clear();   // nur Test (ErstAusruestenTest)
    internal static bool SceneGeladen(string pfad) => _scenes.TryGetValue(pfad, out var ps) && ps != null;

    public override void _Ready()
    {
        ProcessPriority = -100;   // vor dem Skelett rechnen, damit Hand und Waffe im selben Bild stehen
        Name = "WeaponRig";
        // Bild-QS 9.12. (P1 Waffe verlässt die Hand im Schwung): Waffe und Arme werden in _Process gesetzt, die Knochen wirken sofort.
        // Mit Physik-Interpolation (project.godot) liefen Knoten und Knochen in schneller Bewegung auseinander → hier immer aus.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(_weapon); AddChild(_virtL); AddChild(_restL);
        AddChild(_reloadL);   // Code-QS 10.12. (ObjectDB-Leck): früher erst beim Nachladen eingehängt → je Rig ohne Nachladen 1 verwaister Knoten
        _weapon.AddChild(_virtR);
        _restL.Position = new Vector3(-0.30f, -0.70f, -0.02f);
        _restL.Basis = Basis.FromEuler(new Vector3(0, 0, Mathf.DegToRad(-90)));
        _shader ??= GD.Load<Shader>(VmShader);
        var ps = ResourceLoader.Exists(ArmsPath) ? GD.Load<PackedScene>(ArmsPath) : null;
        if (ps == null && !_armeFehlerGemeldet)
        {
            // Ober-QS 8.12.: nicht still schlucken, einmal sichtbar melden
            _armeFehlerGemeldet = true;
            GD.PushError($"FEHLER: Arme nicht geladen ({ArmsPath}). Waffe ohne Arme, Assets importieren: godot --headless --import");
        }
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
            // Leistungsprüfer 10.12.: Arme/Skelett/Textur einmal ins Log (Release-Fehlersuche)
            Texture2D tex = null;
            foreach (var n in _arms.FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D m && m.GetActiveMaterial(0) is BaseMaterial3D bm && bm.AlbedoTexture != null) tex = bm.AlbedoTexture;
            GD.Print($"WAFFEN Arme {ArmsPath}: Skelett {(_sk != null ? _sk.GetBoneCount() + " Knochen" : "FEHLT")}, Hauttextur {(tex != null ? tex.GetWidth() + " px" : "FEHLT")}");
            Prepare(_arms);
        }
        WeaponDefs.Load();
        // Leistungsprüfer 10.12. (Liste P, 3 Freezes 44–50 ms beim Waffenwechsel): 7DtD-Paket, Clips und Nahkampfmodelle beim Start laden
        if (WeaponDefs.All.Values.Any(d => d.Ego7 != null)) Ego7Laden();
        // Code-QS 10.12. (Regel R): Waffen ohne Ego7 luden Modell und Halte-/Schwungclips erst beim ersten Ausrüsten
        // (Makarov 223–247 ms, Spitzhacke 10 ms) → alle Clips beim Start laden, Modelle in Ego7Vorwaermen
        if (_sk != null)
            foreach (var d in WeaponDefs.All.Values.Where(d => d.Ego7 == null))
            {
                foreach (var n in new[] { d.SchwungClip, d.RuheClipName, d.ZiehenClip, d.WegsteckenClip }) if (n != null) GetClip(n);
                if (d.HalteDatei != null && d.HalteClip != null) GetHold(d.HalteDatei, d.HalteJson, d.HalteClip);
                if (d.HalteDatei != null && d.SchussClip != null) GetHold(d.HalteDatei, d.HalteJson, d.SchussClip);
            }
        Ego7Vorwaermen();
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

    // ---- Schusswaffe: Teile, Rückstoß, Nachladen ----
    private Node3D _slide, _mag, _trigger, _muzzle;
    private Transform3D _slideRest, _magRest, _magHand = Transform3D.Identity;
    private float _fireT = -1f, _reloadT = -1f, _reloadDur = 2f; private bool _reloadEmpty, _slideLocked;
    private Spring3 _kickPos, _kickRot;
    private OmniLight3D _flash;
    private readonly Node3D _reloadL = new() { Name = "NachladenL" };
    /// <summary>Abstand Zeigefingerspitze–Abzug nach der letzten Lösung (m), Prüfwert.</summary>
    public float TriggerGap = -1f;
    public bool Reloading => _reloadT >= 0f;
    /// <summary>Zielen 0–1 (Spielfigur setzt es): Kimme und Korn auf die Blickachse, Kimme 0,45 m vor dem Auge (Arme fast gestreckt).</summary>
    public float Aim;
    public const float AimEye = 0.45f;
    private Node3D _kimme, _korn;
    private Vector3 _aimCorr;   // Nachführung: Abzugsfinger verschiebt die Waffe, Kimme/Korn bleiben trotzdem auf der Achse
    /// <summary>Prüfwert: größter Abstand von Kimme/Korn zur Blickachse (m), -1 ohne Visier.</summary>
    public Vector3 AimCorr => _aimCorr;
    public float SightOffset()
    {
        if (_kimme == null || _korn == null || !IsInsideTree()) return -1f;
        var inv = GlobalTransform.AffineInverse(); Vector3 k = inv * _kimme.GlobalPosition, c = inv * _korn.GlobalPosition;
        return MathF.Max(new Vector2(k.X, k.Y).Length(), new Vector2(c.X, c.Y).Length());
    }

    private static Node3D FrameNode(Node3D marker, Vector3 stiel, Vector3 flaeche, string name)
    {
        var y = stiel.Normalized(); var z = (flaeche - y * flaeche.Dot(y)).Normalized();
        var n = new Node3D { Name = name, Transform = new Transform3D(new Basis(y.Cross(z), y, z), marker.Position) };
        marker.GetParent().AddChild(n);
        return n;
    }

    /// <summary>Schuss: Schlitten fährt zurück, Rückstoß, Mündungslicht. leer = letzter Schuss, Schlitten bleibt hinten.</summary>
    public void Fire(bool leer)
    {
        _fireT = 0f; _slideLocked = leer;
        float k = Def.Kick.Y;
        _kickRot.V += new Vector3(Mathf.DegToRad(k) * 22f, (float)(Random.Shared.NextDouble() - 0.5) * 0.6f, (float)(Random.Shared.NextDouble() - 0.5) * 0.8f);
        _kickPos.V += new Vector3(0, 0.06f, 0.55f);
        if (_muzzle != null)
        {
            if (_flash == null) { _flash = new OmniLight3D { LightColor = new Color(1f, 0.72f, 0.4f), OmniRange = 4f, ShadowEnabled = false }; AddChild(_flash); }
            _flash.GlobalPosition = _muzzle.GlobalPosition; _flash.LightEnergy = 3f; _flash.Visible = true;
        }
    }

    /// <summary>Leerer Abzug: nur der Hahn klickt (Klang macht die Spielfigur), leichter Zucker der Hand.</summary>
    public void DryFire() => _kickRot.V += new Vector3(0.15f, 0, 0);

    /// <summary>Nachladen (Rückfall bis zur Ego-Animation): Waffe kippen, Magazin mit der linken Hand heraus, zur Tasche, neues hinein,
    /// bei leerer Waffe Schlitten vor. dauer in Sekunden.</summary>
    public void Reload(float dauer, bool leer) { _reloadT = 0f; _reloadDur = MathF.Max(0.5f, dauer); _reloadEmpty = leer; }

    private void UpdateFirearm(float dt)
    {
        _kickPos.Step(Vector3.Zero, 9f, 0.55f, dt);
        _kickRot.Step(Vector3.Zero, 7f, 0.5f, dt);
        if (_flash != null && _flash.Visible) { _flash.LightEnergy -= dt * 60f; if (_flash.LightEnergy <= 0f) _flash.Visible = false; }
        if (_fireT >= 0f) _fireT += dt;
        if (_slide != null)
        {
            // Schlitten: 0,03 m zurück in 0,05 s, vor in 0,05 s; nach dem letzten Schuss bleibt er hinten (Fanghebel)
            float back = 0f;
            if (_fireT >= 0f) back = _fireT < 0.05f ? _fireT / 0.05f : _fireT < 0.1f ? 1f - (_fireT - 0.05f) / 0.05f : 0f;
            if (_slideLocked && _fireT >= 0.05f) back = 1f;
            _slide.Transform = new Transform3D(_slideRest.Basis, _slideRest.Origin + new Vector3(0, 0, 0.03f * back));
            if (_fireT > 0.1f && !_slideLocked) _fireT = -1f;
        }
        if (_reloadT >= 0f)
        {
            _reloadT += dt;
            float u = _reloadT / _reloadDur;
            if (_reloadEmpty && u > 0.85f && _slideLocked) { _slideLocked = false; _fireT = -1f; }
            if (u >= 1f) { _reloadT = -1f; if (_mag != null) _mag.Transform = _magRest; }
        }
    }

    /// <summary>Lage der Waffe beim Nachladen: gekippt nach rechts oben, Magazinschacht zur linken Hand.</summary>
    private (Vector3 p, Vector3 r) ReloadPose()
    {
        if (_reloadT < 0f) return (Vector3.Zero, Vector3.Zero);
        float u = _reloadT / _reloadDur;
        float w = Smooth(Math.Clamp(u / 0.15f, 0f, 1f)) * Smooth(Math.Clamp((1f - u) / 0.15f, 0f, 1f));
        // Waffe bleibt in der Haltung: schon wenige Grad Kippen lassen die Armlösung umspringen (Handgelenk rechts > 120°).
        // Kippen kommt mit dem Ego-Nachladeclip der Animations-Regie (A1).
        return (Vector3.Zero, new Vector3(Mathf.DegToRad(4f), 0f, 0f) * w);
    }

    /// <summary>Magazin und Ziel der linken Hand beim Nachladen (Rig-Raum).</summary>
    private void ReloadMagazine()
    {
        if (_reloadT < 0f || _mag == null) return;
        float u = _reloadT / _reloadDur;
        var under = _mag.GetParent<Node3D>().GlobalTransform * _magRest;          // im Schacht
        var outT = under.Translated(-under.Basis.Y.Normalized() * 0.11f + GlobalBasis.Z * 0.06f);   // herausgezogen, zum Körper hin
        var pouch = GlobalTransform * new Transform3D(under.Basis, new Vector3(-0.22f, -0.55f, -0.15f));   // Tasche vorn links an der Hüfte
        Transform3D m;
        if (u < 0.2f) m = under;
        else if (u < 0.32f) m = under.InterpolateWith(outT, Smooth((u - 0.2f) / 0.12f));
        else if (u < 0.5f) m = outT.InterpolateWith(pouch, Smooth((u - 0.32f) / 0.18f));
        else if (u < 0.68f) m = pouch.InterpolateWith(outT, Smooth((u - 0.5f) / 0.18f));
        else if (u < 0.78f) m = outT.InterpolateWith(under, Smooth((u - 0.68f) / 0.1f));
        else m = under;
        _mag.GlobalTransform = m;
        // linke Hand fasst das Magazin von unten: Handfläche nach oben, Knöchellinie quer (gemessen: Handgelenk links 22–35°) (Rahmen Y Knöchellinie, Z Handfläche → Teil)
        var y = new Vector3(-1f, 0f, -0.3f).Normalized(); var z = Vector3.Up;
        var palmUp = GlobalBasis * new Basis(y.Cross(z), y, z);
        _reloadL.GlobalTransform = new Transform3D(palmUp, (m * _magHand).Origin - GlobalBasis.Y * 0.015f);
    }

    private static float Smooth(float x) { x = Math.Clamp(x, 0f, 1f); return x * x * (3 - 2 * x); }

    private static Node3D FindNode(Node n, string name)
    {
        if (n is Node3D a && a.Name == name) return a;
        foreach (var c in n.GetChildren()) { var r = FindNode(c, name); if (r != null) return r; }
        return null;
    }

    /// <summary>Modell freigeben und alle Verweise darauf zurücksetzen. Fehlerwache 8.12. (Lords PC): Beim Wegstecken
    /// (Hände belegt, z. B. Kiste durchsuchen) blieb _gripR auf dem freigegebenen Marker → ObjectDisposedException in ApplyPose.</summary>
    private void ClearModel()
    {
        _model?.QueueFree(); _model = null; _gripR = _virtR; _gripL = null;
        _slide = _mag = _trigger = _muzzle = _kimme = _korn = null;
        _scope = null;
    }

    // ---- Zielfernrohr mit Bild-in-Bild (Master v19 S19.1) ----
    private ScopePip _scope;
    private string _scopeId;
    /// <summary>Aufgesetztes Zielfernrohr (Id aus zielfernrohre.json) oder null = Eisenvisier. Wechsel baut das Waffenmodell neu auf.</summary>
    public string ScopeId
    {
        get => _scopeId;
        set { if (value == _scopeId) return; _scopeId = value; if (_curId != null && _curId != "\u0001" && Def != null && Def.Fern) SetWeaponInnen(_curId); }
    }
    public bool HasScope => _scope != null;
    public ScopePip Scope => _scope;

    /// <summary>Rohr über der Visierlinie montieren; Okular und Objektiv ersetzen Kimme und Korn (die Waffe wird auf die Rohrachse gelegt).</summary>
    private void MountScope()
    {
        if (_scopeId == null || ScopeDefs.Get(_scopeId) is not { } sd || _model == null || _kimme == null || _korn == null || !Def.Fern) return;
        var inv = _model.GlobalTransform.AffineInverse();
        Vector3 k = inv * _kimme.GlobalPosition, c = inv * _korn.GlobalPosition;
        Vector3 fwd = (c - k).Normalized();
        Vector3 up = (Vector3.Up - fwd * Vector3.Up.Dot(fwd)).Normalized();
        Vector3 right = fwd.Cross(up).Normalized();
        _scope = ScopePip.Create(sd);
        _scope.Transform = new Transform3D(new Basis(right, up, -fwd), k + up * 0.05f);
        _model.AddChild(_scope);
        _kimme = _scope.Okular; _korn = _scope.Objektiv;
    }

    private void SetWeapon(string id)
    {
        var swSet = System.Diagnostics.Stopwatch.StartNew();
        SetWeaponInnen(id);
        if (swSet.Elapsed.TotalMilliseconds > 2.0) GD.Print($"WAFFEN SetWeapon {id}: {swSet.Elapsed.TotalMilliseconds:0.0} ms");
    }

    private void SetWeaponInnen(string id)
    {
        _curId = id;
        Def = WeaponDefs.Get(id);
        // Alte Regie-Clips nur für Waffen ohne 7DtD-Weg vorladen (Leistungsprüfer 10.12.: 19–28 ms beim ersten Ausrüsten von
        // Machete/Axt/Hammer = Laden der ungenutzten Bahn-Clips aus json+glb)
        if (Def.Ego7 == null && Def.SchwungClip != null && _sk != null) GetClip(Def.SchwungClip);   // vorladen, sonst ruckelt der erste Schlag
        if (Def.Ego7 == null && Def.RuheClipName != null && _sk != null) GetClip(Def.RuheClipName);
        ClearModel();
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
                // Griffrahmen aus waffen.json, wenn die Marker des Modells nicht der Griffkonvention folgen (Y Griffachse zum Zeigefinger, Z Handfläche → Griff)
                if (Def.RahmenR is (Vector3 rs, Vector3 rf)) _gripR = FrameNode(_gripR, rs, rf, "Griff_R");
                if (_gripL != null && Def.RahmenL is (Vector3 ls, Vector3 lf)) _gripL = FrameNode(_gripL, ls, lf, "Griff_L");
                _slide = FindNode(_model, "Schlitten"); _mag = FindNode(_model, "Magazin"); _trigger = FindNode(_model, "Abzug"); _muzzle = FindNode(_model, "Muendung"); _kimme = FindNode(_model, "Visier_Kimme"); _korn = FindNode(_model, "Visier_Korn");
                MountScope();
                var magL = FindNode(_model, "Hand_L_Magazin");
                if (FindNode(_model, "Magazin_Lang") is { } ml) ml.Visible = false;   // Anbauteil (W7); Grundgerüst = Standardmagazin 8 Schuss, bündig
                if (_slide != null) _slideRest = _slide.Transform;
                if (_mag != null) { _magRest = _mag.Transform; if (magL != null) _magHand = _mag.Transform.AffineInverse() * magL.Transform; }
            }
        }
        else if (Def.Klasse == "faust") _gripL = _virtL;
        Ego7Einrichten();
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
        Ego7WarmEnde();
        bool busy = Motion?.HandsBusy ?? false;
        _wantId = busy ? "\u0001" : ErzwingeFaust ? "faust" : (ItemProvider?.Invoke() is { } it && WeaponDefs.Has(it) ? it : "faust");

        // Ziehen und Wegstecken
        if (_wantId != _curId)
        {
            _equip = MathF.Max(0f, _equip - dt / EquipDauer(false));
            if (_equip <= 0f) { if (_wantId == "\u0001") { _curId = _wantId; Def = WeaponDefs.Get("faust"); ClearModel(); Ego7Einrichten(); } else SetWeapon(_wantId); _swingT = -1; }
        }
        else if (_curId != "\u0001") _equip = MathF.Min(1f, _equip + dt / EquipDauer(true));
        // Start: Ich-Sicht leer, bis vorgewärmt und die erste Waffe fertig gezogen ist (Ober-QS 10.12.: beim Start nichts Halbes)
        if (_startLeer && _warmFrames <= 0 && _curId == _wantId && _equip >= 1f) { _startLeer = false; if (WarmBelegAn) WarmBild(4); }
        Visible = (_curId != "\u0001" || _equip > 0f) && !_startLeer;

        if (_swingT >= 0) { _swingT += dt; if (_swingT >= Def.Dauer) _swingT = -1; }
        _ruheT = _swingT >= 0 ? 0f : _ruheT + dt;   // Ruheclip beginnt nach jedem Schlag von vorn (Clipbild 0 = Haltelage)

        _dtClip = dt;
        UpdateMotion(dt);
        _scope?.Sync(GetViewport()?.GetCamera3D(), Aim);
        UpdateFirearm(dt);
        if (Ego7Aktiv) { Ego7Step(dt); return; }
        ApplyPose();
        SolveArms();
        PlayClip();
        PlayHold();
        if (Aim > 0.5f && _kimme != null && _korn != null)
        {
            var inv = GlobalTransform.AffineInverse(); Vector3 k = inv * _kimme.GlobalPosition, c = inv * _korn.GlobalPosition;
            _aimCorr = (_aimCorr - new Vector3((k.X + c.X) * 0.5f, (k.Y + c.Y) * 0.5f, 0f) * 0.7f).LimitLength(0.15f);
        }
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

    // ---- 7DtD-Ego 1:1 (Lord 10.12. 15:01, ROT nur privat) ----
    // Arme, Finger und Waffenanker kommen unverändert aus dem 7DtD-Clip (Regie bau7_paket.py): keine IK, keine eigene Faust,
    // keine Drehung, keine Bahnrechnung. Wurzel Arme7 = 7DtD-Kamerapunkt, das Paket hängt mit Einheitslage unter der Kamera.
    public const string Ego7Scene = "res://assets/animation/ego7/ego_7d_1zu1_v21.glb";
    /// <summary>Pfad des 7DtD-Pakets; Tests setzen einen fehlenden Pfad (LP-12).</summary>
    internal static string Ego7Path = OS.GetEnvironment("LS_EGO7_PFAD") is { Length: > 0 } ep ? ep : Ego7Scene;   // Prüfhilfe: 7DtD-Originalarme (Vergleichstafel)
    /// <summary>7DtD-Sichtfeld (Unity fieldOfView, senkrecht) für Arme und Waffe.</summary>
    public const float Ego7Fov = 65f;
    private const float Ego7Blend = 0.1f;
    private Node3D _arms7, _anker7; private AnimationPlayer _ap7; private string _clip7; private bool _ego7Fehlt;
    private readonly Dictionary<string, (StringName name, float len)> _clips7 = new();
    /// <summary>Läuft die aktuelle Waffe über den 7DtD-1:1-Weg?</summary>
    public bool Ego7Aktiv => Def.Ego7 != null && _arms7 != null && _anker7 != null && _ap7 != null;
    internal Node3D Arme7 => _arms7; internal Node3D Anker7 => _anker7; internal Node3D Waffe7Knochen => _rw7 ?? _anker7;
    private Node3D _rw7, _w7Ref;
    private readonly Dictionary<string, Transform3D> _bezug7 = new();
    private readonly Dictionary<string, Transform3D> _rwRuhe7 = new();   // RightWeapon7 im ersten Bild des Ruheclips (Griffsitz in der Faust)
    /// <summary>Griffsitz-Korrektur Machete im Schlag (Lord 10.12. 17:35): Abweichung der Waffe von der 7DtD-Bahn, größter Wert und Sprung je Bild.</summary>
    public float AbwCm, AbwGrad, AbwSprungMm; private Vector3 _abwLetzt; private bool _abwHat;
    /// <summary>Lord 10.12. 17:35 („Linke Hand, nicht am Griff“): In 7DtD hängt das Item am animierten Waffenknochen RightWeapon7,
    /// nicht starr an der Faust – im Axtschlag gleitet der Stiel durch die sich öffnende rechte Hand zur linken Faust.
    /// Unsere Platzhalter haben ihren Ursprung nicht am 7DtD-Griffpunkt; der feste Bezug wird so gewählt, dass die Waffe im
    /// ersten Bild des Ruheclips genau dort liegt, wo sie am Faustrahmen Waffe7R (+Versatz längs Y) lag. Danach folgt sie 1:1 RightWeapon7.</summary>
    private Transform3D Bezug7(WeaponDef d)
    {
        var off = new Transform3D(Basis.Identity, new Vector3(0f, d.Ego7.Versatz, 0f));
        if (_rw7 == null || _anker7 == null || _ap7 == null || d.Ego7.Ruhe == null || !_ap7.HasAnimation(d.Ego7.Ruhe)) return off;
        if (_bezug7.TryGetValue(d.Id, out var b)) return b;
        // ego7.achse (Axt, Hammer, Machete): Zweihänder – die linke Faust liegt im ganzen Clip auf der Y-Achse von RightWeapon7
        // (Axt Y −0,48, Hammer Y −0,25, seitlich ≤6 cm). Der Stiel muss also genau auf dieser Achse liegen wie beim 7DtD-Item
        // (Ursprung = Griff, Y = Stiel); nur die Klingenseite ist bei unseren Platzhaltern gespiegelt (180° um Y), Versatz längs Y.
        var rw = _rw7.Transform;
        var a = _ap7.GetAnimation(d.Ego7.Ruhe);
        for (int i = 0; i < a.GetTrackCount(); i++)
        {
            var pfad = a.TrackGetPath(i).ToString();
            if (!pfad.EndsWith("/RightWeapon7")) continue;
            if (a.TrackGetType(i) == Animation.TrackType.Position3D) rw.Origin = a.PositionTrackInterpolate(i, 0.0);
            else if (a.TrackGetType(i) == Animation.TrackType.Rotation3D) rw.Basis = new Basis(a.RotationTrackInterpolate(i, 0.0)).Scaled(rw.Basis.Scale);
        }
        _rwRuhe7[d.Id] = rw;
        if (d.Ego7.Achse) return _bezug7[d.Id] = new Transform3D(new Basis(Vector3.Up, MathF.PI), new Vector3(0f, d.Ego7.Versatz, 0f));
        return _bezug7[d.Id] = rw.AffineInverse() * _anker7.Transform * off;
    } internal AnimationPlayer Player7 => _ap7; internal string Clip7 => _clip7;
    internal float Clip7Zeit => _ap7 != null && _clip7 != null ? (float)_ap7.CurrentAnimationPosition : -1f;

    private void Ego7Laden()
    {
        if (_arms7 != null) return;
        if (_ego7Fehlt) return;
        var ps = ResourceLoader.Exists(Ego7Path) ? GD.Load<PackedScene>(Ego7Path) : null;
        if (ps == null) { _ego7Fehlt = true; GD.PushError($"FEHLER: 7DtD-Arme nicht geladen ({Ego7Path}), Assets importieren: godot --headless --import"); return; }
        _arms7 = ps.Instantiate<Node3D>(); _arms7.Name = "Arme7Paket"; _arms7.Visible = false;   // sichtbar erst mit einer Ego7-Waffe
        AddChild(_arms7);
        _ap7 = FindChildOf<AnimationPlayer>(_arms7);
        _anker7 = FindNode(_arms7, "Waffe7R");
        _rw7 = FindNode(_arms7, "RightWeapon7");
        if (_ap7 != null)
        {
            // Spielweg setzt Clip und Zeit selbst (Ziehen/Schlag folgen _equip/_swingT), Überblendung über Advance
            _ap7.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            foreach (var n in _ap7.GetAnimationList())
            {
                var a = _ap7.GetAnimation(n);
                if (n.EndsWith("_Hold")) a.LoopMode = Animation.LoopModeEnum.Linear;
                _clips7[n] = (new StringName(n), (float)a.Length);   // je Bild keine Zeichenketten-Umwandlung (0 B je Bild)
            }
        }
        Texture2D tex7 = null;   // vor Prepare: danach liegt das Ich-Sicht-Material darüber
        foreach (var n in _arms7.FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D m && m.GetActiveMaterial(0) is BaseMaterial3D bm && bm.AlbedoTexture != null) tex7 = bm.AlbedoTexture;
        Prepare(_arms7); SetVmFov(_arms7, Ego7Fov);
        GD.Print($"WAFFEN Arme7 {Ego7Path}: Clips {_ap7?.GetAnimationList().Length ?? 0}, Anker {(_anker7 != null ? "Waffe7R" : "FEHLT")}, Hauttextur {(tex7 != null ? tex7.GetWidth() + " px " + tex7.ResourcePath : "FEHLT")}");
    }

    /// <summary>Alle Ego7-Waffenmodelle laden und jeden Clip einmal anspielen, damit der erste Wechsel nichts nachlädt.</summary>
    private void Ego7Vorwaermen()
    {
        // alle Waffenmodelle (auch ohne Ego7, z. B. Makarov/Spitzhacke) beim Start laden
        foreach (var d in WeaponDefs.All.Values.Where(d => !string.IsNullOrEmpty(d.Modell)))
            if (!_scenes.ContainsKey(d.Modell)) _scenes[d.Modell] = GD.Load<PackedScene>(d.Modell);
        if (_ap7 != null)
        {
            foreach (var (_, c) in _clips7) { _ap7.Play(c.name); _ap7.Seek(0.0, true); }
            _ap7.Stop(); _clip7 = null;
        }
        // Ober-QS 10.12. (Regel R, 44–48 ms beim ersten Wechsel, Upload): Arme7 und jedes Ego7-Modell in den ersten Bildern einmal
        // sichtbar zeichnen, damit Netz-Upload und Shader-Varianten (Skin, Ich-Sicht-Material) vor dem ersten Wechsel fertig sind.
        // Ober-QS: nichts darf sichtbar aufblitzen → alles auf 1/10000 verkleinert (Hammer 0,95 m → 0,2 Bildpunkte) mitten im Bild zeichnen:
        // gleicher Shader-Pfad, Netze werden hochgeladen, der Spieler sieht nichts.
        _warmNodes.Clear();
        var warm = new Node3D { Name = "Vorwaermen", Position = new Vector3(0f, 0f, -0.5f), Scale = Vector3.One * 0.0001f };
        // am Elternknoten (Kamera) statt am Rig: das Rig selbst bleibt in den Vorwärmbildern ganz leer (Ober-QS: nichts Halbes)
        _warmNodes.Add(warm); CallDeferred(MethodName.WarmEinhaengen);   // am Rig verzögert: wird das Rig vorher frei, entfällt der Aufruf
        foreach (var d in WeaponDefs.All.Values.Where(d => !string.IsNullOrEmpty(d.Modell)))
        {
            if (_scenes[d.Modell]?.Instantiate<Node3D>() is not { } m) continue;
            warm.AddChild(m); Prepare(m); if (d.Ego7 != null) SetVmFov(m, Ego7Fov);
        }
        // Arme7 als eigene Kopie mitzeichnen (gleiches Netz, gleiche Haut, gleicher Skin-Shader), unabhängig von der Startwaffe
        // (Ober-QS 10.12.: Start mit Faust/Makarov zeichnet Arme7 sonst erst beim ersten Ego7-Wechsel). Das echte Arme7 bleibt am Rig.
        if (ResourceLoader.Exists(Ego7Path) && GD.Load<PackedScene>(Ego7Path)?.Instantiate<Node3D>() is { } a7)
        {
            warm.AddChild(a7); Prepare(a7); SetVmFov(a7, Ego7Fov);
            if (FindChildOf<AnimationPlayer>(a7) is { } ap) { ap.Play(_clips7.Keys.FirstOrDefault(k => k.EndsWith("_Hold")) ?? ""); ap.Seek(0.0, true); }
        }
        _warmFrames = 3;
    }
    private readonly List<Node3D> _warmNodes = new();
    /// <summary>Code-QS 10.12.: Der Vorwärmknoten hängt an der Kamera – wird das Rig vorher freigegeben, gibt es ihn hier mit frei.</summary>
    public override void _ExitTree() => WarmFreigeben();
    private void WarmEinhaengen()
    {
        foreach (var m in _warmNodes)
            if (GodotObject.IsInstanceValid(m) && !m.IsInsideTree() && m.GetParent() == null) (GetParent() ?? this).AddChild(m);
    }
    private void WarmFreigeben()
    {
        // Code-QS 10.12.: noch nicht eingehängte Knoten sofort freigeben (QueueFree eines Knotens außerhalb des Baums lief im Testende nie → 1 Leck je Rig)
        foreach (var m in _warmNodes)
            if (GodotObject.IsInstanceValid(m)) { if (m.IsInsideTree()) m.QueueFree(); else m.Free(); }
        _warmNodes.Clear(); _warmFrames = 0;
    }
    private int _warmBild;
    private bool _startLeer = true;
    private static readonly bool WarmBelegAn = OS.GetEnvironment("LS_MESS_WAFFEN") is { Length: > 0 } && DisplayServer.GetName() != "headless";
    private async void WarmBild(int k)
    {
        try
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var res = System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results"));
            GetViewport().GetTexture().GetImage().SaveJpg(System.IO.Path.Combine(res, $"waffen_start_{(k <= 3 ? "vorwaermen" + k : "danach")}_{DateTime.Now:yyyyMMdd_HHmm}.jpg"), 0.9f);
            GD.Print($"WAFFEN Startbild {k}: Vorwärmen {(k <= 3 ? "läuft" : "fertig")}");
        }
        catch (Exception e) { GD.PushError("WAFFEN Startbild: " + e.Message); }
    }
    private int _warmFrames;
    /// <summary>Nach dem Vorwärmen: Hilfsmodelle freigeben, Sichtbarkeit wieder nach aktueller Waffe.</summary>
    private void Ego7WarmEnde()
    {
        // Leistungsprüfer 10.12.: im Messlauf (LS_MESS_WAFFEN) die Vorwärm-Bilder und das erste Bild danach als Beleg speichern
        if (_warmBild < 3 && _warmFrames > 0 && WarmBelegAn) WarmBild(++_warmBild);
        if (_warmFrames <= 0 || --_warmFrames > 0) return;
        WarmFreigeben();
    }

    private static T FindChildOf<T>(Node n) where T : Node
    {
        if (n is T t) return t;
        foreach (var c in n.GetChildren()) { var r = FindChildOf<T>(c); if (r != null) return r; }
        return null;
    }

    private static void SetVmFov(Node n, float fov)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                if (mi.GetSurfaceOverrideMaterial(i) is ShaderMaterial sm) sm.SetShaderParameter("vm_fov", fov);
        foreach (var c in n.GetChildren()) SetVmFov(c, fov);
    }

    /// <summary>Nach dem Waffenwechsel: Waffe an den 7DtD-Waffenknochen RightWeapon7 hängen (Bezug aus Faustrahmen Waffe7R im Ruhebild, siehe Bezug7) oder zurück an das Rig.</summary>
    private void Ego7Einrichten()
    {
        if (Def.Ego7 != null) Ego7Laden();
        bool an = Ego7Aktiv;
        if (_arms7 != null) _arms7.Visible = an;
        if (_arms != null) _arms.Visible = !an;
        var soll = an ? (Node)(_rw7 ?? _anker7) : this;
        if (_weapon.GetParent() != soll) { _weapon.GetParent()?.RemoveChild(_weapon); soll.AddChild(_weapon); }
        if (an)
        {
            _weapon.Transform = _rw7 != null ? Bezug7(Def) : new Transform3D(Basis.Identity, new Vector3(0f, Def.Ego7.Versatz, 0f));
            // Prüfhilfe Vergleichstafel (Ober-QS 10.12.): LS_W7_REF=res://…/w7_<Item>.glb zeigt das 7DtD-Bezugsmodell an RightWeapon7 (Einheitstransform) statt des Platzhalters
            if (OS.GetEnvironment("LS_W7_REF") is { Length: > 0 } w7 && _rw7 != null && GD.Load<PackedScene>(w7)?.Instantiate<Node3D>() is { } r7)
            {
                if (_model != null) _model.Visible = false;
                if (IsInstanceValid(_w7Ref)) _w7Ref.QueueFree();   // je Wechsel nur ein Bezugsmodell
                _w7Ref = r7; _rw7.AddChild(r7); Prepare(r7); SetVmFov(r7, Ego7Fov);
            }
            if (_model != null) { _model.Transform = Transform3D.Identity; SetVmFov(_model, Ego7Fov); }
            _clip7 = null;
        }
    }

    internal float ClipLaenge7(string n) => n != null && _clips7.TryGetValue(n, out var c) ? c.len : 0f;

    /// <summary>Dauer Ziehen/Wegstecken: 7DtD-Clip, sonst Regie-Clip, sonst feste Werte.</summary>
    private float EquipDauer(bool ziehen)
    {
        if (Ego7Aktiv) { float l = ClipLaenge7(ziehen ? Def.Ego7.Ziehen : Def.Ego7.Weg); if (l > 0.01f) return l; }
        return EquipClip(ziehen)?.Dauer ?? (ziehen ? 0.28f : 0.18f);
    }

    /// <summary>7DtD-Clip wählen und auf die Spielzeit stellen. Nur Wippen/Nachziehen der Spielfigur wirkt auf die ganze Armgruppe.</summary>
    private void Ego7Step(float dt)
    {
        var e = Def.Ego7; string clip; float t;
        bool weg = _wantId != _curId;
        if (DebugPhase is float dp) { clip = e.Schlag; t = dp * ClipLaenge7(clip); }
        else if (weg && ClipLaenge7(e.Weg) > 0f) { clip = e.Weg; t = (1f - _equip) * ClipLaenge7(clip); }
        else if (_equip < 1f && ClipLaenge7(e.Ziehen) > 0f) { clip = e.Ziehen; t = _equip * ClipLaenge7(clip); }
        else if (_swingT >= 0) { clip = e.Schlag; t = _swingT / MathF.Max(0.05f, Def.Dauer) * ClipLaenge7(clip); }
        else { clip = e.Ruhe; float l = ClipLaenge7(clip); t = l > 0f ? _ruheT % l : 0f; }
        if (clip == null || !_clips7.TryGetValue(clip, out var c7)) return;
        if (clip != _clip7)
        {
            // Überblendung nur zwischen laufenden Clips; erstes Bild nach dem Waffenwechsel ohne
            _ap7.Play(c7.name, _clip7 == null || DebugPhase != null ? 0f : Ego7Blend);
            _clip7 = clip;
        }
        float step = MathF.Min(dt, t);
        _ap7.Seek(t - step, false);
        _ap7.Advance(step);
        if (e.FingerFest) FingerFest7();
        if (e.GriffSitz) GriffSitz7(clip == e.Schlag ? t / MathF.Max(0.01f, ClipLaenge7(clip)) : -1f);
        if (_letzteWaffe7 != _curId) { _letzteWaffe7 = _curId; GD.Print($"WAFFEN Ego7 {Def.Id}: Ruhe {e.Ruhe}, Schlag {e.Schlag}, Versatz {e.Versatz:0.00}"); }
        _arms7.Transform = new Transform3D(Basis.FromEuler(_swayRot.X + _moveRot.X), _swayPos.X + _movePos.X + _land.X);
    }
    private string _letzteWaffe7;
    /// <summary>Lord 10.12. 17:35 (Machete im Schlag 0,35–0,42: die 7DtD-Hand zeigt die Innenseite zur Kamera, der Griff liegt neben der Faust):
    /// Der Griffsitz wird in diesem Phasenfenster leicht nachgestellt: Die rechte Hand rollt samt Waffe um ihre Längsachse (Unterarmachse), die Waffe
    /// bleibt starr in der Hand (Finger um den Griff, kein Spalt). Ein- und ausgeblendet ohne Sprung. Arm und Bahn des Armes bleiben 7DtD 1:1;
    /// nur Hand und Klinge weichen um die Rolle ab (AbwGrad, AbwCm = Weg des Griffs).</summary>
    private void GriffSitz7(float ph)
    {
        _sk7 ??= FindChildOf<Skeleton3D>(_arms7);
        if (_sk7 == null || _rw7 == null) return;
        if (_rhB7 == -2) { _rhB7 = _sk7.FindBone("RightHand"); int m = _sk7.FindBone("RightHandMiddle1"); _rhAchse7 = m >= 0 ? _sk7.GetBoneRest(m).Origin.Normalized() : Vector3.Up; }
        if (_rhB7 < 0) return;
        float w = ph < 0f ? 0f : Mathf.SmoothStep(GsVon, GsVon + GsRampe, ph) * (1f - Mathf.SmoothStep(GsBis, GsBis + GsRampe, ph));
        if (w <= 0f) { _abwLetzt = Vector3.Zero; return; }
        var q = new Quaternion(_rhAchse7, Mathf.DegToRad(GsRolle * w));
        _sk7.SetBonePoseRotation(_rhB7, _sk7.GetBonePoseRotation(_rhB7) * q);
        // Bezug7 prüft HasAnimation (Zeichenkette → StringName, 96 B je Aufruf): im Schlag nur den schon berechneten Wert aus dem Zwischenspeicher lesen
        if (!_bezug7.TryGetValue(Def.Id, out var bz)) bz = Bezug7(Def);
        var v = (_rw7.Transform * bz).Origin;   // Griffpunkt im Handrahmen
        var versch = v - q * v; AbwSprungMm = (versch - _abwLetzt).Length() * 1000f; _abwLetzt = versch;
        AbwCm = MathF.Max(AbwCm, versch.Length() * 100f); AbwGrad = MathF.Max(AbwGrad, MathF.Abs(GsRolle * w));
    }
    private int _rhB7 = -2; private Vector3 _rhAchse7;
    private static readonly float GsRampe = float.TryParse(OS.GetEnvironment("LS_GS_RAMPE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gm) ? gm : 0.34f;
    private static readonly float GsRolle = float.TryParse(OS.GetEnvironment("LS_GS_ROLLE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gr) ? gr : -25f;
    private static readonly float GsVon = float.TryParse(OS.GetEnvironment("LS_GS_VON"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gv) ? gv : 0.03f;
    private static readonly float GsBis = float.TryParse(OS.GetEnvironment("LS_GS_BIS"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gb) ? gb : 0.42f;
    private static readonly float FingerFaktor = float.TryParse(OS.GetEnvironment("LS_FINGER_FEST"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ff) ? ff : 2.0f;
    private Skeleton3D _sk7; private int[] _fingerB7; private Quaternion[] _fingerRest7; private bool[] _fingerDaumen7;
    private static readonly float DaumenFaktor = float.TryParse(OS.GetEnvironment("LS_DAUMEN_FEST"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var df) ? df : 1.0f;   // Daumen bleibt 7DtD 1:1
    /// <summary>Lord 10.12. 17:12 (Machete „nur Fingerspitzen“, Faust bleibt im Schlag geschlossen): Die 7DtD-Faust ist ein lockeres Bett –
    /// der Griff liegt auf den Fingern, im Ego bei 0,40 sieht man die offene Handfläche. Arm, Bahn und Waffenlage bleiben 1:1, nur die rechten
    /// Fingerglieder werden enger gekrümmt: Drehung Ruhelage→Clippose je Bild um FingerFaktor (LS_FINGER_FEST, Standard 2,0) verlängert.
    /// In jedem Clip (Ruhe, Ziehen, Schlag, Wegstecken) gleich → kein Sprung an Clipgrenzen (Code-QS 10.12.). Je Bild keine Belegung.</summary>
    private void FingerFest7()
    {
        _sk7 ??= FindChildOf<Skeleton3D>(_arms7);
        if (_sk7 == null) return;
        if (_fingerB7 == null)
        {
            var b = new List<int>(); var dm = new List<bool>();
            foreach (var f in new[] { "Index", "Middle", "Ring", "Pinky", "Thumb" })
                for (int g = 1; g <= 6; g++) { int k = _sk7.FindBone($"RightHand{f}{g}"); if (k >= 0) { b.Add(k); dm.Add(f == "Thumb"); } }
            _fingerDaumen7 = dm.ToArray(); _fingerB7 = b.ToArray(); _fingerRest7 = _fingerB7.Select(k => _sk7.GetBoneRest(k).Basis.GetRotationQuaternion()).ToArray();
        }
        for (int i = 0; i < _fingerB7.Length; i++)
            _sk7.SetBonePoseRotation(_fingerB7[i], _fingerRest7[i].Slerp(_sk7.GetBonePoseRotation(_fingerB7[i]), _fingerDaumen7[i] ? DaumenFaktor : FingerFaktor));
    }

    private void ApplyPose()
    {
        var pos = DebugHalt ?? Def.HaltPos; var rotDeg = DebugRot ?? Def.HaltRot;
        Vector3 sp = Vector3.Zero, sr = Vector3.Zero;
        if ((_swingT >= 0 || DebugPhase != null) && CurClip == null && Swings.TryGetValue(Def.Schwung, out var keys))
        {
            (sp, sr) = Sample(keys, SwingPhase);
            if (Def.Klasse == "faust" && _punchSide == 1) { sp.X = -sp.X; }
        }
        float e = EquipClipAktiv ? 0f : 1f - _equip; e *= e;
        var offP = _swayPos.X + _movePos.X + _land.X + sp + new Vector3(0.03f, -0.32f, 0.05f) * e;
        var offR = _swayRot.X + _moveRot.X + new Vector3(Mathf.DegToRad(sr.X), Mathf.DegToRad(sr.Y), Mathf.DegToRad(sr.Z)) + new Vector3(Mathf.DegToRad(-55f), Mathf.DegToRad(10f), 0) * e;
        var hold = Basis.FromEuler(new Vector3(Mathf.DegToRad(rotDeg.X), Mathf.DegToRad(rotDeg.Y), Mathf.DegToRad(rotDeg.Z)));
        var lageS = DebugLageStiel ?? Def.GriffStiel; var lageF = DebugLageFlaeche ?? Def.GriffFlaeche;
        if (DebugRot == null && lageS is Vector3 st && lageF is Vector3 fl)
        {
            // Lage über die Hand vorgeben: Griffrahmen (Y Stiel, Z Handfläche → Stiel), Waffe = Rahmen · Marker⁻¹
            var y = st.Normalized(); var z = (fl - y * fl.Dot(y)).Normalized();
            if (LageDrehTest is float ld) z = z.Rotated(y, Mathf.DegToRad(ld));
            var frame = new Basis(y.Cross(z), y, z);
            var marker = (_weapon.GlobalBasis.Orthonormalized().Inverse() * _gripR.GlobalBasis.Orthonormalized()).Orthonormalized();
            hold = frame * marker.Inverse();
        }
        if (Aim > 0f && _kimme != null && _korn != null)
        {
            // Visierlinie im Waffenraum, Waffe so drehen, dass sie entlang -Z der Kamera zeigt, Kimme auf die Augenachse
            var inv = _weapon.GlobalTransform.AffineInverse();
            Vector3 k = inv * _kimme.GlobalPosition, c = inv * _korn.GlobalPosition;
            var aimB = new Basis(new Quaternion((c - k).Normalized(), Vector3.Forward));
            var aimP = new Vector3(0, 0, -AimEye) - aimB * k + _aimCorr;
            hold = hold.Slerp(aimB, Aim); pos = pos.Lerp(aimP, Aim);
            offP *= 1f - 0.8f * Aim; offR *= 1f - 0.8f * Aim;   // ruhiger angelegt
        }
        var (rp, rr) = ReloadPose();
        offP += _kickPos.X * 0.05f + rp; offR += _kickRot.X * 0.05f + rr;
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

    // ---- Ego-Schwungclips 1:1 (Animations-Regie, assets/animation/ego/ego_nahkampf_schwung.*) ----
    internal sealed class SwingClip
    {
        public Animation Anim; public float Dauer, Fps, Ein = 0.08f, Aus = 0.12f;
        public (int bone, int track)[] Tracks;
        public (Vector3 m, Vector3 a, Vector3 w)[] Bahn;
        public Vector3[] Spitze;   // 0,5 m längs Stiel (Kameraraum), für die Schlagrichtung
        public Vector3?[] WristL;   // Handgelenk links (nur beidhändig)   // Stielmitte, Stielachse, Handgelenk rechts (Kameraraum, Ursprung Auge)
    }
    // je Rig: die Spuren speichern Knochenindizes dieses Skeletts
    private readonly Dictionary<string, SwingClip> _clipCache = new();
    private float _ruheT;
    /// <summary>Ziehen- (true) bzw. Wegsteckclip (false) der aktuellen Waffe, null ohne Clip.</summary>
    private SwingClip EquipClip(bool ziehen)
    {
        var n = ziehen ? Def.ZiehenClip : Def.WegsteckenClip;
        return n != null && _sk != null ? GetClip(n) : null;
    }
    /// <summary>Läuft gerade ein Ziehen-/Wegsteckclip? Dann entfällt die gerechnete Absenkung der Arme.</summary>
    private bool EquipClipAktiv => _equip < 1f && _curId != "\u0001" && DebugPhase == null && EquipClip(_wantId == _curId) != null;
    // 9.12.: Überblendung Ruheclip ↔ Schlagclip (Regie: Ansicht springt bis 7,5°), ohne Zuweisung je Bild
    private const float ClipBlendDauer = 0.12f;
    private SwingClip _letzterClip; private bool _letzterWarEquip; private string _letzteWaffe; private float _blendT = 1f, _dtClip; private Transform3D _blendArms, _letzteArms; private Quaternion[] _blendRot = Array.Empty<Quaternion>(), _letzteRot = Array.Empty<Quaternion>(); private bool[] _letzteGueltig = Array.Empty<bool>(), _blendGueltig = Array.Empty<bool>();
    internal float ClipBlend => Math.Clamp(_blendT / ClipBlendDauer, 0f, 1f);
    internal Transform3D? ArmeLage => _arms?.Transform;
    internal float EquipFortschritt => _equip;
    internal string AktuelleWaffe => _curId;
    private SwingClip CurClip => Def.SchwungClip != null && _sk != null ? GetClip(Def.SchwungClip) : null;
    /// <summary>Prüfwerte des letzten Clipbilds: Abstand Handgelenk und Winkel der Stielachse zur gelieferten Bahn.</summary>
    public float ClipRestWrist, ClipRestAchse, ClipGewicht, ClipRestWristL = -1f, ClipSchub, ClipLinksQuer, ClipDClip;

    private SwingClip GetClip(string name)
    {
        if (_clipCache.TryGetValue(name, out var c)) return c;
        c = _clipCache[name] = LoadSwingClip(name, _sk);
        // Leistungsprüfer 10.12.: im Release fiel das Rohr still auf die IK-Haltung zurück → einmal je Clip melden, was geladen wurde
        GD.Print(c != null ? $"WAFFEN Clip {name}: geladen ({c.Tracks.Length} Spuren, {c.Dauer:0.00} s)" : $"WAFFEN Clip {name}: NICHT geladen (json {(WeaponDefs.ClipJsonFor(name) != null ? "da" : "fehlt")}) → Rückfall IK-Haltung");
        return c;
    }

    /// <summary>Knochen, die ein Schwungclip bewegen darf: Schlüsselbein, Arm, Hand, Finger.</summary>
    internal static bool IsArmBone(string bn) => bn.StartsWith("clavicle") || bn.StartsWith("upperarm") || bn.StartsWith("lowerarm") || bn.StartsWith("hand_")
        || bn.StartsWith("thumb") || bn.StartsWith("index") || bn.StartsWith("middle") || bn.StartsWith("ring") || bn.StartsWith("pinky");

    /// <summary>Lädt einen Ego-Schwungclip für ein Skelett (Spurenindizes gelten nur für dieses Skelett).</summary>
    internal static SwingClip LoadSwingClip(string name, Skeleton3D _sk)
    {
        SwingClip c;
        var json = WeaponDefs.ClipJsonFor(name);
        if (string.IsNullOrEmpty(json)) return null;
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.GetProperty("clips").TryGetProperty(name, out var cj)) { GD.PrintErr($"Schwungclip {name} fehlt"); return null; }
        string datei = root.GetProperty("datei").GetString(), clip = cj.GetProperty("clip").GetString();
        if (!ResourceLoader.Exists(datei)) { GD.PrintErr($"Schwungclip-Datei fehlt: {datei}"); return null; }
        // Ober-QS 10.12. (P2): nicht importierte glb (z. B. nach Clip-Tausch ohne --import) lieferte hier eine NullReferenceException.
        // Rückfall: kein Clip (null) → Ruhe/Schwung über IK und Schwungtabelle wie ohne Clip, eine Fehlerzeile je Clip (GetClip merkt sich null).
        if (GD.Load<PackedScene>(datei) is not PackedScene ps) { GD.PrintErr($"Schwungclip-Datei nicht importiert: {datei} ({name}), Rückfall ohne Clip"); return null; }
        var inst = ps.Instantiate();
        var aps = inst.FindChildren("*", "AnimationPlayer", true, false);
        if (aps.Count == 0 || aps[0] is not AnimationPlayer ap || !ap.HasAnimation(clip)) { inst.Free(); GD.PrintErr($"Clip {clip} nicht in {datei}"); return null; }
        c = new SwingClip { Anim = (Animation)ap.GetAnimation(clip).Duplicate(), Dauer = cj.GetProperty("dauer_s").GetSingle(), Fps = cj.GetProperty("fps").GetSingle() };
        inst.Free();
        if (cj.TryGetProperty("ueberblendung_s", out var ub)) { c.Ein = ub.GetProperty("ein").GetSingle(); c.Aus = ub.GetProperty("aus").GetSingle(); }
        // nur Arme und Finger: Rumpf/Kopf/Beine bleiben weg, die Lage der Arme kommt aus der Bahn (starre Einpassung)
        var tr = new List<(int, int)>();
        for (int i = 0; i < c.Anim.GetTrackCount(); i++)
        {
            if (c.Anim.TrackGetType(i) != Animation.TrackType.Rotation3D) continue;
            var path = c.Anim.TrackGetPath(i).ToString(); var bn = path[(path.LastIndexOf(':') + 1)..];
            if (!IsArmBone(bn)) continue;
            int b = _sk.FindBone(bn); if (b >= 0) tr.Add((b, i));
        }
        c.Tracks = tr.ToArray();
        var bahn = new List<(Vector3, Vector3, Vector3)>();
        foreach (var f in cj.GetProperty("bahn").EnumerateArray()) bahn.Add((V(f, "mitte"), V(f, "achse"), V(f, "handgelenk")));
        c.Bahn = bahn.ToArray();
        c.Spitze = cj.GetProperty("bahn").EnumerateArray().Select(f => f.TryGetProperty("spitze", out _) ? V(f, "spitze") : Vector3.Zero).ToArray();
        c.WristL = cj.GetProperty("bahn").EnumerateArray().Select(f => f.TryGetProperty("handgelenk_l", out _) ? V(f, "handgelenk_l") : (Vector3?)null).ToArray();
        return c;
    }

    // ---- Ego-Haltclips der Regie (Schusswaffen) 1:1: Arme und Finger aus dem Clip, Kamera am Augenmarker, Waffe folgt der rechten Hand ----
    internal sealed class HoldAnim { public Animation Anim; public (int bone, int track)[] Tracks; public Vector3[] Versatz; public float Dauer; }
    private readonly Dictionary<string, HoldAnim> _holdCache = new();
    /// <summary>Augen relativ zum Kopfknochen (Spielerfigur v2.1, Knoten „Augen“).</summary>
    private static readonly Vector3 AugenImKopf = new(0f, 0.04252f, 0.09335f);
    /// <summary>Hüfthaltung: der Clip „halten“ steht im Anschlag (Visierlinie); an der Hüfte tiefer, rechts und näher.</summary>
    public static readonly Vector3 HueftVersatz = new(0.14f, 0.02f, 0.08f);
    public bool HoldAktiv { get; private set; }
    /// <summary>Bereitschaft an der Hüfte: ganze Gruppe um die Kamera-X-Achse gesenkt (Grad, negativ = Mündung nach unten).</summary>
    public static float HueftNeigung = -10f, HueftGier = 20f;   // Bild-QS 8.12.: Mündung zum Ziel, gesenkt, Waffe seitlich lesbar
    /// <summary>Anschlag: näher ans Auge, damit Waffe, Kimme/Korn und beide Hände groß im Bild sind.</summary>
    public static Vector3 ZielVersatz = new(0f, 0f, 0.12f);
    private int _headBone = -2;
    private WeaponDef _holdDef; private HoldAnim _holdH, _holdS;

    private HoldAnim GetHold(string datei, string json, string name)
    {
        string key = datei + "|" + name;
        if (_holdCache.TryGetValue(key, out var h)) return h;
        h = null;
        if (ResourceLoader.Exists(datei))
        {
            var inst = GD.Load<PackedScene>(datei).Instantiate();
            var aps = inst.FindChildren("*", "AnimationPlayer", true, false);
            if (aps.Count > 0 && aps[0] is AnimationPlayer ap && ap.HasAnimation(name))
            {
                h = new HoldAnim { Anim = (Animation)ap.GetAnimation(name).Duplicate() };
                h.Dauer = (float)h.Anim.Length;
                var tr = new List<(int, int)>();
                for (int i = 0; i < h.Anim.GetTrackCount(); i++)
                {
                    if (h.Anim.TrackGetType(i) != Animation.TrackType.Rotation3D) continue;
                    var path = h.Anim.TrackGetPath(i).ToString(); var bn = path[(path.LastIndexOf(':') + 1)..];
                    if (!IsArmBone(bn)) continue;
                    int b = _sk.FindBone(bn); if (b >= 0) tr.Add((b, i));
                }
                h.Tracks = tr.ToArray();
            }
            inst.Free();
            var js = FileAccess.GetFileAsString(json);
            if (h != null && !string.IsNullOrEmpty(js))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(js);
                if (doc.RootElement.GetProperty("clips").TryGetProperty(name, out var cj))
                {
                    if (cj.TryGetProperty("sekunden", out var sek)) h.Dauer = sek.GetSingle();
                    if (cj.TryGetProperty("waffen_versatz_godot_je_bild", out var vv))
                        h.Versatz = vv.EnumerateArray().Select(a => new Vector3(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle())).ToArray();
                }
            }
        }
        if (h == null) GD.PrintErr($"Haltclip {name} fehlt in {datei}");
        _holdCache[key] = h;
        return h;
    }

    private void PlayHold()
    {
        HoldAktiv = false;
        if (Def.HalteDatei == null || _sk == null || _model == null || _curId != Def.Id) return;
        // Clips je Waffe merken: der Schlüssel aus Zeichenketten kostet sonst Zuweisungen pro Bild
        if (!ReferenceEquals(_holdDef, Def)) { _holdDef = Def; _holdH = GetHold(Def.HalteDatei, Def.HalteJson, Def.HalteClip); _holdS = Def.SchussClip != null ? GetHold(Def.HalteDatei, Def.HalteJson, Def.SchussClip) : null; }
        var hold = _holdH;
        if (hold == null) return;
        var shot = _fireT >= 0f ? _holdS : null;
        var h = shot != null && _fireT < shot.Dauer ? shot : hold;
        float t = h == shot ? _fireT : _time % h.Dauer;
        for (int i = 0; i < h.Tracks.Length; i++) { var (b, tr) = h.Tracks[i]; _sk.SetBonePoseRotation(b, h.Anim.RotationTrackInterpolate(tr, t)); }
        _sk.ForceUpdateAllBoneTransforms();
        // Arme so legen, dass der Augenmarker auf der Kamera sitzt (Modell schaut +Z, Kamera -Z: 180° um Y)
        if (_headBone == -2) _headBone = _sk.FindBone("head");
        if (_headBone < 0) return;
        var eyeG = _sk.GlobalTransform * (_sk.GetBoneGlobalPose(_headBone) * AugenImKopf);
        var eye = new Transform3D(_sk.GlobalBasis.Orthonormalized(), eyeG);
        Vector3 vers = Vector3.Zero;
        if (h.Versatz is { Length: > 0 } va) vers = va[Math.Clamp((int)(t * 60f), 0, va.Length - 1)];
        // Nachladen (bis der Nachladeclip der Regie frei ist): beide Hände bleiben in der heilen Haltepose, die Waffe senkt sich
        // nach unten aus dem Bild und kippt; Magazinwechsel passiert außerhalb des Bildes (Ober-QS 8.12.: keine verformte Hand)
        float rw = 0f;
        if (Reloading)
        {
            float u = _reloadT / _reloadDur; rw = Smooth(Math.Clamp(u / 0.2f, 0f, 1f)) * Smooth(Math.Clamp((1f - u) / 0.2f, 0f, 1f));
            if (_mag != null)
            {
                // Magazin fällt aus dem Schacht (unten aus dem Bild), neues kommt von unten hinein
                float o = u < 0.25f ? 0f : u < 0.4f ? Smooth((u - 0.25f) / 0.15f) : u < 0.6f ? 1f : u < 0.75f ? 1f - Smooth((u - 0.6f) / 0.15f) : 0f;
                _mag.Transform = _magRest.Translated(-_magRest.Basis.Y.Normalized() * 0.12f * o);
                _mag.Visible = o < 0.99f;
            }
        }
        else if (_mag != null && !_mag.Visible) _mag.Visible = true;
        var dbg = HaltDbgTest;
        float hipPitch = dbg != null ? dbg[0] : HueftNeigung;
        var hipOff = HueftVersatz; float hipYaw = HueftGier;
        if (HuefteTest is { } q) { hipOff = new Vector3(q[0], q[1], q[2]); hipPitch = q[3]; if (q.Length > 4) hipYaw = q[4]; }
        var aimOff = dbg != null ? new Vector3(0f, dbg[1], dbg[2]) : ZielVersatz;
        var off = vers + hipOff * (1f - Aim) + _swayPos.X + _movePos.X + _land.X + _kickPos.X * 0.05f + new Vector3(-0.04f, -0.30f, 0.08f) * rw;
        off += aimOff * Aim;
        var groupRot = Basis.FromEuler(_swayRot.X + _moveRot.X + _kickRot.X * 0.05f + new Vector3(Mathf.DegToRad(30f), 0f, Mathf.DegToRad(20f)) * rw
            + new Vector3(Mathf.DegToRad(hipPitch), Mathf.DegToRad(hipYaw), 0f) * (1f - Aim));
        // Visierlinie auf die Blickachse: als Drehung der ganzen Gruppe um das Auge (eine Verschiebung schöbe den Unterarm quer ins Bild)
        var aimTurn = new Basis(Vector3.Up, MathF.Atan2(-_aimCorr.X, 0.33f) * Aim) * new Basis(Vector3.Right, MathF.Atan2(_aimCorr.Y, 0.33f) * Aim);
        var weaponRot = groupRot;   // Lauf bleibt parallel zur Blickachse, nur die Arme drehen mit
        off = aimTurn * off; groupRot = aimTurn * groupRot;
        var want = GlobalTransform * new Transform3D(groupRot * new Basis(Vector3.Up, Mathf.Pi), off);
        var e = 1f - _equip; e *= e;
        want = want.Translated(GlobalBasis * new Vector3(0.03f, -0.32f, 0.05f) * e);
        _arms.GlobalTransform = want * eye.AffineInverse() * _arms.GlobalTransform;
        _sk.ForceUpdateAllBoneTransforms();
        // Waffe folgt der rechten Hand (Griffmarker in der Handfläche), Zeigefinger an den Abzug
        var rigInv = GlobalTransform.AffineInverse();
        var handNow = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
        var markerInWeapon = _weapon.GlobalTransform.AffineInverse() * _gripR.GlobalTransform;
        var gripPt = (handNow * GripInHand()).Origin;
        // Lage: Lauf entlang der Blickachse (der Clip steht in der Visierlinie), Griffpunkt in der Handfläche
        var wb = _weapon.Basis;
        if (_kimme != null && _korn != null)
        {
            var inv = _weapon.GlobalTransform.AffineInverse();
            Vector3 k = inv * _kimme.GlobalPosition, c = inv * _korn.GlobalPosition;
            wb = weaponRot * new Basis(new Quaternion((c - k).Normalized(), Vector3.Forward));
        }
        _weapon.Transform = new Transform3D(wb, gripPt - wb * markerInWeapon.Origin);
        if (_trigger != null) AlignTrigger();
        _sk.ForceUpdateAllBoneTransforms();
        HoldAktiv = true;
    }

    /// <summary>Rahmen aus Stielmitte, Stielachse und Handgelenk (Y Achse, Z zum Handgelenk).</summary>
    private static Transform3D BahnFrame(Vector3 m, Vector3 a, Vector3 w)
    {
        var y = a.Normalized(); var z = w - m; z = (z - y * z.Dot(y)).Normalized();
        return new Transform3D(new Basis(y.Cross(z), y, z), m);
    }

    private Transform3D _armsRest;
    // Prüfhilfen der Vorschau (LS_VM "x,y,z", LS_VM_NICK Grad): einmal gelesen, nicht pro Bild
    private static float[] EnvFloats(string name) => OS.GetEnvironment(name) is { Length: > 0 } v ? v.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray() : null;
    private static readonly float? ClipDrehTest = OS.GetEnvironment("LS_CLIP_DREH") is { Length: > 0 } cd ? float.Parse(cd, System.Globalization.CultureInfo.InvariantCulture) : null;
    private static readonly float[] KippTest = EnvFloats("LS_CLIP_KIPP");
    /// <summary>Griffsuche im Test (WaffenTest.GriffSuche), sonst null.</summary>
    internal static float? SucheDreh; internal static float[] SucheKipp;
    private static readonly float? StielDrehTest = EnvFloats("LS_STIEL_DREH") is { Length: 1 } sd ? sd[0] : null;
    private static readonly float[] HaltDbgTest = EnvFloats("LS_HALT_DBG"), HuefteTest = EnvFloats("LS_HUEFTE");
    private static readonly Vector3? VmTest = OS.GetEnvironment("LS_VM") is { Length: > 0 } lv ? ParseVec(lv) : null;
    private static readonly float? VmNickTest = OS.GetEnvironment("LS_VM_NICK") is { Length: > 0 } ln ? float.Parse(ln, System.Globalization.CultureInfo.InvariantCulture) : null;
    private static readonly Vector3[] VmKurveTest = OS.GetEnvironment("LS_VM_KURVE") is { Length: > 0 } lk ? lk.Split(';').Select(ParseVec).ToArray() : null;
    /// <summary>Nicken/Gieren der Schwungbahn zur Phase: Stützpunkte (Phase, Nicken, Gieren), weich (smoothstep) dazwischen.</summary>
    internal static (float nick, float gier) KurveBei(Vector3[] k, float ph)
    {
        if (ph <= k[0].X) return (k[0].Y, k[0].Z);
        for (int i = 1; i < k.Length; i++)
            if (ph <= k[i].X)
            {
                float u = (ph - k[i - 1].X) / MathF.Max(1e-4f, k[i].X - k[i - 1].X); u = u * u * (3 - 2 * u);
                return (Mathf.Lerp(k[i - 1].Y, k[i].Y, u), Mathf.Lerp(k[i - 1].Z, k[i].Z, u));
            }
        return (k[^1].Y, k[^1].Z);
    }
    private static Vector3 ParseVec(string v) { var q = v.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(q[0], q[1], q[2]); }
    private Quaternion[] _clipRest = new Quaternion[64];
    private bool _armsRestSet;

    /// <summary>Spielt den Schwungclip 1:1 auf die Arme: Knochen aus dem Clip, Arme starr so eingepasst, dass Griff und
    /// Handgelenk der rechten Hand auf der gelieferten Bahn liegen (plus vm_versatz), Waffe folgt der rechten Hand.
    /// Ein- und Ausblenden gegen die Ruhehaltung.</summary>
    private string _diagId, _diagFrueh, _diagRuhe;
    private void PlayClip()
    {
        // LP-12: ohne geladene Arme (z. B. Assets nicht importiert) nichts tun – vorher Ausnahme in jedem Bild (36 KB je Bild)
        if (_arms == null || _sk == null || _ik == null) return;
        if (!_armsRestSet) { _armsRest = _arms.Transform; _armsRestSet = true; }
        _arms.Transform = _armsRest;
        var c = CurClip; float ph = SwingPhase;
        ClipGewicht = 0f;
        bool ruheClip = Def.RuheClip || RuheClipTest || EquipClipAktiv;
        if (c == null || _model == null || (ph < 0f && !ruheClip))
        {
            if (_diagFrueh != Def.Id) { _diagFrueh = Def.Id; GD.Print($"WAFFEN Kein Clip {Def.Id}: Clip {(c != null ? "da" : "null")}, Modell {(_model != null ? "da" : "null")}, Phase {ph:0.00}, ruhe {ruheClip}, RuheClipName {Def.RuheClipName ?? "-"}, Skelett {(_sk != null ? "da" : "null")}"); }
            return;
        }
        float t;
        bool equipClip = EquipClipAktiv;
        if (equipClip)
        {
            // 9.12.: Ziehen/Wegstecken als Regie-Clip (7DtD), Fortschritt = _equip, Gewicht 1
            bool ziehen = _wantId == _curId; c = EquipClip(ziehen);
            t = (ziehen ? _equip : 1f - _equip) * c.Dauer; ph = 0f; ruheClip = true;
        }
        else if (ph < 0f && Def.RuheClipName != null && _sk != null && GetClip(Def.RuheClipName) is SwingClip rc)
        {
            // 9.12.: eigener Ruheclip in Schleife (Regie 7DtD), Gewicht 1
            c = rc; t = _ruheT % rc.Dauer; ph = 0f;
        }
        else { if (ph < 0f) ph = 0f; t = ph * c.Dauer; }
        float w = Math.Clamp(t / c.Ein, 0f, 1f) * Math.Clamp((c.Dauer - t) / c.Aus, 0f, 1f);
        w = w * w * (3 - 2 * w);
        if (ruheClip) w = 1f;   // Ruhe = erstes Clipbild, Schwung ohne Überblendung zur IK-Lage
        ClipGewicht = w;
        if (_diagId != Def.Id)
        {
            // Leistungsprüfer 10.12.: im Messlauf (Release) offene Hand/blasse Haut trotz geladener Clips → einmal je Waffe Zustand ausgeben
            _diagId = Def.Id;
            string mat = "?";
            foreach (var n in _arms.FindChildren("*", "MeshInstance3D", true, false))
                if (n is MeshInstance3D m) { var a = m.GetActiveMaterial(0); mat = $"{m.Name}: {(a is ShaderMaterial sm ? "Shader " + (sm.Shader?.ResourcePath ?? "-") + ", tex " + (sm.GetShaderParameter("albedo_tex").Obj != null ? "ja" : "NEIN") : a?.GetType().Name ?? "kein")}, override {(m.GetSurfaceOverrideMaterial(0) != null ? "ja" : "nein")}, sichtbar {m.IsVisibleInTree()}"; break; }
            GD.Print($"WAFFEN Anwenden {Def.Id}: Clip {c.Anim?.ResourceName} t {t:0.00} Gewicht {w:0.00} ruhe {ruheClip} equip {_equip:0.00} FingerClip {Def.FingerClip} | Arme {mat} | Kamera {GetViewport()?.GetCamera3D()?.GetPath()} Rig sichtbar {IsVisibleInTree()}");
        }
        if (!equipClip && _diagRuhe != Def.Id)
        {
            // Ober-QS 10.12.: erste Zeile zeigt oft nur Ziehen bei t 0 → einmal auch den ersten Clip nach dem Ziehen (Ruhe/Schlag)
            _diagRuhe = Def.Id;
            GD.Print($"WAFFEN Ruhe {Def.Id}: Clip {c.Anim?.ResourceName} t {t:0.00} Phase {SwingPhase:0.00} Gewicht {w:0.00} ruhe {ruheClip} RuheClipName {Def.RuheClipName ?? "-"} FingerClip {Def.FingerClip} Spuren {c.Tracks.Length}");
        }
        if (w <= 0f) return;
        // Ruhepose merken, Clippose setzen
        if (_clipRest.Length < c.Tracks.Length) _clipRest = new Quaternion[c.Tracks.Length];
        var rest = _clipRest;   // wiederverwendet: keine Zuweisung pro Bild im Schwung
        // Wechsel Ruheclip ↔ Schlagclip derselben Waffe: vom letzten Bild aus überblenden (Ziehen/Wegstecken nicht: dort zählt die Bahn)
        bool wechsel = c != _letzterClip;
        if (wechsel)
        {
            bool blenden = !equipClip && _letzterClip != null && !_letzterWarEquip && _letzteWaffe == Def.Id;
            _blendT = blenden ? 0f : ClipBlendDauer;
            if (blenden) _blendArms = _letzteArms;
            _letzterClip = c;
        }
        else _blendT = MathF.Min(ClipBlendDauer, _blendT + _dtClip);
        _letzterWarEquip = equipClip; _letzteWaffe = Def.Id;
        float blendS = ClipBlend; blendS = blendS * blendS * (3 - 2 * blendS);
        int nb = _sk.GetBoneCount();
        if (_letzteRot.Length < nb) { _letzteRot = new Quaternion[nb]; _blendRot = new Quaternion[nb]; _letzteGueltig = new bool[nb]; _blendGueltig = new bool[nb]; }
        if (wechsel) Array.Copy(_letzteGueltig, _blendGueltig, nb);
        for (int i = 0; i < c.Tracks.Length; i++)
        {
            var (b, tr) = c.Tracks[i];
            rest[i] = _sk.GetBonePoseRotation(b);
            _sk.SetBonePoseRotation(b, c.Anim.RotationTrackInterpolate(tr, t));
        }
        // Ausgangspose = Endpose des letzten Bilds (nicht rest[]: SolveArms hat die Arme vorher schon per IK verstellt)
        if (wechsel && _blendT < ClipBlendDauer) Array.Copy(_letzteRot, _blendRot, _letzteRot.Length);
        if (blendS < 1f)
            for (int i = 0; i < c.Tracks.Length; i++) { var (b, _) = c.Tracks[i]; if (_blendGueltig[b]) _sk.SetBonePoseRotation(b, _blendRot[b].Normalized().Slerp(_sk.GetBonePoseRotation(b).Normalized(), blendS)); }
        // Bild-QS 8.12. (P1): Im Schwungclip öffnen sich die Finger um den Treffmoment, der Stiel liegt dann auf der
        // offenen Hand. Finger deshalb aus der geschlossenen Griffpose (griffe.json, auf die auch GripInHand abgestimmt ist).
        if (!FingerAusClip && !Def.FingerClip) { HoldFingers(_ik.R); if (Def.Haende >= 2) HoldFingers(_ik.L); }
        _sk.ForceUpdateAllBoneTransforms();
        // Bahn zur Zeit t (lineare Mischung der Bilder)
        float fi = Math.Clamp(t * c.Fps, 0f, c.Bahn.Length - 1); int i0 = (int)fi, i1 = Math.Min(i0 + 1, c.Bahn.Length - 1); float fr = fi - i0;
        var (m0, a0, w0) = c.Bahn[i0]; var (m1, a1, w1) = c.Bahn[i1];
        var vm = VmTest ?? Def.VmVersatz;
        var bahnF = BahnFrame(m0.Lerp(m1, fr) + vm, a0.Lerp(a1, fr), w0.Lerp(w1, fr) + vm);
        var kurve = VmKurveTest ?? Def.VmKurve;
        float nick = VmNickTest ?? Def.VmNicken, gier = 0f;
        if (kurve != null && kurve.Length > 0) (nick, gier) = KurveBei(kurve, ph);
        var nickB = nick != 0f || gier != 0f ? new Basis(Vector3.Up, Mathf.DegToRad(gier)) * new Basis(Vector3.Right, Mathf.DegToRad(nick)) : Basis.Identity;
        if (nick != 0f || gier != 0f) bahnF = new Transform3D(nickB, Vector3.Zero) * bahnF;
        var gripInHand = GripInHand();
        // Bild-QS P1 8.12.: Stielachse in die Mitte der Fingerkrümmung legen (vorher lag der Stiel ~1,5 cm zu weit außen,
        // die Mittelglieder 38–40 mm von der Achse statt ~25 mm, der Stiel lag in der Ich-Sicht über den Fingern)
        if (_griffMitteId != Def.Id) { _griffMitteId = Def.Id; _griffMitte = GriffMitte(gripInHand); }
        if (!GriffMitteAus) gripInHand = new Transform3D(gripInHand.Basis, gripInHand.Origin + _griffMitte);
        if (GriffDruck && _griffDruckId != Def.Id) { _griffDruckId = Def.Id; GD.Print($"GRIFF {Def.Id} origin {gripInHand.Origin} X {gripInHand.Basis.X} Y {gripInHand.Basis.Y} Z {gripInHand.Basis.Z} mitte+ {_griffMitte}"); }
        var rigInv = GlobalTransform.AffineInverse();
        var hand = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
        var grip = hand * gripInHand;
        var ourF = BahnFrame(grip.Origin, grip.Basis.Y, hand.Origin);
        var corr = bahnF * ourF.AffineInverse();
        var sway = new Transform3D(Basis.FromEuler(_swayRot.X + _moveRot.X), _swayPos.X + _movePos.X + _land.X);
        var armsClip = sway * corr * _armsRest;
        // Prüfwerte gegen die Bahn (ohne Feder)
        var handFit = corr * hand; var gripFit = handFit * gripInHand;
        ClipRestWrist = (handFit.Origin - nickB * (w0.Lerp(w1, fr) + vm)).Length();
        ClipRestAchse = Mathf.RadToDeg(gripFit.Basis.Y.Normalized().AngleTo(nickB * a0.Lerp(a1, fr).Normalized()));
        var markerInWeapon = _weapon.GlobalTransform.AffineInverse() * _gripR.GlobalTransform;
        // Regie 8.12.: Waffe in der Hand um die Stielachse drehen (Axtschneide in Schlagrichtung statt Breitseite)
        float stielDreh = StielDrehTest ?? Def.ClipStielDreh;
        if (stielDreh != 0f) markerInWeapon *= new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(-stielDreh)), Vector3.Zero);
        // Beidhändig beim Ein-/Ausblenden: Lage der linken Hand an der Waffe im reinen Clip merken
        Transform3D? leftInWeapon = null;
        if (w < 1f && _gripL != null)
        {
            _arms.Transform = armsClip;
            var hC = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
            var weaponClip = hC * gripInHand * markerInWeapon.AffineInverse();
            weaponClip = new Transform3D(weaponClip.Basis, weaponClip.Origin - (hC * gripInHand).Basis.Y.Normalized() * Def.ClipGriffR);
            var lC = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.L.Hand) * GripInHand(_ik.L);
            leftInWeapon = weaponClip.AffineInverse() * lC;
        }
        if (blendS < 1f) armsClip = _blendArms.InterpolateWith(armsClip, blendS);
        if (w < 1f)
        {
            for (int i = 0; i < c.Tracks.Length; i++)
            {
                var (b, _) = c.Tracks[i];
                _sk.SetBonePoseRotation(b, rest[i].Normalized().Slerp(_sk.GetBonePoseRotation(b).Normalized(), w));
            }
            _arms.Transform = _armsRest.InterpolateWith(armsClip, w);
        }
        else _arms.Transform = armsClip;
        // Bild-QS 8.12. (P1): Hand um die Unterarmachse drehen (Pronation) und am Handgelenk kippen, damit in der
        // Ich-Sicht Handrücken und umschließende Finger vor dem Stiel liegen statt der offenen Handfläche. Die Waffe folgt der Hand.
        // Code-QS: bei vollem Clipgewicht nur ein Skelett-Update je Bild; Elternknochen der Hand statt Annahme „Unterarm“.
        float dreh = (SucheDreh ?? ClipDrehTest ?? Def.ClipUnterarm) * w;
        var kipp = SucheKipp ?? KippTest ?? Def.ClipKipp;
        bool handDreh = dreh != 0f || (kipp is { Length: 4 } && kipp[3] != 0f && w > 0f);
        if (w < 1f || !handDreh) _sk.ForceUpdateAllBoneTransforms();
        if (handDreh)
        {
            int hb = _ik.R.Hand, pb = _sk.GetBoneParent(hb);
            var hG = _sk.GetBoneGlobalPose(hb);
            var pG = pb >= 0 ? _sk.GetBoneGlobalPose(pb) : Transform3D.Identity;
            var lG = _sk.GetBoneGlobalPose(_ik.R.Low);
            var b = hG.Basis;
            if (dreh != 0f) b = new Basis((hG.Origin - lG.Origin).Normalized(), Mathf.DegToRad(dreh)) * b;
            if (kipp is { Length: 4 } k && k[3] != 0f && w > 0f)
            {
                var axS = (_sk.GlobalBasis.Inverse() * (GlobalBasis * new Vector3(k[0], k[1], k[2]))).Normalized();
                b = new Basis(axS, Mathf.DegToRad(k[3] * w)) * b;
            }
            _sk.SetBonePoseRotation(hb, (pG.Basis.Inverse() * b).GetRotationQuaternion());
            _sk.ForceUpdateAllBoneTransforms();
        }
        // Waffe folgt der rechten Hand
        var handNow = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
        var markerLLocal = _gripL != null ? _weapon.GlobalTransform.AffineInverse() * _gripL.GlobalTransform : Transform3D.Identity;
        _weapon.Transform = handNow * gripInHand * markerInWeapon.AffineInverse();
        if (_gripL != null && Def.Haende >= 2)
        {
            // Prüfwerte: wo greift die Clip-Linke längs/quer zum Stiel (rechte Hand = 0, + Richtung Kopf)
            var gripNow = handNow * gripInHand; var ax = gripNow.Basis.Y.Normalized();
            var lNow = rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.L.Hand) * GripInHand(_ik.L);
            var dl = lNow.Origin - gripNow.Origin; ClipDClip = dl.Dot(ax); ClipLinksQuer = (dl - ax * ClipDClip).Length();
            ClipSchub = Def.ClipGriffR;
            // rechte Hand greift im Clip weiter oben am Stiel (Linke darunter, wie beim Holzhacken)
            _weapon.Transform = new Transform3D(_weapon.Transform.Basis, _weapon.Transform.Origin - ax * Def.ClipGriffR * w);
        }
        if (leftInWeapon is Transform3D liw)
        {
            // linke Hand bleibt an der Waffe: Griffpunkt zwischen Ruhegriff (Hand_L) und Clipgriff
            var target = GlobalTransform * _weapon.Transform * markerLLocal.InterpolateWith(liw, w);
            _ik.ExtraTwistDeg = Def.DrehungL != 0 ? Def.DrehungL : -Def.Drehung;
            _ik.Solve(_ik.L, _sk.GlobalTransform.AffineInverse() * target, 62f, Def.Griff);
            _ik.ExtraTwistDeg = 0f;
            _sk.ForceUpdateAllBoneTransforms();
        }
        _letzteArms = _arms.Transform;
        Array.Clear(_letzteGueltig);
        for (int i = 0; i < c.Tracks.Length; i++) { var (b, _) = c.Tracks[i]; _letzteRot[b] = _sk.GetBonePoseRotation(b); _letzteGueltig[b] = true; }
        WristR = WristRWunsch = 0f;
        ClipRestWristL = -1f;
        if (c.WristL[i0] is Vector3 l0 && c.WristL[i1] is Vector3 l1)
            ClipRestWristL = ((rigInv * _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.L.Hand)).Origin - nickB * (l0.Lerp(l1, fr) + vm)).Length();
    }

    /// <summary>Weltlage des Handknochens (Prüfwerte), null ohne Arme.</summary>
    internal Vector3? HandWelt(bool links) => _sk == null || _ik == null ? null : _sk.GlobalTransform * _sk.GetBoneGlobalPose(links ? _ik.L.Hand : _ik.R.Hand).Origin;

    /// <summary>Prüfwerte Ich-Sicht (Bild-QS P1 8.12.): wie viele Fingermittelglieder (Zeige- bis Kleinfinger) aus der Kamera
    /// hinter dem Stiel verdeckt liegen (Sehstrahl zum Gelenk trifft den Stiel, und die Fingeroberseite liegt hinter
    /// der Stieloberfläche), und die Richtung Stielachse → Klinge (Mitte Klinge_A/B) im Kameraraum (z > 0 = zum Auge).</summary>
    /// <summary>Bild-QS 8.12. 17:20: Kosinus Handflächennormale (Handfläche → Stiel, griffe.json "normale" im hand_r-Raum) zur Richtung Hand → Auge.
    /// &gt; 0: man sieht die Handfläche/der Stiel liegt vor den Fingern; &lt; 0: Handrücken zur Kamera, Finger laufen vorn um den Stiel.</summary>
    /// <summary>Bild-QS 8.12. 17:35 (Liste D): 3D-Winkel Unterarm (Elternknochen → hand_r) zu Mittelhand (hand_r → middle_01_r) in Grad;
    /// zusätzlich Beugung/Streckung und Seitneigung (Anteile in Handflächennormale bzw. quer).</summary>
    internal (float gesamt, float beuge, float seit) HandgelenkWinkel()
    {
        if (_sk == null || _ik == null) return (0, 0, 0);
        int hb = _ik.R.Hand, pb = _sk.GetBoneParent(hb), mb = _sk.FindBone("middle_01_r");
        if (pb < 0 || mb < 0) return (0, 0, 0);
        var h = _sk.GetBoneGlobalPose(hb); var u = (h.Origin - _sk.GetBoneGlobalPose(pb).Origin).Normalized();
        var m = (_sk.GetBoneGlobalPose(mb).Origin - h.Origin).Normalized();
        var n = (h.Basis * new Vector3(-0.67735f, 0.50558f, 0.5344f)); n = (n - u * n.Dot(u)).Normalized(); var q = u.Cross(n).Normalized();
        float g = Mathf.RadToDeg(u.AngleTo(m));
        float beuge = Mathf.RadToDeg(MathF.Atan2(m.Dot(n), m.Dot(u))), seit = Mathf.RadToDeg(MathF.Atan2(m.Dot(q), m.Dot(u)));
        return (g, beuge, seit);
    }

    /// <summary>Schlagrichtung im Kameraraum zur aktuellen Phase: Bewegung der Stielspitze laut Clipbahn (Bild davor → danach).</summary>
    internal Vector3? SchlagRichtung()
    {
        var c = CurClip; if (c?.Spitze == null || c.Spitze.Length < 3 || DebugPhase is not float ph) return null;
        int i = Math.Clamp((int)MathF.Round(ph * c.Dauer * c.Fps), 1, c.Spitze.Length - 2);
        var v = c.Spitze[i + 1] - c.Spitze[i - 1]; return v.LengthSquared() < 1e-8f ? null : v.Normalized();
    }

    internal float HandflaecheZurKamera(Camera3D cam)
    {
        if (_sk == null || _ik == null) return 0f;
        var h = _sk.GlobalTransform * _sk.GetBoneGlobalPose(_ik.R.Hand);
        var n = (h.Basis * new Vector3(-0.67735f, 0.50558f, 0.5344f)).Normalized();
        return n.Dot((cam.GlobalPosition - h.Origin).Normalized());
    }

    internal (int verdeckt, string text, Vector3? klinge) SichtWerte(Camera3D cam, float stielRadius = 0.017f)
    {
        var o = GripR.GlobalPosition; var y = GripR.GlobalBasis.Y.Normalized(); var c = cam.GlobalPosition;
        int verdeckt = 0; var sb = new System.Text.StringBuilder();
        // Stiel endlich: Ausdehnung des Modells längs der Stielachse (Ecken der Netz-Quader), sonst verdeckt das gedachte Stielende hinter der Hand
        float sMin = float.NegativeInfinity, sMax = float.PositiveInfinity;
        if (_model != null)
        {
            sMin = float.PositiveInfinity; sMax = float.NegativeInfinity;
            void Ecken(Node nd)
            {
                if (nd is MeshInstance3D mi) { var a = mi.GetAabb(); for (int k = 0; k < 8; k++) { float t = (mi.GlobalTransform * a.GetEndpoint(k) - o).Dot(y); sMin = MathF.Min(sMin, t); sMax = MathF.Max(sMax, t); } }
                foreach (var ch in nd.GetChildren()) Ecken(ch);
            }
            Ecken(_model);
            if (sMin > sMax) { sMin = float.NegativeInfinity; sMax = float.PositiveInfinity; }
        }
        foreach (var n in new[] { "index_02_r", "middle_02_r", "ring_02_r", "pinky_02_r" })
        {
            int b = _sk.FindBone(n); if (b < 0) continue;
            var p = _sk.GlobalTransform * _sk.GetBoneGlobalPose(b).Origin;
            // nächste Annäherung Sehstrahl c→p an die Stielachse o+y·s
            var d = (p - c).Normalized(); var w0 = c - o; float bb = d.Dot(y), dd = d.Dot(w0), ee = y.Dot(w0), den = 1f - bb * bb;
            if (den < 1e-5f) continue;
            float tRay = (bb * ee - dd) / den, sAx = (ee - bb * dd) / den;
            float abst = ((c + d * tRay) - (o + y * sAx)).Length();
            // Finger (Gelenkmitte, Fingerdicke ~8 mm) liegt hinter der Stieloberfläche und seine Mitte im Umriss des Stiels:
            // der Stiel verdeckt mehr als die Hälfte des Glieds (8.12.: enge Regie-Faust liegt seitlich am Stiel an, das zählt nicht)
            // ovaler Griff (Machete 24 × 34 mm): Halbmesser des Umrisses quer zum Sehstrahl aus den Griffmaßen im Markerraum
            if (Def.GriffQuer is Vector2 gq && abst > 1e-5f)
            {
                var u = ((c + d * tRay) - (o + y * sAx)) / abst; var bx = GripR.GlobalBasis.X.Normalized(); var bz = GripR.GlobalBasis.Z.Normalized();
                float ux = u.Dot(bx), uz = u.Dot(bz); stielRadius = MathF.Sqrt(gq.X * gq.X * ux * ux + gq.Y * gq.Y * uz * uz) / MathF.Max(1e-4f, MathF.Sqrt(ux * ux + uz * uz));
            }
            float stielVorn = abst < stielRadius ? tRay - MathF.Sqrt(stielRadius * stielRadius - abst * abst) : tRay;
            bool hinter = abst < stielRadius && (p - c).Length() - 0.008f > stielVorn && sAx > sMin - 0.004f && sAx < sMax + 0.004f;
            if (hinter) verdeckt++;
            sb.Append($"{n.Substring(0, n.IndexOf('_'))} {(hinter ? "VERDECKT" : "frei")} ({abst * 1000f:0} mm, {sAx * 1000f:0}); ");
        }
        var ka = _model != null ? FindNode(_model, "Klinge_A") : null; var kb = _model != null ? FindNode(_model, "Klinge_B") : null;
        Vector3? kl = null;
        if (ka != null && kb != null) { var m = (ka.GlobalPosition + kb.GlobalPosition) * 0.5f; var q = o + y * (m - o).Dot(y); kl = cam.GlobalBasis.Inverse() * (m - q).Normalized(); }
        sb.Append($"Stiel {sMin * 1000f:0}..{sMax * 1000f:0} mm; Handfläche→Kamera {HandflaecheZurKamera(cam):0.00}; Handgelenk {HandgelenkWinkel().gesamt:0.0}° (Beugung {HandgelenkWinkel().beuge:0.0}°, seitlich {HandgelenkWinkel().seit:0.0}°); ");
        return (verdeckt, sb.ToString(), kl);
    }

    private string _griffMitteId; private Vector3 _griffMitte;
    private static readonly bool GriffMitteAus = OS.GetEnvironment("LS_GRIFF_MITTE") == "0";
    /// <summary>Prüfhilfe LS_GRIFF_MITTE=auto: Kreisausgleich der Fingergelenke statt fester Mitte (zieht den Stiel in die Handfläche, Hautstege → nur zum Vergleich).</summary>
    private static readonly bool GriffMitteAuto = OS.GetEnvironment("LS_GRIFF_MITTE") == "auto";
    /// <summary>Griff-Mitte: Kreisausgleich der Fingergelenke (Zeige-, Mittel-, Ringfinger) in der Ebene senkrecht zum Stiel,
    /// im Raum des Handknochens. Liefert den Versatz Griffpunkt → Kreismitte (senkrecht zur Stielachse), höchstens 3 cm.</summary>
    internal float GriffMitteMm => _griffMitte.Length() * 1000f;
    private Vector3 GriffMitte(Transform3D gripInHand)
    {
        // Regie 8.12.: Stielmitte ohne Durchdringung von Handfläche und Fingern (Gittersuche in Blender, hand_r-Raum)
        if (Def.GriffMitte is Vector3 gm) return gm - gripInHand.Origin;
        if (!GriffMitteAuto) return Vector3.Zero;
        if (Def.Griff == null || Def.Griff.StartsWith("faust") || _sk == null || Def.Haende >= 2) return Vector3.Zero;   // Beidhänder: Regie-Clip rahmt den Griff selbst
        var hInv = _sk.GetBoneGlobalPose(_ik.R.Hand).AffineInverse();
        var y = gripInHand.Basis.Y.Normalized(); var o = gripInHand.Origin;
        var u = gripInHand.Basis.X.Normalized(); u = (u - y * u.Dot(y)).Normalized(); var v = y.Cross(u);
        // Kåsa-Kreisausgleich: x² + y² + D x + E y + F = 0
        double sxx = 0, sxy = 0, syy = 0, sx = 0, sy = 0, n = 0, sxz = 0, syz = 0, sz = 0;
        foreach (var f in new[] { "index", "middle", "ring" })
            for (int k = 1; k <= 3; k++)
            {
                int b = _sk.FindBone($"{f}_0{k}_r"); if (b < 0) continue;
                var p = hInv * _sk.GetBoneGlobalPose(b).Origin - o;
                double px = p.Dot(u), py = p.Dot(v), pz = px * px + py * py;
                sxx += px * px; sxy += px * py; syy += py * py; sx += px; sy += py; n++; sxz += px * pz; syz += py * pz; sz += pz;
            }
        if (n < 4) return Vector3.Zero;
        // Normalgleichungen [sxx sxy sx; sxy syy sy; sx sy n] [D E F] = -[sxz syz sz]
        var m = new double[3, 4] { { sxx, sxy, sx, -sxz }, { sxy, syy, sy, -syz }, { sx, sy, n, -sz } };
        for (int c = 0; c < 3; c++)
        {
            int piv = c; for (int r = c + 1; r < 3; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[piv, c])) piv = r;
            for (int k = 0; k < 4; k++) (m[c, k], m[piv, k]) = (m[piv, k], m[c, k]);
            if (Math.Abs(m[c, c]) < 1e-12) return Vector3.Zero;
            for (int r = 0; r < 3; r++) { if (r == c) continue; double fct = m[r, c] / m[c, c]; for (int k = c; k < 4; k++) m[r, k] -= fct * m[c, k]; }
        }
        double D = m[0, 3] / m[0, 0], E = m[1, 3] / m[1, 1];
        var off = u * (float)(-D / 2) + v * (float)(-E / 2);
        return off.Length() > 0.03f ? off.Normalized() * 0.03f : off;
    }

    /// <summary>Prüfhilfe LS_FINGER_CLIP=1: Finger wie vorher aus dem Schwungclip.</summary>
    /// <summary>Prüfhilfe LS_LAGE_DREH=grad: Ruhelage um die Stielachse drehen (Handrücken zur Kamera suchen).</summary>
    private static readonly float? LageDrehTest = float.TryParse(OS.GetEnvironment("LS_LAGE_DREH"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ldv) ? ldv : null;
    private static readonly bool RuheClipTest = OS.GetEnvironment("LS_RUHE_CLIP") == "1";
    private static readonly bool GriffDruck = OS.GetEnvironment("LS_GRIFF_DRUCK") == "1"; private string _griffDruckId;
    private static readonly bool FingerAusClip = OS.GetEnvironment("LS_FINGER_CLIP") == "1";
    private void HoldFingers(ArmRig.Side d)
    {
        if (Def.Griff == null || Def.Griff.StartsWith("faust") || !d.Poses.TryGetValue(Def.Griff, out var gp) || gp == null) return;
        for (int i = 0; i < gp.Bones.Length; i++) _sk.SetBonePoseRotation(gp.Bones[i], gp.Local[i]);
    }

    /// <summary>Griffrahmen der rechten Hand relativ zum Handknochen (Pose der Waffe, sonst Ruhelage).</summary>
    private Transform3D GripInHand(ArmRig.Side d = null)
    {
        d ??= _ik.R;
        d.Poses.TryGetValue(Def.Griff ?? "", out var gp);
        var gr = gp?.GripRest ?? d.GripRest; var palm = gp?.Palm ?? d.Palm;
        return d.GHand.AffineInverse() * new Transform3D(gr, palm);
    }

    /// <summary>Zeigefinger am Abzug: Waffe so weit (höchstens 3 cm) verschieben, dass der Abzug an der Zeigefingerkuppe liegt.</summary>
    private int _ti1 = -2, _ti2, _ti3;   // Zeigefingerknochen (einmal gesucht: FindBone mit Zeichenkette kostet pro Bild Zuweisungen)
    private Vector3 Pad(Transform3D g)
    {
        _sk.ForceUpdateAllBoneTransforms();
        var p2 = g * _sk.GetBoneGlobalPose(_ti2).Origin; var p3 = g * _sk.GetBoneGlobalPose(_ti3).Origin;
        return p3 + (p3 - p2).Normalized() * 0.012f;    // Fingerkuppe: Mitte des Endglieds (~2,4 cm)
    }
    private void AlignTrigger()
    {
        if (_ti1 == -2) { _ti1 = _sk.FindBone("index_01_r"); _ti2 = _sk.FindBone("index_02_r"); _ti3 = _sk.FindBone("index_03_r"); }
        int i1 = _ti1, i2 = _ti2, i3 = _ti3;
        if (i1 < 0 || i2 < 0 || i3 < 0) return;
        var g = _sk.GlobalTransform;
        // Zeigefinger aus dem Stielgriff lösen: Mittel- und Endglied halb gestreckt, Grundglied zielt auf den Abzug
        for (int k = 0; k < 2; k++) { int b = k == 0 ? i2 : i3; _sk.SetBonePoseRotation(b, _sk.GetBonePoseRotation(b).Normalized().Slerp(_sk.GetBoneRest(b).Basis.GetRotationQuaternion().Normalized(), TriggerStreck)); }
        for (int it = 0; it < 2; it++)
        {
            var pad = Pad(g);
            var root = g * _sk.GetBoneGlobalPose(i1).Origin;
            var parentG = g * _sk.GetBoneGlobalPose(_sk.GetBoneParent(i1));
            var from = (parentG.Basis.Inverse() * (pad - root)).Normalized(); var to = (parentG.Basis.Inverse() * (_trigger.GlobalPosition - root)).Normalized();
            if (from.AngleTo(to) < 0.01f) break;
            var q = new Quaternion(from.Cross(to).Normalized(), Math.Min(from.AngleTo(to), Mathf.DegToRad(35f)));
            _sk.SetBonePoseRotation(i1, (q * _sk.GetBonePoseRotation(i1)).Normalized());
        }
        var d = Pad(g) - _trigger.GlobalPosition;
        _weapon.GlobalPosition += d.LimitLength(0.03f);
        TriggerGap = (Pad(g) - _trigger.GlobalPosition).Length();
    }
    /// <summary>Wie weit Mittel- und Endglied des Zeigefingers zur Ruhelage gestreckt werden (0 = Stielgriff, 1 = gestreckt).</summary>
    public float TriggerStreck = 0.5f;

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
            if (_trigger != null && pass == 0) AlignTrigger();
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
        // Nachladen: Waffe steht wie gehalten (Durchgänge oben), dann greift die linke Hand das Magazin, ohne die Waffe mitzuziehen
        if (Def.HalteDatei == null && _reloadT >= 0f && _mag != null && _gripL != null && _reloadT / _reloadDur is > 0.12f and < 0.88f)
        {
            if (_reloadL.GetParent() == null) AddChild(_reloadL);
            ReloadMagazine(); l = _reloadL;
            _ik.ExtraTwistDeg = Def.DrehungL != 0 ? Def.DrehungL : -Def.Drehung;
            actualL = _ik.Solve(_ik.L, inv * l.GlobalTransform, curl, pose);
            WristL = _ik.LastWristDegClamped; WristLWunsch = _ik.LastWristDeg;
            _ik.ExtraTwistDeg = 0f;
        }
        GripErrL = _gripL != null && l != _reloadL ? ((_sk.GlobalTransform * actualL).Origin - _gripL.GlobalPosition).Length() : 0f;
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
