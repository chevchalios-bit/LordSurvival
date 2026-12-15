using System;
using System.Collections.Generic;

namespace LordSurvival.Power;

/// <summary>Zielgruppen wie die Zielwahl der 7-Days-Geschütze: Selbst, Verbündete, Fremde, Gegner (+ Tiere).</summary>
[Flags]
public enum TargetMask : byte { None = 0, Selbst = 1, Verbuendete = 2, Fremde = 4, Gegner = 8, Tiere = 16 }

/// <summary>
/// Ziele, die Fallen und Geschütze sehen: der Aufrufer (Main/BloodMoon) füllt nur nahe Figuren ein, Felder fester Größe.
/// Id = Index in der Quelle (ZombieSim-Index, Spieler-Id …), Ids &lt; <see cref="MaxId"/>.
/// </summary>
public sealed class TargetSet
{
    public const int MaxId = 8192;
    public const int Capacity = 1024;
    public int Count;
    public readonly int[] Id = new int[Capacity];
    public readonly float[] X = new float[Capacity], Y = new float[Capacity], Z = new float[Capacity], Hp = new float[Capacity];
    public readonly TargetMask[] Group = new TargetMask[Capacity];
    public void Clear() => Count = 0;
    public int Add(int id, float x, float y, float z, float hp, TargetMask g)
    {
        if (Count >= Capacity) return -1;
        int k = Count++; Id[k] = id; X[k] = x; Y[k] = y; Z[k] = z; Hp[k] = hp; Group[k] = g; return k;
    }
}

/// <summary>Treffer an den Aufrufer melden (ZombieSim-Schaden, Spielerschaden, Lähmung, Brand, Blockschaden).
/// Ein Objekt pro Spielwelt, keine Lambdas im Takt.</summary>
public interface IDefenseSink
{
    /// <summary>Treffer: from = Lage der Anlage (Zombie wendet sich ihr zu), wound = Wundart für Trefferreaktion/Gore.</summary>
    void Hit(int targetId, float damage, bool head, float fromX, float fromZ, LordSurvival.Vfx.WoundType wound);
    void Stun(int targetId, float seconds);
    void Burn(int targetId, float seconds);
    void BlockDamage(float x, float y, float z, float radius, float damage);
    /// <summary>Freie Sicht vom Geschütz zum Ziel (Blöcke dazwischen). null-Ersatz: immer frei.</summary>
    bool LineOfSight(float ax, float ay, float az, float bx, float by, float bz);
}

/// <summary>
/// Haltbarkeit von Fallen und Geschützen = Haltbarkeit ihres Blocks (Lord 15.12. 13:47: „Fallen sollten genauso angegriffen werden
/// wie Blöcke, keine extra Behandlung“). Zombies greifen sie über den normalen Blockschaden an (Wegsuche nach Haltbarkeit, 10g);
/// die Abnutzung je Treffer (UL DamageReceived) geht über denselben Weg. Im Spiel liefert das Blocksystem (BaseBuilder-Teile) diese
/// Schnittstelle; <see cref="LocalBlockHp"/> ist nur der Ersatz ohne Welt (Tests, Vorschau).
/// </summary>
public interface IBlockHp
{
    /// <summary>Legt den Block mit seiner Höchst-HP an (im Spiel: Block existiert schon, gibt seine Id zurück).</summary>
    int Register(float maxHp);
    float Get(int block);
    void Damage(int block, float amount);
}

/// <summary>Blockhaltbarkeit ohne Welt (Tests). Im Spiel ersetzt durch das Blocksystem.</summary>
public sealed class LocalBlockHp : IBlockHp
{
    public readonly List<float> Hp = new();
    public int Register(float maxHp) { Hp.Add(maxHp); return Hp.Count - 1; }
    public float Get(int b) => b >= 0 && b < Hp.Count ? Hp[b] : 0f;
    public void Damage(int b, float a) { if (b >= 0 && b < Hp.Count) Hp[b] = MathF.Max(0, Hp[b] - a); }
}

/// <summary>Munitionsinventar wie in 7 Days: feste Zahl Fächer, je Fach eine Munitionsart, „gesperrt“ = darf verschossen werden
/// (7 Days: Munition muss eingerastet sein, sonst feuert das Geschütz nicht).</summary>
public struct AmmoSlots
{
    public string[] Item; public int[] Count; public int SlotMax;
    public static AmmoSlots Make(int slots, int max) => new() { Item = new string[slots], Count = new int[slots], SlotMax = max };
    public int Total { get { int s = 0; if (Count != null) foreach (int c in Count) s += c; return s; } }
    /// <summary>Legt Munition ein (gleiche Art auffüllen, sonst leeres Fach). Gibt den Rest zurück.</summary>
    public int Add(string item, int n, IReadOnlyList<string> allowed)
    {
        if (n <= 0 || allowed == null || !Contains(allowed, item)) return n;
        for (int pass = 0; pass < 2 && n > 0; pass++)
            for (int s = 0; s < Item.Length && n > 0; s++)
            {
                if (pass == 0 && Item[s] != item) continue;
                if (pass == 1 && Item[s] != null && Count[s] > 0) continue;
                Item[s] = item; int put = Math.Min(n, SlotMax - Count[s]); Count[s] += put; n -= put;
            }
        return n;
    }
    public bool TakeOne()
    {
        for (int s = 0; s < Count.Length; s++) if (Count[s] > 0) { if (--Count[s] == 0) Item[s] = null; return true; }
        return false;
    }
    private static bool Contains(IReadOnlyList<string> l, string s) { for (int i = 0; i < l.Count; i++) if (l[i] == s) return true; return false; }
}

/// <summary>
/// Geschütztürme mit allen 7-Days-Eigenschaften (Lord 15.12. 10:07): Strom (Knoten im PowerGrid), Munitionsinventar mit
/// 3 Fächern und Sperre, Zielwahl (Selbst/Verbündete/Fremde/Gegner/Tiere), Reichweite, Schwenkbereich (Gier/Neigung) um die
/// vom Spieler über die Kamera-Vorschau gesetzte Blickrichtung, Schlafen/Aufwachen, Salve, Abkühlen, Streuung, Schrot.
/// Ein Block über dem Turm sperrt das Feuern (7 Days). Werte: strom.json „geschuetze“.
/// </summary>
public sealed class TurretSystem
{
    public enum TState : byte { Schlaf, Aufwachen, Suchen, Zielen, Feuern, Abkuehlen }
    public const int Capacity = 256;
    public int Count { get; private set; }
    public readonly PowerData.Turret[] Def = new PowerData.Turret[Capacity];
    public readonly int[] Node = new int[Capacity];
    public readonly float[] X = new float[Capacity], Y = new float[Capacity], Z = new float[Capacity];
    /// <summary>Blickrichtung des Spielers (Grad, Welt-Gier 0 = +Z; Neigung + = hoch), über Kamera-Vorschau eingestellt.</summary>
    public readonly float[] AimYaw = new float[Capacity], AimPitch = new float[Capacity];
    /// <summary>Aktuelle Laufrichtung relativ zur Blickrichtung (Grad).</summary>
    public readonly float[] CurYaw = new float[Capacity], CurPitch = new float[Capacity];
    public readonly TState[] State = new TState[Capacity];
    public readonly float[] Timer = new float[Capacity];
    /// <summary>Block des Turms im Blocksystem; Haltbarkeit = Block-HP.</summary>
    public readonly int[] Block = new int[Capacity];
    public IBlockHp Blocks = new LocalBlockHp();
    public float Hp(int t) => Blocks.Get(Block[t]);
    public readonly int[] Target = new int[Capacity], BurstLeft = new int[Capacity], Owner = new int[Capacity];
    public readonly TargetMask[] Targets = new TargetMask[Capacity];
    public readonly AmmoSlots[] Ammo = new AmmoSlots[Capacity];
    public readonly bool[] Locked = new bool[Capacity], Blocked = new bool[Capacity], Removed = new bool[Capacity];
    public float Range(int t) => Def[t].Range;
    public long Shots, Hits;
    private uint _rng = 0x9E3779B9u;
    private int _scan;
    public const float ScanHz = 5f;

    public static TargetMask DefaultTargets()
    {
        var d = PowerData.D.TurretTargetsDefault; TargetMask m = TargetMask.None;
        if (d.TryGetValue("selbst", out bool a) && a) m |= TargetMask.Selbst;
        if (d.TryGetValue("verbuendete", out a) && a) m |= TargetMask.Verbuendete;
        if (d.TryGetValue("fremde", out a) && a) m |= TargetMask.Fremde;
        if (d.TryGetValue("gegner", out a) && a) m |= TargetMask.Gegner;
        if (d.TryGetValue("tiere", out a) && a) m |= TargetMask.Tiere;
        return m;
    }

    public int Add(string defId, PowerGrid grid, float x, float y, float z, float facingYawDeg, int owner = 0, int block = -1)
    {
        var d = PowerData.TurretDef(defId);
        if (Count >= Capacity) throw new InvalidOperationException("zu viele Geschütze");
        int t = Count++;
        Def[t] = d; X[t] = x; Y[t] = y; Z[t] = z; AimYaw[t] = facingYawDeg; AimPitch[t] = 0; CurYaw[t] = CurPitch[t] = 0;
        State[t] = TState.Schlaf; Timer[t] = 0; Block[t] = block >= 0 ? block : Blocks.Register(d.Hp); Target[t] = -1; BurstLeft[t] = 0; Owner[t] = owner;
        Targets[t] = DefaultTargets(); Ammo[t] = AmmoSlots.Make(d.Slots, d.SlotMax); Locked[t] = true; Blocked[t] = false; Removed[t] = false;
        Node[t] = grid.AddLoad(defId, "geschuetz", d.Watt, x, y, z);
        return t;
    }

    /// <summary>Blickrichtung aus der Kamera-Vorschau setzen (7 Days: Klick ins Vorschaubild). Neigung begrenzt auf ±Hälfte des Bereichs.</summary>
    public void SetAim(int t, float yawDeg, float pitchDeg)
    {
        AimYaw[t] = Wrap(yawDeg);
        AimPitch[t] = Math.Clamp(pitchDeg, -Def[t].PitchRange * 0.5f, Def[t].PitchRange * 0.5f);
    }

    public bool Ready(int t, PowerGrid g) => !Removed[t] && Hp(t) > 0 && g.Powered[Node[t]] && g.On[Node[t]] && !Blocked[t];

    private static float Wrap(float a) { a %= 360f; if (a > 180f) a -= 360f; if (a < -180f) a += 360f; return a; }
    private float Rand01() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return (_rng & 0xFFFFFF) / 16777216f; }

    /// <summary>Winkel zum Ziel relativ zur Blickrichtung; false, wenn außerhalb Reichweite/Schwenkbereich.</summary>
    public bool InCone(int t, float tx, float ty, float tz, out float relYaw, out float relPitch, out float dist)
    {
        float dx = tx - X[t], dy = ty - (Y[t] + 0.8f), dz = tz - Z[t];
        float h = MathF.Sqrt(dx * dx + dz * dz); dist = MathF.Sqrt(h * h + dy * dy);
        relYaw = Wrap(MathF.Atan2(dx, dz) * 57.29578f - AimYaw[t]);
        relPitch = MathF.Atan2(dy, MathF.Max(h, 1e-3f)) * 57.29578f - AimPitch[t];
        var d = Def[t];
        return dist <= d.Range && MathF.Abs(relYaw) <= d.YawRange * 0.5f && MathF.Abs(relPitch) <= d.PitchRange * 0.5f;
    }

    public void Tick(float dt, PowerGrid g, TargetSet ts, IDefenseSink sink)
    {
        // Zielsuche gestaffelt: je Takt nur ein Teil der Türme (ScanHz je Turm)
        int perTick = Count == 0 ? 0 : Math.Max(1, (int)MathF.Ceiling(Count * ScanHz * dt));
        for (int k = 0; k < perTick; k++) { int t = (_scan + k) % Math.Max(1, Count); Scan(t, g, ts, sink); }
        if (Count > 0) _scan = (_scan + perTick) % Count;

        for (int t = 0; t < Count; t++)
        {
            if (Removed[t]) continue;
            var d = Def[t];
            if (!Ready(t, g)) { State[t] = TState.Schlaf; Target[t] = -1; continue; }
            int k = FindTarget(ts, Target[t]);
            switch (State[t])
            {
                case TState.Schlaf:
                    if (k >= 0) { State[t] = TState.Aufwachen; Timer[t] = d.WakeUp; }
                    break;
                case TState.Aufwachen:
                    if ((Timer[t] -= dt) <= 0) { State[t] = TState.Suchen; Timer[t] = d.FallAsleep; }
                    break;
                case TState.Suchen:
                    if (k >= 0) State[t] = TState.Zielen;
                    else if ((Timer[t] -= dt) <= 0) State[t] = TState.Schlaf;
                    break;
                case TState.Zielen:
                case TState.Feuern:
                    if (k < 0 || !InCone(t, ts.X[k], ts.Y[k], ts.Z[k], out float ry, out float rp, out float dist)) { Target[t] = -1; State[t] = TState.Suchen; Timer[t] = d.FallAsleep; break; }
                    // Nachführen: TurnSpeed als Nachführfaktor je Sekunde (UL TurnSpeed 22,5; Annahme, im UL-Code prüfen)
                    float a = 1f - MathF.Exp(-d.TurnSpeed * dt);
                    CurYaw[t] += Wrap(ry - CurYaw[t]) * a; CurPitch[t] += (rp - CurPitch[t]) * a;
                    bool aimed = MathF.Abs(Wrap(ry - CurYaw[t])) < 3f && MathF.Abs(rp - CurPitch[t]) < 3f;
                    if (State[t] == TState.Zielen)
                    {
                        if (aimed && Locked[t] && Ammo[t].Total > 0) { State[t] = TState.Feuern; BurstLeft[t] = d.BurstRounds; Timer[t] = 0; }
                        break;
                    }
                    Timer[t] -= dt;
                    while (Timer[t] <= 0 && BurstLeft[t] > 0)
                    {
                        if (!Ammo[t].TakeOne()) { BurstLeft[t] = 0; break; }
                        Fire(t, k, dist, ts, sink);
                        BurstLeft[t]--; Timer[t] += d.BurstRate;
                    }
                    if (BurstLeft[t] <= 0) { State[t] = TState.Abkuehlen; Timer[t] = d.Cooldown; }
                    break;
                case TState.Abkuehlen:
                    if ((Timer[t] -= dt) <= 0) State[t] = k >= 0 ? TState.Zielen : TState.Suchen;
                    break;
            }
        }
    }

    private void Scan(int t, PowerGrid g, TargetSet ts, IDefenseSink sink)
    {
        if (Removed[t] || !Ready(t, g)) return;
        int cur = FindTarget(ts, Target[t]);
        if (cur >= 0 && ts.Hp[cur] > 0 && InCone(t, ts.X[cur], ts.Y[cur], ts.Z[cur], out _, out _, out _)) return;
        int best = -1; float bestD = float.MaxValue;
        for (int k = 0; k < ts.Count; k++)
        {
            if (ts.Hp[k] <= 0 || (ts.Group[k] & Targets[t]) == 0) continue;
            if (!InCone(t, ts.X[k], ts.Y[k], ts.Z[k], out _, out _, out float dist) || dist >= bestD) continue;
            if (sink != null && !sink.LineOfSight(X[t], Y[t] + 0.8f, Z[t], ts.X[k], ts.Y[k] + 1.2f, ts.Z[k])) continue;
            best = k; bestD = dist;
        }
        Target[t] = best >= 0 ? ts.Id[best] : -1;
    }

    private static int FindTarget(TargetSet ts, int id)
    {
        if (id < 0) return -1;
        for (int k = 0; k < ts.Count; k++) if (ts.Id[k] == id) return ts.Hp[k] > 0 ? k : -1;
        return -1;
    }

    private void Fire(int t, int k, float dist, TargetSet ts, IDefenseSink sink)
    {
        var d = Def[t];
        // Treffer, wenn die Streuung den Körper (Radius 0,3 m) trifft: Winkelfehler gleichverteilt im Streukegel
        float bodyDeg = MathF.Atan2(0.3f, MathF.Max(dist, 0.5f)) * 57.29578f;
        for (int p = 0; p < Math.Max(1, d.Pellets); p++)
        {
            Shots++;
            float err = d.SpreadDeg * MathF.Sqrt(Rand01());
            if (err > bodyDeg) { sink?.BlockDamage(ts.X[k], ts.Y[k], ts.Z[k], 0.2f, d.BlockDamage); continue; }
            Hits++;
            bool head = err < bodyDeg * 0.3f;
            float dmg = d.EntityDamage * (head ? d.HeadBonus : 1f);
            ts.Hp[k] -= dmg;
            sink?.Hit(ts.Id[k], dmg, head, X[t], Z[t], d.Pellets > 1 ? LordSurvival.Vfx.WoundType.Buckshot : LordSurvival.Vfx.WoundType.Bullet);
        }
    }

    // ---------- Speichern ----------
    public sealed class Rec { public string Def; public int Node, Owner, Block; public float X, Y, Z, AimYaw, AimPitch; public byte Targets; public string[] AmmoItem; public int[] AmmoCount; public bool Locked, Removed; }
    public List<Rec> Save()
    {
        var l = new List<Rec>();
        for (int t = 0; t < Count; t++)
            l.Add(new Rec { Def = Def[t].Id, Node = Node[t], Owner = Owner[t], X = X[t], Y = Y[t], Z = Z[t], AimYaw = AimYaw[t], AimPitch = AimPitch[t], Block = Block[t], Targets = (byte)Targets[t], AmmoItem = (string[])Ammo[t].Item.Clone(), AmmoCount = (int[])Ammo[t].Count.Clone(), Locked = Locked[t], Removed = Removed[t] });
        return l;
    }
    public void Load(List<Rec> l)
    {
        Count = 0;
        if (l == null) return;
        foreach (var r in l)
        {
            int t = Count++; var d = PowerData.TurretDef(r.Def);
            Def[t] = d; Node[t] = r.Node; Owner[t] = r.Owner; X[t] = r.X; Y[t] = r.Y; Z[t] = r.Z; AimYaw[t] = r.AimYaw; AimPitch[t] = r.AimPitch; Block[t] = r.Block;
            Targets[t] = (TargetMask)r.Targets; Ammo[t] = AmmoSlots.Make(d.Slots, d.SlotMax); Array.Copy(r.AmmoItem, Ammo[t].Item, Math.Min(r.AmmoItem.Length, d.Slots)); Array.Copy(r.AmmoCount, Ammo[t].Count, Math.Min(r.AmmoCount.Length, d.Slots));
            Locked[t] = r.Locked; Removed[t] = r.Removed; State[t] = TState.Schlaf; Target[t] = -1; CurYaw[t] = CurPitch[t] = 0;
        }
    }
}

/// <summary>
/// Fallen (Master v19 10g „Fallen und Geschütze“, UL-Werte): Klingenfalle, Elektrozaun (Pfostenpaar), ausfahrende Stachelplatte,
/// Flammenfalle (Brennstoff), Pfeilfalle (Munition), Druckmine (ohne Strom). Sie nutzen sich je Treffer ab (UL DamageReceived),
/// Gegner greifen sie wie jeden anderen Block an (Block-HP über <see cref="IBlockHp"/>), unter aus_unter_hp schaltet der Zaun ab (7 Days).
/// </summary>
public sealed class TrapSystem
{
    public const int Capacity = 512;
    public int Count { get; private set; }
    public readonly PowerData.Trap[] Def = new PowerData.Trap[Capacity];
    public readonly int[] Node = new int[Capacity], Partner = new int[Capacity];
    public readonly float[] X = new float[Capacity], Y = new float[Capacity], Z = new float[Capacity], DirYaw = new float[Capacity];
    public readonly float[] Cd = new float[Capacity], FuelShots = new float[Capacity];
    /// <summary>Block der Falle im Blocksystem; Haltbarkeit = Block-HP, Zombies greifen sie wie jeden Block an.</summary>
    public readonly int[] Block = new int[Capacity];
    public IBlockHp Blocks = new LocalBlockHp();
    public float Hp(int t) => Blocks.Get(Block[t]);
    private void Wear(int t, float a) => Blocks.Damage(Block[t], a);
    public readonly bool[] Removed = new bool[Capacity], Active = new bool[Capacity];
    public readonly AmmoSlots[] Ammo = new AmmoSlots[Capacity];
    private readonly float[] _shockUntil = new float[TargetSet.MaxId], _immuneUntil = new float[TargetSet.MaxId];
    private float _time;
    public long HitsDealt;

    public int Add(string defId, PowerGrid grid, float x, float y, float z, float dirYawDeg = 0, int block = -1)
    {
        var d = PowerData.TrapDef(defId);
        if (Count >= Capacity) throw new InvalidOperationException("zu viele Fallen");
        int t = Count++;
        Def[t] = d; X[t] = x; Y[t] = y; Z[t] = z; DirYaw[t] = dirYawDeg; Block[t] = block >= 0 ? block : Blocks.Register(d.Hp); Cd[t] = 0; Partner[t] = -1; Removed[t] = false; Active[t] = false; FuelShots[t] = 0;
        Ammo[t] = d.Slots > 0 ? AmmoSlots.Make(d.Slots, d.SlotMax) : AmmoSlots.Make(1, 1000);
        Node[t] = d.Watt > 0 ? grid.AddLoad(defId, "falle", d.Watt, x, y, z) : -1;
        return t;
    }

    /// <summary>Zwei Zaunpfosten verbinden (höchstens spannweite_m auseinander).</summary>
    public bool LinkFence(int a, int b)
    {
        if (Def[a].Art != "zaun" || Def[b].Art != "zaun") return false;
        float dx = X[a] - X[b], dz = Z[a] - Z[b];
        if (dx * dx + dz * dz > Def[a].Span * Def[a].Span) return false;
        Partner[a] = b; return true;
    }

    public bool Working(int t, PowerGrid g)
    {
        float hp = Hp(t);
        if (Removed[t] || hp <= 0) return false;
        if (Def[t].OffBelowHp > 0 && hp < Def[t].OffBelowHp) return false;
        return Node[t] < 0 || (g.Powered[Node[t]] && g.On[Node[t]]);
    }

    public void Tick(float dt, PowerGrid g, TargetSet ts, IDefenseSink sink)
    {
        _time += dt;
        for (int t = 0; t < Count; t++)
        {
            Active[t] = false;
            if (!Working(t, g)) continue;
            var d = Def[t];
            Cd[t] -= dt;
            switch (d.Art)
            {
                case "klinge": Area(t, d.Radius, 0.9f, ts, sink); break;
                case "stacheln":
                    if (Near(t, d.TriggerDist, ts)) Area(t, d.Radius, 0.6f, ts, sink); break;
                case "zaun": Fence(t, ts, sink); break;
                case "flamme": Cone(t, d.Range, d.ConeDeg, ts, sink, true); break;
                case "pfeil": Cone(t, d.Range, d.ConeDeg, ts, sink, false); break;
                case "mine": Mine(t, ts, sink); break;
            }
        }
    }

    private bool Near(int t, float r, TargetSet ts)
    {
        for (int k = 0; k < ts.Count; k++)
        {
            if (ts.Hp[k] <= 0) continue;
            float dx = ts.X[k] - X[t], dz = ts.Z[k] - Z[t];
            if (dx * dx + dz * dz <= r * r) return true;
        }
        return false;
    }

    private void Area(int t, float r, float hy, TargetSet ts, IDefenseSink sink)
    {
        if (Cd[t] > 0) { Active[t] = true; return; }
        var d = Def[t]; bool any = false;
        for (int k = 0; k < ts.Count; k++)
        {
            if (ts.Hp[k] <= 0) continue;   // Fallen treffen alles, auch Spieler (7 Days)
            float dx = ts.X[k] - X[t], dz = ts.Z[k] - Z[t], dy = ts.Y[k] - Y[t];
            if (dx * dx + dz * dz > r * r || dy < -0.5f || dy > hy + 1.2f) continue;
            ts.Hp[k] -= d.Damage; sink?.Hit(ts.Id[k], d.Damage, false, X[t], Z[t], LordSurvival.Vfx.WoundType.Blade); Wear(t, d.WearPerHit); HitsDealt++; any = true;
        }
        if (any) { Cd[t] = d.Interval; Active[t] = true; }
    }

    private void Fence(int t, TargetSet ts, IDefenseSink sink)
    {
        int b = Partner[t]; if (b < 0) return;
        var d = Def[t];
        float ax = X[t], az = Z[t], bx = X[b], bz = Z[b], vx = bx - ax, vz = bz - az, len2 = vx * vx + vz * vz;
        if (len2 < 1e-4f) return;
        for (int k = 0; k < ts.Count; k++)
        {
            if (ts.Hp[k] <= 0) continue;
            int id = ts.Id[k];
            if ((uint)id >= TargetSet.MaxId) continue;
            float s = Math.Clamp(((ts.X[k] - ax) * vx + (ts.Z[k] - az) * vz) / len2, 0f, 1f);
            float px = ax + vx * s - ts.X[k], pz = az + vz * s - ts.Z[k];
            if (px * px + pz * pz > d.Width * d.Width) continue;
            if (_time < _shockUntil[id] || _time < _immuneUntil[id]) continue;
            _shockUntil[id] = _time + d.ShockSec; _immuneUntil[id] = _time + d.ShockSec + d.ImmuneSec;
            float dmg = d.Damage * d.ShockSec;   // 7 Days: 6 Schaden je s über 4 s; hier als Summe beim Schlag
            ts.Hp[k] -= dmg; sink?.Hit(id, dmg, false, X[t], Z[t], LordSurvival.Vfx.WoundType.Blunt); sink?.Stun(id, d.ShockSec);
            Wear(t, d.WearPerHit); HitsDealt++; Active[t] = true;
        }
    }

    private void Cone(int t, float range, float coneDeg, TargetSet ts, IDefenseSink sink, bool flame)
    {
        var d = Def[t];
        if (Cd[t] > 0) return;
        float fx = MathF.Sin(DirYaw[t] / 57.29578f), fz = MathF.Cos(DirYaw[t] / 57.29578f), cosMax = MathF.Cos(coneDeg * 0.5f / 57.29578f);
        int best = -1; float bestD = float.MaxValue;
        for (int k = 0; k < ts.Count; k++)
        {
            if (ts.Hp[k] <= 0) continue;
            float dx = ts.X[k] - X[t], dz = ts.Z[k] - Z[t], dist = MathF.Sqrt(dx * dx + dz * dz);
            if (dist > range || dist < 1e-3f || (dx * fx + dz * fz) / dist < cosMax) continue;
            if (flame) { ts.Hp[k] -= d.Damage; sink?.Hit(ts.Id[k], d.Damage, false, X[t], Z[t], LordSurvival.Vfx.WoundType.Blunt); sink?.Burn(ts.Id[k], d.BurnSec); HitsDealt++; best = k; }
            else if (dist < bestD) { best = k; bestD = dist; }
        }
        if (best < 0) return;
        if (flame)
        {
            if (FuelShots[t] <= 0) { if (!Ammo[t].TakeOne()) return; FuelShots[t] = d.ShotsPerUnit; }
            FuelShots[t]--; Wear(t, d.WearPerHit);
        }
        else
        {
            if (!Ammo[t].TakeOne()) return;
            ts.Hp[best] -= d.Damage; sink?.Hit(ts.Id[best], d.Damage, false, X[t], Z[t], LordSurvival.Vfx.WoundType.Bullet); Wear(t, d.WearPerHit); HitsDealt++;
        }
        Cd[t] = d.Interval; Active[t] = true;
    }

    private void Mine(int t, TargetSet ts, IDefenseSink sink)
    {
        var d = Def[t];
        if (!Near(t, 0.5f, ts)) return;
        for (int k = 0; k < ts.Count; k++)
        {
            float dx = ts.X[k] - X[t], dz = ts.Z[k] - Z[t], dist = MathF.Sqrt(dx * dx + dz * dz);
            if (dist > d.Radius || ts.Hp[k] <= 0) continue;
            float dmg = d.Damage * (1f - dist / d.Radius * 0.7f);
            ts.Hp[k] -= dmg; sink?.Hit(ts.Id[k], dmg, false, X[t], Z[t], LordSurvival.Vfx.WoundType.Explosion); HitsDealt++;
        }
        sink?.BlockDamage(X[t], Y[t], Z[t], d.Radius, d.BlockDamage);
        Wear(t, Hp(t)); Removed[t] = true; Active[t] = true;
    }

    // ---------- Speichern ----------
    public sealed class Rec { public string Def; public int Node, Partner, Block; public float X, Y, Z, Dir; public string[] AmmoItem; public int[] AmmoCount; public float FuelShots; public bool Removed; }
    public List<Rec> Save()
    {
        var l = new List<Rec>();
        for (int t = 0; t < Count; t++)
            l.Add(new Rec { Def = Def[t].Id, Node = Node[t], Partner = Partner[t], X = X[t], Y = Y[t], Z = Z[t], Dir = DirYaw[t], Block = Block[t], AmmoItem = (string[])Ammo[t].Item.Clone(), AmmoCount = (int[])Ammo[t].Count.Clone(), FuelShots = FuelShots[t], Removed = Removed[t] });
        return l;
    }
    public void Load(List<Rec> l)
    {
        Count = 0;
        if (l == null) return;
        foreach (var r in l)
        {
            int t = Count++; var d = PowerData.TrapDef(r.Def);
            Def[t] = d; Node[t] = r.Node; Partner[t] = r.Partner; X[t] = r.X; Y[t] = r.Y; Z[t] = r.Z; DirYaw[t] = r.Dir; Block[t] = r.Block; FuelShots[t] = r.FuelShots; Removed[t] = r.Removed; Cd[t] = 0;
            Ammo[t] = d.Slots > 0 ? AmmoSlots.Make(d.Slots, d.SlotMax) : AmmoSlots.Make(1, 1000);
            Array.Copy(r.AmmoItem, Ammo[t].Item, Math.Min(r.AmmoItem.Length, Ammo[t].Item.Length)); Array.Copy(r.AmmoCount, Ammo[t].Count, Math.Min(r.AmmoCount.Length, Ammo[t].Count.Length));
        }
    }
}
