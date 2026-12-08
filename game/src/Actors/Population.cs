using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Actors;

/// <summary>
/// Ortszombies nach Siedlungsdichte (Kapitel 10a). Vergleichsfläche 250 × 250 m.
/// Jede Kachel wird genau einmal besetzt; geräumte Kacheln bleiben zunächst leer.
/// Zuwanderung (Horden) und verzögerte Wiederbesiedlung werden getrennt gezählt.
/// </summary>
public sealed class Population
{
    public const float TileSize = 250f;
    public const float ActivationRadius = 520f;
    public const double RepopulateAfterHours = 72.0;

    // Zielbereiche je Zone (gleichzeitig vorhandene Ortszombies je 250 × 250 m)
    public static readonly Dictionary<ZoneType, (int min, int max)> Targets = new()
    {
        [ZoneType.Wild] = (5, 15),
        [ZoneType.Village] = (25, 50),
        [ZoneType.Town] = (60, 100),
        [ZoneType.CityResidential] = (120, 180),
        [ZoneType.CityCore] = (200, 300),
    };

    public sealed class TileState
    {
        public bool Spawned;
        public int Target;
        public int Alive;
        public int Killed;
        public int Repopulated;
        public double LastActivityHours;
    }

    public readonly Dictionary<long, TileState> Tiles = new();
    private readonly WorldGen _w;
    private readonly ZombieSim _sim;
    public float Density = 1f;

    public Population(WorldGen w, ZombieSim sim)
    {
        _w = w; _sim = sim;
        sim.OnDied += i =>
        {
            long t = sim.Tile[i];
            if (t != long.MinValue && Tiles.TryGetValue(t, out var st)) { st.Alive--; st.Killed++; }
        };
    }

    public static long Key(int tx, int tz) => ((long)tx << 32) ^ (uint)tz;
    public static (int, int) TileOf(float x, float z) => ((int)MathF.Floor(x / TileSize), (int)MathF.Floor(z / TileSize));

    /// <summary>Berechnet die Zielzahl einer Kachel aus 5 × 5 Stichproben der Zonen.</summary>
    public int TargetFor(int tx, int tz, out ZoneType dominant)
    {
        var r = new Rng(Rng.Mix(_w.SeedHash, (ulong)Key(tx, tz)));
        float f = (float)r.Next();
        float sum = 0;
        var counts = new Dictionary<ZoneType, int>();
        for (int a = 0; a < 5; a++)
            for (int b = 0; b < 5; b++)
            {
                float x = (tx + (a + 0.5f) / 5f) * TileSize, z = (tz + (b + 0.5f) / 5f) * TileSize;
                var zt = _w.ZoneAt(x, z);
                counts[zt] = counts.TryGetValue(zt, out var c) ? c + 1 : 1;
                var (mn, mx) = Targets[zt];
                sum += mn + (mx - mn) * f;
            }
        dominant = ZoneType.Wild; int best = -1;
        foreach (var (k, v) in counts) if (v > best) { best = v; dominant = k; }
        return (int)MathF.Round(sum / 25f * Density);
    }

    private static float ZoneMean(ZoneType z) { var (a, b) = Targets[z]; return (a + b) * 0.5f; }

    /// <returns>Anzahl neu erzeugter Zombies</returns>
    public int Update(Vector3 player, double nowHours, Random rnd)
    {
        int before = _sim.Active;
        var (ptx, ptz) = TileOf(player.X, player.Z);
        int rad = (int)MathF.Ceiling(ActivationRadius / TileSize);
        for (int tx = ptx - rad; tx <= ptx + rad; tx++)
            for (int tz = ptz - rad; tz <= ptz + rad; tz++)
            {
                float cx = (tx + 0.5f) * TileSize, cz = (tz + 0.5f) * TileSize;
                if (MathF.Abs(cx) > _w.Half || MathF.Abs(cz) > _w.Half) continue;
                float dx = cx - player.X, dz = cz - player.Z;
                if (dx * dx + dz * dz > ActivationRadius * ActivationRadius) continue;
                long key = Key(tx, tz);
                if (!Tiles.TryGetValue(key, out var st)) Tiles[key] = st = new TileState();
                if (!st.Spawned)
                {
                    st.Spawned = true;
                    st.Target = TargetFor(tx, tz, out _);
                    st.LastActivityHours = nowHours;
                    // Kachel, in der der Spieler gerade steht: nicht direkt neben ihm erscheinen lassen
                    SpawnInTile(tx, tz, st, st.Target, rnd, player, 35f);
                }
                else if (st.Alive < st.Target && nowHours - st.LastActivityHours > RepopulateAfterHours)
                {
                    // verzögerte Wiederbesiedlung: höchstens ein Viertel des Ziels pro Schritt
                    int add = Math.Max(1, (st.Target - st.Alive) / 4);
                    int made = SpawnInTile(tx, tz, st, add, rnd, player, 120f);
                    st.Repopulated += made;
                    st.LastActivityHours = nowHours;
                }
                if (dx * dx + dz * dz < 160 * 160) st.LastActivityHours = Math.Max(st.LastActivityHours, nowHours - RepopulateAfterHours + 6);
            }
        return _sim.Active - before;
    }

    /// <summary>Anteil der Punkte in Häusern, die als Schläfer besetzt werden (sonst verworfen).</summary>
    public const float SleeperChance = 0.8f;
    public int UpperSleepers;
    public int Sleepers;

    public int GrossSleepers;   // Schläfer in Großbauten (Test, Messung)

    /// <summary>Schläfer in einem Großbau (POI-Bauer 3): Raum nach Fläche gewählt, Punkt auf einer Bodenzelle des Laufrasters, Höhe des Geschosses.</summary>
    private bool GrossSleeper(Building hb, int h, Rng r, Random rnd, long key, TileState st, ref int made)
    {
        var g = hb.Gross;
        float total = 0;
        foreach (var room in g.Rooms) total += room.Rect.Area;
        for (int t = 0; t < 8; t++)
        {
            float pick = r.Range(0, total);
            var rm = g.Rooms[0];
            foreach (var room in g.Rooms) { rm = room; pick -= room.Rect.Area; if (pick <= 0) break; }
            if (rm.Storey >= g.StoreyY.Length) continue;
            float x = r.Range(rm.Rect.Position.X, rm.Rect.End.X), z = r.Range(rm.Rect.Position.Y, rm.Rect.End.Y);
            int cx = (int)MathF.Floor(x) - g.X0, cz = (int)MathF.Floor(z) - g.Z0;
            if ((uint)cx >= (uint)g.W || (uint)cz >= (uint)g.D) continue;
            if (g.Walk[(rm.Storey * g.D + cz) * g.W + cx] != GrossbauDaten.Boden) continue;
            x = g.X0 + cx + 0.5f + r.Range(-0.2f, 0.2f); z = g.Z0 + cz + 0.5f + r.Range(-0.2f, 0.2f);   // Zellmitte: nie halb in der Wand
            int si = _sim.Spawn(x, z, rnd, ZState.Idle, -1, key);
            if (si < 0) return false;
            _sim.House[si] = (short)h; _sim.Sleep[si] = 1; _sim.Storey[si] = rm.Storey; _sim.Y[si] = g.StoreyY[rm.Storey];
            if (rm.Storey > 0) UpperSleepers++;
            st.Alive++; made++; Sleepers++; GrossSleepers++;
            return true;
        }
        return false;
    }

    /// <summary>Test/Vorschau: n Schläfer direkt in Großbau h setzen (gleicher Weg wie beim Bevölkern).</summary>
    public int SleepInGross(int h, int n, ulong seed, Random rnd)
    {
        var r = new Rng(seed); var st = new TileState(); int made = 0;
        for (int k = 0; k < n * 3 && made < n; k++) GrossSleeper(_w.Houses[h], h, r, rnd, long.MinValue, st, ref made);
        return made;
    }

    private int HouseAtGround(float x, float z)
    {
        int box = _w.Obstacles.Find(x, z, -0.8f);
        if (box < 0) return -1;
        var b = _w.Obstacles.Boxes[box];
        return _w.HouseAt(x, b.Y0 + 2.5f, z, -0.8f);
    }

    private int SpawnInTile(int tx, int tz, TileState st, int count, Random rnd, Vector3 player, float keepAway)
    {
        if (count <= 0) return 0;
        var r = new Rng(Rng.Mix(_w.SeedHash ^ 0x77, (ulong)Key(tx, tz)) + (ulong)st.Repopulated);
        long key = Key(tx, tz);
        int made = 0;
        // Gruppen ungleich verteilen: Gruppenmittelpunkte per Verwerfungsstichprobe proportional
        // zur Zieldichte der jeweiligen Zone, damit Dorf- und Stadtkern dichter sind als ihre Ränder.
        float maxT = 0;
        for (int a = 0; a < 5; a++)
            for (int b = 0; b < 5; b++)
                maxT = MathF.Max(maxT, ZoneMean(_w.ZoneAt((tx + (a + 0.5f) / 5f) * TileSize, (tz + (b + 0.5f) / 5f) * TileSize)));
        maxT = MathF.Max(maxT, ZoneMean(ZoneType.Wild));
        int guard = 0;
        while (made < count && guard++ < count * 30)
        {
            float cx = (tx + (float)r.Next()) * TileSize, cz = (tz + (float)r.Next()) * TileSize;
            var zone = _w.ZoneAt(cx, cz);
            float accept = ZoneMean(zone) / maxT * (0.75f + 0.5f * _w.RoadMask(cx, cz));
            if (r.Next() > accept) continue;
            int group = Math.Min(count - made, r.Int(1, 7));
            for (int g = 0; g < group; g++)
            {
                for (int t = 0; t < 8; t++)
                {
                    float x = cx + r.Range(-9, 9), z = cz + r.Range(-9, 9);
                    float pdx = x - player.X, pdz = z - player.Z;
                    if (pdx * pdx + pdz * pdz < keepAway * keepAway) continue;
                    if (MathF.Abs(x) > _w.Half - 30 || MathF.Abs(z) > _w.Half - 30) continue;
                    if (_sim.InSafeZone(x, z, 15f)) continue;   // Handelsposten: Schutzgebiet bleibt frei
                    if (_w.HasWater && (_w.PondAt(x, z, 1f) != null || _w.WaterDepth(x, z) > 0)) continue;   // nicht im Wasser erscheinen
                    if (_w.Obstacles.Inside(x, z, 0.5f))
                    {
                        // Gebäudeschläfer: fällt der Punkt in ein begehbares Haus, ruht die Figur dort drinnen
                        int h = _w.Obstacles.Inside(x, z, -0.8f) ? HouseAtGround(x, z) : -1;
                        if (h < 0 || r.Next() > SleeperChance) continue;
                        var hb = _w.Houses[h];
                        if (hb.Gross is { Walk: not null } && hb.Gross.Rooms.Count > 0)
                        {
                            // Großbau: Raum aus den Bauer-Daten, alle Geschosse, nur auf Bodenzellen (nie Treppe, Loch, Wand)
                            if (!GrossSleeper(hb, h, r, rnd, key, st, ref made)) continue;
                            break;
                        }
                        var ir = hb.RoomRect(hb.RoomOf(new Vector2(x, z))).Grow(-0.5f);
                        x = Math.Clamp(x, ir.Position.X, ir.End.X); z = Math.Clamp(z, ir.Position.Y, ir.End.Y);
                        // zweigeschossige Häuser: jeder zweite Schläfer liegt oben (nie im Treppenloch)
                        bool up = hb.Stair != null && r.Next() < 0.5f && !hb.Stair.Rect.Grow(0.7f).HasPoint(new Vector2(x, z));
                        int si = _sim.Spawn(x, z, rnd, ZState.Idle, -1, key);
                        if (si < 0) break;
                        _sim.House[si] = (short)h; _sim.Sleep[si] = 1; _sim.Storey[si] = (byte)(up ? 1 : 0);
                        _sim.Y[si] = hb.GroundY + (up ? Building.StoreyH : 0f);
                        if (up) UpperSleepers++;
                        st.Alive++; made++; Sleepers++;
                        break;
                    }
                    int i = _sim.Spawn(x, z, rnd, ZState.Idle, -1, key);
                    if (i >= 0) { st.Alive++; made++; }
                    break;
                }
            }
        }
        return made;
    }
}
