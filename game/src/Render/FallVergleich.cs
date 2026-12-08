using System;
using Godot;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vergleichsbild für die Ober-QS-Auflage 2 zu PR #25: gleiche Szene und Kamera auf main und auf dem PR-Stand, alter VAT-Satz.
/// Links: Leiche im Fallen (0,5 s) und liegend (5 s), wie auf main. Rechts (nur PR-Stand): lebender Zombie nach Treffer im Fallen (0,5 s) und liegend (2,4 s).
/// </summary>
public partial class FallVergleich : Node3D
{
    private ZombieSim _sim;
    private ZombieRenderer _zr;

    public override void _Ready()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        _sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        _zr = new ZombieRenderer();
        _zr.InitModels(_sim, ZombieVatSet.Load());
        AddChild(_zr);
        var rnd = new Random(5);
        int Put(float x, float z)
        {
            int i = _sim.Spawn(x, z, rnd);
            _sim.Y[i] = 0; _sim.PX[i] = x; _sim.PY[i] = 0; _sim.PZ[i] = z;
            _sim.Heading[i] = MathF.PI; _sim.Tint[i] = 7; _sim.Scale[i] = 1f; _sim.State[i] = ZState.Idle; _sim.Moving[i] = 0;
            return i;
        }
        _sim.Kill(Put(-3f, 0f)); _sim.Kill(Put(-1f, 0f));
        _sim.Corpses[0].Age = 0.5f; _sim.Corpses[1].Age = 5f;
        // lebende Zombies nach Treffer (Trefferreaktion 10f)
        int a = Put(1f, 0f); _sim.React[a] = ReactKind.Down; _sim.ReactT[a] = 0.5f; _sim.ReactLen[a] = 3f; _sim.FallHeading[a] = MathF.PI;
        int b = Put(3f, 0f); _sim.React[b] = ReactKind.Down; _sim.ReactT[b] = 2.4f; _sim.ReactLen[b] = 3f; _sim.FallHeading[b] = MathF.PI;
    }

    public override void _Process(double delta)
    {
        var cam = GetViewport().GetCamera3D();
        if (cam != null) _zr.Refresh(cam);
    }
}
