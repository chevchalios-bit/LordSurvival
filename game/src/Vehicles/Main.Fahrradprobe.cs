using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Vehicles;

namespace LordSurvival;

/// <summary>
/// Fahrradprobe (Master v19 Kap. 11a Probe: „Beschleunigung, Wendekreis, Bremsweg, Steigung … protokollieren“): startet die Testwelt,
/// stellt ein Rad auf, steigt auf, fährt eine feste Abfolge (Anfahren, Sprint, Kurve links/rechts, Bremsen, Rückwärts, Hang),
/// prüft Absteigen/Aufheben/Aufstellen/Speichern und schreibt Messwerte und Bilder (Ich-Sicht und Außenansicht) nach
/// tests/results/fahrrad/. Aufruf: Godot --path game -- --fahrradprobe [--sekunden-bild]. Beendet sich selbst (Code 1 bei FEHLER).
/// </summary>
public partial class Main
{
    /// <summary>Gierwinkel des Blicks relativ zur Fahrzeug-Längsachse.</summary>
    private float FpBlickVersatz(Vehicles.Vehicle v)
    {
        var b = v.GlobalTransform.Basis; float fy = MathF.Atan2(b.Z.X, b.Z.Z);
        return Mathf.AngleDifference(fy, _player.Yaw);
    }

    private readonly StringBuilder _fp = new();
    private int _fpFails;
    private string _fpDir;
    private string _fpId = "fahrrad";
    private FahrHandMesser _fpMesser;

    /// <summary>Räder gegen Gelände (Lord 17.12.: „Fahrrad steckt in der Erde“): Radnabe − Radius je Rad minus Geländehöhe darunter, in cm (negativ = im Boden).</summary>
    private string FpBodenkontakt(Vehicle v, out float schlimmst)
    {
        schlimmst = float.PositiveInfinity;
        var sb = new System.Text.StringBuilder();
        var space = v.GetWorld3D().DirectSpaceState;
        foreach (var name in new[] { "Vorderrad", "Hinterrad", "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR" })
        {
            if (v.FindChild(name, true, false) is not Node3D rad) continue;
            // Radnabe minus Radius (Netz-Hüllquader dreht mit und taugt nicht als Unterkante)
            Vector3 punkt = rad.GlobalPosition; float unten = punkt.Y - v.Def.Radradius;
            if (!float.IsFinite(unten)) continue;
            var q = PhysicsRayQueryParameters3D.Create(punkt + Vector3.Up * 2f, punkt + Vector3.Down * 3f);
            q.Exclude = new Godot.Collections.Array<Rid> { v.GetRid(), v.Koerper.GetRid(), _player.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) continue;
            float d = (unten - ((Vector3)hit["position"]).Y) * 100f;
            schlimmst = MathF.Min(schlimmst, d);
            sb.Append($"{name} {d:0.0} cm "); if (System.Environment.GetEnvironmentVariable("LS_FP_DBG") == "1") GD.Print($"DBG {name} trifft {hit["collider"]} bei {(Vector3)hit["position"]}");
        }
        return sb.ToString();
    }

    /// <summary>Letzte Probe-Zeile (für Ruckler-Zuordnung, null = keine Probe).</summary>
    private string _fpPhase;
    private void FpLine(string s)
    {
        GD.Print("FAHRRADPROBE " + s);
        _fpPhase = s.Length > 60 ? s[..60] : s; RiderBody.ProbePhase = _fpPhase;
        _fp.AppendLine(s);
        if (s.Contains("FEHLER", StringComparison.Ordinal)) _fpFails++;
    }

    /// <summary>E über den echten Eingabeweg (Ereignis → BeginSearch → VehicleBegin, Halten über VehicleFrame im _Process).</summary>
    private async Task FpE(float halten)
    {
        var act = Core.SN.S("interagieren");
        Input.ActionPress(act);
        Input.ParseInputEvent(new InputEventAction { Action = act, Pressed = true });
        await FpFrames(2);
        if (halten > 0f) { ulong t0 = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t0 < (ulong)(halten * 1000f)) await FpFrames(1); }
        Input.ActionRelease(act);
        Input.ParseInputEvent(new InputEventAction { Action = act, Pressed = false });
        await FpFrames(3);
    }

    private async Task FpTicks(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    private async Task FpFrames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    /// <summary>Ohne Fenster (--headless) keine Bilder: nur Messwerte (schnell in der Cloud).</summary>
    private static bool FpOhneBild => DisplayServer.GetName() == "headless" || System.Environment.GetEnvironmentVariable("LS_FP_OHNEBILD") == "1";   // LS_FP_OHNEBILD=1: Leistungslauf ohne Bildaufnahmen/Außenkamera (Ober-QS 18.12.: Regel R in freier Fahrt belegen)

    /// <summary>Liegt die rechte Faust/das rechte Griffende unter dem Tacho (16:9 selbst gerechnet, Größe aus den Einstellungen)?
    /// Bild-QS 18.12. PC 0431g: Motorrad – rechter Griff in der Kurve unter dem Tacho → Lord 18.12. „Unten rechts, durchsichtig“.</summary>
    private bool FpHandUnterTacho(Vehicle v)
    {
        var cam = _player.Cam; var camInv = cam.GlobalTransform.AffineInverse();
        float tv = MathF.Tan(Mathf.DegToRad(cam.Fov * 0.5f)), th = tv * 16f / 9f;
        var vp = new Vector2(1920, 1080);
        var r = LordSurvival.UI.FahrzeugHud.Lage(vp, LordSurvival.UI.FahrzeugHud.Groessen[Math.Clamp(LordSurvival.UI.Menu.GameSettings.Current.FahrzeugHudGroesse, 0, 2)]);
        foreach (var w in new[] { v.GripR.GlobalPosition, _riderArms?.FaustWelt(true) ?? v.GripR.GlobalPosition })
        {
            var l = camInv * w; if (l.Z > -0.05f) continue;
            var px = new Vector2((0.5f + 0.5f * (l.X / -l.Z) / th) * vp.X, (0.5f - 0.5f * (l.Y / -l.Z) / tv) * vp.Y);
            if (System.Environment.GetEnvironmentVariable("LS_FP_TACHO") == "1") GD.Print($"TACHOGRIFF px={px / vp} cam={cam.UnprojectPosition(w) / GetViewport().GetVisibleRect().Size} vp={GetViewport().GetVisibleRect().Size} r={r.Position / vp}-{r.End / vp} a={_fahrzeugHud?.Deckkraft}");
            if (LordSurvival.UI.FahrzeugHud.HandDarunter(r, px, vp.Y)) return true;
        }
        return false;
    }

    /// <summary>Tacho-Prüfung je Bild: Hand ≥ 0,3 s unter dem Tacho → muss blass sein; Hand frei ≥ 0,3 s → voll.</summary>
    private sealed class FpTachoZaehler { public int Unter, Frei, UnterLang, FalschVoll, FalschBlass; }
    private void FpTachoTakt(Vehicle v, FpTachoZaehler z)
    {
        float a = _fahrzeugHud?.Deckkraft ?? 1f;
        if (FpHandUnterTacho(v)) { z.Unter++; z.Frei = 0; if (z.Unter >= 36) { z.UnterLang++; if (a > LordSurvival.UI.FahrzeugHud.Blass + 0.05f) z.FalschVoll++; } }
        else { z.Frei++; z.Unter = 0; if (z.Frei >= 36 && a < 0.95f) z.FalschBlass++; }
    }

    private async Task FpShot(string name)
    {
        if (FpOhneBild) return;
        await FpFrames(3);
        var img = GetViewport().GetTexture().GetImage();
        img.SaveJpg(Path.Combine(_fpDir, name + ".jpg"), 0.9f);
    }

    /// <summary>Außenansicht: eigene Kamera schräg vor dem Rad, danach wieder die Ich-Sicht.</summary>
    private async Task FpOutside(Vehicle v, string name, float dist = 3.2f, float side = 1f, float h = 1.3f)
    {
        if (FpOhneBild) return;
        var cam = new Camera3D { Fov = 55f, Near = 0.05f, Far = 2000f };
        _worldRoot.AddChild(cam);
        var b = v.GlobalTransform.Basis;
        var target = v.GlobalPosition + Vector3.Up * 0.75f;
        var pos = target + (-b.Z * 0.55f + b.X * side * 0.85f).Normalized() * dist + Vector3.Up * (h - 0.75f);
        cam.LookAtFromPosition(pos, target, Vector3.Up);
        cam.MakeCurrent();
        // Ego-Arme gehören nur zur Ich-Sicht (ohne Körpermodell schweben sie von außen gesehen)
        // Mit Fahrerkörper bleiben sie sichtbar (sonst Armstümpfe) und der Kopf wird für die Außenkamera gezeigt (PC-Lauf 17.12.: Figur ohne Kopf/Arme)
        bool koerper = _riderBody != null && GodotObject.IsInstanceValid(_riderBody) && _riderBody.IsVisibleInTree();
        bool arme = !koerper && _riderArms != null && _riderArms.Visible; if (arme) _riderArms.Visible = false;
        if (koerper) { _riderBody.Ego = false; await FpFrames(2); }
        await FpShot(name);
        if (koerper) _riderBody.Ego = true;
        if (arme) _riderArms.Visible = true;
        cam.QueueFree();
        _player.Cam.MakeCurrent();
    }

    /// <summary>Vierrad zurück auf den freien Startplatz (gleiche Richtung, ruhend).</summary>
    private async Task FpFreierPlatz(Vehicle v)
    {
        var sp = SmokeFreeSpot();
        GD.Print($"FPZEIT t={_now:0.0} s: Versetzen auf freien Platz {sp.X:0},{sp.Z:0} (von {v.GlobalPosition.X:0},{v.GlobalPosition.Z:0})");
        v.Versetzen(new Transform3D(new Basis(Vector3.Up, v.Sim.Yaw), new Vector3(sp.X, _w.Height(sp.X, sp.Z) + 0.6f, sp.Z)));
        if (_player.Riding == v) { _player.GlobalPosition = v.SeatFoot; _player.ResetPhysicsInterpolation(); }
        await FpTicks(180);
    }

    private async void RunFahrradprobe(string id = "fahrrad")
    {
        _fpId = id;
        try { await FahrradprobeInner(); }
        catch (Exception e) { FpLine("FEHLER Ausnahme: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        try { File.WriteAllText(Path.Combine(_fpDir ?? ".", _fpId == "fahrrad" ? "FAHRRADPROBE.md" : $"{_fpId.ToUpperInvariant()}PROBE.md"), _fp.ToString()); } catch { }
        GetTree().Quit(_fpFails == 0 ? 0 : 1);
    }

    private async Task FahrradprobeInner()
    {
        _fpDir = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", _fpId));
        Directory.CreateDirectory(_fpDir);
        _fp.AppendLine($"# Fahrzeugprobe {VehicleDef.All[_fpId].Name} {Version} · {DateTime.Now:yyyy-MM-dd HH:mm} · {OS.GetName()} · {RenderingServer.GetVideoAdapterName()}");
        _fp.AppendLine();
        Engine.MaxPhysicsStepsPerFrame = 40;   // Cloud: wenige Bilder je Sekunde, Physik soll trotzdem in Echtzeit laufen (Beta-Test-Lehre)
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new Vector2I(1920, 1080);   // Headless-Fenster ist quadratisch – Tacho/Hand-Prüfung im Spielformat 16:9
        StartWorld("LORD-16", null, false);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var spot = SmokeFreeSpot();
        FpLine($"Welt bereit, Teleport nach {spot}");
        await Teleport(new Vector3(spot.X, _w.Height(spot.X, spot.Z) + 0.3f, spot.Z), 0f, -0.15f);
        await FpTicks(60);
        _clock.Skip(Math.Max(0, 11 * 60 - (_clock.GameMinutes % (24 * 60))));   // Mittag (Bilder)
        await FpTicks(10);

        // 1) Aufstellen aus dem Gürtel
        _player.Inv.Add(_fpId, 1);
        _player.Use(_fpId);
        await FpTicks(60);
        Vehicle v = _vehicles.Count > 0 ? _vehicles[^1] : null;
        FpLine(v != null && _player.Inv.Count(_fpId) == 0 ? $"Aufstellen: ok, steht bei {v.GlobalPosition}, am Boden {v.AmBoden}" : "FEHLER Aufstellen: kein Fahrzeug in der Welt");
        if (v == null) return;
        if (System.Environment.GetEnvironmentVariable("LS_FP_DBG") == "1") { var hh = Ray(v.GlobalPosition + Vector3.Up * 2f, v.GlobalPosition + Vector3.Down * 3f); GD.Print($"DBG ursprung {v.GlobalPosition.Y:0.000} boden {(hh.Count > 0 ? ((Vector3)hh["position"]).Y : float.NaN):0.000} floor {v.IsOnFloor()} vel {v.Velocity} hit {(hh.Count > 0 ? hh["collider"] : "")}"); }
        { var bk = FpBodenkontakt(v, out float bmin); FpLine($"Bodenkontakt (abgestellt): {bk}{(bmin > -4f && bmin < 6f ? "ok" : "FEHLER")}"); }
        FpLine($"Modell: {v.Def.Modell}, Griffe {(v.GripL != null && v.GripR != null ? "vorhanden" : "FEHLER Griffe fehlen")}");
        if (v.Motor) { _player.Inv.Add("benzin", 4); FpLine($"Tank beim Aufstellen {v.Benzin:0.0} L, 4 L Benzin im Gepäck"); }
        await FpOutside(v, "01_abgestellt_aussen", 3.0f, 1f, 1.2f);
        if (v.Vierrad)
        {
            // Federung in Ruhe: Radlasten tragen das Gewicht (±10 %), alle vier Räder am Boden, Einfederung um die Mitte
            await FpTicks(120);
            float soll = (float)v.Fahrgestell.Mass * 9.81f;
            var rw = v.RadWerte();
            string je = string.Join(", ", System.Linq.Enumerable.Select(rw, r => $"{r.name} {r.last:0} N/{r.einfederung * 100f:0.0} cm"));
            FpLine($"Federung in Ruhe: Summe {v.RadlastSumme:0} N (Soll {soll:0}), Räder am Boden {v.RaederAmBoden}/4 ({je}) {(MathF.Abs(v.RadlastSumme - soll) < soll * 0.1f && v.RaederAmBoden == 4 ? "ok" : "FEHLER")}");
        }

        // 2) Aufsteigen (kurz E)
        // Blick auf das Fahrzeug, dann E kurz (echter Eingabeweg)
        var eye = _player.Cam.GlobalPosition; var to = v.GlobalPosition + Vector3.Up * 0.8f - eye;
        _player.SetLook(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
        await FpFrames(2);
        FpLine(LookVehicle() == v ? "Blick auf Fahrzeug: ok" : "FEHLER Blick trifft das Fahrzeug nicht");
        if (v.Def.Aufkleber.Count > 0)
        {
            // Tank-Aufkleber (Lord 15.12.): Gegenstand benutzen, während man auf das Motorrad schaut (Gürtel-Weg Player.Use)
            _player.Inv.Add("aufkleber_rabenmark", 1);
            _player.Use("aufkleber_rabenmark");
            FpLine(v.Aufkleber == "aufkleber_rabenmark" && _player.Inv.Count("aufkleber_rabenmark") == 0 && v.TankAlbedo() == v.Def.Aufkleber["aufkleber_rabenmark"]
                ? "Aufkleber anbringen (Rabenmark Rider): ok" : $"FEHLER Aufkleber anbringen ({v.Aufkleber}, {v.TankAlbedo()})");
            await FpOutside(v, "01b_aufkleber_aussen", 1.4f, 0.6f, 1.9f);
        }
        await FpE(0f);
        await FpTicks(10);
        FpLine(_player.Riding == v ? "Aufsteigen (E über Eingabe): ok" : "FEHLER Aufsteigen über E");
        await FpFrames(5);
        {
            // Lord 17.12.: Waffe beim Fahren in der Hand, mehr Arme als ein Mensch hat, Blick zur Seite, kein Körper
            bool waffeWeg = !_player.Rig.IsVisibleInTree();
            FpLine($"Waffe beim Fahren weggesteckt: {(waffeWeg ? "ok" : "FEHLER Waffe/Waffenarme sichtbar")}");
            var cf = -_player.Cam.GlobalTransform.Basis.Z; cf.Y = 0; var vf = -v.GlobalTransform.Basis.Z; vf.Y = 0;
            float blick = Mathf.RadToDeg(cf.Normalized().AngleTo(vf.Normalized()));
            FpLine($"Blick beim Aufsteigen: {blick:0} ° zur Fahrtrichtung {(blick < 5f ? "ok" : "FEHLER")}");
            if (v.Def.Sattel != null)
            {
                bool da = _riderBody != null && GodotObject.IsInstanceValid(_riderBody) && _riderBody.IsVisibleInTree();
                FpLine(da ? $"Körper: Füße li {_riderBody.FussFehlerL * 100f:0.0} cm re {_riderBody.FussFehlerR * 100f:0.0} cm vom Pedal/von der Raste, Schultern {_riderBody.SchulterFehler * 100f:0.0} cm an den Armen, Neigung {Mathf.RadToDeg(_riderBody.Neigung):0}° {(MathF.Max(_riderBody.FussFehlerL, _riderBody.FussFehlerR) < 0.08f && _riderBody.SchulterFehler < 0.03f ? "ok" : "FEHLER")}"
                            : "FEHLER Körper: kein Fahrerkörper auf dem Zweirad");
            }
        }
        _fpMesser ??= new FahrHandMesser { Name = "FahrHandMesser" };
        if (_fpMesser.GetParent() == null) AddChild(_fpMesser);
        _fpMesser.Arme = _riderArms; _fpMesser.Fahrzeug = v; _fpMesser.Max = 0; _fpMesser.Summe = 0; _fpMesser.Bilder = 0;
        if (_riderBody != null && GodotObject.IsInstanceValid(_riderBody)) { _riderBody.FussMax = 0; _riderBody.SchulterMax = 0; _riderBody.MaxBilder = 0; _riderBody.SchulterUeber = 0; }
        if (v.Motor) FpLine($"Tanken beim Aufsteigen: Tank {v.Benzin:0.0} L, Benzin im Gepäck {_player.Inv.Count("benzin")} {(v.Benzin >= 9.9f && _player.Inv.Count("benzin") == 0 ? "ok" : "FEHLER")}");
        if (_player.Riding != v) return;
        // PC-Lauf 17.12.: Ego-Bild beim Aufsteigen zeigte auf dem Zweirad weder Lenker noch Hände → beide Griffe müssen im Bild sein
        await FpFrames(2);
        // eigene Rechnung im Spielformat 16:9 (Headless-Fenster hat ein anderes Seitenverhältnis)
        var camInv = _player.Cam.GlobalTransform.AffineInverse();
        float tv = MathF.Tan(Mathf.DegToRad(_player.Cam.Fov * 0.5f)), th = tv * 16f / 9f;
        bool ImBild(Vector3 w) { var l = camInv * w; return l.Z < -0.05f && MathF.Abs(l.Y / -l.Z) < tv * 0.97f && MathF.Abs(l.X / -l.Z) < th * 0.97f; }
        bool gl = ImBild(v.GripL.GlobalPosition), gr = ImBild(v.GripR.GlobalPosition);
        if (System.Environment.GetEnvironmentVariable("LS_FP_DBG") == "1") GD.Print($"GRIFFBILD auge-sitz {v.GlobalTransform.Basis.Inverse() * (_player.Cam.GlobalPosition - v.SeatFoot)} augevor {v.Def.AugeVor} griffR-sitz {v.GlobalTransform.Basis.Inverse() * (v.GripR.GlobalPosition - v.SeatFoot)} li {camInv * v.GripL.GlobalPosition} re {camInv * v.GripR.GlobalPosition}");
        FpLine($"Lenker beim Aufsteigen im Bild: Griff li {(gl ? "ja" : "nein")}, re {(gr ? "ja" : "nein")}, Blick {Mathf.RadToDeg(_player.Pitch):0}° {(gl && gr ? "ok" : "FEHLER")}");
        await FpShot("02_aufgestiegen_ego");

        DriveInput inp = new() { BlickYaw = float.NaN, Kraft = true };
        v.InputOverride = () => inp;
        var start = v.GlobalPosition;
        // 3) Anfahren: Zeit bis 90 % Reisetempo
        float t = 0, t90 = -1;
        inp.Gas = 1;
        for (int i = 0; i < 120 * 8; i++)
        {
            await FpTicks(1); t += 1f / 120f;
            if (t90 < 0 && v.Sim.Speed >= 0.9f * v.Def.Tempo) t90 = t;
            if (i == 120 * 2) await FpShot("03_anfahren_ego");
        }
        float cruise = v.Sim.Speed;
        { var bk = FpBodenkontakt(v, out float bmin); FpLine($"Bodenkontakt (Fahrt): {bk}{(bmin > -4f && bmin < 6f ? "ok" : "FEHLER")}"); }
        FpLine($"Anfahren: 90 % von {v.Def.Tempo * 3.6f:0} km/h nach {t90:0.0} s, Reisetempo {cruise * 3.6f:0.0} km/h {(t90 > 0 && t90 < 6f ? "ok" : "FEHLER")}");
        await FpOutside(v, "04_fahrt_aussen_seite", 3.4f, 1f, 1.1f);
        // 4) Sprint
        inp.Sprint = true; float st0 = _player.Surv.Stamina, b0 = v.Benzin;
        await FpTicks(120 * 4);
        if (v.Motor) FpLine($"Vollgas: {v.Sim.Speed * 3.6f:0.0} km/h (Soll {v.Def.TempoSprint * 3.6f:0}), Benzin {b0:0.000} → {v.Benzin:0.000} L, Ausdauer {st0:0} → {_player.Surv.Stamina:0} {(v.Sim.Speed > cruise + 1f && v.Benzin < b0 && _player.Surv.Stamina >= st0 - 0.01f ? "ok" : "FEHLER")}");
        else FpLine($"Sprint: {v.Sim.Speed * 3.6f:0.0} km/h (Soll {v.Def.TempoSprint * 3.6f:0}), Ausdauer {st0:0} → {_player.Surv.Stamina:0} {(v.Sim.Speed > cruise + 1f && _player.Surv.Stamina < st0 ? "ok" : "FEHLER")}");
        inp.Sprint = false;
        await FpTicks(120 * 2);
        // 5) Kurve links (Tasten), Wendekreis aus Gierrate
        inp.Lenken = -1f; float yaw0 = v.Sim.Yaw; float leanMax = 0; float blick0 = FpBlickVersatz(v);
        var tachoZ = new FpTachoZaehler(); for (int i = 0; i < 120 * 2; i++) { await FpTicks(1); leanMax = MathF.Max(leanMax, MathF.Abs(v.Sim.Lean)); FpTachoTakt(v, tachoZ); if (i == 160) await FpShot("05_kurve_links_ego");
            if (v.Vierrad && System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1" && i % 15 == 0) GD.Print($"SPUR t={i / 120f:0.00} v={v.Sim.Speed:0.0} roll={Mathf.RadToDeg(v.Sim.Lean):0} steer={Mathf.RadToDeg(v.Sim.Steer):0.0} up={v.Fahrgestell.GlobalTransform.Basis.Y} pos={v.GlobalPosition} " + string.Join(" ", System.Linq.Enumerable.Select(v.RadWerte(), r => $"{r.last:0}{(r.kontakt ? "" : "!")}"))); }
        float rate = Mathf.Wrap(v.Sim.Yaw - yaw0, -Mathf.Pi, Mathf.Pi) / 2f;
        float radius = MathF.Abs(rate) > 1e-3f ? MathF.Abs(v.Sim.Speed / rate) : 999f;
        FpLine($"Kurve links: Gier {Mathf.RadToDeg(rate):0} °/s, Wendekreis-Radius {radius:0.0} m bei {v.Sim.Speed * 3.6f:0} km/h, Neigung bis {Mathf.RadToDeg(leanMax):0} ° {(rate > 0 && (v.Vierrad ? v.RaederAmBoden >= 3 && leanMax < 0.35f : leanMax > 0.05f) ? "ok" : "FEHLER")}");
        float blickDrift = MathF.Abs(Mathf.RadToDeg(Mathf.AngleDifference(blick0, FpBlickVersatz(v))));
        FpLine($"Tacho blass, wenn die rechte Hand darunter liegt (Kurve): {tachoZ.UnterLang} Bilder Hand darunter, davon {tachoZ.FalschVoll} voll; {tachoZ.FalschBlass} Bilder blass ohne Hand {(tachoZ.FalschVoll == 0 && tachoZ.FalschBlass == 0 ? "ok" : "FEHLER")}");
        FpLine($"Blick dreht in der Kurve mit (Tastenlenkung): Versatz Blick–Fahrtrichtung ändert sich um {blickDrift:0} ° {(blickDrift < 10f ? "ok" : "FEHLER")}");   // PC 0431c: sonst eigener Kopf/Schulter im Bild
        await FpOutside(v, "06_kurve_aussen", 4.0f, -1f, 1.4f);
        inp.Lenken = 0f;
        // 6) Lenken mit dem Blick (wie im Vorbild): Blick 60° rechts – Vierrad vom freien Platz aus (sonst hängt das Ergebnis am Baum hinter der Kurve)
        if (v.Vierrad) { float g = inp.Gas; await FpFreierPlatz(v); inp.Gas = g; await FpTicks(120 * 3); }
        float look = v.Sim.Yaw - Mathf.DegToRad(60f); inp.BlickYaw = look; _player.SetLook(look, _player.Pitch);   // wie im Spiel (BlickYaw = Rider.Yaw): Kamera dreht mit, sonst Kamera ≠ Blick und die Arme lösen sich vom Körper (Schulterspitze PC 0431h)
        await FpTicks(120 * 3);
        float err = MathF.Abs(Mathf.RadToDeg(Mathf.Wrap(look - v.Sim.Yaw, -Mathf.Pi, Mathf.Pi)));
        FpLine($"Blicklenkung: Abweichung nach 3 s {err:0} ° {(err < 10f ? "ok" : "FEHLER")}");
        if (_fpMesser != null && _fpMesser.Bilder > 0 && !float.IsNaN(_riderArms?.LetzteFaustL ?? float.NaN))
            FpLine($"Hände am Griff (gezeichnet, jedes Bild nach Kamera, {_fpMesser.Bilder} Bilder in Fahrt/Kurve): max {_fpMesser.Max * 100f:0.00} cm, Mittel {_fpMesser.Summe / _fpMesser.Bilder * 100f:0.00} cm {(_fpMesser.Max < 0.015f ? "ok" : "FEHLER")}");
        if (v.Def.Sattel != null && _riderBody != null && GodotObject.IsInstanceValid(_riderBody) && _riderBody.MaxBilder > 0)
            FpLine($"Körper in Fahrt/Kurve ({_riderBody.MaxBilder} Bilder, Pedale ganz herum): Füße max {_riderBody.FussMax * 100f:0.0} cm, Schultern max {_riderBody.SchulterMax * 100f:0.0} cm (Bild {_riderBody.SchulterMaxBild}, Bildzeit {_riderBody.SchulterMaxDt * 1000f:0} ms, {_riderBody.SchulterUeber} Bilder über 3 cm, nach „{_riderBody.SchulterMaxPhase}“) {(_riderBody.FussMax < 0.03f && _riderBody.SchulterMax < 0.03f ? "ok" : "FEHLER")}");
        inp.BlickYaw = float.NaN;
        // 7) Bremsen aus Reisetempo
        await FpTicks(120 * 2);
        float v0 = v.Sim.Speed; var p0 = v.GlobalPosition; inp.Gas = -1f; float tb = 0;
        while (v.Sim.Speed > 0.05f && tb < 6f) { await FpTicks(1); tb += 1f / 120f; }
        float weg = new Vector2(v.GlobalPosition.X - p0.X, v.GlobalPosition.Z - p0.Z).Length();
        float wegSoll = v0 * v0 / (2f * v.Def.Bremsen * 0.8f) + 1.5f, tSoll = v0 / (v.Def.Bremsen * 0.8f) + 0.5f;   // Fahrrad aus 22 km/h: 3,8 m / 1,7 s
        FpLine($"Bremsen: aus {v0 * 3.6f:0} km/h in {tb:0.00} s auf {weg:0.0} m (Grenze {wegSoll:0.0} m/{tSoll:0.0} s) {(weg < wegSoll && tb < tSoll ? "ok" : "FEHLER")}");
        // 8) Rückwärts schieben
        await FpTicks(120);
        FpLine($"Rückwärts: {v.Sim.Speed:0.00} m/s (Soll −{v.Def.TempoRueck:0.0}) {(v.Sim.Speed < -0.3f && v.Sim.Speed >= -v.Def.TempoRueck - (v.Vierrad ? 0.3f : 0.01f) ? "ok" : "FEHLER")}");
        inp.Gas = 0; await FpTicks(120);
        // 9) Freilauf: Kurbel steht beim Rollen
        inp.Gas = 1; await FpTicks(240); inp.Gas = 0; float c0 = v.Sim.CrankAngle, w0 = v.Sim.WheelAngle; await FpTicks(30);
        if (v.Def.Kurbel > 0) FpLine($"Freilauf: Kurbel {(MathF.Abs(v.Sim.CrankAngle - c0) < 1e-4f ? "steht" : "dreht")}, Rad dreht {(MathF.Abs(v.Sim.WheelAngle - w0) > 0.01f ? "ja" : "nein")} {(MathF.Abs(v.Sim.CrankAngle - c0) < 1e-4f && MathF.Abs(v.Sim.WheelAngle - w0) > 0.01f ? "ok" : "FEHLER")}");
        inp.Handbremse = true; await FpTicks(240); inp.Handbremse = false;
        if (v.Motor)
        {
            float rest = v.Benzin; v.Benzin = 0f; inp.Gas = 1f; await FpTicks(240); float vLeer = v.Sim.Speed; inp.Gas = 0f;
            if (v.Vierrad) FpLine($"Tank leer: Antriebskraft {v.AntriebKraft:0} N, Tempo mit Gas {vLeer * 3.6f:0.0} km/h (rollt nur am Hang) {(v.AntriebKraft == 0f ? "ok" : "FEHLER")}");
            else FpLine($"Tank leer: Tempo mit Gas {vLeer * 3.6f:0.0} km/h {(vLeer < 0.3f ? "ok" : "FEHLER")}");
            v.Benzin = rest;
        }
        { var altIn = v.InputOverride; await FpZubehoer(v); v.InputOverride = altIn; inp.Gas = 0f; }   // alle Fahrzeuge (Lord 17.12. 21:16: Quad/Lada mit Licht, Hupe, Gepäck)
        if (System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1") GD.Print($"GES v={v.Sim.Speed:0.0} z={v.Zustand:0} lin={v.Velocity}");
        if (v.Vierrad && Vehicle.Spuren != null)
        {
            // Schlamm (Lord-PFLICHT 15.12.): nasse weiche Erde → Spurrillen, Einsinken, langsamer; Vollgas im Stand gräbt sich ein
            var alt = v.Untergrund; var altN = v.BodenNass;
            // Vergleich an derselben Stelle: erst 4 s trocken auf festem Boden, zurück, dann Schlamm
            await FpFreierPlatz(v);   // nach den Bremsproben kann das Fahrzeug vor einem Baum stehen
            var pTrocken = v.GlobalPosition;
            v.Untergrund = _ => 0f; v.BodenNass = () => 0f;
            inp.Gas = 1f; float vTrocken = 0f;
            for (int i = 0; i < 120 * 4; i++) { await FpTicks(1); vTrocken = MathF.Max(vTrocken, v.Sim.Speed); }
            inp.Gas = 0f; await FpTicks(120);
            FpLine($"Schlamm-Vergleich trocken: {vTrocken * 3.6f:0} km/h nach 4 s, Weg {pTrocken.DistanceTo(v.GlobalPosition):0} m");
            await FpFreierPlatz(v);   // Schlamm auf derselben Strecke wie trocken
            v.Untergrund = _ => 1f; v.BodenNass = () => 1f;
            inp.Gas = 1f; float vMax = 0f;
            long gcA = GC.GetTotalAllocatedBytes(false); int gc0A = GC.CollectionCount(0);
            for (int i = 0; i < 120 * 5; i++) { await FpTicks(1); vMax = MathF.Max(vMax, v.Sim.Speed); if (System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1" && i % 60 == 0) GD.Print($"SCHLAMM i={i} v={v.Sim.Speed:0.00} kraft={v.AntriebKraft:0} tiefe={v.SpurTiefe:0.000} boden={v.RaederAmBoden} gas={inp.Gas} benzin={v.Benzin:0.0} lin={v.Velocity}"); if (i == 120 * 4) await FpShot("05b_schlamm_ego"); }
            if (System.Environment.GetEnvironmentVariable("LS_SPUR_ALLOC") == "1") GD.Print($"SCHLAMMALLOC {(GC.GetTotalAllocatedBytes(false) - gcA) / 600} B/Takt, gc0 {GC.CollectionCount(0) - gc0A}");
            float tiefeFahrt = v.SpurTiefe, spur = Vehicle.Spuren.Tiefe(v.GlobalPosition.X - v.GlobalTransform.Basis.Z.X * -2.5f, v.GlobalPosition.Z - v.GlobalTransform.Basis.Z.Z * -2.5f);
            FpLine($"Schlamm: Höchsttempo {vMax * 3.6f:0} km/h in 5 s (trocken {vTrocken * 3.6f:0} in 4 s), Spur unter den Rädern {tiefeFahrt * 100f:0.0} cm, Kacheln {Vehicle.Spuren.Anzahl} {(vTrocken > 5f && vMax > 1f && vMax < vTrocken * 0.85f && tiefeFahrt > 0.01f && Vehicle.Spuren.Anzahl > 0 ? "ok" : "FEHLER")}");
            await FpOutside(v, "05c_spuren_aussen", 5.0f, 1f, 2.2f);
            // Festfahren: anhalten, dann Vollgas auf der Stelle mit angezogener Handbremse vorn nicht möglich → Gas gegen eine Mulde: Räder drehen durch und graben
            inp.Gas = -1f; await FpTicks(240); inp.Gas = 0f; await FpTicks(60);
            float t0 = v.SpurTiefe; inp.Gas = 1f; inp.Sprint = true;
            var pa = v.GlobalPosition; float tMax = 0f;
            for (int i = 0; i < 120 * 6; i++) { await FpTicks(1); tMax = MathF.Max(tMax, v.SpurTiefe); }
            inp.Gas = 0f; inp.Sprint = false;
            FpLine($"Eingraben: Spurtiefe {t0 * 100f:0.0} → {tMax * 100f:0.0} cm in 6 s Vollgas, Weg {pa.DistanceTo(v.GlobalPosition):0} m, aufgesessen {v.Aufgesessen} {(tMax > t0 ? "ok" : "FEHLER")}");
            v.Untergrund = alt; v.BodenNass = altN;
            await FpTicks(120);
        }
        FpLine($"Gesamtweg {start.DistanceTo(v.GlobalPosition):0} m, Zustand {v.Zustand:0}/{v.Def.Haltbarkeit:0}, Geräusch {v.NoiseRadius:0} m");

        // zur Ruhe kommen lassen (Sitz- und Handprüfung im Stand; bei Fahrt läuft die Figur einen Physiktakt nach)
        for (int i = 0; i < 600 && MathF.Abs(v.Sim.Speed) > 0.2f; i++) await FpTicks(1);
        await FpTicks(30);
        // Fahrer sitzt dort, wo das Fahrzeug ihn hinsetzt (Player.RideStep über Player.Riding)
        float seat = _player.GlobalPosition.DistanceTo(v.SeatFoot);
        FpLine($"Sitz: Figur {seat * 100f:0.0} cm vom Sattelpunkt {(seat < 0.10f ? "ok" : "FEHLER")}");
        // 10) Arme am Lenker
        float gripErr = _riderArms?.Grip(v.GripL, v.GripR, v) ?? float.NaN;
        FpLine(float.IsNaN(gripErr) ? "Arme: nicht geladen (Cloud ohne Import?)" : $"Arme: rechte Hand {gripErr * 100f:0.0} cm vom Griff ({_riderArms.Info}) {(gripErr < 0.015f && _riderArms.LetzteFaustL < 0.015f && _riderArms.LetztesHandgelenk < 45f ? "ok" : "FEHLER")}");
        // Blick frei (nach unten links): Hände bleiben am Lenker
        _player.SetLook(v.Sim.Yaw + 1.0f, -0.6f); await FpFrames(2);
        float gripLook = _riderArms?.Grip(v.GripL, v.GripR, v) ?? float.NaN;
        FpLine(float.IsNaN(gripLook) ? "Arme bei freiem Blick: nicht geladen" : $"Arme bei Blick 57° seitlich/34° unten: {gripLook * 100f:0.0} cm {(gripLook < 0.03f ? "ok" : "FEHLER")}");
        _player.SetLook(v.Sim.Yaw, -0.2f);
        if (System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1") GD.Print($"ARME v={v.Sim.Speed:0.0} z={v.Zustand:0}");
        if (System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1") GD.Print($"VOR07 v={v.Sim.Speed:0.0} z={v.Zustand:0} riding={_player.Riding != null}");
        inp.Lenken = 1f; await FpTicks(30);
        // Hände folgen dem Lenkeinschlag (Lord 15.12. 13:46: „richtig am Lenkrad sitzen und sich realistisch mitbewegen“, für alle Fahrzeuge)
        float gripLenk = _riderArms?.Grip(v.GripL, v.GripR, v) ?? float.NaN;
        string lenkInfo = _riderArms?.Info ?? "";
        FpLine(float.IsNaN(gripLenk) ? "Arme bei Lenkeinschlag: nicht geladen" : $"Arme bei Lenkeinschlag {Mathf.RadToDeg(v.Sim.Steer):0}°{(v.HatLenkrad ? $" (Lenkrad {Mathf.RadToDeg(v.Sim.Steer * v.Def.LenkradFaktor):0}°, Hände bis {v.Def.HandMitdrehen:0}°)" : "")}: {gripLenk * 100f:0.0} cm ({lenkInfo}) {(gripLenk < 0.015f && _riderArms.LetzteFaustL < 0.015f && _riderArms.LetztesHandgelenk < (v.HatLenkrad ? 45f : 65f) ? "ok" : "FEHLER")}");
        { bool unter = FpHandUnterTacho(v); float a = _fahrzeugHud?.Deckkraft ?? 1f; FpLine($"Tacho bei Lenkeinschlag: Hand {(unter ? "darunter" : "frei")}, Deckkraft {a:0.00} {((unter ? a <= LordSurvival.UI.FahrzeugHud.Blass + 0.05f : a >= 0.95f) ? "ok" : "FEHLER")}"); }
        if (v.Def.Sattel != null && _riderBody != null && GodotObject.IsInstanceValid(_riderBody))
            FpLine($"Schultern bei Lenkeinschlag: Körper {_riderBody.SchulterFehler * 100f:0.0} cm an den Armen {(_riderBody.SchulterFehler < 0.03f ? "ok" : "FEHLER")}");   // PC 0431h: Arme schoben die Schulter vor, Körper nicht (4 cm)
        await FpShot("07_lenker_eingeschlagen_ego"); inp.Lenken = 0f;
        if (System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1") GD.Print($"NACH07 v={v.Sim.Speed:0.0} z={v.Zustand:0}");

        // 11) Absteigen, Aufheben, Speichern/Laden
        v.InputOverride = null;
        float zAb = v.Zustand;
        await FpE(0f);   // E beim Fahren = absteigen
        if (v.Vierrad && System.Environment.GetEnvironmentVariable("LS_FP_SPUR") == "1")
            for (int i = 0; i < 12; i++) { GD.Print($"AB t={i} fahrer={_player.GlobalPosition} fg={v.GlobalPosition} vfg={v.Fahrgestell.LinearVelocity} up={v.Fahrgestell.GlobalTransform.Basis.Y} z={v.Zustand:0}"); await FpTicks(5); }
        await FpTicks(60);
        FpLine(_player.Riding == null && _player.GlobalPosition.DistanceTo(v.GlobalPosition) < 2f && v.Zustand >= zAb - 1f ? $"Absteigen: ok, Abstand {_player.GlobalPosition.DistanceTo(v.GlobalPosition):0.0} m" : $"FEHLER Absteigen (fährt {_player.Riding != null}, Abstand {_player.GlobalPosition.DistanceTo(v.GlobalPosition):0.0} m, Zustand {zAb:0} → {v.Zustand:0})");
        await FpOutside(v, "08_wieder_abgestellt_aussen", 3.0f, -1f, 1.2f);
        var saved = ExportVehicles();
        RestoreVehicles(saved);
        await FpTicks(30);
        FpLine(_vehicles.Count == saved.Count ? $"Speichern/Laden: {saved.Count} Fahrzeug(e) ok" : "FEHLER Speichern/Laden");
        v = _vehicles[^1];
        if (v.Def.Aufkleber.Count > 0) FpLine(v.Aufkleber == "aufkleber_rabenmark" && v.TankAlbedo() == v.Def.Aufkleber["aufkleber_rabenmark"] ? "Aufkleber nach Laden: ok" : "FEHLER Aufkleber nach Laden");
        if (v.Zustand < v.Def.Haltbarkeit)
        {
            // beschädigt (Stöße auf der Strecke): Aufheben muss abgelehnt werden, danach repariert aufheben
            PickupVehicle(v);
            FpLine(_vehicles.Contains(v) ? $"Aufheben beschädigt ({v.Zustand:0}/{v.Def.Haltbarkeit:0}) abgelehnt: ok" : "FEHLER beschädigtes Fahrzeug aufgehoben");
            v.Zustand = v.Def.Haltbarkeit;
        }
        // Aufheben: E halten (echter Weg über VehicleFrame im _Process)
        eye = _player.Cam.GlobalPosition; to = v.GlobalPosition + Vector3.Up * 0.8f - eye;
        if (to.Length() > 2.2f) { var p2 = v.GlobalPosition - new Vector3(to.X, 0, to.Z).Normalized() * 1.6f; await Teleport(new Vector3(p2.X, v.GlobalPosition.Y + 0.3f, p2.Z), 0f, 0f); await FpTicks(20); eye = _player.Cam.GlobalPosition; to = v.GlobalPosition + Vector3.Up * 0.8f - eye; }
        _player.SetLook(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
        await FpFrames(2);
        await FpE(VehiclePickupHold + 0.4f);
        FpLine(_player.Inv.Count(_fpId) == 1 && !_vehicles.Contains(v) ? $"Aufheben: ok{(v.Motor ? $", Benzin zurück ins Gepäck {_player.Inv.Count("benzin")} L" : "")}" : "FEHLER Aufheben");
        FpLine(_fpFails == 0 ? "ERGEBNIS: alles bestanden" : $"ERGEBNIS: {_fpFails} FEHLER");
    }

    /// <summary>Zubehör wie beim 7-Days-Fahrrad (Lord 17.12.): echte Tasten über die Eingabe (Klingel X, Licht F, Gepäck Tab), Springen
    /// über die Fahreingabe (Leertaste in Fahrt), Gepäck mit 150 % Traglast bremst.</summary>
    /// <summary>Freier Startplatz, Fahrtrichtung entlang der flachsten Linie (15 m voraus): Gepäck-/Sprungmessung ohne Hangabtrieb.</summary>
    private async Task FpEbenerPlatz(Vehicle v)
    {
        var sp = SmokeFreeSpot();
        float h0 = _w.Height(sp.X, sp.Z), best = float.MaxValue, yaw = v.Sim.Yaw;
        for (int k = 0; k < 24; k++)
        {
            float y = k * MathF.Tau / 24f, d = 0f;
            for (int m = 1; m <= 5; m++)
            {
                float x = sp.X - MathF.Sin(y) * 3f * m, z = sp.Z - MathF.Cos(y) * 3f * m;
                d = MathF.Max(d, MathF.Abs(_w.Height(x, z) - h0));
            }
            if (d < best) { best = d; yaw = y; }
        }
        v.Versetzen(new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(sp.X, h0 + 0.6f, sp.Z)));
        if (_player.Riding == v) { _player.GlobalPosition = v.SeatFoot; _player.ResetPhysicsInterpolation(); }
        await FpTicks(180);
    }

    private async System.Threading.Tasks.Task FpZubehoer(Vehicle v)
    {
        var inp = new DriveInput { BlickYaw = float.NaN, Kraft = true };
        v.InputOverride = () => inp;
        void Taste(string a) { Input.ParseInputEvent(new InputEventAction { Action = a, Pressed = true }); Input.ParseInputEvent(new InputEventAction { Action = a, Pressed = false }); }
        // Klingel/Hupe: Taste → Klang + Lärm an die Zombies
        var altL = v.Laerm; float radius = 0f; v.Laerm = (p, r) => { radius = r; altL?.Invoke(p, r); };
        int sig = v.Signale; Taste("hupe"); await FpFrames(3); v.Laerm = altL;
        FpLine($"Klingel/Hupe (Taste X): {v.Signale - sig}× „{v.Def.Signal}“, Lärm {radius:0} m an die Zombies {(v.Signale - sig == 1 && radius == v.Def.SignalLaerm && radius > 0f ? "ok" : "FEHLER")}");
        // Licht: Taste F beim Fahren schaltet das Fahrzeuglicht, nicht die Handlampe
        bool vorher = v.Licht; float lampe = _player.Lamp.LightEnergy;
        Taste("lampe"); await FpFrames(3);
        bool an = v.Licht && v.FindChild("Scheinwerfer", true, false) is SpotLight3D sw && sw.Visible && sw.IsVisibleInTree();
        await FpShot("06_licht_an_ego");
        Taste("lampe"); await FpFrames(3);
        FpLine($"Licht (Taste F): an {an}, wieder aus {!v.Licht}, Handlampe unverändert {_player.Lamp.LightEnergy == lampe}, Reichweite {v.Def.LichtReichweite:0} m, Kegel {v.Def.LichtKegel:0}° {(!vorher && an && !v.Licht && _player.Lamp.LightEnergy == lampe ? "ok" : "FEHLER")}");
        float Tempo() => v.Vierrad ? v.Fahrgestell.LinearVelocity.Dot(-v.Fahrgestell.GlobalTransform.Basis.Z) : v.Sim.Speed;
        if (v.Def.SprungKraft > 0f)
        {
            // Springen: Leertaste in Fahrt (7 Days hopForce) – auf freiem Platz (nach den Bremsproben kann ein Baum vor dem Rad stehen)
            await FpEbenerPlatz(v);
            inp.Gas = 1f; await FpTicks(120 * 2);
            if (System.Environment.GetEnvironmentVariable("LS_FP_DBG") == "1") GD.Print($"ZUB vor Sprung: v {v.Sim.Speed:0.0} boden {v.IsOnFloor()} benzin {v.Benzin:0.0} fahrbereit {v.Fahrbereit}");
            int sp = v.Spruenge, fed = v.Federstoesse; float y0 = v.GlobalPosition.Y, hoch = 0f;
            inp.Springen = true; await FpTicks(1); inp.Springen = false;
            for (int i = 0; i < 120 * 2; i++) { await FpTicks(1); hoch = MathF.Max(hoch, v.GlobalPosition.Y - y0); }
            float soll = v.Def.SprungKraft * VehicleDef.SprungTempoJeKraft; float hSoll = soll * soll / (2f * TwoWheelSim.G);
            FpLine($"Springen (Leertaste in Fahrt): {v.Spruenge - sp}×, Höhe {hoch * 100f:0} cm (Wurf {hSoll * 100f:0} cm), Federung danach {v.Federstoesse - fed}× {(v.Spruenge - sp == 1 && hoch > hSoll * 0.5f && hoch < hSoll * 1.6f + 0.1f && (hSoll < 0.1f || v.Federstoesse > fed) ? "ok" : "FEHLER")}");
        }
        else
        {
            // Vierrad: kein Springen (Vorbild 7 Days: nur Fahrrad/Motorrad haben hopForce); Leertaste bleibt Handbremse
            await FpEbenerPlatz(v);
            inp.Gas = 1f; await FpTicks(120 * 2);
            int sp0 = v.Spruenge; inp.Springen = true; await FpTicks(1); inp.Springen = false; await FpTicks(60);
            FpLine($"Springen (Leertaste in Fahrt): Vierrad ohne Sprung, {v.Spruenge - sp0}× {(v.Spruenge == sp0 ? "ok" : "FEHLER")}");
        }
        // Gepäck: Tab öffnet das Behälterfenster; 150 % Traglast → halbes Höchsttempo
        inp.Gas = 0f; inp.Handbremse = true; await FpTicks(120); inp.Handbremse = false;
        Taste("rucksack"); await FpFrames(3);
        bool fenster = _window == _boxWin && _boxWin != null;
        await FpFrames(60); fenster &= _window == _boxWin && _dialogOpen;   // bleibt offen (Code-QS 18.12.: schloss über 4,2 m von _boxPos sofort)
        await FpShot("06b_gepaeck_fenster");
        CloseDialog(); await FpFrames(2);
        if (System.Environment.GetEnvironmentVariable("LS_FP_DBG") == "1") GD.Print($"ZUB nach Fenster: dialog {_dialogOpen} frozen {_player.Frozen} riding {_player.Riding != null}");
        // leer und beladen von derselben Stelle (am Hang zählt sonst der Hangabtrieb mit, Probe 17.12.: 19 statt 11 km/h)
        async Task<float> Fahrt5s()
        {
            await FpEbenerPlatz(v);
            inp.Gas = 1f; float m = 0f;
            for (int i = 0; i < 120 * 5; i++) { await FpTicks(1); m = MathF.Max(m, Tempo()); }
            inp.Gas = 0f; return m;
        }
        float vLeer = await Fahrt5s();
        int n = (int)MathF.Ceiling(v.Def.Zuladung * 1.5f / LordSurvival.Actors.Inventory.Defs["benzin"].Mass);
        v.Gepaeck.Add("benzin", n);
        float vmax = await Fahrt5s();
        float tf = v.Vierrad ? Vehicle.TempoFaktor(v.Def, v.Gepaeck.Mass) : v.Sim.TempoFaktor, lf = v.Vierrad ? v.Def.MasseKg / (float)v.Fahrgestell.Mass : v.Sim.Lastfaktor;
        v.Gepaeck.Take("benzin", n);
        bool gepOk = fenster && MathF.Abs(tf - 0.5f) < 0.01f && lf < 0.95f && vmax < vLeer * 0.8f;
        FpLine($"Gepäck (Taste Tab): Fenster {fenster}, {v.Def.Stauraum} Plätze, Traglast {v.Def.Zuladung:0} kg (geschätzt), mit {n * LordSurvival.Actors.Inventory.Defs["benzin"].Mass:0} kg Höchsttempo {vmax * 3.6f:0} km/h statt {vLeer * 3.6f:0} leer (gleiche Strecke), Tempofaktor {tf:0.00}, Antrieb {lf:0.00} {(gepOk ? "ok" : "FEHLER")}");
        inp.Gas = -1f; await FpTicks(120 * 2); inp.Gas = 0f;
        await FpEbenerPlatz(v);
    }
}
