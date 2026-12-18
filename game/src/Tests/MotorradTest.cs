using System;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vehicles;

namespace LordSurvival.Tests;

/// <summary>Prüfungen Motorrad (Lord 15.12. „am Motorrad weiter“; Master v19 Kap. 11, 11a, 11h, 11i): Fahrwerte gegen Fahrrad,
/// Benzin (Verbrauch, Tanken, Speichern), Teile/Rezept, Modellknoten.</summary>
public static partial class TestRunner
{
    // Master v19 Kap. 11a: „Fahrrad, Motorrad, Pkw und schwere Transporter müssen sich bereits bei Anfahrt, Kurvenfahrt und Bremsen spürbar unterscheiden.“
    // Kap. 11h: „Motorrad: schnell und wendig, wenig Stauraum, verlangt Balance.“
    private static void MotorradFahrwerte()
    {
        var m = VehicleDef.Motorrad; var f = VehicleDef.Fahrrad;
        var gas = new DriveInput { Gas = 1, BlickYaw = float.NaN, Kraft = true };
        float Bis(VehicleDef d, float ziel) { var s = new TwoWheelSim(d); for (int i = 0; i < 120 * 20; i++) { s.Step(gas, 1f / 120f); if (s.Speed >= ziel) return i / 120f; } return 99f; }
        float tm = Bis(m, 5.5f), tf = Bis(f, 5.5f);   // 0 → 20 km/h
        var sm = Fahre(gas, 12f, new TwoWheelSim(m));
        var voll = gas; voll.Sprint = true;
        var sv = Fahre(voll, 12f, new TwoWheelSim(m));
        bool tempo = MathF.Abs(sm.Speed - m.Tempo) < 0.3f && MathF.Abs(sv.Speed - m.TempoSprint) < 0.4f && m.TempoSprint > f.TempoSprint * 1.5f;
        bool anfahrt = tm < tf * 0.8f;
        // Bremsweg aus 30 km/h: Motorrad kürzer als Fahrrad
        float Weg(VehicleDef d) { var s = new TwoWheelSim(d) { Speed = 30f / 3.6f }; var br = new DriveInput { Gas = -1, BlickYaw = float.NaN }; float w = 0; int n = 0; while (s.Speed > 0.01f && n++ < 4000) { w += s.Speed / 120f; s.Step(br, 1f / 120f); } return w; }
        float wm = Weg(m), wf = Weg(f);
        bool brems = wm < wf && wm > 2f && wm < 8f;
        // Kurve bei Reisetempo: stärkere Schräglage als das Fahrrad (Balance)
        var links = gas; links.Lenken = -1; Fahre(links, 1.5f, sm);
        bool lean = sm.Lean < -Mathf.DegToRad(15f) && MathF.Abs(sm.Lean) <= Mathf.DegToRad(m.NeigungMax) + 1e-3f && sm.CrankAngle == 0f;
        bool klasse = m.Klasse == VehicleClass.Motorrad && m.Treibstoff && m.Stauraum < f.Stauraum + 1 && m.Laerm > f.LaermSprint && m.MasseKg > 100f;
        Check("Motorrad: Fahrwerte gegen Fahrrad (Anfahrt, Tempo, Bremsen, Schräglage, Lärm)", tempo && anfahrt && brems && lean && klasse,
            $"0→20 km/h {tm:0.0} s (Fahrrad {tf:0.0} s), Reise {sm.Speed * 3.6f:0} km/h, Vollgas {sv.Speed * 3.6f:0} km/h, Bremsweg aus 30 km/h {wm:0.0} m (Fahrrad {wf:0.0} m), Schräglage {Mathf.RadToDeg(sm.Lean):0}°, Klasse {klasse}");
    }

    // Master v19 Kap. 11i: „Motor, Batterie, Getriebe, Zündung …, Reifen, Bremsen, Lenkung, Tank mit Treibstoff und Kühler.“
    private static void MotorradBenzinUndTeile()
    {
        var d = VehicleDef.Motorrad;
        var v = new Vehicle(); v.Init(d);
        // Verbrauch: 3,5 L/100 km bei Reisefahrt → bei 9 m/s über 100 km
        float l100 = v.Verbrauch(d.Tempo, 1f, false) * (100000f / d.Tempo);
        bool verbrauch = MathF.Abs(l100 - d.Verbrauch) < 0.01f && v.Verbrauch(d.TempoSprint, 1f, true) > v.Verbrauch(d.TempoSprint, 1f, false) && v.Verbrauch(5f, 0f, false) == 0f;
        // Tanken: nur bis voll, Rest bleibt im Gepäck
        var inv = new Inventory(); inv.Add("benzin", 20);
        v.Benzin = 2f; int got = v.Tanken(inv);
        bool tanken = got == 10 && MathF.Abs(v.Benzin - d.TankLiter) < 1e-3f && inv.Count("benzin") == 10;
        var f = new Vehicle(); f.Init(VehicleDef.Fahrrad); bool fahrradOhne = f.Tanken(inv) == 0 && f.Benzin == 0f && !f.Motor; f.Free();
        // Pflichtteile, fehlende Batterie sperrt
        bool pflicht = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" }.All(d.Pflichtteile.Contains) && v.Fahrbereit;
        v.Teile.Remove("batterie"); bool ohneBat = !v.Fahrbereit && v.FehlendeTeile() == "batterie" && Vehicle.Teil("batterie") == "die Batterie"; v.Free();
        // Rezept, Gegenstände, Handelswerte, Gürtel
        var r = Craft.All.FirstOrDefault(x => x.Out.id == "motorrad");
        bool rezept = r != null && r.Station == StationKind.Werkbank && r.In.Any(x => x.id == "motorradrad" && x.n == 2) && r.In.Any(x => x.id == "motorradmotor") && r.In.Any(x => x.id == "batterie");
        var teile = new[] { "motorrad", "motorradrahmen", "motorradlenker", "motorradrad", "motorradmotor", "batterie", "benzin" };
        bool defs = teile.All(i => Inventory.Defs.ContainsKey(i) && LordSurvival.World.Trade.Value.ContainsKey(i)) && teile.Skip(1).All(i => Craft.All.Any(x => x.Out.id == i));
        bool nutzbar = Player.Usable.Contains("motorrad") && VehicleDef.All.ContainsKey("motorrad");
        // Speichern: Benzin bleibt, alte Stände (ohne Wert) → −1
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var sd = new LordSurvival.Save.SaveData();
        sd.Vehicles.Add(new VehicleState { Def = "motorrad", Benzin = 7.25f });
        var b = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>(System.Text.Json.JsonSerializer.Serialize(sd, o), o);
        var alt = System.Text.Json.JsonSerializer.Deserialize<VehicleState>("{\"Def\":\"fahrrad\"}", o);
        bool save = b.Vehicles[0].Benzin == 7.25f && alt.Benzin < 0f;
        Check("Motorrad: Benzin (Verbrauch, Tanken), Pflichtteile, Rezept, Speichern", verbrauch && tanken && fahrradOhne && pflicht && ohneBat && rezept && defs && nutzbar && save,
            $"{l100:0.00} L/100 km, Tanken {got} L (Rest {inv.Count("benzin")}), Fahrrad ohne Tank {fahrradOhne}, Pflichtteile {pflicht}, ohne Batterie gesperrt {ohneBat}, Rezept {rezept}, Gegenstände/Werte {defs}, Gürtel {nutzbar}, Speichern {save}");
    }

    // Master v19 Kap. 11 („Einsteigen, Sitzen, Steuerung …“): Modell mit beweglichen Teilen; Lenkung trägt Vorderrad und Griffe.
    // Lord 15.12.: „beide bitte als jeweils eigenen Aufkleber erstellen, den man herstellen und ins Motorrad einbauen kann“ (Master v19 Kap. 11i Teile/Ausbau)
    private static void MotorradAufkleber()
    {
        var d = VehicleDef.Motorrad; var ids = new[] { "aufkleber_rabe", "aufkleber_rabenmark" };
        bool defs = ids.All(i => Inventory.Defs.ContainsKey(i) && Player.Usable.Contains(i) && LordSurvival.World.Trade.Value.ContainsKey(i)
            && Craft.All.Any(r => r.Out.id == i && r.Station == StationKind.Werkbank) && d.Aufkleber.TryGetValue(i, out var p) && ResourceLoader.Exists(p));
        var v = new Vehicle(); v.Init(d); v._Ready();
        string ohne = v.TankAlbedo();
        bool rabe = v.SetzeAufkleber("aufkleber_rabe") && v.TankAlbedo() == d.Aufkleber["aufkleber_rabe"];
        bool mark = v.SetzeAufkleber("aufkleber_rabenmark") && v.TankAlbedo() == d.Aufkleber["aufkleber_rabenmark"];
        // zweites Motorrad teilt das Material (kein Kopieren je Fahrzeug)
        var w = new Vehicle(); w.Init(d); w.SetzeAufkleber("aufkleber_rabenmark"); w._Ready(); bool spaet = w.TankAlbedo() == d.Aufkleber["aufkleber_rabenmark"]; w.Free();
        bool ab = v.SetzeAufkleber(null) && v.TankAlbedo() == ohne && ohne != null && ohne.Contains(d.AufkleberZiel);
        var f = new Vehicle(); f.Init(VehicleDef.Fahrrad); bool fahrradNein = !f.SetzeAufkleber("aufkleber_rabe") && f.Aufkleber == null; f.Free();
        v.Free();
        var st = new VehicleState { Aufkleber = "aufkleber_rabe" };
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var j = System.Text.Json.JsonSerializer.Deserialize<VehicleState>(System.Text.Json.JsonSerializer.Serialize(st, o), o);
        bool save = j?.Aufkleber == "aufkleber_rabe";
        Check("Motorrad: Tank-Aufkleber Rabe/Rabenmark (Herstellen, Anbringen, Wechseln, Speichern)", defs && rabe && mark && spaet && ab && fahrradNein && save,
            $"Gegenstände/Rezepte/Texturen {defs}, Rabe {rabe}, Rabenmark {mark}, nach Laden {spaet}, ab {ab} ({ohne}), Fahrrad lehnt ab {fahrradNein}, Speichern {save}");
    }

    private static void MotorradModell()
    {
        var d = VehicleDef.Motorrad;
        bool glb = ResourceLoader.Exists(d.Modell);
        if (!glb) { Check("Motorrad: Modellteile", false, $"Modell fehlt: {d.Modell}"); return; }
        var m = GD.Load<PackedScene>(d.Modell).Instantiate<Node3D>();
        var names = new[] { "Vorderrad", "Hinterrad", "Lenkung", "Griff_L", "Griff_R" };
        var fehlt = names.Where(n => m.FindChild(n, true, false) == null).ToList();
        var lenk = m.FindChild("Lenkung", true, false) as Node3D;
        bool kette = lenk != null && lenk.FindChild("Vorderrad", true, false) != null && lenk.FindChild("Griff_L", true, false) != null;
        // Maße: Radstand und Radradius passen zur Definition (± 3 cm), Lenkachse nach hinten geneigt (15–35°)
        Vector3 P(string n) { var x = (Node3D)m.FindChild(n, true, false); var t = x.Transform; for (var p = x.GetParent() as Node3D; p != null && p != m; p = p.GetParent() as Node3D) t = p.Transform * t; return t.Origin; }
        float rs = fehlt.Count == 0 ? P("Vorderrad").DistanceTo(P("Hinterrad")) : 0f;
        float rr = fehlt.Count == 0 ? P("Vorderrad").Y : 0f;
        float rake = 0f;
        if (lenk != null) { var t = lenk.Transform; for (var p = lenk.GetParent() as Node3D; p != null && p != m; p = p.GetParent() as Node3D) t = p.Transform * t; var ax = t.Basis.Y.Normalized(); rake = Mathf.RadToDeg(MathF.Atan2(MathF.Abs(ax.Z), ax.Y)); }
        bool mass = MathF.Abs(rs - d.Radstand) < 0.03f && MathF.Abs(rr - d.Radradius) < 0.03f && rake > 15f && rake < 35f;
        bool vorn = fehlt.Count == 0 && P("Vorderrad").Z < P("Hinterrad").Z;   // Godot: vorn = −Z
        m.Free();
        Check("Motorrad: Modellteile, Maße, Lenkachse", fehlt.Count == 0 && kette && mass && vorn,
            $"fehlende Knoten {(fehlt.Count == 0 ? "keine" : string.Join(",", fehlt))}, Lenkung trägt Vorderrad/Griffe {kette}, Radstand {rs:0.000} m, Radradius {rr:0.000} m, Lenkkopf {rake:0}°, vorn −Z {vorn}");
    }

    // Code-QS 15.12. P1: Verdrahtung über den echten Spielpfad in der Suite (Gürtel → OnPlace, E über Eingabe → BeginSearch/VehicleBegin,
    // VehicleFrame im _Process, Player.Riding/RideStep, Arme, Absteigen, Speichern/Laden, Aufheben durch Halten). Startet die Motorradprobe
    // als eigenen Godot-Lauf (headless, Testwelt LORD-16, neuer Weltordner, kein bestehender Spielstand wird berührt) und wertet ihr Ergebnis aus.
    // Rot, sobald eine Verdrahtung fehlt. Master v19 Kap. 11: „… mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand …“.
    private static void FahrzeugVerdrahtung() { FahrzeugVerdrahtung("fahrrad", "Fahrradprobe"); FahrzeugVerdrahtung("motorrad", "Motorradprobe"); FahrzeugVerdrahtung("quad", "Quadprobe"); FahrzeugVerdrahtung("gelaendewagen", "Geländewagenprobe"); }

    private static void FahrzeugVerdrahtung(string id, string probe)
    {
        var exe = OS.GetExecutablePath();
        var res = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
        string oldXdg = OS.GetEnvironment("XDG_DATA_HOME");
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_fahrzeugprobe");
        if (OS.GetName() == "Linux") OS.SetEnvironment("XDG_DATA_HOME", tmp);
        var outp = new Godot.Collections.Array();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int code = OS.Execute(exe, new[] { "--headless", "--path", res, "--", $"--{id}probe" }, outp, true);
        if (OS.GetName() == "Linux") { if (string.IsNullOrEmpty(oldXdg)) OS.UnsetEnvironment("XDG_DATA_HOME"); else OS.SetEnvironment("XDG_DATA_HOME", oldXdg); }
        var text = string.Join("\n", outp.Select(x => x.AsString()));
        var lines = text.Split('\n').Where(l => l.Contains("FAHRRADPROBE ")).Select(l => l[(l.IndexOf("FAHRRADPROBE ") + 13)..].Trim()).ToList();
        var fehler = lines.Where(l => l.Contains("FEHLER")).ToList();
        var pflicht = new System.Collections.Generic.List<string> { "Aufstellen: ok", "Blick auf Fahrzeug: ok", "Aufsteigen (E über Eingabe): ok", "Sitz:", "Absteigen: ok", "Speichern/Laden:", "Aufheben: ok", "ERGEBNIS: alles bestanden" };
        pflicht.AddRange(new[] { "Kurve links:", "Blick dreht in der Kurve mit", "Bremsen:", "Arme: rechte Hand", "Waffe beim Fahren weggesteckt: ok", "Blick beim Aufsteigen:", "Hände am Griff", "Bodenkontakt (abgestellt):", "Bodenkontakt (Fahrt):", "Tacho blass, wenn die rechte Hand darunter liegt", "Tacho bei Lenkeinschlag:" });
        if (VehicleDef.All[id].Sattel != null) { pflicht.Add("Körper:"); pflicht.Add("Körper in Fahrt/Kurve"); pflicht.Add("Schultern bei Lenkeinschlag"); pflicht.AddRange(new[] { "Klingel/Hupe (Taste X)", "Licht (Taste F)", "Springen (Leertaste in Fahrt)", "Gepäck (Taste Tab)" }); }   // Lord 17.12.: Körper mit Beinen auf Zweirädern
        if (VehicleDef.All[id].Raeder == 4) pflicht.AddRange(new[] { "Federung in Ruhe:", "Schlamm:", "Eingraben:" });
        var fehlt = pflicht.Where(p => !lines.Any(l => l.StartsWith(p))).ToList();
        Check($"Fahrzeuge: Verdrahtung im echten Spiel – {VehicleDef.All[id].Name} (Gürtel, E auf/ab/halten, Fahren, Sitz, Arme, Speichern, Aufheben)", code == 0 && fehler.Count == 0 && fehlt.Count == 0,
            $"{probe} Exit {code} in {sw.Elapsed.TotalSeconds:0} s, {lines.Count} Zeilen" + (fehler.Count > 0 ? "; " + string.Join("; ", fehler.Take(3)).Replace("|", "/") : "") + (fehlt.Count > 0 ? "; fehlt: " + string.Join(", ", fehlt) : ""));
    }
}
