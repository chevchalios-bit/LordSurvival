using System;
using System.Globalization;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Env;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>
/// Feste Testwelt (Lord 8.12.): <c>-- --testwelt [--horde-nach M]</c>. Immer Seed LORD-16 (wie Messstrecke und Rauchtest),
/// Start zwischen dem Dorf und dem nächstgelegenen Hof, 8 Uhr, klares Wetter. Nach M echten Minuten (Standard 5, 0 = aus)
/// beginnt sofort eine Blutmondnacht (Hordennacht). QS, Beta-Test, Nachtlauf und Lord spielen so immer dieselbe Szene.
/// Fehlerberichte nennen Seed und Position, damit jeder Fund hier nachgestellt werden kann.
/// </summary>
public partial class Main
{
    internal const string TestweltSeed = "LORD-16";
    /// <summary>Weltversion des 3-Uhr-Nachtlaufs: der aktuelle Weltstand mit den Bau-Thread-POIs (Musterhaus, Bauernhaus, Scheune). Spielerwelten bleiben auf WorldConfig.GeneratorVersion
    /// (ls-gen-3.0, bit-gleich); LS_NACHT_GEN=ls-gen-3.0 stellt den Nachtlauf zurück (Lord 11.12.).</summary>
    internal const string NachtlaufGenerator = "ls-gen-3.2";
    internal static string NachtlaufGeneratorWahl()
    {
        string e = System.Environment.GetEnvironmentVariable("LS_NACHT_GEN");
        return !string.IsNullOrEmpty(e) && WorldConfig.Supported.Contains(e) ? e : NachtlaufGenerator;
    }
    private bool _nlWelt;
    private bool _testwelt, _testweltStartOffen;
    /// <summary>Echte Sekunden bis zur Hordennacht (0 = aus); läuft nur im Spiel, nicht im Menü oder in der Pause.</summary>
    private double _testweltHordeNach;
    private Settlement _testDorf, _testHof;

    private void TestweltStart(string[] args)
    {
        _testwelt = true; _testweltStartOffen = true;
        _ladezeitLauf = args.Contains("--ladezeit");
        double min = _ladezeitLauf ? 0 : 5;
        int i = Array.IndexOf(args, "--horde-nach");
        if (i >= 0 && i + 1 < args.Length && double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var m) && m >= 0) min = m;
        _testweltHordeNach = min * 60;
        StartWorld(TestweltSeed, null, false);
    }

    /// <summary>Dorf mit den meisten Gebäuden (wie die Messstrecke) und der Hof, der ihm am nächsten liegt. Fester Seed → immer dieselben.</summary>
    internal static (Settlement dorf, Settlement hof) TestweltOrte(WorldGen w)
    {
        var dorf = MessDorf(w);
        var hof = w.Settlements.Where(s => s.Type == SettlementType.Farm).OrderBy(s => s.Pos.DistanceTo(dorf.Pos)).ThenBy(s => s.Id).FirstOrDefault();
        return (dorf, hof);
    }

    /// <summary>Startplatz: auf der Linie Hof → Dorf, 25 m vor dem Dorfrand (bei nahem Hof in der Mitte), auf festem Boden.</summary>
    internal static Vector2 TestweltStartplatz(WorldGen w, Settlement dorf, Settlement hof)
    {
        if (hof == null) return dorf.Pos + new Vector2(dorf.Radius + 25f, 0);
        var d = dorf.Pos - hof.Pos;
        float abstand = d.Length();
        var richtung = abstand > 1e-3f ? d / abstand : new Vector2(1, 0);
        float vomHof = MathF.Max(hof.Radius + 10f, MathF.Min(abstand * 0.5f, abstand - dorf.Radius - 25f));
        var p = hof.Pos + richtung * vomHof;
        // nicht in einem Hindernis (Gebäude, Zaun) beginnen: seitlich ausweichen
        for (int k = 0; k < 16 && w.Obstacles.Inside(p.X, p.Y, 0.6f); k++) p += new Vector2(-richtung.Y, richtung.X) * 2f;
        return p;
    }

    /// <summary>Aus StartWorld nach dem Spielerstart (nur neue Testwelt, nicht beim Laden): Figur an den festen Platz, 8 Uhr, klar.</summary>
    private async void TestweltSetup()
    {
        (_testDorf, _testHof) = TestweltOrte(_w);
        var p = TestweltStartplatz(_w, _testDorf, _testHof);
        _env.Weather = WeatherKind.Klar; _env.Target = WeatherKind.Klar;
        (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(WeatherKind.Klar);
        double tag = _clock.GameMinutes % 1440;
        if (tag < 8 * 60) _clock.Skip(8 * 60 - tag);
        var blick = (_testDorf.Pos - p).Normalized();
        await Teleport(new Vector3(p.X, _w.Height(p.X, p.Y) + 0.3f, p.Y), MathF.Atan2(-blick.X, -blick.Y), 0f);
        _spawn = p;
        string horde = _testweltHordeNach > 0 ? $" Hordennacht in {_testweltHordeNach / 60:0.#} min." : "";
        _hud.Message($"Testwelt {TestweltSeed}: vor dir {_testDorf.Name}, hinter dir {_testHof?.Name ?? "kein Hof"}.{horde}", _now, 10);
        GD.Print($"TESTWELT: Seed {TestweltSeed}, Dorf {_testDorf.Name} ({_testDorf.Pos}), Hof {_testHof?.Name} ({_testHof?.Pos}), Start {p}");
    }

    /// <summary>Zählt echte Spielzeit herunter und startet dann sofort die Blutmondnacht (Physiktakt, ohne Belegung).</summary>
    private void TestweltHordeTick(double delta)
    {
        if (!_playing || _paused || _busy || _w == null) return;
        _testweltHordeNach -= delta;
        if (_testweltHordeNach > 0) return;
        _testweltHordeNach = 0;
        HordennachtJetzt();
    }

    /// <summary>Sofort in eine Blutmondnacht springen (Testwelt, Debug-Menü, Nachtlauf): heutige Nacht wird Blutmond, Uhr auf 22 Uhr.</summary>
    internal void HordennachtJetzt()
    {
        if (_bm.ActiveDay >= 0) return;
        double jetzt = _clock.GameMinutes;
        int tag = BloodMoon.DayOf(jetzt);
        if (jetzt >= BloodMoon.NightOf(tag).start) tag++;   // schon nach 22 Uhr: die nächste Nacht
        _bm.NextDay = tag; _bm.Warned = false;
        if (_bm.DoneDay == tag) _bm.DoneDay = -1;
        double t = BloodMoon.NightOf(tag).start + 0.5;
        if (t > jetzt) _clock.Skip(t - jetzt);
        _hud.Message("Test: Die Hordennacht beginnt jetzt.", _now, 4);
    }
}
