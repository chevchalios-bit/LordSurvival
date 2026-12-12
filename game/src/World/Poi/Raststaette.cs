using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Raststätte aus Blöcken (POI-Plan P3, BuildingKind.RestStop): Gaststätte mit Gastraum (Tische, Theke mit Kasse, kleines Ladenregal),
/// Küche (Arbeitsflächen, Herde, Kühlschränke, Hintertür zur Anlieferung) und WC; davor eigener Parkplatz aus Beton mit Markierungen,
/// Pollern und Schildmast. Steht nach Welt-Designer neben der Tankstelle an derselben Zufahrt (Lage entscheidet der Welt-Designer), eigene Zapfsäulen hat sie nicht.
/// Drei Bauformen: Satteldach mit Vordach auf Stützen über dem Eingang, Flachdach mit Vordach über die ganze Front, Flachdach mit Schaufassade und Markise.
/// </summary>
internal static class Raststaette
{
    public const int Storey = 3;
    public static int FormOf(Building b) => Seeded(b, 0x5A57).Int(0, 3);
    public static string FormName(int f) => f switch { 0 => "Satteldach", 1 => "Diner", _ => "Schaufassade" };

    /// <summary>Generator (PlanKinds): Gebäude 14–18 × 9–11 m mit der Front zur nächsten Straße, Grundstück (Lot) mit Parkplatz davor;
    /// der Parkplatz wird kürzer, wo er Nachbarn oder Straße berühren würde. Boden über dem höchsten Punkt von Gebäude und Parkplatz.</summary>
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        var lr = Seeded(b, 0x5A58);
        // Front zur nächsten Straße
        int best = b.DoorSide; float bd = float.MaxValue;
        for (int sd = 0; sd < 4; sd++)
        {
            var o = OutV(sd);
            float d = w.DistanceToRoad(b.Center + o * 14f, out var road);
            if (road != null && d < bd) { bd = d; best = sd; }
        }
        b.DoorSide = best;
        int W = lr.Int(14, 19), D = lr.Int(9, 12);
        bool ax = AlongX(best);
        var size = ax ? new Vector2(W, D) : new Vector2(D, W);
        var oF = OutV(best);
        Rect2 Grid(Vector2 c, Vector2 sz) { float x0 = MathF.Round(c.X - sz.X / 2 - 0.5f) + 0.5f, z0 = MathF.Round(c.Y - sz.Y / 2 - 0.5f) + 0.5f; return new Rect2(x0, z0, sz.X, sz.Y); }
        var fp = Grid(b.Center, size);
        Rect2 lot = fp;
        foreach (int park in new[] { 13, 8, 5, 0 })
        {
            // Parkplatz vor der Front, 2 m breiter als das Gebäude je Seite
            var ext = ax ? new Vector2(W + 4, park) : new Vector2(park, W + 4);
            var pc = fp.GetCenter() + oF * ((ax ? D : D) / 2f + park / 2f + 0.5f);
            var pr = park > 0 ? new Rect2(pc - ext / 2, ext) : new Rect2();
            bool clash = park > 0 && (s.Buildings.Any(o => o != b && (o.Footprint.Intersects(pr.Grow(1f)) || o.Lot.Size != Vector2.Zero && o.Lot.Intersects(pr.Grow(1f))))
                || w.DistanceToRoad(pr.GetCenter(), out var rd) < pr.Size.Length() * 0.5f && rd != null && !rd.Overgrown);
            if (clash) continue;
            lot = park > 0 ? fp.Merge(pr) : fp;
            break;
        }
        b.Size = size; b.Center = fp.GetCenter();
        b.Lot = lot;
        b.Height = Storey;
        // Boden über dem höchsten Geländepunkt von Gebäude und Parkplatz (kein Gras im Parkplatz)
        float hmax = float.MinValue;
        for (float fx = 0; fx <= 1.001f; fx += 0.125f)
            for (float fz = 0; fz <= 1.001f; fz += 0.125f) hmax = MathF.Max(hmax, w.Height(lot.Position.X + lot.Size.X * fx, lot.Position.Y + lot.Size.Y * fz));
        b.BaseY = (int)MathF.Ceiling(hmax + 0.05f) - 0.1f;
    }

    internal static void Openings(Building b, Rng r) { var g = FromBuilding(b); Layout(g); PublishOpenings(g); }

    private sealed record Info(int Form, int Door, int CutK, int CutWc, int Gu0, int Gu1);

    /// <summary>Grundriss entlang der Front: [Gastraum mit Theke und Ladenecke] | Küche | WC (Trennwände quer zur Front).</summary>
    private static Info Layout(Bau g)
    {
        var b = g.B; var lr = Seeded(b, 0x5A59);
        int form = FormOf(b);
        g.H = Storey; g.ShopRows = 1;
        int F = b.DoorSide, B = (F + 2) % 4, L = (F + 3) % 4, R = (F + 1) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F);
        bool flip = lr.Chance(0.5);      // WC an einem Ende, Küche am anderen, Gastraum dazwischen (beide vom Gastraum aus erreichbar)
        int wcW = 3, kW = 4;
        int cutWc = flip ? lo + wcW : hi - wcW, cutK = flip ? hi - kW : lo + kW;
        int gu0 = Math.Min(cutWc, cutK) + 1, gu1 = Math.Max(cutWc, cutK) - 1;   // Gastraum entlang der Front
        int door = Math.Clamp((gu0 + gu1) / 2 + lr.Int(-1, 2), gu0 + 1, gu1 - 1);
        Set(g, F, door, Op.Tuer);
        // Gastraum: Fensterbänder (Gäste sehen auf den Parkplatz), Pfeiler alle 3 Felder
        foreach (int dir in new[] { -1, 1 })
        {
            int run = 0;
            for (int u = door + 2 * dir; u >= gu0 && u <= gu1; u += dir)
            {
                if (u == gu0 && u == lo + 1 || u == gu1 && u == hi - 1) continue;
                if (run == 3) { run = 0; continue; }
                Set(g, F, u, Op.Schau); run++;
            }
        }
        // Küche: Fenster zur Front, WC: kleines Fenster; Seiten: Gastraumseite Fenster, Rückseite Hintertür in die Küche
        int kmid = flip ? hi - kW / 2 : lo + kW / 2;
        Set(g, F, kmid, Op.Fenster);
        int wmid = flip ? lo + 1 + wcW / 2 : hi - 1 - wcW / 2;
        if (Get(g, F, wmid) == Op.Wand && !NearOpening(g, F, wmid)) Set(g, F, wmid, Op.Fenster);
        Set(g, B, kmid, Op.Tuer);
        int gb = (gu0 + gu1) / 2;
        Windows(g, B, 3, Math.Min(gu0, gu1) + 1, Math.Max(gu0, gu1) - 1);
        if (Get(g, B, gb) == Op.Wand && !NearOpening(g, B, gb)) Set(g, B, gb, Op.Fenster);
        // Räume (Trennwände quer zur Front): Durchgänge nahe der Rückwand (Küche) und vorne (WC vom Gastraum über die Küche? nein: WC über Flur)
        var cuts = new List<int> { cutK, cutWc }.OrderBy(x => x).ToList();
        int dK = DepthAt(g, F, D - 2), dW = DepthAt(g, F, 2);
        var doors = cuts.Select(c => c == cutK ? dK : dW).ToList();
        var order = flip ? new[] { RoomKind.Lager, RoomKind.Gastraum, RoomKind.Kueche } : new[] { RoomKind.Kueche, RoomKind.Gastraum, RoomKind.Lager };
        // Seiten: Küchenseite ein Fenster
        int kSide = flip ? R : L;
        int kf = DepthAt(g, F, D / 2);
        if (kf > Lo(g, kSide) && kf < Hi(g, kSide)) Set(g, kSide, kf, Op.Fenster);
        SetRooms(g, AlongX(F), cuts, doors, order);
        return new Info(form, door, cutK, cutWc, gu0, gu1);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        var g = Start(w, b, p, r);
        var info = Layout(g);
        var lr = Seeded(b, 0x5A5A);
        int F = b.DoorSide, B = (F + 2) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F);
        g.Wall = info.Form switch { 0 => lr.Chance(0.5) ? BMat.Holz : BMat.Putz, 1 => BMat.Blech, _ => lr.Chance(0.5) ? BMat.Putz : BMat.Ziegel };   // 1 = Diner in Blechbau (Zielbild Z52)
        g.Corner = g.Wall; g.Inner = BMat.Putz; g.Found = BMat.Beton; g.Floor = BMat.Beton;
        g.Roof = info.Form == 0 ? BMat.Holz : BMat.Beton;
        g.Ceil = BMat.Stahlbeton;
        PublishOpenings(g);
        b.Furniture.Clear(); b.Crates.Clear();
        Shell(g);
        Parking(g, F);
        switch (info.Form)
        {
            case 0:
                PoiBlocks.GableRoof(p, g.Top, g.Mats, true);
                Columns(g, g.Ceil);
                Canopy(g, F, info.Door - 2, info.Door + 2, 2);
                Sign(g, F, info.Gu0 + 1, info.Gu1 - 1, Mat.Facade, Mat.Plaster, g.Yg + 2.55f);   // unter dem Dachüberstand sichtbar
                break;
            case 1:
                FlatRoof(g, F, 0);
                Columns(g, g.Ceil);
                Canopy(g, F, lo, hi, 2);
                // Diner: Dachschild auf Stahlgerüst über dem Gastraum (zwei Stützen auf der Attika, Querstreben)
                {
                    var c0 = WallCell(g, F, info.Gu0 + 1); var c1 = WallCell(g, F, info.Gu1 - 1);
                    foreach (var c in new[] { c0, c1 })
                        for (int y = g.Top + 1; y <= g.Top + 2; y++) PoiBlocks.Put(p, c.x, y, c.z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
                    Sign(g, F, info.Gu0 + 1, info.Gu1 - 1, Mat.Facade, Mat.Plaster, g.Top + 2.3f);
                }
                break;
            default:
                FlatRoof(g, F, 1);
                Columns(g, g.Ceil);
                Awning(g, F, info.Gu0, info.Gu1);
                Sign(g, F, info.Gu0 + 1, info.Gu1 - 1, Mat.Facade, Mat.Plaster, g.Top + 1.0f);
                break;
        }
        // Lüftung der Küche auf dem Dach
        if (info.Form != 0 && Blocks.Find("klima") >= 0)
        {
            var kc = Inward(g, F, info.CutK + (info.CutK > info.CutWc ? 2 : -2), D / 2);
            if (kc.x > g.X0 && kc.x < g.X1) PoiBlocks.Put(p, kc.x, g.Top + 1, kc.z, (BShape)Blocks.Find("klima"), BMat.Stahl, 0, PoiBlocks.Part.Dach);
        }
        Steps(g);
        Leaves(g);
        Wreck(g);
        // Müll und Streugut (Zielbilder Z36/Z37): vor der Front dichter, hinten weniger
        Litter(g, Strip(b, b.DoorSide, 10f), 0.25f);
        Litter(g, Strip(b, (b.DoorSide + 2) % 4, 2f), 0.15f);
        var R2 = g.R; g.R = lr;
        Interior(g, F, info);
        g.R = R2;
        Unsterile(g, false);   // GEGEN_STERIL S1–S12
    }

    /// <summary>Parkplatz im Grundstück vor der Front: Betonfläche auf Bodenhöhe (bis ins Gelände), Stellplatzlinien 2,5 m, Poller am Rand,
    /// Schildmast an der Zufahrtsecke.</summary>
    private static void Parking(Bau g, int F)
    {
        var lot = g.B.Lot; var p = g.P;
        if (lot.Size == Vector2.Zero) return;
        int lx0 = (int)MathF.Round(lot.Position.X - 0.5f), lz0 = (int)MathF.Round(lot.Position.Y - 0.5f);
        int lx1 = lx0 + (int)lot.Size.X, lz1 = lz0 + (int)lot.Size.Y;
        var cells = new List<(int x, int z)>();
        for (int x = lx0; x <= lx1; x++)
            for (int z = lz0; z <= lz1; z++)
            {
                if (x >= g.X0 && x <= g.X1 && z >= g.Z0 && z <= g.Z1) continue;
                if (p.Cells.ContainsKey((x, g.Yg - 1, z))) continue;
                PoiBlocks.Put(p, x, g.Yg - 1, z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament);
                PoiBlocks.Column(g.W, p, x, g.Yg - 1, z, BMat.Beton);
                cells.Add((x, z));
            }
        if (cells.Count == 0) return;
        // Asphalt dunkelgrau (vorerst dunkelster vorhandener Baustoff Stahl als Belag, P2: Asphalt-Baustoff beim TA), Flicken und Risse; Gras in Rissen über Deko-Anker (S8/Z34)
        {
            var lr = Seeded(g.B, 0xA5F7);
            foreach (var (x, z) in cells)
            {
                g.P.Litter.Add((new Vector3(x + 0.5f, g.Yg + 0.002f, z + 0.5f), new Vector3(1.0f, 0.004f, 1.0f), "Asphalt", Mat.Steel));
                if (lr.Chance(0.06)) g.P.Litter.Add((new Vector3(x + 0.5f + lr.Range(-0.3f, 0.3f), g.Yg + 0.005f, z + 0.5f + lr.Range(-0.3f, 0.3f)), new Vector3(lr.Range(0.4f, 1.2f), 0.004f, lr.Range(0.3f, 0.9f)), "Flicken", Mat.Concrete));
                if (lr.Chance(0.12)) g.P.Litter.Add((new Vector3(x + 0.5f, g.Yg + 0.005f, z + 0.5f), lr.Chance(0.5) ? new Vector3(lr.Range(0.6f, 1.0f), 0.004f, 0.03f) : new Vector3(0.03f, 0.004f, lr.Range(0.6f, 1.0f)), "Riss", Mat.Carpet));
                if (lr.Chance(g.Intakt ? 0.06 : 0.14)) g.P.Deko.Add((new Vector3(x + 0.5f, g.Yg, z + 0.5f), Vector2.Up, "gras_riss"));
            }
        }
        // Stellplätze: Linien quer zur Front alle 2,5 m in der äußeren Reihe (Fahrgasse am Gebäude)
        var o = OutV(F); bool ax = AlongX(F);
        int far = cells.Max(c => ax ? c.z * Out(F).z : c.x * Out(F).x);
        int depth = cells.Select(c => ax ? c.z : c.x).Distinct().Count();
        float uLo = (ax ? lx0 : lz0) + 1, uHi = (ax ? lx1 : lz1);
        float rowOut = (ax ? (Out(F).z > 0 ? lz1 + 1 : lz0) : (Out(F).x > 0 ? lx1 + 1 : lx0));   // äußere Kante
        float y = g.Yg + 0.008f;
        if (depth >= 5)
            for (float u = uLo; u <= uHi; u += 2.5f)
            {
                float a = rowOut - (ax ? Out(F).z : Out(F).x) * 2.5f;
                var c = ax ? new Vector3(u, y, a) : new Vector3(a, y, u);
                Prop(g, c, ax ? new Vector3(0.1f, 0.006f, 4.8f) : new Vector3(4.8f, 0.006f, 0.1f), "Markierung", Mat.Plaster);
            }
        if (depth >= 10)
            for (float u = uLo; u <= uHi; u += 2.5f)
            {
                float a = rowOut - (ax ? Out(F).z : Out(F).x) * 8.5f;
                var c = ax ? new Vector3(u, y, a) : new Vector3(a, y, u);
                Prop(g, c, ax ? new Vector3(0.1f, 0.006f, 4.8f) : new Vector3(4.8f, 0.006f, 0.1f), "Markierung", Mat.Plaster);
            }
        // Poller an den Seitenrändern, Schildmast (Stahl 5 m) mit Tafel an einer äußeren Ecke
        int pf = Blocks.Find("pf_r");
        var edge = cells.Where(c => (ax ? c.x == lx0 || c.x == lx1 : c.z == lz0 || c.z == lz1)).ToList();
        if (pf >= 0) foreach (var c in edge.Where((c, i) => i % 3 == 0)) PoiBlocks.Put(p, c.x, g.Yg, c.z, (BShape)pf, BMat.Beton, 0, PoiBlocks.Part.Insel);
        var corner = cells.OrderByDescending(c => (ax ? c.z * Out(F).z : c.x * Out(F).x)).ThenBy(c => ax ? c.x : c.z).First();
        if (!g.Ruine || g.R.Chance(0.3))
        {
            for (int yy = g.Yg; yy < g.Yg + 5; yy++) PoiBlocks.Put(p, corner.x, yy, corner.z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
            var at = new Vector3(corner.x + 0.5f, g.Yg + 5.6f, corner.z + 0.5f);
            Vector3 S(float l, float h, float t) => ax ? new Vector3(t, h, l) : new Vector3(l, h, t);   // Tafel quer zur Straße
            Prop(g, at, S(2.2f, 1.2f, 0.15f), "Schild", Mat.Facade);
            Prop(g, at + new Vector3(0, 0.66f, 0), S(2.3f, 0.08f, 0.2f), "Schild", Mat.Steel);
            Prop(g, at + new Vector3(0, -0.2f, 0) + (ax ? new Vector3(0.09f, 0, 0) : new Vector3(0, 0, 0.09f)), S(1.6f, 0.35f, 0.02f), "Schild", Mat.Plaster);
            Prop(g, at + new Vector3(0, -0.2f, 0) - (ax ? new Vector3(0.09f, 0, 0) : new Vector3(0, 0, 0.09f)), S(1.6f, 0.35f, 0.02f), "Schild", Mat.Plaster);
        }
        _ = far; _ = o;
    }

    /// <summary>Einrichtung: Gastraum (Tische mit Stühlen, Theke mit Kasse, Ladenregal), Küche (Arbeitsflächen, Herde, Kühlschränke, Spüle), WC (Kabinen, Waschbecken).</summary>
    private static void Interior(Bau g, int F, Info info)
    {
        var b = g.B;
        var gastCell = Inward(g, F, info.Door, 2);
        int gast = RoomAt(g, gastCell.x, gastCell.z);
        int kd = info.CutK > info.CutWc ? 1 : -1;   // von der Trennwand in die Küche
        var kcell = Inward(g, F, info.CutK + kd, 2); var wcell = Inward(g, F, info.CutWc - kd, 2);
        int kitchen = RoomAt(g, kcell.x, kcell.z), wc = RoomAt(g, wcell.x, wcell.z);
        int D = Depth(g, F), B = (F + 2) % 4;
        // Theke an der Küchenwand (quer), mit Kasse und Zapfhahn; dahinter Regal mit Flaschen
        int tu = info.CutK + (info.CutK > info.Door ? -2 : 2);
        int placed = 0;
        for (int k = 2; k <= D - 3; k++)
        {
            var c = Inward(g, F, tu, k);
            if (RoomAt(g, c.x, c.z) != gast || !Keeps(g)) continue;
            if (Fixture(g, c.x, c.z, "tresen", BMat.Holz, (Out(F).x == 0 ? (info.CutK > info.Door ? -1 : 1) * (AlongX(F) ? 1 : 0) : 0, AlongX(F) ? 0 : (info.CutK > info.Door ? -1 : 1))) && placed++ == 0)
                Register(g, c.x, c.z, !g.Intakt || g.R.Chance(0.5));
        }
        for (int k = 2; k <= D - 3; k++)
        {
            var c = Inward(g, F, info.CutK + (info.CutK > info.Door ? -1 : 1), k);
            var back = AlongX(F) ? (info.CutK > info.Door ? 1 : -1, 0) : (0, info.CutK > info.Door ? 1 : -1);
            if (RoomAt(g, c.x, c.z) == gast && Free(g, c.x, c.z) && Keeps(g) && Fixture(g, c.x, c.z, "rb_3", BMat.Holz, back, 2)) Goods(g, c.x, c.z, back, 2, new[] { Mat.Glass, Mat.Facade, Mat.Plaster });
        }
        // Ladenregal (Reiseproviant) neben der Tür
        int side = info.Door - info.Gu0 > info.Gu1 - info.Door ? -1 : 1;
        foreach (int du in new[] { 2, 3 })
        {
            var c = Inward(g, F, info.Door - side * du, 2);
            if (RoomAt(g, c.x, c.z) == gast && Free(g, c.x, c.z) && Keeps(g) && Fixture(g, c.x, c.z, "rb_3", BMat.Holz, Out(F), 1, "rb_3")) { Goods(g, c.x, c.z, Out(F), 1, FoodMats); }
        }
        // Esstische 2×1 mit vier Stühlen im Blockraster (MOEBEL_RASTER), Gänge in ganzen Zellen
        bool along = AlongX(F);
        for (int x = g.X0 + 2; x < g.X1 - 2; x += along ? 3 : 4)
            for (int z = g.Z0 + 2; z < g.Z1 - 2; z += along ? 4 : 3)
            {
                int tz = along ? z + 1 : z, tx = along ? x : x + 1;
                if (RoomAt(g, tx, tz) != gast || RoomAt(g, tx + (along ? 1 : 0), tz + (along ? 0 : 1)) != gast) continue;
                if (g.Keep.Contains((tx, tz)) || g.Ruine && g.R.Chance(0.5)) continue;
                TableGroup(g, tx, tz, along);
            }
        // Küche
        bool InK(int x, int z) => RoomAt(g, x, z) == kitchen;
        for (int i = 0; i < 4; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InK(x, z) && AtWall(g, x, z)) is (int, int) c && Keeps(g))
            {
                if (i == 1) Appliance(g, c.Item1, c.Item2, 0.9f, Mat.Steel, Mat.Roof, "Herd");
                else if (i == 3) { if (!ModelAtWall(g, "kuehlschrank_alt", c.Item1, c.Item2, Laden.WallDir(g, c.Item1, c.Item2), 0.74f, true)) Appliance(g, c.Item1, c.Item2, 1.85f, Mat.Plaster, Mat.Plaster, "Kühlschrank"); }
                else Fixture(g, c.Item1, c.Item2, "arbeitsfl", BMat.Holz, Laden.WallDir(g, c.Item1, c.Item2));
            }
        if (!g.Ruine && FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InK(x, z)) is (int, int) pc)
        {
            // Töpfe und Teller am Boden (Flucht)
            Prop(g, new Vector3(pc.Item1 + 0.4f, g.Yg + 0.1f, pc.Item2 + 0.5f), new Vector3(0.26f, 0.2f, 0.26f), "Topf", Mat.Steel);
            Prop(g, new Vector3(pc.Item1 + 0.7f, g.Yg + 0.01f, pc.Item2 + 0.3f), new Vector3(0.22f, 0.02f, 0.22f), "Teller", Mat.Plaster);
        }
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InK(x, z) && AtWall(g, x, z)) is (int, int) kc) Crate(g, kc.Item1, kc.Item2, "kueche");
        // WC: Kabinen aus Teilen an der Rückwand, Waschbecken
        if (!g.Ruine)
        {
            int n = 0;
            for (int k = D - 2; k >= 2 && n < 2; k -= 2)
            {
                var c = Inward(g, F, info.CutWc - kd * 2, k);
                if (RoomAt(g, c.x, c.z) != wc || !Free(g, c.x, c.z)) continue;
                var at = new Vector3(c.x + 0.5f, g.Yg, c.z + 0.5f);
                if (!AtWall(g, c.x, c.z) || !ModelAtWall(g, "wc", c.x, c.z, Laden.WallDir(g, c.x, c.z), 0.71f))
                {
                    Prop(g, at + new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.4f, 0.5f), "WC", Mat.Plaster);
                    Prop(g, at + new Vector3(0, 0.45f, 0), new Vector3(0.4f, 0.06f, 0.45f), "WC", Mat.Plaster);
                }
                g.Used.Add(c); n++;
            }
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => RoomAt(g, x, z) == wc && AtWall(g, x, z)) is (int, int) sc)
            { if (!ModelAtWall(g, "waschtisch", sc.Item1, sc.Item2, Laden.WallDir(g, sc.Item1, sc.Item2), 0.5f)) Prop(g, new Vector3(sc.Item1 + 0.5f, g.Yg + 0.85f, sc.Item2 + 0.5f), new Vector3(0.5f, 0.15f, 0.4f), "Waschbecken", Mat.Plaster); g.Used.Add(sc); }
        }
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => RoomAt(g, x, z) == gast && AtWall(g, x, z)) is (int, int) lc) Crate(g, lc.Item1, lc.Item2, "laden");
        Flight(g, 4, FoodMats, gast);
    }
}
