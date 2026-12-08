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
    public static bool DebugOut;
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
        public Vector3 FHandle, FFing, FN;   // anatomischer Handrahmen in Ruhelage (wie tools/waffen/griffe.py)
        public readonly System.Collections.Generic.Dictionary<string, GripPose> Poses = new();
    }

    /// <summary>Aus einer Ego-Animation übernommene Griffpose, auf dieses Skelett umgerechnet.</summary>
    public sealed class GripPose
    {
        public int[] Bones = Array.Empty<int>();
        public Quaternion[] Local = Array.Empty<Quaternion>();
        public Basis GripRest;   // Griffrahmen der Hand (Stielachse aus den Fingerkrümmungen)
        public Vector3 Palm;     // Stielmitte in Ruhelage der Hand
    }

    private static System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, Vector3[][]>> _src;
    private static readonly string[] FingerNames = { "thumb", "index", "middle", "ring", "pinky" };

    /// <summary>Lädt res://data/griffe.json (Fingerrichtungen im Handrahmen, erzeugt mit tools/waffen/griffe.py).</summary>
    private static System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, Vector3[][]>> Sources()
    {
        if (_src != null) return _src;
        _src = new();
        using var f = FileAccess.Open("res://data/griffe.json", FileAccess.ModeFlags.Read);
        if (f == null) return _src;
        using var doc = System.Text.Json.JsonDocument.Parse(f.GetAsText());
        foreach (var pose in doc.RootElement.GetProperty("posen").EnumerateObject())
        {
            var sides = new System.Collections.Generic.Dictionary<string, Vector3[][]>();
            foreach (var side in pose.Value.EnumerateObject())
            {
                var fing = side.Value.GetProperty("finger");
                var arr = new Vector3[5][];
                for (int k = 0; k < 5; k++)
                {
                    arr[k] = new Vector3[3];
                    int j = 0;
                    foreach (var v in fing.GetProperty(FingerNames[k]).EnumerateArray())
                    {
                        var e = v.EnumerateArray().GetEnumerator();
                        e.MoveNext(); float a = e.Current.GetSingle(); e.MoveNext(); float b = e.Current.GetSingle(); e.MoveNext(); float c = e.Current.GetSingle();
                        arr[k][j++] = new Vector3(a, b, c);
                    }
                }
                sides[side.Name] = arr;
            }
            _src[pose.Name] = sides;
        }
        return _src;
    }

    public static bool HasPose(string name)
    {
        if (name == null) return false;
        if (Sources().ContainsKey(name)) return true;
        using var f = FileAccess.Open("res://data/griffe.json", FileAccess.ModeFlags.Read);
        if (f == null) return false;
        using var doc = System.Text.Json.JsonDocument.Parse(f.GetAsText());
        return doc.RootElement.TryGetProperty("clips", out var c) && c.TryGetProperty(name, out _);
    }

    /// <summary>Rechnet eine Quellpose auf das Skelett um: jedes Fingerglied wird per kürzestem Bogen
    /// auf die Quellrichtung im anatomischen Handrahmen gedreht (Hand in Ruhelage).</summary>
    private GripPose BuildPose(Side d, string s, Vector3[][] src)
    {
        var gp = new GripPose();
        var bones = new System.Collections.Generic.List<int>(); var local = new System.Collections.Generic.List<Quaternion>();
        var joints = new Vector3[5][];
        for (int k = 0; k < 5; k++)
        {
            int[] b = { Sk.FindBone($"{FingerNames[k]}_01_{s}"), Sk.FindBone($"{FingerNames[k]}_02_{s}"), Sk.FindBone($"{FingerNames[k]}_03_{s}") };
            if (b[0] < 0 || b[1] < 0 || b[2] < 0) continue;
            int parent = Sk.GetBoneParent(b[0]);
            var pPose = Sk.GetBoneGlobalRest(parent);
            var r = new Transform3D[3]; var jr = new Vector3[3];
            for (int j = 0; j < 3; j++) { r[j] = Sk.GetBoneGlobalRest(b[j]); jr[j] = r[j].Origin; }
            joints[k] = new Vector3[4];
            for (int j = 0; j < 3; j++)
            {
                var restLocal = Sk.GetBoneRest(b[j]);
                var g = pPose * restLocal;
                var segRest = j < 2 ? jr[j + 1] - jr[j] : jr[2] - jr[1];
                float len = j < 2 ? segRest.Length() : segRest.Length() * 0.85f;
                var vLocal = r[j].Basis.Inverse() * segRest.Normalized();
                var cur = (g.Basis * vLocal).Normalized();
                var tl = src[k][j];
                var D = (d.FHandle * tl.X + d.FFing * tl.Y + d.FN * tl.Z).Normalized();
                var q = Arc(cur, D);
                var gb = new Basis(q) * g.Basis;
                local.Add((pPose.Basis.Inverse() * gb).GetRotationQuaternion()); bones.Add(b[j]);
                joints[k][j] = g.Origin;
                pPose = new Transform3D(gb, g.Origin);
                if (j == 2) joints[k][3] = g.Origin + D * len;
            }
        }
        gp.Bones = bones.ToArray(); gp.Local = local.ToArray();
        FinishPose(d, s, gp, joints, true);
        return gp;
    }

    /// <summary>Stielachse und Stielmitte aus den Krümmungskreisen von Mittel- und kleinem Finger
    /// (Zeigefinger zählt nicht, er kann am Abzug liegen).</summary>
    private void FinishPose(Side d, string s, GripPose gp, Vector3[][] joints, bool withIndex = false)
    {
        Vector3? cI = withIndex && joints[1] != null ? Circum(joints[1][0], joints[1][1], joints[1][2]) : null;
        Vector3? cM = joints[2] != null ? Circum(joints[2][0], joints[2][1], joints[2][2]) : null;
        Vector3? cP = joints[4] != null ? Circum(joints[4][0], joints[4][1], joints[4][2]) : null;
        if (cM.HasValue && cP.HasValue)
        {
            var y = ((cI ?? cM.Value) - cP.Value).Normalized();
            if (y.Dot(d.FHandle) < 0) y = -y;
            var palmC = d.GHand.Origin + (Sk.GetBoneGlobalRest(Sk.FindBone("middle_01_" + s)).Origin - d.GHand.Origin) * 0.5f;
            var z = cM.Value - palmC; z = (z - y * z.Dot(y)).Normalized();
            gp.GripRest = new Basis(y.Cross(z), y, z).Orthonormalized();
            gp.Palm = cI.HasValue ? (cI.Value + cM.Value + cP.Value) / 3f : (cM.Value + cP.Value) * 0.5f + y * 0.006f;
        }
        else { gp.GripRest = d.GripRest; gp.Palm = d.Palm; }
    }

    /// <summary>Griffpose 1:1 aus einem Clip der Animations-Regie zur Zeit t. Die Fingerdrehungen werden relativ zur
    /// Hand und zur Ruhelage des Quellskeletts übernommen, damit abweichende Knochenachsen beim Export nichts verfälschen.</summary>
    public void AddClipPose(string name, Skeleton3D src, Animation anim, float t)
    {
        foreach (var (d, s) in new[] { (L, "l"), (R, "r") })
        {
            var gp = new GripPose();
            var bones = new System.Collections.Generic.List<int>(); var local = new System.Collections.Generic.List<Quaternion>();
            var joints = new Vector3[5][];
            bool any = false;
            int sh = src.FindBone("hand_" + s);
            if (sh < 0) continue;
            for (int k = 0; k < 5; k++)
            {
                joints[k] = new Vector3[4];
                Basis srcPosedParent = Basis.Identity, srcRestParent = Basis.Identity;   // relativ zur Quellhand
                Basis ourPosedParent = Basis.Identity;                                    // relativ zu unserer Hand
                Transform3D ourG = default; bool first = true;
                for (int j = 0; j < 3; j++)
                {
                    string bn = $"{FingerNames[k]}_0{j + 1}_{s}";
                    int bi = Sk.FindBone(bn), si = src.FindBone(bn);
                    if (bi < 0 || si < 0) { joints[k] = null; break; }
                    if (first)
                    {
                        // Elternkette zwischen Hand und Grundglied (z. B. Mittelhand) in Ruhe
                        var sp = src.GetBoneGlobalRest(src.GetBoneParent(si)); var sH = src.GetBoneGlobalRest(sh);
                        srcRestParent = srcPosedParent = (sH.Basis.Inverse() * sp.Basis).Orthonormalized();
                        var op = Sk.GetBoneGlobalRest(Sk.GetBoneParent(bi)); var oH = d.GHand;
                        ourPosedParent = (oH.Basis.Orthonormalized().Inverse() * op.Basis.Orthonormalized()).Orthonormalized();
                        ourG = Sk.GetBoneGlobalRest(Sk.GetBoneParent(bi));
                        first = false;
                    }
                    var sRestL = src.GetBoneRest(si).Basis.Orthonormalized();
                    var q = sRestL.GetRotationQuaternion();
                    int tr = FindTrack(anim, bn, Animation.TrackType.Rotation3D);
                    if (tr >= 0) { q = anim.RotationTrackInterpolate(tr, t); any = true; }
                    var srcRest = srcRestParent * sRestL;          // Quelle Ruhe relativ Hand
                    var srcPosed = srcPosedParent * new Basis(q);  // Quelle Pose relativ Hand
                    var ourRest = (d.GHand.Basis.Orthonormalized().Inverse() * Sk.GetBoneGlobalRest(bi).Basis.Orthonormalized());
                    var ourPosed = srcPosed * srcRest.Inverse() * ourRest;
                    var loc = (ourPosedParent.Inverse() * ourPosed).Orthonormalized().GetRotationQuaternion();
                    bones.Add(bi); local.Add(loc);
                    var restT = Sk.GetBoneRest(bi);
                    ourG = ourG * new Transform3D(new Basis(loc).Scaled(restT.Basis.Scale), restT.Origin);
                    joints[k][j] = ourG.Origin;
                    srcRestParent = srcRest; srcPosedParent = srcPosed; ourPosedParent = ourPosed;
                }
            }
            if (!any) continue;
            gp.Bones = bones.ToArray(); gp.Local = local.ToArray();
            FinishPose(d, s, gp, joints);
            d.Poses[name] = gp;
        }
    }

    /// <summary>Stielrahmen aus dem Clip-json übernehmen (relativ zum Handknochen: Stielmitte, Stielachse zur
    /// Zeigefingerseite, Normale von der Handfläche zum Stiel). Ersetzt die Schätzung aus den Fingerkrümmungen.</summary>
    public void SetGripFrame(string name, string side, Vector3 mitte, Vector3 achse, Vector3 normale)
    {
        var d = side == "l" ? L : R;
        if (!d.Poses.TryGetValue(name, out var gp)) return;
        var hb = d.GHand.Basis.Orthonormalized();
        var y = (hb * achse).Normalized(); var z = hb * normale; z = (z - y * z.Dot(y)).Normalized();
        gp.GripRest = new Basis(y.Cross(z), y, z).Orthonormalized();
        gp.Palm = d.GHand.Origin + hb * mitte;
    }

    private static int FindTrack(Animation a, string bone, Animation.TrackType type)
    {
        for (int i = 0; i < a.GetTrackCount(); i++)
            if (a.TrackGetType(i) == type && a.TrackGetPath(i).ToString().EndsWith(":" + bone)) return i;
        return -1;
    }

    private static Quaternion Arc(Vector3 a, Vector3 b)
    {
        var ax = a.Cross(b); float c = Math.Clamp(a.Dot(b), -1f, 1f);
        if (ax.LengthSquared() < 1e-10f) return Quaternion.Identity;
        return new Quaternion(ax.Normalized(), MathF.Acos(c));
    }

    /// <summary>Umkreismittelpunkt dreier Punkte (Krümmungsmitte einer Fingerkette).</summary>
    private static Vector3 Circum(Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a; var ac = c - a; var n = ab.Cross(ac);
        float den = 2f * n.LengthSquared();
        if (den < 1e-12f) return (a + b + c) / 3f;
        return a + (ac.LengthSquared() * n.Cross(ab) + ab.LengthSquared() * ac.Cross(n)) / den;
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
        d.FHandle = handle;
        d.FFing = (P("middle_01") - hand); d.FFing = (d.FFing - handle * d.FFing.Dot(handle)).Normalized();
        d.FN = d.FFing.Cross(handle).Normalized();
        foreach (var kv in Sources())
            if (kv.Value.TryGetValue(s, out var src)) d.Poses[kv.Key] = BuildPose(d, s, src);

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
    /// <summary>Größte Abwinkelung des Handgelenks (Beugen/Seitneigen) in Grad; Rest übernimmt die Waffe.</summary>
    public Basis LastHandB;
    public float FaustKruemmung = 1f;    // Anteil der Clip-Fingerkrümmung bei Fäusten
    public float PoleFollow = 0.85f;   // 0 = feste Ellenbogenrichtung, 1 = ganz nach Handlage
    public float WristLimitDeg = 25f;
    /// <summary>Größte Unterarmdrehung (Pronation/Supination) gegenüber der Ruhelage in Grad.</summary>
    public float TwistLimitDeg = 95f;
    /// <summary>Abwinkelung des Handgelenks der letzten Lösung in Grad (vor der Begrenzung).</summary>
    public float LastWristDeg, LastWristDegClamped;
    /// <summary>Zusätzliche Unterarmdrehung (Grad, positiv = Pronation) für die nächste Lösung, Hand dreht mit.</summary>
    public float ExtraTwistDeg;

    /// <summary>Legt eine Hand auf den Griff (Skelettraum) und gibt die tatsächlich erreichte Grifflage zurück.
    /// Unterarmdrehung wandert in den Unterarm, das Handgelenk biegt höchstens WristLimitDeg ab; den Rest muss
    /// die Waffe mitgehen (WeaponRig setzt sie auf die zurückgegebene Lage).</summary>
    public Transform3D Solve(Side d, Transform3D grip, float curl, string pose = null)
    {
        GripPose gp = null;
        if (pose != null) d.Poses.TryGetValue(pose, out gp);
        var gripRest = gp?.GripRest ?? d.GripRest; var palmPt = gp?.Palm ?? d.Palm;
        var m = grip.Basis.Orthonormalized() * gripRest.Inverse();
        var handB = m * d.GHand.Basis;
        var wrist = grip.Origin + m * (d.GHand.Origin - palmPt);

        var S = d.GUp.Origin;
        var toT = wrist - S; float dist = toT.Length();
        dist = Math.Clamp(dist, MathF.Abs(d.A - d.B) + 1e-3f, d.A + d.B - 1e-4f);
        var dir = toT.Normalized();
        float cosA = Math.Clamp((d.A * d.A + dist * dist - d.B * d.B) / (2 * d.A * dist), -1f, 1f);
        // Ellenbogen dorthin, wo der Unterarm zur gewünschten Handlage passt (Schwung dreht über den Arm, nicht übers Handgelenk)
        var fRest = (d.GHand.Basis.Orthonormalized().Inverse() * (d.GHand.Origin - d.GLow.Origin)).Normalized();
        var fDes = (handB.Orthonormalized() * fRest).Normalized();
        var eIdeal = (wrist - fDes * d.B - S).Normalized();
        var pDes = eIdeal - dir * eIdeal.Dot(dir);
        var pDef = d.PoleDir - dir * d.PoleDir.Dot(dir);
        var pole = pDes.LengthSquared() > 1e-4f && PoleFollow > 0f
            ? pDef.Normalized() * (1f - PoleFollow) + pDes.Normalized() * PoleFollow : pDef;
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

        // Handgelenk: Drehung um die Unterarmachse in den Unterarm, Abwinkelung begrenzen
        var rel0 = (d.GLow.Basis.Orthonormalized().Inverse() * d.GHand.Basis.Orthonormalized()).GetRotationQuaternion();
        var lowN = lowB.Orthonormalized();
        var relD = (lowN.Inverse() * handB.Orthonormalized()).GetRotationQuaternion();
        var delta = (relD * rel0.Inverse()).Normalized();
        var axis = (lowN.Inverse() * (W - E)).Normalized();
        var proj = axis * new Vector3(delta.X, delta.Y, delta.Z).Dot(axis);
        var twist = new Quaternion(proj.X, proj.Y, proj.Z, delta.W);
        twist = twist.LengthSquared() < 1e-10f ? Quaternion.Identity : twist.Normalized();
        float tAng = 2f * MathF.Acos(Math.Clamp(MathF.Abs(twist.W), 0f, 1f));
        float tMax = Mathf.DegToRad(TwistLimitDeg);
        var twistC = tAng > tMax ? Quaternion.Identity.Slerp(twist, tMax / tAng) : twist;
        var swing = (twistC.Inverse() * delta).Normalized();          // Rest relativ zum gedrehten Unterarm
        float sAng = 2f * MathF.Acos(Math.Clamp(MathF.Abs(swing.W), 0f, 1f));
        LastWristDeg = Mathf.RadToDeg(sAng);
        float lim = Mathf.DegToRad(WristLimitDeg);
        if (sAng > lim) swing = Quaternion.Identity.Slerp(swing, lim / sAng);
        LastWristDegClamped = Mathf.Min(LastWristDeg, WristLimitDeg);
        float ex = Mathf.DegToRad(ExtraTwistDeg);
        lowB = lowB * new Basis(twistC * new Quaternion(axis, ex));
        handB = (lowB.Orthonormalized() * new Basis(swing * rel0)).Scaled(d.GHand.Basis.Scale);

        LastHandB = handB.Orthonormalized();
        Sk.SetBonePoseRotation(d.Up, (d.GClav.Basis.Inverse() * upB).GetRotationQuaternion());
        Sk.SetBonePoseRotation(d.Low, (upB.Inverse() * lowB).GetRotationQuaternion());
        Sk.SetBonePoseRotation(d.Hand, (lowB.Inverse() * handB).GetRotationQuaternion());

        var m2 = handB.Orthonormalized() * d.GHand.Basis.Orthonormalized().Inverse();
        var actual = new Transform3D(m2 * gripRest, W + m2 * (palmPt - d.GHand.Origin));

        if (gp != null)
        {
            // Faust: Krümmung leicht zurücknehmen, sonst faltet die Haut der Spielerfigur in der Hohlhand ein (Splitter)
            float k = pose != null && pose.StartsWith("faust") ? FaustKruemmung : 1f;
            for (int i = 0; i < gp.Bones.Length; i++)
                Sk.SetBonePoseRotation(gp.Bones[i], k >= 1f ? gp.Local[i] : Sk.GetBoneRest(gp.Bones[i]).Basis.GetRotationQuaternion().Slerp(gp.Local[i], k));
            if (DebugOut)
            {
                var sb = new System.Text.StringBuilder($"GRIFFDBG wristErr {(Sk.GetBoneGlobalPose(d.Hand).Origin - wrist).Length():0.0000} dist {(wrist - S).Length():0.000} A+B {d.A + d.B:0.000} ");
                var gy = grip.Basis.Y.Normalized(); var gz = grip.Basis.Z.Normalized(); var gx = grip.Basis.X.Normalized();
                foreach (var b in gp.Bones)
                {
                    var p = Sk.GetBoneGlobalPose(b).Origin - grip.Origin;
                    sb.Append($"{Sk.GetBoneName(b)} x{p.Dot(gx):0.000} y{p.Dot(gy):0.000} z{p.Dot(gz):0.000} | ");
                }
                GD.Print(sb.ToString());
            }
            return actual;
        }
        float rad = Mathf.DegToRad(curl);
        for (int i = 0; i < d.Fingers.Length; i++)
            Sk.SetBonePoseRotation(d.Fingers[i], new Quaternion(d.FingerAxis[i], rad * d.FingerScale[i]) * d.FingerRest[i]);
        return actual;
    }
}
