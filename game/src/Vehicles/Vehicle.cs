using System;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Vehicles;

/// <summary>
/// Fahrbares Fahrzeug in der Welt (Master v19 Kap. 11 „Fahrrad … mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand,
/// Stauraum, Markern und Besitz“, 11a Fahrwerte, 11h Klassen). Ein CharacterBody3D mit Quader-Kollision fährt über Gelände und Blöcke,
/// das Fahrmodell <see cref="TwoWheelSim"/> rechnet Tempo, Lenkung und Neigung. Das Modell bewegt seine Teile über feste Knotennamen,
/// damit jedes Zweirad (Fahrrad, später Motorrad) mit demselben Code fährt:
/// Vorderrad, Hinterrad (drehen um lokales X), Lenkung (dreht um lokales Y = Lenkachse, trägt Vorderrad und Griffe),
/// Kurbel (um X) mit Pedal_L/Pedal_R (bleiben waagerecht), Staender (klappt beim Fahren hoch), Griff_L/Griff_R (Handmarker).
/// Kosten: 1 Körper, 1 Quader, 7 Knoten-Transformationen je Physiktakt, keine Zuteilung im Takt.
/// </summary>
public partial class Vehicle : CharacterBody3D
{
    public VehicleDef Def { get; private set; }
    public TwoWheelSim Sim { get; private set; }
    /// <summary>Zustand (Haltbarkeit) wie im Vorbild: Stöße und Stürze nutzen ab, bei 0 fährt es nicht mehr.</summary>
    public float Zustand;
    /// <summary>Eingebaute Pflichtteile (11i); fehlt eins, fährt das Fahrzeug nicht.</summary>
    public readonly System.Collections.Generic.HashSet<string> Teile = new();
    public Player Rider { get; private set; }
    /// <summary>Bewegungsgeräusch für Zombies (Radius in m).</summary>
    public float NoiseRadius => Rider == null || MathF.Abs(Sim.Speed) < 0.5f ? 0f : Sim.Sprinting ? Def.LaermSprint : Def.Laerm;
    public bool Sprinting => Rider != null && Sim.Sprinting;
    public bool Fahrbereit => Zustand > 0f && FehlendeTeile() == null;
    public Action<string> Message;
    /// <summary>Dynamischer Schmutz (Lord 15.12.): 0 sauber … 1 voll verschmiert; baut sich beim Fahren auf weichem Boden auf, Regen wäscht ab.
    /// Wird später als Maske im Fahrzeug-Shader gezeigt (gleicher Wetterwert wie die Nässe der Endgrafik, TA-Abstimmung offen).</summary>
    public float Schmutz, Naesse;
    /// <summary>Weichheit des Untergrunds am Punkt (0 Asphalt/Beton … 1 Erde/Schlamm), von Main gesetzt; null = 0,5.</summary>
    public Func<Vector3, float> Untergrund;
    /// <summary>Regenstärke 0–1, von Main gesetzt.</summary>
    public Func<float> Regen;
    /// <summary>Bodennässe 0–1 (Welt, von Main gesetzt); ohne = Nässe des Fahrzeugs.</summary>
    public Func<float> BodenNass;
    /// <summary>Für Tests ohne Tastatur: ersetzt die Eingabe des Fahrers.</summary>
    public Func<DriveInput> InputOverride;
    /// <summary>Eingabe des letzten Takts (nach Benzin-/Zustandsprüfung), für Klang und Anzeigen.</summary>
    public DriveInput LastInput { get; private set; }
    /// <summary>Klangknoten (Sound-Designer 15.12.): Motor, Reifen, Kette, Freilauf, Bremse.</summary>
    public Audio.VehicleAudio Klang { get; private set; }
    /// <summary>Benzin im Tank (Liter, nur Fahrzeuge mit Treibstoff). Ohne Benzin kein Antrieb, nur Rollen und Schieben.</summary>
    public float Benzin;
    public bool Motor => Def.Treibstoff;
    /// <summary>Angebrachter Tank-Aufkleber (Gegenstands-Id) oder null (Lord 15.12.).</summary>
    public string Aufkleber { get; private set; }
    // je Def und Aufkleber ein geteiltes Material (nicht je Fahrzeug kopieren)
    private static readonly System.Collections.Generic.Dictionary<(Material, string), Material> _aufkleberMat = new();

    private Node3D _model, _lean, _wheelF, _wheelR, _steer, _crank, _pedL, _pedR, _stand;
    private Transform3D _wheelF0, _wheelR0, _steer0, _crank0, _pedL0, _pedR0, _stand0;
    public Node3D GripL { get; private set; }
    public Node3D GripR { get; private set; }
    /// <summary>Auto: Hände am Lenkradkranz (Griffmarker als Kinder eines Hilfsknotens, der bis Def.HandMitdrehen mit dem Rad dreht).</summary>
    public bool HatLenkrad { get; private set; }
    /// <summary>Vorzeichen, mit dem Lenksäule × Speiche in Ruhelage nach oben zeigt (Daumen auf dem Kranz).</summary>
    public float LenkradSinn { get; private set; } = 1f;
    private Node3D _handDreh;
    private Transform3D _handDreh0;

    private void LenkradHaende(Node3D lr)
    {
        HatLenkrad = true;
        _handDreh = new Node3D { Name = "LenkradHaende" };
        lr.GetParent().AddChild(_handDreh);
        _handDreh.Transform = _handDreh0 = lr.Transform;
        foreach (var g in new[] { GripL, GripR }) { var t = g.Transform; lr.RemoveChild(g); _handDreh.AddChild(g); g.Transform = t; }
        // Hände am Kranz höher setzen (Lord 17.12. 21:14: Finger ragten in die Speichen/Mittelteil): Griffpunkte um die Lenksäule drehen
        float hw = Def.LenkradHandHoeher + (float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_RADHOCH"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rh) ? rh : 0f);
        if (hw != 0f) foreach (var g in new[] { GripL, GripR })
        {
            var r = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(g == GripR ? hw : -hw)), Vector3.Zero);
            g.Transform = r * g.Transform;
        }
        var b = GripR.Transform.Basis.Orthonormalized();   // Lenkrad-Raum = Fahrzeugraum gedreht
        var obenLokal = (_handDreh0.Basis.Inverse() * Vector3.Up);
        LenkradSinn = b.Y.Cross(b.X).Dot(obenLokal) >= 0f ? 1f : -1f;
    }

    /// <summary>Hände drehen mit dem Lenkrad bis Def.HandMitdrehen, darüber gleitet der Kranz durch die Hände.</summary>
    private void LenkradHaendeSync(float radWinkel)
    {
        if (_handDreh == null) return;
        float max = Mathf.DegToRad(Def.HandMitdrehen);
        _handDreh.Transform = _handDreh0 * new Transform3D(new Basis(Vector3.Up, Math.Clamp(radWinkel, -max, max)), Vector3.Zero);
    }
    private float _pitch, _standT = 1f, _air, _bump;
    /// <summary>Zweirad: Geländehöhe unter beiden Rädern (Strahl je Rad, ohne Speicherbelegung). Das Modell wird so geneigt und gesenkt,
    /// dass beide Räder aufliegen (Lord 17.12. „steckt in der Erde“ / am Hang schwebte ein Rad).</summary>
    private RayCast3D _bodenF, _bodenR;
    private float _hoehe;
    /// <summary>Senkung des Modells gegenüber dem Körperursprung (m, ≤ 0), damit beide Räder am Hang aufliegen.</summary>
    public float ModellSenkung => _hoehe;
    /// <summary>Knoten, der Neigung/Nicken des Modells trägt (Fahrerkörper hängt hier, Master v19 Kap. 11).</summary>
    public Node3D ModellWurzel => _lean;
    /// <summary>Gezeichnete Lage des Modells (mit Schräglage und Nicken): Hochachse für Auge und Fahrer-Arme auf Zweirädern.</summary>
    public Basis ModellBasisBild => (BildKorrektur.Basis * _lean.GlobalTransform.Basis).Orthonormalized();
    public Node3D PedalL => _pedL;
    /// <summary>Gezeichnete (bildinterpolierte) Lage relativ zur Physiklage: Welt-Physik → Welt-Bild.</summary>
    public Transform3D BildKorrektur => IsPhysicsInterpolatedAndEnabled() ? GetGlobalTransformInterpolated() * GlobalTransform.AffineInverse() : Transform3D.Identity;
    /// <summary>Griffmitte in der gezeichneten Lage.</summary>
    public Vector3 GriffMitteBild => GripL != null && GripR != null ? BildKorrektur * ((GripL.GlobalPosition + GripR.GlobalPosition) * 0.5f) : GlobalPosition;
    /// <summary>Fußziele des Fahrers in Weltkoordinaten: Fußgelenk und Fußballen je Seite. Pedal: Ballen auf dem Pedal, Gelenk 10 cm darüber
    /// und 5 cm dahinter, 6 cm nach außen (Werte aus 7 Days vehicles.xml IKFootL/RPosition, ROT nur Zahlen). Raste: Ballen auf der Raste.</summary>
    public void FussZiele(out Vector3 fussL, out Vector3 fussR, out Vector3 ballL, out Vector3 ballR)
    {
        var b = _lean.GlobalTransform.Basis.Orthonormalized();
        Vector3 x = b.X, y = b.Y, z = b.Z;
        Vector3 pl, pr;
        if (Def.PedalL is Vector3 ql && Def.PedalR is Vector3 qr) { pl = _lean.GlobalTransform * ql; pr = _lean.GlobalTransform * qr; }
        else if (Def.Rast is Vector3 r) { pl = _lean.GlobalTransform * new Vector3(-r.X, r.Y, r.Z); pr = _lean.GlobalTransform * r; }
        else if (_pedL != null && _pedR != null) { pl = _pedL.GlobalPosition - x * 0.06f; pr = _pedR.GlobalPosition + x * 0.06f; }
        else { pl = _lean.GlobalTransform * new Vector3(-0.15f, 0.3f, 0.1f); pr = _lean.GlobalTransform * new Vector3(0.15f, 0.3f, 0.1f); }
        // Raste: Stiefelsohle unter dem Ballen ist dicker als am Pedal gemessen (Fahrerbild: Raste stach bei 2 cm durch die Sohle)
        float sohle = Def.Rast != null || Def.PedalL != null ? SohleRaste : SohlePedal;
        ballL = pl + y * sohle; ballR = pr + y * sohle;
        fussL = pl + y * (sohle + 0.08f) + z * 0.08f; fussR = pr + y * (sohle + 0.08f) + z * 0.08f;
    }
    public Node3D PedalR => _pedR;
    /// <summary>Ballenknochen über der Rastenoberkante (Sohle + Profil), Fahrerbild-Umgebung LS_FB_SOHLE.</summary>
    /// <summary>Ballenknochen über der Pedalmitte (halbe Pedaldicke + Sohle; 7-Days-Wert 2 cm ließ das Pedal durch den Schuh stechen).</summary>
    public static float SohlePedal = float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_SOHLEP"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sp) ? sp : 0.04f;
    public static float SohleRaste = float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_SOHLE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var so) ? so : 0.05f;
    private float _parkLean;

    public const string Meta = "fahrzeug";
    /// <summary>Neigung beim Abstellen auf dem Seitenständer (Ständer links, wie üblich).</summary>
    public const float StandLeanDeg = -7f;

    public static Vehicle Create(VehicleDef def, Vector3 pos, float yaw)
    {
        var v = new Vehicle();
        v.Init(def);
        v.Position = pos;
        v.Sim.Yaw = yaw;
        v.Rotation = new Vector3(0, yaw, 0);
        return v;
    }

    public void Init(VehicleDef def)
    {
        Def = def;
        Sim = new TwoWheelSim(def);
        Zustand = def.Haltbarkeit;
        Benzin = def.Treibstoff ? def.TankLiter * 0.5f : 0f;
        foreach (var t in def.Pflichtteile) Teile.Add(t);
    }

    public string FehlendeTeile()
    {
        foreach (var t in Def.Pflichtteile) if (!Teile.Contains(t)) return t;
        return null;
    }

    public override void _Ready()
    {
        if (Def == null) Init(VehicleDef.Fahrrad);
        SetMeta(Meta, true);
        CollisionLayer = 1; CollisionMask = 1;
        FloorMaxAngle = Mathf.DegToRad(42f);
        FloorSnapLength = 0.45f;
        FloorStopOnSlope = true;
        SafeMargin = 0.02f;
        // Kollision nach Form (Lord-Regel): schmaler Quader um Rahmen und Räder, Unterkante über dem Boden (Stufen bis ~0,3 m)
        float len = Def.Radstand + Def.Radradius * 2f;
        if (Def.Raeder == 2)
        {
            AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Def.BoxBreite, Def.BoxHoehe, len - 0.06f) }, Position = new Vector3(0, 0.30f + Def.BoxHoehe * 0.5f, 0) });
            // Radaufstand (Lord 17.12. „Fahrrad steckt in der Erde“): ohne sie lag der Quader-Boden (0,30 m) auf dem Gelände und die Räder
            // 13–29 cm darin. Je Rad ein Trennstrahl von der Nabe bis zum Aufstandspunkt hält das Fahrzeug auf den Rädern; Stufen bleiben fahrbar.
            float half = Def.Radstand * 0.5f;
            foreach (float z in new[] { -half, half })
                AddChild(new CollisionShape3D { Shape = new SeparationRayShape3D { Length = Def.Radradius + 0.02f, SlideOnSlope = true }, Position = new Vector3(0, Def.Radradius + 0.02f, z), RotationDegrees = new Vector3(90f, 0, 0) });   // Strahl zeigt entlang +Z, gedreht nach unten
            _bodenF = new RayCast3D { Name = "BodenV", Position = new Vector3(0, 0.6f, -half), TargetPosition = new Vector3(0, -1.4f, 0), CollisionMask = 1, ExcludeParent = true };
            _bodenR = new RayCast3D { Name = "BodenH", Position = new Vector3(0, 0.6f, half), TargetPosition = new Vector3(0, -1.4f, 0), CollisionMask = 1, ExcludeParent = true };
            AddChild(_bodenF); AddChild(_bodenR);
        }
        _lean = new Node3D { Name = "Neigung" };
        AddChild(_lean);
        _model = LoadModel(Def.Modell);
        _lean.AddChild(_model);
        foreach (var pfad in Def.Anbau)
            if (ResourceLoader.Exists(pfad) && GD.Load<PackedScene>(pfad) is PackedScene anbau) { var a = anbau.Instantiate<Node3D>(); a.Name = "Anbau_" + System.IO.Path.GetFileNameWithoutExtension(pfad); _model.AddChild(a); }
        _wheelF = Find("Vorderrad"); _wheelR = Find("Hinterrad"); _steer = Find("Lenkung") ?? Find("Lenkrad"); _crank = Find("Kurbel");
        _pedL = Find("Pedal_L"); _pedR = Find("Pedal_R"); _stand = Find("Staender");
        GripL = Find("Griff_L"); GripR = Find("Griff_R");
        // Griffmarker auf die Rohrmitte des Griffs (Lord 17.12. 20:00 „Hände noch nicht 100 % am Lenker“; Messung am Modell)
        var gv = Def.GriffVersatz + (float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_GRIFFY"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gy) ? new Vector3(0, gy, 0) : Vector3.Zero)
            + (float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_GRIFFZ"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gz) ? new Vector3(0, 0, gz) : Vector3.Zero);
        float einw = Def.GriffEinwaerts + (float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_GRIFFX"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var gx) ? gx : 0f);
        if (gv != Vector3.Zero || einw != 0f) foreach (var g in new[] { GripL, GripR }) if (g != null)
        {
            var b = Basis.Identity;   // Drehung des Elternknotens relativ zum Modell (Lenkung ist geneigt)
            for (var n = g.GetParent<Node3D>(); n != null && n != _model; n = n.GetParent() as Node3D) b = n.Basis * b;
            g.Position += b.Inverse() * (gv + new Vector3(g == GripR ? -einw : einw, 0f, 0f));
        }
        if (Def.GriffRichtung is Vector3 gr) foreach (var g in new[] { GripL, GripR }) if (g != null)
        {
            // Marker-X auf die echte Griffrichtung drehen (Lord 17.12. 20:48 „Hand im selben Winkel wie die Griffe“); X zeigt wie bisher nach +X des Modells
            var b = Basis.Identity;
            for (var n = g.GetParent<Node3D>(); n != null && n != _model; n = n.GetParent() as Node3D) b = n.Basis * b;
            var x = (g == GripR ? gr : new Vector3(-gr.X, gr.Y, gr.Z)).Normalized();
            if (x.X < 0f) x = -x;
            var lok = (b.Inverse() * x).Normalized();
            var gb = g.Basis.Orthonormalized();
            g.Basis = new Basis(RiderArmsDreh(gb.X, lok)) * gb;
        }
        if (Find("Lenkrad") is Node3D lr && GripL != null && GripR != null && GripL.GetParent() == lr) LenkradHaende(lr);
        if (_wheelF != null) _wheelF0 = _wheelF.Transform; if (_wheelR != null) _wheelR0 = _wheelR.Transform;
        if (_steer != null) _steer0 = _steer.Transform; if (_crank != null) _crank0 = _crank.Transform;
        if (_pedL != null) _pedL0 = _pedL.Transform; if (_pedR != null) _pedR0 = _pedR.Transform;
        if (_stand != null) _stand0 = _stand.Transform;
        BaueZubehoer();
        KlareScheiben(_model);
        // Leistung: ab 120 m ausblenden (Fahrrad ist klein), Godot-LODs der glb übernehmen die Zwischenstufen
        foreach (var n in _model.FindChildren("*", "GeometryInstance3D", true, false))
            if (n is GeometryInstance3D g) { g.VisibilityRangeEnd = 120f; g.VisibilityRangeEndMargin = 8f; g.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled; }
        _parkLean = Mathf.DegToRad(StandLeanDeg);
        if (Aufkleber != null) ZeigeAufkleber();
        Klang = new Audio.VehicleAudio(); AddChild(Klang); Klang.Init(this);
        if (Vierrad) { BaueVierrad(); SyncVierrad(0f); return; }
        Pose(0f);
    }

    /// <summary>Aufkleber anbringen (null = ohne). Ein alter Aufkleber wird dabei abgekratzt. false, wenn das Fahrzeug ihn nicht trägt.</summary>
    public bool SetzeAufkleber(string id)
    {
        if (id != null && !Def.Aufkleber.ContainsKey(id)) return false;
        Aufkleber = id;
        if (_model != null) ZeigeAufkleber();
        return true;
    }

    /// <summary>Basisfarbe des Tanks auf allen Flächen tauschen, deren Albedo die Zieltextur ist (Oberflächen-Override, Modell bleibt geteilt).</summary>
    private void ZeigeAufkleber()
    {
        Texture2D tex = Aufkleber != null && Def.Aufkleber.TryGetValue(Aufkleber, out var pfad) && ResourceLoader.Exists(pfad) ? GD.Load<Texture2D>(pfad) : null;
        foreach (var n in _model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh == null) continue;
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                if (mi.Mesh.SurfaceGetMaterial(s) is not BaseMaterial3D orig || orig.AlbedoTexture?.ResourcePath?.Contains(Def.AufkleberZiel) != true) continue;
                if (tex == null) { mi.SetSurfaceOverrideMaterial(s, null); continue; }
                if (!_aufkleberMat.TryGetValue((orig, Aufkleber), out var m))
                {
                    var neu = (BaseMaterial3D)orig.Duplicate(); neu.AlbedoTexture = tex; _aufkleberMat[(orig, Aufkleber)] = m = neu;
                }
                mi.SetSurfaceOverrideMaterial(s, m);
            }
        }
    }

    /// <summary>Für Tests: Albedo-Pfad der Tankfläche, wie sie gerade gezeigt wird.</summary>
    internal string TankAlbedo()
    {
        foreach (var n in _model.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D mi && mi.Mesh != null)
                for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                    if (mi.Mesh.SurfaceGetMaterial(s) is BaseMaterial3D o && o.AlbedoTexture?.ResourcePath?.Contains(Def.AufkleberZiel) == true)
                        return (mi.GetSurfaceOverrideMaterial(s) as BaseMaterial3D ?? o).AlbedoTexture.ResourcePath;
        return null;
    }

    private Node3D Find(string name) => _model.FindChild(name, true, false) as Node3D;

    private static Node3D LoadModel(string path)
    {
        if (!string.IsNullOrEmpty(path) && ResourceLoader.Exists(path) && GD.Load<PackedScene>(path) is PackedScene ps) return ps.Instantiate<Node3D>();
        GD.PushWarning($"FAHRZEUG: Modell fehlt ({path}), Ersatzform");
        return Ersatzmodell();
    }

    // ------------------------------------------------------------------ Fahrer

    public bool CanMount(Player p, out string why)
    {
        why = null;
        if (Rider != null) { why = $"{Def.Name} ist besetzt."; return false; }
        if (p.Swimming) { why = "Nicht im Wasser."; return false; }
        if (Zustand <= 0f) { why = $"{Def.Name} ist kaputt."; return false; }
        if (FehlendeTeile() is string t) { why = $"{Def.Name}: es fehlt {Teil(t)}."; return false; }
        return true;
    }

    public static string Teil(string id) => id switch { "rahmen" => "der Rahmen", "kette" => "die Kette", "reifen" => "ein Reifen", "bremsen" => "die Bremse", "lenker" => "der Lenker",
        "motor" => "der Motor", "batterie" => "die Batterie", "tank" => "der Tank", _ => id };

    /// <summary>Tanken aus dem Gepäck: Benzin (1 Stück = 1 Liter) bis der Tank voll ist. Gibt die getankten Liter zurück.</summary>
    public int Tanken(Inventory inv)
    {
        if (!Motor || inv == null) return 0;
        int n = Math.Min(inv.Count("benzin"), (int)MathF.Floor(Def.TankLiter - Benzin + 1e-3f));
        int got = 0;
        for (int i = 0; i < n && inv.Take("benzin"); i++) got++;
        Benzin = MathF.Min(Def.TankLiter, Benzin + got);
        return got;
    }

    public void Mount(Player p)
    {
        Rider = p;
        p.AddCollisionExceptionWith(this);
        AddCollisionExceptionWith(p);
        _bodenF?.AddException(p); _bodenR?.AddException(p);
        Sim.Yaw = Rotation.Y;
        VierradFahrer(p, true);
    }

    /// <summary>Absteigen: Fußpunkt links neben dem Rad, sonst rechts, sonst dahinter (frei geprüft). Gibt den Fußpunkt zurück.</summary>
    public Vector3 Dismount()
    {
        var p = Rider;
        Rider = null;
        if (p == null) return GlobalPosition;
        var b = GlobalTransform.Basis;
        // Abstand nach Breite/Länge: die Fußpunkte liegen immer außerhalb des Fahrgestells (die Ausnahmen gelten während der Prüfung noch;
        // sie erst danach zu lösen verhindert, dass Jolt Figur und Fahrgestell auseinanderstößt)
        float seite = MathF.Max(0.75f, Def.BoxBreite * 0.5f + 0.45f), hinten = MathF.Max(1.3f, Def.KastenLaenge * 0.5f + 0.45f);
        Vector3 best = GlobalPosition + b.X * -seite;
        // Reihenfolge wie 7 Days (vehicles.xml exit: links, rechts, hinten, vorn, oben 1,5 m)
        foreach (var off in new[] { b.X * -seite, b.X * seite, b.Z * hinten, b.Z * -hinten, Vector3.Up * 1.5f })
        {
            var t = new Transform3D(p.GlobalTransform.Basis, GlobalPosition + off + Vector3.Up * 0.05f);
            if (!p.TestMove(t, Vector3.Up * 0.01f)) { best = t.Origin; break; }
        }
        p.RemoveCollisionExceptionWith(this);
        RemoveCollisionExceptionWith(p);
        if (Vierrad) VierradFahrer(p, false);
        return best;
    }

    /// <summary>Fußpunkt der Figur auf dem Sattel (Welt).</summary>
    public Vector3 SeatFoot => GlobalTransform * new Vector3(Def.SitzX, Def.SitzY + _hoehe, Def.SitzZ);

    // ------------------------------------------------------------------ Takt

    private DriveInput ReadInput()
    {
        if (InputOverride != null) return InputOverride();
        if (Rider == null || Rider.Frozen || Rider.Surv.Dead) return new DriveInput { BlickYaw = float.NaN, Handbremse = Rider == null };
        float gas = Input.GetActionStrength(Core.SN.S("vor")) - Input.GetActionStrength(Core.SN.S("zurueck"));
        float steer = Input.GetActionStrength(Core.SN.S("rechts")) - Input.GetActionStrength(Core.SN.S("links"));
        return new DriveInput
        {
            Gas = gas, Lenken = steer, BlickYaw = Rider.Yaw,
            Sprint = Input.IsActionPressed(Core.SN.S("sprinten")),
            // Leertaste wie im Vorbild: in Fahrt springen (hopForce), im Stand/langsam Handbremse; Vierrad immer Handbremse
            Springen = Def.SprungKraft > 0f && Input.IsActionJustPressed(Core.SN.S("springen")),
            Handbremse = Input.IsActionPressed(Core.SN.S("springen")) && (Vierrad || Def.SprungKraft <= 0f || MathF.Abs(Sim.Speed) < SprungMinTempo),
            Kraft = Rider.Surv.Stamina > 1f,
        };
    }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float dt)
    {
        var inp = ReadInput();
        if (!Fahrbereit) { inp.Gas = 0; inp.Handbremse = true; }
        // Motor (Master v19 Kap. 11i „Tank mit Treibstoff“): Kraft kommt aus dem Tank, ohne Benzin nur rollen/schieben
        if (Motor)
        {
            inp.Kraft = Benzin > 0f;
            if (Benzin <= 0f && inp.Gas > 0f) inp.Gas = 0f;
        }
        LastInput = inp;   // vor dem Vierrad-Zweig: auch Quad/Geländewagen füttern den Klang (Code-QS P1)
        if (Vierrad) { TickVierrad(inp, dt); UpdateSchmutz(dt); return; }
        var fwd = -GlobalTransform.Basis.Z;
        bool floor = IsOnFloor();
        if (floor)
        {
            var n = GetFloorNormal();
            var along = (fwd - n * fwd.Dot(n)).Normalized();
            inp.Steigung = along.Y;
        }
        float before = Sim.Speed;
        ZubehoerTakt(dt);
        // Gepäck bremst (Undead-Legacy-Prinzip Masse statt Plätze): Antrieb nach Gesamtmasse, über der Traglast weniger Höchsttempo
        float last = Gepaeck?.Mass ?? 0f;
        Sim.Lastfaktor = Lastfaktor(Def, last); Sim.TempoFaktor = TempoFaktor(Def, last);
        Sim.Step(inp, dt);
        if (Rider != null && Sim.Sprinting && Def.SprintAusdauer > 0f)
            Rider.Surv.Stamina = MathF.Max(0f, Rider.Surv.Stamina - Def.SprintAusdauer * (1f + (Def.Zuladung > 0f ? 0.5f * last / Def.Zuladung : 0f)) * dt);
        if (Motor && inp.Gas > 0.05f && Benzin > 0f)
        {
            float was = Benzin;
            Benzin = MathF.Max(0f, Benzin - Verbrauch(MathF.Abs(Sim.Speed), inp.Gas, Sim.Sprinting) * dt);
            if (was > 0f && Benzin <= 0f && Rider != null) Message?.Invoke($"{Def.Name}: Tank leer.");
        }
        Rotation = new Vector3(0, Sim.Yaw, 0);
        fwd = -GlobalTransform.Basis.Z;
        var v = fwd * Sim.Speed;
        float vy = Velocity.Y;
        float luftVor = _air;
        if (floor) { vy = MathF.Min(vy, 0f); _air = 0f; }
        else { vy -= TwoWheelSim.G * dt; _air += dt; }
        float sprung = Sprung(inp, floor);
        if (sprung > 0f) { vy = sprung; _air = 0.001f; }
        Velocity = new Vector3(v.X, vy, v.Z);
        float fallSpeed = -vy;
        MoveAndSlide();
        // Aufprall: Wand/Block frontal → Tempo weg, Zustand sinkt, ab 6 m/s stürzt der Fahrer (Schaden)
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var c = GetSlideCollision(i);
            var cn = c.GetNormal();
            if (cn.Y > 0.6f) continue;
            float hit = -cn.Dot(fwd) * MathF.Abs(before);
            if (hit > 2.5f)
            {
                Zustand = MathF.Max(0f, Zustand - hit * 6f);
                if (Rider != null && hit > 6f) { Rider.Surv.Damage((hit - 6f) * 6f); Message?.Invoke($"Sturz mit dem {Def.Name}!"); }
                Sim.Speed *= 0.1f;
                _bump = 1f;
            }
        }
        // tatsächliches Tempo zurückführen (an Wänden entlang, an Hängen gestoppt)
        var real = GetRealVelocity();
        if (MathF.Abs(Sim.Speed) > 0.2f && float.IsFinite(real.X) && float.IsFinite(real.Z)) Sim.Speed = MathF.Sign(Sim.Speed) * MathF.Min(MathF.Abs(Sim.Speed), MathF.Abs(real.Dot(fwd)) + 0.6f);
        if (IsOnFloor() && luftVor > 0.12f && fallSpeed > 1.2f) Federstoss(fallSpeed / 5f);   // Landung: Federung schlägt durch
        if (IsOnFloor() && _air > 0.25f && fallSpeed > 7f)
        {
            Zustand = MathF.Max(0f, Zustand - (fallSpeed - 7f) * 20f);
            if (Rider != null) Rider.Surv.Damage((fallSpeed - 7f) * 4f);
            _bump = 1f;
        }
        if (Zustand <= 0f && Rider != null && before > 0.5f) Message?.Invoke($"{Def.Name} ist kaputt.");
        // Nickwinkel zum Boden (Modell folgt dem Gelände, Körper bleibt aufrecht)
        float pitchWant = 0f, hoeheWant = 0f;
        if (_bodenF != null && _bodenF.IsColliding() && _bodenR.IsColliding())
        {
            // beide Räder aufs Gelände: Neigung aus der Höhendifferenz, Modell auf die mittlere Höhe gesenkt
            float hF = _bodenF.GetCollisionPoint().Y, hR = _bodenR.GetCollisionPoint().Y;
            pitchWant = MathF.Atan(Math.Clamp((hF - hR) / Def.Radstand, -0.84f, 0.84f));
            hoeheWant = Math.Clamp((hF + hR) * 0.5f - GlobalPosition.Y, -0.45f, 0f);
        }
        else if (IsOnFloor()) { var n = GetFloorNormal(); pitchWant = MathF.Asin(Math.Clamp(-n.Dot(fwd), -0.7f, 0.7f)); }
        if (MathF.Abs(Sim.Speed) > 2f && MathF.Abs(pitchWant - _pitch) > 0.12f) Federstoss(MathF.Abs(pitchWant - _pitch) * 3f);   // Stufe/Kante im Gelände
        _pitch += (pitchWant - _pitch) * MathF.Min(1f, dt * 10f);
        _hoehe += (hoeheWant - _hoehe) * MathF.Min(1f, dt * 10f);
        _bump = MathF.Max(0f, _bump - dt * 3f);
        UpdateSchmutz(dt);
        Pose(dt);
    }

    /// <summary>Benzinverbrauch in L/s: Def.Verbrauch (L/100 km) bei Reisefahrt, ×1,6 bei Vollgas/Sprint, Grundlast beim Anfahren.</summary>
    public float Verbrauch(float speed, float gas, bool sprint)
        => Def.Verbrauch / 100000f * MathF.Max(speed, 2f) * MathF.Abs(gas) * (sprint ? 1.6f : 1f);

    /// <summary>Schmutz und Nässe (Lord 15.12.): weicher, nasser Boden verschmiert schnell, trockener Boden staubt langsam,
    /// Regen macht nass und wäscht Schmutz langsam ab. Nur zwei Zahlen je Fahrzeug (Speicher, Leistung).</summary>
    public void UpdateSchmutz(float dt)
    {
        float regen = Regen?.Invoke() ?? 0f;
        float weich = Untergrund?.Invoke(GlobalPosition) ?? 0.5f;
        float v = MathF.Abs(Sim.Speed);
        Naesse = Math.Clamp(Naesse + (regen * 0.2f - (1f - regen) * 0.01f) * dt, 0f, 1f);
        if (AmBoden && v > 0.5f) Schmutz += v * dt * (0.0008f + weich * (0.002f + Naesse * 0.006f));
        Schmutz -= regen * 0.0015f * dt;
        Schmutz = Math.Clamp(Schmutz, 0f, 1f);
    }

    /// <summary>Handlage nach 7 Days (VehicleDef.Hand7L/R, Fahrzeugrahmen bei Lenkung 0) in Weltlage: mit Neigung und Lenkeinschlag gedreht.</summary>
    private static Quaternion RiderArmsDreh(Vector3 von, Vector3 nach)
    {
        var ax = von.Cross(nach); float c = Math.Clamp(von.Dot(nach), -1f, 1f);
        return ax.LengthSquared() < 1e-10f ? Quaternion.Identity : new Quaternion(ax.Normalized(), MathF.Acos(c));
    }

    public Basis Hand7Welt(Basis hand7)
    {
        var b = (_lean ?? (Node3D)this).GlobalTransform.Basis.Orthonormalized() * hand7;
        if (_steer != null && _steer.GetParent() is Node3D p)
        {
            var pb = p.GlobalTransform.Basis.Orthonormalized();
            var delta = pb * (_steer.Transform.Basis.Orthonormalized() * _steer0.Basis.Orthonormalized().Inverse()) * pb.Inverse();
            b = delta * b;
        }
        return b;
    }

    /// <summary>Nur Fahrerbild-Werkzeug: Fahrzeug ohne Physik aufrecht hinstellen und Lenker/Lenkrad auf den Einschlag (Radwinkel, rad) drehen.</summary>
    public void BildLenkung(float steer)
    {
        Sim.Steer = steer;
        if (_lean != null) _lean.Transform = Transform3D.Identity;
        if (_stand != null) _stand.Transform = _stand0 * new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(Def.StaenderKlapp)), Vector3.Zero);
        float f = Vierrad ? Def.LenkradFaktor : 1f;
        if (_steer != null) _steer.Transform = _steer0 * new Transform3D(new Basis(Vector3.Up, steer * f), Vector3.Zero);
        if (Vierrad) LenkradHaendeSync(steer * f);
    }

    /// <summary>Teile bewegen: Räder, Lenker, Kurbel, Pedale, Ständer, Neigung.</summary>
    private void Pose(float dt)
    {
        bool parked = Rider == null && MathF.Abs(Sim.Speed) < 0.05f;
        _standT = Math.Clamp(_standT + (parked ? dt : -dt) * 4f, 0f, 1f);
        if (dt == 0f) _standT = parked ? 1f : 0f;
        float lean = parked ? Mathf.Lerp(Sim.Lean, _parkLean, _standT) : Sim.Lean;
        _lean.Transform = new Transform3D(new Basis(Vector3.Right, _pitch) * new Basis(Vector3.Back, -lean), new Vector3(0f, _hoehe, 0f));
        if (_wheelF != null) _wheelF.Transform = _wheelF0 * new Transform3D(new Basis(Vector3.Right, -Sim.WheelAngle), Vector3.Zero);
        if (_wheelR != null) _wheelR.Transform = _wheelR0 * new Transform3D(new Basis(Vector3.Right, -Sim.WheelAngle), Vector3.Zero);
        if (_steer != null) _steer.Transform = _steer0 * new Transform3D(new Basis(Vector3.Up, Sim.Steer), Vector3.Zero);
        if (_crank != null) _crank.Transform = _crank0 * new Transform3D(new Basis(Vector3.Right, -Sim.CrankAngle), Vector3.Zero);
        if (_pedL != null) _pedL.Transform = _pedL0 * new Transform3D(new Basis(Vector3.Right, Sim.CrankAngle), Vector3.Zero);
        if (_pedR != null) _pedR.Transform = _pedR0 * new Transform3D(new Basis(Vector3.Right, Sim.CrankAngle), Vector3.Zero);
        if (_stand != null) _stand.Transform = _stand0 * new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(Def.StaenderKlapp) * (1f - _standT)), Vector3.Zero);
    }

    /// <summary>Kurbelwinkel, Lenkwinkel usw. für die Fahrer-Arme und Prüfungen.</summary>
    public float Bump => _bump;

    // ------------------------------------------------------------------ Ersatzform ohne Modell

    /// <summary>Einfache Form mit denselben Knotennamen, falls die glb fehlt (Tests, frischer Checkout ohne Import).</summary>
    public static Node3D Ersatzmodell()
    {
        var root = new Node3D { Name = "Fahrrad" };
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.25f, 0.22f), Roughness = 0.6f, Metallic = 0.3f };
        Node3D Rad(string n, float z)
        {
            var w = new Node3D { Name = n, Position = new Vector3(0, 0.35f, z) };
            w.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.31f, OuterRadius = 0.35f }, Rotation = new Vector3(0, 0, Mathf.Pi / 2), MaterialOverride = mat });
            return w;
        }
        root.AddChild(Rad("Hinterrad", 0.55f));
        var steer = new Node3D { Name = "Lenkung", Position = new Vector3(0, 0.35f, -0.55f) };
        root.AddChild(steer);
        var vr = Rad("Vorderrad", 0f); vr.Position = Vector3.Zero; steer.AddChild(vr);
        steer.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.03f, 0.03f) }, Position = new Vector3(0, 0.68f, 0.12f), MaterialOverride = mat });
        steer.AddChild(new Node3D { Name = "Griff_L", Position = new Vector3(-0.28f, 0.68f, 0.12f) });
        steer.AddChild(new Node3D { Name = "Griff_R", Position = new Vector3(0.28f, 0.68f, 0.12f) });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.05f, 1.0f) }, Position = new Vector3(0, 0.75f, 0), MaterialOverride = mat });
        var crank = new Node3D { Name = "Kurbel", Position = new Vector3(0, 0.29f, 0.12f) };
        root.AddChild(crank);
        crank.AddChild(new Node3D { Name = "Pedal_L", Position = new Vector3(-0.14f, -0.17f, 0) });
        crank.AddChild(new Node3D { Name = "Pedal_R", Position = new Vector3(0.14f, 0.17f, 0) });
        root.AddChild(new Node3D { Name = "Staender", Position = new Vector3(-0.06f, 0.29f, 0.2f) });
        return root;
    }
}
