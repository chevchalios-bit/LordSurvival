using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Autowerkstatt aus Blöcken (POI-Plan P3, BuildingKind.Workshop): Werkhalle (4 m) mit Tor 4 × 3 oder zwei Toren 3 × 3 zur Straße,
/// je Tor eine Zwei-Säulen-Hebebühne, Werkbänke, Schwerlastregale, Reifen, Ölfässer; seitlich Büro mit Kundentheke und eigener Tür.
/// Betonvorplatz vor den Toren (Einfahrt ohne Plattenrand). Drei Bauformen: Flachdach mit Schild über dem Tor, Satteldach (Halle),
/// Flachdach mit offenem Unterstand (Reifenlager) an der Seite. Vorbild: Werkstätten in 7 Days, realistischer, nichts nachgebaut.
/// </summary>
internal static class Werkstatt
{
    public const int Storey = 4;
    public static int FormOf(Building b) => Seeded(b, 0x3E4F).Int(0, 3);
    public static string FormName(int f) => f switch { 0 => "Flachdach", 1 => "Satteldach", _ => "Unterstand" };

    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r) { b.Height = Storey; }
    internal static void Openings(Building b, Rng r) { var g = FromBuilding(b); Layout(g); PublishOpenings(g); }

    /// <summary>Torzellen der Außenwand (für Prüfungen: Tore sind keine Öffnungen mit Türblatt).</summary>
    internal static HashSet<(int x, int z)> GateCells(Building b)
    {
        var g = FromBuilding(b); Layout(g);
        return g.Spec.Where(kv => kv.Value == Op.Tor).Select(kv => WallCell(g, kv.Key.side, kv.Key.u)).ToHashSet();
    }

    private sealed record Info(int Form, int Office, int Cut, List<(int u0, int w)> Gates, int OfficeDoor);

    private static Info Layout(Bau g)
    {
        var b = g.B;
        var lr = Seeded(b, 0x3E50);
        int form = FormOf(b);
        g.H = Storey; g.GateH = 3;
        int F = b.DoorSide, L = (F + 3) % 4, R = (F + 1) % 4, B = (F + 2) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F);
        // Büro an einer Seite: 4 Zellen breit (3 m innen), Trennwand parallel zur Seitenwand
        int S = lr.Chance(0.5) ? L : R;
        int cut = DepthAt(g, S, 4);
        bool officeLow = cut - lo < hi - cut;            // Büro auf der Seite mit kleiner Koordinate
        int hLo = officeLow ? cut + 1 : lo + 1, hHi = officeLow ? hi - 1 : cut - 1;   // Hallenfront ohne Ecken/Trennwand
        int hw = hHi - hLo + 1;
        var gates = new List<(int, int)>();
        if (hw >= 9 && lr.Chance(0.6)) { gates.Add((hLo + 1, 3)); gates.Add((hHi - 3, 3)); }
        else { int gw = hw >= 6 ? 4 : 3; gates.Add((hLo + (hw - gw) / 2, gw)); }
        foreach (var (u0, gw) in gates) for (int u = u0; u < u0 + gw; u++) Set(g, F, u, Op.Tor);
        // Büro: Tür zur Straße und Fenster
        int oLo = officeLow ? lo + 1 : cut + 1, oHi = officeLow ? cut - 1 : hi - 1;
        int officeDoor = officeLow ? oLo + 1 : oHi - 1;
        Set(g, F, officeDoor, Op.Tuer);
        int ow = officeLow ? oHi : oLo;
        if (Math.Abs(ow - officeDoor) > 1) Set(g, F, ow, Op.Fenster);
        // Innentür Büro → Halle nahe der Front
        int innerDoor = DepthAt(g, F, 2);
        var kinds = officeLow ? new[] { RoomKind.Lager, RoomKind.Werkstatt } : new[] { RoomKind.Werkstatt, RoomKind.Lager };
        SetRooms(g, AlongX(F), new[] { cut }, new[] { innerDoor }, kinds);
        // Fenster: Hallenseite (gegenüber dem Büro) alle 3 Zellen, Büroseite eins, Rückwand Hintertür + Fenster
        int hallSide = S == L ? R : L;
        Windows(g, hallSide, 3);
        int ofw = DepthAt(g, F, Math.Min(D - 2, 4));
        if (ofw > Lo(g, S) && ofw < Hi(g, S)) Set(g, S, ofw, Op.Fenster);
        int backDoor = Math.Clamp((hLo + hHi) / 2 + lr.Int(-2, 3), hLo + 1, hHi - 1);
        Set(g, B, backDoor, Op.Tuer);
        Windows(g, B, 4, hLo, hHi);
        return new Info(form, S, cut, gates, officeDoor);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        var g = Start(w, b, p, r);
        var info = Layout(g);
        var lr = Seeded(b, 0x3E51);
        int F = b.DoorSide, S = info.Office, Hs = S == (F + 3) % 4 ? (F + 1) % 4 : (F + 3) % 4, B = (F + 2) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F);
        g.Wall = lr.Int(0, 3) switch { 0 => BMat.Beton, 1 => BMat.Blech, _ => BMat.Ziegel };
        g.Corner = g.Wall; g.Inner = BMat.Beton; g.Found = BMat.Beton; g.Floor = BMat.Beton; g.Roof = info.Form == 1 ? BMat.Blech : BMat.Beton;
        g.Ceil = BMat.Stahl;   // Trapezblech auf Stahlträgern: 6 Zellen Spannweite, größere Hallen mit Stützen
        PublishOpenings(g);
        b.Furniture.Clear(); b.Crates.Clear();
        // Einfahrt frei halten: Torbreite × 6 Zellen tief (Hebebühne steht am Rand)
        foreach (var (u0, gw) in info.Gates)
            for (int u = u0; u < u0 + gw; u++) for (int k = 1; k <= Math.Min(6, D - 2); k++) g.Keep.Add(Inward(g, F, u, k));
        Shell(g);

        // Vorplatz aus Beton vor den Toren (3 Zellen tief, Torbreite + 1 je Seite), bündig mit dem Hallenboden; liegt die Werkstatt in einem
        // Grundstück des Stadtplaners (Werkhof davor), bleibt der Hof ihm überlassen (dort nur die Rampe am Tor)
        if (b.Lot.Size == Vector2.Zero)
        foreach (var (u0, gw) in info.Gates)
            for (int u = u0 - 1; u <= u0 + gw; u++)
                for (int k = 1; k <= 3; k++)
                {
                    var c = WallCell(g, F, u); var o = Out(F);
                    int x = c.x + o.x * k, z = c.z + o.z * k;
                    PoiBlocks.Put(p, x, g.Yg - 1, z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament);
                    PoiBlocks.Column(w, p, x, g.Yg - 1, z, BMat.Beton);
                }

        // Dach
        switch (info.Form)
        {
            case 0:
                FlatRoof(g, F, 1);
                Columns(g, g.Ceil, (x, z) => g.Keep.Contains((x, z)));
                break;
            case 1:
                PoiBlocks.GableRoof(p, g.Top, g.Mats, false);
                Columns(g, g.Ceil, (x, z) => g.Keep.Contains((x, z)));
                break;
            default:
                FlatRoof(g, F, 0);
                Columns(g, g.Ceil, (x, z) => g.Keep.Contains((x, z)));
                // offener Unterstand (Reifenlager) an der Hallenseite, 3 Zellen tief, mit Reifenstapeln und Fässern
                int a = Lo(g, Hs) + 1, e = Hi(g, Hs) - 1;
                Canopy(g, Hs, a, e, 3);
                var o = Out(Hs);
                for (int u = a; u <= e; u++)
                    for (int k = 1; k <= 3; k++)
                    {
                        var c = WallCell(g, Hs, u); int x = c.x + o.x * k, z = c.z + o.z * k;
                        if (!p.Cells.ContainsKey((x, g.Yg - 1, z))) { PoiBlocks.Put(p, x, g.Yg - 1, z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament); PoiBlocks.Column(w, p, x, g.Yg - 1, z, BMat.Beton); }
                        if (k == 1 && (u - a) % 2 == 0 && lr.Chance(g.Ruine ? 0.3 : 0.8)) Tires(g, new Vector2(x + 0.5f, z + 0.5f), lr.Int(2, 6));
                        if (k == 2 && (u - a) % 3 == 1 && lr.Chance(0.5) && Blocks.Find("fass") >= 0) PoiBlocks.Put(p, x, g.Yg, z, (BShape)Blocks.Find("fass"), BMat.Stahl, 0, PoiBlocks.Part.Insel);
                    }
                break;
        }
        // Vordach (Blech) über Bürotür und -fenster
        if (info.Form == 0)   // Satteldach: der Dachüberstand deckt die Bürotür schon
        {
            int oa = Math.Max(Lo(g, F) + 1, info.OfficeDoor - 1), oe = Math.Min(Hi(g, F) - 1, info.OfficeDoor + 1);
            Awning(g, F, oa, oe);
        }
        // Schild über dem (ersten) Tor auf dem Sturz
        var (g0, gw0) = info.Gates[0];
        var (gl, glw) = info.Gates[^1];
        Sign(g, F, g0, gl + glw - 1, Mat.Facade, Mat.Plaster, info.Form == 1 ? g.Yg + g.GateH + 0.42f : g.Top - 0.5f);   // Satteldach: unter dem Überstand
        Steps(g);
        Leaves(g);
        Wreck(g);
        // Müll und Streugut (Zielbilder Z36/Z37): vor der Front dichter, hinten weniger
        Litter(g, Strip(b, b.DoorSide, 6f), 0.25f);
        Litter(g, Strip(b, (b.DoorSide + 2) % 4, 3f), 0.15f);

        var R2 = g.R; g.R = lr;
        Hall(g, F, S, info);
        Office(g, F, S, info);
        // Rolltor: gut erhalten halb offen (Panzer im Sturz aufgerollt + unterer Teil), sonst ganz oben oder heruntergefallen
        foreach (var (u0, gw) in info.Gates) RollerDoor(g, F, u0, gw);
        Flight(g, 3, new[] { Mat.Steel, Mat.Roof, Mat.Plaster }, RoomAt(g, Inward(g, F, info.Gates[0].u0, 2).x, Inward(g, F, info.Gates[0].u0, 2).z));
        g.R = R2;
        Unsterile(g, true);   // GEGEN_STERIL S1–S12
    }

    /// <summary>Reifenstapel aus Teilen (Lauffläche als flacher Kasten, Felge dunkel).</summary>
    internal static void TiresAt(Bau g, Vector2 at, int n) => Tires(g, at, n);
    private static void Tires(Bau g, Vector2 at, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float y = g.Yg + 0.11f + i * 0.22f;
            var c = new Vector3(at.X + (i % 2) * 0.03f, y, at.Y);
            Prop(g, c, new Vector3(0.64f, 0.2f, 0.64f), "Reifen", Mat.Roof);
            Prop(g, c + new Vector3(0, 0.005f, 0), new Vector3(0.36f, 0.205f, 0.36f), "Reifen", Mat.Steel);
        }
        g.Used.Add(((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)));
    }

    /// <summary>Werkhalle: je Tor eine Zwei-Säulen-Hebebühne, Werkbänke an der Rückwand, Schwerlastregale an der Seite, Reifen, Ölfässer, Kompressor.</summary>
    private static void Hall(Bau g, int F, int S, Info info)
    {
        var p = g.P; int D = Depth(g, F), B = (F + 2) % 4;
        int hallRoom = RoomAt(g, Inward(g, F, info.Gates[0].u0, 2).x, Inward(g, F, info.Gates[0].u0, 2).z);
        bool InHall(int x, int z) => RoomAt(g, x, z) == hallRoom;
        int li = 0;
        foreach (var (u0, gw) in info.Gates)
        {
            // Hebebühne: zwei Stahlsäulen (2 m) links und rechts der Fahrgasse, Tragarme und Grundplatten aus Teilen
            int k = Math.Min(4, D - 3);
            var a = Inward(g, F, u0 - 1, k); var e = Inward(g, F, u0 + gw, k);
            if (!InHall(a.x, a.z)) a = Inward(g, F, u0, k);
            if (!InHall(e.x, e.z)) e = Inward(g, F, u0 + gw - 1, k);
            if (g.Ruine && g.R.Chance(0.5)) continue;
            bool up = g.Intakt ? li++ % 2 == 0 : g.R.Chance(0.3);   // gut erhalten: eine Bühne oben (mitten in der Arbeit verlassen)
            foreach (var c in new[] { a, e })
            {
                g.Keep.Remove(c);
                for (int y = g.Yg; y < g.Yg + 2; y++) PoiBlocks.Put(p, c.x, y, c.z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Insel);
                g.Used.Add(c);
                Prop(g, new Vector3(c.x + 0.5f, g.Yg + 0.02f, c.z + 0.5f), new Vector3(0.7f, 0.04f, 0.7f), "Hebebühne", Mat.Steel);
            }
            float ay = g.Yg + (up ? 1.75f : 0.12f);
            var ca = new Vector3(a.x + 0.5f, ay, a.z + 0.5f); var ce = new Vector3(e.x + 0.5f, ay, e.z + 0.5f);
            var mid = (ca + ce) / 2; var dir = (ce - ca).Normalized(); float len = (ce - ca).Length();
            var fwd = new Vector3(Out(F).x, 0, Out(F).z);
            foreach (float s in new[] { -0.45f, 0.45f })
            {
                // Tragarme (je Säule zwei, schräg zur Fahrzeugmitte) als achsparallele Teile
                foreach (var c in new[] { ca, ce })
                {
                    var to = c + (mid - c) * 0.55f + fwd * s;
                    var cc = (c + to) / 2; var d = to - c;
                    Prop(g, cc, new Vector3(MathF.Max(0.08f, MathF.Abs(d.X)), 0.08f, MathF.Max(0.08f, MathF.Abs(d.Z))), "Hebebühne", Mat.Steel);
                }
            }
            // Querjoch oben zwischen den Säulen (nur bei hoher Ausführung) und Bedienkasten
            Prop(g, new Vector3(mid.X, g.Yg + 2.0f - 0.08f, mid.Z), new Vector3(MathF.Max(0.15f, MathF.Abs(dir.X) * len), 0.15f, MathF.Max(0.15f, MathF.Abs(dir.Z) * len)), "Hebebühne", Mat.Steel);
            Prop(g, ca + new Vector3(0, 1.2f - (ay - g.Yg), 0) + fwd * 0.35f, new Vector3(0.25f, 0.35f, 0.2f), "Hebebühne", Mat.Facade);
        }
        // Werkbänke an der Rückwand mit Werkzeug, Schraubstock
        var back = new List<(int x, int z)>();
        for (int u = Lo(g, F) + 1; u < Hi(g, F); u++) { var c = Inward(g, B, u, 1); if (InHall(c.x, c.z) && Free(g, c.x, c.z)) back.Add(c); }
        int benches = 0;
        foreach (var c in back.Take(Math.Min(4, back.Count)))
        {
            if (!Keeps(g)) continue;
            if (!Fixture(g, c.x, c.z, "arbeitsfl", BMat.Holz, Out(B))) continue;
            benches++;
            if (g.Ruine) continue;
            var t = new Vector3(c.x + 0.5f, g.Yg + 1.0f, c.z + 0.5f);
            Prop(g, t + new Vector3(0.15f, 0.06f, 0.1f), new Vector3(0.2f, 0.12f, 0.16f), "Werkzeug", Mat.Steel);   // Schraubstock
            if (g.R.Chance(0.6)) Prop(g, t + new Vector3(-0.2f, 0.03f, -0.1f), new Vector3(0.3f, 0.05f, 0.08f), "Werkzeug", Mat.Facade);
            // Lochwand mit Werkzeug darüber
            var wv = new Vector3(Out(B).x, 0, Out(B).z);
            Prop(g, new Vector3(c.x + 0.5f, g.Yg + 1.6f, c.z + 0.5f) + wv * 0.33f, AlongX(B) ? new Vector3(0.9f, 0.7f, 0.03f) : new Vector3(0.03f, 0.7f, 0.9f), "Lochwand", Mat.Wood);
        }
        // Schwerlastregale an der Hallenseite
        int Hs = S == (F + 3) % 4 ? (F + 1) % 4 : (F + 3) % 4;
        int racks = 0;
        for (int u = Lo(g, Hs) + 1; u < Hi(g, Hs) && racks < 3; u++)
        {
            var c = Inward(g, Hs, u, 1);
            if (!InHall(c.x, c.z) || !Free(g, c.x, c.z) || Get(g, Hs, u) == Op.Fenster && racks > 0) continue;
            if (!Keeps(g)) continue;
            if (Fixture(g, c.x, c.z, "sr_s", BMat.Stahl, Out(Hs), 2)) { racks++; Goods(g, c.x, c.z, Out(Hs), 1, new[] { Mat.Roof, Mat.Facade, Mat.Steel }); }
        }
        // Ölfässer, Reifenstapel, Kompressor auf freien Wandzellen
        int fass = Blocks.Find("fass");
        for (int i = 0; i < 3; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InHall(x, z) && AtWall(g, x, z)) is (int, int) c && Keeps(g))
            {
                if (i == 0 && fass >= 0) { PoiBlocks.Put(p, c.Item1, g.Yg, c.Item2, (BShape)fass, BMat.Stahl, 0, PoiBlocks.Part.Insel); g.Used.Add(c); }
                else if (i == 1) Tires(g, new Vector2(c.Item1 + 0.5f, c.Item2 + 0.5f), g.R.Int(3, 6));
                else { Appliance(g, c.Item1, c.Item2, 0.9f, Mat.Facade, Mat.Steel, "Kompressor"); }
            }
        // ausgebauter Motor auf Palette, Ölflecken (dunkle Flächen)
        if (!g.Ruine && FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InHall(x, z)) is (int, int) mc)
        {
            var c = new Vector3(mc.Item1 + 0.5f, g.Yg, mc.Item2 + 0.5f);
            Prop(g, c + new Vector3(0, 0.06f, 0), new Vector3(0.9f, 0.12f, 0.9f), "Palette", Mat.Wood);
            Prop(g, c + new Vector3(0, 0.42f, 0), new Vector3(0.6f, 0.6f, 0.5f), "Motor", Mat.Steel);
            Prop(g, c + new Vector3(0.1f, 0.8f, 0), new Vector3(0.4f, 0.15f, 0.3f), "Motor", Mat.Roof);
            g.Used.Add(mc);
        }
        foreach (var (u0, gw) in info.Gates)
        {
            var oc = Inward(g, F, u0 + gw / 2, 3);
            Prop(g, new Vector3(oc.x + 0.3f, g.Yg + 0.004f, oc.z + 0.6f), new Vector3(0.9f, 0.006f, 0.6f), "Ölfleck", Mat.Roof);
        }
        for (int i = 0; i < 2; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InHall(x, z) && AtWall(g, x, z)) is (int, int) kc) Crate(g, kc.Item1, kc.Item2, "autowerkstatt");
    }

    /// <summary>Büro: Kundentheke an der Tür, Schreibtisch mit Stuhl, Aktenregal, Kasse; Kiste „lager“ (Ersatzteile).</summary>
    private static void Office(Bau g, int F, int S, Info info)
    {
        var od = Inward(g, F, info.OfficeDoor, 1);
        int room = RoomAt(g, od.x, od.z);
        bool InOffice(int x, int z) => RoomAt(g, x, z) == room;
        // Theke quer zur Tür, zwei Zellen hinter dem Eingang
        int k = 3, placed = 0;
        int lo = Lo(g, F), hi = Hi(g, F);
        for (int u = lo + 1; u < hi; u++)
        {
            var c = Inward(g, F, u, k);
            if (!InOffice(c.x, c.z) || u == info.OfficeDoor) continue;
            if (!Keeps(g)) continue;
            if (Fixture(g, c.x, c.z, "tresen", BMat.Holz, Out(F)) && placed++ == 0) Register(g, c.x, c.z, !g.Intakt || g.R.Chance(0.5));
        }
        // Schreibtisch mit Stuhl und Papieren hinter der Theke
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InOffice(x, z) && AtWall(g, x, z)) is (int, int) dc && !g.Ruine)
        {
            var at = new Vector2(dc.Item1 + 0.5f, dc.Item2 + 0.5f);
            // Schreibtisch 2×1 (schreibtisch_2) an der Wand mit Stuhl davor (MOEBEL_RASTER), sonst Ersatz aus Teilen
            var bk = Laden.WallDir(g, dc.Item1, dc.Item2); var al = (bk.z, bk.x);
            var dc2 = (dc.Item1 + al.Item1, dc.Item2 + al.Item2);
            var bv = new Vector2(bk.x, bk.z); var mid = at + new Vector2(al.Item1, al.Item2) * 0.5f + bv * (0.855f - 0.35f);
            var ch = (dc.Item1 - bk.x, dc.Item2 - bk.z);
            if (Free(g, dc2.Item1, dc2.Item2) && Free(g, ch.Item1, ch.Item2) && g.P.Cells.ContainsKey((dc.Item1 + bk.x, g.Yg, dc.Item2 + bk.z))
                && Model(g, "schreibtisch_2", new Vector3(mid.X, g.Yg, mid.Y), -bv))
            {
                g.Used.Add(dc); g.Used.Add(dc2);
                Prop(g, new Vector3(mid.X, g.Yg + 0.82f, mid.Y), new Vector3(0.3f, 0.01f, 0.21f), "Papier", Mat.Plaster);
                ChairCell(g, ch.Item1, ch.Item2, bv);
                goto regal;
            }
            var rect = new Rect2(at - new Vector2(0.6f, 0.35f), new Vector2(1.2f, 0.7f));
            if (!AlongX(S)) rect = new Rect2(at - new Vector2(0.35f, 0.6f), new Vector2(0.7f, 1.2f));
            foreach (var (pc, sz, m) in PoiFurniture.Parts(new Furniture(rect, 0.75f, "Tisch"), g.B.Interior, g.Yg, false)) Prop(g, pc, sz, "Tisch", m);
            Prop(g, new Vector3(at.X, g.Yg + 0.76f, at.Y), new Vector3(0.3f, 0.01f, 0.21f), "Papier", Mat.Plaster);
            if (g.Intakt) foreach (var (pc, sz, _) in PoiFurniture.FallenChair(new Vector3(at.X + 0.8f, g.Yg, at.Y))) Prop(g, pc, sz, "Stuhl", Mat.Wood);
            g.Used.Add(dc);
        }
        regal:
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InOffice(x, z) && AtWall(g, x, z)) is (int, int) rc && Keeps(g))
        {
            var bk = Laden.WallDir(g, rc.Item1, rc.Item2);
            if (Fixture(g, rc.Item1, rc.Item2, "rb_3", BMat.Holz, bk, 2)) Goods(g, rc.Item1, rc.Item2, bk, 2, new[] { Mat.Plaster, Mat.Facade });
        }
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InOffice(x, z) && AtWall(g, x, z)) is (int, int) kc) Crate(g, kc.Item1, kc.Item2, "lager");
    }

    /// <summary>Rolltor aus Teilen: Wickelkasten innen unter dem Sturz, Panzer je Zustand halb unten (gut erhalten), oben oder abgerissen am Boden.</summary>
    private static void RollerDoor(Bau g, int F, int u0, int gw)
    {
        var c0 = WallCell(g, F, u0); var c1 = WallCell(g, F, u0 + gw - 1);
        var mid = new Vector2((c0.x + c1.x) / 2f + 0.5f, (c0.z + c1.z) / 2f + 0.5f) - OutV(F) * 0.3f;
        float w = gw - 0.05f;
        Vector3 S(float a, float h, float t) => AlongX(F) ? new Vector3(a, h, t) : new Vector3(t, h, a);
        // Wickelkasten unter dem Sturz; in der Ruine ist der Sturz weg, der Kasten liegt am Boden
        Prop(g, new Vector3(mid.X, g.Ruine ? g.Yg + 0.19f : g.Yg + g.GateH - 0.2f, mid.Y), S(w, 0.38f, 0.38f), "Rolltor", Mat.Steel);
        if (g.Ruine) return;
        float down = g.Intakt ? g.R.Range(0.6f, 1.6f) : g.R.Chance(0.5) ? 0.4f : 0f;
        if (down > 0)
        {
            float top = g.Yg + g.GateH - 0.4f;
            Prop(g, new Vector3(mid.X, top - down / 2, mid.Y), S(w, down, 0.04f), "Rolltor", Mat.Steel);
        }
        if (!g.Intakt && g.R.Chance(0.5))
        {
            // abgerissener Torpanzer liegt schräg in der Einfahrt
            var at = mid - OutV(F) * 1.2f;
            Prop(g, new Vector3(at.X, g.Yg + 0.03f, at.Y), S(w * 0.8f, 0.06f, 1.1f), "Rolltor", Mat.Steel);
        }
    }
}
