using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum SettlementType { City, Town, Village, Hamlet, Farm, Hut, ForestHouse, RestStop }

public enum ZoneType { Wild, Village, Town, CityResidential, CityCore }

public enum BuildingKind { House, Farmhouse, Barn, Shed, Church, Shop, Workshop, FireStation, CityBlock, Hut, RestStop }

public sealed class Building
{
    public BuildingKind Kind;
    public Vector2 Center;
    public Vector2 Size;      // X/Z Grundfläche
    public float Height;
    public float BaseY;
    public int DoorSide;      // 0=Nord(-Z) 1=Ost(+X) 2=Süd(+Z) 3=West(-X)
    public bool Enterable;    // Häuser mit Innenraum; Stadtblöcke sind massiv
    public bool Ruined;
    public Rect2 Footprint => new(Center - Size * 0.5f, Size);
    // Öffnungen (Kapitel 10: Zombies betreten Häuser), vom Generator festgelegt
    public float DoorOffset;                  // Versatz der Tür entlang der Wand
    public readonly int[] Windows = new int[4];
    public readonly List<Opening> Openings = new();
    public int HouseId = -1;                  // Index in WorldGen.Houses (nur begehbare)
    public const float Wall = 0.3f;
    public Rect2 Interior => new(Center - Size * 0.5f + new Vector2(Wall, Wall), Size - new Vector2(2 * Wall, 2 * Wall));

    // Innenwände (Kapitel 09: Innenräume): Trennwände quer zur langen Seite, je eine Durchgangsöffnung
    public bool CutX;                          // true: Trennwände sind Linien x = const
    public float[] Cuts = Array.Empty<float>();      // Lage der Trennwände (Welt-x bzw. -z)
    public float[] InnerDoor = Array.Empty<float>(); // Mitte der Durchgänge quer dazu (Welt-z bzw. -x)
    public const float InnerWall = 0.16f, InnerDoorW = 1.05f;
    public int RoomCount => Cuts.Length + 1;
    public RoomKind[] RoomKinds = Array.Empty<RoomKind>();
    public readonly List<Furniture> Furniture = new();
    public readonly List<(Vector2 pos, string table)> Crates = new();

    /// <summary>Raum an einer Stelle (0 .. RoomCount-1), entlang der langen Achse gezählt.</summary>
    public int RoomOf(Vector2 p)
    {
        float a = CutX ? p.X : p.Y; int k = 0;
        while (k < Cuts.Length && a > Cuts[k]) k++;
        return k;
    }

    /// <summary>Begehbare Fläche eines Raumes (ohne Wände).</summary>
    public Rect2 RoomRect(int k)
    {
        var ir = Interior;
        float lo = CutX ? ir.Position.X : ir.Position.Y, hi = CutX ? ir.End.X : ir.End.Y;
        float a = k == 0 ? lo : Cuts[k - 1] + InnerWall / 2, e = k == Cuts.Length ? hi : Cuts[k] - InnerWall / 2;
        return CutX ? new Rect2(a, ir.Position.Y, e - a, ir.Size.Y) : new Rect2(ir.Position.X, a, ir.Size.X, e - a);
    }
}

public enum RoomKind : byte { Wohnen, Kueche, Schlafen, Lager, Werkstatt, Laden, Halle, Gastraum }

/// <summary>Möbelstück an einer Wand: Grundfläche, Höhe, Art (für Darstellung und Deckung).</summary>
public readonly struct Furniture
{
    public readonly Rect2 Rect; public readonly float H; public readonly string Name;
    public Furniture(Rect2 r, float h, string name) { Rect = r; H = h; Name = name; }
}

/// <summary>Tür oder Fenster in einer Außenwand: Mitte an der Außenkante, Normale nach außen.</summary>
public readonly struct Opening
{
    public readonly Vector2 Pos, Out;
    public readonly bool Door;
    public Opening(Vector2 pos, Vector2 o, bool door) { Pos = pos; Out = o; Door = door; }
    public Vector2 Outside => Pos + Out * 0.9f;
    public Vector2 Inside => Pos - Out * (Building.Wall + 0.75f);
}

public sealed class Settlement
{
    public int Id;
    public SettlementType Type;
    public string Name;
    public Vector2 Pos;
    public float Radius;
    public float CoreRadius;   // nur Stadt
    public float BaseHeight;
    public readonly List<Building> Buildings = new();
}

public sealed class Road
{
    public readonly List<Vector2> Points = new();
    public readonly List<float> Heights = new();
    public float Width = 7f;
    public bool Overgrown;     // überwucherter Pfad
}

public sealed class WorldConfig
{
    public string Seed = "LORD-16";
    public int Size = 3072;              // Kantenlänge in Metern
    public const string GeneratorVersion = "ls-gen-1.4";
    public float ZombieDensity = 1f;     // 1 = Zielwerte aus Kapitel 10a
}

/// <summary>
/// Reproduzierbare Weltgenerierung (Kapitel 01, 01a). Läuft ohne Szene und ist damit headless testbar.
/// Höhenfeld im 2-m-Raster, abgeflachte Siedlungen, Straßen, Gebäudegrundrisse und Zonen.
/// </summary>
public sealed class WorldGen
{
    public const float Cell = 2f;
    public readonly WorldConfig Cfg;
    public readonly float Half;
    public readonly int N;               // Stützpunkte je Kante
    public readonly ulong SeedHash;

    private readonly float[] _h;          // Höhen
    private readonly byte[] _road;        // 0..255 Asphaltanteil
    private readonly byte[] _dirt;        // 0..255 Erd-/Hofanteil
    private readonly Noise2 _n1, _n2, _n3, _forest;

    public readonly List<Settlement> Settlements = new();
    public readonly List<Road> Roads = new();
    public readonly StringBuilder Log = new();
    public readonly StaticGrid Obstacles = new(16f);
    public readonly List<Building> Houses = new();
    private readonly Dictionary<int, int> _boxHouse = new();

    /// <summary>Begehbares Haus an dieser Stelle (Innenraum unter dem Dach), sonst -1.</summary>
    public int HouseAt(float x, float y, float z, float margin = -0.2f)
    {
        int box = Obstacles.Find(x, z, margin);
        if (box < 0 || !_boxHouse.TryGetValue(box, out int h)) return -1;
        var b = Houses[h];
        return y > b.BaseY - 1f && y < b.BaseY + b.Height ? h : -1;
    }

    /// <summary>Trennwände in größeren Häusern (nicht über Bunkerzugängen, nicht vor Fenstern oder Türen).</summary>
    private void PlanInteriors()
    {
        var withBunker = new HashSet<Building>();
        foreach (var bk in Bunkers)
            if (bk.Settlement >= 0 && bk.Building >= 0 && bk.Entrance != BunkerEntrance.Cellar) withBunker.Add(Settlements[bk.Settlement].Buildings[bk.Building]);
        foreach (var b in Houses)
        {
            var bunkerHere = Bunkers.FirstOrDefault(bk => bk.Settlement >= 0 && bk.Building >= 0 && Settlements[bk.Settlement].Buildings[bk.Building] == b);
            if (!withBunker.Contains(b) && b.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.Workshop or BuildingKind.FireStation or BuildingKind.RestStop)
            {
                PlanPartitions(b, new Rng(Rng.Mix(SeedHash, (ulong)b.HouseId + 0x1A7E)));
                // Kellerluke darf nicht unter einer Trennwand oder im Durchgang liegen
                if (bunkerHere != null && b.Cuts.Length > 0)
                {
                    var hole = bunkerHere.ShaftRect.Grow(0.9f);
                    bool hit = false;
                    for (int k = 0; k < b.Cuts.Length; k++)
                    {
                        float a0 = b.CutX ? hole.Position.X : hole.Position.Y, a1 = b.CutX ? hole.End.X : hole.End.Y;
                        if (b.Cuts[k] > a0 && b.Cuts[k] < a1) hit = true;
                    }
                    if (hit) { b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>(); }
                }
            }
            Furnish(b, bunkerHere, new Rng(Rng.Mix(SeedHash, (ulong)b.HouseId + 0xF0E1)));
        }
    }

    private static void PlanPartitions(Building b, Rng r)
    {
        {
            b.CutX = b.Size.X >= b.Size.Y;
            float len = b.CutX ? b.Size.X : b.Size.Y, wid = b.CutX ? b.Size.Y : b.Size.X;
            int rooms = len >= 13f ? 3 : len >= 8.5f ? 2 : 1;
            if (rooms == 1) return;
            float c0 = b.CutX ? b.Center.X : b.Center.Y, l0 = b.CutX ? b.Center.Y : b.Center.X;
            var cuts = new List<float>(); var doors = new List<float>();
            for (int k = 1; k < rooms; k++)
            {
                for (int t = 0; t < 12; t++)
                {
                    float f = (float)k / rooms + r.Range(-0.12f, 0.12f) / rooms * 2f;
                    float cut = c0 - len / 2 + len * f;
                    if (MathF.Abs(cut - c0) < 1.2f && rooms == 2) continue;          // Notizzettel liegen nahe der Mitte
                    if (cuts.Count > 0 && cut - cuts[^1] < 2.6f) continue;
                    bool clash = false;
                    foreach (var o in b.Openings)
                    {
                        float a = b.CutX ? o.Pos.X : o.Pos.Y;
                        bool onLongSide = b.CutX ? MathF.Abs(o.Out.Y) > 0.5f : MathF.Abs(o.Out.X) > 0.5f;
                        if (onLongSide && MathF.Abs(a - cut) < (o.Door ? 1.3f : 1.0f)) clash = true;
                    }
                    if (clash) continue;
                    cuts.Add(cut);
                    doors.Add(l0 + r.Range(-1, 1) * (wid / 2 - Building.Wall - Building.InnerDoorW / 2 - 0.4f));
                    break;
                }
            }
            b.Cuts = cuts.ToArray(); b.InnerDoor = doors.ToArray();
        }
    }

    /// <summary>Zimmerarten, Möbel an den Wänden und Behälter je Raum (frei bleiben Öffnungen, Durchgänge und Bunkerzugang).</summary>
    private static void Furnish(Building b, Bunker bk, Rng r)
    {
        int n = b.RoomCount;
        b.RoomKinds = new RoomKind[n];
        for (int k = 0; k < n; k++)
            b.RoomKinds[k] = b.Kind switch
            {
                BuildingKind.House or BuildingKind.Farmhouse => n == 1 ? RoomKind.Wohnen : k == 0 ? (r.Chance(0.5) ? RoomKind.Kueche : RoomKind.Wohnen) : k == n - 1 ? RoomKind.Schlafen : RoomKind.Kueche,
                BuildingKind.Workshop => k == 0 ? RoomKind.Werkstatt : RoomKind.Lager,
                BuildingKind.FireStation => k == 0 ? RoomKind.Halle : RoomKind.Lager,
                BuildingKind.RestStop => k == 0 ? RoomKind.Gastraum : RoomKind.Kueche,
                BuildingKind.Shop => RoomKind.Laden,
                _ => RoomKind.Lager,
            };
        if (b.Kind == BuildingKind.Church) return;
        var keep = new List<Rect2>();
        foreach (var o in b.Openings) keep.Add(new Rect2(o.Inside - new Vector2(1.1f, 1.1f), new Vector2(2.2f, 2.2f)));
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            var d = b.CutX ? new Vector2(b.Cuts[k], b.InnerDoor[k]) : new Vector2(b.InnerDoor[k], b.Cuts[k]);
            keep.Add(new Rect2(d - new Vector2(1.3f, 1.3f), new Vector2(2.6f, 2.6f)));
        }
        if (bk != null) keep.Add(bk.ShaftRect.Grow(1.6f));
        bool Free(Rect2 q) { foreach (var x in keep) if (x.Intersects(q)) return false; return true; }

        for (int k = 0; k < n; k++)
        {
            var room = b.RoomRect(k);
            // Behälter in einer Ecke des Raumes
            string table = b.RoomKinds[k] switch
            {
                RoomKind.Kueche or RoomKind.Gastraum => "kueche", RoomKind.Schlafen => "schlafzimmer", RoomKind.Werkstatt => "werkstatt",
                RoomKind.Laden => "laden", RoomKind.Lager => b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut ? "scheune" : "lager", _ => "haus",
            };
            for (int t = 0; t < 8; t++)
            {
                float sx = r.Chance(0.5) ? 1 : -1, sz = r.Chance(0.5) ? 1 : -1;
                var c = room.GetCenter() + new Vector2(sx * (room.Size.X / 2 - 0.6f), sz * (room.Size.Y / 2 - 0.45f));
                var q = new Rect2(c - new Vector2(0.55f, 0.4f), new Vector2(1.1f, 0.8f));
                if (!Free(q)) continue;
                keep.Add(q.Grow(0.2f)); b.Crates.Add((c, table));
                break;
            }
            // Möbel an den Wänden
            (string name, float l, float d, float h)[] cat = b.RoomKinds[k] switch
            {
                RoomKind.Kueche => new[] { ("Küchenzeile", 2.4f, 0.6f, 0.9f), ("Tisch", 1.4f, 0.8f, 0.75f), ("Schrank", 1.0f, 0.5f, 1.9f) },
                RoomKind.Wohnen => new[] { ("Sofa", 2.0f, 0.9f, 0.8f), ("Schrank", 1.2f, 0.5f, 1.9f), ("Tisch", 1.2f, 0.7f, 0.75f) },
                RoomKind.Schlafen => new[] { ("Bett", 2.0f, 1.4f, 0.55f), ("Schrank", 1.4f, 0.6f, 2.0f), ("Kommode", 1.0f, 0.5f, 0.9f) },
                RoomKind.Werkstatt => new[] { ("Werkbank", 2.0f, 0.8f, 0.9f), ("Regal", 2.0f, 0.5f, 1.8f) },
                RoomKind.Laden => new[] { ("Regal", 2.4f, 0.5f, 1.8f), ("Regal", 2.4f, 0.5f, 1.8f), ("Theke", 2.0f, 0.7f, 1.0f) },
                RoomKind.Halle => new[] { ("Spinde", 2.4f, 0.5f, 1.9f), ("Werkbank", 2.0f, 0.8f, 0.9f) },
                RoomKind.Gastraum => new[] { ("Theke", 2.4f, 0.7f, 1.0f), ("Tisch", 1.2f, 0.8f, 0.75f) },
                _ => new[] { ("Regal", 2.0f, 0.5f, 1.8f), ("Regal", 1.6f, 0.5f, 1.8f) },
            };
            foreach (var (name, l, d, h) in cat)
            {
                for (int t = 0; t < 10; t++)
                {
                    int side = r.Int(0, 4);
                    bool alongX = side is 0 or 2;
                    float wl = alongX ? room.Size.X : room.Size.Y;
                    if (l > wl - 0.6f) continue;
                    float pos = r.Range(-(wl - l) / 2 + 0.1f, (wl - l) / 2 - 0.1f);
                    var cc = room.GetCenter();
                    Vector2 c = side switch
                    {
                        0 => new Vector2(cc.X + pos, room.Position.Y + d / 2 + 0.05f),
                        2 => new Vector2(cc.X + pos, room.End.Y - d / 2 - 0.05f),
                        1 => new Vector2(room.End.X - d / 2 - 0.05f, cc.Y + pos),
                        _ => new Vector2(room.Position.X + d / 2 + 0.05f, cc.Y + pos),
                    };
                    var size = alongX ? new Vector2(l, d) : new Vector2(d, l);
                    var q = new Rect2(c - size / 2, size);
                    if (!Free(q.Grow(0.25f))) continue;
                    keep.Add(q.Grow(0.25f)); b.Furniture.Add(new Furniture(q, h, name));
                    break;
                }
            }
        }
    }

    /// <summary>Tür und Fenster eines Hauses festlegen (gleich je Seed, eigener Zufallsstrom).</summary>
    private static void PlanOpenings(Building b, Rng r)
    {
        b.DoorOffset = r.Range(-0.2f, 0.2f);
        var c = b.Center; float sx = b.Size.X, sz = b.Size.Y;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side == 0 || side == 2;
            float len = alongX ? sx : sz;
            var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            var axis = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
            var mid = c + o * ((alongX ? sz : sx) / 2);
            if (side == b.DoorSide)
            {
                b.DoorOffset *= len;
                if (b.Enterable) b.Openings.Add(new Opening(mid + axis * b.DoorOffset, o, true));
                continue;
            }
            int windows = Math.Max(1, (int)(len / 4.2f));
            if (b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut) windows = r.Chance(0.5) ? 1 : 0;
            b.Windows[side] = windows;
            if (!b.Enterable) continue;
            float pitch = windows > 0 ? len / windows : 0;
            for (int k = 0; k < windows; k++) b.Openings.Add(new Opening(mid + axis * (-len / 2 + k * pitch + pitch / 2), o, false));
        }
    }
    public readonly List<Bunker> Bunkers = new();
    public readonly List<QuestDef> Quests = new();
    public readonly List<QuestBoard> Boards = new();
    private readonly byte[] _hole;        // 1 = Geländezelle offen (Schacht, gegraben)
    /// <summary>Gegrabene Höhen je Stützpunkt (Index → Höhe), für den Spielstand.</summary>
    public readonly Dictionary<int, float> Edits = new();
    public readonly HashSet<int> DugHoles = new();
    private readonly Dictionary<int, float> _original = new();

    public WorldGen(WorldConfig cfg)
    {
        Cfg = cfg;
        Half = cfg.Size * 0.5f;
        N = (int)(cfg.Size / Cell) + 1;
        SeedHash = Rng.Hash(cfg.Seed + "|" + WorldConfig.GeneratorVersion + "|" + cfg.Size);
        _n1 = new Noise2(SeedHash ^ 0x11);
        _n2 = new Noise2(SeedHash ^ 0x22);
        _n3 = new Noise2(SeedHash ^ 0x33);
        _forest = new Noise2(SeedHash ^ 0x44);
        _h = new float[N * N];
        _road = new byte[N * N];
        _dirt = new byte[N * N];
        _hole = new byte[N * N];

        Log.AppendLine($"Generator {WorldConfig.GeneratorVersion} · Seed \"{cfg.Seed}\" · Größe {cfg.Size} m · Hash {SeedHash:X16}");
        BuildRawHeights();
        var rng = new Rng(SeedHash ^ 0xABCDEF);
        PlaceSettlements(rng);
        StampSettlements();
        BuildRoads(rng);
        StampRoads();
        foreach (var s in Settlements) BuildBuildings(s, rng);
        foreach (var s in Settlements)
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                int box = Obstacles.Add(b.Footprint, b.BaseY - 2f, b.BaseY + b.Height + 0.4f);
                if (b.Kind == BuildingKind.CityBlock) continue;
                PlanOpenings(b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x0DD0)));
                if (!b.Enterable) continue;
                b.HouseId = Houses.Count; Houses.Add(b);
                _boxHouse[box] = b.HouseId;
            }
        BunkerGen.Generate(this, new Rng(SeedHash ^ 0xB0B0B0));
        PlanInteriors();
        QuestGen.Generate(this, new Rng(SeedHash ^ 0x0A0F7A));
        WriteSettlementReport();
        WriteBunkerReport();
        Log.AppendLine($"Aufträge (Kapitel 09): {Boards.Count} Aushänge, {Quests.Count} Aufträge · " + string.Join(", ", Quests.GroupBy(q => q.Type).Select(g => $"{g.Key} {g.Count()}")));
    }

    private void WriteBunkerReport()
    {
        Log.AppendLine("Bunkerbericht (Kapitel 01b/01c):");
        for (int t = 0; t <= 5; t++)
        {
            var l = Bunkers.FindAll(b => b.Tier == t && b.Level == 0);
            string ents = string.Join(", ", l.GroupBy(b => b.Entrance).Select(g => $"{g.Key} {g.Count()}"));
            var parts = Bunkers.FindAll(b => b.Tier == t);
            Log.AppendLine($"  Stufe {t}: {l.Count} Anlagen, {parts.Count} Teile, {parts.Sum(b => b.Rooms.Count)} Räume, Geheimräume {parts.Count(b => b.SecretRoom >= 0)} · Zugänge: {ents}");
        }
    }

    // ---------------------------------------------------------------- Löcher und Graben

    public bool IsHole(int i, int j) => i >= 0 && j >= 0 && i < N && j < N && _hole[j * N + i] != 0;

    /// <summary>Öffnet alle Geländezellen, die das Rechteck berühren.</summary>
    public void MarkHoles(Rect2 r)
    {
        int i0 = (int)MathF.Floor((r.Position.X + Half) / Cell), i1 = (int)MathF.Floor((r.End.X + Half) / Cell);
        int j0 = (int)MathF.Floor((r.Position.Y + Half) / Cell), j1 = (int)MathF.Floor((r.End.Y + Half) / Cell);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
                if (i >= 0 && j >= 0 && i < N && j < N) _hole[j * N + i] = 1;
    }

    public void SetDugHole(int cell) { if (cell >= 0 && cell < _hole.Length) { _hole[cell] = 1; DugHoles.Add(cell); } }

    public (int i, int j) VertexOf(float x, float z) => ((int)MathF.Round((x + Half) / Cell), (int)MathF.Round((z + Half) / Cell));

    public void SetHeightAtIndex(int i, int j, float h)
    {
        if (i < 0 || j < 0 || i >= N || j >= N) return;
        int k = j * N + i;
        if (!_original.ContainsKey(k)) _original[k] = _h[k];
        _h[k] = h; Edits[k] = h;
    }

    public enum DigResult { Dug, TooDeep, Building, OpenedBunker }

    /// <summary>
    /// Graben am nächsten Stützpunkt (Kapitel 04: freies Graben). Höchstens 6 m unter Ursprung.
    /// Trifft die Grube eine Bunkerdecke, öffnet sich das Gelände darüber.
    /// </summary>
    public DigResult Dig(float x, float z, float amount, out int vi, out int vj)
    {
        (vi, vj) = VertexOf(x, z);
        float vx = -Half + vi * Cell, vz = -Half + vj * Cell;
        if (Obstacles.Inside(vx, vz, 1.0f)) return DigResult.Building;
        int k = Math.Clamp(vj, 0, N - 1) * N + Math.Clamp(vi, 0, N - 1);
        float orig = _original.TryGetValue(k, out var o) ? o : _h[k];
        float nh = _h[k] - amount;
        foreach (var b in Bunkers)
        {
            foreach (var r in b.Rooms)
            {
                var wr = b.WorldRect(r);
                if (!wr.Grow(0.5f).HasPoint(new Vector2(vx, vz))) continue;
                if (nh < b.CeilTop + 0.3f)
                {
                    SetHeightAtIndex(vi, vj, b.CeilTop + 0.3f);
                    // nur Zellen öffnen, die ganz über der Decke liegen
                    var inner = wr.Grow(-0.3f);
                    int opened = 0;
                    for (int dj = -1; dj <= 0; dj++)
                        for (int di = -1; di <= 0; di++)
                        {
                            int ci = vi + di, cj = vj + dj;
                            if (ci < 0 || cj < 0 || ci >= N - 1 || cj >= N - 1) continue;
                            var cell = new Rect2(-Half + ci * Cell, -Half + cj * Cell, Cell, Cell);
                            if (!inner.Encloses(cell)) continue;
                            SetDugHole(cj * N + ci); opened++;
                        }
                    return opened > 0 ? DigResult.OpenedBunker : DigResult.TooDeep;
                }
            }
        }
        if (nh < orig - 6f) return DigResult.TooDeep;
        SetHeightAtIndex(vi, vj, nh);
        return DigResult.Dug;
    }

    public Bunker BunkerAt(Vector3 p)
    {
        foreach (var b in Bunkers) if (b.Inside(p)) return b;
        return null;
    }

    // ---------------------------------------------------------------- Höhenfeld

    private float RawHeight(float x, float z)
    {
        float h = _n1.Fbm(x * 0.0011f + 13.1f, z * 0.0011f - 7.7f, 5) * 85f;
        h += _n2.Fbm(x * 0.0045f, z * 0.0045f, 4) * 14f;
        float ridge = 1f - MathF.Abs(_n3.Get(x * 0.0016f, z * 0.0016f));
        h += ridge * ridge * 22f;
        float edge = MathF.Max(MathF.Abs(x), MathF.Abs(z)) / Half;
        if (edge > 0.86f) h += (edge - 0.86f) * (edge - 0.86f) * 6500f; // Gebirgsrand als Weltgrenze
        return h + 40f;
    }

    private void BuildRawHeights()
    {
        Parallel.For(0, N, j =>
        {
            float z = -Half + j * Cell;
            for (int i = 0; i < N; i++) _h[j * N + i] = RawHeight(-Half + i * Cell, z);
        });
    }

    public float Height(float x, float z)
    {
        float fx = Math.Clamp((x + Half) / Cell, 0, N - 1.001f);
        float fz = Math.Clamp((z + Half) / Cell, 0, N - 1.001f);
        int i = (int)fx, j = (int)fz;
        float u = fx - i, v = fz - j;
        int k = j * N + i;
        // gleiche Dreiecksteilung wie das Gelände-Mesh
        if (u + v <= 1f)
            return _h[k] + (_h[k + 1] - _h[k]) * u + (_h[k + N] - _h[k]) * v;
        return _h[k + N + 1] + (_h[k + N] - _h[k + N + 1]) * (1 - u) + (_h[k + 1] - _h[k + N + 1]) * (1 - v);
    }

    public float HeightAtIndex(int i, int j) => _h[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)];
    public float RoadMaskAtIndex(int i, int j) => _road[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] / 255f;
    public float DirtMaskAtIndex(int i, int j) => _dirt[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] / 255f;

    public float RoadMask(float x, float z)
    {
        int i = (int)MathF.Round((x + Half) / Cell), j = (int)MathF.Round((z + Half) / Cell);
        return RoadMaskAtIndex(i, j);
    }

    public float DirtMask(float x, float z)
    {
        int i = (int)MathF.Round((x + Half) / Cell), j = (int)MathF.Round((z + Half) / Cell);
        return DirtMaskAtIndex(i, j);
    }

    public float Slope(float x, float z)
    {
        float dx = Height(x + 2, z) - Height(x - 2, z);
        float dz = Height(x, z + 2) - Height(x, z - 2);
        return MathF.Sqrt(dx * dx + dz * dz) / 4f;
    }

    /// <summary>Waldanteil 0..1: zusammenhängende Wälder mit freien Feldern und Tälern dazwischen.</summary>
    public float Forest(float x, float z)
    {
        float f = _forest.Fbm(x * 0.0022f, z * 0.0022f, 4);
        return Math.Clamp((f + 0.05f) * 2.6f, 0f, 1f);
    }

    /// <summary>Fingerabdruck des Höhenfelds für den Seed-Vergleich (Kapitel 01, Probe).</summary>
    public ulong HeightHash()
    {
        ulong h = 1469598103934665603UL;
        for (int k = 0; k < _h.Length; k += 7)
        {
            h ^= (ulong)BitConverter.SingleToInt32Bits(_h[k]);
            h *= 1099511628211UL;
        }
        return h;
    }

    // ---------------------------------------------------------------- Siedlungen

    private static readonly string[] Pre = { "Kalten", "Linden", "Stein", "Hohen", "Birken", "Eichen", "Mühl", "Roden", "Wald", "Tann", "Aschen", "Grün", "Wolfs", "Hirsch", "Brand", "Erlen", "Fichten", "Moos", "Halden", "Rabens", "Krähen", "Sand", "Heide", "Fels" };
    private static readonly string[] Suf = { "bach", "au", "rode", "feld", "hausen", "dorf", "berg", "tal", "heim", "brunn", "furt", "grund", "winkel", "stedt" };
    private readonly HashSet<string> _names = new();

    private string MakeName(Rng r)
    {
        for (int t = 0; t < 50; t++)
        {
            string n = Pre[r.Int(0, Pre.Length)] + Suf[r.Int(0, Suf.Length)];
            if (_names.Add(n)) return n;
        }
        return "Ort " + _names.Count;
    }

    private bool Free(Vector2 p, float r, float gap)
    {
        if (MathF.Abs(p.X) > Half - 220 - r || MathF.Abs(p.Y) > Half - 220 - r) return false;
        foreach (var s in Settlements)
            if (s.Pos.DistanceTo(p) < s.Radius + r + gap) return false;
        return true;
    }

    private int TryPlace(Rng r, SettlementType type, int count, float rMin, float rMax, float gap, float spread)
    {
        int placed = 0, fails = 0;
        while (placed < count && fails < 600)
        {
            float rad = r.Range(rMin, rMax);
            var p = new Vector2(r.Range(-spread, spread), r.Range(-spread, spread));
            if (!Free(p, rad, gap)) { fails++; continue; }
            // steiles Gelände meiden
            float sl = MathF.Abs(RawHeight(p.X + rad, p.Y) - RawHeight(p.X - rad, p.Y)) + MathF.Abs(RawHeight(p.X, p.Y + rad) - RawHeight(p.X, p.Y - rad));
            if (sl > rad * 0.9f) { fails++; continue; }
            var s = new Settlement { Id = Settlements.Count, Type = type, Pos = p, Radius = rad, Name = MakeName(r) };
            s.BaseHeight = RawHeight(p.X, p.Y);
            Settlements.Add(s);
            placed++;
        }
        if (placed < count)
            Log.AppendLine($"Hinweis: {type} nur {placed} von {count} platziert. Grund: nach 600 Versuchen kein freier, ausreichend flacher Platz mit Mindestabstand {gap} m.");
        return placed;
    }

    private void PlaceSettlements(Rng r)
    {
        float scale = Cfg.Size / 3072f;
        float area = scale * scale;
        // Stadt (Ruinenstadt) im inneren Bereich
        TryPlace(r, SettlementType.City, Cfg.Size >= 2048 ? 1 : 0, 360 * scale, 400 * scale, 300, Half * 0.45f);
        foreach (var s in Settlements) if (s.Type == SettlementType.City) { s.CoreRadius = s.Radius * 0.36f; s.Name = "Ruinenstadt " + s.Name; }
        TryPlace(r, SettlementType.Town, (int)MathF.Round(2 * area), 150, 190, 260, Half - 300);
        TryPlace(r, SettlementType.Village, (int)MathF.Round(r.Range(4, 7) * area), 70, 115, 200, Half - 260);
        TryPlace(r, SettlementType.Hamlet, (int)MathF.Round(r.Range(6, 10) * area), 35, 50, 160, Half - 240);
        TryPlace(r, SettlementType.Farm, (int)MathF.Round(r.Range(8, 13) * area), 26, 34, 140, Half - 230);
        TryPlace(r, SettlementType.Hut, (int)MathF.Round(r.Range(3, 6) * area), 12, 14, 160, Half - 230);
        TryPlace(r, SettlementType.ForestHouse, (int)MathF.Round(r.Range(3, 6) * area), 14, 16, 160, Half - 230);
        TryPlace(r, SettlementType.RestStop, (int)MathF.Round(r.Range(1, 3) * area), 22, 26, 200, Half - 260);
        foreach (var s in Settlements)
        {
            string prefix = s.Type switch
            {
                SettlementType.Town => "", SettlementType.Village => "", SettlementType.Hamlet => "Weiler ",
                SettlementType.Farm => "Hof ", SettlementType.Hut => "Jagdhütte ", SettlementType.ForestHouse => "Waldhaus ",
                SettlementType.RestStop => "Raststätte ", _ => ""
            };
            if (s.Type != SettlementType.City) s.Name = prefix + s.Name;
        }
    }

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    private void StampSettlements()
    {
        foreach (var s in Settlements)
        {
            float blend = s.Type == SettlementType.City ? 120f : MathF.Max(30f, s.Radius * 0.6f);
            float outer = s.Radius + blend;
            int i0 = Math.Max(0, (int)((s.Pos.X - outer + Half) / Cell)), i1 = Math.Min(N - 1, (int)((s.Pos.X + outer + Half) / Cell) + 1);
            int j0 = Math.Max(0, (int)((s.Pos.Y - outer + Half) / Cell)), j1 = Math.Min(N - 1, (int)((s.Pos.Y + outer + Half) / Cell) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float x = -Half + i * Cell, z = -Half + j * Cell;
                    float d = new Vector2(x, z).DistanceTo(s.Pos);
                    if (d > outer) continue;
                    float t = d < s.Radius ? 1f : 1f - Smooth((d - s.Radius) / blend);
                    int k = j * N + i;
                    _h[k] = _h[k] + (s.BaseHeight - _h[k]) * t;
                    float dm = s.Type == SettlementType.City ? 0.55f : 0.7f;
                    if (d < s.Radius) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(255 * dm * (1f - d / s.Radius * 0.5f)));
                }
        }
    }

    // ---------------------------------------------------------------- Straßen

    private void BuildRoads(Rng r)
    {
        // Minimaler Spannbaum über Stadt, Kleinstädte, Dörfer und Weiler; Höfe bekommen Zufahrten.
        var main = Settlements.FindAll(s => s.Type is SettlementType.City or SettlementType.Town or SettlementType.Village or SettlementType.Hamlet or SettlementType.RestStop);
        if (main.Count == 0) return;
        var inTree = new List<Settlement> { main[0] };
        var rest = new List<Settlement>(main); rest.RemoveAt(0);
        while (rest.Count > 0)
        {
            float best = float.MaxValue; Settlement a = null, b = null;
            foreach (var x in inTree) foreach (var y in rest)
            {
                float d = x.Pos.DistanceTo(y.Pos);
                if (d < best) { best = d; a = x; b = y; }
            }
            AddRoad(a, b, r, 7f, false);
            inTree.Add(b); rest.Remove(b);
        }
        // zusätzliche Verbindung für Schleifen
        if (main.Count > 4)
            for (int k = 0; k < main.Count / 4; k++)
            {
                var a = main[r.Int(0, main.Count)];
                Settlement b = null; float bd = float.MaxValue;
                foreach (var y in main)
                {
                    float d = a.Pos.DistanceTo(y.Pos);
                    if (y != a && d > 400 && d < bd) { bd = d; b = y; }
                }
                if (b != null && bd < 1300) AddRoad(a, b, r, 6.5f, false);
            }
        foreach (var s in Settlements)
        {
            if (s.Type is SettlementType.Farm or SettlementType.Hut or SettlementType.ForestHouse)
            {
                // nächster Straßenpunkt
                Vector2 bestP = Vector2.Zero; float bd = float.MaxValue;
                foreach (var road in Roads) foreach (var p in road.Points)
                {
                    float d = p.DistanceTo(s.Pos);
                    if (d < bd) { bd = d; bestP = p; }
                }
                if (bd == float.MaxValue || bd > 900) continue;
                bool overgrown = s.Type != SettlementType.Farm && r.Chance(0.6);
                var road2 = new Road { Width = overgrown ? 2.2f : 4f, Overgrown = overgrown };
                AddPolyline(road2, bestP, s.Pos, r);
                Roads.Add(road2);
            }
        }
        Log.AppendLine($"Straßen: {Roads.Count} Abschnitte, davon {Roads.FindAll(x => x.Overgrown).Count} überwucherte Pfade.");
    }

    private void AddRoad(Settlement a, Settlement b, Rng r, float width, bool overgrown)
    {
        var road = new Road { Width = width, Overgrown = overgrown };
        AddPolyline(road, a.Pos, b.Pos, r);
        Roads.Add(road);
    }

    private void AddPolyline(Road road, Vector2 a, Vector2 b, Rng r)
    {
        float len = a.DistanceTo(b);
        int steps = Math.Max(2, (int)(len / 30f));
        var dir = (b - a).Normalized();
        var perp = new Vector2(-dir.Y, dir.X);
        float phase = r.Range(0, 100);
        for (int k = 0; k <= steps; k++)
        {
            float t = k / (float)steps;
            float env = MathF.Sin(t * MathF.PI);
            float off = _n2.Get(phase + t * len * 0.004f, 3.3f) * 90f * env;
            road.Points.Add(a + (b - a) * t + perp * off);
        }
        // Höhenprofil glätten (gleitender Mittelwert über das abgeflachte Gelände)
        var raw = new float[road.Points.Count];
        for (int k = 0; k < raw.Length; k++) raw[k] = Height(road.Points[k].X, road.Points[k].Y);
        for (int k = 0; k < raw.Length; k++)
        {
            float sum = 0; int c = 0;
            for (int m = -3; m <= 3; m++)
            {
                int q = k + m;
                if (q < 0 || q >= raw.Length) continue;
                sum += raw[q]; c++;
            }
            road.Heights.Add(k == 0 || k == raw.Length - 1 ? raw[k] : sum / c);
        }
    }

    private void StampRoads()
    {
        foreach (var road in Roads)
        {
            float hw = road.Width * 0.5f;
            float blend = road.Overgrown ? 4f : 14f;
            for (int s = 0; s < road.Points.Count - 1; s++)
            {
                var a = road.Points[s]; var b = road.Points[s + 1];
                float ha = road.Heights[s], hb = road.Heights[s + 1];
                float outer = hw + blend;
                float minX = MathF.Min(a.X, b.X) - outer, maxX = MathF.Max(a.X, b.X) + outer;
                float minZ = MathF.Min(a.Y, b.Y) - outer, maxZ = MathF.Max(a.Y, b.Y) + outer;
                int i0 = Math.Max(0, (int)((minX + Half) / Cell)), i1 = Math.Min(N - 1, (int)((maxX + Half) / Cell) + 1);
                int j0 = Math.Max(0, (int)((minZ + Half) / Cell)), j1 = Math.Min(N - 1, (int)((maxZ + Half) / Cell) + 1);
                var ab = b - a; float l2 = ab.LengthSquared();
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        var p = new Vector2(-Half + i * Cell, -Half + j * Cell);
                        float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                        float d = p.DistanceTo(a + ab * t);
                        if (d > outer) continue;
                        float target = ha + (hb - ha) * t;
                        float w = d < hw + 1 ? 1f : 1f - Smooth((d - hw - 1) / (blend - 1));
                        int k = j * N + i;
                        if (!road.Overgrown) _h[k] = _h[k] + (target - 0.05f - _h[k]) * w;
                        else _h[k] = _h[k] + (target - _h[k]) * w * 0.5f;
                        if (road.Overgrown)
                        {
                            if (d < hw) _dirt[k] = (byte)Math.Max((int)_dirt[k], 120);
                        }
                        else
                        {
                            if (d < hw) _road[k] = 255;
                            else if (d < hw + 2.5f) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(200 * (1 - (d - hw) / 2.5f)));
                        }
                    }
            }
        }
    }

    public float DistanceToRoad(Vector2 p, out Road nearest)
    {
        nearest = null; float best = float.MaxValue;
        foreach (var road in Roads)
            for (int s = 0; s < road.Points.Count - 1; s++)
            {
                var a = road.Points[s]; var ab = road.Points[s + 1] - a;
                float l2 = ab.LengthSquared();
                float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                float d = p.DistanceTo(a + ab * t);
                if (d < best) { best = d; nearest = road; }
            }
        return best;
    }

    // ---------------------------------------------------------------- Gebäude

    private bool Overlaps(Settlement s, Rect2 r, float gap)
    {
        var g = r.Grow(gap);
        foreach (var b in s.Buildings) if (b.Footprint.Intersects(g)) return true;
        return false;
    }

    private bool OnRoad(Rect2 r)
    {
        var c = r.GetCenter();
        float dist = DistanceToRoad(c, out var road);
        float halfDiag = r.Size.Length() * 0.5f;
        return road != null && !road.Overgrown && dist < halfDiag + road.Width * 0.5f + 1.5f;
    }

    private Building MakeBuilding(Settlement s, BuildingKind kind, Vector2 c, Vector2 size, float height, Rng r, bool enterable = true)
    {
        var b = new Building
        {
            Kind = kind, Center = c, Size = size, Height = height, Enterable = enterable,
            DoorSide = r.Int(0, 4),
        };
        // Tür zur nächsten Straße bzw. zum Ortsmittelpunkt ausrichten
        var toward = (s.Pos - c);
        if (toward.LengthSquared() > 1)
            b.DoorSide = MathF.Abs(toward.X) > MathF.Abs(toward.Y) ? (toward.X > 0 ? 1 : 3) : (toward.Y > 0 ? 2 : 0);
        b.BaseY = Height(c.X, c.Y);
        return b;
    }

    private int ScatterHouses(Settlement s, Rng r, int count, float ringMin, float ringMax, BuildingKind[] kinds)
    {
        int made = 0, fails = 0;
        while (made < count && fails < count * 40)
        {
            float ang = r.Range(0, MathF.Tau), dist = r.Range(ringMin, ringMax);
            var c = s.Pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
            var kind = kinds[r.Int(0, kinds.Length)];
            Vector2 size = kind switch
            {
                BuildingKind.Church => new Vector2(9, 18),
                BuildingKind.Barn => new Vector2(r.Range(12, 16), r.Range(9, 12)),
                BuildingKind.Shed => new Vector2(r.Range(4, 6), r.Range(3.5f, 5)),
                BuildingKind.Workshop or BuildingKind.FireStation => new Vector2(r.Range(11, 15), r.Range(9, 12)),
                BuildingKind.Hut => new Vector2(5.5f, 4.5f),
                _ => new Vector2(r.Range(7.5f, 11.5f), r.Range(7.5f, 11f)),
            };
            if (r.Chance(0.5)) size = new Vector2(size.Y, size.X);
            var rect = new Rect2(c - size * 0.5f, size);
            if (Overlaps(s, rect, 5f) || OnRoad(rect)) { fails++; continue; }
            float h = kind switch
            {
                BuildingKind.Church => 9f, BuildingKind.Barn => 6.5f, BuildingKind.Shed => 2.8f, BuildingKind.Hut => 2.8f,
                _ => r.Chance(0.4) ? 6.2f : 3.3f,
            };
            s.Buildings.Add(MakeBuilding(s, kind, c, size, h, r));
            made++;
        }
        return made;
    }

    private void BuildBuildings(Settlement s, Rng r)
    {
        var houses = new[] { BuildingKind.House, BuildingKind.House, BuildingKind.House, BuildingKind.Farmhouse };
        switch (s.Type)
        {
            case SettlementType.Village:
            {
                int n = Math.Clamp((int)(s.Radius / 115f * r.Range(16, 30)), 7, 30);
                int special = 0;
                if (r.Chance(0.7)) special += ScatterHouses(s, r, 1, 0, s.Radius * 0.3f, new[] { BuildingKind.Church });
                if (r.Chance(0.6)) special += ScatterHouses(s, r, 1, 0, s.Radius * 0.5f, new[] { BuildingKind.Shop });
                if (r.Chance(0.5)) special += ScatterHouses(s, r, 1, 0, s.Radius * 0.7f, new[] { BuildingKind.Workshop, BuildingKind.FireStation });
                ScatterHouses(s, r, n - special, 10, s.Radius * 0.92f, houses);
                break;
            }
            case SettlementType.Hamlet:
                ScatterHouses(s, r, r.Int(2, 7), 6, s.Radius * 0.85f, new[] { BuildingKind.House, BuildingKind.Farmhouse, BuildingKind.Barn });
                break;
            case SettlementType.Farm:
                ScatterHouses(s, r, 1, 0, 6, new[] { BuildingKind.Farmhouse });
                ScatterHouses(s, r, 1, 10, s.Radius * 0.8f, new[] { BuildingKind.Barn });
                ScatterHouses(s, r, r.Int(1, 3), 8, s.Radius * 0.9f, new[] { BuildingKind.Shed });
                break;
            case SettlementType.Hut:
                ScatterHouses(s, r, 1, 0, 3, new[] { BuildingKind.Hut });
                break;
            case SettlementType.ForestHouse:
                ScatterHouses(s, r, 1, 0, 3, new[] { BuildingKind.House });
                ScatterHouses(s, r, 1, 6, 11, new[] { BuildingKind.Shed });
                break;
            case SettlementType.RestStop:
                ScatterHouses(s, r, 1, 0, 6, new[] { BuildingKind.RestStop });
                break;
            case SettlementType.Town:
                GridBuildings(s, r, 34f, 12f, 4f, 9f, false);
                break;
            case SettlementType.City:
                GridBuildings(s, r, 46f, 14f, 8f, 42f, true);
                break;
        }
    }

    private void GridBuildings(Settlement s, Rng r, float block, float street, float hMin, float hMax, bool city)
    {
        float pitch = block + street;
        int cells = (int)(s.Radius / pitch);
        for (int gx = -cells; gx <= cells; gx++)
            for (int gz = -cells; gz <= cells; gz++)
            {
                var bc = s.Pos + new Vector2(gx * pitch, gz * pitch);
                float d = bc.DistanceTo(s.Pos);
                if (d > s.Radius - block * 0.6f) continue;
                if (r.Chance(city ? 0.06 : 0.15)) continue; // Plätze, Parks, Brachen
                int lots = r.Int(1, 4);
                float lotW = block / lots;
                for (int l = 0; l < lots; l++)
                {
                    float w = lotW - r.Range(1.5f, 4f), dd = block - r.Range(2f, 10f);
                    var c = bc + new Vector2(-block * 0.5f + lotW * (l + 0.5f), r.Range(-2f, 2f));
                    var size = new Vector2(w, dd);
                    var rect = new Rect2(c - size * 0.5f, size);
                    if (OnRoad(rect)) continue;
                    float centerFactor = city ? 1f - Math.Clamp(d / s.Radius, 0, 1) : 0.5f;
                    float h = hMin + (hMax - hMin) * (0.25f + 0.75f * centerFactor) * r.Range(0.5f, 1.1f);
                    bool enter = !city && h < 8f;
                    var b = MakeBuilding(s, city ? BuildingKind.CityBlock : (enter ? BuildingKind.House : BuildingKind.Shop), c, size, MathF.Round(h / 3.1f) * 3.1f, r, enter);
                    b.Ruined = city && r.Chance(0.55);
                    if (!enter) b.Height = MathF.Max(b.Height, 6.2f);
                    s.Buildings.Add(b);
                }
            }
    }

    // ---------------------------------------------------------------- Zonen

    public ZoneType ZoneAt(float x, float z)
    {
        var p = new Vector2(x, z);
        ZoneType best = ZoneType.Wild;
        foreach (var s in Settlements)
        {
            float d = p.DistanceTo(s.Pos);
            if (d > s.Radius) continue;
            ZoneType zt = s.Type switch
            {
                SettlementType.City => d < s.CoreRadius ? ZoneType.CityCore : ZoneType.CityResidential,
                SettlementType.Town => ZoneType.Town,
                SettlementType.Village or SettlementType.Hamlet => ZoneType.Village,
                _ => ZoneType.Wild,
            };
            if (zt > best) best = zt;
        }
        return best;
    }

    public Settlement SettlementAt(float x, float z, float extra = 0)
    {
        var p = new Vector2(x, z);
        Settlement best = null; float bd = float.MaxValue;
        foreach (var s in Settlements)
        {
            float d = p.DistanceTo(s.Pos);
            if (d < s.Radius + extra && d < bd) { bd = d; best = s; }
        }
        return best;
    }

    private void WriteSettlementReport()
    {
        Log.AppendLine("Siedlungsbericht (Kapitel 01a):");
        foreach (SettlementType t in Enum.GetValues(typeof(SettlementType)))
        {
            var list = Settlements.FindAll(s => s.Type == t);
            if (list.Count == 0) { Log.AppendLine($"  {t}: 0"); continue; }
            int b = 0; foreach (var s in list) b += s.Buildings.Count;
            float minGap = float.MaxValue;
            foreach (var s in list) foreach (var o in Settlements)
                if (o != s) minGap = MathF.Min(minGap, s.Pos.DistanceTo(o.Pos) - s.Radius - o.Radius);
            Log.AppendLine($"  {t}: {list.Count} Orte, {b} Gebäude, kleinster Abstand zum nächsten Ort {minGap:0} m");
        }
    }
}

/// <summary>Raster für statische Hindernisse (Gebäudegrundrisse), damit Zombies ohne Physik-Engine ausweichen.</summary>
public sealed class StaticGrid
{
    public struct Box { public float X0, Z0, X1, Z1, Y0, Y1; public bool On; }
    private readonly float _cell;
    private readonly Dictionary<long, List<int>> _cells = new();
    public readonly List<Box> Boxes = new();

    public StaticGrid(float cell) { _cell = cell; }

    private long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

    public int Add(Rect2 r, float y0, float y1)
    {
        int id = Boxes.Count;
        Boxes.Add(new Box { X0 = r.Position.X, Z0 = r.Position.Y, X1 = r.End.X, Z1 = r.End.Y, Y0 = y0, Y1 = y1, On = true });
        int x0 = (int)MathF.Floor(r.Position.X / _cell), x1 = (int)MathF.Floor(r.End.X / _cell);
        int z0 = (int)MathF.Floor(r.Position.Y / _cell), z1 = (int)MathF.Floor(r.End.Y / _cell);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (!_cells.TryGetValue(Key(x, z), out var l)) _cells[Key(x, z)] = l = new List<int>();
                l.Add(id);
            }
        return id;
    }

    /// <summary>Schiebt einen Kreis (Radius r) aus allen Boxen heraus. Gibt true zurück, wenn verschoben wurde.</summary>
    public bool PushOut(ref float x, ref float z, float r)
    {
        int cx = (int)MathF.Floor(x / _cell), cz = (int)MathF.Floor(z / _cell);
        bool moved = false;
        for (int gx = cx - 1; gx <= cx + 1; gx++)
            for (int gz = cz - 1; gz <= cz + 1; gz++)
            {
                if (!_cells.TryGetValue(Key(gx, gz), out var l)) continue;
                foreach (int id in l)
                {
                    var b = Boxes[id];
                    if (!b.On) continue;
                    float px = Math.Clamp(x, b.X0, b.X1), pz = Math.Clamp(z, b.Z0, b.Z1);
                    float dx = x - px, dz = z - pz, d2 = dx * dx + dz * dz;
                    if (d2 >= r * r) continue;
                    if (d2 > 1e-6f)
                    {
                        float d = MathF.Sqrt(d2);
                        x += dx / d * (r - d); z += dz / d * (r - d);
                    }
                    else
                    {
                        float l0 = x - b.X0, l1 = b.X1 - x, l2 = z - b.Z0, l3 = b.Z1 - z;
                        float m = MathF.Min(MathF.Min(l0, l1), MathF.Min(l2, l3));
                        if (m == l0) x = b.X0 - r; else if (m == l1) x = b.X1 + r; else if (m == l2) z = b.Z0 - r; else z = b.Z1 + r;
                    }
                    moved = true;
                }
            }
        return moved;
    }

    /// <summary>Erste Box an dieser Stelle (Index), sonst -1.</summary>
    public int Find(float x, float z, float margin = 0)
    {
        int cx = (int)MathF.Floor(x / _cell), cz = (int)MathF.Floor(z / _cell);
        if (!_cells.TryGetValue(Key(cx, cz), out var l)) return -1;
        foreach (int id in l)
        {
            var b = Boxes[id];
            if (b.On && x > b.X0 - margin && x < b.X1 + margin && z > b.Z0 - margin && z < b.Z1 + margin) return id;
        }
        return -1;
    }

    public bool Inside(float x, float z, float margin = 0)
    {
        int cx = (int)MathF.Floor(x / _cell), cz = (int)MathF.Floor(z / _cell);
        if (!_cells.TryGetValue(Key(cx, cz), out var l)) return false;
        foreach (int id in l)
        {
            var b = Boxes[id];
            if (b.On && x > b.X0 - margin && x < b.X1 + margin && z > b.Z0 - margin && z < b.Z1 + margin) return true;
        }
        return false;
    }
}
