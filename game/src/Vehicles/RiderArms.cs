using System;
using Godot;
using LordSurvival.Weapons;

namespace LordSurvival.Vehicles;

/// <summary>
/// Arme der Spielerfigur in der Ich-Sicht beim Fahren (Master v19 Kap. 11 „Sitzen, Steuerung, Kamera“): dieselben Ego-Arme wie zu Fuß
/// (WeaponRig.Ego7Scene: Haut, Ärmel, Finger), beide Fäuste aus dem ersten Bild des Schläger-Ruheclips (FP_Bat_Hold, beide Hände am Stiel),
/// per Zwei-Knochen-IK mit dem Faustrahmen (Waffe7R/Waffe7L: Ursprung Faustmitte, Y = Stiel zum Daumen) auf die Griffmarker gelegt.
/// Der Unterarm dreht bis ±80° mit (Pronation), die Faust rollt um den Griff zum geradesten Handgelenk.
/// Lord 15.12. 14:19 (PC-Bilder): die alten kantigen Arme schwebten über dem Griff → ersetzt.
/// Gezeichnet als normale Weltgeometrie mit der Spielkamera (nicht mit dem Waffen-Sichtfeld), damit die Hände wirklich am Griff liegen.
/// Kosten: 1 Skelett, je Bild 6 Knochen gesetzt, keine Belegung.
/// </summary>
public partial class RiderArms : Node3D
{
    private Node3D _arms;
    private Skeleton3D _sk;
    private sealed class Seite
    {
        public int Arm, Unter, Hand;
        public Transform3D O;               // Faustrahmen relativ zur Hand
        public float A, B;                  // Ober-/Unterarmlänge
        public Vector3 Pol;                 // Ellenbogenrichtung (Skelettraum, Ruhebild)
        public float Handgelenk;
        public float Roll, Schwenk, Pron;
        public bool Gedreht;
        public float Rest, D, Vor;
    }
    private Seite _l, _r;
    private Transform3D[] _ruhe = Array.Empty<Transform3D>(), _lok = Array.Empty<Transform3D>();
    private int[] _eltern = Array.Empty<int>();
    public bool Ready => _r != null;
    /// <summary>Prüfwerte der letzten Lösung (Fahrradprobe).</summary>
    public string Info => _r == null ? "" :
        $"Schulter–Griff {_infoAbst:0.00} m, Armlänge {_infoArm:0.00} m, Handgelenk re {_r.Handgelenk:0}° li {_l.Handgelenk:0}°, Faust li {_infoL * 100f:0.0} cm, Schulter zum Auge {GlobalTransform.Basis.Inverse() * (SchulterR - GlobalPosition)}, Griff zum Auge {GlobalTransform.Basis.Inverse() * (GriffR - GlobalPosition)}"
        + $" [re Roll {_r.Roll:0}{(_r.Gedreht ? " gedreht" : "")} Schwenk {_r.Schwenk:0} Pron {_r.Pron:0} | li Roll {_l.Roll:0}{(_l.Gedreht ? " gedreht" : "")} Schwenk {_l.Schwenk:0} Pron {_l.Pron:0} Schulter vor {_l.Vor * 100f:0} cm] Stiel vorher re {StielFehlerR:0}° li {StielFehlerL:0}°";
    private float _infoAbst, _infoArm, _infoL;
    /// <summary>Handgelenkwinkel der letzten Lösung (Grad, größerer der beiden Hände).</summary>
    public float LetztesHandgelenk;
    public float HandgelenkR => _r?.Handgelenk ?? 0f;
    public float HandgelenkL => _l?.Handgelenk ?? 0f;
    /// <summary>Restabstand der linken Faustmitte zum Griff (m) der letzten Lösung.</summary>
    public float LetzteFaustL;
    /// <summary>Drehung des Oberkörpers mit dem Lenker (rad, um die Hochachse), für den Fahrerkörper.</summary>
    public float Mitdrehung;
    /// <summary>Schultermitte im Raum der Arm-Wurzel (7DtD-Paket, gemessen: Schultern ±0,17 m, 0,174 m unter und 0,028 m vor der Wurzel).</summary>
    private static readonly Vector3 SchulterMitteLokal = new(0f, -0.1736f, -0.0276f);
    public Vector3 SchulterR, SchulterL, EllbogenR, EllbogenL, GriffR, GriffMitte;
    private Transform3D _korr = Transform3D.Identity;
    public const string Ruheclip = "FP_Bat_Hold";

    public override void _Ready()
    {
        var path = WeaponRig.Ego7Scene;
        if (!ResourceLoader.Exists(path)) { GD.PushWarning($"FAHRZEUG: Ego-Arme fehlen ({path})"); return; }
        _arms = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        AddChild(_arms);
        _sk = Find(_arms);
        if (_sk == null) return;
        foreach (var n in _arms.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D m) { m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; m.ExtraCullMargin = 2f; }
        // Ruhebild: erstes Bild des Schläger-Clips (beide Fäuste geschlossen), dann Animation aus
        if (FindAp(_arms) is AnimationPlayer ap && ap.HasAnimation(Ruheclip))
        {
            ap.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            ap.Play(Ruheclip); ap.Seek(0.0, true); ap.Advance(0.0);
            ap.Active = false;
        }
        int n0 = _sk.GetBoneCount();
        _ruhe = new Transform3D[n0]; _lok = new Transform3D[n0]; _eltern = new int[n0];
        for (int i = 0; i < n0; i++)
        {
            _eltern[i] = _sk.GetBoneParent(i);
            _lok[i] = new Transform3D(new Basis(_sk.GetBonePoseRotation(i)).Scaled(_sk.GetBonePoseScale(i)), _sk.GetBonePosePosition(i));
        }
        // Schultergelenke auf Körperbreite (±17 cm): das Ego-Paket hat schmale Sichtmodell-Schultern (±8 cm)
        Verbreitere("RightArm"); Verbreitere("LeftArm");
        Array.Copy(_lok, _ruhe, n0);
        _r = Baue("Right", "Waffe7R"); _l = Baue("Left", "Waffe7L");
        Aermel("Right"); Aermel("Left");
        if (_r == null || _l == null) { _r = _l = null; GD.PushWarning("FAHRZEUG: Ego-Arme ohne Faustrahmen"); }
    }

    /// <summary>T-Shirt-Ärmel über Schulter und Oberarm: die Sichtmodell-Arme enden offen am Oberarm, beim Blick nach unten
    /// sah man das offene Ende (PC-Bild 15.12.). Kapsel am Oberarmknochen, 24 cm lang, deckt das Ende ab.</summary>
    private void Aermel(string seite)
    {
        int arm = _sk.FindBone(seite + "Arm"), unter = _sk.FindBone(seite + "ForeArm");
        if (arm < 0 || unter < 0) return;
        float sk = (_arms.GlobalTransform.AffineInverse() * _sk.GlobalTransform).Basis.Scale.X;
        if (sk < 1e-4f) return;
        var ga = Global(arm);
        var d = ga.AffineInverse() * Global(unter).Origin;
        float len = d.Length(); if (len < 1e-5f) return;
        d /= len;
        var att = new BoneAttachment3D { BoneName = seite + "Arm", Name = "Aermel_" + seite };
        _sk.AddChild(att);
        float r = 0.066f / sk, h = 0.24f / sk;
        var mi = new MeshInstance3D
        {
            Mesh = new CapsuleMesh { Radius = r, Height = h, RadialSegments = 20, Rings = 6 },
            MaterialOverride = AermelStoff,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        // Kapsel-Y entlang des Oberarms, Mitte 7 cm hinter dem Schultergelenk Richtung Ellbogen (reicht 5 cm über die Schulter)
        var y = d; var x = MathF.Abs(y.Dot(Vector3.Up)) < 0.9f ? Vector3.Up.Cross(y).Normalized() : Vector3.Right.Cross(y).Normalized();
        mi.Transform = new Transform3D(new Basis(x, y, x.Cross(y)), y * (0.07f / sk));
        att.AddChild(mi);
        _aermel.Add(mi);
    }
    private readonly System.Collections.Generic.List<MeshInstance3D> _aermel = new();
    /// <summary>Mit Fahrerkörper (<see cref="RiderBody"/>) trägt dessen Oberarm samt T-Shirt-Ärmel; die Ersatz-Ärmel entfallen.</summary>
    public bool MitKoerper { set { foreach (var a in _aermel) a.Visible = !value; } }
    private static StandardMaterial3D _stoff;
    private static StandardMaterial3D AermelStoff => _stoff ??= new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.22f, 0.17f), Roughness = 0.95f };

    private const float Schulterbreite = 0.17f;
    private void Verbreitere(string knochen)
    {
        int b = _sk.FindBone(knochen);
        if (b < 0 || _eltern[b] < 0) return;
        float sk = (_arms.GlobalTransform.AffineInverse() * _sk.GlobalTransform).Basis.Scale.X;
        if (sk < 1e-4f) return;
        var g = Global(b).Origin;
        float dx = MathF.Sign(g.X) * MathF.Max(0f, Schulterbreite / sk - MathF.Abs(g.X));
        var pb = Global(_eltern[b]).Basis;
        _lok[b].Origin += pb.Inverse() * new Vector3(dx, 0f, 0f);
    }

    private Seite Baue(string s, string faust)
    {
        int arm = _sk.FindBone(s + "Arm"), unter = _sk.FindBone(s + "ForeArm"), hand = _sk.FindBone(s + "Hand");
        var f = FindNode(_arms, faust);
        if (arm < 0 || unter < 0 || hand < 0 || f == null) return null;
        // Faustrahmen im Skelettraum: Kette bis zum Knochenanhang, dann dessen Knochen im Ruhebild
        var lok = Transform3D.Identity; Node n = f; int knochen = -1;
        while (n != null && n != _sk)
        {
            if (n is BoneAttachment3D ba) { knochen = ba.BoneIdx >= 0 ? ba.BoneIdx : _sk.FindBone(ba.BoneName); break; }
            if (n is Node3D n3) lok = n3.Transform * lok;
            n = n.GetParent();
        }
        var faustG = (knochen >= 0 ? Global(knochen) : Transform3D.Identity) * lok;
        var gA = Global(arm).Origin; var gU = Global(unter).Origin; var gH = Global(hand);
        var achse = (gH.Origin - gA).Normalized();
        var pol = (gU - gA) - achse * (gU - gA).Dot(achse);
        return new Seite
        {
            Arm = arm, Unter = unter, Hand = hand, O = gH.AffineInverse() * faustG,
            A = gA.DistanceTo(gU), B = gU.DistanceTo(gH.Origin), Pol = pol.LengthSquared() > 1e-8f ? pol.Normalized() : Vector3.Down,
        };
    }

    private Transform3D Global(int i)
    {
        var t = _lok[i];
        for (int p = _eltern[i]; p >= 0; p = _eltern[p]) t = _lok[p] * t;
        return t;
    }

    private static Skeleton3D Find(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) if (Find(c) is Skeleton3D r) return r;
        return null;
    }
    private static AnimationPlayer FindAp(Node n)
    {
        if (n is AnimationPlayer a) return a;
        foreach (var c in n.GetChildren()) if (FindAp(c) is AnimationPlayer r) return r;
        return null;
    }
    private static Node3D FindNode(Node n, string name)
    {
        if (n.Name == name && n is Node3D d) return d;
        foreach (var c in n.GetChildren()) if (FindNode(c, name) is Node3D r) return r;
        return null;
    }

    /// <summary>Hände auf die Griffe legen (Weltlage der Marker). Gibt den Restabstand der rechten Faustmitte zum Griff zurück (Prüfwert).</summary>
    /// <summary>Schultermitte vom Fahrerkörper (Welt, gezeichnet): die Arme setzen dort an (Zweirad mit <see cref="RiderBody"/>).</summary>
    public Vector3? KoerperSchulter;
    /// <summary>Faustmitte in Weltkoordinaten, so wie sie gerade gezeichnet wird (Probe: Zittern/Abstand zum Griff).</summary>
    public Vector3 FaustWelt(bool rechts)
    {
        var s = rechts ? _r : _l;
        if (s == null || _sk == null) return Vector3.Zero;
        return _sk.GlobalTransform * (Global(s.Hand) * s.O).Origin;
    }
    public float Grip(Node3D gripL, Node3D gripR, Node3D body = null)
    {
        if (_r == null || gripL == null || gripR == null) return float.NaN;
        _korr = Transform3D.Identity;
        var vv = body as Vehicle;
        if (body != null && GetParent() is Node3D cam)
        {
            // Bild-Interpolation: Fahrzeuglage so, wie sie gezeichnet wird (sonst eilen die Hände bei Fahrt voraus)
            _korr = body.IsPhysicsInterpolatedAndEnabled() ? body.GetGlobalTransformInterpolated() * body.GlobalTransform.AffineInverse() : Transform3D.Identity;
            var yb = (_korr.Basis * body.GlobalTransform.Basis).Orthonormalized();
            var fwd = new Vector3(-yb.Z.X, 0f, -yb.Z.Z);
            // Oberkörper sitzt am Sitz und folgt dem Fahrzeug, nicht dem Blick (Kopf schaut frei); im Auto nickt/rollt er mit dem Aufbau
            var auge = cam.GlobalPosition;
            bool neigt = vv != null && !vv.Vierrad && vv.Def.Sattel != null;   // Zweirad mit Körper: Oberkörper neigt mit dem Modell (wie der Fahrerkörper)
            var mb = neigt ? vv.ModellBasisBild : yb;
            if (vv != null) auge = _korr * vv.SeatFoot + (vv.Vierrad || neigt ? mb.Y : Vector3.Up) * vv.Def.Auge + (fwd.LengthSquared() > 1e-6f ? fwd.Normalized() * vv.Def.AugeVor : Vector3.Zero);
            if (vv != null && (vv.Vierrad || neigt)) GlobalTransform = new Transform3D(mb, auge);
            else if (fwd.LengthSquared() > 1e-6f) GlobalTransform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-fwd.X, -fwd.Z)), auge);
        }
        // Schultern relativ zum Auge (Kameraraum des 7DtD-Pakets): Fahrzeugwert verschiebt die Wurzel
        _arms.Position = vv != null ? vv.Def.Oberkoerper : Vector3.Zero;
        // Lenker: Oberkörper dreht einen Teil des Einschlags mit (Schultern folgen den Griffen, wie beim echten Fahren im Stand)
        float mit = vv != null && !vv.HatLenkrad ? vv.Sim.Steer * SchulterMitLenker : 0f;
        _arms.Basis = new Basis(Vector3.Up, mit); Mitdrehung = mit;
        // Drehpunkt = Schultermitte (Wirbelsäule), damit Fahrerkörper und Arme gemeinsam drehen (Lord 17.12. Körper)
        if (mit != 0f) _arms.Position += SchulterMitteLokal - new Basis(Vector3.Up, mit) * SchulterMitteLokal;
        if (KoerperSchulter is Vector3 ks) _arms.Position = GlobalTransform.AffineInverse() * ks - _arms.Basis * SchulterMitteLokal;
        bool rad = vv != null && vv.HatLenkrad;
        float sinn = vv?.LenkradSinn ?? 1f;
        var inv = _sk.GlobalTransform.AffineInverse();
        Array.Copy(_ruhe, _lok, _lok.Length);
        var zr = inv * _korr * (rad ? RadFrame(gripR, true, sinn) : GripFrame(gripR, true));
        var zl = inv * _korr * (rad ? RadFrame(gripL, false, sinn) : GripFrame(gripL, false));
        bool fest = !rad && vv != null && vv.Def.Hand7R is Basis && Hand7An;
        if (fest)
        {
            zr = Hand7Ziel(_r, _korr.Basis * vv.Hand7Welt(Hand7W * vv.Def.Hand7R.Value * Hand7C), _korr * gripR.GlobalPosition, inv, _korr.Basis * GriffAchse(gripR), vv.Def.GriffAchsAnteil);
            zl = Hand7Ziel(_l, _korr.Basis * vv.Hand7Welt(Hand7W * vv.Def.Hand7L.Value * Hand7C), _korr * gripL.GlobalPosition, inv, _korr.Basis * GriffAchse(gripL), vv.Def.GriffAchsAnteil);
        }
        float eR = Loese(_r, zr, fest), eL = Loese(_l, zl, fest);
        for (int k = 0; k < 2; k++)
        {
            var s = k == 0 ? _r : _l;
            Setze(s.Arm); Setze(s.Unter); Setze(s.Hand);
        }
        LetztesHandgelenk = MathF.Max(_r.Handgelenk, _l.Handgelenk);
        var sh = _sk.GlobalTransform * Global(_r.Arm).Origin; SchulterR = sh; SchulterL = _sk.GlobalTransform * Global(_l.Arm).Origin; EllbogenR = _sk.GlobalTransform * Global(_r.Unter).Origin; EllbogenL = _sk.GlobalTransform * Global(_l.Unter).Origin;
        _infoAbst = sh.DistanceTo(_korr * gripR.GlobalPosition); GriffR = _korr * gripR.GlobalPosition; GriffMitte = (GriffR + _korr * gripL.GlobalPosition) * 0.5f; _infoArm = (_r.A + _r.B) * _sk.GlobalTransform.Basis.Scale.X; _infoL = eL; LetzteFaustL = eL;
        return eR;
    }

    private void Setze(int b)
    {
        var t = _lok[b];
        _sk.SetBonePosePosition(b, t.Origin);
        _sk.SetBonePoseRotation(b, t.Basis.Orthonormalized().GetRotationQuaternion());
    }

    private static readonly float[] RollWinkel = { 0f, -20f, 20f, -40f, 40f, -60f, 60f, -90f, 90f, 120f, -120f, 150f, -150f, 180f };
    private static readonly float[] Schwenk = { 0f, -20f, 20f, -40f, 40f, -60f, 60f };   // ±60°: rechte Fahrradhand Handgelenk 28° → 21° (Fahrerbild 17.12. 21:10)
    private static readonly float Pronation = float.TryParse(System.Environment.GetEnvironmentVariable("LS_PRON"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pr) ? pr : 130f;   // Ruhebild (Schläger-Haltung) ist rechts ~68° anders verdreht als links: rechte Hand brauchte am Fahrrad −122°, bei 85° blieb sie verdreht (Lord 17.12. 20:23 „Fahrrad falscher Handwinkel“)
    private const float Vorschub = 0.12f;

    /// <summary>Zwei-Knochen-IK im Skelettraum: Faustrahmen auf den Griff (ziel), Ellenbogen aus der Ebene des Ruhebilds bis ±40° geschwenkt,
    /// Unterarm dreht bis ±85° mit, Faust rollt um den Griff (Stiel in beide Richtungen erlaubt). Gewählt wird das geradeste Handgelenk
    /// (Abweichung vom Grundwinkel kostet wenig). Schulter darf bis 10 cm vorschieben, wenn der Arm sonst nicht reicht. Gibt den Restabstand der Faustmitte zurück.</summary>
    /// <summary>Lenker-Handhaltung aus 7 Days übernehmen (Lord 15.12. 19:15). Abschaltbar für Vergleiche (LS_HAND7=0).</summary>
    /// <summary>Umrechnung 7-Days-Handknochen → Ego-Handknochen: Weltdrehung W (Fahrzeugrahmen) und Knochenachsen C.</summary>
    public static Basis Hand7W = Basis.Identity, Hand7C = new(Vector3.Up, MathF.PI);   // gemessen per Fahrerbild-Suche 15.12.: Knochenachsen X,Z gegenläufig (alle 3 Fahrzeuge 7–21°)
    public static bool Hand7An = System.Environment.GetEnvironmentVariable("LS_HAND7") != "0";

    /// <summary>Faustrahmen-Ziel im Skelettraum aus fester Handknochen-Lage (Welt) so, dass die Faustmitte auf dem Griff liegt.</summary>
    /// <summary>Griffachse des Modells (Lenkerrohr am Marker, Welt). Die 7-Days-Handlage gehört zu dessen Lenker; unsere Lenker sind anders gebogen.</summary>
    public static Vector3 GriffAchse(Node3D g) => g.GlobalTransform.Basis.X.Normalized();
    /// <summary>Abweichung Faust-Stielachse ↔ Griffachse vor der Ausrichtung (Grad), für Probe/Fahrerbild.</summary>
    public static float StielFehlerR, StielFehlerL;
    /// <summary>Anteil der Ausrichtung auf die Griffachse (1 = ganz). Fahrerbild-Umgebung LS_HAND7ACHSE.</summary>
    public static float AchsAnteil = float.TryParse(System.Environment.GetEnvironmentVariable("LS_HAND7ACHSE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var aa) ? aa : 0.5f;   // halb: Faust liegt sichtbar auf dem Griff, Handgelenk bei Volleinschlag bleibt unter 65° (Fahrerbild 17.12.: ganz 66°, halb 63°)
    private static bool _rechts = true;
    /// <summary>Zusätzliche Drehung der Faust um den Griff (Grad), Fahrerbild LS_HAND7ROLL.</summary>
    public static float RollR = float.TryParse(System.Environment.GetEnvironmentVariable("LS_HAND7ROLL"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var hr) ? hr : 0f, RollL = RollR;

    private static Transform3D Hand7Ziel(Seite s, Basis handWelt, Vector3 griff, Transform3D inv, Vector3 achseWelt, float anteil = -1f)
    {
        var h = new Transform3D((inv.Basis * handWelt).Orthonormalized(), Vector3.Zero);
        var faust = h * s.O;
        // Lord 17.12. 20:00 „Hände noch nicht 100 % am Lenker“: Nahbild zeigte den Griff schräg durch die Faust (7-Days-Lage passt zu deren Lenker).
        // Kleinste Drehung, die die Stielachse der Faust (Y) auf die Griffachse unseres Modells legt; Richtung wie sie schon liegt.
        var a = (inv.Basis * achseWelt).Normalized();
        var fy = faust.Basis.Y.Normalized();
        if (fy.Dot(a) < 0f) a = -a;
        float fehler = Mathf.RadToDeg(MathF.Acos(Math.Clamp(fy.Dot(a), -1f, 1f)));
        if (_rechts) StielFehlerR = fehler; else StielFehlerL = fehler; _rechts = !_rechts;
        var ax = fy.Cross(a);
        if (ax.LengthSquared() > 1e-10f) { var q = new Basis(ax.Normalized(), (anteil >= 0f ? anteil : AchsAnteil) * MathF.Acos(Math.Clamp(fy.Dot(a), -1f, 1f))); h.Basis = (q * h.Basis).Orthonormalized(); faust = h * s.O; }
        float roll = _rechts ? RollR : RollL;   // _rechts ist schon umgeschaltet: false = gerade rechte Hand
        roll = _rechts ? RollL : RollR;
        if (roll != 0f) { var r = new Basis(a, Mathf.DegToRad(roll) * (_rechts ? -1f : 1f)); h.Basis = (r * h.Basis).Orthonormalized(); faust = h * s.O; }
        var g = inv * griff;
        h.Origin += g - faust.Origin;
        return h * s.O;
    }

    private float Loese(Seite s, Transform3D ziel, bool fest = false)
    {
        var gArm0 = Global(s.Arm); var gUnt0 = Global(s.Unter); var gHand0 = Global(s.Hand);
        var S0 = gArm0.Origin;
        float bestW = float.MaxValue; Transform3D bestH = default, bestU = default, bestO = default;
        var y = ziel.Basis.Y.Normalized();
        var ruheOber = (gUnt0.Origin - S0).Normalized();
        for (int k = 0; k < (fest ? 5 : RollWinkel.Length * 2); k++)   // fest (7-Days-Lage): Faust darf um den Griff bis ±40° rollen, Stiel liegt auf der Griffachse
        {
            float rw = RollWinkel[k % RollWinkel.Length]; bool flip = k >= RollWinkel.Length;
            var zb = flip ? new Basis(ziel.Basis.Z.Normalized(), MathF.PI) * ziel.Basis : ziel.Basis;
            var H = new Transform3D(new Basis(y, Mathf.DegToRad(rw)) * zb, ziel.Origin) * s.O.AffineInverse();   // gewünschte Handlage
            var P = H.Origin;
            var u = (P - S0).Normalized();
            float ueber = S0.DistanceTo(P) - (s.A + s.B - 2e-3f);
            var S = ueber > 0f ? S0 + u * MathF.Min(ueber, Vorschub) : S0;
            float rest = S.DistanceTo(P);
            float d = Math.Clamp(rest, MathF.Abs(s.A - s.B) + 1e-3f, s.A + s.B - 1e-3f);
            u = (P - S).Normalized();
            var pol0 = s.Pol - u * s.Pol.Dot(u); if (pol0.LengthSquared() < 1e-8f) pol0 = Vector3.Down; pol0 = pol0.Normalized();
            float cosA = Math.Clamp((s.A * s.A + d * d - s.B * s.B) / (2f * s.A * d), -1f, 1f);
            var W = S + u * d;
            var f = Vector3.Zero;
            foreach (var sw in Schwenk)
            {
                var pol = new Basis(u, Mathf.DegToRad(sw)) * pol0;
                var E = S + u * s.A * cosA + pol * s.A * MathF.Sqrt(1f - cosA * cosA);
                // Oberarm: kleinste Drehung von der Ruhe-Richtung auf die neue
                var gArm = new Transform3D(Dreh(ruheOber, (E - S).Normalized()) * gArm0.Basis, S);
                // Unterarm: Ruhelage relativ zum Oberarm, dann auf die Handrichtung drehen
                var gUnt = gArm * (gArm0.AffineInverse() * gUnt0); gUnt.Origin = E;
                var fDir0 = (gArm.Basis * (gArm0.Basis.Inverse() * (gHand0.Origin - gUnt0.Origin))).Normalized();
                f = (W - E).Normalized();
                gUnt.Basis = Dreh(fDir0, f) * gUnt.Basis;
                // neutrale Hand (Ruhe relativ zum Unterarm), Pronation um die Unterarmachse
                var N = (gUnt * (gUnt0.AffineInverse() * gHand0)).Basis;
                var q = (H.Basis.Orthonormalized() * N.Orthonormalized().Inverse()).GetRotationQuaternion();
                float tw = Mathf.Wrap(2f * MathF.Atan2(new Vector3(q.X, q.Y, q.Z).Dot(f), q.W), -MathF.PI, MathF.PI);
                float twc = Math.Clamp(tw, -Mathf.DegToRad(Pronation), Mathf.DegToRad(Pronation));
                var drehU = new Basis(f, twc);
                gUnt.Basis = drehU * gUnt.Basis; N = drehU * N;
                float w = Mathf.RadToDeg((H.Basis.Orthonormalized() * N.Orthonormalized().Inverse()).GetRotationQuaternion().GetAngle());
                float wert = w + MathF.Abs(rw) * 0.04f + MathF.Abs(sw) * 0.08f + (flip ? 10f : 0f) + MathF.Max(0f, rest - d) * 20000f;
                if (wert < bestW)
                {
                    bestW = wert; s.Handgelenk = w; s.Roll = rw; s.Gedreht = flip; s.Schwenk = sw; s.Pron = Mathf.RadToDeg(twc); s.Rest = rest; s.D = d; s.Vor = S.DistanceTo(S0);
                    bestH = new Transform3D(H.Basis, W); bestU = gUnt; bestO = gArm;
                }
            }
        }
        // lokale Lagen setzen (Eltern der Kette bleiben im Ruhebild)
        _lok[s.Arm] = Global(_eltern[s.Arm]).AffineInverse() * bestO;
        _lok[s.Unter] = Global(_eltern[s.Unter]).AffineInverse() * bestU;
        _lok[s.Hand] = Global(_eltern[s.Hand]).AffineInverse() * bestH;
        return (Global(s.Hand) * s.O).Origin.DistanceTo(ziel.Origin);
    }

    private static Basis Dreh(Vector3 von, Vector3 nach)
    {
        var ax = von.Cross(nach); float c = Math.Clamp(von.Dot(nach), -1f, 1f);
        if (ax.LengthSquared() < 1e-10f) return c > 0 ? Basis.Identity : new Basis(Math.Abs(von.X) < 0.9f ? Vector3.Right.Cross(von).Normalized() : Vector3.Up.Cross(von).Normalized(), MathF.PI);
        return new Basis(ax.Normalized(), MathF.Acos(c));
    }

    /// <summary>Nur Probe: Schulterlage statt VehicleDef.Oberkoerper.</summary>
    public static Vector3? HaltungTest;
    /// <summary>Anteil des Lenkeinschlags, um den die Schultern beim Lenker mitdrehen.</summary>
    public static float SchulterMitLenker = float.TryParse(System.Environment.GetEnvironmentVariable("LS_SCHULTER_MIT"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 0.6f;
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
