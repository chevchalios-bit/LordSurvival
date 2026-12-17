using System;
using System.Globalization;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>
/// Werkzeug „Fahrerbild“ (Master v19 Kap. 11 „Sitzen, Steuerung, Kamera“): rendert ein Fahrzeug ohne Welt mit den Fahrer-Armen
/// (RiderArms) aus der Ich-Sicht und von außen, damit Hände/Arme in der Cloud (Vulkan/lavapipe) per Bild geprüft werden können,
/// ohne PC-Lauf. Lord 15.12. 18:06 „Kümmer dich drum“.
/// Aufruf: tools/fahrerbild/fahrerbild.sh &lt;art&gt; [ausgabeordner] – Umgebung LS_FB_ART (fahrrad|motorrad|quad|gelaendewagen),
/// LS_FB_LENK (Radeinschläge in Grad, Komma-getrennt, Standard 0,max), LS_FB_AUS (Ordner).
/// Bilder: &lt;art&gt;_lenk&lt;grad&gt;_{ego,ego_unten,seite,oben,hinten}.png und eine Zeile je Lage mit den IK-Prüfwerten.
/// </summary>
public partial class FahrerBild : Node3D
{
    private Vehicle _v;
    private Node3D _auge;
    private RiderArms _arme;
    private RiderBody _koerper;
    private Camera3D _cam;

    public override async void _Ready()
    {
        string art = System.Environment.GetEnvironmentVariable("LS_FB_ART") ?? "motorrad";
        string aus = System.Environment.GetEnvironmentVariable("LS_FB_AUS") ?? "/tmp/fahrerbild";
        System.IO.Directory.CreateDirectory(aus);
        var def = art switch { "fahrrad" => VehicleDef.Fahrrad, "quad" => VehicleDef.Quad, "gelaendewagen" => VehicleDef.Gelaendewagen, _ => VehicleDef.Motorrad };

        // Abstimm-Hilfe: Sitz-/Augenwerte und Wurzelversatz der Arme per Umgebung überschreiben (nur dieses Werkzeug)
        static float? F(string n) => float.TryParse(System.Environment.GetEnvironmentVariable(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : null;
        if (F("LS_FB_AUGE") is float a) def.Auge = a;
        if (F("LS_FB_AUGEVOR") is float av) def.AugeVor = av;
        if (F("LS_FB_OK_Y") is float oy) def.Oberkoerper.Y = oy;
        if (F("LS_FB_OK_Z") is float oz) def.Oberkoerper.Z = oz;

        // Licht + Boden
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.62f, 0.7f, 0.8f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.55f, 0.55f, 0.6f), AmbientLightEnergy = 0.8f } });
        AddChild(new DirectionalLight3D { Rotation = new Vector3(Mathf.DegToRad(-50f), Mathf.DegToRad(30f), 0f), LightEnergy = 1.2f, ShadowEnabled = true });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(40, 40) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.42f, 0.3f) } });

        _v = Vehicle.Create(def, Vector3.Zero, 0f);
        AddChild(_v);
        _v.SetPhysicsProcess(false); _v.SetProcess(false);
        if (_v.Fahrgestell != null) { _v.Fahrgestell.Freeze = true; _v.Fahrgestell.GlobalTransform = _v.GlobalTransform; }
        _auge = new Node3D { Name = "Auge" };
        AddChild(_auge);
        _arme = new RiderArms { Name = "FahrerArme" };
        _auge.AddChild(_arme);
        if (_v.Def.Sattel != null && System.Environment.GetEnvironmentVariable("LS_FB_KOERPER") != "0") { _koerper = new RiderBody { Name = "Fahrerkoerper", Reichweite = def.Reichweite, Becken = def.Becken }; if (F("LS_FB_REICH") is float rw) _koerper.Reichweite = rw; _v.ModellWurzel.AddChild(_koerper); _arme.MitKoerper = true; }
        _cam = new Camera3D { Fov = 80f, Near = 0.05f, Far = 200f, Current = true };
        AddChild(_cam);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (System.Environment.GetEnvironmentVariable("LS_FB_SUCHE") == "1")
        {
            // alle 24 Achsdrehungen C × 2 Weltdrehungen W: kleinste Handgelenksumme beider Hände bei Lenkung 0
            _v.BildLenkung(0f);
            var fw = -_v.GlobalTransform.Basis.Z; fw.Y = 0; fw = fw.Normalized();
            _auge.GlobalTransform = new Transform3D(Basis.Identity, _v.SeatFoot + Vector3.Up * def.Auge + fw * def.AugeVor);
            var achsen = new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
            var liste = new System.Collections.Generic.List<(float, string)>();
            for (int wi = 0; wi < 2; wi++)
                foreach (var ax in achsen) foreach (var ay in achsen)
                {
                    if (MathF.Abs(ax.Dot(ay)) > 0.5f) continue;
                    var c = new Basis(ax, ay, ax.Cross(ay));
                    RiderArms.Hand7W = wi == 0 ? Basis.Identity : new Basis(Vector3.Up, MathF.PI);
                    RiderArms.Hand7C = c;
                    float e = _arme.Grip(_v.GripL, _v.GripR, _v);
                    liste.Add((_arme.HandgelenkR + _arme.HandgelenkL + e * 1000f, $"W{wi} X{ax} Y{ay}: re {_arme.HandgelenkR:0}° li {_arme.HandgelenkL:0}° Faust {e * 100f:0.0} cm"));
                }
            liste.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            for (int i = 0; i < 6; i++) GD.Print("FAHRERBILD SUCHE " + liste[i].Item2);
            GetTree().Quit(); return;
        }
        string lenkArg = System.Environment.GetEnvironmentVariable("LS_FB_LENK") ?? $"0,{def.LenkMax.ToString(CultureInfo.InvariantCulture)}";
        foreach (var t in lenkArg.Split(','))
        {
            float grad = float.Parse(t, CultureInfo.InvariantCulture);
            float steer = Mathf.DegToRad(grad);
            _v.BildLenkung(steer);
            var fwd = -_v.GlobalTransform.Basis.Z; fwd.Y = 0; fwd = fwd.Normalized();
            var auge = _v.SeatFoot + Vector3.Up * def.Auge + fwd * def.AugeVor;
            _auge.GlobalTransform = new Transform3D(Basis.Identity, auge);
            float err = _arme.Grip(_v.GripL, _v.GripR, _v);
            Koerper(true);
            GD.Print($"FAHRERBILD {art} Lenk {grad:0}°: Faust re {err * 100f:0.0} cm · {_arme.Info}" + (_koerper != null ? $" · Körper: Fuß li {_koerper.FussFehlerL * 100f:0.0} cm re {_koerper.FussFehlerR * 100f:0.0} cm, Schulter {_koerper.SchulterFehler * 100f:0.0} cm, Neigung {Mathf.RadToDeg(_koerper.Neigung):0}°, Auge über Sitzfuß {(_v.GlobalTransform.Basis.Inverse() * (_koerper.AugeWelt - _v.SeatFoot))}, Schultern zum Auge L {(_koerper.SchulterWeltL - _koerper.AugeWelt)} R {(_koerper.SchulterWeltR - _koerper.AugeWelt)}" : ""));
            string n = $"{aus}/{art}_lenk{grad:0}";
            // Ich-Sicht geradeaus (leicht nach unten wie beim Fahren) und steil nach unten
            await Bild(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-12f)), auge), $"{n}_ego.png", 80f);
            await Bild(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-45f)), auge), $"{n}_ego_unten.png", 80f);
            await Bild(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(float.TryParse(System.Environment.GetEnvironmentVariable("LS_FB_STEIL"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var stl) ? stl : -75f)), auge), $"{n}_ego_steil.png", 80f);
            // außen: Seite links, oben, hinten-oben (Arme in der Lage zum Auge prüfen)
            Koerper(false);
            await Bild(Schau(auge + new Vector3(-1.8f, 0.1f, -0.35f), auge + new Vector3(0, -0.25f, -0.35f)), $"{n}_seite.png", 45f);
            await Bild(Schau(auge + new Vector3(0.01f, 1.8f, -0.35f), auge + new Vector3(0, -0.3f, -0.35f)), $"{n}_oben.png", 45f);
            await Bild(Schau(auge + new Vector3(0.6f, 0.5f, 1.2f), auge + new Vector3(0, -0.3f, -0.4f)), $"{n}_hinten.png", 50f);
            // ganzes Fahrzeug mit Füßen (Rasten/Pedale) und gerade von hinten (Armlage links/rechts gleich?)
            await Bild(Schau(auge + new Vector3(-3.4f, -0.5f, -0.3f), auge + new Vector3(0, -1.0f, -0.3f)), $"{n}_ganz.png", 45f);
            await Bild(Schau(auge + new Vector3(0f, 0.25f, 2.4f), auge + new Vector3(0, -0.45f, -0.3f)), $"{n}_hinten_mitte.png", 45f);
            await Bild(Schau(auge + new Vector3(-1.1f, -1.0f, -0.25f), auge + new Vector3(0, -1.35f, -0.1f)), $"{n}_fuss.png", 40f);
            // Nahbilder der Griffe (Lord 17.12. 20:00 „Hände noch nicht 100 % am Lenker“): von vorn-außen und von oben
            foreach (var (g, sx, nm) in new[] { (_v.GripR, 1f, "re"), (_v.GripL, -1f, "li") })
            {
                var gp = g.GlobalPosition;
                await Bild(Schau(gp + new Vector3(sx * 0.22f, 0.12f, -0.30f), gp), $"{n}_hand_{nm}_vorn.png", 35f);
                await Bild(Schau(gp + new Vector3(sx * 0.04f, 0.30f, 0.20f), gp), $"{n}_hand_{nm}_oben.png", 35f);
                await Bild(Schau(gp + new Vector3(0f, 0.02f, -0.35f), gp), $"{n}_hand_{nm}_front.png", 35f);
            }
        }
        GetTree().Quit();
    }

    private void Koerper(bool ego)
    {
        if (_koerper == null) return;
        _koerper.Ego = ego;
        _v.FussZiele(out var fl, out var fr, out var bl, out var br);
        _koerper.Setze(_v.Def.Sattel.Value, fl, fr, bl, br, _v.GriffMitteBild, _v.HatLenkrad ? 0f : _v.Sim.Steer * RiderArms.SchulterMitLenker, false);
        _arme.KoerperSchulter = _koerper.SchulterMitte;
        _arme.Grip(_v.GripL, _v.GripR, _v);
        _koerper.Oberarme(_arme);
    }

    private static Transform3D Schau(Vector3 von, Vector3 nach) => new Transform3D(Basis.Identity, von).LookingAt(nach, Vector3.Up);

    private async System.Threading.Tasks.Task Bild(Transform3D t, string pfad, float fov)
    {
        _cam.GlobalTransform = t; _cam.Fov = fov;
        for (int i = 0; i < 3; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(pfad);
    }
}
