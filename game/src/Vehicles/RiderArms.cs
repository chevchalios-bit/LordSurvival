using System;
using Godot;
using LordSurvival.Weapons;

namespace LordSurvival.Vehicles;

/// <summary>
/// Arme der Spielerfigur in der Ich-Sicht beim Fahren (Master v19 Kap. 11 „Sitzen, Steuerung, Kamera“): dieselben Spielerarme wie
/// beim Waffenhalten (WeaponRig.ArmsScene), beide Hände per Zwei-Knochen-IK (<see cref="ArmRig"/>) auf den Griffmarkern Griff_L/Griff_R
/// des Lenkers. Die Griffe drehen mit der Lenkung, darum folgen die Hände jedem Lenkeinschlag.
/// Griffmarker-Konvention wie bei Waffen: Y = Stielachse zur Zeigefingerseite (zur Lenkermitte), Z = von der Handfläche zum Griff.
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

    public override void _Ready()
    {
        var path = WeaponRig.ArmsScene;
        if (!ResourceLoader.Exists(path)) { GD.PushWarning($"FAHRZEUG: Arme fehlen ({path})"); return; }
        _arms = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        AddChild(_arms);
        // gleiche Lage wie WeaponRig: Modell blickt nach +Z, Augenpunkt auf der Kamera
        _arms.Basis = new Basis(Vector3.Up, Mathf.Pi);
        _arms.Position = new Vector3(0f, -1.66f, 0.10f);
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
    public float Grip(Node3D gripL, Node3D gripR)
    {
        if (_ik == null || gripL == null || gripR == null) return float.NaN;
        var inv = _sk.GlobalTransform.AffineInverse();
        var aR = _ik.Solve(_ik.R, inv * GripFrame(gripR, true), Curl);
        _ik.Solve(_ik.L, inv * GripFrame(gripL, false), Curl);
        _sk.ForceUpdateAllBoneTransforms();
        return ((_sk.GlobalTransform * aR).Origin - gripR.GlobalPosition).Length();
    }

    /// <summary>Griffrahmen aus dem Marker: Stielachse = Lenkerachse zur Mitte, Handfläche liegt oben-hinten auf dem Griff.</summary>
    public static Transform3D GripFrame(Node3D g, bool right)
    {
        var b = g.GlobalTransform.Basis.Orthonormalized();
        var y = right ? -b.X : b.X;                       // zur Lenkermitte = Zeigefingerseite
        var z = (b.Y * -0.55f + b.Z * -0.85f).Normalized(); // von der Handfläche (oben/hinten) zum Griff (unten/vorn)
        z = (z - y * z.Dot(y)).Normalized();
        return new Transform3D(new Basis(y.Cross(z), y, z), g.GlobalPosition);
    }
}
