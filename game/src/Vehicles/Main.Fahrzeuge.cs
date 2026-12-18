using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vehicles;
using LordSurvival.UI.Menu;

namespace LordSurvival;

/// <summary>Gespeicherter Zustand eines Fahrzeugs (Master v19 Kap. 11: „Begleiter und tragbare Fahrzeuge separat persistieren“).</summary>
public sealed class VehicleState
{
    public string Def = "fahrrad";
    public float X, Y, Z, Yaw;
    public float Zustand = -1f;
    public float Schmutz;
    /// <summary>Benzin im Tank (Liter); −1 = alter Stand ohne Wert (Standardfüllung).</summary>
    public float Benzin = -1f;
    public List<string> Teile;
    /// <summary>Tank-Aufkleber (Gegenstands-Id) oder null.</summary>
    public string Aufkleber;
    /// <summary>Licht an (Lord 17.12.) und Gepäck (Inhalt, Haltbarkeit je Stück).</summary>
    public bool Licht;
    public Dictionary<string, int> Gepaeck;
    public Dictionary<string, List<float[]>> GepaeckHaltbar;
}

/// <summary>
/// Fahrzeuge im Spiel (Master v19 Kap. 11, 11a, 11h): Aufsteigen/Absteigen mit E, Aufheben durch Halten von E (wie im Vorbild),
/// Aufstellen aus dem Gürtel, Speichern/Laden, Fundrad am Startort. Fahrlogik in <see cref="Vehicle"/>, Arme in <see cref="RiderArms"/>.
/// </summary>
public partial class Main
{
    private readonly List<Vehicle> _vehicles = new();
    private RiderArms _riderArms;
    private RiderBody _riderBody;
    private Vehicle _vehHold; private float _vehHoldT;
    /// <summary>Neue Welt: Fundrad aufstellen, sobald die Figur am Start auf festem Boden steht (Gelände-Kollision geladen).</summary>
    private bool _starterBike;
    /// <summary>Halten von E so lange (s) hebt das Fahrrad auf, kürzer steigt man auf.</summary>
    public const float VehiclePickupHold = 0.6f;

    internal IReadOnlyList<Vehicle> Vehicles => _vehicles;

    private SpurBild _spurBild;

    /// <summary>Spurrillen der Welt (Plan Schritt 5): Karte je Welt neu, Abziehbilder unter der Weltwurzel.</summary>
    private void SpurenNeu()
    {
        Vehicle.Spuren = new SpurKarte();
        if (_spurBild == null || !GodotObject.IsInstanceValid(_spurBild)) { _spurBild = new SpurBild { Name = "Spurrillen" }; _worldRoot.AddChild(_spurBild); }
        _spurBild.Mitte = () => _player != null && GodotObject.IsInstanceValid(_player) ? _player.GlobalPosition : null;
        _spurBild.Setze(Vehicle.Spuren);
    }

    /// <summary>Bodenweichheit am Aufstandspunkt (0 fest … 1 weiche Erde): nur auf dem Gelände selbst (nicht auf Blöcken/Straßen);
    /// Feldwege/Erde weicher als Wiese; Straßen fest.</summary>
    private float Bodenweich(Vector3 p)
    {
        if (_w == null || MathF.Abs(p.Y - _w.Height(p.X, p.Z)) > 0.25f) return 0f;
        float strasse = _w.RoadMask(p.X, p.Z);
        return (1f - strasse) * (0.6f + 0.4f * _w.DirtMask(p.X, p.Z));
    }

    internal Vehicle SpawnVehicle(VehicleDef def, Vector3 pos, float yaw)
    {
        var v = Vehicle.Create(def, pos, yaw);
        v.Message = m => _hud?.Message(m, _now);
        v.Untergrund = Bodenweich;
        v.Regen = () => _env?.RainAmt ?? 0f;
        v.Laerm = (at, r) => _sim?.Noise(at, r);   // Klingel/Hupe lockt Zombies (Radius je Fahrzeug)
        v.BodenNass = () => _env?.Wetness ?? 0f;
        if (Vehicle.Spuren == null || _spurBild == null || !GodotObject.IsInstanceValid(_spurBild)) SpurenNeu();
        _worldRoot.AddChild(v);
        _vehicles.Add(v);
        return v;
    }

    private void ClearVehicles()
    {
        if (_spurBild != null && GodotObject.IsInstanceValid(_spurBild)) { _spurBild.Setze(null); _spurBild.QueueFree(); }
        _spurBild = null; Vehicle.Spuren = null;
        if (_player?.Riding != null) DismountVehicle();
        foreach (var v in _vehicles) if (GodotObject.IsInstanceValid(v)) v.QueueFree();
        _vehicles.Clear();
    }

    /// <summary>Fahrzeug im Blick (bis 2,6 m), sonst null.</summary>
    private Vehicle LookVehicle()
    {
        if (_player?.Cam == null) return null;
        var from = _player.Cam.GlobalPosition;
        var r = Ray(from, from - _player.Cam.GlobalTransform.Basis.Z * 2.6f);
        if (r.Count == 0) return null;
        var o = r["collider"].AsGodotObject();
        return o is Vehicle v ? v : o is RigidBody3D fg && fg.GetParent() is Vehicle v4 && v4.Fahrgestell == fg ? v4 : null;
    }

    /// <summary>E gedrückt (BeginSearch): absteigen, oder Halten beginnen (kurz = aufsteigen, lang = aufheben). true = verbraucht.</summary>
    private bool VehicleBegin()
    {
        if (_player.Riding != null) { DismountVehicle(); return true; }
        var v = LookVehicle();
        if (v == null) return false;
        _vehHold = v; _vehHoldT = 0f;
        return true;
    }

    /// <summary>Jedes Bild: Halten von E auswerten, Arme auf den Lenker legen.</summary>
    private void VehicleFrame(float dt)
    {
        if (_starterBike && _player.IsOnFloor()) { _starterBike = false; if (!Craft.NichtInDieserVersion.Contains("fahrrad")) SpawnStarterBike(_player.GlobalPosition); }   // 0.43.1: Fahrrad erst in 0.43.2
        _fahrzeugHud?.Setze(_player?.Riding, GameSettings.Current.FahrzeugHud && _playing && !_paused && _window == null, GameSettings.Current.FahrzeugHudGroesse);   // Tacho (Lord 17.12.)
        if (_vehHold != null)
        {
            if (!GodotObject.IsInstanceValid(_vehHold) || _player.Riding != null) _vehHold = null;
            else if (Input.IsActionPressed(Core.SN.S("interagieren")))
            {
                _vehHoldT += dt;
                if (_vehHoldT >= VehiclePickupHold) { PickupVehicle(_vehHold); _vehHold = null; }
            }
            else { MountVehicle(_vehHold); _vehHold = null; }
        }
        // Zittern (Lord 17.12.): Main läuft vor Player._Process; ohne diesen Aufruf rechneten die Arme mit der Kamera des Vorbilds
        // und wanderten danach mit der Kamera vom Griff weg (je Bild um den Kameraweg). Erst Kamera setzen, dann greifen.
        if (_player?.Riding is Vehicle r && _riderArms != null)
        {
            _player.UpdateCam();
            if (_riderBody != null && r.Def.Sattel is Vector3 sattel && GodotObject.IsInstanceValid(_riderBody))
            {
                // Fahrerkörper (Lord 17.12.): erst Körper (Becken, Neigung, Beine), dann Arme an seinen Schultern, dann Oberarme zu den Ellbogen
                r.FussZiele(out var fl, out var fr, out var bl, out var br);
                _riderBody.Setze(sattel, fl, fr, bl, br, r.GriffMitteBild, r.HatLenkrad ? 0f : r.Sim.Steer * RiderArms.SchulterMitLenker, true);
                _riderArms.KoerperSchulter = _riderBody.SchulterMitte;
                _riderArms.Grip(r.GripL, r.GripR, r);
                _riderBody.Oberarme(_riderArms);
            }
            else { _riderArms.KoerperSchulter = null; _riderArms.Grip(r.GripL, r.GripR, r); }
        }
    }

    private void MountVehicle(Vehicle v)
    {
        if (v.Umgekippt) { v.Aufrichten(); _hud.Message($"{v.Def.Name} wieder aufgestellt.", _now); return; }
        if (!v.CanMount(_player, out var why)) { _hud.Message(why, _now); return; }
        if (_seats.Seated) return;
        if (v.Motor && v.Tanken(_player.Inv) is int l && l > 0) _hud.Message($"{l} L Benzin getankt ({v.Benzin:0}/{v.Def.TankLiter:0} L).", _now);
        else if (v.Motor && v.Benzin <= 0f) _hud.Message($"{v.Def.Name}: Tank leer, kein Benzin dabei.", _now);
        v.Mount(_player);
        _player.Riding = v;
        RayExclude.Add(v.Koerper.GetRid());
        _player.Rig.Versteckt = true; _player.Rig.Visible = false;
        _riderArms ??= new RiderArms { Name = "FahrerArme" };
        if (_riderArms.GetParent() == null) _player.Cam.AddChild(_riderArms);
        _riderArms.Visible = true;
        // Körper mit Beinen auf Zweirädern (Lord 17.12.), hängt am Modell und neigt sich mit
        if (v.Def.Sattel != null)
        {
            _riderBody = new RiderBody { Name = "Fahrerkoerper", Reichweite = v.Def.Reichweite, Becken = v.Def.Becken };
            v.ModellWurzel.AddChild(_riderBody);
            _riderArms.MitKoerper = true;
        }
        else _riderArms.MitKoerper = false;
        // Blick beim Aufsteigen in Fahrtrichtung, leicht gesenkt (PC-Bild 16.12.: Blick ging zur Seite)
        var vf = -v.GlobalTransform.Basis.Z;
        _player.SetLook(MathF.Atan2(-vf.X, -vf.Z), -Mathf.DegToRad(v.Def.BlickAufsteigen) + (v.Vierrad ? Player.FahrzeugNicken(v) : v.Def.Sattel != null ? Player.ZweiradNicken(v) : 0f));   // Vierrad am Hang: Blick relativ zur Karosserie (PC 0431e Lada sah zum Dach)
        if (!v.Motor || v.Benzin > 0f) _hud.Message($"{v.Def.Name}: {v.Def.Steuerung}", _now, 6);
    }

    private void DismountVehicle()
    {
        var v = _player.Riding;
        if (v == null) return;
        var foot = v.Dismount();
        _player.Riding = null;
        RayExclude.Remove(v.Koerper.GetRid());
        _player.GlobalPosition = foot;
        _player.Velocity = Vector3.Zero;
        _player.Rig.Versteckt = false; _player.Rig.Visible = true;
        if (_riderArms != null) { _riderArms.Visible = false; _riderArms.KoerperSchulter = null; }
        if (_riderBody != null && GodotObject.IsInstanceValid(_riderBody)) _riderBody.QueueFree();
        _riderBody = null;
    }

    /// <summary>Gepäck öffnen (Rucksack-Taste beim Fahren, Lord 17.12. „Stauraum nach Undead Legacy, wegen Gewicht“): Behälterfenster mit
    /// Plätzen und Traglast; Gewicht über der Traglast bremst das Fahrzeug (Vehicle.TempoFaktor).</summary>
    private bool OpenVehicleStorage(Vehicle v)
    {
        if (v?.Gepaeck == null) return false;
        var c = new UI.Loot.ContainerData
        {
            Box = v.Gepaeck, Title = $"Gepäck {v.Def.Name}", Slots = v.Def.Stauraum, Material = "metall",
            Facts = new()
            {
                ("Traglast", $"{v.Gepaeck.Mass:0.0} / {v.Def.Zuladung:0} kg", v.Gepaeck.Mass > v.Def.Zuladung ? UI.Kit.UiStyle.Bad : null),
                ("Fahren", v.Gepaeck.Mass > v.Def.Zuladung ? $"überladen: höchstens {Vehicle.TempoFaktor(v.Def, v.Gepaeck.Mass) * 100f:0} % Tempo" : $"Anfahren {Vehicle.Lastfaktor(v.Def, v.Gepaeck.Mass) * 100f:0} %", null),
            },
        };
        if (_boxWin == null) _boxWin = new UI.Loot.ContainerWindow(this, c); else _boxWin.Rebind(c);
        _boxPos = v.GlobalPosition;   // Kistenfenster schließt über 4,2 m von _boxPos (PR 101) – sonst ging das Gepäckfenster sofort zu (Code-QS 18.12.)
        OpenWindow(_boxWin);
        return true;
    }

    private void PickupVehicle(Vehicle v)
    {
        if (v.Rider != null) return;
        // wie im Vorbild: mit Gepäck lässt es sich nicht einpacken (Inhalt ginge verloren)
        if (v.Gepaeck != null && v.Gepaeck.Items.Count > 0) { _hud.Message($"{v.Def.Name}: erst das Gepäck ausräumen.", _now); return; }
        if (v.Zustand < v.Def.Haltbarkeit * 0.999f || v.FehlendeTeile() != null)
        {
            // Zustand geht beim Aufheben nicht verloren: nur heile, vollständige Räder als Gegenstand (Zustand je Stück folgt mit 11i)
            _hud.Message($"{v.Def.Name} ist beschädigt und lässt sich nicht einpacken.", _now);
            return;
        }
        _player.Inv.Add(v.Def.Id, 1);
        // Aufkleber lässt sich nicht unbeschädigt ablösen: geht beim Einpacken verloren (Gegenstand trägt keinen Zustand)
        if (v.Aufkleber != null) _hud.Message($"Aufkleber „{Inventory.Defs[v.Aufkleber].Name}“ beim Einpacken abgerissen.", _now);
        // Benzin bleibt nicht im Gegenstand: volle Liter zurück ins Gepäck (wie Abzapfen)
        if (v.Motor && (int)v.Benzin > 0) _player.Inv.Add("benzin", (int)v.Benzin);
        _vehicles.Remove(v);
        v.QueueFree();
        _hud.Message($"{v.Def.Name} aufgehoben.", _now);
    }

    /// <summary>Gürtel/Rucksack: Tank-Aufkleber auf das Fahrzeug im Blick kleben (Lord 15.12.). true = Gegenstand verbraucht.</summary>
    private bool ApplySticker(string id)
    {
        var v = _player.Riding ?? LookVehicle();
        if (v == null) { _hud.Message("Auf ein Motorrad schauen, um den Aufkleber anzubringen.", _now); return false; }
        if (!v.Def.Aufkleber.ContainsKey(id)) { _hud.Message($"Passt nicht auf {v.Def.Name}.", _now); return false; }
        if (v.Aufkleber == id) { _hud.Message("Dieser Aufkleber klebt schon drauf.", _now); return false; }
        string alt = v.Aufkleber;
        v.SetzeAufkleber(id);
        _hud.Message(alt == null ? $"{Inventory.Defs[id].Name} auf den Tank geklebt." : $"Alten Aufkleber abgekratzt, {Inventory.Defs[id].Name} aufgeklebt.", _now);
        return true;
    }

    /// <summary>Gürtel/Rucksack: Fahrzeug 2 m vor der Figur aufstellen (frei und auf Boden), Blickrichtung quer.</summary>
    private bool PlaceVehicle(string id)
    {
        if (!VehicleDef.All.TryGetValue(id, out var def)) return false;
        if (_player.Riding != null) return false;
        var cam = _player.Cam;
        var fwd = -cam.GlobalTransform.Basis.Z; fwd.Y = 0;
        if (fwd.LengthSquared() < 1e-4f) fwd = Vector3.Forward;
        fwd = fwd.Normalized();
        var at = _player.GlobalPosition + fwd * 2f;
        var hit = Ray(at + Vector3.Up * 2f, at + Vector3.Down * 4f);
        if (hit.Count == 0) { _hud.Message("Kein Boden zum Abstellen.", _now); return false; }
        var p = (Vector3)hit["position"] + Vector3.Up * 0.05f;
        // quer zum Blick abstellen (wie man ein Rad hinstellt)
        float yaw = MathF.Atan2(-fwd.X, -fwd.Z) + MathF.PI / 2f;
        var v = SpawnVehicle(def, p, yaw);
        if (v.Blockiert()) { _vehicles.Remove(v); v.QueueFree(); _hud.Message("Kein Platz zum Abstellen.", _now); return false; }
        _hud.Message($"{def.Name} abgestellt. E aufsteigen, E halten aufheben.", _now);
        return true;
    }

    /// <summary>Hinweiszeile beim Blick auf ein Fahrzeug bzw. beim Fahren. Text wird nur neu gebaut, wenn sich eine angezeigte
    /// ganze Zahl ändert (Code-QS 15.12.: 0 B je Bild, LEISTUNG.md).</summary>
    private string VehiclePrompt()
    {
        if (_player.Riding is Vehicle r)
        {
            int kmh = (int)MathF.Round(MathF.Abs(r.Sim.Speed) * 3.6f), pct = (int)MathF.Round(r.Zustand / r.Def.Haltbarkeit * 100f), tank = (int)MathF.Round(r.Benzin * 10f);
            int key = HashCode.Combine(1, r.GetInstanceId(), kmh, pct, tank);
            if (key != _vpKey || _vpText == null)
            {
                _vpKey = key;
                _vpText = $"E: Absteigen · {kmh} km/h · Zustand {pct} %" + (r.Motor ? $" · Tank {tank / 10f:0.0}/{r.Def.TankLiter:0} L" : "");
            }
            return _vpText;
        }
        var v = LookVehicle();
        if (v == null) return null;
        int hold = _vehHold == v && _vehHoldT > 0.1f ? (int)(MathF.Min(1f, _vehHoldT / VehiclePickupHold) * 100f) : -1;
        int t10 = (int)MathF.Round(v.Benzin * 10f);
        bool tankt = v.Motor && v.Benzin < v.Def.TankLiter - 1f && _player.Inv.Count("benzin") > 0;
        int k2 = HashCode.Combine(2, v.GetInstanceId(), hold, v.Fahrbereit, t10, tankt, v.FehlendeTeile() is null, v.Umgekippt);
        if (k2 == _vpKey && _vpText != null) return _vpText;
        _vpKey = k2;
        if (v.Umgekippt && hold < 0) return _vpText = $"E: {v.Def.Name} aufrichten · E halten: aufheben";
        if (hold >= 0) return _vpText = $"{v.Def.Name} aufheben … {hold} %";
        string tank2 = v.Motor ? $" · Tank {t10 / 10f:0.0}/{v.Def.TankLiter:0} L" + (tankt ? " (tankt beim Aufsteigen)" : "") : "";
        return _vpText = v.Fahrbereit ? $"E: Aufsteigen ({v.Def.Name}) · E halten: aufheben{tank2}" : $"{v.Def.Name}: nicht fahrbereit (es fehlt {Vehicle.Teil(v.FehlendeTeile() ?? "")}){tank2}";
    }
    private int _vpKey; private string _vpText;

    private List<VehicleState> ExportVehicles()
    {
        var l = new List<VehicleState>();
        foreach (var v in _vehicles)
        {
            if (!GodotObject.IsInstanceValid(v)) continue;
            var p = v.GlobalPosition;
            l.Add(new VehicleState { Def = v.Def.Id, X = p.X, Y = p.Y, Z = p.Z, Yaw = v.Sim.Yaw, Zustand = v.Zustand, Schmutz = v.Schmutz, Benzin = v.Benzin, Teile = new List<string>(v.Teile), Aufkleber = v.Aufkleber,
                Licht = v.Licht, Gepaeck = v.Gepaeck != null && v.Gepaeck.Items.Count > 0 ? new Dictionary<string, int>(v.Gepaeck.Items) : null,
                GepaeckHaltbar = v.Gepaeck != null && v.Gepaeck.Items.Count > 0 ? v.Gepaeck.ExportDurables() : null });
        }
        return l;
    }

    private void RestoreVehicles(List<VehicleState> list)
    {
        ClearVehicles();
        if (list == null) return;
        foreach (var s in list)
        {
            if (!VehicleDef.All.TryGetValue(s.Def ?? "", out var def)) continue;
            var v = SpawnVehicle(def, new Vector3(s.X, s.Y + 0.05f, s.Z), s.Yaw);
            if (s.Zustand >= 0) v.Zustand = s.Zustand;
            v.Schmutz = s.Schmutz;
            if (s.Benzin >= 0f) v.Benzin = MathF.Min(s.Benzin, def.TankLiter);
            if (s.Teile != null) { v.Teile.Clear(); foreach (var t in s.Teile) v.Teile.Add(t); }
            if (s.Aufkleber != null) v.SetzeAufkleber(s.Aufkleber);
            if (s.Licht) v.SetzeLicht(true);
            if (s.Gepaeck != null && v.Gepaeck != null)
            {
                foreach (var (id, n) in s.Gepaeck) if (Inventory.Defs.ContainsKey(id) && n > 0) v.Gepaeck.Items[id] = n;
                if (s.GepaeckHaltbar != null) v.Gepaeck.LoadDurables(s.GepaeckHaltbar);
            }
        }
    }

    /// <summary>Neue Welt: ein fahrbereites Fundrad am Startort (Master v19 Kap. 11h: „Fahrzeuge stehen in der Welt als Wrack, als unvollständiger
    /// Fund oder selten fahrbereit“). Lage fest aus dem Startpunkt, kein Einfluss auf die Weltgenerierung.</summary>
    private void SpawnStarterBike(Vector3 start)
    {
        foreach (var off in new[] { new Vector3(3.0f, 0, -2.0f), new Vector3(-3.0f, 0, -2.0f), new Vector3(2.5f, 0, 3.0f), new Vector3(-2.5f, 0, 3.0f) })
        {
            var p = start + off;
            var hit = Ray(p + Vector3.Up * 3f, p + Vector3.Down * 8f);
            if (hit.Count == 0) continue;
            p = (Vector3)hit["position"] + Vector3.Up * 0.05f;
            var v = SpawnVehicle(VehicleDef.Fahrrad, p, 0.6f);
            if (!v.Blockiert()) return;
            _vehicles.Remove(v); v.QueueFree();
        }
    }
}
