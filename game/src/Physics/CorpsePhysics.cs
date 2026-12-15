using System;
using Godot;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Physics;

/// <summary>Lesezugriff auf belegte Pool-Plätze (BodyPool im Spiel, Attrappe im Test).</summary>
public interface IPoolView
{
    bool IsBusy(int i);
    int Owner(int i);
    Vector3 Pos(int i);
    float Yaw(int i);
}

/// <summary>Körper für eine Leiche holen/freigeben (ZombieSim.Kill, Ring-Überlauf, Clear).</summary>
public interface ICorpseBodies
{
    /// <summary>Platz im Pool für Leiche corpse an (x,y,z) mit Blickrichtung heading und Stoß kick (Richtung × Wucht), sonst -1.</summary>
    int Take(int corpse, float x, float y, float z, float heading, Vector2 kick);
    void Free(int slot, int corpse);
}

/// <summary>
/// Verbindet den Körperpool (BodyPool) mit den Leichen der ZombieSim und mit zerstörten Bauteilen (Master v19 Kap. 10f, 04d):
/// die nächsten Gefallenen werden vom Treffer weggestoßen, rutschen Hänge hinab und fallen über Kanten; zerbrochene Bauteile
/// werfen Brocken im Material des Bauteils ab. Feste Obergrenzen (Einstellung „Leichen- und Trümmerphysik“), ruhende Körper
/// frieren ein, 0 B Speicherbelegung je Bild. Die VAT-Leiche zeigt weiter Umfallen und Liegen; die Puppe trägt Lage und Richtung.
/// </summary>
public partial class CorpsePhysics : Node3D, ICorpseBodies
{
    /// <summary>Halbe Höhe des Leichenkastens: Pool-Mitte liegt so weit über dem Boden der Figur.</summary>
    public const float CorpseHalfH = 0.17f;
    public BodyPool Bodies, Debris;
    public ZombieSim Sim;
    /// <summary>Spielerlage für Abstand/Verdrängung (einmal gesetzt, kein Lambda je Bild).</summary>
    public Node3D Player;
    public long DebrisSpawned;

    public static CorpsePhysics Create(ZombieSim sim, int corpses, int debris)
    {
        var cp = new CorpsePhysics { Name = "Koerperphysik", Sim = sim };
        cp.Bodies = new BodyPool
        {
            Name = "Leichen", Cap = Math.Max(0, corpses), LockTilt = true, Mass = 70f, MaxLife = 10f, RestSec = 1.2f,
            Shape = new BoxShape3D { Size = new Vector3(0.55f, CorpseHalfH * 2f, 1.7f) },
        };
        cp.Debris = new BodyPool
        {
            Name = "Truemmer", Cap = Math.Max(0, debris), Mass = 18f, MaxLife = 8f, RestSec = 1.0f, MaxDist = 35f,
            Shape = new BoxShape3D { Size = new Vector3(0.36f, 0.24f, 0.30f) },
            Look = new BoxMesh { Size = new Vector3(0.36f, 0.24f, 0.30f) },
        };
        cp.AddChild(cp.Bodies); cp.AddChild(cp.Debris);
        if (corpses > 0) sim.CorpseBodies = cp;
        return cp;
    }

    /// <summary>Stoß in kg·m/s aus Treffer-Wucht (Impulse ≈ 1 = kräftiger Schlag): 1,6 m/s je Wucht, höchstens 7 m/s, etwas nach oben.</summary>
    public static Vector3 KickImpulse(Vector2 kick, float mass)
    {
        float w = kick.Length();
        if (w < 1e-4f) return Vector3.Zero;
        float v = MathF.Min(7f, 1.6f * w);
        var d = kick / w;
        return new Vector3(d.X * v, 0.35f * v, d.Y * v) * mass;
    }

    public int Take(int corpse, float x, float y, float z, float heading, Vector2 kick)
    {
        if (Player == null || Bodies == null) return -1;
        var pp = Player.GlobalPosition;
        float dist = new Vector2(x - pp.X, z - pp.Z).Length();
        return Bodies.Spawn(new Vector3(x, y + CorpseHalfH + 0.02f, z), new Basis(Vector3.Up, heading), KickImpulse(kick, Bodies.Mass), dist, corpse);
    }

    public void Free(int slot, int corpse) { if (Bodies != null && Bodies.IsBusy(slot) && Bodies.Owner(slot) == corpse) Bodies.Release(slot); }

    /// <summary>Lage der Puppen in die Leichen schreiben; Leichen, deren Platz frei oder neu belegt ist, liegen ab jetzt fest.</summary>
    public static int Sync(ZombieSim.Corpse[] corpses, int count, IPoolView pool, float halfH)
    {
        int moved = 0;
        for (int c = 0; c < count; c++)
        {
            ref var k = ref corpses[c];
            if (k.Body <= 0) continue;
            int s = k.Body - 1;
            if (!pool.IsBusy(s) || pool.Owner(s) != c) { k.Body = 0; continue; }
            var p = pool.Pos(s);
            k.X = p.X; k.Y = p.Y - halfH; k.Z = p.Z; k.Heading = pool.Yaw(s);
            moved++;
        }
        return moved;
    }

    private Action<Structure, Piece> _hook;
    public override void _EnterTree() { if (Debris != null && Debris.Cap > 0) Structure.Broken = _hook ??= OnPieceBroken; }

    public override void _ExitTree()
    {
        if (_hook != null && Structure.Broken == _hook) Structure.Broken = null;   // neue Welt kann schon eingehängt sein
        if (Sim != null && Sim.CorpseBodies == this) Sim.CorpseBodies = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player == null) return;
        var pp = Player.GlobalPosition;
        float dt = (float)delta;
        if (Bodies.Active > 0) { Bodies.Tick(dt, pp); Sync(Sim.Corpses, Sim.CorpseCount, Bodies, CorpseHalfH); }
        if (Debris.Active > 0) Debris.Tick(dt, pp);
    }

    /// <summary>Bauteil zerbrochen (Structure.Broken): ein Brocken im Material des Teils fliegt vom Spieler weg und fällt.</summary>
    public void OnPieceBroken(Structure st, Piece p)
    {
        if (Player == null || p.Detail || p.Kind == PieceKind.Rubble || p.Mat is Mat.Carpet or Mat.Glass) return;
        var pp = Player.GlobalPosition;
        var at = p.C + new Vector3(0f, p.Kind == PieceKind.Shaped ? 0f : MathF.Min(p.S.Y * 0.5f, 1.5f), 0f);
        float dist = new Vector2(at.X - pp.X, at.Z - pp.Z).Length();
        // Richtung vom Spieler weg, Streuung aus der Teilnummer (ohne Zufallsobjekt, gleiches Teil = gleicher Wurf)
        uint h = (uint)p.Id * 2654435761u;
        float a = (h & 1023) / 1023f * 1.2f - 0.6f;
        var away = new Vector2(at.X - pp.X, at.Z - pp.Z);
        away = away.LengthSquared() > 1e-4f ? away.Normalized().Rotated(a) : new Vector2(MathF.Cos(a), MathF.Sin(a));
        var imp = new Vector3(away.X * 2.2f, 1.4f + ((h >> 10) & 255) / 255f, away.Y * 2.2f) * Debris.Mass;
        var basis = new Basis(Vector3.Up, ((h >> 18) & 1023) / 1023f * MathF.Tau);
        var look = Structure.Mats != null ? Structure.MatFor(Structure.MatKey(p)) : null;   // ohne Materialaufbau (Test) grau
        if (Debris.Spawn(at, basis, imp, dist, p.Id, look) >= 0) DebrisSpawned++;
    }
}
