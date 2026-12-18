using System;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vehicles;
using LordSurvival.UI;

namespace LordSurvival.Tests;

/// <summary>Zubehör Fahrrad/Motorrad wie beim 7-Days-Fahrrad (Lord 17.12. „Ja unbedingt“, „Eine Klingel“, „Und Licht“,
/// „Stauraum nach Undead Legacy, wegen Gewicht“). Master v19 Kap. 11: „Fahrrad … mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch,
/// Verbrauch, Zustand, Stauraum …“; Kap. 11a „nachvollziehbare … Federungsgeräusche“.</summary>
public static partial class TestRunner
{
    // Ober-QS 18.12.: Beta 0.43.1 nur Motorrad + Quad; Fahrrad und Geländewagen samt Teilen werden nicht angeboten (0.43.2), Rezepte bleiben erhalten.
    private static void FahrzeugeBeta0431()
    {
        string[] aus = { "fahrrad", "fahrradrahmen", "fahrradlenker", "fahrradrad", "fahrradkette", "gelaendewagen", "fahrgestell_4x4", "autozubehoer", "autorad", "automotor", "motorrad", "motorradrahmen", "motorradlenker", "motorradrad", "motorradmotor", "aufkleber_rabe", "aufkleber_rabenmark" };
        string[] an = { "quad", "quadrahmen", "quadrad" };
        bool alle = System.Environment.GetEnvironmentVariable("LS_ALLE_FAHRZEUGE") == "1";
        // über die Methoden, die die Fenster wirklich aufrufen (CraftWindow.Rezepte, Main.StationsRezepte), jeder Weg einzeln (Code-QS 18.12., Gegenprobe B)
        var arten = Enum.GetValues<StationKind>();
        var wege = new (string name, System.Collections.Generic.HashSet<string> ids)[]
        {
            ("Handfenster", CraftWindow.Rezepte(true, StationKind.Werkbank).Select(r => r.Id).ToHashSet()),
            ("Stationsfenster", arten.SelectMany(k => CraftWindow.Rezepte(false, k)).Select(r => r.Id).ToHashSet()),
            ("Stationsdialog", arten.SelectMany(k => LordSurvival.Main.StationsRezepte(k)).Select(r => r.Id).ToHashSet()),
        };
        var fehltAus = wege.SelectMany(w => aus.Where(i => w.ids.Contains(i) && !alle).Select(i => $"{w.name}:{i}")).ToList();
        var fehltAn = wege.Skip(1).SelectMany(w => an.Where(i => !w.ids.Contains(i)).Select(i => $"{w.name}:{i}")).ToList();
        bool vorhanden = aus.All(i => Craft.All.Any(r => r.Id == i));
        bool fundrad = Craft.FundradAktiv == alle;
        Check("Fahrzeuge: Beta 0.43.1 bietet nur das Quad an (Fahrrad/Geländewagen/Motorrad in 0.43.2, Rezepte bleiben)", fehltAus.Count == 0 && fehltAn.Count == 0 && vorhanden && fundrad,
            $"ausgeblendet falsch: {(fehltAus.Count == 0 ? "keine" : string.Join(",", fehltAus))}, Quad fehlt: {(fehltAn.Count == 0 ? "keine" : string.Join(",", fehltAn))}, Rezepte vorhanden {vorhanden}, Fundrad am Start {Craft.FundradAktiv}, LS_ALLE_FAHRZEUGE {alle}");
    }

    private static void FahrzeugZubehoer()
    {
        var f = VehicleDef.Fahrrad; var m = VehicleDef.Motorrad;
        // Zahlen aus 7 Days (vehicles.xml hopForce, Prefab-Scheinwerfer Spot 35 m / 52°)
        bool zahlen = f.SprungKraft == 4f && MathF.Abs(f.SprungPause - 0.05f) < 1e-4f && m.SprungKraft == 1f && MathF.Abs(m.SprungPause - 0.8f) < 1e-4f
            && f.LichtReichweite == 35f && f.LichtKegel == 52f && m.LichtReichweite == 35f && f.LenkMax == 28f && f.LenkRate == 130f && m.LenkRate == 130f;
        bool klaenge = new[] { "fahrrad_klingel", "motorrad_hupe", "auto_hupe", "fahrzeug_federung" }.All(k => ResourceLoader.Exists($"res://assets/sounds/fahrzeuge/{k}_01.ogg"))
            && f.Signal == "fahrrad_klingel" && m.Signal == "motorrad_hupe" && m.SignalLaerm > f.SignalLaerm && f.SignalLaerm > 0f;
        bool anbau = f.Anbau.Concat(m.Anbau).All(p => ResourceLoader.Exists(p));
        // Gepäck: Masse bremst (UL-Prinzip), über der Traglast weniger Höchsttempo
        float leer = Vehicle.Lastfaktor(f, 0f), voll = Vehicle.Lastfaktor(f, f.Zuladung);
        bool last = leer == 1f && voll < 0.85f && voll > 0.6f && Vehicle.TempoFaktor(f, f.Zuladung) == 1f
            && MathF.Abs(Vehicle.TempoFaktor(f, f.Zuladung * 1.5f) - 0.5f) < 1e-4f && Vehicle.TempoFaktor(f, f.Zuladung * 3f) == 0.5f;
        var gas = new DriveInput { Gas = 1, BlickYaw = float.NaN, Kraft = true };
        var s0 = new TwoWheelSim(f); var s1 = new TwoWheelSim(f) { Lastfaktor = voll };
        var s2 = new TwoWheelSim(f) { TempoFaktor = 0.5f };
        float t0 = 99, t1 = 99;
        for (int i = 0; i < 120 * 15; i++) { s0.Step(gas, 1f / 120f); s1.Step(gas, 1f / 120f); s2.Step(gas, 1f / 120f); if (t0 == 99 && s0.Speed > 4f) t0 = i / 120f; if (t1 == 99 && s1.Speed > 4f) t1 = i / 120f; }
        bool fahr = t1 > t0 * 1.1f && s2.Speed < f.Tempo * 0.55f && s2.Speed > f.Tempo * 0.4f;
        // Fahrzeug: Gepäck, Licht, Signal mit Lärm
        var v = new Vehicle(); v.Init(f); v._Ready();
        Vector3 laermAn = Vector3.Zero; float laermR = 0f; v.Laerm = (p, r) => { laermAn = p; laermR = r; };
        bool gep = v.Gepaeck != null && v.Gepaeck.Capacity == f.Zuladung;
        bool licht = !v.Licht && v.SetzeLicht(true) && v.Licht && v.FindChild("Scheinwerfer", true, false) is SpotLight3D sp && sp.Visible && sp.SpotRange == 35f
            && MathF.Abs(sp.SpotAngle - 26f) < 1e-3f && v.FindChild("Ruecklicht", true, false) is OmniLight3D rl && rl.Visible && v.SetzeLicht(false) && !sp.Visible;
        bool signal = v.Signal() && laermR == f.SignalLaerm && v.Signale == 1 && !v.Signal();   // zweites sofort gesperrt (4×/s)
        v.Gepaeck?.Add("benzin", 4);
        var st = new VehicleState { Licht = true, Gepaeck = new(v.Gepaeck.Items), GepaeckHaltbar = v.Gepaeck.ExportDurables() };
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var j = System.Text.Json.JsonSerializer.Deserialize<VehicleState>(System.Text.Json.JsonSerializer.Serialize(st, o), o);
        bool save = j != null && j.Licht && j.Gepaeck?["benzin"] == 4;
        v.Free();
        // Quad und Geländewagen (Lord 17.12. 21:16): zwei Scheinwerfer, zwei Rücklichter, Hupe mit Lärm, Gepäck mit Traglast
        bool vierrad = true;
        foreach (var d4 in new[] { VehicleDef.Quad, VehicleDef.Gelaendewagen })
        {
            var q = new Vehicle(); q.Init(d4); q._Ready();
            float r4 = 0f; q.Laerm = (p, r) => r4 = r;
            vierrad &= q.SetzeLicht(true) && q.FindChild("Scheinwerfer2", true, false) is SpotLight3D sw2 && sw2.Visible && q.FindChild("Ruecklicht2", true, false) is OmniLight3D rl2 && rl2.Visible
                && q.Signal() && r4 == d4.SignalLaerm && r4 > 0f && q.Gepaeck != null && q.Gepaeck.Capacity == d4.Zuladung && d4.Zuladung > 0f
                && VierradPhysik.Antrieb(d4, 1f, d4.Tempo * 0.6f, false, Vehicle.TempoFaktor(d4, d4.Zuladung * 1.5f)) == 0f && VierradPhysik.Antrieb(d4, 1f, d4.Tempo * 0.4f, false, 1f) > 0f;
            q.Free();
        }
        bool quadOhne = vierrad;
        Check("Fahrzeuge: Zubehör wie 7-Days-Fahrrad (Klingel/Hupe mit Lärm, Springen, Federklang, Licht, Gepäck mit Gewicht, Speichern)",
            zahlen && klaenge && anbau && last && fahr && gep && licht && signal && save && quadOhne,
            $"7-Days-Zahlen {zahlen}, Klänge {klaenge}, Anbauteile {anbau}, Lastfaktor voll {voll:0.00}, Anfahrt 0→4 m/s leer {t0:0.00} s / voll {t1:0.00} s, überladen {s2.Speed * 3.6f:0} km/h, Gepäck {gep}, Licht {licht}, Klingel {signal} ({laermR:0} m), Speichern {save}, Quad/Geländewagen Licht+Hupe+Gepäck {quadOhne}");
    }
}
