using System.Collections.Generic;
using System.Diagnostics;

namespace LordSurvival.Power;

/// <summary>Alles zu Strom und Verteidigung einer Welt: Netz, Geschütze, Fallen. Ein Aufruf je Bild (<see cref="Update"/>),
/// intern fester Takt (strom.json takt_hz, Standard 10 Hz). Gemessene CPU-Zeit für docs/LEISTUNG.md Posten
/// „Fallen und Geschütze“ (Budget 0,40 ms) in <see cref="LastTickMs"/>.</summary>
public sealed class PowerWorld
{
    public readonly PowerGrid Grid = new();
    public readonly TurretSystem Turrets = new();
    public readonly TrapSystem Traps = new();
    public readonly TargetSet Targets = new();
    public IDefenseSink Sink;
    /// <summary>Haltbarkeit der Fallen/Türme = Block-HP (Lord 15.12. 13:47). Im Spiel das Blocksystem setzen; ohne Welt der lokale Ersatz.</summary>
    public IBlockHp Blocks { get => Traps.Blocks; set { Traps.Blocks = value; Turrets.Blocks = value; } }
    private float _acc;
    public float Step => 1f / PowerData.D.TickHz;
    public double LastTickMs, MaxTickMs;
    private readonly Stopwatch _sw = new();

    /// <summary>Netz im festen Takt, Fallen und Geschütze jedes Bild (Salven/Feuerabstand brauchen feine Zeit).</summary>
    public void Update(float dt, float daylight, float cloud, float wind, float hour)
    {
        _sw.Restart();
        _acc += dt;
        while (_acc >= Step) { Grid.Tick(Step, daylight, cloud, wind, hour); _acc -= Step; }
        Turrets.Tick(dt, Grid, Targets, Sink);
        Traps.Tick(dt, Grid, Targets, Sink);
        LastTickMs = _sw.Elapsed.TotalMilliseconds;
        if (LastTickMs > MaxTickMs) MaxTickMs = LastTickMs;
    }

    public sealed class State
    {
        public PowerGrid.State Grid;
        public List<TurretSystem.Rec> Turrets;
        public List<TrapSystem.Rec> Traps;
        /// <summary>Nur ohne Blocksystem (Tests): Block-HP des lokalen Ersatzes. Im Spiel speichert das Blocksystem die HP (PieceHp).</summary>
        public List<float> LocalHp;
    }

    public State Save() => new() { Grid = Grid.Save(), Turrets = Turrets.Save(), Traps = Traps.Save(), LocalHp = Blocks is LocalBlockHp l ? new List<float>(l.Hp) : null };

    public static PowerWorld Load(State s)
    {
        var w = new PowerWorld();
        if (s == null) return w;   // alter Spielstand ohne Strom
        var g = PowerGrid.Load(s.Grid);
        var nw = new PowerWorld(g);
        if (s.LocalHp != null) { var l = new LocalBlockHp(); l.Hp.AddRange(s.LocalHp); nw.Blocks = l; }
        nw.Turrets.Load(s.Turrets);
        nw.Traps.Load(s.Traps);
        return nw;
    }

    public PowerWorld() { Blocks = new LocalBlockHp(); }
    private PowerWorld(PowerGrid g) : this() { Grid = g; }
}
