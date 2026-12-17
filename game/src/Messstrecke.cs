using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Env;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>
/// Feste Messstrecke nach Master 10d (Leistungsprüfer, docs/LEISTUNG.md L2–L6, L8-Ersatz):
/// <c>-- --messlauf stadt|dorf|wildnis|regen|blutmond [--sekunden N]</c>.
/// Gleiche Welt (Seed LORD-16), gleicher Kameraweg je Szene, exklusives Vollbild ohne VSync, Grafik Hoch, danach Ende.
/// Die Figur folgt einem festen Weg entlang der Ortsstraßen (bzw. quer durch die Wildnis) und schaut in Laufrichtung.
/// </summary>
public partial class Main
{
    private string _messSzene;
    private MessFahrt _messFahrt;
    private int _messZombies = 120;   // --zombies N: jagende Zombies im Blutmond (Obergrenze der Horde ermitteln)

    private static readonly string[] MessSzenen = { "stadt", "dorf", "wildnis", "regen", "blutmond", "durchquerung", "hordenstart" };
    private bool _messNachtGestartet, _messGespeichert;
    /// <summary>LS_MESSBILD=vergleich (Bild-QS, TA 8.12.): Figur steht still, Horde steht ruhig 12–40 m vor der Kamera, nimmt den Spieler nicht wahr, keine FPS-Anzeige.</summary>
    internal bool MessVergleich;   // einmal beim Start gesetzt, keine Abfrage je Bild
    private double _messNaechsteWelle;
    /// <summary>LS_MESS_KAMPF=1 (Gegner-KI 15.12., L8 mit Zerstörung): im Blutmond-Lauf alle 0,3 s den nächsten Jäger im Umkreis von 20 m
    /// erschlagen (Treffer mit Wucht, Leiche in den Körperpool), alle 0,5 s ein Bauteil nahe der Strecke zerbrechen (Brocken), Gefallene am Rand ersetzen.</summary>
    private bool _messKampf;
    private double _messKampfNext, _messBruchNext, _messKampfLog;
    private int _messKampfTote, _messKampfBrueche, _messBruchIdx;
    private readonly List<(Structure st, int id)> _messBruch = new();
    /// <summary>LS_MESS_RAGDOLL=N (Ragdoll-Messfall, Lord 17.12. „Nur Messfall jetzt“, Master v19 Kap. 10f): im Blutmond-Lauf ein Pool von N echten
    /// Gelenk-Ragdolls (Testkörper zm_mann_mittel, 12 Teile). Wechsel alle 12 s: Explosion (alle N auf einmal, gedeckelt 4 je Schritt)
    /// und nacheinander (alle 0,25 s eine). Ohne die Variable bleibt alles wie bisher (Schalter = Gegenprobe).</summary>
    private int _messRagdoll;
    private LordSurvival.Physics.RagdollPool _messRagPool;
    private double _messRagNext, _messRagLog, _messRagEinzelNext;
    private int _messRagPhase, _messRagEinzel;
    private Rng _messRagRng;

    private void MessstreckeStart(string[] args)
    {
        int i = Array.IndexOf(args, "--messlauf");
        string szene = i >= 0 && i + 1 < args.Length ? args[i + 1].ToLowerInvariant() : "";
        if (Array.IndexOf(MessSzenen, szene) < 0) { GD.PushError($"--messlauf: unbekannte Szene \"{szene}\" (erlaubt: {string.Join(", ", MessSzenen)})"); GetTree().Quit(2); return; }
        _messSzene = szene;
        _messKampf = szene == "blutmond" && OS.GetEnvironment("LS_MESS_KAMPF") == "1";
        if (szene == "blutmond" && int.TryParse(OS.GetEnvironment("LS_MESS_RAGDOLL"), out int rd) && rd > 0) _messRagdoll = Math.Min(rd, 64);
        MessVergleich = szene == "blutmond" && string.Equals(OS.GetEnvironment("LS_MESSBILD"), "vergleich", StringComparison.OrdinalIgnoreCase);
        _autoQuit = true;
        int si = Array.IndexOf(args, "--sekunden");
        if (si >= 0 && si + 1 < args.Length && double.TryParse(args[si + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var sek) && sek >= 10) _autoSeconds = sek;
        int zi = Array.IndexOf(args, "--zombies");
        if (zi >= 0 && zi + 1 < args.Length && int.TryParse(args[zi + 1], out var zn) && zn >= 0) _messZombies = Math.Min(zn, 2000);
        _hud.QualityOpt.Selected = 0;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        StartWorld("LORD-16", null, false);
    }

    /// <summary>Nach dem Weltaufbau: Weg bestimmen, Szene vorbereiten, an den Start setzen, Messung nach geladenem Gelände starten.</summary>
    private async void MessstreckeSetup()
    {
        MessEreignis = MessEreignisMelden;
        var weg = MessWeg(_w, _messSzene, out float tempo);
        if (weg == null) { GD.PushError($"Messstrecke {_messSzene}: kein Weg gefunden (Weglänge unter {MinWegLaenge:0} m)"); GetTree().Quit(3); return; }

        if (_messSzene == "regen")
        {
            _env.Weather = WeatherKind.Regen; _env.Target = WeatherKind.Regen; _env.NextChangeHours = _clock.TotalHours + 100;
            (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(WeatherKind.Regen);
            _env.FogAmt = MathF.Max(_env.FogAmt, EnvController.Params(WeatherKind.Nebel).Item3); _env.Rain.Emitting = true;
        }
        else
        {
            // gleiche Bedingungen je Lauf: klar, Mittag (Blutmond setzt die Uhr unten selbst)
            _env.Weather = WeatherKind.Klar; _env.Target = WeatherKind.Klar; _env.NextChangeHours = _clock.TotalHours + 100;
            if (_clock.GameMinutes % 1440 < 12 * 60) _clock.Skip(12 * 60 - _clock.GameMinutes % 1440);
        }

        var start = weg[0];
        var dir0 = (weg[1] - weg[0]).Normalized();
        await Teleport(new Vector3(start.X, _w.Height(start.X, start.Y) + 0.05f, start.Y), MathF.Atan2(-dir0.X, -dir0.Y), -0.05f);

        if (_messSzene == "blutmond")
        {
            // L8-Ersatz, bis Basis, Fallen, Geschütze und Ragdolls stehen: Blutmondnacht + 120 jagende Zombies nah am Spieler
            if (_bm.NextDay < 0) BloodMoon.Tick(_bm, _w.SeedHash, _clock.GameMinutes, 0, 0, _kills, _quests.Done.Count, out _);
            double t = BloodMoon.NightOf(_bm.NextDay).start + 30;
            if (t > _clock.GameMinutes) _clock.Skip(t - _clock.GameMinutes);
            var r = new Rng(_w.SeedHash ^ 0x108);
            int n = 0;
            bool vergleich = MessVergleich;
            var blick = -dir0; var quer = new Vector2(-blick.Y, blick.X);
            for (int k = 0; k < _messZombies * 10 && n < _messZombies; k++)
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(15f, 60f + MathF.Sqrt(_messZombies) * 2f);
                float x = start.X + MathF.Cos(a) * d, z = start.Y + MathF.Sin(a) * d;
                if (vergleich)
                {
                    // Vergleichsbild: Horde im Blickfeld, 12–40 m vor der Kamera, ±0,6 × Abstand seitlich
                    float dv = r.Range(12f, 40f), sv = r.Range(-0.6f, 0.6f) * dv;
                    x = start.X + blick.X * dv + quer.X * sv; z = start.Y + blick.Y * dv + quer.Y * sv;
                }
                if (_w.Obstacles.Inside(x, z, 0.5f)) continue;
                // als Blutmondgegner markieren (wie Main.SpawnBlood), sonst legt RestRegulars sie zum Nachtbeginn schlafen
                int zi = _sim.Spawn(x, z, _rnd, vergleich ? ZState.Idle : ZState.Chase);
                // Tempo 0: Blutmondgegner kennen den Spieler auch ohne Wahrnehmung, sonst liefen sie trotzdem heran (PC-Lauf F 8.12.)
                if (zi >= 0 && vergleich) { _sim.BloodMark[zi] = 1; _sim.TX[zi] = x; _sim.TZ[zi] = z; _sim.Speed[zi] = 0f; }
                else if (zi >= 0) { _sim.BloodMark[zi] = 1; _sim.TX[zi] = start.X; _sim.TZ[zi] = start.Y; _sim.Timer[zi] = 10f; }
                n++;
            }
        }
        if (_messKampf)
        {
            // zerbrechliche Bauteile im Umkreis von 30 m um die Strecke, nach Weglänge sortiert (einmal vorab, nicht je Bild)
            var schon = new HashSet<(Structure, int)>();
            for (int wi = 0; wi < weg.Count; wi += 4)
                foreach (var st in _structs)
                    foreach (var pc in st.Pieces)
                        if (pc.Alive && !pc.Indestructible && !pc.Detail && pc.Kind != PieceKind.Rubble && new Vector2(pc.C.X, pc.C.Z).DistanceSquaredTo(weg[wi]) < 900f && schon.Add((st, pc.Id)))
                            _messBruch.Add((st, pc.Id));
            GD.Print($"KAMPF Messung: an, {_messBruch.Count} zerbrechliche Bauteile an der Strecke");
        }
        if (_messRagdoll > 0)
        {
            var body = GD.Load<PackedScene>("res://assets/zombies/ragdoll_test/zm_mann_mittel_ragdoll.glb");
            _messRagPool = new LordSurvival.Physics.RagdollPool { Name = "RagdollMessfall", Cap = _messRagdoll, Body = body, Player = _player };
            // LS_MESS_RAGDOLL_UNTEREINANDER=0: Puppen stoßen nur an die Welt, nicht aneinander (A/B für die Haufen-Spitze)
            if (OS.GetEnvironment("LS_MESS_RAGDOLL_UNTEREINANDER") == "0") _messRagPool.Mask = 1u;
            _worldRoot.AddChild(_messRagPool);
            _messRagRng = new Rng(_w.SeedHash ^ 0x4A6D);
            _messRagNext = 0; _messRagPhase = 0;
            GD.Print($"RAGDOLL Messung: an, Pool {_messRagPool.Built}/{_messRagdoll} Puppen, fehlende Teile {_messRagPool.MissingParts}, untereinander {(_messRagPool.Mask != 1u ? "ja" : "nein")}");
        }
        // In allen Szenen unverwundbar: ein Tod (Todesbildschirm) würde Messung und Bilder verfälschen (Stadt-Kurzlauf 7.12.)
        _player.Surv.HealthMax = 1e9f; _player.Surv.Health = 1e9f;

        // Vergleichsbild: stillstehen (gleiche Stellung je Lauf), Blick zur Horde
        _messFahrt = new MessFahrt { Name = "Messfahrt", Weg = weg, Tempo = MessVergleich ? 0f : tempo, Setzen = MessFahrtSetzen };
        AddChild(_messFahrt);
        _hud.Message($"Messstrecke {_messSzene}: Weg {weg.Count} Punkte, {WegLaenge(weg):0} m, Tempo {tempo:0.0} m/s. Messlauf startet nach dem Laden.", _now, 8);
        WaitStreamingThenMeasure("messlauf_" + _messSzene + (_messSzene is "blutmond" or "hordenstart" && _messZombies != 120 ? "_z" + _messZombies : "") + (_messRagdoll > 0 ? "_rd" + _messRagdoll : ""), 0);
    }

    /// <summary>Wird von der Messfahrt je Bild aufgerufen: Figur auf den Weg setzen, Blick in Laufrichtung.</summary>
    internal void MessFahrtSetzen(Vector2 p, Vector2 dir)
    {
        if (!_playing || _player == null) return;
        float y = _w.Height(p.X, p.Y);
        // über Seen/Flüsse an der Oberfläche statt am Grund (Spiel-Thread 8.12.: L9 lief durch den großen See bei x 80 / z 20)
        float wl = _w.WaterLevelAt(p.X, p.Y);
        if (!float.IsNaN(wl) && wl > y) y = wl;
        _player.GlobalPosition = new Vector3(p.X, y + 0.05f, p.Y);
        _player.ResetMotion();
        // Blutmond: die Jäger folgen von hinten → rückwärts gehen und zur Horde schauen (Messbilder sollen die Horde zeigen)
        if (_messSzene is "blutmond" or "hordenstart") dir = -dir;
        _player.SetLook(MathF.Atan2(-dir.X, -dir.Y), -0.05f);
        _player.Surv.Health = _player.Surv.HealthMax;
        if (MessVergleich) _player.Surv.Effects.Clear();   // kein Blutungshinweis/Rotfilter im Vergleichsbild
        if (_messKampf) MessKampfTick(p);
        if (_messRagPool != null) MessRagdollTick(p, dir);
    }

    /// <summary>Ragdoll-Messfall: Explosion (alle auf einmal) und Einzeltote im Wechsel, vor dem Spieler 3–10 m (im Bild).</summary>
    private void MessRagdollTick(Vector2 p, Vector2 dir)
    {
        var pool = _messRagPool;
        if (_now >= _messRagNext)
        {
            _messRagNext = _now + 12;
            _messRagPhase ^= 1;
            if (_messRagPhase == 1)
            {
                // Explosion 6 m vor dem Spieler: alle N im Umkreis 1–4 m darum, radial weg und nach oben
                var c = p + dir * 6f;
                for (int k = 0; k < _messRagdoll; k++)
                {
                    float a = _messRagRng.Range(0, MathF.Tau), d = _messRagRng.Range(1f, 4f);
                    float x = c.X + MathF.Cos(a) * d, z = c.Y + MathF.Sin(a) * d;
                    var imp = new Vector3(MathF.Cos(a) * 5f, 3.5f, MathF.Sin(a) * 5f) * 70f;
                    pool.Request(new Vector3(x, _w.Height(x, z) + 0.05f, z), _messRagRng.Range(0, MathF.Tau), imp, new Vector2(x - p.X, z - p.Y).Length(), 2);
                }
            }
            else { _messRagEinzel = _messRagdoll; _messRagEinzelNext = _now; }
        }
        if (_messRagEinzel > 0 && _now >= _messRagEinzelNext)
        {
            _messRagEinzelNext = _now + 0.25; _messRagEinzel--;
            float a = _messRagRng.Range(-1f, 1f), d = _messRagRng.Range(3f, 10f);
            var f = dir.Rotated(a);
            float x = p.X + f.X * d, z = p.Y + f.Y * d;
            int part = (_messRagEinzel % 3) switch { 0 => 3, 1 => 2, _ => 9 };   // Kopf, Brust, Unterschenkel
            var imp = new Vector3(f.X * 2.5f, 0.6f, f.Y * 2.5f) * 70f;
            pool.Request(new Vector3(x, _w.Height(x, z) + 0.05f, z), MathF.Atan2(-f.X, -f.Y), imp, d, part);
        }
        if (_now >= _messRagLog)
        {
            _messRagLog = _now + 10;
            double phys = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
            GD.Print($"RAGDOLL Messung: aktiv {pool.Active}, wach {pool.Awake}, gestartet {pool.Spawned}, abgelehnt {pool.Denied}, geschlafen {pool.Slept}, wartend {pool.Pending}, Pool-Skript {pool.ScriptMs:0.00} ms/10 s, Godot-Physikschritt jetzt {phys:0.00} ms");
            pool.ScriptMs = 0;
        }
    }

    private void MessKampfTick(Vector2 p)
    {
        if (_now >= _messKampfNext)
        {
            _messKampfNext = _now + 0.3;
            int best = -1; float bd = 400f;
            for (int i = 0; i < ZombieSim.Capacity; i++)
            {
                if (_sim.State[i] != ZState.Chase || _sim.BloodMark[i] == 0) continue;
                float dx = _sim.X[i] - p.X, dz = _sim.Z[i] - p.Y, d2 = dx * dx + dz * dz;
                if (d2 < bd) { bd = d2; best = i; }
            }
            if (best >= 0)
            {
                var dir = new Vector3(_sim.X[best] - p.X, 0, _sim.Z[best] - p.Y);
                _sim.Hit(best, HitZone.Chest, WoundType.Blunt, 70f, dir, _rnd);
                _sim.Damage(best, 1e6f, new Vector3(p.X, 0, p.Y));
                _messKampfTote++;
                // Ersatz am Rand (gleich viele Jäger wie zu Beginn)
                float a = (float)_rnd.NextDouble() * MathF.Tau;
                int zi = _sim.Spawn(p.X + MathF.Cos(a) * 55f, p.Y + MathF.Sin(a) * 55f, _rnd, ZState.Chase);
                if (zi >= 0) { _sim.BloodMark[zi] = 1; _sim.TX[zi] = p.X; _sim.TZ[zi] = p.Y; _sim.Timer[zi] = 10f; }
            }
        }
        if (_now >= _messBruchNext && _messBruch.Count > 0)
        {
            _messBruchNext = _now + 0.5;
            for (int k = 0; k < 64; k++)
            {
                var (st, id) = _messBruch[_messBruchIdx]; _messBruchIdx = (_messBruchIdx + 1) % _messBruch.Count;
                var pc = st.Pieces[id];
                if (!pc.Alive || new Vector2(pc.C.X, pc.C.Z).DistanceSquaredTo(p) > 1600f) continue;
                st.Kill(id); _messKampfBrueche++;
                break;
            }
        }
        if (_now >= _messKampfLog)
        {
            _messKampfLog = _now + 10;
            var cp = _corpsePhys;
            GD.Print($"KAMPF Messung: getötet {_messKampfTote}, Bauteile zerbrochen {_messKampfBrueche}, Leichenkörper aktiv {cp?.Bodies.Active ?? 0} (gestartet {cp?.Bodies.Spawned ?? 0}, abgelehnt {cp?.Bodies.Denied ?? 0}, geschlafen {cp?.Bodies.Slept ?? 0}), Brocken aktiv {cp?.Debris.Active ?? 0} (gestartet {cp?.DebrisSpawned ?? 0}), Flussfeld gelenkt {_sim.FlowSteered}, Neuaufbauten {_sim.Flow.Rebuilds}");
        }
    }

    /// <summary>
    /// Nach dem Messlauf (Lord 7.12.: Bilder von jedem Test für Discord): Leistungsanzeige an, Figur läuft weiter,
    /// drei Spielbilder im Abstand von 2 s als JPG nach tests/results/, dann Ende. Erst nach der Messung, damit das Speichern die Werte nicht stört.
    /// </summary>
    private async void MessBilderUndEnde(string name)
    {
        try
        {
            // LS_MESSBILD=ohne_fps: Vergleichsbilder für die Bild-QS ohne Leistungsanzeige (TA 8.12.)
            if (MessVergleich) _hud.Visible = false;   // Vergleichsbild ohne Meldungen und Anzeigen
            _hud.PerfVisible = !string.Equals(OS.GetEnvironment("LS_MESSBILD"), "ohne_fps", StringComparison.OrdinalIgnoreCase) && !MessVergleich;
            string res = System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results"));
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmm");
            for (int k = 1; k <= 3 && DisplayServer.GetName() != "headless"; k++)
            {
                double until = _now + (k == 1 ? 3 : 2);
                while (_now < until) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var img = GetViewport().GetTexture().GetImage();
                img.SaveJpg(System.IO.Path.Combine(res, $"{name}_{stamp}_bild{k}.jpg"), 0.85f);
            }
            // Leistungsprüfer 10.12. (Lord: Handhaltung nur mit Release-Bild belegt): LS_MESS_WAFFEN=rohr,keule,... rüstet jede Waffe aus,
            // Bild nach 2,5 s Ruhe (waffe_<id>_ruhe.jpg) und in der Schlagphase ~0,4 (waffe_<id>_schlag.jpg). Ohne Variable keine Änderung.
            if (OS.GetEnvironment("LS_MESS_WAFFEN") is { Length: > 0 } mw && DisplayServer.GetName() != "headless" && _player?.Rig != null)
            {
                // Leistungsprüfer 10.12. (Liste P, Regel R): Freezes 44–48 ms je Wechsel lagen genau auf den beiden Messbildern je Waffe
                // (GetImage = GPU-Rücklesen + JPEG-Kodierung). Deshalb zuerst ein Durchgang OHNE Bilder: je Waffe ausrüsten, ruhen, schlagen,
                // Bildzeiten messen → Zeile „WAFFEN Wechselzeit“ (max ms, Bilder > 13,99 / > 33,3 ms) und waffen_wechsel_<stamp>.csv. Danach erst die Bilder.
                var csv = new System.Text.StringBuilder("waffe;phase;bild;bild_ms\n");
                {
                    // Phase „vorlauf“: 1 s nach den drei Spielbildern (bild3 = GetImage, ~40 ms) bis zum ersten Wechsel, damit keine Lücke bleibt
                    var swv = System.Diagnostics.Stopwatch.StartNew(); double lv = 0; int nv = 0; double endev = _now + 1.0;
                    while (_now < endev)
                    {
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                        double j = swv.Elapsed.TotalMilliseconds; csv.Append(System.FormattableString.Invariant($"-;vorlauf;{++nv};{j - lv:0.00}\n")); lv = j;
                    }
                }
                foreach (var raw in mw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    string id = raw.ToLowerInvariant();
                    if (!Craft.IsWeapon(id) || !Inventory.Defs.ContainsKey(id)) continue;
                    if (_player.Inv.Count(id) <= 0) _player.Inv.Add(id, 1);
                    var sw = new System.Diagnostics.Stopwatch(); double maxMs = 0, letzt = 0; int ueber14 = 0, ueber33 = 0, n = 0;
                    async System.Threading.Tasks.Task Messen(double s, string phase)
                    {
                        double ende = _now + s;
                        while (_now < ende)
                        {
                            // Bildzeit = Abstand der Bildsignale; die Uhr läuft durch und wird vor Equip/Swing gesetzt (Code-QS P2:
                            // die Equip-/Swing-Arbeit gehört ins erste gemessene Bild)
                            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                            double jetzt = sw.Elapsed.TotalMilliseconds, ms = jetzt - letzt; letzt = jetzt; n++; maxMs = Math.Max(maxMs, ms);
                            csv.Append(System.FormattableString.Invariant($"{id};{phase};{n};{ms:0.00}\n"));
                            if (ms > 13.99) ueber14++; if (ms > 33.3) ueber33++;
                        }
                    }
                    sw.Restart(); letzt = 0;   // vor Equip: Equip-Zeit liegt im ersten Bild
                    _player.Rig.ErzwingeFaust = false;   // LS_MESS_START_FAUST: erst hier die erste Waffe (erster Ego7-Wechsel liegt in der CSV)
                    _player.Equip(id);
                    GD.Print(System.FormattableString.Invariant($"WAFFEN Equip-Aufruf {id}: {sw.Elapsed.TotalMilliseconds:0.0} ms"));
                    await Messen(1.5, "wechsel");
                    // Swing ohne Neustart: die Uhr läuft seit dem letzten Bildsignal, Swing-Arbeit zählt ins erste Schlagbild
                    _player.Rig.Swing();
                    await Messen(1.5, "schlag");
                    GD.Print($"WAFFEN Wechselzeit {id}: {n} Bilder, max {maxMs:0.0} ms, über 13,99 ms {ueber14}, über 33,3 ms {ueber33} (ohne Messbilder)");
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(res, $"waffen_wechsel_{stamp}.csv"), csv.ToString());
                foreach (var raw in mw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    string id = raw.ToLowerInvariant();
                    if (!Craft.IsWeapon(id) || !Inventory.Defs.ContainsKey(id)) { GD.PushError($"LS_MESS_WAFFEN: unbekannte Waffe {id}"); continue; }
                    if (_player.Inv.Count(id) <= 0) _player.Inv.Add(id, 1);
                    _player.Equip(id);
                    double until = _now + 2.5;
                    while (_now < until) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    GetViewport().GetTexture().GetImage().SaveJpg(System.IO.Path.Combine(res, $"waffe_{id}_{stamp}_ruhe.jpg"), 0.9f);
                    bool los = _player.Rig.Swing();
                    double bis = _now + 1.5;
                    while (_now < bis && _player.Rig.SwingPhase < 0.4f) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    GetViewport().GetTexture().GetImage().SaveJpg(System.IO.Path.Combine(res, $"waffe_{id}_{stamp}_schlag.jpg"), 0.9f);
                    GD.Print($"WAFFEN Messbild {id}: Held {_player.Held}, Schlag {(los ? "ja" : "NEIN")}, Phase {_player.Rig.SwingPhase:0.00}");
                    until = _now + 1.2;
                    while (_now < until) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
            }
        }
        catch (Exception e) { GD.PushError("Messbilder: " + e.Message); }
        GetTree().Quit(0);
    }

    /// <summary>Zusatz für den Kopf der Ergebnisdatei: Endgrafik-Last des Technical Artists (LS_GRAFIK=max[+gi] oder --grafik-max).</summary>
    private static string MessGrafikStufe()
    {
        string env = OS.GetEnvironment("LS_GRAFIK") ?? "";
        bool max = env.StartsWith("max", StringComparison.OrdinalIgnoreCase) || Array.IndexOf(OS.GetCmdlineUserArgs(), "--grafik-max") >= 0;
        return max ? (env.Contains("gi", StringComparison.OrdinalIgnoreCase) ? " + Endgrafik-Last max+gi" : " + Endgrafik-Last max") : "";
    }

    /// <summary>
    /// Je gemessenem Bild (nur Messstrecke): Ereignisse, die im echten Spiel Ruckler auslösen können, absichtlich INNERHALB der Messung.
    /// hordenstart: nach 10 s Sprung in die Blutmondnacht (echter Nachtbeginn mit Ruhemodus und Welle 1), dann alle 2 s 50 Jäger über SpawnBlood bis --zombies.
    /// durchquerung: nach der halben Zeit eine automatische Sicherung (Momentaufnahme im Hauptfaden).
    /// </summary>
    private void MessTick(double t)
    {
        MessEreignisNach();
        if (_messSzene == "hordenstart")
        {
            if (!_messNachtGestartet && t >= 10)
            {
                _messNachtGestartet = true; _messNaechsteWelle = t + 2;
                if (_bm.NextDay < 0) BloodMoon.Tick(_bm, _w.SeedHash, _clock.GameMinutes, 0, 0, _kills, _quests.Done.Count, out _);
                double start = BloodMoon.NightOf(_bm.NextDay).start + 0.5;
                if (start > _clock.GameMinutes) _clock.Skip(start - _clock.GameMinutes);
                WriteLog("messlaeufe.txt", $"{_measureName}: Nachtbeginn bei {t:0.0} s\n", true);
            }
            else if (_messNachtGestartet && t >= _messNaechsteWelle && _messNaechsteWelle > 0)
            {
                _messNaechsteWelle = t + 2;
                int fehlt = _messZombies - MessBlutCount();
                if (fehlt > 0) SpawnBlood(_player.GlobalPosition, Math.Min(50, fehlt)); else _messNaechsteWelle = -1;
            }
        }
        else if (_messSzene == "durchquerung" && !_messGespeichert && t >= _autoSeconds * 0.5)
        {
            _messGespeichert = true;
            SaveNow(false);
        }
    }

    /// <summary>
    /// Leistungsprüfer-Plan 15.12. (Shader-Ruckeln beim ersten Auftauchen): Pipeline-Compilation-Zähler vor und kurz nach dem ersten Treffer,
    /// der ersten Explosion und dem ersten Zombie-Tod, als Zeilen in messlaeufe.txt. Nur während einer Messstrecke gesetzt, sonst null (0 B im Normalbetrieb).
    /// </summary>
    internal static Action<string> MessEreignis;
    private static readonly string[] MessEreignisNamen = { "erster_treffer", "erste_explosion", "erster_zombie_tod" };
    private int _messEreignisMaske, _messNachFrames; private string _messNachName = "";
    private const int MessNachBilder = 3;

    /// <summary>Zählerstand der fünf Pipeline-Compilation-Monitore als Text (Draw und Specialization sind die Schritte, die erst beim ersten Zeichnen anfallen).</summary>
    internal static string PipelineText(double canvas, double mesh, double surface, double draw, double spec)
        => string.Format(System.Globalization.CultureInfo.InvariantCulture, "Canvas {0:0}, Mesh {1:0}, Surface {2:0}, Draw {3:0}, Specialization {4:0}", canvas, mesh, surface, draw, spec);

    /// <summary>Ist das Ereignis neu? Setzt sein Bit in der Maske (Index in MessEreignisNamen), unbekannte Namen zählen nie.</summary>
    internal static bool EreignisNeu(ref int maske, string name)
    {
        int k = Array.IndexOf(MessEreignisNamen, name);
        if (k < 0 || (maske & (1 << k)) != 0) return false;
        maske |= 1 << k; return true;
    }

    private string PipelineJetzt() => PipelineText(
        Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas), Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh),
        Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface), Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw),
        Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization));

    private void MessEreignisMelden(string name)
    {
        if (!_measuring || !EreignisNeu(ref _messEreignisMaske, name)) return;
        WriteLog("messlaeufe.txt", $"{_measureName}: {name} vor: {PipelineJetzt()}\n", true);
        _messNachFrames = MessNachBilder; _messNachName = name;
    }

    /// <summary>Je Bild während der Messung: ein Ereignis wird MessNachBilder Bilder später mit dem neuen Zählerstand nachgetragen.</summary>
    private void MessEreignisNach()
    {
        if (_messNachFrames <= 0 || --_messNachFrames > 0) return;
        WriteLog("messlaeufe.txt", $"{_measureName}: {_messNachName} nach {MessNachBilder} Bildern: {PipelineJetzt()}\n", true);
    }

    // Ruckler-Merkmale je Bild (Bitmaske, ohne Belegung). Gilt für den Zustand des vorigen Bildes, dessen Dauer jetzt gemessen wird.
    private const int RF_Gc0 = 1, RF_Gc1 = 2, RF_Gc2 = 4, RF_Upload = 8, RF_Bevoelkerung = 16, RF_Takt = 32, RF_Speichern = 64,
        RF_Shader = 128, RF_Physik = 256, RF_Knoten = 512, RF_Horde = 1024, RF_Gpu = 2048, RF_Wartet = 4096;
    private static readonly string[] RfNamen = { "gc0", "gc1", "gc2", "upload", "bevoelkerung", "takt", "speichern", "shader", "physik", "knoten", "horde", "gpu", "wartet" };
    private int _frameFlags;
    private double _cpuPrev = -1;
    /// <summary>CPU-Zeit des Hauptfadens im vorigen Bild (ms), −1 = unbekannt. Spalte haupt_cpu.</summary>
    private float _hauptCpu = -1;
    /// <summary>Wanduhr zwischen denselben Abtastpunkten wie haupt_cpu (ms). Godots delta ist durch den Physik-Taktausgleich
    /// gegen die echte Zeit verschoben (Nachtlauf 8.12.: 63 ms CPU in einem „2,2-ms-Bild“, Freeze ein Bild später). Spalte wand_ms.</summary>
    private float _wandMs = -1;
    private long _wandPrev;
    /// <summary>Erstes Messbild wird verworfen (Anlauf, LP-13 PC-Lauf O: immer 25–26 ms).</summary>
    private bool _messAnlauf;

    private int RucklerFlags(int g0, int g1, int g2, double frameMs = 0)
    {
        int f = 0;
        if (g2 != _gc2) f |= RF_Gc2; else if (g1 != _gc1) f |= RF_Gc1; else if (g0 != _gc0) f |= RF_Gc0;
        if (_prevUploads > 0) f |= RF_Upload;
        if (_prevSpawned > 0) f |= RF_Bevoelkerung;
        if (_prevSlow) f |= RF_Takt;
        if (_saving) f |= RF_Speichern;
        double pipe = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh)
                    + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw)
                    + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization);
        if (pipe > _pipePrev && _pipePrev > 0) f |= RF_Shader;
        _pipePrev = pipe;
        if (_physSteps >= 3) f |= RF_Physik;
        double nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        if (Math.Abs(nodes - _nodesPrev) >= 200 && _nodesPrev > 0) f |= RF_Knoten;
        _nodesPrev = nodes;
        if (_prevBlood > 0) f |= RF_Horde;
        // LP-13: Bild lang, Hauptfaden aber kaum gerechnet → gewartet oder verdrängt (Windows, Treiber, Sperre)
        double cpu = ThreadCpu.Ms();
        long jetzt = System.Diagnostics.Stopwatch.GetTimestamp();
        _wandMs = _wandPrev != 0 ? (float)((jetzt - _wandPrev) * 1000.0 / System.Diagnostics.Stopwatch.Frequency) : -1f;
        _wandPrev = jetzt;
        _hauptCpu = cpu >= 0 && _cpuPrev >= 0 ? (float)(cpu - _cpuPrev) : -1f;
        _cpuPrev = cpu;
        // CPU-Zeit und Wanduhr messen dasselbe Fenster; „wartet“ wird gegen die Wanduhr bewertet, nicht gegen Godots delta
        if (_wandMs > 0) frameMs = _wandMs;
        // Unmögliche Werte (CPU-Zeit über Fensterzeit) = Taktsprung/Kernwechsel → unbekannt
        if (frameMs > 0 && _hauptCpu > frameMs * 1.1 + 1.0) _hauptCpu = -1f;
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
        if (gpu > 1000.0) gpu = -1; // Zeitstempel-Ausreißer (PC-Lauf O4: 2596 ms)
        if (gpu > FrameStats.BudgetMs) f |= RF_Gpu;
        // „wartet“ nur bei echten Rucklern und nicht, wenn die GPU das Bild trägt (sonst normales Warten auf die GPU)
        if (WartetMerkmal(frameMs, _hauptCpu, gpu)) f |= RF_Wartet;
        return f;
    }

    /// <summary>LP-13: Bild über der Ruckler-Grenze, Hauptfaden rechnet weniger als die Hälfte, GPU erklärt es nicht.</summary>
    internal static bool WartetMerkmal(double frameMs, double hauptCpu, double gpuMs)
        => hauptCpu >= 0 && frameMs > FrameStats.RucklerMs && hauptCpu < 0.5 * frameMs && gpuMs < 0.5 * frameMs;

    internal static string RucklerText(int f)
    {
        if (f == 0) return "";
        var sb = new System.Text.StringBuilder();
        for (int k = 0; k < RfNamen.Length; k++) if ((f & (1 << k)) != 0) { if (sb.Length > 0) sb.Append('+'); sb.Append(RfNamen[k]); }
        return sb.ToString();
    }

    /// <summary>Die n längsten Bilder mit Sekunde und Merkmalen, für den Ruckler-Bericht (nur am Ende, Belegung egal).</summary>
    internal static string LaengsteBilder(IReadOnlyList<double> ms, IReadOnlyList<int> flags, int n)
    {
        var idx = Enumerable.Range(0, ms.Count).OrderByDescending(i => ms[i]).Take(n).OrderBy(i => i).ToList();
        var zeit = new double[ms.Count]; double acc = 0;
        for (int i = 0; i < ms.Count; i++) { acc += ms[i]; zeit[i] = acc / 1000.0; }
        return string.Join(", ", idx.Select(i => string.Format(CultureInfo.GetCultureInfo("de-DE"), "{0:0.00} ms @ {1:0.0} s [{2}]", ms[i], zeit[i], i < flags.Count ? (RucklerText(flags[i]) is { Length: > 0 } t ? t : "ohne") : "?")));
    }

    /// <summary>Blutmondgegner (BloodMark) zählen, für den Messkopf: trennt Horde von ruhender Ortsbevölkerung (Gegner-KI 8.12.).</summary>
    private int MessBlutCount() { int n = 0; for (int i = 0; i < ZombieSim.Capacity; i++) if (_sim.State[i] != ZState.Free && _sim.BloodMark[i] != 0) n++; return n; }

    /// <summary>Kürzester zulässiger Messweg; darunter bricht der Lauf mit Fehler ab (sonst liefe Aufteilen/MessFahrt endlos).</summary>
    internal const float MinWegLaenge = 1f;

    /// <summary>Messweg und Tempo je Szene, rein aus der Welt (fester Seed → immer derselbe Weg). null, wenn kein brauchbarer Weg entsteht.</summary>
    internal static List<Vector2> MessWeg(WorldGen w, string szene, out float tempo)
    {
        List<Vector2> weg;
        switch (szene)
        {
            case "stadt": weg = OrtsWeg(w, w.Settlements.First(s => s.Type == SettlementType.City), 900f); tempo = 6.5f; break;
            case "wildnis": weg = WildnisWeg(w); tempo = 4.5f; break;
            // Nachladeruckler (Lord 8.12.): im Sprint quer durch die Welt, Dorf → Stadt → fernster Ort, ständig neues Gelände und neue Orte
            case "durchquerung": weg = DurchquerungsWeg(w); tempo = 6.5f; break;
            default: weg = OrtsWeg(w, MessDorf(w), 600f); tempo = szene is "blutmond" or "hordenstart" ? 6.5f : 4.5f; break;
        }
        return weg != null && weg.Count >= 2 ? weg : null;
    }

    /// <summary>Das Dorf mit den meisten Gebäuden (fester Seed → immer dasselbe).</summary>
    private static Settlement MessDorf(WorldGen _w) =>
        _w.Settlements.Where(s => s.Type == SettlementType.Village).OrderByDescending(s => s.Buildings.Count).ThenBy(s => s.Id).FirstOrDefault()
        ?? _w.Settlements.Where(s => s.Type == SettlementType.Town).OrderBy(s => s.Id).First();

    /// <summary>Weg entlang der Ortsstraßen: Straßenstücke im Ort aneinandergereiht, hin und zurück, mindestens <paramref name="minLaenge"/> Meter.</summary>
    private static List<Vector2> OrtsWeg(WorldGen _w, Settlement s, float minLaenge)
    {
        var teile = new List<List<Vector2>>();
        foreach (var road in _w.Roads)
        {
            if (road.Class is RoadClass.Autobahn or RoadClass.Rampe) continue;
            List<Vector2> cur = null;
            foreach (var p in road.Points)
            {
                if (p.DistanceTo(s.Pos) <= s.Radius) { cur ??= new List<Vector2>(); cur.Add(p); }
                else if (cur != null) { if (cur.Count >= 2) teile.Add(cur); cur = null; }
            }
            if (cur != null && cur.Count >= 2) teile.Add(cur);
        }
        var weg = new List<Vector2>();
        foreach (var t in teile.OrderByDescending(WegLaenge).Take(6))
        {
            if (weg.Count > 0) { var last = weg[^1]; if (t[^1].DistanceTo(last) < t[0].DistanceTo(last)) t.Reverse(); }
            weg.AddRange(t);
        }
        if (weg.Count < 2) { weg.Add(s.Pos + new Vector2(-s.Radius * 0.6f, 0)); weg.Add(s.Pos + new Vector2(s.Radius * 0.6f, 0)); }
        return Aufteilen(weg, minLaenge);
    }

    /// <summary>Durchquerung: Dorf → Stadt → der von der Stadt fernste Ort, gerade Stücke, Punkte alle 2 m.</summary>
    private static List<Vector2> DurchquerungsWeg(WorldGen _w)
    {
        var dorf = MessDorf(_w);
        var stadt = _w.Settlements.First(s => s.Type == SettlementType.City);
        var fern = _w.Settlements.OrderByDescending(s => s.Pos.DistanceTo(stadt.Pos)).ThenBy(s => s.Id).First();
        return Aufteilen(new List<Vector2> { dorf.Pos, stadt.Pos, fern.Pos }, 0);
    }

    /// <summary>Wildnis: gerade Strecke von 400 m dort, wo der Abstand zu allen Orten am größten ist (Wald, Fernsicht).</summary>
    private static List<Vector2> WildnisWeg(WorldGen _w)
    {
        Vector2 best = Vector2.Zero; float bestD = -1;
        float size = _w.Cfg.Size * 0.5f;
        for (float x = -size * 0.8f; x <= size * 0.8f; x += 128)
            for (float z = -size * 0.8f; z <= size * 0.8f; z += 128)
            {
                var p = new Vector2(x, z);
                float d = _w.Settlements.Min(s => p.DistanceTo(s.Pos) - s.Radius);
                if (d > bestD) { bestD = d; best = p; }
            }
        var weg = new List<Vector2>();
        for (int k = 0; k <= 40; k++) weg.Add(best + new Vector2(-200 + k * 10f, 0));
        return Aufteilen(weg, 0);
    }

    internal static float WegLaenge(List<Vector2> w) { float l = 0; for (int k = 1; k < w.Count; k++) l += w[k - 1].DistanceTo(w[k]); return l; }

    /// <summary>Punkte alle 2 m, dann hin und zurück anhängen, bis die Mindestlänge erreicht ist. null bei Weglänge unter 1 m.</summary>
    internal static List<Vector2> Aufteilen(List<Vector2> w, float minLaenge)
    {
        if (w == null || w.Count < 2) return null;
        float laenge = WegLaenge(w);
        if (laenge < MinWegLaenge) return null;   // alle Punkte gleich (z. B. Radius 0): sonst Endlosschleife
        var o = new List<Vector2> { w[0] };
        for (int k = 1; k < w.Count; k++)
        {
            float d = w[k - 1].DistanceTo(w[k]);
            int n = Math.Max(1, (int)MathF.Ceiling(d / 2f - 1e-4f));   // Abstand ≤ 2 m (Abrunden gab bis 4 m)
            for (int j = 1; j <= n; j++) o.Add(w[k - 1].Lerp(w[k], j / (float)n));
        }
        var hin = new List<Vector2>(o);
        float gesamt = laenge;   // einmal gerechnet, je Durchgang um eine Strecke erhöht
        while (gesamt < minLaenge) { hin.Reverse(); o.AddRange(hin.Skip(1)); gesamt += laenge; }
        return o;
    }
}

/// <summary>Bewegt die Figur gleichmäßig entlang des Messwegs (hin und zurück, endlos). Keine Speicherbelegung je Bild.</summary>
public partial class MessFahrt : Node
{
    public List<Vector2> Weg;
    public float Tempo;
    /// <summary>Ziel je Bild (Position, Blickrichtung); im Spiel Main.MessFahrtSetzen. Einmal gesetzt, keine Belegung je Bild.</summary>
    public Action<Vector2, Vector2> Setzen;
    private int _i;
    private float _laenge = -1;
    private float _t;
    private int _richtung = 1;

    public override void _Process(double delta)
    {
        if (Weg == null || Weg.Count < 2) return;
        if (_laenge < 0) _laenge = Main.WegLaenge(Weg);
        if (_laenge < Main.MinWegLaenge) return;   // Weg ohne Länge: nicht bewegen statt Endlosschleife
        float rest = Tempo * (float)delta;
        for (int guard = 0; rest > 0 && guard < 4 * Weg.Count + 8; guard++)
        {
            int j = _i + _richtung;
            if (j < 0 || j >= Weg.Count) { _richtung = -_richtung; continue; }
            float seg = Weg[_i].DistanceTo(Weg[j]);
            float frei = seg * (1 - _t);
            if (rest < frei || seg < 1e-4f) { _t += seg < 1e-4f ? 1 : rest / seg; rest = 0; if (_t >= 1) { _i = j; _t = 0; } }
            else { rest -= frei; _i = j; _t = 0; }
        }
        int n = Math.Clamp(_i + _richtung, 0, Weg.Count - 1);
        var a = Weg[_i]; var b = Weg[n];
        var dir = b - a; if (dir.LengthSquared() < 1e-6f) dir = new Vector2(0, 1);
        Setzen?.Invoke(a.Lerp(b, _t), dir.Normalized());
    }
}
