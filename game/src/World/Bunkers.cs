using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum BunkerEntrance { Carpet, Shelf, Boards, Well, Portal, Inner, Cellar }

public sealed class BRoom
{
    public int X, Z, W, H;           // in Rasterzellen
    public string Type;
    public int Parent = -1;
    public bool Corridor;
    public bool Contains(int x, int z) => x >= X && x < X + W && z >= Z && z < Z + H;
}

public sealed class BDoor
{
    public bool Horizontal;          // Grenzlinie entlang X (z = Line) oder entlang Z (x = Line)
    public int Line, Cell;
    public int Room;                 // Raum hinter der Tür (Kind)
    public bool Locked;
    public bool Sealed;              // zugemauert (Geheimraum, Stufe 5): nur durch Einschlagen passierbar, Zombies nie
}

/// <summary>Unterirdische Anlage (Kapitel 01b/01c) als reine Daten: Räume, Türen, Zugang, Hinweise. Ohne Szene testbar.</summary>
public sealed class Bunker
{
    public const float CellSize = 3f, RoomH = 2.8f, Slab = 0.3f, ShaftSize = 1.1f;

    public int Id, Tier;
    /// <summary>Mehrebenen-Anlagen (Stufe 4/5): Id der obersten Ebene, Ebene (0 = oben), darüberliegender Teil; sonst -1/0/-1.</summary>
    public int Complex = -1, Level, Above = -1;
    public string Sector = "";
    public BunkerEntrance Entrance;
    public int Settlement = -1, Building = -1;
    public Vector2 Shaft;
    public float TopY, FloorY;
    public float OriginX, OriginZ;   // Weltkoordinate der Zellecke (0,0)
    public readonly List<BRoom> Rooms = new();
    public readonly List<BDoor> Doors = new();
    public int TechRoom = -1, LockedRoom = -1, FuseRoom = -1, SecretRoom = -1;
    public Vector2? Vent;
    public int NoteSettlement = -1;
    public int ShelfSide = -1;       // Kellerregal: Wandseite des Hauses
    public Rect2 PortalRect;         // Stollenmund am Hang: Betonblock über 2 × 2 Geländezellen
    public int PortalDoor = -1;      // Türseite talwärts 0=N 1=O 2=S 3=W
    public float PortalRoof;
    public Aabb Bounds;
    /// <summary>Laufzeit: Sicherheitstür offen oder zerstört (Zombies dürfen durch).</summary>
    public bool LockOpen;

    /// <summary>Raum an der Position (ohne Wandabstand), sonst -1.</summary>
    public int RoomAt(float x, float z, float inset = 0f)
    {
        for (int k = 0; k < Rooms.Count; k++) if (WorldRect(Rooms[k]).Grow(-inset).HasPoint(new Vector2(x, z))) return k;
        return -1;
    }

    public (Vector2 c, bool alongX) DoorCenter(BDoor d) => d.Horizontal
        ? (new Vector2(OriginX + (d.Cell + 0.5f) * CellSize, OriginZ + d.Line * CellSize), true)
        : (new Vector2(OriginX + d.Line * CellSize, OriginZ + (d.Cell + 0.5f) * CellSize), false);

    /// <summary>Begehbar für Zombies: in einem Raum mit Wandabstand oder im Türdurchgang.</summary>
    public bool Walkable(float x, float z, float r = 0.35f)
    {
        var p = new Vector2(x, z);
        foreach (var room in Rooms) if (WorldRect(room).Grow(-r).HasPoint(p)) return true;
        foreach (var d in Doors)
        {
            if ((d.Locked && !LockOpen) || d.Sealed) continue;
            var (c, alongX) = DoorCenter(d);
            float along = alongX ? MathF.Abs(x - c.X) : MathF.Abs(z - c.Y), across = alongX ? MathF.Abs(z - c.Y) : MathF.Abs(x - c.X);
            if (along < 0.65f - r * 0.5f && across < r + 0.4f) return true;
        }
        return false;
    }

    /// <summary>Nächster Wegpunkt von Raum a nach Raum b entlang des Raumbaums (Türmitte), oder null bei gleicher Lage.</summary>
    public (Vector2 door, int next)? NextDoor(int a, int b)
    {
        if (a < 0 || b < 0 || a == b) return null;
        // liegt b unter a? dann den Kindraum auf dem Weg suchen
        for (int k = b; k >= 0; k = Rooms[k].Parent)
            if (Rooms[k].Parent == a)
            {
                foreach (var d in Doors) if (d.Room == k) return ((d.Locked && !LockOpen) || d.Sealed) ? null : (DoorCenter(d).c, k);
                return null;
            }
        foreach (var d in Doors) if (d.Room == a) return ((d.Locked && !LockOpen) || d.Sealed) ? null : (DoorCenter(d).c, Rooms[a].Parent);
        return null;
    }

    public float CeilTop => FloorY + RoomH + Slab;
    public Rect2 ShaftRect => new(Shaft - new Vector2(ShaftSize, ShaftSize) * 0.5f, new Vector2(ShaftSize, ShaftSize));

    public string TierName => (Tier switch { 0 => "Hauskeller", 1 => "Privater Schutzraum", 2 => "Vorratsbunker", 3 => "Zivilschutzanlage", 4 => "Forschungsanlage", _ => "Tiefenkomplex" })
        + (Complex >= 0 && Level > 0 ? $", Ebene {Level + 1}{(Sector.Length > 0 ? " · " + Sector : "")}" : "");
    public bool Deep => Tier >= 3;
    /// <summary>Y-Bereich der Räume (Boden bis Decke) für Kollisionsprüfungen innerhalb einer Anlage.</summary>
    public (float lo, float hi) RoomY => (FloorY - Bunker.Slab - 0.3f, CeilTop + 0.3f);

    public Rect2 WorldRect(BRoom r) => new(OriginX + r.X * CellSize, OriginZ + r.Z * CellSize, r.W * CellSize, r.H * CellSize);

    public bool Inside(Vector3 p, float margin = 0.2f)
    {
        if (!Bounds.Grow(margin).HasPoint(p)) return false;
        if (ShaftRect.Grow(margin).HasPoint(new Vector2(p.X, p.Z)) && p.Y > FloorY - 0.5f && p.Y < TopY - 0.3f) return true;
        if (p.Y < FloorY - 0.5f || p.Y > CeilTop + 0.3f) return false;
        foreach (var r in Rooms) if (WorldRect(r).Grow(margin).HasPoint(new Vector2(p.X, p.Z))) return true;
        return false;
    }

    /// <summary>Räume hinter der verschlossenen Tür (einschließlich des verschlossenen Raums).</summary>
    public bool BehindLock(int room)
    {
        if (LockedRoom < 0) return false;
        for (int k = room; k >= 0; k = Rooms[k].Parent) if (k == LockedRoom) return true;
        return false;
    }
}

/// <summary>
/// Reproduzierbare Verteilung und Grundrisse der Bunkerstufen 1–5. Prüft Erdüberdeckung, Nachbarfundamente,
/// Überschneidungen und Weltgrenze. Stufe 4 (Forschungsanlage) und 5 (Tiefenkomplex) bestehen aus mehreren
/// verbundenen Teilen (Ebenen und Sektoren), je Teil ein eigener Bunker mit innerem Leiterschacht.
/// </summary>
public static class BunkerGen
{
    public static void Generate(WorldGen w, Rng rng)
    {
        var placed = w.Bunkers;
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            if (s.Type == SettlementType.City) continue; // Stadtblöcke ohne Keller (M1-Vereinfachung)
            bool farmT2 = false;
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                if (!b.Enterable) continue;
                int tier = 0; BunkerEntrance ent = BunkerEntrance.Carpet;
                switch (b.Kind)
                {
                    case BuildingKind.House or BuildingKind.Farmhouse:
                        if (rng.Chance(0.10)) { tier = 1; ent = rng.Chance(0.6) ? BunkerEntrance.Carpet : BunkerEntrance.Shelf; }
                        break;
                    case BuildingKind.Barn or BuildingKind.Shed:
                        if (rng.Chance(0.18)) { tier = 2; ent = BunkerEntrance.Boards; }
                        break;
                    case BuildingKind.Workshop:
                        if (rng.Chance(0.18)) { tier = 2; ent = BunkerEntrance.Shelf; }
                        break;
                    case BuildingKind.Hut:
                        if (rng.Chance(0.12)) { tier = 2; ent = BunkerEntrance.Boards; }
                        break;
                }
                if (tier == 0) continue;
                var bk = TryInBuilding(w, rng, si, bi, tier, ent);
                if (bk != null) { Add(w, bk); if (tier == 2) farmT2 = true; }
            }
            // Brunnenzugang auf Höfen und Weilern
            if (!farmT2 && s.Type is SettlementType.Farm or SettlementType.Hamlet && rng.Chance(0.3))
            {
                var bk = TryWell(w, rng, s.Pos, s.Radius + 6f, s.Radius + 30f, 2);
                if (bk != null) { bk.Settlement = si; Add(w, bk); }
            }
        }

        // Stufe 3: selten, bevorzugt weit außerhalb (Kapitel 01b), sonst unter abgelegenen Häusern
        int want3 = Math.Max(2, (int)MathF.Round(w.Cfg.Size * (float)w.Cfg.Size / (1500f * 1500f)));
        int got3 = 0, tries = 0;
        while (got3 < want3 && tries++ < 400)
        {
            Bunker bk = null;
            if (rng.Chance(0.6) || tries > 200)
            {
                float lim = w.Half - 260f;
                var p = new Vector2(rng.Range(-lim, lim), rng.Range(-lim, lim));
                if (w.SettlementAt(p.X, p.Y, 180f) != null || w.RoadMask(p.X, p.Y) > 0.001f || w.Height(p.X, p.Y) > 150f) continue;
                float sl = w.Slope(p.X, p.Y);
                // Hang: Stollenmund; eben: Brunnen
                if (sl > 0.3f && sl < 0.8f && rng.Chance(0.6)) bk = TryPortal(w, rng, p, 3);
                else if (sl <= 0.35f) bk = TryWell(w, rng, p, 0, 0, 3);
                else continue;
            }
            else
            {
                var cands = new List<(int si, int bi)>();
                for (int si = 0; si < w.Settlements.Count; si++)
                {
                    var s = w.Settlements[si];
                    if (s.Type is not (SettlementType.Hut or SettlementType.ForestHouse or SettlementType.Farm)) continue;
                    for (int bi = 0; bi < s.Buildings.Count; bi++)
                        if (s.Buildings[bi].Enterable && s.Buildings[bi].Kind != BuildingKind.Church && !placed.Any(x => x.Settlement == si && x.Building == bi)) cands.Add((si, bi));
                }
                if (cands.Count == 0) continue;
                var (csi, cbi) = cands[rng.Int(0, cands.Count)];
                var kind = w.Settlements[csi].Buildings[cbi].Kind;
                bk = TryInBuilding(w, rng, csi, cbi, 3, kind is BuildingKind.Shed or BuildingKind.Barn or BuildingKind.Hut ? BunkerEntrance.Boards : BunkerEntrance.Shelf);
            }
            if (bk != null) { Add(w, bk); got3++; }
        }

        // Stufe 2 auch als alter Stollen im Wald (zugewachsener Zugang am Hang)
        int wantPortal2 = Math.Max(1, w.Cfg.Size / 1500), gotP = 0;
        for (int t = 0; t < 300 && gotP < wantPortal2; t++)
        {
            float lim = w.Half - 260f;
            var p = new Vector2(rng.Range(-lim, lim), rng.Range(-lim, lim));
            float sl = w.Slope(p.X, p.Y);
            if (sl < 0.3f || sl > 0.8f || w.SettlementAt(p.X, p.Y, 120f) != null || w.RoadMask(p.X, p.Y) > 0.001f || w.Height(p.X, p.Y) > 150f) continue;
            var bk = TryPortal(w, rng, p, 2);
            if (bk != null) { Add(w, bk); gotP++; }
        }

        GenerateDeep(w, new Rng(Rng.Mix(w.SeedHash, 0xDEE95EC7UL)));
        GenerateCellars(w, new Rng(Rng.Mix(w.SeedHash, 0xCE11A5UL)));

        // Hinweise: Lüftungsrohr und Notiz im nächsten Ort (mindestens ein wahrnehmbarer Hinweis je Zugang, 01b)
        foreach (var bk in placed)
        {
            if (bk.Entrance == BunkerEntrance.Inner) continue;
            if (bk.Tier >= 2) bk.Vent = FindVent(w, bk, rng);
            if (bk.Tier >= 2)
            {
                float best = float.MaxValue;
                for (int si = 0; si < w.Settlements.Count; si++)
                {
                    var s = w.Settlements[si];
                    if (s.Type == SettlementType.City || !s.Buildings.Any(b => b.Enterable && b.Kind is BuildingKind.House or BuildingKind.Farmhouse)) continue;
                    float d = s.Pos.DistanceTo(bk.Shaft);
                    if (d < best) { best = d; bk.NoteSettlement = si; }
                }
            }
        }
    }

    private static void Add(WorldGen w, Bunker bk)
    {
        bk.Id = w.Bunkers.Count;
        // Bounds
        float x0 = bk.Shaft.X, z0 = bk.Shaft.Y, x1 = bk.Shaft.X, z1 = bk.Shaft.Y;
        foreach (var r in bk.Rooms)
        {
            var wr = bk.WorldRect(r);
            x0 = MathF.Min(x0, wr.Position.X); z0 = MathF.Min(z0, wr.Position.Y);
            x1 = MathF.Max(x1, wr.End.X); z1 = MathF.Max(z1, wr.End.Y);
        }
        float top = bk.Entrance == BunkerEntrance.Inner ? bk.TopY + 0.5f : bk.TopY + 2.5f;
        bk.Bounds = new Aabb(new Vector3(x0, bk.FloorY - 0.5f, z0), new Vector3(x1 - x0, top - (bk.FloorY - 0.5f), z1 - z0));
        w.Bunkers.Add(bk);
        if (bk.Entrance == BunkerEntrance.Inner) return;
        if (bk.Entrance == BunkerEntrance.Cellar) w.MarkHoles(bk.WorldRect(bk.Rooms[0]).Grow(-0.05f));
        // Gelände über dem Schacht öffnen
        var sr = bk.ShaftRect;
        w.MarkHoles(sr.Grow(-0.05f));
        if (bk.Entrance == BunkerEntrance.Portal)
        {
            w.MarkHoles(bk.PortalRect.Grow(-0.05f));
            w.Obstacles.Add(bk.PortalRect, bk.TopY - 1.5f, bk.PortalRoof + 0.3f);
        }
    }

    private static Bunker TryInBuilding(WorldGen w, Rng rng, int si, int bi, int tier, BunkerEntrance ent)
    {
        var b = w.Settlements[si].Buildings[bi];
        float inset = 1.25f;
        float hx = b.Size.X / 2 - inset, hz = b.Size.Y / 2 - inset;
        if (hx < 0.2f || hz < 0.2f) return null;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 shaft; int shelfSide = -1;
            if (ent == BunkerEntrance.Shelf)
            {
                // Schacht direkt vor einer Wand, die nicht die Türseite ist
                shelfSide = (b.DoorSide + 1 + rng.Int(0, 3)) % 4;
                float along = rng.Range(-0.4f, 0.4f);
                float wallIn = 0.3f + 0.65f;
                shaft = shelfSide switch
                {
                    0 => b.Center + new Vector2(along * hx, -b.Size.Y / 2 + wallIn),
                    2 => b.Center + new Vector2(along * hx, b.Size.Y / 2 - wallIn),
                    1 => b.Center + new Vector2(b.Size.X / 2 - wallIn, along * hz),
                    _ => b.Center + new Vector2(-b.Size.X / 2 + wallIn, along * hz),
                };
            }
            else
            {
                // eine Geländezelle, die ganz im Haus liegt, bevorzugt weg von der Tür
                var inner = b.Footprint.Grow(-0.35f);
                var cells = new List<Vector2>();
                for (float x = inner.Position.X; x <= inner.End.X; x += WorldGen.Cell)
                    for (float z = inner.Position.Y; z <= inner.End.Y; z += WorldGen.Cell)
                    {
                        var cc = SnapToCell(w, new Vector2(x + 0.01f, z + 0.01f));
                        if (inner.Encloses(CellAt(w, cc)) && !cells.Contains(cc)) cells.Add(cc);
                    }
                if (cells.Count == 0) return null;
                var doorDir = b.DoorSide switch { 0 => new Vector2(0, -1), 2 => new Vector2(0, 1), 1 => new Vector2(1, 0), _ => new Vector2(-1, 0) };
                cells.Sort((p1, p2) => (p1 - b.Center).Dot(doorDir).CompareTo((p2 - b.Center).Dot(doorDir)));
                shaft = cells[rng.Int(0, Math.Max(1, (cells.Count + 1) / 2))];
            }
            // Schacht auf die Mitte einer Geländezelle legen: das Geländeloch bleibt vollständig unter dem Fundament
            shaft = SnapToCell(w, shaft);
            var cellR = CellAt(w, shaft);
            if (!b.Footprint.Grow(-0.35f).Encloses(cellR)) continue;
            if (shelfSide >= 0)
            {
                float fromWall = shelfSide switch
                {
                    0 => shaft.Y - (b.Center.Y - b.Size.Y / 2), 2 => b.Center.Y + b.Size.Y / 2 - shaft.Y,
                    1 => b.Center.X + b.Size.X / 2 - shaft.X, _ => shaft.X - (b.Center.X - b.Size.X / 2),
                };
                if (fromWall > 1.9f) continue;   // Regal (max. 2,3 m tief) muss den Schacht ganz verdecken
            }
            float depth = tier >= 3 ? 9.6f : 6.6f;
            var bk = new Bunker
            {
                Tier = tier, Entrance = ent, Settlement = si, Building = bi, Shaft = shaft, ShelfSide = shelfSide,
                TopY = b.BaseY + 0.1f, FloorY = b.BaseY - depth,
            };
            if (Layout(w, bk, rng)) return bk;
        }
        return null;
    }

    private static Bunker TryWell(WorldGen w, Rng rng, Vector2 center, float rMin, float rMax, int tier)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float a = rng.Range(0, MathF.Tau), d = rng.Range(rMin, rMax);
            var p = SnapToCell(w, center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d);
            if (w.Obstacles.Inside(p.X, p.Y, 3f) || w.RoadMask(p.X, p.Y) > 0.02f || w.Slope(p.X, p.Y) > 0.4f) continue;
            float g = w.Height(p.X, p.Y);
            float depth = tier >= 3 ? 9.6f : 6.6f;
            var bk = new Bunker { Tier = tier, Entrance = BunkerEntrance.Well, Shaft = p, TopY = g + 0.9f, FloorY = g - depth };
            if (Layout(w, bk, rng)) return bk;
        }
        return null;
    }

    /// <summary>Stollenmund: Betonblock (2 × 2 Zellen) im Hang, Tür talwärts, innen Schacht mit Leiter.</summary>
    private static Bunker TryPortal(WorldGen w, Rng rng, Vector2 p, int tier)
    {
        // Gefälle: Tür zeigt bergab
        float gx = w.Height(p.X + 2, p.Y) - w.Height(p.X - 2, p.Y), gz = w.Height(p.X, p.Y + 2) - w.Height(p.X, p.Y - 2);
        int door = MathF.Abs(gx) > MathF.Abs(gz) ? (gx > 0 ? 3 : 1) : (gz > 0 ? 0 : 2);
        var cell = CellAt(w, p);
        var rect = new Rect2(cell.Position, new Vector2(2 * WorldGen.Cell, 2 * WorldGen.Cell));
        if (w.Obstacles.Inside(rect.GetCenter().X, rect.GetCenter().Y, 6f)) return null;
        // Schacht in der bergseitigen Zelle (hinten), Tür vorn
        var back = door switch { 0 => new Vector2(0, 1), 2 => new Vector2(0, 0), 1 => new Vector2(0, 0), _ => new Vector2(1, 0) };
        var shaftCell = rect.Position + back * WorldGen.Cell + new Vector2(0.5f, 0.5f) * WorldGen.Cell;
        if (door is 0 or 2) shaftCell.X += rng.Chance(0.5) ? WorldGen.Cell : 0; else shaftCell.Y += rng.Chance(0.5) ? WorldGen.Cell : 0;
        float lo = float.MaxValue, hi = float.MinValue;
        for (float x = rect.Position.X; x <= rect.End.X + 0.01f; x += WorldGen.Cell)
            for (float z = rect.Position.Y; z <= rect.End.Y + 0.01f; z += WorldGen.Cell)
            { float h = w.Height(x, z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        if (hi - lo > 3.5f) return null;
        float depth = tier >= 3 ? 9.6f : 6.6f;
        var bk = new Bunker
        {
            Tier = tier, Entrance = BunkerEntrance.Portal, Shaft = shaftCell, TopY = lo + 0.1f, FloorY = lo + 0.1f - depth,
            PortalRect = rect, PortalDoor = door, PortalRoof = MathF.Max(hi + 0.35f, lo + 2.9f),
        };
        return Layout(w, bk, rng) ? bk : null;
    }

    public static Vector2 SnapToCell(WorldGen w, Vector2 p) => new(
        -w.Half + (MathF.Floor((p.X + w.Half) / WorldGen.Cell) + 0.5f) * WorldGen.Cell,
        -w.Half + (MathF.Floor((p.Y + w.Half) / WorldGen.Cell) + 0.5f) * WorldGen.Cell);

    public static Rect2 CellAt(WorldGen w, Vector2 p) => new(
        -w.Half + MathF.Floor((p.X + w.Half) / WorldGen.Cell) * WorldGen.Cell,
        -w.Half + MathF.Floor((p.Y + w.Half) / WorldGen.Cell) * WorldGen.Cell, WorldGen.Cell, WorldGen.Cell);

    // ------------------------------------------------------------------ Grundriss

    private static readonly string[] T2Types = { "Vorratslager", "Schlafraum", "Werkstatt", "Vorratslager" };
    private static readonly string[] T3Types = { "Schlafsaal", "Lager", "Funkraum", "Waschraum", "Schlafsaal", "Lager" };
    private static readonly string[] T4Types = { "Labor", "Archiv", "Labor", "Versorgung", "Schlafsaal", "Lager", "Büro" };
    private static readonly string[] T5Types = { "Labor", "Versorgung", "Kühlraum", "Schlafsaal", "Lager", "Werkstatt", "Labor", "Archiv" };

    private static bool Layout(WorldGen w, Bunker bk, Rng r)
    {
        bk.OriginX = bk.Shaft.X - Bunker.CellSize / 2;
        bk.OriginZ = bk.Shaft.Y - Bunker.CellSize / 2;
        int target = bk.Tier switch { 1 => r.Chance(0.5) ? 2 : 1, 2 => r.Int(3, 6), 3 => r.Int(7, 12), _ => r.Int(6, 10) };
        int maxS = bk.Tier >= 3 ? 4 : 3;
        string[] types = bk.Tier switch { 2 => T2Types, 3 => T3Types, 4 => T4Types, _ => T5Types };
        var nearB = new List<Building>();
        foreach (var s in w.Settlements)
            if (s.Pos.DistanceTo(bk.Shaft) < s.Radius + 120f) nearB.AddRange(s.Buildings);

        bool Free(int x, int z, int wd, int ht)
        {
            foreach (var o in bk.Rooms)
                if (x < o.X + o.W && x + wd > o.X && z < o.Z + o.H && z + ht > o.Z) return false;
            var rect = new Rect2(bk.OriginX + x * Bunker.CellSize, bk.OriginZ + z * Bunker.CellSize, wd * Bunker.CellSize, ht * Bunker.CellSize);
            float lim = w.Half - 150f;
            if (rect.Position.X < -lim || rect.Position.Y < -lim || rect.End.X > lim || rect.End.Y > lim) return false;
            if (bk.Complex >= 0) foreach (var o in _members) if (o != bk && RoomHit(bk, o, rect)) return false;
            foreach (var o in w.Bunkers)
            {
                if (o.Bounds.Size.X > 0 && new Rect2(o.Bounds.Position.X, o.Bounds.Position.Z, o.Bounds.Size.X, o.Bounds.Size.Z).Grow(2f).Intersects(rect)) return false;
            }
            // Erdüberdeckung mindestens 1 m über der Decke
            for (float sx = rect.Position.X; sx <= rect.End.X + 0.01f; sx += Bunker.CellSize / 2)
                for (float sz = rect.Position.Y; sz <= rect.End.Y + 0.01f; sz += Bunker.CellSize / 2)
                    if (w.Height(sx, sz) < bk.CeilTop + 1.0f) return false;
            // keine fremden Fundamente in der Decke
            foreach (var b in nearB)
                if (b.Footprint.Grow(0.5f).Intersects(rect) && b.BaseY - 2.6f < bk.CeilTop + 0.3f) return false;
            return true;
        }

        bk.Rooms.Clear(); bk.Doors.Clear();
        int w0 = r.Int(2, maxS + 1), h0 = r.Int(2, maxS + 1);
        if (bk.Tier == 1) { w0 = 2; h0 = r.Int(2, 4); }
        int x0 = -r.Int(0, w0), z0 = -r.Int(0, h0);
        if (!Free(x0, z0, w0, h0)) return false;
        bk.Rooms.Add(new BRoom { X = x0, Z = z0, W = w0, H = h0, Type = bk.Tier == 1 ? "Schutzraum" : bk.Tier == 2 ? "Vorraum" : bk.Level > 0 ? "Schachtraum" : "Schleuse" });

        int attempts = 0;
        int realRooms = 1;
        while (realRooms < target && attempts++ < 300)
        {
            int pi = r.Int(0, bk.Rooms.Count);
            var P = bk.Rooms[pi];
            int side = r.Int(0, 4);
            bool corridor = bk.Tier >= 3 && !P.Corridor && r.Chance(0.6);
            int nw = r.Int(2, maxS + 1), nh = r.Int(2, maxS + 1);
            if (corridor) { int len = r.Int(1, 4); if (side is 0 or 2) { nw = 1; nh = len; } else { nw = len; nh = 1; } }
            int k = r.Int(0, side is 0 or 2 ? P.W : P.H);
            int j = corridor ? 0 : r.Int(0, side is 0 or 2 ? nw : nh);
            var (nx, nz, door) = Attach(P, side, k, nw, nh, j);
            if (!Free(nx, nz, nw, nh)) continue;
            string type = corridor ? "Gang" : bk.Tier == 1 ? "Vorratskammer" : types[r.Int(0, types.Length)];
            var room = new BRoom { X = nx, Z = nz, W = nw, H = nh, Type = type, Parent = pi, Corridor = corridor };
            if (corridor)
            {
                // Gang vorläufig eintragen, dann Raum am Gangende anlegen
                bk.Rooms.Add(room);
                door.Room = bk.Rooms.Count - 1; bk.Doors.Add(door);
                int rw = r.Int(2, maxS + 1), rh = r.Int(2, maxS + 1);
                var (rx, rz) = PlaceAtEnd(room, side, rw, rh, r);
                var door2 = AttachDoorAtEnd(room, side);
                if (!Free(rx, rz, rw, rh)) { bk.Rooms.RemoveAt(bk.Rooms.Count - 1); bk.Doors.RemoveAt(bk.Doors.Count - 1); continue; }
                bk.Rooms.Add(new BRoom { X = rx, Z = rz, W = rw, H = rh, Type = types[r.Int(0, types.Length)], Parent = bk.Rooms.Count - 1 });
                door2.Room = bk.Rooms.Count - 1; bk.Doors.Add(door2);
                realRooms++;
            }
            else
            {
                bk.Rooms.Add(room);
                door.Room = bk.Rooms.Count - 1; bk.Doors.Add(door);
                realRooms++;
            }
        }
        if (realRooms < Math.Min(target, bk.Tier >= 3 ? 5 : bk.Tier == 2 ? 3 : 1)) return false;

        if (bk.Tier >= 3) AssignTier3(bk, r);
        // Geheimraum (Stufe 5, selten auch in der unteren Ebene der Stufe 4): zugemauerter Durchgang, kein Weg für Zombies
        if ((bk.Tier == 5 && r.Chance(0.7)) || (bk.Tier == 4 && bk.Level > 0 && r.Chance(0.4)))
            for (int t = 0; t < 60; t++)
            {
                int pi = r.Int(1, bk.Rooms.Count);
                var P = bk.Rooms[pi];
                if (P.Corridor || bk.BehindLock(pi)) continue;
                int side = r.Int(0, 4), nw = r.Int(2, 3), nh = r.Int(2, 3);
                int k = r.Int(0, side is 0 or 2 ? P.W : P.H), j = r.Int(0, side is 0 or 2 ? nw : nh);
                var (nx, nz, door) = Attach(P, side, k, nw, nh, j);
                if (!Free(nx, nz, nw, nh)) continue;
                bk.Rooms.Add(new BRoom { X = nx, Z = nz, W = nw, H = nh, Type = "Geheimraum", Parent = pi });
                door.Room = bk.Rooms.Count - 1; door.Sealed = true; bk.Doors.Add(door);
                bk.SecretRoom = bk.Rooms.Count - 1;
                break;
            }
        return true;
    }

    // ------------------------------------------------------------------ Hauskeller (Innenräume Teil 2)

    /// <summary>Keller unter Wohn- und Bauernhäusern: ein Raum (6 × 6 bis 12 × 12 m) direkt unter dem Haus, Holzluke mit Leiter.</summary>
    private static void GenerateCellars(WorldGen w, Rng rng)
    {
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            if (s.Type == SettlementType.City) continue;
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                if (!b.Enterable || b.Kind is not (BuildingKind.House or BuildingKind.Farmhouse)) continue;
                if (!rng.Chance(b.Kind == BuildingKind.Farmhouse ? 0.55 : 0.35)) continue;
                if (w.Bunkers.Any(x => x.Settlement == si && x.Building == bi)) continue;
                var bk = TryCellar(w, rng, si, bi);
                if (bk != null) Add(w, bk);
            }
        }
    }

    private static Bunker TryCellar(WorldGen w, Rng rng, int si, int bi)
    {
        var b = w.Settlements[si].Buildings[bi];
        var inner = b.Footprint.Grow(-0.35f);
        float G(float v) => MathF.Ceiling((v + w.Half) / WorldGen.Cell) * WorldGen.Cell - w.Half;
        float Gd(float v) => MathF.Floor((v + w.Half) / WorldGen.Cell) * WorldGen.Cell - w.Half;
        float gx0 = G(inner.Position.X), gz0 = G(inner.Position.Y), gx1 = Gd(inner.End.X), gz1 = Gd(inner.End.Y);
        const float cs = Bunker.CellSize;
        // Raumbreite in Bunkerzellen, gerade Anzahl (6 m oder 12 m), damit sie genau auf Geländezellen liegt
        int Cells(float len) => len >= 4 * cs ? 4 : len >= 2 * cs ? 2 : 0;
        int W = Cells(gx1 - gx0), H = Cells(gz1 - gz0);
        if (W == 0 || H == 0) return null;
        if (W == 4 && rng.Chance(0.5)) W = 2;
        if (H == 4 && rng.Chance(0.5)) H = 2;
        int sx = (int)MathF.Floor((gx1 - gx0 - W * cs) / WorldGen.Cell + 0.001f), sz = (int)MathF.Floor((gz1 - gz0 - H * cs) / WorldGen.Cell + 0.001f);
        float ox = gx0 + rng.Int(0, sx + 1) * WorldGen.Cell, oz = gz0 + rng.Int(0, sz + 1) * WorldGen.Cell;
        var rect = new Rect2(ox, oz, W * cs, H * cs);
        foreach (var o in w.Bunkers)
            if (new Rect2(o.Bounds.Position.X, o.Bounds.Position.Z, o.Bounds.Size.X, o.Bounds.Size.Z).Grow(1f).Intersects(rect)) return null;
        // Luke: Zelle weg von Türen und Fenstern
        var cells = new List<(int i, int j)>();
        for (int i = 0; i < W; i++)
            for (int j = 0; j < H; j++)
            {
                var c = new Vector2(ox + (i + 0.5f) * cs, oz + (j + 0.5f) * cs);
                if (b.Openings.Any(op => op.Inside.DistanceTo(c) < 2.2f)) continue;
                cells.Add((i, j));
            }
        if (cells.Count == 0) return null;
        var (ci, cj) = cells[rng.Int(0, cells.Count)];
        var shaft = new Vector2(ox + (ci + 0.5f) * cs, oz + (cj + 0.5f) * cs);
        var bk = new Bunker
        {
            Tier = 0, Entrance = BunkerEntrance.Cellar, Settlement = si, Building = bi, Shaft = shaft,
            TopY = b.BaseY + 0.1f, FloorY = b.BaseY - 0.3f - Bunker.Slab - Bunker.RoomH,
            OriginX = shaft.X - cs / 2, OriginZ = shaft.Y - cs / 2,
        };
        bk.Rooms.Add(new BRoom { X = -ci, Z = -cj, W = W, H = H, Type = "Keller" });
        return bk;
    }

    // ------------------------------------------------------------------ Stufe 4 und 5 (mehrere Ebenen/Sektoren)

    private static readonly List<Bunker> _members = new();

    /// <summary>Raum (Rechteck, Y-Bereich von <paramref name="bk"/>) trifft Raum oder Schacht eines anderen Teils derselben Anlage.</summary>
    private static bool RoomHit(Bunker bk, Bunker o, Rect2 rect)
    {
        var (lo, hi) = bk.RoomY;
        var (olo, ohi) = o.RoomY;
        if (lo < ohi && olo < hi)
            foreach (var orr in o.Rooms) if (o.WorldRect(orr).Grow(1.0f).Intersects(rect)) return true;
        // Schacht von o (zwischen seiner Decke und der Ebene darüber)
        if (o.Entrance == BunkerEntrance.Inner && lo < o.TopY && o.CeilTop < hi && o.ShaftRect.Grow(1.0f).Intersects(rect)) return true;
        return false;
    }

    /// <summary>Innerer Schacht von <paramref name="bk"/> trifft Räume eines anderen Teils (außer der Ebene darüber, in die er mündet).</summary>
    private static bool ShaftHit(Bunker bk, Bunker o)
    {
        float lo = bk.CeilTop, hi = bk.TopY - 0.4f;
        var (olo, ohi) = o.RoomY;
        if (!(lo < ohi && olo < hi)) return false;
        foreach (var orr in o.Rooms) if (o.WorldRect(orr).Grow(0.8f).Intersects(bk.ShaftRect)) return true;
        return false;
    }

    private static void GenerateDeep(WorldGen w, Rng rng)
    {
        int want4 = Math.Max(1, (int)MathF.Round(w.Cfg.Size * (float)w.Cfg.Size / (2000f * 2000f)));
        for (int tier = 4; tier <= 5; tier++)
        {
            int want = tier == 4 ? want4 : 1, got = 0;
            for (int t = 0; t < 700 && got < want; t++)
            {
                _members.Clear();
                Bunker top = null;
                if (tier == 5 && t < 350 && rng.Chance(0.7))
                {
                    // Auch ein unscheinbares, abgelegenes Haus kann den Einstieg bilden (01c)
                    var cands = new List<(int si, int bi)>();
                    for (int si = 0; si < w.Settlements.Count; si++)
                    {
                        var s = w.Settlements[si];
                        if (s.Type is not (SettlementType.Hut or SettlementType.ForestHouse or SettlementType.Farm)) continue;
                        for (int bi = 0; bi < s.Buildings.Count; bi++)
                            if (s.Buildings[bi].Enterable && s.Buildings[bi].Kind != BuildingKind.Church && !w.Bunkers.Any(x => x.Settlement == si && x.Building == bi)) cands.Add((si, bi));
                    }
                    if (cands.Count == 0) continue;
                    var (csi, cbi) = cands[rng.Int(0, cands.Count)];
                    var kind = w.Settlements[csi].Buildings[cbi].Kind;
                    top = TryInBuilding(w, rng, csi, cbi, 5, kind is BuildingKind.Shed or BuildingKind.Barn or BuildingKind.Hut ? BunkerEntrance.Boards : BunkerEntrance.Shelf);
                }
                else
                {
                    float lim = w.Half - 300f;
                    var p = new Vector2(rng.Range(-lim, lim), rng.Range(-lim, lim));
                    if (w.SettlementAt(p.X, p.Y, 220f) != null || w.RoadMask(p.X, p.Y) > 0.001f || w.Height(p.X, p.Y) > 150f) continue;
                    float sl = w.Slope(p.X, p.Y);
                    if (sl > 0.3f && sl < 0.8f) top = TryPortal(w, rng, p, tier);
                    else if (sl <= 0.35f) top = TryWell(w, rng, p, 0, 0, tier);
                }
                if (top == null) continue;
                top.Complex = top.Id = w.Bunkers.Count;
                _members.Add(top);
                bool ok;
                if (tier == 4) ok = AddLevel(w, rng, top, 6.0f, "") != null;
                else
                {
                    var a = AddLevel(w, rng, top, 6.0f, "Sektor A");
                    ok = a != null && AddLevel(w, rng, top, 8.7f, "Sektor B") != null && AddLevel(w, rng, a, 6.0f, "Sektor A, Tiefe") != null;
                }
                if (!ok) { top.Complex = -1; continue; }
                foreach (var m in _members) Add(w, m);
                got++;
            }
        }
        _members.Clear();
    }

    private static Bunker AddLevel(WorldGen w, Rng rng, Bunker parent, float drop, string sector)
    {
        var rooms = Enumerable.Range(1, parent.Rooms.Count - 1)
            .Where(k => !parent.Rooms[k].Corridor && !parent.BehindLock(k) && k != parent.SecretRoom && k != parent.TechRoom
                && !_members.Any(m => m.Above == parent.Id && parent.WorldRect(parent.Rooms[k]).HasPoint(m.Shaft))).ToList();
        if (rooms.Count == 0) return null;
        for (int t = 0; t < 16; t++)
        {
            var room = parent.Rooms[rooms[rng.Int(0, rooms.Count)]];
            int cx = room.X + rng.Int(0, room.W), cz = room.Z + rng.Int(0, room.H);
            var c = new Vector2(parent.OriginX + (cx + 0.5f) * Bunker.CellSize, parent.OriginZ + (cz + 0.5f) * Bunker.CellSize);
            if (parent.Doors.Any(d => parent.DoorCenter(d).c.DistanceTo(c) < 2.0f)) continue;
            var bk = new Bunker
            {
                Tier = parent.Tier, Entrance = BunkerEntrance.Inner, Shaft = c, TopY = parent.FloorY, FloorY = parent.FloorY - drop,
                Complex = parent.Complex, Level = parent.Level + 1, Above = parent.Id, Sector = sector, Id = w.Bunkers.Count + _members.Count,
            };
            if (_members.Any(o => o != parent && ShaftHit(bk, o))) continue;
            if (!Layout(w, bk, rng)) continue;
            _members.Add(bk);
            return bk;
        }
        return null;
    }

    /// <summary>Neues Rechteck an Seite <paramref name="side"/> von P; Tür in P-Zelle k, ausgerichtet auf Zelle j des neuen Rechtecks.</summary>
    private static (int x, int z, BDoor door) Attach(BRoom P, int side, int k, int w, int h, int j)
    {
        switch (side)
        {
            case 0: { int cx = P.X + k; return (cx - j, P.Z - h, new BDoor { Horizontal = true, Line = P.Z, Cell = cx }); }
            case 2: { int cx = P.X + k; return (cx - j, P.Z + P.H, new BDoor { Horizontal = true, Line = P.Z + P.H, Cell = cx }); }
            case 1: { int cz = P.Z + k; return (P.X + P.W, cz - j, new BDoor { Horizontal = false, Line = P.X + P.W, Cell = cz }); }
            default: { int cz = P.Z + k; return (P.X - w, cz - j, new BDoor { Horizontal = false, Line = P.X, Cell = cz }); }
        }
    }

    private static BDoor AttachDoorAtEnd(BRoom corridor, int side) => side switch
    {
        0 => new BDoor { Horizontal = true, Line = corridor.Z, Cell = corridor.X },
        2 => new BDoor { Horizontal = true, Line = corridor.Z + corridor.H, Cell = corridor.X },
        1 => new BDoor { Horizontal = false, Line = corridor.X + corridor.W, Cell = corridor.Z },
        _ => new BDoor { Horizontal = false, Line = corridor.X, Cell = corridor.Z },
    };

    private static (int x, int z) PlaceAtEnd(BRoom c, int side, int w, int h, Rng r)
    {
        switch (side)
        {
            case 0: return (c.X - r.Int(0, w), c.Z - h);
            case 2: return (c.X - r.Int(0, w), c.Z + c.H);
            case 1: return (c.X + c.W, c.Z - r.Int(0, h));
            default: return (c.X - w, c.Z - r.Int(0, h));
        }
    }

    private static void AssignTier3(Bunker bk, Rng r)
    {
        var real = Enumerable.Range(1, bk.Rooms.Count - 1).Where(i => !bk.Rooms[i].Corridor).ToList();
        if (real.Count < 2) return;
        bool IsAncestor(int a, int of) { for (int k = of; k >= 0; k = bk.Rooms[k].Parent) if (k == a) return true; return false; }
        bk.TechRoom = real[r.Int(0, real.Count)];
        bk.Rooms[bk.TechRoom].Type = "Technik";
        var lockable = real.Where(i => i != bk.TechRoom && !IsAncestor(i, bk.TechRoom)).ToList();
        if (lockable.Count == 0) { bk.Rooms[bk.TechRoom].Type = "Lager"; bk.TechRoom = -1; return; }
        bk.LockedRoom = lockable[r.Int(0, lockable.Count)];
        bk.Rooms[bk.LockedRoom].Type = bk.Tier switch { 3 => "Krankenstation", 4 => bk.Level == 0 ? "Archiv" : "Sperrlabor", _ => bk.Level == 0 ? "Leitstand" : "Sperrlabor" };
        foreach (var d in bk.Doors) if (d.Room == bk.LockedRoom) d.Locked = true;
        var fuse = Enumerable.Range(0, bk.Rooms.Count).Where(i => !bk.Rooms[i].Corridor && !bk.BehindLock(i) && i != bk.TechRoom).ToList();
        bk.FuseRoom = fuse.Count > 0 ? fuse[r.Int(0, fuse.Count)] : 0;
    }

    private static Vector2? FindVent(WorldGen w, Bunker bk, Rng r)
    {
        for (int t = 0; t < 12; t++)
        {
            var room = bk.Rooms[r.Int(0, bk.Rooms.Count)];
            var wr = bk.WorldRect(room);
            var p = new Vector2(r.Range(wr.Position.X + 0.6f, wr.End.X - 0.6f), r.Range(wr.Position.Y + 0.6f, wr.End.Y - 0.6f));
            if (w.Obstacles.Inside(p.X, p.Y, 1.5f) || w.RoadMask(p.X, p.Y) > 0.05f) continue;
            if (bk.ShaftRect.Grow(1.5f).HasPoint(p)) continue;
            return p;
        }
        return null;
    }
}
