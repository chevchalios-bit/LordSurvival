using System;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>
/// Arme der Spielerfigur in der Ich-Sicht (Waffen-Plan W1): Zwei-Knochen-IK für Ober- und Unterarm,
/// die Hand wird mit ihrem Griffrahmen auf einen Griffmarker der Waffe gelegt, die Finger schließen sich um den Stiel.
/// Rechnet nur im Skelettraum mit den Ruhelagen (keine Animation nötig). Knochennamen nach UE4-Schema der Spielerfigur.
/// Griffmarker-Konvention: Y = Stielachse zur Zeigefingerseite, Z = Handflächennormale (Handfläche zum Stiel).
/// </summary>
public sealed class ArmRig
{
    public readonly Skeleton3D Sk;
    public readonly Side L, R;

    public sealed class Side
    {
        public int Clav, Up, Low, Hand;
        public Transform3D GClav, GUp, GLow, GHand;
        public Basis GripRest;          // Griffrahmen der Hand in Ruhelage (Skelettraum)
        public Vector3 Palm;            // Griffpunkt (Stielmitte) in Ruhelage
        public Vector3 Side0;           // Ebene von Ober- und Unterarm in Ruhelage
        public Vector3 PoleDir;         // Ellenbogen zeigt dorthin (Skelettraum)
        public int[] Fingers = Array.Empty<int>();
        public Quaternion[] FingerRest = Array.Empty<Quaternion>();
        public Vector3[] FingerAxis = Array.Empty<Vector3>();
        public float[] FingerScale = Array.Empty<float>();
        public float A, B;
    }

    public ArmRig(Skeleton3D sk)
    {
        Sk = sk;
        L = Build("l", 1f);
        R = Build("r", -1f);
    }

    private Side Build(string s, float outX)
    {
        var d = new Side
        {
            Clav = Sk.FindBone("clavicle_" + s), Up = Sk.FindBone("upperarm_" + s),
            Low = Sk.FindBone("lowerarm_" + s), Hand = Sk.FindBone("hand_" + s),
        };
        d.GClav = Sk.GetBoneGlobalRest(d.Clav); d.GUp = Sk.GetBoneGlobalRest(d.Up);
        d.GLow = Sk.GetBoneGlobalRest(d.Low); d.GHand = Sk.GetBoneGlobalRest(d.Hand);
        d.A = (d.GLow.Origin - d.GUp.Origin).Length(); d.B = (d.GHand.Origin - d.GLow.Origin).Length();
        d.Side0 = (d.GLow.Origin - d.GUp.Origin).Cross(d.GHand.Origin - d.GLow.Origin).Normalized();
        // Ellenbogen nach unten, etwas nach außen und hinten (Modell blickt nach +Z, links = +X)
        d.PoleDir = new Vector3(0.45f * outX, -1f, -0.35f).Normalized();

        Vector3 P(string b) => Sk.GetBoneGlobalRest(Sk.FindBone(b + "_" + s)).Origin;
        var hand = d.GHand.Origin;
        var handle = (P("index_01") - P("pinky_01")).Normalized();
        var fingerDir = (P("middle_01") - hand).Normalized();
        // Handfläche zeigt in der A-Haltung zur Körpermitte
        var palm = new Vector3(-outX, 0, 0);
        palm = (palm - handle * palm.Dot(handle)).Normalized();
        d.GripRest = new Basis(handle.Cross(palm), handle, palm).Orthonormalized();
        d.Palm = hand + (P("middle_01") - hand) * 0.75f + palm * 0.04f + fingerDir * 0.0f;

        // Finger: Beugung um die Stielachse, Richtung so, dass die Spitzen zur Handfläche gehen
        var names = new[] { "index", "middle", "ring", "pinky" };
        var list = new System.Collections.Generic.List<int>(); var axes = new System.Collections.Generic.List<Vector3>();
        var rest = new System.Collections.Generic.List<Quaternion>(); var scale = new System.Collections.Generic.List<float>();
        foreach (var n in names)
            for (int j = 1; j <= 3; j++)
            {
                int bi = Sk.FindBone($"{n}_0{j}_{s}"); if (bi < 0) continue;
                int pi = Sk.GetBoneParent(bi);
                var pg = Sk.GetBoneGlobalRest(pi).Basis.Orthonormalized();
                var jg = Sk.GetBoneGlobalRest(bi).Origin;
                int ci = j < 3 ? Sk.FindBone($"{n}_0{j + 1}_{s}") : -1;
                var tip = ci >= 0 ? Sk.GetBoneGlobalRest(ci).Origin : jg + fingerDir * 0.02f;
                var v = tip - jg;
                // eigene Beugeachse je Glied: senkrecht zu Gliedrichtung und Handflächennormale (kein seitliches Wegknicken)
                var flex = v.Cross(palm).Normalized();
                if (flex.Dot(handle) < 0) flex = -flex;
                float sign = (v.Rotated(flex, 0.3f) - v).Dot(palm) > 0 ? 1f : -1f;
                list.Add(bi); axes.Add((pg.Inverse() * flex * sign).Normalized());
                rest.Add(Sk.GetBoneRest(bi).Basis.GetRotationQuaternion()); scale.Add(j == 1 ? 1.1f : j == 2 ? 1.4f : 1.0f);
            }
        // Daumen: Grundglied so drehen, dass die Daumenspitze auf dem Mittelglied des gebeugten Zeigefingers liegt
        // (Griff um den Stiel bzw. Faust), die Endglieder beugen sich leicht in ihrer eigenen Ebene.
        const float nominal = 65f;
        {
            int t1 = Sk.FindBone($"thumb_01_{s}"), t3 = Sk.FindBone($"thumb_03_{s}"), t2 = Sk.FindBone($"thumb_02_{s}");
            int i1 = Sk.FindBone($"index_01_{s}"), i2 = Sk.FindBone($"index_02_{s}");
            if (t1 >= 0 && t3 >= 0 && i1 >= 0 && i2 >= 0 && list.Count > 0)
            {
                var pgT = Sk.GetBoneGlobalRest(Sk.GetBoneParent(t1)).Basis.Orthonormalized();
                var pgI = Sk.GetBoneGlobalRest(Sk.GetBoneParent(i1)).Basis.Orthonormalized();
                var j1 = Sk.GetBoneGlobalRest(i1).Origin; var j2 = Sk.GetBoneGlobalRest(i2).Origin;
                var axI = (pgI * axes[0]).Normalized();
                var i2Curled = j1 + (j2 - j1).Rotated(axI, Mathf.DegToRad(nominal) * scale[0]);
                var tb = Sk.GetBoneGlobalRest(t1).Origin;
                var tTip = Sk.GetBoneGlobalRest(t3).Origin; tTip += (tTip - Sk.GetBoneGlobalRest(t2).Origin) * 0.9f;
                var target = i2Curled - palm * 0.01f;
                var v0 = (tTip - tb).Normalized(); var v1 = (target - tb).Normalized();
                var ax = v0.Cross(v1); float ang = MathF.Asin(Math.Clamp(ax.Length(), 0f, 1f));
                if (v0.Dot(v1) < 0) ang = Mathf.Pi - ang;
                if (ax.LengthSquared() > 1e-8f)
                {
                    list.Add(t1); axes.Add((pgT.Inverse() * ax.Normalized()).Normalized());
                    rest.Add(Sk.GetBoneRest(t1).Basis.GetRotationQuaternion()); scale.Add(ang / Mathf.DegToRad(nominal));
                }
            }
        }
        for (int j = 2; j <= 3; j++)
        {
            int bi = Sk.FindBone($"thumb_0{j}_{s}"); if (bi < 0) continue;
            int pi = Sk.GetBoneParent(bi);
            var pg = Sk.GetBoneGlobalRest(pi).Basis.Orthonormalized();
            var jg = Sk.GetBoneGlobalRest(bi).Origin;
            int ci = j < 3 ? Sk.FindBone($"thumb_0{j + 1}_{s}") : -1;
            var tip = ci >= 0 ? Sk.GetBoneGlobalRest(ci).Origin : jg + (jg - Sk.GetBoneGlobalRest(pi).Origin);
            var v = tip - jg;
            var ax = v.Cross(palm).Normalized();
            float sign = (v.Rotated(ax, 0.3f) - v).Dot(palm) > 0 ? 1f : -1f;
            list.Add(bi); axes.Add((pg.Inverse() * ax * sign).Normalized());
            rest.Add(Sk.GetBoneRest(bi).Basis.GetRotationQuaternion()); scale.Add(0.35f);
        }
        d.Fingers = list.ToArray(); d.FingerAxis = axes.ToArray(); d.FingerRest = rest.ToArray(); d.FingerScale = scale.ToArray();
        return d;
    }

    /// <summary>Prüfausgabe: Lage der Fingerspitzen relativ zum Griffrahmen.</summary>
    public string Debug(Side d)
    {
        var sb = new System.Text.StringBuilder();
        var hand = Sk.GetBoneGlobalPose(d.Hand);
        var m = hand.Basis.Orthonormalized() * d.GHand.Basis.Orthonormalized().Inverse();
        var palmNow = m * d.GripRest.Z; var handleNow = m * d.GripRest.Y;
        var palmPt = hand.Origin + m * (d.Palm - d.GHand.Origin);
        for (int i = 0; i < d.Fingers.Length; i++)
        {
            var p = Sk.GetBoneGlobalPose(d.Fingers[i]).Origin - palmPt;
            sb.Append($"{Sk.GetBoneName(d.Fingers[i])}: palm {p.Dot(palmNow):0.000} handle {p.Dot(handleNow):0.000} | ");
        }
        return sb.ToString();
    }

    private static Basis Frame(Vector3 u, Vector3 s)
    {
        u = u.Normalized(); s = (s - u * s.Dot(u)).Normalized();
        return new Basis(u, s, u.Cross(s));
    }

    /// <summary>Legt eine Hand auf den Griff (Skelettraum). curl in Grad je Fingerglied.</summary>
    public void Solve(Side d, Transform3D grip, float curl)
    {
        var m = grip.Basis.Orthonormalized() * d.GripRest.Inverse();
        var handB = m * d.GHand.Basis;
        var wrist = grip.Origin + m * (d.GHand.Origin - d.Palm);

        var S = d.GUp.Origin;
        var toT = wrist - S; float dist = toT.Length();
        dist = Math.Clamp(dist, MathF.Abs(d.A - d.B) + 1e-3f, d.A + d.B - 1e-4f);
        var dir = toT.Normalized();
        float cosA = Math.Clamp((d.A * d.A + dist * dist - d.B * d.B) / (2 * d.A * dist), -1f, 1f);
        var pole = d.PoleDir - dir * d.PoleDir.Dot(dir);
        if (pole.LengthSquared() < 1e-6f) pole = Vector3.Down - dir * Vector3.Down.Dot(dir);
        pole = pole.Normalized();
        var E = S + dir * d.A * cosA + pole * d.A * MathF.Sqrt(1 - cosA * cosA);
        var W = S + dir * dist;

        var side1 = (E - S).Cross(W - E).Normalized();
        if (side1.Dot(d.Side0) < 0) side1 = -side1;
        var up0 = Frame(d.GLow.Origin - S, d.Side0);
        var up1 = Frame(E - S, side1);
        var upB = up1 * up0.Transposed() * d.GUp.Basis;
        var low0 = Frame(d.GHand.Origin - d.GLow.Origin, d.Side0);
        var low1 = Frame(W - E, side1);
        var lowB = low1 * low0.Transposed() * d.GLow.Basis;

        Sk.SetBonePoseRotation(d.Up, (d.GClav.Basis.Inverse() * upB).GetRotationQuaternion());
        Sk.SetBonePoseRotation(d.Low, (upB.Inverse() * lowB).GetRotationQuaternion());
        Sk.SetBonePoseRotation(d.Hand, (lowB.Inverse() * handB).GetRotationQuaternion());

        float rad = Mathf.DegToRad(curl);
        for (int i = 0; i < d.Fingers.Length; i++)
            Sk.SetBonePoseRotation(d.Fingers[i], new Quaternion(d.FingerAxis[i], rad * d.FingerScale[i]) * d.FingerRest[i]);
    }
}
