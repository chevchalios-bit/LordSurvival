using System;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vorschau Platzhalter-Aussehen je Zombie-Art (Lord 17.12.) mit dem Spiel-Renderer (VAT, MultiMesh, Shader wie im Spiel).
/// Aufruf über SpielVorschau: --klasse LordSurvival.Render.ZombieArtenVorschau --nur-eigene --kamera …
/// LS_ZA_GRUPPE = 0…4: sieben Arten in einer Reihe (z = 0, Abstand 1,6 m, Blick nach −Z), nach Häufigkeit am Ort sortiert;
/// 5: Varianten (keine, Feral, Radiated, Charged, Infernal) an Boe und Soldat; LS_ZA_TINT: Tönung (Körper und Farbvariante), Standard 0.
/// </summary>
public partial class ZombieArtenVorschau : Node3D
{
    private ZombieSim _sim;
    private ZombieRenderer _zr;
    public static int[] Reihenfolge()
    {
        var a = ZombieSpecies.All;
        return Enumerable.Range(0, a.Length).OrderByDescending(i => a[i].WeightPlace.Values.Sum()).ThenBy(i => a[i].Id).ToArray();
    }

    public override void _Ready()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        _sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        _zr = new ZombieRenderer();
        _zr.InitModels(_sim, ZombieVatSet.Load());
        AddChild(_zr);
        int g = int.TryParse(OS.GetEnvironment("LS_ZA_GRUPPE"), out var gg) ? gg : 0;
        int tint = int.TryParse(OS.GetEnvironment("LS_ZA_TINT"), out var tt) ? tt : 0;
        var rnd = new Random(5);
        void Put(float x, int species, int variant)
        {
            int i = _sim.Spawn(x, 0, rnd, ZState.Idle, -1, long.MinValue, (byte)species, (byte)variant);
            _sim.Y[i] = 0; _sim.PX[i] = x; _sim.PY[i] = 0; _sim.PZ[i] = 0;
            _sim.Heading[i] = MathF.PI; _sim.Tint[i] = (byte)tint; _sim.Moving[i] = 0; _sim.AttackCd[i] = 0;
            _sim.Scale[i] = ZombieSpecies.StatOf((byte)species, (byte)variant).Size;
            GD.Print($"[ZombieArtenVorschau] x={x:0.0} {ZombieSpecies.All[species].Name} Variante {ZombieSpecies.VariantOf(variant).Name}");
        }
        if (g < 5)
        {
            var r = Reihenfolge();
            for (int k = 0; k < 7 && g * 7 + k < r.Length; k++) Put(4.8f - k * 1.6f, r[g * 7 + k], 0);
        }
        else
        {
            int soldat = Array.FindIndex(ZombieSpecies.All, a => a.Id == "zombieSoldier");
            for (int v = 0; v < 5; v++) { Put(4.0f - v * 2.0f, 0, v); Put(4.0f - v * 2.0f - 0.8f, soldat, v); }
        }
    }

    public override void _Process(double delta)
    {
        var cam = GetViewport().GetCamera3D();
        if (cam != null) _zr.Refresh(cam);
    }
}
