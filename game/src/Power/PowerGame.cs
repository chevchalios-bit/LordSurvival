using System;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Power;

/// <summary>
/// Einbau Strom/Fallen/Geschütze ins Spiel (Master v19 S22, 10g): verbindet <see cref="PowerWorld"/> mit Zombies (Ziele, Treffer,
/// Trefferreaktion), Spieler (Ziel „Selbst“), Bausystem (Block-HP, Blockschaden, Sichtlinie über die Hindernisse) und Spielstand.
/// Ein Objekt je Spielwelt, kein Lambda/keine Liste im Takt (0 B je Bild).
/// </summary>
public sealed class PowerGame : IDefenseSink
{
    /// <summary>Ziel-Id des Spielers in <see cref="TargetSet"/> (Zombies nutzen ihren Sim-Index &lt; 6000).</summary>
    public const int PlayerId = TargetSet.MaxId - 1;
    /// <summary>Ziele nur im geladenen Umkreis um den Spieler (7 Days: Geschütze arbeiten nur in geladenen Chunks).</summary>
    public const float ActiveRadius = 96f;
    /// <summary>Brand: Schaden je Sekunde (Annahme wie UL-Brennen 5/s, Flammenfalle brand_s).</summary>
    public const float BurnDps = 5f;

    public PowerWorld World { get; private set; }
    private readonly ZombieSim _sim;
    private readonly BaseBuilder _build;
    private readonly WorldGen _w;
    private readonly Random _rnd = new(0x57A0);
    private readonly float[] _burn = new float[TargetSet.MaxId];
    private Vector3 _player;
    /// <summary>Schaden am Spieler (Fallen treffen alles, Geschütze nur bei Zielwahl „Selbst“).</summary>
    public Action<float> PlayerHit;
    public int Kills, BlockHits;

    public PowerGame(WorldGen w, ZombieSim sim, BaseBuilder build)
    {
        _w = w; _sim = sim; _build = build;
        World = new PowerWorld { Sink = this, Blocks = new BuildBlockHp(build) };
        Array.Fill(_nodeRec, -1);
        PowerData.RegisterItems(Inventory.Defs);
    }

    public bool Any => World.Turrets.Count > 0 || World.Traps.Count > 0 || World.Grid.Count > 0;

    /// <summary>Gerät als Block setzen und anmelden (Falle oder Geschütz). Gibt Fallen-/Turm-Index zurück oder -1.</summary>
    public int Place((int x, int y, int z) cell, string device, BMat mat, float yawDeg, bool grounded, int owner = 0)
    {
        int rec = _build.AddDevice(cell, device, mat, grounded);
        if (rec < 0) return -1;
        float x = cell.x + 0.5f, y = cell.y, z = cell.z + 0.5f;
        foreach (var t in PowerData.D.Turrets) if (t.Id == device) return World.Turrets.Add(device, World.Grid, x, y, z, yawDeg, owner, rec);
        return World.Traps.Add(device, World.Grid, x, y, z, yawDeg, rec);
    }

    private readonly int[] _nodeRec = new int[PowerGrid.Capacity];

    /// <summary>Erzeuger/Speicher als Block setzen (Generator, Solar, Wind, Batterie). Gibt den Netzknoten zurück oder -1.</summary>
    public int PlaceNode((int x, int y, int z) cell, string device, BMat mat, bool grounded)
    {
        bool battery = false, source = false;
        foreach (var b in PowerData.D.Batteries) if (b.Id == device) battery = true;
        foreach (var b in PowerData.D.Sources) if (b.Id == device) source = true;
        if (!battery && !source) return -1;
        int rec = _build.AddDevice(cell, device, mat, grounded);
        if (rec < 0) return -1;
        float x = cell.x + 0.5f, y = cell.y, z = cell.z + 0.5f;
        int n = battery ? World.Grid.AddBattery(device, x, y, z) : World.Grid.AddSource(device, x, y, z);
        _nodeRec[n] = rec;
        return n;
    }

    /// <summary>Gerät setzen, gleich welcher Art. Ergebnis: Meldung für den Spieler oder null bei Erfolg.</summary>
    public string PlaceAny((int x, int y, int z) cell, string device, float yawDeg, bool grounded)
    {
        if (_build.Occupied(cell)) return "hier steht schon etwas";
        int r = PlaceNode(cell, device, BMat.Stahl, grounded);
        if (r < 0) r = Place(cell, device, BMat.Stahl, yawDeg, grounded);
        return r < 0 ? "kann hier nicht aufgestellt werden" : null;
    }

    /// <summary>Leitung zur nächsten Stromquelle (Erzeuger/Batterie/Relais) in Reichweite – vorläufig bis zum Kabelwerkzeug (UL Wire Tool).</summary>
    public string ConnectNearest(int node)
    {
        var g = World.Grid; int best = -1; float bd = float.MaxValue;
        for (int i = 0; i < g.Count; i++)
        {
            if (i == node || g.Removed[i] || !(PowerGrid.IsSource(g.Kind[i]) || g.Kind[i] == PKind.Relay || PowerGrid.IsGate(g.Kind[i]))) continue;
            float dx = g.X[i] - g.X[node], dy = g.Y[i] - g.Y[node], dz = g.Z[i] - g.Z[node], d = dx * dx + dy * dy + dz * dz;
            if (d < bd) { bd = d; best = i; }
        }
        if (best < 0) return "keine Stromquelle in der Nähe";
        g.Disconnect(node);
        return g.Connect(best, node, out string why) ? null : why;
    }

    /// <summary>Je Physikbild: Ziele füllen, Netz/Fallen/Geschütze laufen lassen, Brand anwenden.</summary>
    public void Tick(float dt, Vector3 player, bool playerAlive, float daylight, float cloud, float storm, float hour)
    {
        _player = player;
        if (!Any) return;
        // Erzeuger/Speicher sind Blöcke: zerstört oder abgebaut → vom Netz
        var g = World.Grid;
        for (int n = 0; n < g.Count; n++)
            if (!g.Removed[n] && _nodeRec[n] >= 0 && PowerGrid.IsSource(g.Kind[n]) && BlockGone(_nodeRec[n])) g.Remove(n);
        var ts = World.Targets;
        ts.Clear();
        if (playerAlive) ts.Add(PlayerId, player.X, player.Y, player.Z, 100f, TargetMask.Selbst);
        float r2 = ActiveRadius * ActiveRadius;
        for (int i = 0; i < ZombieSim.Capacity && ts.Count < TargetSet.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free || _sim.Off(i) || _sim.Hp[i] <= 0) continue;
            float dx = _sim.X[i] - player.X, dz = _sim.Z[i] - player.Z;
            if (dx * dx + dz * dz > r2) continue;
            ts.Add(i, _sim.X[i], _sim.Y[i], _sim.Z[i], _sim.Hp[i], TargetMask.Gegner);
            if (_burn[i] > 0) { _burn[i] -= dt; Hurt(i, BurnDps * dt, player.X, player.Z); }
        }
        // Windstärke im Maßstab von Lords WindStrom-Mod (0–100): Sturmstärke 0..1 × 100 (Gewitter 0,7 → Abschaltung über 65)
        World.Update(dt, daylight, cloud, storm * 100f, hour);
    }

    private bool BlockGone(int rec) => rec < 0 || rec >= _build.Recs.Count || !_build.Recs[rec].Alive;

    private void Hurt(int id, float dmg, float fx, float fz)
    {
        if (id == PlayerId) { PlayerHit?.Invoke(dmg); return; }
        if ((uint)id >= ZombieSim.Capacity) return;
        if (_sim.Damage(id, dmg, new Vector3(fx, 0, fz))) { Kills++; _burn[id] = 0; }
    }

    /// <summary>Anlagen im Umkreis (für das Bedienfenster): Art 0 Netzknoten, 1 Geschütz, 2 Falle; Index in der jeweiligen Liste.</summary>
    public System.Collections.Generic.List<(int art, int idx, float dist)> Near(Vector3 p, float radius)
    {
        var l = new System.Collections.Generic.List<(int, int, float)>();
        var g = World.Grid;
        for (int n = 0; n < g.Count; n++) if (!g.Removed[n] && PowerGrid.IsSource(g.Kind[n])) { float d = p.DistanceTo(new Vector3(g.X[n], g.Y[n], g.Z[n])); if (d <= radius) l.Add((0, n, d)); }
        for (int t = 0; t < World.Turrets.Count; t++) if (!World.Turrets.Removed[t] && World.Turrets.Hp(t) > 0) { float d = p.DistanceTo(new Vector3(World.Turrets.X[t], World.Turrets.Y[t], World.Turrets.Z[t])); if (d <= radius) l.Add((1, t, d)); }
        for (int t = 0; t < World.Traps.Count; t++) if (!World.Traps.Removed[t] && World.Traps.Hp(t) > 0) { float d = p.DistanceTo(new Vector3(World.Traps.X[t], World.Traps.Y[t], World.Traps.Z[t])); if (d <= radius) l.Add((2, t, d)); }
        l.Sort((a, b) => a.Item3.CompareTo(b.Item3));
        return l;
    }

    /// <summary>Block eines Geräts abbauen (Gerät zurück ins Inventar, wie jeder Block über BaseBuilder.Dismantle).</summary>
    public bool Dismantle(int art, int idx, Inventory inv)
    {
        int rec = art == 0 ? _nodeRec[idx] : art == 1 ? World.Turrets.Block[idx] : World.Traps.Block[idx];
        if (art == 1) { var a = World.Turrets.Ammo[idx]; for (int k = 0; k < a.Item.Length; k++) if (a.Item[k] != null && a.Count[k] > 0) { inv.Add(a.Item[k], a.Count[k]); a.Count[k] = 0; } World.Turrets.Removed[idx] = true; }
        if (art == 2) { var a = World.Traps.Ammo[idx]; if (a.Item != null) for (int k = 0; k < a.Item.Length; k++) if (a.Item[k] != null && a.Count[k] > 0) { inv.Add(a.Item[k], a.Count[k]); a.Count[k] = 0; } World.Traps.Removed[idx] = true; }
        if (art == 0) World.Grid.Remove(idx);
        return rec >= 0 && _build.Dismantle(rec, inv);
    }

    // ---------------------------------------------------------------- IDefenseSink

    public void Hit(int id, float damage, bool head, float fromX, float fromZ, WoundType wound)
    {
        if (id == PlayerId) { PlayerHit?.Invoke(damage); return; }
        if ((uint)id >= ZombieSim.Capacity || _sim.State[id] == ZState.Free) return;
        bool dead = _sim.Damage(id, damage, new Vector3(fromX, 0, fromZ));
        if (dead) { Kills++; _burn[id] = 0; return; }
        var dir = new Vector3(_sim.X[id] - fromX, 0, _sim.Z[id] - fromZ);
        _sim.Hit(id, head ? HitZone.Head : HitZone.Chest, wound, damage, dir, _rnd);
    }

    /// <summary>Elektroschock: lähmt wie ein schwerer stumpfer Treffer (Taumeln/Umfallen über die Trefferreaktion).</summary>
    public void Stun(int id, float seconds)
    {
        if ((uint)id >= ZombieSim.Capacity || _sim.State[id] == ZState.Free) return;
        var dir = new Vector3(MathF.Sin(_sim.Heading[id]), 0, MathF.Cos(_sim.Heading[id])) * -1f;
        _sim.Hit(id, HitZone.Chest, WoundType.Blunt, 40f * seconds, dir, _rnd);
    }

    public void Burn(int id, float seconds) { if ((uint)id < TargetSet.MaxId && id != PlayerId) _burn[id] = MathF.Max(_burn[id], seconds); }

    /// <summary>Blockschaden (Fehlschüsse, Mine): trifft eigene Bauten im Umkreis über den normalen Blockschaden.</summary>
    public void BlockDamage(float x, float y, float z, float radius, float damage)
    {
        if (damage <= 0) return;
        int r = Math.Max(0, (int)MathF.Ceiling(radius));
        var c = BaseBuilder.CellOf(new Vector3(x, y, z));
        for (int a = -r; a <= r; a++)
            for (int b = -r; b <= r; b++)
                for (int h = -r; h <= r; h++)
                {
                    if (a * a + b * b + h * h > (radius + 0.5f) * (radius + 0.5f)) continue;
                    int rec = _build.RecAt((c.x + a, c.y + h, c.z + b));
                    if (rec < 0) continue;
                    int p = _build.PieceOfRec(rec);
                    if (p >= 0) { _build.St.Damage(p, damage); BlockHits++; }
                }
    }

    public bool LineOfSight(float ax, float ay, float az, float bx, float by, float bz) => !_w.Obstacles.SegmentBlocked(ax, ay, az, bx, by, bz);

    // ---------------------------------------------------------------- Spielstand

    public PowerWorld.State Save() => World.Save();

    /// <summary>Laden: Block-Ids (Bauteil-Index) werden über die Zelle neu gebunden, weil der Spielstand nur lebende Bauteile hält.
    /// Fehlt der Block (zerstört), ist die Anlage kaputt (HP 0) – wie jeder Block.</summary>
    public void Load(PowerWorld.State s)
    {
        var nw = PowerWorld.Load(s);
        nw.Sink = this; nw.Blocks = new BuildBlockHp(_build);
        for (int t = 0; t < nw.Traps.Count; t++) nw.Traps.Block[t] = Rebind(nw.Traps.X[t], nw.Traps.Y[t], nw.Traps.Z[t]);
        for (int t = 0; t < nw.Turrets.Count; t++) nw.Turrets.Block[t] = Rebind(nw.Turrets.X[t], nw.Turrets.Y[t], nw.Turrets.Z[t]);
        Array.Fill(_nodeRec, -1);
        for (int n = 0; n < nw.Grid.Count; n++)
            if (PowerGrid.IsSource(nw.Grid.Kind[n]) && !nw.Grid.Removed[n]) { _nodeRec[n] = Rebind(nw.Grid.X[n], nw.Grid.Y[n], nw.Grid.Z[n]); if (_nodeRec[n] < 0) nw.Grid.Remove(n); }
        World = nw;
    }

    private int Rebind(float x, float y, float z)
    {
        int rec = _build.RecAt(BaseBuilder.CellOf(new Vector3(x, y + 0.01f, z)));
        return rec >= 0 && _build.Recs[rec].Device != null ? rec : -1;
    }
}
