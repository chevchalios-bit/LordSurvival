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
        if (body != null && GetParent() is Node3D cam)
        {
            var yb = body.GlobalTransform.Basis.Orthonormalized();
            var fwd = new Vector3(-yb.Z.X, 0f, -yb.Z.Z);
            if (fwd.LengthSquared() > 1e-6f) GlobalTransform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-fwd.X, -fwd.Z)), cam.GlobalPosition);
        }
        var inv = _sk.GlobalTransform.AffineInverse();
        var aR = _ik.Solve(_ik.R, inv * GripFrame(gripR, true), Curl);
        _ik.Solve(_ik.L, inv * GripFrame(gripL, false), Curl);
        _sk.ForceUpdateAllBoneTransforms();
        var sh = _sk.GlobalTransform * _ik.R.GUp.Origin;
        Info = $"Schulter–Griff {sh.DistanceTo(gripR.GlobalPosition):0.00} m, Armlänge {(_ik.R.A + _ik.R.B) * _sk.GlobalTransform.Basis.Scale.X:0.00} m, Handgelenk {_ik.LastWristDeg:0}°";
        return ((_sk.GlobalTransform * aR).Origin - gripR.GlobalPosition).Length();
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
