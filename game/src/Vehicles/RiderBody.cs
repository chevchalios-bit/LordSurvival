using System;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>
/// Fahrerkörper auf Zweirädern (Lord 17.12.: „ich sehe keinen Körper mit Beinen auf dem Fahrrad“, Master v19 Kap. 11):
/// Spielerfigur v2.1 (MakeHuman CC0, assets/spieler/spieler_v21.glb) sitzt auf dem Sattel, Oberkörper neigt sich zu den Schultern der
/// Fahrer-Arme (<see cref="RiderArms"/>), Beine per Zwei-Knochen-IK auf die Pedale bzw. Fußrasten. Die Arme der Figur sind eingeklappt
/// (die sichtbaren Arme kommen von RiderArms, sonst hätte der Spieler vier Arme). In der Ich-Sicht wirft der Kopf nur Schatten.
/// Maße aus 7 Days (Data/Config/vehicles.xml, vehicleBicycle IKFootL/RPosition −0,06/0,1/−0,05 am Pedal, ROT nur Zahlen) und am eigenen Modell gemessen.
/// Leistung: ein Skelett, ~10 Knochen je Bild gesetzt, keine Speicherbelegung je Bild.
/// </summary>
public partial class RiderBody : Node3D
{
    public const string Szene = "res://assets/spieler/spieler_v21.glb";
    private Skeleton3D _sk;
    private int _auge, _pelvis, _sp1, _sp2, _sp3, _neck, _head, _uaL, _uaR, _laL, _laR, _thL, _caL, _ftL, _baL, _thR, _caR, _ftR, _baR;
    private GeometryInstance3D _kopf;
    private bool _ok;
    /// <summary>Ich-Sicht: Kopf nur als Schatten.</summary>
    public bool Ego = true;
    /// <summary>Letzter Abstand Fußgelenk → Ziel (m), für Probe/Test.</summary>
    public float FussFehlerL, FussFehlerR, SchulterFehler;
    /// <summary>Größte Fehler seit dem letzten Zurücksetzen (Probe: ganze Pedalumdrehung, Kurven).</summary>
    public float FussMax, SchulterMax; public int MaxBilder;
    public static string ProbePhase = ""; public string SchulterMaxPhase = "";   // Diagnose: in welcher Probe-Phase liegt die Schulterspitze
    /// <summary>Diagnose: Bildzeit (s) und Bildnummer der größten Schulterabweichung, Zahl der Bilder über 3 cm.</summary>
    public float SchulterMaxDt; public int SchulterMaxBild, SchulterUeber;

    public override void _Ready()
    {
        var ps = ResourceLoader.Exists(Szene) ? GD.Load<PackedScene>(Szene) : null;
        if (ps == null) { GD.PushError($"FEHLER: Fahrerkörper nicht geladen ({Szene})"); return; }
        var m = ps.Instantiate<Node3D>();
        // Modell schaut nach +Z (LIESMICH) → umdrehen, damit es nach −Z (Fahrtrichtung) schaut
        m.Basis = new Basis(Vector3.Up, MathF.PI);
        AddChild(m);
        foreach (var n in m.FindChildren("*", "AnimationPlayer", true, false)) n.QueueFree();
        foreach (var n in m.FindChildren("*", "Skeleton3D", true, false)) { _sk = (Skeleton3D)n; break; }
        foreach (var n in m.FindChildren("*", "GeometryInstance3D", true, false))
        {
            var g = (GeometryInstance3D)n;
            if (g.Name.ToString().Contains("Kopf")) _kopf = g;
            if (g.Name.ToString().Contains("LOD1")) g.Visible = false;   // nah am Auge immer LOD0
        }
        if (_sk == null) return;
        int B(string n) => _sk.FindBone(n);
        _pelvis = B("pelvis"); _sp1 = B("spine_01"); _sp2 = B("spine_02"); _sp3 = B("spine_03"); _neck = B("neck_01"); _head = B("head"); _auge = B("Augen"); _laL = B("lowerarm_l"); _laR = B("lowerarm_r");
        _uaL = B("upperarm_l"); _uaR = B("upperarm_r"); _clL = B("clavicle_l"); _clR = B("clavicle_r");
        _thL = B("thigh_l"); _caL = B("calf_l"); _ftL = B("foot_l"); _baL = B("ball_l");
        _thR = B("thigh_r"); _caR = B("calf_r"); _ftR = B("foot_r"); _baR = B("ball_r");
        _ok = _pelvis >= 0 && _thL >= 0 && _thR >= 0 && _uaL >= 0;
    }

    /// <summary>Haltung für dieses Bild. sattel = Sitzpunkt im Modellraum des Fahrzeugs (ModellWurzel); fuss/ballen = Ziele der Füße (Welt,
    /// Pedale/Rasten); arme = Fahrer-Arme (Schultern/Ellbogen, gezeichnete Lage); auge = Kameraauge (Welt, gezeichnet).</summary>
    /// <summary>Hüftmitte über der Sitzfläche (Sitzbeinhöcker), Fahrerbild-Umgebung LS_FB_BECKEN.</summary>
    /// <summary>Hüfthöhe aus dem Fahrzeug (VehicleDef.Becken).</summary>
    public float Becken = 0.09f;
    public float BeckenHoehe = float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_BECKEN"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bh) ? bh : -1f;
    public void Setze(Vector3 sattel, Vector3 fussL, Vector3 fussR, Vector3 ballenL, Vector3 ballenR, Vector3 griffMitte, float mitdrehung, bool gezeichnet)
    {
        if (!_ok) return;
        _sk.ResetBonePoses();
        // Ich-Sicht: Kopf eingeklappt (sonst Haare/Gesicht vor der Kamera), Schatten wirft der Kopf-Teil weiter
        if (_kopf != null) _kopf.CastShadow = Ego ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On;
        // Unterarme eingeklappt: Ober­arm samt Ärmel trägt der Körper, Unterarm und Hand die Fahrer-Arme (sonst vier Arme)
        _sk.SetBonePoseScale(_laL, new Vector3(0.001f, 0.001f, 0.001f));
        _sk.SetBonePoseScale(_laR, new Vector3(0.001f, 0.001f, 0.001f));
        // Becken auf den Sattel: Hüftmitte 9 cm über der Sitzfläche (Sitzbeinhöcker)
        Position = Vector3.Zero;
        var hueft = SkWelt(_pelvis).Origin;
        var sitz = GetParent<Node3D>().GlobalTransform * (sattel + new Vector3(0f, BeckenHoehe >= 0f ? BeckenHoehe : Becken, 0f));
        GlobalPosition += sitz - hueft;
        var skw = _sk.GlobalTransform;
        var skwGez = gezeichnet && IsPhysicsInterpolatedAndEnabled() ? GetParent<Node3D>().GetGlobalTransformInterpolated() * (GetParent<Node3D>().GlobalTransform.AffineInverse() * skw) : skw;
        var invGez = skwGez.AffineInverse();
        var inv = skw.AffineInverse();
        var quer = (G(_thL).Origin - G(_thR).Origin).Normalized();
        // Oberkörper nach vorn neigen, bis die Schultern in Armreichweite der Griffe sind (Reichweite je Fahrzeug, Arm leicht gebeugt)
        var griffe = invGez * griffMitte;
        float w0 = 0f;
        {
            float lo = -0.45f, hi = 1.3f;   // bis 26° zurückgelehnt (Autositz mit Lehne)
            for (int it = 0; it < 14; it++)
            {
                float w = (lo + hi) * 0.5f;
                Neige(quer, w);
                float d = ((G(_uaL).Origin + G(_uaR).Origin) * 0.5f).DistanceTo(griffe);
                if (d > Reichweite) lo = w; else hi = w;
            }
            w0 = (lo + hi) * 0.5f;
        }
        Neige(quer, w0);
        Neigung = w0;
        // Oberkörper dreht mit dem Lenker wie die Fahrer-Arme (um die Hochachse des Fahrzeugs)
        Mitdrehung = mitdrehung;
        if (mitdrehung != 0f)
        {
            var hoch = (skwGez.Basis.Inverse() * GetParent<Node3D>().GlobalTransform.Basis.Y).Normalized();
            DreheGlobal(_sp2, hoch, DrehSinn * mitdrehung * 0.5f); DreheGlobal(_sp3, hoch, DrehSinn * mitdrehung * 0.5f);   // Skelett schaut nach +Z (um 180° gedreht): Vorzeichen gegenläufig
        }
        // Hals/Kopf richten den Blick wieder nach vorn (60 % der Neigung zurück)
        DreheGlobal(_neck, quer, -w0 * 0.45f); if (_head >= 0) DreheGlobal(_head, quer, -w0 * 0.25f);
        AugeWelt = skwGez * (_auge >= 0 ? G(_auge).Origin : G(_head).Origin + new Vector3(0, 0.1f, 0));
        SchulterWeltL = skwGez * G(_uaL).Origin; SchulterWeltR = skwGez * G(_uaR).Origin;
        // Ich-Sicht: Hals samt Kopf einklappen (nur Kopf ließ Halsstumpf/Haaransatz beim Blick nach unten sichtbar – PC 0431d Fahrrad 05)
        if (Ego && _neck >= 0) _sk.SetBonePoseScale(_neck, new Vector3(0.001f, 0.001f, 0.001f)); else if (Ego && _head >= 0) _sk.SetBonePoseScale(_head, new Vector3(0.001f, 0.001f, 0.001f));
        FussFehlerL = Bein(_thL, _caL, _ftL, _baL, inv * fussL, inv * ballenL, quer);
        FussFehlerR = Bein(_thR, _caR, _ftR, _baR, inv * fussR, inv * ballenR, -quer);
        FussMax = MathF.Max(FussMax, MathF.Max(FussFehlerL, FussFehlerR)); MaxBilder++;
        _invGez = invGez;
    }

    private Transform3D _invGez; private int _clL = -1, _clR = -1; private float Mitdrehung;
    /// <summary>Schultermitte der Figur (Welt, gezeichnet): Ansatz der Fahrer-Arme.</summary>
    public Vector3 SchulterMitte => (SchulterWeltL + SchulterWeltR) * 0.5f;

    /// <summary>Nach dem Greifen der Arme: Oberarme der Figur auf die Ellbogen der Fahrer-Arme richten.</summary>
    public void Oberarme(RiderArms arme)
    {
        if (!_ok || arme == null) return;
        var invGez = _invGez;
        {
            // Schlüsselbein schiebt die Schulter dorthin, wo die Fahrer-Arme ansetzen (Arme strecken die Schulter bis 12 cm vor, wenn der Griff weit weg ist – PC 0431h: Lenkeinschlag linke Schulter 4 cm neben dem Körper)
            Schluesselbein(_clL, _uaL, invGez * arme.SchulterL); Schluesselbein(_clR, _uaR, invGez * arme.SchulterR);
            Richte(_uaL, invGez * arme.EllbogenL); Richte(_uaR, invGez * arme.EllbogenR);
            // Oberarm der Figur auf die Länge des Fahrer-Arms (Ellbogen deckungsgleich)
            float oa = _sk.GetBoneRest(_laL).Origin.Length();
            if (oa > 1e-4f)
            {
                _sk.SetBonePoseScale(_uaL, new Vector3(1f, Math.Clamp(G(_uaL).Origin.DistanceTo(invGez * arme.EllbogenL) / oa, 0.6f, 1.3f), 1f));
                _sk.SetBonePoseScale(_uaR, new Vector3(1f, Math.Clamp(G(_uaR).Origin.DistanceTo(invGez * arme.EllbogenR) / oa, 0.6f, 1.3f), 1f));
            }
            SchulterFehler = MathF.Max(G(_uaL).Origin.DistanceTo(invGez * arme.SchulterL), G(_uaR).Origin.DistanceTo(invGez * arme.SchulterR));
            if (SchulterFehler > SchulterMax) { SchulterMaxDt = (float)GetProcessDeltaTime(); SchulterMaxBild = MaxBilder; SchulterMaxPhase = ProbePhase; }   // Diagnose PC 0431g: Spitze nur bei langen Bildern?
            SchulterMax = MathF.Max(SchulterMax, SchulterFehler);
            if (SchulterFehler > 0.03f) SchulterUeber++;
            if (SchulterFehler > 0.012f && System.Environment.GetEnvironmentVariable("LS_SCHULTER_LOG") == "1") GD.Print($"SCHULTER bild={MaxBilder} f={SchulterFehler * 100f:0.00} L={G(_uaL).Origin.DistanceTo(invGez * arme.SchulterL) * 100f:0.00} R={G(_uaR).Origin.DistanceTo(invGez * arme.SchulterR) * 100f:0.00} dL={(invGez * arme.SchulterL) - G(_uaL).Origin} kL={G(_uaR).Origin - G(_uaL).Origin} aL={(invGez * arme.SchulterR) - (invGez * arme.SchulterL)} mit={Mitdrehung:0.000} phase={ProbePhase}");
        }
    }

    /// <summary>Kopfgelenk zum Soll unter/hinter dem Auge (m) und Versatz Körperschultern − Armschultern (Welt) für die Abstimmung.</summary>
    /// <summary>Abstand Schultermitte → Griffmitte, auf den der Oberkörper sich neigt (m).</summary>
    public float Reichweite = 0.50f;
    /// <summary>Ergebnis: Neigung (rad), Augenpunkt und Schultergelenke der Figur (Welt, gezeichnet).</summary>
    public float Neigung;
    internal static float DrehSinn = float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_DREH"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ds) ? ds : 1f;
    public Vector3 AugeWelt, SchulterWeltL, SchulterWeltR;

    private Vector3 _ruheSp1, _ruheSp2, _ruheSp3;
    private void Neige(Vector3 quer, float w)
    {
        _sk.SetBonePoseRotation(_sp1, _sk.GetBoneRest(_sp1).Basis.GetRotationQuaternion());
        _sk.SetBonePoseRotation(_sp2, _sk.GetBoneRest(_sp2).Basis.GetRotationQuaternion());
        _sk.SetBonePoseRotation(_sp3, _sk.GetBoneRest(_sp3).Basis.GetRotationQuaternion());
        DreheGlobal(_sp1, quer, w * 0.45f); DreheGlobal(_sp2, quer, w * 0.35f); DreheGlobal(_sp3, quer, w * 0.20f);
    }

    /// <summary>Gelenkpunkt im Weltraum (ohne Interpolation).</summary>
    private Transform3D SkWelt(int b) => _sk.GlobalTransform * G(b);

    /// <summary>Globale Knochenlage aus den gesetzten Einzellagen (GetBoneGlobalPose liefert innerhalb des Bildes noch die alte Lage).</summary>
    private Transform3D G(int b)
    {
        var t = _sk.GetBonePose(b);
        for (int p = _sk.GetBoneParent(b); p >= 0; p = _sk.GetBoneParent(p)) t = _sk.GetBonePose(p) * t;
        return t;
    }

    private void DreheGlobal(int b, Vector3 achse, float winkel)
    {
        var g = G(b);
        SetzeGlobal(b, new Basis(achse, winkel) * g.Basis);
    }

    private void SetzeGlobal(int b, Basis global)
    {
        int p = _sk.GetBoneParent(b);
        var pb = p >= 0 ? G(p).Basis : Basis.Identity;
        var lok = (pb.Inverse() * global).Orthonormalized();
        _sk.SetBonePoseRotation(b, lok.GetRotationQuaternion());
    }

    /// <summary>Knochen b so drehen, dass seine Längsachse (+Y) von Gelenk b nach ziel zeigt (kürzester Bogen, Rolle bleibt).</summary>
    private void Richte(int b, Vector3 ziel)
    {
        var g = G(b);
        var ist = g.Basis.Y.Normalized();
        var soll = (ziel - g.Origin);
        if (soll.LengthSquared() < 1e-8f) return;
        soll = soll.Normalized();
        var ax = ist.Cross(soll);
        float s = ax.Length(), c = ist.Dot(soll);
        if (s < 1e-6f) return;
        SetzeGlobal(b, new Basis(ax / s, MathF.Atan2(s, c)) * g.Basis);
    }

    /// <summary>Schlüsselbein cl so drehen (kürzester Bogen um sein Gelenk), dass das Schultergelenk ua auf ziel zu liegt; höchstens 25°.</summary>
    private void Schluesselbein(int cl, int ua, Vector3 ziel)
    {
        if (cl < 0 || ua < 0) return;
        var g = G(cl);
        var ist = G(ua).Origin - g.Origin; var soll = ziel - g.Origin;
        if (ist.LengthSquared() < 1e-8f || soll.LengthSquared() < 1e-8f) return;
        ist = ist.Normalized(); soll = soll.Normalized();
        var ax = ist.Cross(soll); float sn = ax.Length(), c = ist.Dot(soll);
        if (sn < 1e-6f) return;
        SetzeGlobal(cl, new Basis(ax / sn, MathF.Min(MathF.Atan2(sn, c), Mathf.DegToRad(25f))) * g.Basis);
    }

    /// <summary>Zwei-Knochen-IK Oberschenkel/Unterschenkel: Knie nach vorn und leicht nach außen, Fuß zeigt zum Ballen-Ziel. Rückgabe Restabstand.</summary>
    /// <summary>Ballenknochen darf so weit vom Ziel liegen (Fußlänge der Figur ≠ Abstand Gelenk–Ballen der Zielpunkte).</summary>
    public const float BallenToleranz = 0.03f;
    private float Bein(int th, int ca, int ft, int ba, Vector3 ziel, Vector3 ballen, Vector3 aussen)
    {
        var h = G(th).Origin;
        float A = _sk.GetBoneRest(ca).Origin.Length(), Bl = _sk.GetBoneRest(ft).Origin.Length();
        float reich = (A + Bl) * 0.995f;
        // Bein zu kurz (Pedal unten): Ferse senkt sich nicht, die Fußspitze zeigt nach unten – Gelenk dreht um den Ballen zur Hüfte hin
        if ((ziel - h).Length() > reich)
        {
            float r = (ziel - ballen).Length();
            var u0 = (ziel - ballen) / MathF.Max(r, 1e-4f); var uh = (h - ballen).Normalized();
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 12; i++) { float t = (lo + hi) * 0.5f; if ((ballen + (u0 * (1f - t) + uh * t).Normalized() * r - h).Length() > reich) lo = t; else hi = t; }
            ziel = ballen + (u0 * (1f - hi) + uh * hi).Normalized() * r;
        }
        var d = ziel - h; float L = d.Length();
        if (L < 1e-4f) return 0f;
        var dir = d / L;
        float Lc = Math.Clamp(L, MathF.Abs(A - Bl) + 0.01f, (A + Bl) * 0.995f);
        float x = (A * A - Bl * Bl + Lc * Lc) / (2f * Lc);
        float hh = MathF.Sqrt(MathF.Max(0f, A * A - x * x));
        // Knie zeigt nach vorn (Fahrtrichtung im Skelettraum) und etwas nach außen
        var vor = _sk.GlobalTransform.Basis.Inverse() * (-GetParent<Node3D>().GlobalTransform.Basis.Z);
        var pol = (vor.Normalized() + aussen * 0.15f);
        pol -= dir * pol.Dot(dir);
        if (pol.LengthSquared() < 1e-6f) pol = vor;
        pol = pol.Normalized();
        var knie = h + dir * x + pol * hh;
        Richte(th, knie);
        Richte(ca, h + dir * Lc);
        Richte(ft, ballen);
        // Fehler = Fußballen zum Pedal/zur Raste (Gelenk darf um den Ballen drehen)
        return MathF.Max((G(ft).Origin - ziel).Length(), (G(ba).Origin - ballen).Length() - BallenToleranz);
    }
}
