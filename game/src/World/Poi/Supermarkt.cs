using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Supermarkt aus Blöcken (POI-Plan P3, BuildingKind.Supermarket, verteilt vom Stadtplaner: Halle 25–40 × 20–30 m, Parkplatz vorn und
/// Anlieferung hinten gehören zu seinem Grundstück). Verkaufshalle 5 m mit Stahlstützen im Raster, Schaufensterfront mit zwei
/// Doppeltüren (Ein- und Ausgang, je 2 × 2), Kassenreihe, doppelseitige Regalgondeln, Wandregale, Kühlregale; dahinter Lager mit
/// Schwerlastregalen und Anlieferungstor 4 × 3. Drei Bauformen: Vordach über die ganze Front, hochgezogene Schaufassade mit Markise,
/// Eingangsvorbau auf Stützen. Vorbild: Supermärkte in 7 Days, realistischer, nichts nachgebaut.
/// </summary>
internal static class Supermarkt
{
    public const int Storey = 5;
    public static int FormOf(Building b) => Seeded(b, 0x5E9A).Int(0, 3);
    public static string FormName(int f) => f switch { 0 => "Vordach", 1 => "Schaufassade", _ => "Eingangsvorbau" };

    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r) { b.Height = Storey; }
    internal static void Openings(Building b, Rng r) { var g = FromBuilding(b); Layout(g); PublishOpenings(g); }

    internal static HashSet<(int x, int z)> GateCells(Building b)
    {
        var g = FromBuilding(b); Layout(g);
        return g.Spec.Where(kv => kv.Value == Op.Tor).Select(kv => WallCell(g, kv.Key.side, kv.Key.u)).ToHashSet();
    }

    private sealed record Info(int Form, int DoorIn, int DoorOut, int CutK, int Gate);

    private static Info Layout(Bau g)
    {
        var b = g.B; var lr = Seeded(b, 0x5E9B);
        int form = FormOf(b);
        g.H = Storey; g.ShopRows = 2; g.GateH = 3; g.ShopFrame = "sf_s_m";
        int F = b.DoorSide, B = (F + 2) % 4, L = (F + 3) % 4, R = (F + 1) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), W = hi - lo;
        // Lager hinten (6 Zellen tief), Trennwand parallel zur Front, Durchgang (Personal) seitlich
        int cutK = D - 6;
        int innerDoor = lr.Chance(0.5) ? lo + 3 : hi - 3;
        int front = F is 0 or 3 ? 0 : 1;
        var kinds = new RoomKind[2]; kinds[front] = RoomKind.Laden; kinds[1 - front] = RoomKind.Lager;
        SetRooms(g, !AlongX(F), new[] { DepthAt(g, F, cutK) }, new[] { innerDoor }, kinds);
        // Front: Eingang und Ausgang als Doppeltüren (2 × 2), Schaufenster in Gruppen zu 3 dazwischen und daneben
        int third = W / 3;
        int dIn = lo + third - 1, dOut = hi - third;
        if (lr.Chance(0.5)) (dIn, dOut) = (dOut - 1, dIn + 1);
        foreach (int d in new[] { dIn, dOut }) { Set(g, F, d, Op.Tuer); Set(g, F, d + 1, Op.Tuer); }
        int run = 0;
        for (int u = lo + 2; u <= hi - 2; u++)
        {
            if (Get(g, F, u) == Op.Tuer || Get(g, F, u - 1) == Op.Tuer || Get(g, F, u + 1) == Op.Tuer) { run = 0; continue; }
            if (run == 3) { run = 0; continue; }
            Set(g, F, u, Op.Schau); run++;
        }
        // Seiten: je zwei Fenster im Lager (Hallenseiten fensterlos wie üblich), Rückseite: Anlieferungstor 4 × 3 und Personaltür
        foreach (int sd in new[] { L, R })
        {
            int a = Math.Min(DepthAt(g, F, cutK + 2), DepthAt(g, F, D - 2)), e = Math.Max(DepthAt(g, F, cutK + 2), DepthAt(g, F, D - 2));
            Windows(g, sd, 3, a, e);
        }
        int gate = lr.Chance(0.5) ? lo + 3 : hi - 6;
        for (int u = gate; u < gate + 4; u++) Set(g, B, u, Op.Tor);
        int pd = gate == lo + 3 ? gate + 6 : gate - 2;
        Set(g, B, Math.Clamp(pd, lo + 2, hi - 2), Op.Tuer);
        return new Info(form, dIn, dOut, cutK, gate);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        var g = Start(w, b, p, r);
        var info = Layout(g);
        var lr = Seeded(b, 0x5E9C);
        int F = b.DoorSide, B = (F + 2) % 4, L = (F + 3) % 4, R = (F + 1) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F);
        g.Wall = lr.Chance(0.5) ? BMat.Beton : BMat.Putz;
        g.Corner = g.Wall; g.Inner = BMat.Beton; g.Found = BMat.Beton; g.Floor = BMat.Beton; g.Roof = BMat.Beton; g.Ceil = BMat.Stahl;
        PublishOpenings(g);
        b.Furniture.Clear(); b.Crates.Clear();
        // Gänge: hinter den Türen 3 Zellen frei, Anlieferung 5 Zellen
        for (int u = info.Gate; u < info.Gate + 4; u++) for (int k = 1; k <= 5; k++) g.Keep.Add(Inward(g, B, u, k));
        Shell(g);
        switch (info.Form)
        {
            case 0:
                FlatRoof(g, F, 1);
                Canopy(g, F, lo, hi, 3);
                Sign(g, F, (lo + hi) / 2 - 4, (lo + hi) / 2 + 4, Mat.Facade, Mat.Plaster, g.Top + 0.9f);
                break;
            case 1:
                FlatRoof(g, F, 2);
                Awning(g, F, lo + 1, hi - 1);
                Sign(g, F, (lo + hi) / 2 - 5, (lo + hi) / 2 + 5, Mat.Facade, Mat.Plaster, g.Top + 1.4f);
                break;
            default:
                FlatRoof(g, F, 1);
                // Eingangsvorbau: Vordach auf Stützen vor beiden Doppeltüren (4 Zellen tief), Schild auf der Front
                foreach (int d in new[] { info.DoorIn, info.DoorOut }) Canopy(g, F, d - 1, d + 2, 4);
                Sign(g, F, (lo + hi) / 2 - 4, (lo + hi) / 2 + 4, Mat.Facade, Mat.Plaster, g.Top - 0.5f);
                break;
        }
        // Stahlstützen im Raster: Laufwege, Kassen und Anlieferung frei halten
        Columns(g, g.Ceil, (x, z) => g.Keep.Contains((x, z)));
        // Dachaufbauten: Klimageräte und Lüftung
        int klima = Blocks.Find("klima"), lueft = Blocks.Find("lueftung");
        for (int i = 0; i < 4; i++)
        {
            int x = lr.Int(g.X0 + 2, g.X1 - 1), z = lr.Int(g.Z0 + 2, g.Z1 - 1);
            int id = i % 2 == 0 ? klima : lueft;
            if (id >= 0 && !p.Cells.ContainsKey((x, g.Top + 1, z))) PoiBlocks.Put(p, x, g.Top + 1, z, (BShape)id, BMat.Stahl, lr.Int(0, 4), PoiBlocks.Part.Dach);
        }
        Steps(g);
        Leaves(g);
        Wreck(g);
        // Müll und Streugut (Zielbilder Z36/Z37): vor der Front dichter, hinten weniger
        Litter(g, Strip(b, b.DoorSide, 8f), 0.25f);
        Litter(g, Strip(b, (b.DoorSide + 2) % 4, 4f), 0.15f);
        var R2 = g.R; g.R = lr;
        Sales(g, F, info);
        Storage(g, F, info);
        g.R = R2;
        Unsterile(g, false);   // GEGEN_STERIL S1–S12
    }

    /// <summary>Verkaufshalle: Kassenreihe hinter dem Eingang, Gondeln (doppelseitig, 2 m) quer zur Front im Abstand 3, Wandregale, Kühlregale an der Trennwand.</summary>
    private static void Sales(Bau g, int F, Info info)
    {
        int lo = Lo(g, F), hi = Hi(g, F), L = (F + 3) % 4, R = (F + 1) % 4, B = (F + 2) % 4;
        int k2 = info.CutK - 1;
        int front = RoomAt(g, Inward(g, F, info.DoorIn, 2).x, Inward(g, F, info.DoorIn, 2).z);
        // Laufweg hinter den Türen und vor den Kassen (k 1–2) frei
        for (int u = lo + 1; u < hi; u++) for (int k = 1; k <= 2; k++) g.Keep.Add(Inward(g, F, u, k));
        // Kassen: je 2 Zellen Tresen mit Kasse, dazwischen 2 Zellen Gang, in Reihe k = 3–4
        int checkouts = 0;
        for (int u = Math.Min(info.DoorIn, info.DoorOut) - 3; u <= Math.Max(info.DoorIn, info.DoorOut) + 3 && checkouts < 5; u += 3)
        {
            if (u <= lo + 1 || u >= hi - 1) continue;
            var a = Inward(g, F, u, 3); var e = Inward(g, F, u, 4);
            if (!Free(g, a.x, a.z) || !Free(g, e.x, e.z)) continue;
            if (!Keeps(g)) continue;
            var side = Out(R);
            Fixture(g, a.x, a.z, "tresen", BMat.Holz, side);
            if (Fixture(g, e.x, e.z, "tresen", BMat.Holz, side)) { Register(g, a.x, a.z, !g.Intakt || g.R.Chance(0.6)); checkouts++; }
        }
        for (int u = lo + 1; u < hi; u++) g.Keep.Add(Inward(g, F, u, 5));
        // Wandregale an beiden Seiten
        foreach (int sd in new[] { L, R })
        {
            int a = Math.Min(DepthAt(g, F, 6), DepthAt(g, F, k2)), e = Math.Max(DepthAt(g, F, 6), DepthAt(g, F, k2));
            ShelfRow(g, sd, a, e, 2, "rb_3", BMat.Stahl, FoodMats);
        }
        // Kühlregale an der Trennwand (Glas, Geräte aus Teilen)
        for (int u = lo + 2; u < hi - 1; u++)
        {
            var c = Inward(g, F, u, k2);
            if (!Free(g, c.x, c.z) || !Keeps(g)) continue;
            Appliance(g, c.x, c.z, 2.0f, Mat.Steel, Mat.Steel, "Kühlregal");
            var fv = new Vector3(Out(F).x, 0, Out(F).z);
            Prop(g, new Vector3(c.x + 0.5f, g.Yg + 1.0f, c.z + 0.5f) + fv * 0.47f, AlongX(F) ? new Vector3(0.86f, 1.7f, 0.03f) : new Vector3(0.03f, 1.7f, 0.86f), "Kühlregal", Mat.Glass);
        }
        // Gondeln: quer zur Front (entlang der Tiefe) von k = 6 bis k2 − 2, alle 3 Zellen, Stützen bleiben ausgespart
        for (int u = lo + 3; u <= hi - 3; u += 3)
            for (int k = 6; k <= k2 - 2; k++)
            {
                var c = Inward(g, F, u, k);
                if (!Free(g, c.x, c.z)) continue;
                if (!Keeps(g))
                {
                    // umgestürztes Regal: liegende Waren davor
                    if (!g.Ruine) Prop(g, new Vector3(c.x + 0.5f, g.Yg + 0.1f, c.z + 0.5f), new Vector3(0.7f, 0.2f, 0.5f), "Ware", FoodMats[g.R.Int(0, FoodMats.Length)]);
                    continue;
                }
                var bk = Out(L);
                if (Fixture(g, c.x, c.z, "rb_3", BMat.Stahl, bk, 2, "rb_3")) { Goods(g, c.x, c.z, bk, 2, FoodMats); Goods(g, c.x, c.z, Out(R), 2, FoodMats); }
            }
        // Einkaufswagen (aus Teilen) im Eingangsbereich und verstreut
        int carts = g.Intakt ? 5 : 2;
        for (int i = 0; i < carts; i++)
        {
            var c = Inward(g, F, info.DoorIn + g.R.Int(-4, 5), g.R.Int(1, 3));
            if (g.Used.Contains(c) || c.x <= g.X0 || c.x >= g.X1 || c.z <= g.Z0 || c.z >= g.Z1) continue;
            Cart(g, new Vector2(c.x + 0.5f, c.z + 0.5f), g.R.Chance(0.2));
        }
        for (int i = 0; i < 4; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => RoomAt(g, x, z) == front && AtWall(g, x, z)) is (int, int) c) Crate(g, c.Item1, c.Item2, "supermarkt");
        Flight(g, 10, FoodMats, front);
    }

    /// <summary>Einkaufswagen aus Teilen: Korb, Griff, Gestell, Räder; umgekippt liegt er auf der Seite.</summary>
    private static void Cart(Bau g, Vector2 at, bool fallen)
    {
        var c = new Vector3(at.X, g.Yg, at.Y);
        if (fallen)
        {
            Prop(g, c + new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.55f, 0.6f), "Einkaufswagen", Mat.Steel);
            return;
        }
        Prop(g, c + new Vector3(0, 0.75f, 0), new Vector3(0.85f, 0.45f, 0.55f), "Einkaufswagen", Mat.Steel);
        Prop(g, c + new Vector3(-0.45f, 1.0f, 0), new Vector3(0.04f, 0.04f, 0.55f), "Einkaufswagen", Mat.Facade);
        Prop(g, c + new Vector3(0, 0.25f, 0), new Vector3(0.8f, 0.04f, 0.5f), "Einkaufswagen", Mat.Steel);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            Prop(g, c + new Vector3(sx * 0.35f, 0.06f, sz * 0.22f), new Vector3(0.1f, 0.12f, 0.04f), "Einkaufswagen", Mat.Roof);
        g.Used.Add(((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)));
    }

    /// <summary>Lager: Schwerlastregale in Reihen, Paletten und Kistenstapel, Kisten „lager“.</summary>
    private static void Storage(Bau g, int F, Info info)
    {
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), B = (F + 2) % 4;
        int room = RoomAt(g, Inward(g, F, (lo + hi) / 2, D - 2).x, Inward(g, F, (lo + hi) / 2, D - 2).z);
        bool InRoom(int x, int z) => RoomAt(g, x, z) == room;
        // Regalreihe an der Rückwand (außer Tor) und eine freistehende Reihe
        for (int u = lo + 1; u < hi; u++)
        {
            var c = Inward(g, B, u, 1);
            if (!InRoom(c.x, c.z) || !Free(g, c.x, c.z) || !Keeps(g)) continue;
            if (Fixture(g, c.x, c.z, "sr_s", BMat.Stahl, Out(B), 2)) Goods(g, c.x, c.z, Out(B), 1, new[] { Mat.Wood, Mat.Facade, Mat.Plaster });
        }
        string[] stock = { "pal_s", "kiste_s", "pal", "kiste_g" };
        for (int i = 0; i < 6; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z)) is (int, int) c && Keeps(g))
                Fixture(g, c.Item1, c.Item2, stock[i % stock.Length], BMat.Holz, (0, 1));
        for (int i = 0; i < 2; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) kc) Crate(g, kc.Item1, kc.Item2, "lager");
        // Anlieferung: Rolltor halb offen / abgerissen (wie Werkstatt)
        var c0 = WallCell(g, B, info.Gate); var c1 = WallCell(g, B, info.Gate + 3);
        var mid = new Vector2((c0.x + c1.x) / 2f + 0.5f, (c0.z + c1.z) / 2f + 0.5f) - OutV(B) * 0.3f;
        Vector3 S(float a, float h, float t) => AlongX(B) ? new Vector3(a, h, t) : new Vector3(t, h, a);
        Prop(g, new Vector3(mid.X, g.Ruine ? g.Yg + 0.19f : g.Yg + g.GateH - 0.2f, mid.Y), S(3.95f, 0.38f, 0.38f), "Rolltor", Mat.Steel);
        if (!g.Ruine)
        {
            float down = g.Intakt ? g.R.Range(0.5f, 2.2f) : 0.3f;
            Prop(g, new Vector3(mid.X, g.Yg + g.GateH - 0.4f - down / 2, mid.Y), S(3.95f, down, 0.04f), "Rolltor", Mat.Steel);
        }
    }
}
