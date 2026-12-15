using System;
using Godot;
using LordSurvival.Weapons;

namespace LordSurvival.Vehicles;

/// <summary>
/// Arme der Spielerfigur in der Ich-Sicht beim Fahren (Master v19 Kap. 11 „Sitzen, Steuerung, Kamera“): dieselben Spielerarme wie
/// beim Waffenhalten (WeaponRig.ArmsScene), beide Hände per Zwei-Knochen-IK (<see cref="ArmRig"/>) auf den Griffmarkern Griff_L/Griff_R
/// des Lenkers. Die Griffe drehen mit der Lenkung, darum folgen die Hände jedem Lenkeinschlag.
/// Griffmarker-Konvention wie bei Waffen: Y = Stielachse zur Zeigefingerseite (zur Lenkermitte).
/// Kosten: 1 Skelett (~60 Knochen), nur sichtbar, solange gefahren wird.
/// </summary>
public partial class RiderArms : Node3D
{
    private Node3D _arms;
    private Skeleton3D _sk;
    private ArmRig _ik;
    /// <summary>Fingerkrümmung um den Lenkergriff (Grad je Glied).</summary>
    public float Curl = 68f;
    public bool Ready => _ik != null;
    /// <summary>Prüfwerte der letzten Lösung (Fahrradprobe).</summary>
    public string Info = "";
    /// <summary>Handgelenkwinkel der letzten Lösung (Grad, Prüfwert).</summary>
    public float LetztesHandgelenk;
    public Vector3 SchulterR;
    private Transform3D _korr = Transform3D.Identity;

    /// <summary>Oberkörper nach vorn geneigt: Schultern relativ zum Auge (m, Kamera-Raum).</summary>
    public static Vector3 Lean = new(0f, 0.06f, -0.16f);

    public override void _Ready()
    {
        var path = WeaponRig.ArmsScene;
        if (!ResourceLoader.Exists(path)) { GD.PushWarning($"FAHRZEUG: Arme fehlen ({path})"); return; }
        _arms = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        AddChild(_arms);
        // gleiche Lage wie WeaponRig: Modell blickt nach +Z, Augenpunkt auf der Kamera
        _arms.Basis = new Basis(Vector3.Up, Mathf.Pi);
        _arms.Position = new Vector3(0f, -1.66f, 0.10f) + Lean;
        _sk = Find(_arms);
        if (_sk != null) _ik = new ArmRig(_sk);
        foreach (var n in _arms.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D m) { m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; m.ExtraCullMargin = 2f; }
    }

    private static Skeleton3D Find(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) if (Find(c) is Skeleton3D r) return r;
        return null;
    }

    /// <summary>Hände auf die Griffe legen (Weltlage der Marker). Gibt den Restabstand der rechten Hand zurück (Prüfwert).</summary>
    public float Grip(Node3D gripL, Node3D gripR, Node3D body = null)
    {
        if (_ik == null || gripL == null || gripR == null) return float.NaN;
        // Oberkörper folgt dem Fahrzeug, nicht dem Blick: Kopf (Kamera) schaut frei umher, Schultern bleiben zum Lenker
        // (Probe 15.12.: mit Blick nach unten lagen die Hände sonst 20 cm neben den Griffen)
        _korr = Transform3D.Identity;
        if (body != null && GetParent() is Node3D cam)
        {
            // Bild-Interpolation (physics_interpolation): Fahrzeug und Kamera werden zwischen den Physiktakten gezeichnet,
            // darum alle Fahrzeuglagen auf die gezeichnete Lage umrechnen (sonst eilen die Hände bei Fahrt dem Lenkrad voraus)
            _korr = body.IsPhysicsInterpolatedAndEnabled() ? body.GetGlobalTransformInterpolated() * body.GlobalTransform.AffineInverse() : Transform3D.Identity;
            var yb = (_korr.Basis * body.GlobalTransform.Basis).Orthonormalized();
            var fwd = new Vector3(-yb.Z.X, 0f, -yb.Z.Z);
            // Vierrad: Oberkörper sitzt angeschnallt im Fahrzeug und nickt/rollt mit dem Aufbau (sonst wandert das Lenkrad bei Schräglage weg)
            // Lenker: Schultern drehen ein Stück mit dem Einschlag (wie ein echter Fahrer), sonst knickt das innere Handgelenk ab
            var vv = body as Vehicle;
            float mit = vv != null && !vv.HatLenkrad ? vv.Sim.Steer * SchulterMitLenker : 0f;
            // Schultern hängen am Sitz des Fahrzeugs, nicht an der (interpoliert nachlaufenden) Kamera: sonst rutschen die Hände bei Fahrt vom Griff
            var auge = cam.GlobalPosition;
            if (vv != null) auge = _korr * vv.SeatFoot + (vv.Vierrad ? yb.Y : Vector3.Up) * vv.Def.Auge;
            if (vv != null && vv.Vierrad) GlobalTransform = new Transform3D(yb * new Basis(Vector3.Up, mit), auge);
            else if (fwd.LengthSquared() > 1e-6f) GlobalTransform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-fwd.X, -fwd.Z) + mit), auge);
        }
        if (body is Vehicle veh) _arms.Position = new Vector3(0f, -1.66f, 0.10f) + (HaltungTest ?? veh.Def.Oberkoerper);
        var vr2 = body as Vehicle; bool rad = vr2 != null && vr2.HatLenkrad;
        var inv = _sk.GlobalTransform.AffineInverse();
        // Hand rollt um den Griff (Stielachse), bis das Handgelenk am geradesten ist – wie eine echte Hand beim Lenkeinschlag
        var aR = Rollen(_ik.R, inv * _korr * (rad ? RadFrame(gripR, true, vr2.LenkradSinn) : GripFrame(gripR, true)));
        float wR = _ik.LastWristDeg;
        Rollen(_ik.L, inv * _korr * (rad ? RadFrame(gripL, false, vr2.LenkradSinn) : GripFrame(gripL, false)));
        _sk.ForceUpdateAllBoneTransforms();
        var sh = _sk.GlobalTransform * _ik.R.GUp.Origin; SchulterR = sh;
        LetztesHandgelenk = MathF.Max(wR, _ik.LastWristDeg);
        Info = $"Schulter–Griff {sh.DistanceTo(_korr * gripR.GlobalPosition):0.00} m, Armlänge {(_ik.R.A + _ik.R.B) * _sk.GlobalTransform.Basis.Scale.X:0.00} m, Handgelenk re {wR:0}° li {_ik.LastWristDeg:0}°";
        return ((_sk.GlobalTransform * aR).Origin - _korr * gripR.GlobalPosition).Length();
    }

    private static readonly float[] RollWinkel = { 0f, -20f, 20f, -40f, 40f, -60f, 60f, -80f, 80f };

    /// <summary>Griff lösen mit dem kleinsten Handgelenkwinkel über einige Rollwinkel um die Stielachse (7 Zwei-Knochen-Lösungen, keine Belegung).</summary>
    private Transform3D Rollen(ArmRig.Side seite, Transform3D griff)
    {
        float best = float.MaxValue, bestA = 0f;
        var y = griff.Basis.Y.Normalized();
        foreach (var a in RollWinkel)
        {
            _ik.Solve(seite, new Transform3D(new Basis(y, Mathf.DegToRad(a)) * griff.Basis, griff.Origin), Curl);
            float w = _ik.LastWristDeg + MathF.Abs(a) * 0.1f;   // leichte Vorliebe für die Grundhaltung
            if (w < best) { best = w; bestA = a; }
        }
        return _ik.Solve(seite, new Transform3D(new Basis(y, Mathf.DegToRad(bestA)) * griff.Basis, griff.Origin), Curl);
    }

    /// <summary>Nur Probe: Schulterlage statt VehicleDef.Oberkoerper.</summary>
    public static Vector3? HaltungTest;
    /// <summary>Anteil des Lenkeinschlags, um den die Schultern beim Lenker mitdrehen.</summary>
    public static float SchulterMitLenker = 0f;   // gemessen 15.12.: Mitdrehen verschlechtert das innere Handgelenk, darum aus
    /// <summary>Handflächenrichtung am Lenkrad als Gewichte (Lenksäule, nach außen, Kranz-Tangente). Gemessen 15.12. aus 7 Varianten × 15 Haltungen: nur Säulenrichtung gibt 0,0 cm bei Handgelenk ≤ 20°.</summary>
    public static Vector3 RadGewicht = new(1f, 0f, 0f);

    /// <summary>Lenkradgriff (Marker Kind des drehenden Lenkrads, lokale Y = Lenksäule zum Fahrer, X = Speiche zur 3-Uhr-Seite):
    /// Hand umschließt den Kranz, Zeigefingerseite entlang der Kranz-Tangente nach oben (Daumen auf dem Kranz),
    /// Handfläche zum Kranz. Dreht das Rad, dreht der Rahmen mit (Hände folgen dem Kranz).</summary>
    public static Transform3D RadFrame(Node3D g, bool right, float sinn)
    {
        var b = g.GlobalTransform.Basis.Orthonormalized();
        var aussen = right ? b.X : -b.X;                  // von der Lenkradmitte zur Hand
        var t = b.Y.Cross(aussen).Normalized() * sinn;    // Kranz-Tangente, in Ruhelage nach oben (Daumen auf dem Kranz)
        var y = t;
        var z = b.Y * RadGewicht.X + aussen * RadGewicht.Y + b.Z * RadGewicht.Z;
        z = (z - y * z.Dot(y)).Normalized();
        return new Transform3D(new Basis(y.Cross(z), y, z), g.GlobalPosition);
    }

    /// <summary>Griffrahmen aus dem Marker: Stielachse = Lenkerachse zur Mitte, Handfläche liegt oben-hinten auf dem Griff.</summary>
    public static Transform3D GripFrame(Node3D g, bool right)
    {
        var b = g.GlobalTransform.Basis.Orthonormalized();
        var y = right ? -b.X : b.X;                       // zur Lenkermitte = Zeigefingerseite
        // Handflächenrahmen: aus vier Varianten gemessen (Fahrradprobe 15.12.): nur diese erreicht den Griff (0,0 cm, Handgelenk 2°)
        var z = (b.Y * -0.55f + b.Z * 0.85f).Normalized();
        z = (z - y * z.Dot(y)).Normalized();
        return new Transform3D(new Basis(y.Cross(z), y, z), g.GlobalPosition);
    }
}
