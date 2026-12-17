using System;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Vehicles;

/// <summary>
/// Vierrad-Teil des Fahrzeugs (Plan Fahrzeugphysik Schritt 3, Master v19 Kap. 11a): Fahrgestell als Jolt-RigidBody3D (oben auf der Ebene,
/// bewegt sich selbst), je Rad ein Strahl mit Feder/Dämpfer und Reifenkräften aus <see cref="VierradPhysik"/>. Der Fahrzeugknoten
/// folgt dem Fahrgestell, damit Sitz, Arme, Speichern und Hinweise wie bei den Zweirädern funktionieren.
/// Leistung: 4 Strahlknoten (ForceRaycastUpdate, keine Wörterbücher), keine Belegung je Takt; geparkt schläft der Körper.
/// </summary>
public partial class Vehicle
{
    public bool Vierrad => Def.Raeder == 4;
    /// <summary>Schlamm-Zähigkeit: Widerstand je m/s als Anteil der Radlast bei weich = nass = 1.</summary>
    public const float SchlammZaehigkeit = 0.04f;
    /// <summary>Spurrillen/Schlamm der Welt (von Main gesetzt, sonst keine Spuren).</summary>
    public static SpurKarte Spuren;
    /// <summary>Mittlere Spurtiefe unter den Rädern (m) und ob das Fahrzeug aufsitzt (Proben/Hinweis).</summary>
    public float SpurTiefe { get; private set; }
    public bool Aufgesessen { get; private set; }
    /// <summary>Fahrgestell (nur Vierrad), sonst null.</summary>
    public RigidBody3D Fahrgestell { get; private set; }

    private sealed class Rad
    {
        public string Name; public bool Vorn, Links, Antrieb;
        public Vector3 Anker;                 // lokal: Radmitte voll eingefedert (Ruhelage + Federweg)
        public RayCast3D Strahl;
        public Node3D Knoten; public Transform3D Knoten0;
        public float Einfederung, EinfederungAlt, Drehung, Einschlag, Last;
        public bool Kontakt, Schlupf;
    }
    private Rad[] _raeder;
    private Vector3 _vAlt;
    /// <summary>Zuletzt gemessene Werte für Proben/Tests: Radlasten, Bodenkontakt.</summary>
    public float RadlastSumme { get; private set; }
    public int RaederAmBoden { get; private set; }
    public float Haftung { get; private set; } = 1f;
    /// <summary>Antriebskraft im letzten Takt (N), 0 ohne Gas oder Benzin.</summary>
    public float AntriebKraft { get; private set; }

    /// <summary>Kollisionskörper für Blickstrahl und Ausnahmen (Fahrgestell beim Vierrad).</summary>
    public CollisionObject3D Koerper => (CollisionObject3D)Fahrgestell ?? this;
    public bool AmBoden => Vierrad ? RaederAmBoden > 0 : IsOnFloor();

    /// <summary>Steht etwas im Weg (Aufstellen)?</summary>
    public bool Blockiert() => Vierrad ? Fahrgestell.TestMove(Fahrgestell.GlobalTransform, Vector3.Up * 0.01f) : TestMove(GlobalTransform, Vector3.Up * 0.01f);

    private void BaueVierrad()
    {
        var d = Def;
        var fg = new RigidBody3D
        {
            Name = "Fahrgestell", TopLevel = true, Mass = d.MasseKg, CanSleep = true,
            CenterOfMassMode = RigidBody3D.CenterOfMassModeEnum.Custom, CenterOfMass = new Vector3(0, d.Schwerpunkt, 0),
            CollisionLayer = 1, CollisionMask = 1, ContinuousCd = true,
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.6f, Bounce = 0.05f },
            LinearDamp = 0.02f, AngularDamp = 0.6f,
        };
        fg.SetMeta(Meta, true);
        fg.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(d.BoxBreite, d.BoxHoehe, d.KastenLaenge) }, Position = new Vector3(0, d.KastenUnten + d.BoxHoehe * 0.5f, 0) });
        AddChild(fg);
        fg.GlobalTransform = GlobalTransform;
        Fahrgestell = fg;
        CollisionLayer = 0; CollisionMask = 0;
        _raeder = new Rad[4];
        int i = 0;
        foreach (var name in new[] { "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR" })
        {
            var k = Find(name);
            bool vorn = name[4] == 'V', links = name[5] == 'L';
            var ruhe = k?.Position ?? new Vector3((links ? -0.5f : 0.5f) * d.Spur, d.Radradius, (vorn ? -0.5f : 0.5f) * d.Radstand);
            if (k != null) ruhe = GlobalTransform.AffineInverse() * k.GlobalPosition;   // Radmitte im Fahrzeugraum (Modell in Ruhelage)
            var r = new Rad { Name = name, Vorn = vorn, Links = links, Antrieb = d.Allrad || !vorn, Knoten = k, Knoten0 = k?.Transform ?? Transform3D.Identity, Anker = ruhe + Vector3.Up * d.Federweg };
            r.Strahl = new RayCast3D { Name = "Strahl_" + name, Position = r.Anker, TargetPosition = Vector3.Down * (2f * d.Federweg + d.Radradius), Enabled = false, CollisionMask = 1, ExcludeParent = true };
            fg.AddChild(r.Strahl);
            r.Einfederung = r.EinfederungAlt = d.Federweg;
            _raeder[i++] = r;
        }
    }

    /// <summary>Fahrer kommt dazu oder geht (Masse, Ausnahmen der Strahlen).</summary>
    private void VierradFahrer(Player p, bool auf)
    {
        if (Fahrgestell == null) return;
        Fahrgestell.Mass = Def.MasseKg + (auf ? 80f : 0f);
        foreach (var r in _raeder) { if (auf) r.Strahl.AddException(p); else r.Strahl.RemoveException(p); }
        if (auf)
        {
            if (_loesen == p) _loesen = null;
            p.AddCollisionExceptionWith(Fahrgestell); Fahrgestell.AddCollisionExceptionWith(p);
        }
        else { _loesen = p; _loesenT = 0.5f; }   // erst lösen, wenn die Figur sicher draußen steht (sonst stößt Jolt beide auseinander)
        Fahrgestell.Sleeping = false;
    }
    private Player _loesen; private float _loesenT;

    private void AusnahmeLoesen(float dt)
    {
        if (_loesen == null || (_loesenT -= dt) > 0f) return;
        if (GodotObject.IsInstanceValid(_loesen)) { _loesen.RemoveCollisionExceptionWith(Fahrgestell); Fahrgestell.RemoveCollisionExceptionWith(_loesen); }
        _loesen = null;
    }

    private void TickVierrad(DriveInput inp, float dt)
    {
        var d = Def; var fg = Fahrgestell;
        var t = fg.GlobalTransform; var b = t.Basis;
        var up = b.Y; var fwd = -b.Z;
        var lin = fg.LinearVelocity; var ang = fg.AngularVelocity;
        // Gepäck wiegt mit (Lord 17.12. 21:16 „Traglast“): Fahrgestell-Masse = Leergewicht + Fahrer + Ladung, Jolt beschleunigt/bremst/sinkt entsprechend
        float ladung = Gepaeck?.Mass ?? 0f;
        float sollMasse = d.MasseKg + (Rider != null ? 80f : 0f) + ladung;
        if (MathF.Abs((float)fg.Mass - sollMasse) > 0.5f) fg.Mass = sollMasse;
        float masse = (float)fg.Mass;
        var com = t * fg.CenterOfMass;
        float vLaengs = lin.Dot(fwd);
        bool parkt = Rider == null && InputOverride == null;
        AusnahmeLoesen(dt);
        if (parkt && fg.Sleeping) { SyncVierrad(dt); return; }

        // Lenkung wie beim Zweirad (Tasten oder Blickrichtung), Einschlag bei Tempo kleiner
        float max = Mathf.DegToRad(d.LenkMax);
        // Lenkhilfe: Einschlag so begrenzen, dass die Querbeschleunigung bei voller Lenkung 60 % der Kippgrenze (Spur/2 ÷ Schwerpunkthöhe)
        // bleibt, höchstens 0,8 g (Quad 0,5 g, Geländewagen 0,66 g); Kippen bleibt möglich an Hängen, Kanten und Sprüngen
        float ayMax = MathF.Min(0.8f, 0.6f * d.Spur * 0.5f / d.Schwerpunkt) * TwoWheelSim.G;
        float limit = MathF.Min(max, MathF.Atan(ayMax * d.Radstand / MathF.Max(1f, vLaengs * vLaengs)));
        float yaw = MathF.Atan2(-fwd.X, -fwd.Z);
        float want = 0f;
        if (MathF.Abs(inp.Lenken) > 0.05f) want = -inp.Lenken * limit;
        else if (!float.IsNaN(inp.BlickYaw) && MathF.Abs(vLaengs) > 0.3f)
        {
            float diff = Mathf.Wrap(inp.BlickYaw - yaw, -MathF.PI, MathF.PI);
            want = MathF.Atan(diff / 0.7f * d.Radstand / MathF.Max(1.5f, MathF.Abs(vLaengs)));
            if (vLaengs < 0) want = -want;
            want = Math.Clamp(want, -limit, limit);
        }
        float rate = Mathf.DegToRad(d.LenkRate) * dt;
        Sim.Steer += Math.Clamp(want - Sim.Steer, -rate, rate);
        var (sL, sR) = VierradPhysik.Ackermann(Sim.Steer, d.Radstand, d.Spur);

        // Gas, Bremse, Rückwärts
        bool vollgas = inp.Sprint && inp.Gas > 0.3f && inp.Kraft;
        float gas = 0f, bremse = 0f;
        if (inp.Gas > 0.05f) { if (vLaengs < -0.5f) bremse = inp.Gas; else gas = inp.Gas; }
        else if (inp.Gas < -0.05f) { if (vLaengs > 0.5f) bremse = -inp.Gas; else gas = inp.Gas; }
        if (!inp.Kraft && gas > 0f) gas = 0f;
        float antrieb = gas > 0f ? VierradPhysik.Antrieb(d, gas, vLaengs, vollgas, TempoFaktor(d, ladung))
                      : gas < 0f && inp.Kraft ? -MathF.Min(d.Zugkraft * 0.5f, d.Zugkraft * Math.Clamp((d.TempoRueck + vLaengs) / 1f, 0f, 1f)) * -gas : 0f;
        int nAntrieb = d.Allrad ? 4 : 2;
        float weich = Untergrund?.Invoke(GlobalPosition) ?? 0.3f;
        float nass = BodenNass?.Invoke() ?? Naesse;
        Haftung = VierradPhysik.Untergrund(d.Haftung, weich, nass);
        float k = VierradPhysik.Federrate(d, masse);
        // Stabilisator: Unterschied der Einfederung je Achse
        float stabV = (_raeder[0].Einfederung - _raeder[1].Einfederung) * k * d.Stabi, stabH = (_raeder[2].Einfederung - _raeder[3].Einfederung) * k * d.Stabi;

        int amBoden = 0; float summe = 0f, tiefeSumme = 0f;
        foreach (var r in _raeder)
        {
            r.Strahl.ForceRaycastUpdate();
            r.EinfederungAlt = r.Einfederung;
            r.Kontakt = r.Strahl.IsColliding();
            var anker = t * r.Anker;
            if (!r.Kontakt) { r.Einfederung = MathF.Max(0f, r.Einfederung - dt * 1.2f); r.Last = 0f; r.Schlupf = false; continue; }
            var p = r.Strahl.GetCollisionPoint(); var n = r.Strahl.GetCollisionNormal();
            // Spur/Schlamm: Rad sitzt um die Spurtiefe tiefer, weicher nasser Boden gibt nach
            float weichHier = Untergrund?.Invoke(p) ?? 0.3f;
            float tiefe = Spuren?.Tiefe(p.X, p.Z) ?? 0f;
            tiefeSumme += tiefe;
            var (rollSpur, haftSpur) = SpurKarte.Wirkung(tiefe, nass);
            float dist = anker.DistanceTo(p) + tiefe;
            float weg = 2f * d.Federweg - (dist - d.Radradius);     // Einfederung ab voll ausgefedert
            if (weg < 0f) { r.Kontakt = false; r.Einfederung = 0f; r.Last = 0f; continue; }
            r.Einfederung = MathF.Min(weg, 2f * d.Federweg);
            float tempo = (r.Einfederung - r.EinfederungAlt) / dt;
            float stab = r.Vorn ? (r.Links ? stabV : -stabV) : (r.Links ? stabH : -stabH);
            float last = MathF.Max(0f, VierradPhysik.Radlast(d, masse, r.Einfederung, tempo) + stab);
            // Radkräfte am Aufstandspunkt
            float einschlag = r.Vorn ? (r.Links ? sL : sR) : 0f;
            r.Einschlag = einschlag;
            var radVor = fwd.Rotated(up, einschlag);
            var vorG = (radVor - n * radVor.Dot(n)).Normalized();
            var querG = n.Cross(vorG).Normalized() * -1f;      // nach rechts
            var vp = lin + ang.Cross(p - com);
            float vl = vp.Dot(vorG), vq = vp.Dot(querG);
            float mRad = masse / 4f;
            float fl = 0f;
            if (r.Antrieb && antrieb != 0f) fl += antrieb / nAntrieb;
            // Normales Gas dosiert wie ein vorsichtiger Fahrer (Antrieb bis knapp unter die Haftgrenze, kein Durchdrehen);
            // Vollgas (Umschalt) lässt die Räder durchdrehen und graben sich im Schlamm ein (SnowRunner-Prinzip)
            if (!vollgas && fl != 0f) fl = MathF.Sign(fl) * MathF.Min(MathF.Abs(fl), 0.95f * Haftung * haftSpur * last);
            float brems = 0f;
            if (bremse > 0f) brems = bremse * d.Bremsen * masse * (r.Vorn ? 0.6f : 0.4f) / 2f;
            bool hand = inp.Handbremse && !r.Vorn;
            float haft = Haftung * haftSpur;
            if (hand) brems = MathF.Max(brems, haft * last * 0.9f);
            if (parkt) brems = MathF.Max(brems, haft * last);
            // Ohne Gas und Bremse: Motorbremse an den Antriebsrädern (~0,8 m/s²), im Schritttempo hält die Feststellautomatik
            // (wie im Vorbild bleiben Fahrzeuge ohne Eingabe stehen, statt den Hang hinunterzurollen)
            if (gas == 0f && bremse == 0f)
            {
                if (r.Antrieb && Motor) brems = MathF.Max(brems, 0.8f * masse / nAntrieb);
                if (MathF.Abs(vLaengs) < 1.5f) brems = MathF.Max(brems, haft * last);
            }
            brems += (VierradPhysik.RollBeiwert + rollSpur) * last + d.Rollen * 20f;
            // Schlamm walkt und spritzt: tempoabhängiger Widerstand auf weichem nassem Boden (begrenzt das Tempo, auch bei leichten Fahrzeugen)
            brems += weichHier * nass * SchlammZaehigkeit * MathF.Abs(vl) * last;
            fl -= MathF.Sign(vl) * MathF.Min(brems, MathF.Abs(vl) * mRad / dt);
            float fq = VierradPhysik.Seitenkraft(vl, vq, last, haft * (hand ? 0.55f : 1f), mRad, dt);
            float vor = fl;
            r.Schlupf = VierradPhysik.Reibungskreis(ref fl, ref fq, last, haft) < 0.98f && MathF.Abs(vor) > MathF.Abs(fl) + 1f;
            // Spur eindrücken: Gleichgewichtstiefe je Überfahrt, durchdrehende Räder graben weiter (SnowRunner-Prinzip)
            if (Spuren != null && weichHier >= 0.15f && (MathF.Abs(vl) > 0.2f || r.Schlupf))
            {
                float soll = SpurKarte.Einsinken(last, d.ReifenBreite, weichHier, nass, 0f);
                if (r.Schlupf && r.Antrieb) soll = MathF.Max(soll, tiefe + dt * 0.10f * weichHier * (0.3f + nass));
                Spuren.Druecken(p.X, p.Z, d.ReifenBreite, soll);
            }
            // Reifenkräfte etwas über dem Aufstandspunkt angreifen lassen (30 % zur Schwerpunkthöhe): mildert das Aufschaukeln
            // der Federung beim Lastwechsel, wie in Spiel-Fahrwerken üblich; die Federkraft greift am Rad an
            fg.ApplyForce(n * last, p - t.Origin);
            fg.ApplyForce(vorG * fl + querG * fq, p + up * (d.Schwerpunkt * 0.3f) - t.Origin);
            r.Last = last; summe += last; amBoden++;
            r.Drehung = Mathf.Wrap(r.Drehung + (vl + (r.Schlupf && r.Antrieb ? MathF.Sign(antrieb) * 4f : 0f)) / d.Radradius * dt, -MathF.PI, MathF.PI);
        }
        RadlastSumme = summe; RaederAmBoden = amBoden; AntriebKraft = antrieb;
        // Aufsitzen: Spuren tiefer als die Bodenfreiheit → Unterboden schleift im Schlamm (Bremskraft bis zum Gewicht × 0,6, wächst mit der Tiefe)
        SpurTiefe = amBoden > 0 ? tiefeSumme / amBoden : 0f;
        float ueber = SpurTiefe - d.Bodenfreiheit * 0.85f;
        Aufgesessen = ueber > 0f;
        if (Aufgesessen)
        {
            var hv = new Vector3(lin.X, 0, lin.Z);
            float fMax = masse * TwoWheelSim.G * MathF.Min(0.6f, ueber * 8f);
            if (hv.LengthSquared() > 1e-4f) fg.ApplyCentralForce(-hv.Normalized() * MathF.Min(fMax, hv.Length() * masse / dt));
        }
        // Luftwiderstand
        fg.ApplyCentralForce(-lin * lin.Length() * 0.5f * 1.2f * d.CwA);
        if (Motor && gas > 0.05f && Benzin > 0f)
        {
            float was = Benzin;
            Benzin = MathF.Max(0f, Benzin - Verbrauch(MathF.Abs(vLaengs), gas, vollgas) * dt);
            if (was > 0f && Benzin <= 0f && Rider != null) Message?.Invoke($"{Def.Name}: Tank leer.");
        }
        // Aufprall (Geschwindigkeitssprung) → Zustand, Fahrer
        float dv = (lin - _vAlt).Length();
        if (dv > 4f && _vAlt.Length() > 3f)
        {
            Zustand = MathF.Max(0f, Zustand - dv * 8f);
            if (Rider != null && dv > 8f) { Rider.Surv.Damage((dv - 8f) * 5f); Message?.Invoke($"Unfall mit dem {Def.Name}!"); }
            _bump = 1f;
        }
        _vAlt = lin;
        Sim.Speed = vLaengs;
        Sim.Yaw = yaw;
        Sim.Lean = MathF.Asin(Math.Clamp(b.X.Y, -1f, 1f)) * -1f;
        SyncVierrad(dt);
    }

    /// <summary>Knoten auf das Fahrgestell setzen, Räder ein-/ausfedern, drehen und lenken.</summary>
    private void SyncVierrad(float dt)
    {
        GlobalTransform = Fahrgestell.GlobalTransform;
        Velocity = Fahrgestell.LinearVelocity;
        var d = Def;
        foreach (var r in _raeder)
        {
            if (r.Knoten == null) continue;
            float dy = d.Federweg - r.Einfederung;   // Ruhelage = halber Weg
            r.Knoten.Transform = new Transform3D(r.Knoten0.Basis * new Basis(Vector3.Up, r.Einschlag) * new Basis(Vector3.Right, -r.Drehung), r.Knoten0.Origin + Vector3.Down * dy);
        }
        if (_steer != null) _steer.Transform = _steer0 * new Transform3D(new Basis(Vector3.Up, Sim.Steer * d.LenkradFaktor), Vector3.Zero);
        LenkradHaendeSync(Sim.Steer * d.LenkradFaktor);
        Sim.WheelAngle = _raeder[2].Drehung;
        _bump = MathF.Max(0f, _bump - dt * 3f);
    }

    /// <summary>Vierrad ruhend an eine neue Lage setzen (Probe, Bergung): ohne Aufprallwertung und ohne Bildsprung.</summary>
    public void Versetzen(Transform3D ziel)
    {
        if (!Vierrad)
        {
            // Zweirad: Fahrmodell mitsetzen (sonst dreht es auf die alte Richtung zurück und rollt mit altem Tempo weiter)
            var f = -ziel.Basis.Z; Sim.Yaw = MathF.Atan2(-f.X, -f.Z); Sim.Speed = 0f; Sim.Steer = 0f; Sim.Lean = 0f; Velocity = Vector3.Zero;
            GlobalTransform = ziel; ResetPhysicsInterpolation(); return;
        }
        Fahrgestell.GlobalTransform = ziel; Fahrgestell.LinearVelocity = Vector3.Zero; Fahrgestell.AngularVelocity = Vector3.Zero;
        _vAlt = Vector3.Zero; GlobalTransform = ziel;
        Fahrgestell.ResetPhysicsInterpolation(); ResetPhysicsInterpolation();
    }

    /// <summary>Liegt auf der Seite oder dem Dach (Hochachse weniger als 45° über der Waagerechten).</summary>
    public bool Umgekippt => Vierrad && Fahrgestell.GlobalTransform.Basis.Y.Y < 0.7f;

    /// <summary>Aufrichten (E auf ein umgekipptes Fahrzeug): aufrecht, 0,4 m angehoben, Blickrichtung bleibt; kostet etwas Zustand.</summary>
    public void Aufrichten()
    {
        var t = Fahrgestell.GlobalTransform; var f = -t.Basis.Z; f.Y = 0f;
        if (f.LengthSquared() < 1e-3f) f = t.Basis.Y with { Y = 0f };
        if (f.LengthSquared() < 1e-3f) f = Vector3.Forward;
        float yaw = MathF.Atan2(-f.X, -f.Z);
        Fahrgestell.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), t.Origin + Vector3.Up * 0.4f);
        Fahrgestell.LinearVelocity = Vector3.Zero; Fahrgestell.AngularVelocity = Vector3.Zero; Fahrgestell.Sleeping = false;
        Zustand = MathF.Max(1f, Zustand - Def.Haltbarkeit * 0.02f);
        SyncVierrad(0f);
    }

    /// <summary>Für Proben: Radlast je Rad (N) und Bodenkontakt.</summary>
    public (string name, float last, bool kontakt, float einfederung)[] RadWerte()
    {
        var a = new (string, float, bool, float)[4];
        for (int i = 0; i < 4; i++) a[i] = (_raeder[i].Name, _raeder[i].Last, _raeder[i].Kontakt, _raeder[i].Einfederung);
        return a;
    }
}
