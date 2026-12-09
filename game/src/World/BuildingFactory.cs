using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Baut Siedlungen aus den Grundrissen des Generators als zerstörbare Bauteile (Kapitel 04):
/// begehbare Häuser mit Tür, Fenstern und Dach, massive Stadtblöcke, Behälter, Bunkerzugänge und Hinweise.
/// </summary>
public static class BuildingFactory
{
    /// <summary>Sichtweite der Ortsgebäude: knapp unter der Geländesichtweite (Chunkmitte ≤ ViewDistance, mind. 1000 m).</summary>
    public const float TownVisibility = 940f;
    public sealed class ContainerInfo { public int Id; public string Table; public Vector3 Pos; public ulong Seed; public CrateLook Look; public float Yaw; public Rect2 Room; public Actors.LootState State; public int PlaceTier; }   // PlaceTier: Ort-Stufe für die Beutestufe (R-X3), Bunker = Bunkerstufe

    public static Structure Build(WorldGen w, Settlement s, int structId, List<ContainerInfo> containers, InteractWorld iw)
    {
        // Beta P1-6 0.40: Häuser nicht weiter zeigen als das Gelände (TerrainManager.ViewDistance ≥ 1000 m), sonst schweben ferne Orte
        var st = new Structure(structId, "Ort_" + s.Id, Rng.Mix(w.SeedHash, (ulong)s.Id + 4242)) { VisibilityEnd = TownVisibility };
        var r = new Rng(Rng.Mix(w.SeedHash, (ulong)s.Id + 991));
        int si = w.Settlements.IndexOf(s);
        bool notePlaced = false;
        for (int bi = 0; bi < s.Buildings.Count; bi++)
        {
            var b = s.Buildings[bi];
            if (b.Kind == BuildingKind.CityBlock) { CityBlock(st, b, r); continue; }
            var bunker = w.Bunkers.FirstOrDefault(x => x.Settlement == si && x.Building == bi && x.Entrance != BunkerEntrance.Well);
            if (PoiBlocks.Handles(w, b.Kind)) PoiBlocks.Build(st, b, s, containers, w, iw, bunker, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));   // Master v18 04d: aus Blöcken
            else House(st, b, r, s, containers, w, iw, bunker);
            // Notizen zu Anlagen in der Umgebung (Hinweis nach 01b)
            if (!notePlaced && bunker == null && b.Enterable && b.Kind is BuildingKind.House or BuildingKind.Farmhouse)
            {
                foreach (var bk in w.Bunkers.Where(x => x.NoteSettlement == si))
                {
                    var p = new Vector3(b.Center.X + r.Range(-1, 1), b.BaseY + 0.11f, b.Center.Y + r.Range(-1, 1));
                    iw.Create(st.Root, IKind.Note, p, r.Range(0, MathF.Tau), Vector3.Zero, new Vector3(0.3f, 0.02f, 0.21f), Art.Plaster, NoteText(w, s, bk));
                    notePlaced = true;
                }
            }
        }
        if (w.TownPlan31) TownFactory.Fences(st, w, s);   // Stadtbild: Grundstückszäune aus Blöcken
        foreach (var bd in w.Boards.Where(x => x.Settlement == si)) Board(st, bd, iw, s);
        foreach (var tr in w.Traders.Where(x => x.Settlement == si)) Stall(st, tr, iw);
        foreach (var vm in w.Vending.Where(x => x.Settlement == si)) VendBox(st, vm, iw);
        // Auftragsgut in Gebäuden (Kapitel 09)
        foreach (var q in w.Quests.Where(q => q.Type == QuestType.Bergen && q.TargetSettlement == si && q.AtBuilding))
        {
            var cg = iw.Create(st.Root, IKind.Cargo, QuestGen.CargoInBuilding(s.Buildings[q.TargetBuilding]), 0.4f, Vector3.Zero, new Vector3(0.55f, 0.32f, 0.38f), Structure.Steel, q.Cargo);
            cg.Tag = q.Id; cg.HideWhenOpen = true;
        }
        // Defekte Geräte für Reparaturaufträge (Kapitel 09)
        foreach (var q in w.Quests.Where(q => q.Type == QuestType.Reparieren && q.TargetSettlement == si))
        {
            var dv = iw.Create(st.Root, IKind.Device, q.DevicePos, q.DeviceYaw, Vector3.Zero, new Vector3(0.9f, 1.0f, 0.6f), Structure.Steel, q.Device);
            dv.Tag = q.Id;
        }
        return st;
    }

    /// <summary>Handelsposten (Kapitel 09 Handel): Theke unter einem Vordach auf vier Pfosten, Kisten und Säcke, Schild, Händler dahinter.</summary>
    private static void Stall(Structure st, Trader tr, InteractWorld iw)
    {
        var c = tr.Pos; float y = c.Y;
        var f = new Vector3(MathF.Sin(tr.Yaw), 0, MathF.Cos(tr.Yaw));   // zur Straße
        var sd = new Vector3(f.Z, 0, -f.X);
        float yawBox = MathF.Atan2(-sd.Z, sd.X);
        // Vordach und Pfosten
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f })
            st.BoxYaw(Mat.Wood, c + sd * (a * 2.1f) + f * (b * 1.6f) + Vector3.Up * 1.25f, new Vector3(0.14f, 2.7f, 0.14f), yawBox, y - 0.1f);
        st.BoxYaw(Mat.Roof, c + Vector3.Up * 2.66f, new Vector3(4.8f, 0.1f, 3.9f), yawBox, y, false);
        // Rückwand mit Regal, Kisten seitlich
        st.BoxYaw(Mat.Wood, c - f * 1.55f + Vector3.Up * 1.0f, new Vector3(4.2f, 2.0f, 0.12f), yawBox, y);
        st.BoxYaw(Mat.Wood, c - f * 1.25f + Vector3.Up * 1.1f, new Vector3(3.6f, 0.06f, 0.45f), yawBox, y, false);
        st.BoxYaw(Mat.Wood, c - f * 0.6f + sd * 2.6f + Vector3.Up * 0.35f, new Vector3(0.8f, 0.7f, 0.7f), yawBox + 0.2f, y);
        st.BoxYaw(Mat.Wood, c - f * 0.2f - sd * 2.7f + Vector3.Up * 0.3f, new Vector3(0.7f, 0.6f, 0.6f), yawBox - 0.15f, y);
        // Theke (Interaktion)
        var it = iw.Create(st.Root, IKind.Trader, c + f * 0.6f, tr.Yaw, new Vector3(0, 0.5f, 0), new Vector3(2.6f, 1.0f, 0.7f), Art.Wood, tr.Name);
        it.Tag = tr.Id;
        // Schild über der Theke
        var sign = new Node3D { Position = c + f * 1.62f + Vector3.Up * 2.25f, Rotation = new Vector3(0, tr.Yaw, 0) };
        st.Root.AddChild(sign);
        sign.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2.4f, 0.5f, 0.05f), Material = Art.Wood }, VisibilityRangeEnd = 200f });
        sign.AddChild(new Label3D { Text = "HANDEL", FontSize = 64, PixelSize = 0.0055f, Position = new Vector3(0, 0, 0.035f), Modulate = new Color(0.93f, 0.86f, 0.62f), OutlineSize = 0, Shaded = true, DoubleSided = false, VisibilityRangeEnd = 120f });
        // Händler hinter der Theke (lebende Figur: gleiches Modell, ruhige Haltung, saubere Kleidung)
        var npc = new MeshInstance3D { Mesh = TraderFigure(), Position = c - f * 0.45f, Rotation = new Vector3(0, tr.Yaw, 0), VisibilityRangeEnd = 160f };
        st.Root.AddChild(npc);
    }

    private static StandardMaterial3D _vendBody, _vendGlass;
    /// <summary>Automat: Blechkasten mit farbiger Front, beleuchtetem Fenster mit Fächern, Münzfeld und Ausgabeklappe.</summary>
    private static void VendBox(Structure st, VendingMachine vm, InteractWorld iw)
    {
        _vendBody ??= new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.33f, 0.34f), Metallic = 0.6f, Roughness = 0.5f };
        _vendGlass ??= new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.65f, 0.7f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f, Metallic = 0.2f };
        var front = vm.Kind switch { VendKind.Getraenke => new Color(0.55f, 0.1f, 0.08f), VendKind.Vorrat => new Color(0.12f, 0.24f, 0.46f), _ => new Color(0.1f, 0.42f, 0.22f) };
        var it = iw.Create(st.Root, IKind.Vending, vm.Pos, vm.Yaw, new Vector3(0, 0.92f, 0), new Vector3(0.95f, 1.84f, 0.8f), _vendBody, Vending.KindName(vm.Kind));
        it.Tag = vm.Id;
        var fm = new StandardMaterial3D { AlbedoColor = front, Roughness = 0.45f, Metallic = 0.3f };
        void Part(Vector3 pos, Vector3 size, Material m) => it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m }, Position = pos, VisibilityRangeEnd = 120f });
        Part(new Vector3(0, 1.62f, 0.405f), new Vector3(0.9f, 0.34f, 0.02f), fm);                    // Kopfschild
        Part(new Vector3(-0.12f, 1.0f, 0.39f), new Vector3(0.6f, 0.85f, 0.02f), new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.08f, 0.09f), EmissionEnabled = true, Emission = new Color(0.75f, 0.8f, 0.7f), EmissionEnergyMultiplier = 0.25f });   // Innenraum hinter Glas
        for (int k = 0; k < 4; k++) Part(new Vector3(-0.12f, 0.7f + k * 0.21f, 0.4f), new Vector3(0.58f, 0.025f, 0.03f), _vendBody);   // Fächer
        Part(new Vector3(-0.12f, 1.0f, 0.415f), new Vector3(0.62f, 0.88f, 0.012f), _vendGlass);
        Part(new Vector3(0.33f, 1.0f, 0.405f), new Vector3(0.2f, 0.85f, 0.02f), fm);                   // Bedienfeld
        Part(new Vector3(0.33f, 1.15f, 0.418f), new Vector3(0.1f, 0.14f, 0.01f), new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.12f, 0.1f), EmissionEnabled = true, Emission = new Color(0.3f, 0.9f, 0.4f), EmissionEnergyMultiplier = 0.6f });
        Part(new Vector3(-0.12f, 0.32f, 0.405f), new Vector3(0.6f, 0.2f, 0.03f), new StandardMaterial3D { AlbedoColor = new Color(0.06f, 0.06f, 0.06f) });  // Ausgabe
        it.Pivot.AddChild(new Label3D { Text = vm.Kind switch { VendKind.Getraenke => "GETRÄNKE", VendKind.Vorrat => "VORRAT", _ => "ERSTE HILFE" }, FontSize = 48, PixelSize = 0.0034f, Position = new Vector3(0, 1.62f, 0.418f), Modulate = new Color(0.95f, 0.93f, 0.86f), OutlineSize = 0, Shaded = true, DoubleSided = false, VisibilityRangeEnd = 60f });
    }

    private static ArrayMesh _traderMesh;
    private static ArrayMesh TraderFigure()
    {
        if (_traderMesh != null) return _traderMesh;
        _traderMesh = ZombieModel.Build();
        var m = (ShaderMaterial)_traderMesh.SurfaceGetMaterial(0).Duplicate();
        m.SetShaderParameter("alive", true);
        _traderMesh.SurfaceSetMaterial(0, m);
        return _traderMesh;
    }

    /// <summary>Aushang: Holztafel auf zwei Pfosten mit kleinem Dach, Zettel vorn (Kapitel 09).</summary>
    private static void Board(Structure st, QuestBoard bd, InteractWorld iw, Settlement s)
    {
        var it = iw.Create(st.Root, IKind.Board, bd.Pos, bd.Yaw, new Vector3(0, 1.45f, 0), new Vector3(1.5f, 1.0f, 0.08f), Art.Wood, "Aushang " + s.Name);
        it.Tag = bd.Settlement;
        foreach (float x in new[] { -0.72f, 0.72f })
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.1f, 2.1f, 0.1f), Material = Art.Wood }, Position = new Vector3(x, 0.95f, 0), VisibilityRangeEnd = 140f });
        it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.8f, 0.06f, 0.4f), Material = Art.Roof }, Position = new Vector3(0, 2.02f, 0), VisibilityRangeEnd = 140f });
        var r = new Rng((ulong)(bd.Settlement * 7919 + 17));
        for (int k = 0; k < 5; k++)
            it.Pivot.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.21f, 0.28f, 0.01f), Material = Art.Plaster },
                Position = new Vector3(-0.55f + k * 0.27f + r.Range(-0.03f, 0.03f), 1.45f + r.Range(-0.25f, 0.25f), 0.05f),
                Rotation = new Vector3(0, 0, r.Range(-0.12f, 0.12f)), VisibilityRangeEnd = 60f,
            });
    }

    private static string NoteText(WorldGen w, Settlement s, Bunker bk)
    {
        var d = bk.Shaft - s.Pos;
        float dist = MathF.Round(d.Length() / 50f) * 50f;
        float yaw = MathF.Atan2(d.X, -d.Y);
        string dir = Actors.Compass.Name(yaw);
        string where = bk.Entrance switch
        {
            BunkerEntrance.Well => "beim alten Brunnen",
            BunkerEntrance.Boards => "unter den Brettern im Schuppen",
            BunkerEntrance.Shelf => "hinter dem schweren Kellerregal",
            _ => "unter dem Teppich",
        };
        string place = bk.Settlement >= 0 ? w.Settlements[bk.Settlement].Name : "draußen im Gelände";
        return dist < 60
            ? $"Notiz: „Der Schutzraum ist {where}. Nur im Notfall öffnen!“"
            : $"Notiz: „Sie haben {where} gebaut, {place}, etwa {dist:0} m Richtung {dir}. Vorräte für Monate.“";
    }

    /// <summary>
    /// Beutekiste auf den Stellplatz (pos = Mitte des alten 0,8-m-Kastens, also Boden + 0,4 m). Zustand nach POI (CrateModels.LookFor);
    /// room/blocked: Raumfläche und Möbel, damit Deckel und lose Bretter im Raum bleiben (ohne room: geschlossene Kiste, z. B. Bunker).
    /// </summary>
    public static void AddCrate(Node parent, List<ContainerInfo> containers, WorldGen w, Vector3 pos, string table, bool ruined = false, bool heavy = false, Rect2 room = default, IEnumerable<Rect2> blocked = null, int placeTier = 0, List<(CrateLook look, Transform3D t)> batch = null)
    {
        var info = new ContainerInfo { Id = containers.Count, PlaceTier = placeTier, Table = table, Pos = pos, Seed = Rng.Mix(w.SeedHash, (ulong)containers.Count + 5000), State = ruined ? Actors.LootState.Zerstoert : room.Size.X > 0 ? Actors.LootState.GutErhalten : Actors.LootState.Normal };   // R-L3: Bunker (ohne Raum) bleiben Normal
        containers.Add(info);
        var (look, yaw) = CrateModels.Place(CrateModels.LookFor(ruined, heavy, info.Seed), new Vector2(pos.X, pos.Z), room, blocked, info.Seed);
        info.Look = look; info.Yaw = yaw; info.Room = room;
        var crate = CrateModels.Build(pos - new Vector3(0, 0.4f, 0), look, yaw, batch);
        crate.SetMeta("container", info.Id);
        parent.AddChild(crate);
    }

    /// <summary>Raum eines Stellplatzes (Erdgeschoss und Obergeschoss haben dieselben Räume).</summary>
    private static Rect2 RoomAt(Building b, Vector2 p)
    {
        int n = b.Cuts.Length + 1;
        for (int k = 0; k < n; k++) { var r = b.RoomRect(k); if (r.HasPoint(p)) return r; }
        return b.Interior;
    }

    /// <summary>Andere Behälter, Möbel und Treppe desselben Geschosses, ohne den Stellplatz selbst (der alte Kasten 1,1 × 0,8 m).</summary>
    private static IEnumerable<Rect2> Blocked(Building b, Vector2 p, bool upper)
    {
        foreach (var (q, _) in upper ? b.UpperCrates : b.Crates) if (q != p) yield return new Rect2(q - new Vector2(0.55f, 0.4f), new Vector2(1.1f, 0.8f));
        if (!upper) foreach (var f in b.Furniture) yield return f.Rect;
        if (b.Stair != null) yield return b.Stair.Rect.Grow(0.3f);   // Treppe unten, Treppenloch oben
    }

    /// <summary>Völlig zerstört (Master 01d): zerstörte Häuser im Stadtkern der Ruinenstadt.</summary>
    private static bool Heavy(Building b, Settlement s) => s != null && s.Type == SettlementType.City && b.Center.DistanceTo(s.Pos) < MathF.Max(s.CoreRadius, 1f);

    private static Mat WallMat(BuildingKind k, Rng r) => k switch
    {
        BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut => Mat.Wood,
        BuildingKind.Church => Mat.Plaster,
        BuildingKind.FireStation => Mat.Brick,
        BuildingKind.Workshop or BuildingKind.Warehouse => Mat.Concrete,
        _ => r.Chance(0.25) ? Mat.Brick : Mat.Plaster,
    };

    /// <summary>Obergeschoss (M2-20b): Geschossdecke mit Treppenloch, Treppe (begehbare Schräge mit Stufen), Geländer, Behälter oben.</summary>
    private static void Upstairs(Structure st, Building b, float floor, List<int> fullWalls, List<ContainerInfo> containers, WorldGen w, Settlement s)
    {
        var sr = b.Stair;
        float up = floor + Building.StoreyH;
        var walls = fullWalls.ToArray();
        var slab = st.SlabWithHole(Mat.Concrete, b.Interior, up - 0.2f, up, sr.Rect.Grow(0.03f), floor, walls, Math.Max(2, walls.Length / 4));
        var S = slab.ToArray();
        // Treppe: Schräge als Lauffläche (Kollision), darauf Stufen nur zur Ansicht
        float run = sr.Run, rise = Building.StoreyH, len = MathF.Sqrt(run * run + rise * rise);
        float yaw = MathF.Atan2(-sr.Dir.Y, sr.Dir.X), pitch = MathF.Atan2(rise, run);
        var mid = (sr.Low + sr.High) / 2;
        const float th = 0.16f;
        var n3 = new Vector3(-MathF.Sin(pitch) * sr.Dir.X, MathF.Cos(pitch), -MathF.Sin(pitch) * sr.Dir.Y);   // Flächennormale der Schräge
        float width = sr.Dir.X != 0 ? sr.Rect.Size.Y : sr.Rect.Size.X;
        st.BoxYaw(Mat.Wood, new Vector3(mid.X, floor + rise / 2, mid.Y) - n3 * (th / 2), new Vector3(len, th, width), yaw, floor, true, pitch);
        int steps = (int)MathF.Round(rise / 0.2f);
        float tread = run / steps, sh = rise / steps;
        for (int k = 0; k < steps; k++)
        {
            var p = sr.Low + sr.Dir * (tread * (k + 0.5f));
            float top = floor + sh * (k + 1);
            st.BoxYaw(Mat.Wood, new Vector3(p.X, top - sh / 2, p.Y), new Vector3(tread, sh, width), yaw, floor, false);
        }
        // Geländer oben an der offenen Längsseite und am unteren Ende des Lochs
        var side = new Vector2(-sr.Dir.Y, sr.Dir.X);
        var ic = b.Interior.GetCenter();
        if (side.Dot(ic - mid) < 0) side = -side;   // zur Raummitte
        var railC = mid + side * (width / 2 + 0.05f);
        st.BoxYaw(Mat.Wood, new Vector3(railC.X, up + 0.5f, railC.Y), new Vector3(run, 1.0f, 0.08f), yaw, up, true);
        var endC = sr.Low - sr.Dir * 0.05f;
        st.BoxYaw(Mat.Wood, new Vector3(endC.X, up + 0.5f, endC.Y), new Vector3(0.08f, 1.0f, width), yaw, up, true);
        foreach (var (p, table) in b.UpperCrates) AddCrate(st.Root, containers, w, new Vector3(p.X, up + 0.4f, p.Y), table, b.Ruined, Heavy(b, s), RoomAt(b, p), Blocked(b, p, true));
    }

    private static void House(Structure st, Building b, Rng r, Settlement s, List<ContainerInfo> containers, WorldGen w, InteractWorld iw, Bunker bunker)
    {
        const float t = 0.3f;              // Wandstärke
        const float doorW = 1.3f, doorH = 2.25f;
        float y0 = b.BaseY;
        float h = b.Height;
        var mat = WallMat(b.Kind, r);
        float sx = b.Size.X, sz = b.Size.Y;
        var c = new Vector3(b.Center.X, 0, b.Center.Y);
        float floor = y0 + 0.1f;

        // Fundament und Boden (mit Schachtöffnung, falls ein Bunker darunter liegt)
        var fRect = new Rect2(b.Center.X - sx / 2 - 0.2f, b.Center.Y - sz / 2 - 0.2f, sx + 0.4f, sz + 0.4f);
        List<int> fIds;
        if (bunker is { Entrance: BunkerEntrance.Cellar })
        {
            // Keller direkt unter dem Haus: Fundament als Ring, darüber dünne Bodenplatte mit Lukenöffnung
            var cr = bunker.WorldRect(bunker.Rooms[0]).Grow(0.15f);
            fIds = st.SlabWithHole(Mat.Concrete, fRect, y0 - 2.5f, floor, cr, floor, null, 1, true);
            st.SlabWithHole(Mat.Concrete, cr, y0 - 0.3f, floor, bunker.ShaftRect, floor, null, 1, true);
        }
        else fIds = st.SlabWithHole(Mat.Concrete, fRect, y0 - 2.5f, floor, bunker?.ShaftRect, floor, null, 1, true);
        var F = new[] { fIds[0] };

        var fullWalls = new List<int>();
        // Wände: 0=N(-Z) 1=O(+X) 2=S(+Z) 3=W(-X)
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side == 0 || side == 2;
            float len = alongX ? sx : sz;
            Vector3 wallCenter = side switch
            {
                0 => c + new Vector3(0, 0, -sz / 2 + t / 2),
                2 => c + new Vector3(0, 0, sz / 2 - t / 2),
                1 => c + new Vector3(sx / 2 - t / 2, 0, 0),
                _ => c + new Vector3(-sx / 2 + t / 2, 0, 0),
            };
            Vector3 axis = alongX ? Vector3.Right : Vector3.Back;
            Vector3 Size(float l, float hh) => alongX ? new Vector3(l, hh, t) : new Vector3(t, hh, l);
            float wallBase = floor;
            int Wall(Vector3 cc, Vector3 ss, int[] sup, int need = 1) => st.Box(mat, cc, ss, floor, true, sup, need);
            if (side == b.DoorSide)
            {
                float off = b.DoorOffset;
                float leftLen = len / 2 + off - doorW / 2, rightLen = len / 2 - off - doorW / 2;
                int a = Wall(wallCenter + axis * (-len / 2 + leftLen / 2) + Vector3.Up * (wallBase + h / 2), Size(leftLen, h), F);
                int bb = Wall(wallCenter + axis * (len / 2 - rightLen / 2) + Vector3.Up * (wallBase + h / 2), Size(rightLen, h), F);
                fullWalls.Add(a); fullWalls.Add(bb);
                Wall(wallCenter + axis * off + Vector3.Up * (wallBase + doorH + (h - doorH) / 2), Size(doorW, h - doorH), new[] { a, bb });
                if (b.Enterable)
                {
                    // Türblatt mit Angel an der linken Laibung
                    var hinge = wallCenter + axis * (off - doorW / 2 + 0.03f) + Vector3.Up * (wallBase + (doorH - 0.05f) / 2);
                    float yaw = alongX ? 0 : -MathF.PI / 2;
                    var door = iw.Create(st.Root, IKind.Door, hinge, yaw, new Vector3((doorW - 0.06f) / 2, 0, 0), new Vector3(doorW - 0.08f, doorH - 0.08f, 0.06f), Art.Wood);
                    door.Tag = b.HouseId;
                    door.OpenYaw = side is 0 or 3 ? MathF.PI / 2 * 0.95f : -MathF.PI / 2 * 0.95f;
                }
            }
            else
            {
                // Fensteröffnungen (begehbar für Parkour): Brüstung 1,0 m, Öffnung 1,1 m
                int windows = b.Windows[side];
                float winW = 1.1f, sill = 1.0f, winH = 1.1f;
                if (windows == 0) { fullWalls.Add(Wall(wallCenter + Vector3.Up * (wallBase + h / 2), Size(len, h), F)); continue; }
                float pitch = len / windows;
                for (int k = 0; k < windows; k++)
                {
                    float segStart = -len / 2 + k * pitch;
                    float wc = segStart + pitch / 2;
                    float l1 = pitch / 2 - winW / 2;
                    int a = Wall(wallCenter + axis * (segStart + l1 / 2) + Vector3.Up * (wallBase + h / 2), Size(l1, h), F);
                    int bb = Wall(wallCenter + axis * (segStart + pitch - l1 / 2) + Vector3.Up * (wallBase + h / 2), Size(l1, h), F);
                    fullWalls.Add(a); fullWalls.Add(bb);
                    int sl = Wall(wallCenter + axis * wc + Vector3.Up * (wallBase + sill / 2), Size(winW, sill), F);
                    float top = sill + winH;
                    if (b.Storeys == 2)
                    {
                        // Obergeschoss: zweite Fensterreihe
                        float uSill = Building.StoreyH + sill, uTop = uSill + winH;
                        Wall(wallCenter + axis * wc + Vector3.Up * (wallBase + top + (uSill - top) / 2), Size(winW, uSill - top), new[] { a, bb });
                        Wall(wallCenter + axis * wc + Vector3.Up * (wallBase + uTop + (h - uTop) / 2), Size(winW, h - uTop), new[] { a, bb });
                        st.Box(Mat.Wood, wallCenter + axis * wc + Vector3.Up * (wallBase + uSill + 0.03f), Size(winW, 0.06f), floor, false, new[] { a, bb });
                    }
                    else Wall(wallCenter + axis * wc + Vector3.Up * (wallBase + top + (h - top) / 2), Size(winW, h - top), new[] { a, bb });
                    // zerbrochene Scheiben nur als Rahmenleiste
                    st.Box(Mat.Wood, wallCenter + axis * wc + Vector3.Up * (wallBase + sill + 0.03f), Size(winW, 0.06f), floor, false, new[] { sl });
                }
            }
        }

        // Innenwände mit Durchgang (Kapitel 09: Innenräume)
        if (b.Enterable)
        {
            var ir = b.Interior;
            for (int k = 0; k < b.Cuts.Length; k++)
            {
                float cut = b.Cuts[k], dm = b.InnerDoor[k], dw = Building.InnerDoorW, dh = 2.1f, it = Building.InnerWall;
                float lo = b.CutX ? ir.Position.Y : ir.Position.X, hi = b.CutX ? ir.End.Y : ir.End.X;
                Vector3 P(float along, float y) => b.CutX ? new Vector3(cut, y, along) : new Vector3(along, y, cut);
                Vector3 S(float l, float hh) => b.CutX ? new Vector3(it, hh, l) : new Vector3(l, hh, it);
                float l1 = dm - dw / 2 - lo, l2 = hi - (dm + dw / 2);
                int pa = st.Box(Mat.Plaster, P(lo + l1 / 2, floor + h / 2), S(l1, h), floor, true, F);
                int pb = st.Box(Mat.Plaster, P(hi - l2 / 2, floor + h / 2), S(l2, h), floor, true, F);
                if (b.Storeys == 2)
                {
                    // Durchgang auch im Obergeschoss
                    float u0 = Building.StoreyH, u1 = Building.StoreyH + dh;
                    st.Box(Mat.Plaster, P(dm, floor + dh + (u0 - dh) / 2), S(dw, u0 - dh), floor, true, new[] { pa, pb });
                    st.Box(Mat.Plaster, P(dm, floor + u1 + (h - u1) / 2), S(dw, h - u1), floor, true, new[] { pa, pb });
                }
                else st.Box(Mat.Plaster, P(dm, floor + dh + (h - dh) / 2), S(dw, h - dh), floor, true, new[] { pa, pb });
            }
        }

        if (b.Storeys == 2 && b.Stair != null) Upstairs(st, b, floor, fullWalls, containers, w, s);

        // Decke (begehbare Kante) und Dach; Decke braucht mindestens 35 % der Wandabschnitte
        float roofY = floor + h;
        var wallArr = fullWalls.ToArray();
        int ceiling = st.Box(Mat.Concrete, c + Vector3.Up * (roofY + 0.1f), new Vector3(sx + 0.2f, 0.2f, sz + 0.2f), floor, true, wallArr, Math.Max(2, (int)MathF.Ceiling(wallArr.Length * 0.35f)));
        var C = new[] { ceiling };
        bool flat = b.Kind is BuildingKind.Warehouse or BuildingKind.Workshop or BuildingKind.FireStation or BuildingKind.Shop or BuildingKind.RestStop or BuildingKind.Supermarket or BuildingKind.Police or BuildingKind.School or BuildingKind.Hospital || (s.Type == SettlementType.Town && r.Chance(0.5));
        if (!flat) st.Gable(c + Vector3.Up * (roofY + 0.2f), sx + 0.6f, sz + 0.6f, sx >= sz, b.Kind == BuildingKind.Church ? 4.5f : MathF.Min(sx, sz) * 0.42f, floor, C);
        else
        {
            // Brüstung auf dem Flachdach
            st.Box(mat, c + new Vector3(0, roofY + 0.45f, -sz / 2 + 0.12f), new Vector3(sx, 0.5f, 0.25f), floor, true, C);
            st.Box(mat, c + new Vector3(0, roofY + 0.45f, sz / 2 - 0.12f), new Vector3(sx, 0.5f, 0.25f), floor, true, C);
            st.Box(mat, c + new Vector3(-sx / 2 + 0.12f, roofY + 0.45f, 0), new Vector3(0.25f, 0.5f, sz), floor, true, C);
            st.Box(mat, c + new Vector3(sx / 2 - 0.12f, roofY + 0.45f, 0), new Vector3(0.25f, 0.5f, sz), floor, true, C);
        }

        if (b.Kind == BuildingKind.Church)
        {
            // Turm auf der Seite gegenüber der Tür
            int ts = (b.DoorSide + 2) % 4;
            var tower = c + ts switch { 0 => new Vector3(0, 0, -sz / 2 - 2.2f), 2 => new Vector3(0, 0, sz / 2 + 2.2f), 1 => new Vector3(sx / 2 + 2.2f, 0, 0), _ => new Vector3(-sx / 2 - 2.2f, 0, 0) };
            int tw = st.Box(Mat.Plaster, tower + Vector3.Up * (y0 + 9f), new Vector3(4.2f, 18f, 4.2f), y0, true, F);
            st.Gable(tower + Vector3.Up * (y0 + 18f), 4.6f, 4.6f, true, 4f, y0, new[] { tw });
        }

        // Kletterhilfen für Parkour (Kapitel 02a): Holzstapel 1,2 m -> Anbau 2,5 m -> Dachkante
        if (b.Enterable && b.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.Shop or BuildingKind.Workshop && r.Chance(0.75))
        {
            int side = (b.DoorSide + 1 + r.Int(0, 3)) % 4;
            if (side == b.DoorSide) side = (side + 1) % 4;
            bool alongX = side == 0 || side == 2;
            float sgn = side == 0 || side == 3 ? -1 : 1;
            float annexLen = 3.4f, annexDepth = 2.2f, annexH = MathF.Min(2.5f, h - 0.9f);
            float wallOff = (alongX ? sz : sx) / 2 + annexDepth / 2;
            float along = r.Range(-1f, 1f) * ((alongX ? sx : sz) / 2 - annexLen / 2 - 0.3f);
            Vector3 Pos(float a, float o) => alongX ? c + new Vector3(a, 0, sgn * o) : c + new Vector3(sgn * o, 0, a);
            Vector3 Sz(float l, float hh, float d) => alongX ? new Vector3(l, hh, d) : new Vector3(d, hh, l);
            var annexC = Pos(along, wallOff);
            st.Box(Mat.Wood, annexC + Vector3.Up * (y0 + annexH / 2), Sz(annexLen, annexH, annexDepth), y0, true, F);
            var pileC = Pos(along + annexLen / 2 + 1.1f, (alongX ? sz : sx) / 2 + 0.55f);
            st.Box(Mat.Wood, pileC + Vector3.Up * (y0 + 0.6f - 0.05f), Sz(1.8f, 1.2f, 1.0f), y0, true, F);
            var fp = alongX ? new Vector2(annexLen + 2.4f, annexDepth) : new Vector2(annexDepth, annexLen + 2.4f);
            w.Obstacles.Add(new Rect2(new Vector2(annexC.X, annexC.Z) - fp * 0.5f, fp), y0, y0 + annexH);
        }

        // Behälter je Raum und Möbel an den Wänden (Kapitel 06 Beute, Kapitel 09 Innenräume; vom Generator geplant)
        foreach (var (p, table) in b.Crates) AddCrate(st.Root, containers, w, new Vector3(p.X, floor + 0.4f, p.Y), table, b.Ruined, Heavy(b, s), RoomAt(b, p), Blocked(b, p, false));
        foreach (var fu in b.Furniture)
        {
            var fc = fu.Rect.GetCenter();
            var fm = fu.Name is "Sofa" or "Bett" ? Mat.Carpet : Mat.Wood;
            int fid = st.Box(fm, new Vector3(fc.X, floor + fu.H / 2, fc.Y), new Vector3(fu.Rect.Size.X, fu.H, fu.Rect.Size.Y), floor, true, F);
            st.Pieces[fid].Detail = true;   // eigenes Netz mit kurzer Sichtweite (Optik T9)
        }

        if (bunker != null) Entrance(st, b, bunker, iw, r, floor);
    }

    /// <summary>Verborgener Zugang im Haus: Teppich über Luke, Kellerregal oder lose Bretter (Kapitel 01b).</summary>
    internal static void Entrance(Structure st, Building b, Bunker bk, InteractWorld iw, Rng r, float floor)
    {
        var sr = bk.ShaftRect;
        var sc = new Vector3(sr.GetCenter().X, floor, sr.GetCenter().Y);
        float hs = Bunker.ShaftSize;
        switch (bk.Entrance)
        {
            case BunkerEntrance.Cellar:
            {
                var hatch = iw.Create(st.Root, IKind.Hatch, sc + new Vector3(0, -0.03f, -hs / 2), 0, new Vector3(0, 0, hs / 2), new Vector3(hs + 0.06f, 0.06f, hs + 0.04f), Art.Wood,
                    "Eine Holzluke im Boden. Darunter liegt der Keller.", bk.Id);
                break;
            }
            case BunkerEntrance.Carpet:
            {
                var hatch = iw.Create(st.Root, IKind.Hatch, sc + new Vector3(0, -0.03f, -hs / 2), 0, new Vector3(0, 0, hs / 2), new Vector3(hs + 0.06f, 0.06f, hs + 0.04f), Structure.Steel,
                    "Eine Stahlluke im Boden.", bk.Id);
                var carpet = iw.Create(st.Root, IKind.Carpet, sc + new Vector3(r.Range(-0.2f, 0.2f), 0.015f, r.Range(-0.2f, 0.2f)), r.Chance(0.5) ? 0 : MathF.PI / 2, Vector3.Zero,
                    new Vector3(2.3f, 0.03f, 1.7f), Structure.Carpet, "Der Teppich liegt uneben. Darunter klingt der Boden hohl.", bk.Id);
                carpet.HideWhenOpen = true;
                break;
            }
            case BunkerEntrance.Shelf:
            {
                bool alongX = bk.ShelfSide is 0 or 2;
                // Regal steht über dem Schacht, Rückseite an der Wand
                float wallSign = bk.ShelfSide is 0 or 3 ? -1 : 1;
                var wallFace = alongX ? b.Center.Y + wallSign * (b.Size.Y / 2 - 0.3f) : b.Center.X + wallSign * (b.Size.X / 2 - 0.3f);
                float fromWall = alongX ? MathF.Abs(sc.Z - (b.Center.Y + wallSign * b.Size.Y / 2)) : MathF.Abs(sc.X - (b.Center.X + wallSign * b.Size.X / 2));
                float depth = Math.Clamp(fromWall + Bunker.ShaftSize / 2 - 0.3f + 0.15f, 1.2f, 2.3f);
                var center = alongX ? new Vector3(sc.X, floor + 1.0f, wallFace - wallSign * depth / 2) : new Vector3(wallFace - wallSign * depth / 2, floor + 1.0f, sc.Z);
                float toCenter = alongX ? MathF.Sign(b.Center.X - sc.X) : MathF.Sign(b.Center.Y - sc.Z);
                if (toCenter == 0) toCenter = 1;
                var shelf = iw.Create(st.Root, IKind.Shelf, center, alongX ? 0 : MathF.PI / 2, Vector3.Zero, new Vector3(1.9f, 2.0f, depth), Art.Wood,
                    "Ein schweres Kellerregal. Davor Schleifspuren im Staub.", bk.Id);
                shelf.OpenOffset = alongX ? new Vector3(toCenter * 1.8f, 0, 0) : new Vector3(0, 0, toCenter * 1.8f);
                // Schleifspuren auf dem Boden
                var scuff = center + shelf.OpenOffset * 0.5f;
                st.Box(Mat.Roof, new Vector3(scuff.X, floor + 0.005f, scuff.Z), alongX ? new Vector3(1.9f, 0.01f, 0.25f) : new Vector3(0.25f, 0.01f, 1.9f), floor, false, null, 1, true);
                var hatch = iw.Create(st.Root, IKind.Hatch, sc + new Vector3(0, -0.03f, -hs / 2), 0, new Vector3(0, 0, hs / 2), new Vector3(hs + 0.06f, 0.06f, hs + 0.04f), Structure.Steel,
                    "Eine Stahlluke im Boden.", bk.Id);
                break;
            }
            default:
            {
                var boards = iw.Create(st.Root, IKind.Boards, sc + new Vector3(0, 0.03f, 0), r.Range(-0.1f, 0.1f), Vector3.Zero, new Vector3(1.7f, 0.06f, 1.7f), Art.Wood,
                    "Lose Bretter im Boden. Darunter zieht kühle Luft herauf.", bk.Id);
                boards.HideWhenOpen = true;
                break;
            }
        }
    }

    private static void CityBlock(Structure st, Building b, Rng r)
    {
        var c = new Vector3(b.Center.X, 0, b.Center.Y);
        float y0 = b.BaseY;
        float h = MathF.Max(6f, b.Height);
        // Stahlbeton: ohne Sprengstoff nicht zu zerstören (M3)
        int main = st.Box(Mat.Facade, c + Vector3.Up * (y0 - 1.5f + (h + 1.5f) / 2), new Vector3(b.Size.X, h + 1.5f, b.Size.Y), y0, true, null, 1, true);
        if (b.Ruined)
        {
            float rx = b.Size.X * r.Range(0.3f, 0.55f), rz = b.Size.Y * r.Range(0.3f, 0.55f);
            var corner = new Vector3((r.Chance(0.5) ? 1 : -1) * (b.Size.X / 2 - rx / 2), 0, (r.Chance(0.5) ? 1 : -1) * (b.Size.Y / 2 - rz / 2));
            float extra = r.Range(3.1f, 9.3f);
            st.Box(Mat.Facade, c + corner + Vector3.Up * (y0 + h + extra / 2), new Vector3(rx, extra, rz), y0, true, null, 1, true);
            for (int k = 0; k < 6; k++)
            {
                var off = new Vector3(r.Range(-b.Size.X / 2 - 4, b.Size.X / 2 + 4), 0, r.Range(-b.Size.Y / 2 - 4, b.Size.Y / 2 + 4));
                if (MathF.Abs(off.X) < b.Size.X / 2 && MathF.Abs(off.Z) < b.Size.Y / 2) continue;
                var sz = new Vector3(r.Range(0.8f, 2.6f), r.Range(0.4f, 1.3f), r.Range(0.8f, 2.6f));
                st.Box(Mat.Concrete, c + off + Vector3.Up * (y0 + sz.Y / 2 - 0.1f), sz, y0, true, null, 1, true);
            }
        }
        else
        {
            // Dachaufbau als Kletterziel
            var sz = new Vector3(r.Range(3, 6), r.Range(2.2f, 3.4f), r.Range(3, 6));
            st.Box(Mat.Concrete, c + Vector3.Up * (y0 + h + sz.Y / 2), sz, y0 + h, true, new[] { main });
        }
    }
}
