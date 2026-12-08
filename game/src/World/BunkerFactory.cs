using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Baut Bunkeranlagen aus den Generatordaten: Räume, Gänge, Schacht mit Leiter, Einrichtung, Strom, Sicherheitstür.</summary>
public static class BunkerFactory
{
    private const float T = 0.3f;          // Wandstärke
    private const float DoorW = 1.3f, DoorH = 2.15f;

    public static Structure Build(WorldGen w, Bunker b, int structId, List<BuildingFactory.ContainerInfo> containers, InteractWorld iw)
    {
        var st = new Structure(structId, "Bunker_" + b.Id, Rng.Mix(w.SeedHash, (ulong)b.Id + 77000)) { CastShadow = false, VisibilityEnd = 170f };
        var r = new Rng(Rng.Mix(w.SeedHash, (ulong)b.Id + 88000));
        float y0 = b.FloorY, yc = b.FloorY + Bunker.RoomH;
        var doors = new HashSet<(bool, int, int)>();
        foreach (var d in b.Doors) doors.Add((d.Horizontal, d.Line, d.Cell));
        // tiefere Ebenen/Sektoren, deren Schacht in dieser Ebene mündet (Stufe 4/5)
        var below = w.Bunkers.Where(x => x.Above == b.Id).ToList();

        for (int ri = 0; ri < b.Rooms.Count; ri++)
        {
            var room = b.Rooms[ri];
            var wr = b.WorldRect(room);
            Rect2? floorHole = null;
            foreach (var c in below) if (wr.HasPoint(c.Shaft)) floorHole = c.ShaftRect;
            st.SlabWithHole(Mat.Concrete, wr.Grow(T / 2), y0 - Bunker.Slab, y0, floorHole, y0, null, 1, true);
            // Decke zerstörbar (Durchbruch von oben), über dem Einstiegsraum mit Schachtöffnung
            st.SlabWithHole(Mat.Concrete, wr.Grow(T / 2), yc, yc + Bunker.Slab, ri == 0 ? b.ShaftRect : null, y0);
            Walls(st, b, room, doors, y0);
        }

        // Schacht mit Leiter
        var sr = b.ShaftRect;
        float sy0 = yc, sy1 = b.TopY;
        if (b.Entrance == BunkerEntrance.Well)
        {
            float g = w.Height(b.Shaft.X, b.Shaft.Y);
            ShaftWalls(st, sr, sy0, g - 0.25f, Mat.Concrete, y0);
            ShaftWalls(st, sr, g - 0.25f, sy1, Mat.Brick, g);
            // Steinplatte um den Brunnen deckt die geöffneten Geländezellen ab
            var cells = CellRect(w, sr.Grow(-0.05f));
            float hmin = float.MaxValue, hmax = float.MinValue;
            for (float x = cells.Position.X; x <= cells.End.X + 0.01f; x += WorldGen.Cell)
                for (float z = cells.Position.Y; z <= cells.End.Y + 0.01f; z += WorldGen.Cell)
                { float h = w.Height(x, z); hmin = MathF.Min(hmin, h); hmax = MathF.Max(hmax, h); }
            st.SlabWithHole(Mat.Concrete, cells.Grow(0.3f), hmin - 0.6f, hmax + 0.08f, sr.Grow(0.2f), hmax, null, 1, true);
            var grate = iw.Create(st.Root, IKind.Grate, new Vector3(sr.GetCenter().X, sy1 + 0.03f, sr.GetCenter().Y), 0, Vector3.Zero,
                new Vector3(Bunker.ShaftSize + 0.3f, 0.06f, Bunker.ShaftSize + 0.3f), Structure.Steel,
                "Alter Brunnen ohne Wasser. Aus der Tiefe summt leise eine Lüftung.", b.Id);
            grate.HideWhenOpen = true;
        }
        else if (b.Entrance == BunkerEntrance.Inner)
        {
            ShaftWalls(st, sr, sy0, sy1 - Bunker.Slab, Mat.Concrete, y0);
            // Geländer um die Öffnung in der Ebene darüber, offen zur Leiterseite (Norden)
            float ry = sy1, rh = 1.0f, rt = 0.06f;
            float x0 = sr.Position.X - 0.1f, x1 = sr.End.X + 0.1f, z0 = sr.Position.Y, z1 = sr.End.Y + 0.1f;
            st.Box(Mat.Steel, new Vector3((x0 + x1) / 2, ry + rh / 2, z1), new Vector3(x1 - x0, rh, rt), ry, true, null, 1, true);
            st.Box(Mat.Steel, new Vector3(x0, ry + rh / 2, (z0 + z1) / 2), new Vector3(rt, rh, z1 - z0), ry, true, null, 1, true);
            st.Box(Mat.Steel, new Vector3(x1, ry + rh / 2, (z0 + z1) / 2), new Vector3(rt, rh, z1 - z0), ry, true, null, 1, true);
        }
        else ShaftWalls(st, sr, sy0, sy1, Mat.Concrete, y0);
        if (b.Entrance == BunkerEntrance.Portal) Portal(st, b, iw);
        Ladder(st, sr, y0, sy1);
        Interactable gate = null;
        foreach (var it in iw.All) if (it.Bunker == b.Id && it.Kind is IKind.Hatch or IKind.Boards or IKind.Grate) gate = it;
        iw.Ladders.Add((new Aabb(new Vector3(sr.Position.X + 0.05f, y0 - 0.2f, sr.Position.Y + 0.05f), new Vector3(sr.Size.X - 0.1f, sy1 + 1.3f - (y0 - 0.2f), sr.Size.Y - 0.1f)), sy1, gate));   // bis 1,3 m über die Oberkante: wer oben über dem offenen Schacht steht, greift die Leiter (B41-1)

        // Einrichtung
        var lights = new List<Light3D>();
        for (int ri = 0; ri < b.Rooms.Count; ri++)
        {
            var room = b.Rooms[ri];
            var wr = b.WorldRect(room);
            if (room.Corridor) continue;
            Furnish(w, st, b, ri, room, wr, r, containers, iw, below);
            if (b.Tier >= 3)
            {
                var light = new OmniLight3D { Position = new Vector3(wr.GetCenter().X, yc - 0.3f, wr.GetCenter().Y), OmniRange = MathF.Max(wr.Size.X, wr.Size.Y) * 0.9f, LightEnergy = 1.1f, LightColor = new Color(1f, 0.92f, 0.78f), ShadowEnabled = false, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 40f, DistanceFadeLength = 20f };
                st.Root.AddChild(light);
                lights.Add(light);
            }
        }
        if (lights.Count > 0) iw.BunkerLights[b.Id] = lights;

        // Zugemauerte Durchgänge (Geheimraum): frische Ziegel, einschlagbar
        foreach (var d in b.Doors)
        {
            if (!d.Sealed) continue;
            var (c, alongX) = DoorCenter(b, d);
            var size = alongX ? new Vector3(DoorW, DoorH, 0.24f) : new Vector3(0.24f, DoorH, DoorW);
            st.Box(Mat.Brick, new Vector3(c.X, y0 + DoorH / 2, c.Y), size, y0);
            var outward = alongX ? new Vector3(0, 0, 0.2f) : new Vector3(0.2f, 0, 0);
            // Hinweis auf der Seite des Elternraums
            var pr = b.WorldRect(b.Rooms[b.Rooms[d.Room].Parent]);
            var hp = new Vector3(c.X, y0 + 1.2f, c.Y);
            hp += pr.HasPoint(new Vector2(hp.X + outward.X, hp.Z + outward.Z)) ? outward : -outward;
            iw.Create(st.Root, IKind.Hint, hp, alongX ? 0 : MathF.PI / 2, Vector3.Zero, new Vector3(0.5f, 0.4f, 0.05f), Structure.Steel,
                "Frisch vermauerte Ziegel in der Betonwand. Dahinter klingt es hohl.", b.Id);
        }

        // Sicherheitstür vor der Krankenstation
        foreach (var d in b.Doors)
        {
            if (!d.Locked) continue;
            var (c, alongX) = DoorCenter(b, d);
            var it = iw.Create(st.Root, IKind.SecDoor, new Vector3(c.X, y0 + DoorH / 2, c.Y), alongX ? 0 : MathF.PI / 2, Vector3.Zero,
                new Vector3(DoorW, DoorH, 0.12f), Structure.Steel, "Sicherheitstür", b.Id);
            it.OpenOffset = alongX ? new Vector3(DoorW, 0, 0) : new Vector3(0, 0, DoorW);
        }

        // Lüftungsrohr an der Oberfläche
        if (b.Vent is Vector2 v)
        {
            float g = w.Height(v.X, v.Y);
            iw.Create(st.Root, IKind.Hint, new Vector3(v.X, g + 0.45f, v.Y), r.Range(0, MathF.Tau), Vector3.Zero, new Vector3(0.22f, 0.9f, 0.22f), Structure.Steel,
                "Ein Lüftungsrohr ragt aus dem Boden. Darunter summt es leise.", b.Id);
        }
        // Auftragsgut für Bergungsaufträge (Kapitel 09)
        foreach (var q in w.Quests.Where(q => q.Type == QuestType.Bergen && q.Bunker == b.Id && q.CargoRoom >= 0))
        {
            var c = b.WorldRect(b.Rooms[q.CargoRoom]).GetCenter();
            var cg = iw.Create(st.Root, IKind.Cargo, new Vector3(c.X + 0.5f, b.FloorY + 0.16f, c.Y + 0.3f), 0.4f, Vector3.Zero, new Vector3(0.55f, 0.32f, 0.38f), Structure.Steel, q.Cargo, b.Id);
            cg.Tag = q.Id; cg.HideWhenOpen = true;
        }
        return st;
    }

    /// <summary>Stollenmund: Betonblock im Hang mit verrosteter Stahltür talwärts.</summary>
    private static void Portal(Structure st, Bunker b, InteractWorld iw)
    {
        var r = b.PortalRect;
        float fl = b.TopY, roof = b.PortalRoof, wb = fl - 1.5f, t = 0.3f;
        st.SlabWithHole(Mat.Concrete, r, fl - 0.5f, fl, b.ShaftRect, fl, null, 1, true);
        st.Box(Mat.Concrete, new Vector3(r.GetCenter().X, roof + 0.15f, r.GetCenter().Y), new Vector3(r.Size.X + 0.4f, 0.3f, r.Size.Y + 0.4f), fl, true, null, 1, true);
        float hh = roof - wb, ym = (wb + roof) / 2;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side is 0 or 2;
            float line = side switch { 0 => r.Position.Y + t / 2, 2 => r.End.Y - t / 2, 1 => r.End.X - t / 2, _ => r.Position.X + t / 2 };
            float a0 = alongX ? r.Position.X : r.Position.Y, a1 = alongX ? r.End.X : r.End.Y;
            void Seg(float s0, float s1, float yb, float yt)
            {
                if (s1 - s0 < 0.02f || yt - yb < 0.02f) return;
                var c = alongX ? new Vector3((s0 + s1) / 2, (yb + yt) / 2, line) : new Vector3(line, (yb + yt) / 2, (s0 + s1) / 2);
                var sz = alongX ? new Vector3(s1 - s0, yt - yb, t) : new Vector3(t, yt - yb, s1 - s0);
                st.Box(Mat.Concrete, c, sz, fl, true, null, 1, true);
            }
            if (side != b.PortalDoor) { Seg(a0, a1, wb, roof); continue; }
            float m = (a0 + a1) / 2;
            Seg(a0, m - DoorW / 2, wb, roof);
            Seg(m + DoorW / 2, a1, wb, roof);
            Seg(m - DoorW / 2, m + DoorW / 2, fl + 2.2f, roof);
            Seg(m - DoorW / 2, m + DoorW / 2, wb, fl);
            // Stahltür, Angel an der linken Laibung
            var hinge = alongX ? new Vector3(m - DoorW / 2 + 0.03f, fl + 1.08f, line) : new Vector3(line, fl + 1.08f, m - DoorW / 2 + 0.03f);
            var door = iw.Create(st.Root, IKind.Door, hinge, alongX ? 0 : -MathF.PI / 2, new Vector3((DoorW - 0.06f) / 2, 0, 0), new Vector3(DoorW - 0.08f, 2.12f, 0.08f), Structure.Steel,
                "Verrostete Stahltür im Hang, halb zugewachsen.", b.Id);
            door.MaxHp = door.Hp = BunkerDoorHp;   // Metalltür im Vorbild 1.000 (Mmetal), Lord 8.12.
            door.OpenYaw = side is 0 or 3 ? -MathF.PI / 2 * 0.95f : MathF.PI / 2 * 0.95f;
        }
    }

    public const float BunkerDoorHp = 1000f, OldBunkerDoorHp = 1200f;

    private static Rect2 CellRect(WorldGen w, Rect2 r)
    {
        float x0 = MathF.Floor((r.Position.X + w.Half) / WorldGen.Cell) * WorldGen.Cell - w.Half;
        float z0 = MathF.Floor((r.Position.Y + w.Half) / WorldGen.Cell) * WorldGen.Cell - w.Half;
        float x1 = (MathF.Floor((r.End.X + w.Half) / WorldGen.Cell) + 1) * WorldGen.Cell - w.Half;
        float z1 = (MathF.Floor((r.End.Y + w.Half) / WorldGen.Cell) + 1) * WorldGen.Cell - w.Half;
        return new Rect2(x0, z0, x1 - x0, z1 - z0);
    }

    public static (Vector2 c, bool alongX) DoorCenter(Bunker b, BDoor d) => b.DoorCenter(d);

    private static void Walls(Structure st, Bunker b, BRoom room, HashSet<(bool, int, int)> doors, float y0)
    {
        float cs = Bunker.CellSize, h = Bunker.RoomH;
        for (int side = 0; side < 4; side++)
        {
            bool horiz = side is 0 or 2;
            int line = side switch { 0 => room.Z, 2 => room.Z + room.H, 1 => room.X + room.W, _ => room.X };
            int start = horiz ? room.X : room.Z, count = horiz ? room.W : room.H;
            float lineW = horiz ? b.OriginZ + line * cs : b.OriginX + line * cs;
            float baseW = horiz ? b.OriginX : b.OriginZ;
            int run0 = int.MinValue;   // Zellen können negativ sein (Raster um den Schacht): -1 ist kein Leerwert
            void Seg(float a0, float a1, float yb, float yt)
            {
                if (a1 - a0 < 0.02f) return;
                var c = horiz ? new Vector3((a0 + a1) / 2, (yb + yt) / 2, lineW) : new Vector3(lineW, (yb + yt) / 2, (a0 + a1) / 2);
                var s = horiz ? new Vector3(a1 - a0, yt - yb, T) : new Vector3(T, yt - yb, a1 - a0);
                st.Box(Mat.Concrete, c, s, y0, true, null, 1, true);
            }
            for (int k = 0; k <= count; k++)
            {
                int cell = start + k;
                bool door = k < count && doors.Contains((horiz, line, cell));
                bool end = k == count;
                if (!door && !end) { if (run0 == int.MinValue) run0 = cell; continue; }
                if (run0 != int.MinValue)
                {
                    float a0 = baseW + run0 * cs - T / 2, a1 = baseW + cell * cs + (end ? T / 2 : 0);
                    Seg(a0, a1, y0, y0 + h);
                    run0 = int.MinValue;
                }
                if (door)
                {
                    float c0 = baseW + cell * cs, c1 = c0 + cs, m = (c0 + c1) / 2;
                    Seg(c0, m - DoorW / 2, y0, y0 + h);
                    Seg(m + DoorW / 2, c1, y0, y0 + h);
                    Seg(m - DoorW / 2, m + DoorW / 2, y0 + DoorH, y0 + h);
                }
            }
        }
    }

    private static void ShaftWalls(Structure st, Rect2 sr, float yb, float yt, Mat m, float floorY)
    {
        if (yt - yb < 0.05f) return;
        const float t = 0.2f;
        float ym = (yb + yt) / 2, hh = yt - yb;
        float x0 = sr.Position.X, x1 = sr.End.X, z0 = sr.Position.Y, z1 = sr.End.Y;
        st.Box(m, new Vector3((x0 + x1) / 2, ym, z0 - t / 2), new Vector3(sr.Size.X + 2 * t, hh, t), floorY, true, null, 1, true);
        st.Box(m, new Vector3((x0 + x1) / 2, ym, z1 + t / 2), new Vector3(sr.Size.X + 2 * t, hh, t), floorY, true, null, 1, true);
        st.Box(m, new Vector3(x0 - t / 2, ym, (z0 + z1) / 2), new Vector3(t, hh, sr.Size.Y), floorY, true, null, 1, true);
        st.Box(m, new Vector3(x1 + t / 2, ym, (z0 + z1) / 2), new Vector3(t, hh, sr.Size.Y), floorY, true, null, 1, true);
    }

    private static void Ladder(Structure st, Rect2 sr, float yb, float yt)
    {
        // an der Nordwand des Schachts: zwei Holme, Sprossen alle 0,3 m (ohne Kollision)
        float z = sr.Position.Y + 0.06f, cx = sr.GetCenter().X, hh = yt - yb;
        st.Box(Mat.Steel, new Vector3(cx - 0.22f, yb + hh / 2, z), new Vector3(0.05f, hh, 0.05f), yb, false, null, 1, true);
        st.Box(Mat.Steel, new Vector3(cx + 0.22f, yb + hh / 2, z), new Vector3(0.05f, hh, 0.05f), yb, false, null, 1, true);
        for (float y = yb + 0.3f; y < yt - 0.05f; y += 0.3f)
            st.Box(Mat.Steel, new Vector3(cx, y, z), new Vector3(0.44f, 0.035f, 0.035f), yb, false, null, 1, true);
    }

    private static string TableFor(string type) => type switch
    {
        "Schutzraum" or "Vorratskammer" or "Vorratslager" or "Vorraum" => "bunker_vorrat",
        "Werkstatt" or "Technik" or "Funkraum" => "bunker_technik",
        "Krankenstation" => "bunker_kranken",
        "Labor" or "Sperrlabor" or "Kühlraum" => "bunker_labor",
        "Archiv" or "Büro" or "Leitstand" => "bunker_archiv",
        "Versorgung" => "bunker_vorrat",
        "Keller" => "keller",
        "Geheimraum" => "bunker_geheim",
        "Lager" or "Schleuse" => "bunker_lager",
        _ => "haus",
    };

    private static void Furnish(WorldGen w, Structure st, Bunker b, int ri, BRoom room, Rect2 wr, Rng r, List<BuildingFactory.ContainerInfo> containers, InteractWorld iw, List<Bunker> below)
    {
        float y0 = b.FloorY;
        var inner = wr.Grow(-T / 2 - 0.1f);
        Vector3 Corner(int cx, int cz, float ox, float oz) =>
            new(cx < 0 ? inner.Position.X + ox : inner.End.X - ox, y0, cz < 0 ? inner.Position.Y + oz : inner.End.Y - oz);
        // Türen dieses Raums freihalten (Durchgang mindestens 1,5 m um die Türmitte)
        var doorPts = new List<Vector2>();
        foreach (var d in b.Doors)
            if (d.Room == ri || b.Rooms[d.Room].Parent == ri) doorPts.Add(DoorCenter(b, d).c);
        var crateRects = new List<Rect2>();   // V9b: Betten und Regale nicht in die Kisten stellen (Bau-QS Runde 34)
        bool Blocked(Vector3 c, Vector3 size)
        {
            var rect = new Rect2(c.X - size.X / 2, c.Z - size.Z / 2, size.X, size.Z);
            foreach (var cr in crateRects) if (cr.Intersects(rect)) return true;
            foreach (var dp in doorPts)
            {
                float cx = Math.Clamp(dp.X, rect.Position.X, rect.End.X), cz = Math.Clamp(dp.Y, rect.Position.Y, rect.End.Y);
                if (new Vector2(cx - dp.X, cz - dp.Y).Length() < 1.5f) return true;
            }
            foreach (var cb in below) if (cb.ShaftRect.Grow(1.3f).Intersects(rect)) return true;
            return ri == 0 && b.ShaftRect.Grow(0.7f).Intersects(rect);
        }
        bool nearShaft(Vector3 p) => Blocked(p, new Vector3(1.0f, 0.8f, 0.7f));

        // Behälter
        int crates = room.Type is "Vorratslager" or "Lager" or "Geheimraum" ? 2 : 1;
        var corners = new List<(int, int)> { (-1, -1), (1, -1), (1, 1), (-1, 1) };
        for (int k = corners.Count - 1; k > 0; k--) { int j = r.Int(0, k + 1); (corners[k], corners[j]) = (corners[j], corners[k]); }
        int ci = 0;
        for (int n = 0; n < crates && ci < corners.Count; ci++)
        {
            var p = Corner(corners[ci].Item1, corners[ci].Item2, 0.65f, 0.5f) + new Vector3(0, 0.4f, 0);
            if (nearShaft(p)) continue;
            BuildingFactory.AddCrate(st.Root, containers, w, p, TableFor(room.Type), placeTier: b.Tier);
            crateRects.Add(new Rect2(p.X - 0.6f, p.Z - 0.45f, 1.2f, 0.9f));
            n++;
        }
        if (ri == b.FuseRoom)
        {
            bool placed = false;
            for (; ci < corners.Count && !placed; ci++)
            {
                var p = Corner(corners[ci].Item1, corners[ci].Item2, 0.65f, 0.5f) + new Vector3(0, 0.4f, 0);
                if (nearShaft(p)) continue;
                BuildingFactory.AddCrate(st.Root, containers, w, p, "bunker_sicherung", placeTier: b.Tier);
                crateRects.Add(new Rect2(p.X - 0.6f, p.Z - 0.45f, 1.2f, 0.9f));
                placed = true;
            }
            // Pflichtfund: notfalls in der Raummitte
            if (!placed) BuildingFactory.AddCrate(st.Root, containers, w, new Vector3(inner.GetCenter().X + 0.8f, y0 + 0.4f, inner.GetCenter().Y), "bunker_sicherung", placeTier: b.Tier);
        }

        switch (room.Type)
        {
            case "Schutzraum" or "Schlafraum" or "Schlafsaal" or "Krankenstation":
            {
                // Betten an der längeren Wand
                bool alongX = wr.Size.X >= wr.Size.Y;
                int beds = Math.Max(1, (int)((alongX ? inner.Size.X : inner.Size.Y) / 1.4f) - 1);
                for (int k = 0; k < beds; k++)
                {
                    float a = (k + 0.5f) / beds;
                    var p = alongX ? new Vector3(inner.Position.X + a * inner.Size.X, y0 + 0.25f, inner.Position.Y + 1.05f)
                                   : new Vector3(inner.Position.X + 1.05f, y0 + 0.25f, inner.Position.Y + a * inner.Size.Y);
                    var bs = alongX ? new Vector3(0.95f, 0.5f, 2.0f) : new Vector3(2.0f, 0.5f, 0.95f);
                    if (Blocked(p, bs)) continue;
                    st.Box(Mat.Wood, p, bs, y0);
                }
                break;
            }
            case "Labor" or "Sperrlabor" or "Kühlraum":
            {
                // Labortische in der Raummitte
                bool alongX = wr.Size.X >= wr.Size.Y;
                float len = (alongX ? inner.Size.X : inner.Size.Y) - 3.0f;
                if (len < 1.0f) break;
                var p = new Vector3(inner.GetCenter().X, y0 + 0.45f, inner.GetCenter().Y);
                var ts = alongX ? new Vector3(len, 0.9f, 0.9f) : new Vector3(0.9f, 0.9f, len);
                if (!Blocked(p, ts)) st.Box(Mat.Steel, p, ts, y0);
                break;
            }
            case "Archiv" or "Büro" or "Leitstand":
            {
                // Aktenschränke an zwei Wänden
                for (int k = 0; k < 2; k++)
                {
                    bool alongX = k == 0;
                    float len = (alongX ? inner.Size.X : inner.Size.Y) - 2.6f;
                    if (len < 1.0f) continue;
                    var p = alongX ? new Vector3(inner.GetCenter().X, y0 + 1.0f, inner.Position.Y + 0.25f) : new Vector3(inner.Position.X + 0.25f, y0 + 1.0f, inner.GetCenter().Y);
                    var ss = alongX ? new Vector3(len, 2.0f, 0.45f) : new Vector3(0.45f, 2.0f, len);
                    if (!Blocked(p, ss)) st.Box(Mat.Steel, p, ss, y0);
                }
                break;
            }
            case "Vorratslager" or "Lager" or "Vorratskammer" or "Werkstatt" or "Versorgung" or "Keller":
            {
                // Regale an einer Wand
                bool alongX = r.Chance(0.5);
                float len = (alongX ? inner.Size.X : inner.Size.Y) - 2.4f;
                if (len < 1.2f) break;
                var p = alongX ? new Vector3(inner.GetCenter().X, y0 + 0.9f, inner.End.Y - 0.3f) : new Vector3(inner.End.X - 0.3f, y0 + 0.9f, inner.GetCenter().Y);
                var ss = alongX ? new Vector3(len, 1.8f, 0.5f) : new Vector3(0.5f, 1.8f, len);
                if (!Blocked(p, ss)) st.Box(Mat.Wood, p, ss, y0);
                break;
            }
            case "Technik":
            {
                var gp = new Vector3(inner.GetCenter().X, y0 + 0.6f, inner.GetCenter().Y);
                if (!Blocked(gp, new Vector3(1.6f, 1.2f, 1.0f))) st.Box(Mat.Steel, gp, new Vector3(1.6f, 1.2f, 1.0f), y0, true, null, 1, true);
                var sp = new Vector3(inner.Position.X + 0.12f, y0 + 1.4f, inner.GetCenter().Y);
                iw.Create(st.Root, IKind.Switch, sp, MathF.PI / 2, Vector3.Zero, new Vector3(0.6f, 0.7f, 0.18f), Structure.Steel, "Stromverteiler", b.Id);
                break;
            }
        }
    }
}
