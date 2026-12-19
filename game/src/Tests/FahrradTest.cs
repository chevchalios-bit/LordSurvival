using System;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vehicles;

namespace LordSurvival.Tests;

/// <summary>Prüfungen Fahrrad (Master v19 Kap. 11, 11a, 11h, 11i; Lord 15.12.): Fahrmodell, Teile/Rezept, Speichern, Modellknoten.</summary>
public static partial class TestRunner
{
    private static TwoWheelSim Fahre(DriveInput inp, float sekunden, TwoWheelSim s = null)
    {
        s ??= new TwoWheelSim(VehicleDef.Fahrrad);
        for (int i = 0; i < (int)(sekunden * 120); i++) s.Step(inp, 1f / 120f);
        return s;
    }

    // Master v19 Kap. 11a: „Fahrrad, Motorrad, Pkw und schwere Transporter müssen sich bereits bei Anfahrt, Kurvenfahrt und Bremsen spürbar unterscheiden.“
    private static void FahrradFahrmodell()
    {
        var d = VehicleDef.Fahrrad;
        var gas = new DriveInput { Gas = 1, BlickYaw = float.NaN, Kraft = true };
        // Anfahren: 90 % Reisetempo
        var s = new TwoWheelSim(d); float t90 = -1;
        for (int i = 0; i < 120 * 10; i++) { s.Step(gas, 1f / 120f); if (t90 < 0 && s.Speed >= 0.9f * d.Tempo) t90 = i / 120f; }
        bool reise = MathF.Abs(s.Speed - d.Tempo) < 0.2f && t90 > 1.5f && t90 < 6f;
        // Sprint nur mit Kraft
        var sp = gas; sp.Sprint = true;
        var s2 = Fahre(sp, 10f);
        var noK = sp; noK.Kraft = false;
        var s3 = Fahre(noK, 10f);
        bool sprint = MathF.Abs(s2.Speed - d.TempoSprint) < 0.3f && s2.Sprinting && !s3.Sprinting && MathF.Abs(s3.Speed - d.Tempo) < 0.3f;
        // Bremsweg aus Reisetempo (Bremse voll): Bremsen ≈ 6,5 m/s² → ~2,8 m
        var br = new DriveInput { Gas = -1, BlickYaw = float.NaN };
        float weg = 0; var sb = Fahre(gas, 10f); int n = 0;
        while (sb.Speed > 0.01f && n++ < 2000) { weg += sb.Speed / 120f; sb.Step(br, 1f / 120f); }
        bool brems = weg > 1.5f && weg < 4.5f && MathF.Abs(sb.Speed) < 0.02f;
        // Rollen ohne Treten: langsamer, Kurbel steht (Freilauf), Rad dreht
        var sr = Fahre(gas, 6f); float c0 = sr.CrankAngle, w0 = sr.WheelAngle, v0 = sr.Speed;
        Fahre(new DriveInput { BlickYaw = float.NaN }, 1f, sr);
        bool frei = sr.CrankAngle == c0 && sr.WheelAngle != w0 && sr.Speed < v0 && sr.Speed > v0 - 1f;
        // Rad rollt ohne Schlupf: Raddrehung × Radius = Weg (1 s bei konstantem Tempo, Winkel ohne Umbruch messen)
        var sk = Fahre(gas, 8f); float wa = 0, dist = 0;
        for (int i = 0; i < 120; i++) { float a0 = sk.WheelAngle; sk.Step(gas, 1f / 120f); wa += Mathf.Wrap(sk.WheelAngle - a0, -Mathf.Pi, Mathf.Pi); dist += sk.Speed / 120f; }
        bool roll = MathF.Abs(wa * d.Radradius - dist) < 0.01f;
        // Kurve links: Gier positiv (Godot), Neigung nach links (negativ), Radius plausibel (≥ 2 m bei Reisetempo)
        var sl = Fahre(gas, 6f); var links = gas; links.Lenken = -1;
        float y0 = sl.Yaw; Fahre(links, 1f, sl);
        float rate = Mathf.Wrap(sl.Yaw - y0, -Mathf.Pi, Mathf.Pi);
        float radius = sl.Speed / MathF.Max(1e-3f, MathF.Abs(rate));
        bool kurve = rate > 0 && sl.Lean < -0.05f && radius > 2f && radius < 25f;
        // Blicklenkung: folgt einer Blickrichtung 90° rechts innerhalb 3 s
        var sv = Fahre(gas, 6f); var blick = gas; blick.BlickYaw = sv.Yaw - MathF.PI / 2f;
        Fahre(blick, 3f, sv);
        bool folgt = MathF.Abs(Mathf.Wrap(blick.BlickYaw - sv.Yaw, -Mathf.Pi, Mathf.Pi)) < Mathf.DegToRad(8f);
        // Hang 10 % bergauf: langsamer als in der Ebene; ohne Treten rollt es zurück
        var berg = gas; berg.Steigung = 0.1f;
        var sh = Fahre(berg, 10f);
        var rueck = new DriveInput { BlickYaw = float.NaN, Steigung = 0.1f };
        var sz = Fahre(rueck, 2f, new TwoWheelSim(d));
        bool hang = sh.Speed < d.Tempo * 0.8f && sh.Speed > d.Tempo * 0.5f && sz.Speed < -0.5f;
        // Rückwärts nur schieben
        var sr2 = Fahre(new DriveInput { Gas = -1, BlickYaw = float.NaN }, 3f);
        bool zurueck = sr2.Speed < -0.5f && sr2.Speed >= -d.TempoRueck - 1e-3f;
        // keine Speicherbelegung im Takt
        long a0b = GC.GetAllocatedBytesForCurrentThread();
        Fahre(links, 2f, sl);
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0b;
        Check("Fahrrad: Fahrmodell (Anfahren, Sprint, Bremsen, Freilauf, Kurve, Blicklenkung, Hang, rückwärts, 0 B)",
            reise && sprint && brems && frei && roll && kurve && folgt && hang && zurueck && alloc == 0,
            $"90 % nach {t90:0.0} s, Reise {s.Speed * 3.6f:0} km/h, Sprint {s2.Speed * 3.6f:0} km/h (ohne Kraft {s3.Speed * 3.6f:0}), Bremsweg {weg:0.0} m, Freilauf {frei}, Rollen {roll}, Kurve Radius {radius:0.0} m Neigung {Mathf.RadToDeg(sl.Lean):0}°, Blick {folgt}, Hang {sh.Speed * 3.6f:0} km/h/zurück {sz.Speed:0.0} m/s, rückwärts {sr2.Speed:0.0} m/s, Belegung {alloc} B");
    }

    // Master v19 Kap. 11i: „Beim Fahrrad entfallen die Motorteile. Dort zählen Rahmen, Kette, Reifen, Bremsen und Lenker.“
    private static void FahrradTeileUndRezept()
    {
        var d = VehicleDef.Fahrrad;
        bool pflicht = d.Pflichtteile.OrderBy(x => x).SequenceEqual(new[] { "bremsen", "kette", "lenker", "rahmen", "reifen" }) && !d.Treibstoff && d.Klasse == VehicleClass.Fahrrad;
        var r = Craft.All.FirstOrDefault(x => x.Out.id == "fahrrad");
        bool rezept = r != null && r.Station == StationKind.Werkbank && r.In.Any(x => x.id == "fahrradrad" && x.n == 2) && r.In.Any(x => x.id == "fahrradrahmen") && r.In.Any(x => x.id == "fahrradlenker") && r.In.Any(x => x.id == "fahrradkette");
        var teile = new[] { "fahrrad", "fahrradrahmen", "fahrradlenker", "fahrradrad", "fahrradkette" };
        bool defs = teile.All(i => Inventory.Defs.ContainsKey(i) && LordSurvival.World.Trade.Value.ContainsKey(i)) && teile.Skip(1).All(i => Craft.All.Any(x => x.Out.id == i));
        bool nutzbar = Player.Usable.Contains("fahrrad");
        // Fahrzeug ohne Kette fährt nicht, mit allen Teilen schon
        var v = new Vehicle(); v.Init(d);
        bool alle = v.Fahrbereit; v.Teile.Remove("kette"); bool ohne = !v.Fahrbereit && v.FehlendeTeile() == "kette";
        v.Teile.Add("kette"); v.Zustand = 0; bool kaputt = !v.Fahrbereit; v.Free();
        Check("Fahrrad: Pflichtteile, Rezept, Gegenstände, Fahrbereitschaft", pflicht && rezept && defs && nutzbar && alle && ohne && kaputt,
            $"Pflichtteile {pflicht}, Rezept {rezept}, Gegenstände/Werte {defs}, Gürtel {nutzbar}, fahrbereit {alle}, ohne Kette gesperrt {ohne}, kaputt gesperrt {kaputt}");
    }

    // Master v19 Kap. 11: „Begleiter und tragbare Fahrzeuge separat persistieren.“
    private static void FahrradSpeichernUndModell()
    {
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var sd = new LordSurvival.Save.SaveData();
        sd.Vehicles.Add(new VehicleState { Def = "fahrrad", X = 1, Y = 2, Z = 3, Yaw = 0.5f, Zustand = 321, Teile = new() { "rahmen", "lenker" } });
        var b = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>(System.Text.Json.JsonSerializer.Serialize(sd, o), o);
        var alt = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>("{\"Seed\":\"x\"}", o);
        bool save = b.Vehicles.Count == 1 && b.Vehicles[0].Zustand == 321 && b.Vehicles[0].Teile.Count == 2 && b.Vehicles[0].Yaw == 0.5f && alt.Vehicles != null && alt.Vehicles.Count == 0;
        // Modell: alle Teile, die der Code bewegt, sind als Knoten da (glb, sonst Ersatzform)
        var names = new[] { "Vorderrad", "Hinterrad", "Lenkung", "Kurbel", "Pedal_L", "Pedal_R", "Staender", "Griff_L", "Griff_R" };
        bool glb = ResourceLoader.Exists(VehicleDef.Fahrrad.Modell);
        Node3D m = glb ? GD.Load<PackedScene>(VehicleDef.Fahrrad.Modell).Instantiate<Node3D>() : Vehicle.Ersatzmodell();
        var fehlt = names.Where(n => m.FindChild(n, true, false) == null).ToList();
        // Vorderrad dreht mit der Lenkung (Kind der Lenkung), Griffe ebenso
        var lenk = m.FindChild("Lenkung", true, false);
        bool kette = lenk != null && lenk.FindChild("Vorderrad", true, false) != null && lenk.FindChild("Griff_L", true, false) != null;
        m.Free();
        Check("Fahrrad: Speichern/alte Stände, Modellteile", save && fehlt.Count == 0 && kette,
            $"Speichern {save}, Modell {(glb ? "glb" : "Ersatzform")}, fehlende Knoten {(fehlt.Count == 0 ? "keine" : string.Join(",", fehlt))}, Lenkung trägt Vorderrad/Griffe {kette}");
    }
}
