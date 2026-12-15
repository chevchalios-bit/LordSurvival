using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Tankstelle aus Blöcken (POI-Bauer 2, POI-Designer 9.12.: übernimmt den alten Generatorbau; Bau/Welt-QS P1 LORD-16 Betonplatte am Hang).
/// Kassenhaus (Geschoss 4 Blöcke, BAUANLEITUNG §11) an der Rückseite des Grundstücks, davor der Vorplatz OHNE Platte: Gelände (Pad des
/// Welt-Designers, bündig) mit Asphalt als Geländetextur (Stempel Welt-Designer), darauf nur Zapfinseln (Halbblöcke), Stützen des Vordachs
/// und Markierung als Decal (Liste V). Drei Bauformen: 0 Flachdach-Kiosk mit Schaufensterfront und großem Vordach, 1 alte Dorftankstelle
/// mit Satteldach und kleinem Vordach, 2 Kiosk mit Werkstattbox (Tor 3 × 3). Vorbild: Tankstellen in 7 Days, realistischer, nichts nachgebaut.
/// </summary>
internal static partial class Tankstelle
{
    public const int Storey = 4;
    public static int FormOf(Building b) => FormOverride ?? Seeded(b, 0x7A4C).Int(0, 3);
    public static string FormName(int f) => f switch { 0 => "Kiosk Flachdach", 1 => "Dorftankstelle Satteldach", _ => "Kiosk mit Werkstattbox" };

    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r) { b.Name = NameOf(b); b.Height = Storey; b.GarageSide = -1; b.AnnexSide = -1; b.Porch = 0; }
    internal static void Openings(Building b, Rng r) { var g = FromBuilding(b); Layout(g); PublishOpenings(g); }

    /// <summary>Torzellen (Werkstattbox), für Prüfungen.</summary>
    internal static HashSet<(int x, int z)> GateCells(Building b)
    {
        var g = FromBuilding(b); Layout(g);
        return g.Spec.Where(kv => kv.Value == Op.Tor).Select(kv => WallCell(g, kv.Key.side, kv.Key.u)).ToHashSet();
    }

    private sealed record Info(int Form, int Door, int Cut, int Side, bool BoxLow);

    private static Info Layout(Bau g)
    {
        var b = g.B;
        var lr = Seeded(b, 0x7A4D);
        int form = FormOf(b);
        g.H = Storey; g.GateH = 3; g.ShopRows = 2;
        int F = b.DoorSide, B = (F + 2) % 4;
        int lo = Lo(g, F), hi = Hi(g, F), wdt = hi - lo;
        // Seitenraum (Lager/WC bzw. Werkstattbox) an einer Schmalseite, Trennwand quer zur Front
        bool low = lr.Chance(0.5);
        int sideW = form == 2 ? (wdt >= 13 ? 6 : 4) : 3;   // v9: Werkstattbox 5 Zellen licht (Hebebühne 4,2 m)
        int cut = low ? lo + sideW : hi - sideW;
        int sLo = low ? lo + 1 : cut + 1, sHi = low ? cut - 1 : hi - 1;   // Seitenraum (Zellen an der Front)
        int vLo = low ? cut + 1 : lo + 1, vHi = low ? hi - 1 : cut - 1;   // Verkaufsraum
        int door = low ? vLo + 1 : vHi - 1;
        Set(g, F, door, Op.Tuer);
        // Schaufenster (2 Zeilen hoch) über die übrige Verkaufsfront, Dorftankstelle nur Fenster
        for (int u = vLo; u <= vHi; u++)
            if (u != door && Math.Abs(u - door) >= 1) Set(g, F, u, form == 1 ? (Math.Abs(u - door) % 2 == 1 ? Op.Fenster : Op.Wand) : Op.Schau);
        if (form == 2)
        {
            // Werkstattbox: Tor 3 × 3 zur Front, kleines Fenster hinten
            int gu = (sLo + sHi - 2) / 2;
            for (int u = gu; u < gu + 3; u++) if (u >= sLo && u <= sHi) Set(g, F, u, Op.Tor);
        }
        else
        {
            // Lager/WC: Fenster zur Seite, Hintertür
            int sd = low ? (F is 0 or 1 ? (F + 3) % 4 : (F + 1) % 4) : (F is 0 or 1 ? (F + 1) % 4 : (F + 3) % 4);
            int mid = (Lo(g, sd) + Hi(g, sd)) / 2;
            // v14 (Lord t50u): Lager mit eigenem Zugang – Außentür in der Seitenwand, 2. Zelle hinter der Front (das WC behält nur die Tür zum Verkaufsraum)
            int ZelleU((int x, int z) c) { for (int u = Lo(g, sd) + 1; u < Hi(g, sd); u++) if (WallCell(g, sd, u) == c) return u; return -1; }
            int lu = ZelleU(Inward(g, F, low ? lo : hi, 2));
            if (lu > 0)
            {
                Set(g, sd, lu, Op.Tuer);
                if (Math.Abs(mid - lu) <= 1) { int wu = ZelleU(Inward(g, F, low ? lo : hi, 5)); if (wu > 0) mid = wu; }
            }
            Set(g, sd, mid, Op.Fenster);
        }
        int back = Math.Clamp((vLo + vHi) / 2, Lo(g, B) + 1, Hi(g, B) - 1);
        Set(g, B, back, Op.Tuer);
        int innerDoor = DepthAt(g, F, form == 2 ? 2 : Depth(g, F) - 2);
        var kinds = low ? new[] { form == 2 ? RoomKind.Werkstatt : RoomKind.Lager, RoomKind.Laden } : new[] { RoomKind.Laden, form == 2 ? RoomKind.Werkstatt : RoomKind.Lager };
        SetRooms(g, AlongX(F), new[] { cut }, new[] { innerDoor }, kinds);
        return new Info(form, door, cut, low ? 0 : 1, low);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        var g = Start(w, b, p, r);
        var info = Layout(g);
        var lr = Seeded(b, 0x7A4E);
        int F = b.DoorSide;
        g.Wall = info.Form switch { 1 => lr.Chance(0.5) ? BMat.Putz : BMat.Ziegel, _ => lr.Chance(0.6) ? BMat.Putz : BMat.Beton };
        g.Corner = g.Wall; g.Inner = BMat.Putz; g.Found = BMat.Beton; g.Floor = BMat.Beton;
        g.Roof = info.Form == 1 ? BMat.Holz : BMat.Beton; g.Ceil = BMat.Stahlbeton;
        PublishOpenings(g);
        b.Furniture.Clear(); b.Crates.Clear();
        g.Voll = true;   // v13 (Lord 12.12. t45u): alle Wände aus vollen 1×1×1-Blöcken
        Shell(g);
        // v13: Schwelle unter Tor/Türen im Bodenmaterial (kein Ziegelstreifen vom Außensockel in der Durchfahrt)
        foreach (var ((sd, su), op) in g.Spec)
        {
            if (op is not (Op.Tor or Op.Tuer)) continue;
            var (sx, sz) = WallCell(g, sd, su);
            if (p.Cells.TryGetValue((sx, g.Yg - 1, sz), out var sc) && sc.Part == PoiBlocks.Part.Fundament) { sc.Mat = g.Floor; p.Cells[(sx, g.Yg - 1, sz)] = sc; }
        }
        if (info.Form == 1)
        {
            PoiBlocks.GableRoof(p, g.Top, g.Mats, false);
            Columns(g, g.Ceil);
            Sign(g, F, Lo(g, F) + 1, Hi(g, F) - 1, Mat.Facade, Mat.Plaster, g.Yg + 2.55f);
            KioskName(g, info, g.Yg + 2.55f);
        }
        else
        {
            FlatRoof(g, F, 1);
            Columns(g, g.Ceil);
            Cornice(g, F, g.Top + 1, true);
            Sign(g, F, Lo(g, F) + 1, Hi(g, F) - 1, Mat.Facade, Mat.Plaster, g.Top + 0.6f);
            KioskName(g, info, g.Top + 0.6f);
        }
        var court = ForeCourt(g, info);
        if (court == null && info.Form != 1) Awning(g, F, Lo(g, F) + 1, Hi(g, F) - 1);   // ohne Vorplatz: Vordach am Kassenhaus
        Steps(g);
        Leaves(g);
        Wreck(g);
        Litter(g, Strip(b, F, 12f), 0.22f);
        Litter(g, Strip(b, (F + 2) % 4, 2f), 0.15f);
        var R2 = g.R; g.R = lr;
        Interior(g, info);
        InteriorPlus(g, info);
        V9Tueren(g, info);       // v9: Innentüren mit Blatt und Zarge
        // Kassenbereich, Körbe, Fab-Waren, Kunden-WC (TankstelleAusbau.cs)
        g.R = R2;
        Details(g, info, court);   // Preisstele, Vordachblende, Poller, Zubehör (TankstelleDetails.cs)
        FabAussen(g, info);
        Pave(g);                    // Asphalt, Zufahrten, Gehweg (TankstelleAusbau.cs)
        Grund(g, info);             // Hof, Mauer, Stellplätze, Lieferzone, Automat, Propan (TankstelleGrund.cs)
        Unsterile(g, false);
        V8Aufraeumen(g);           // v8: keine Hängelampen/Bodenbeläge aus Dress im Kassenhaus
        p.Litter.RemoveAll(q => b.Footprint.HasPoint(new Vector2(q.Item1.X, q.Item1.Z)) && q.Item3 != "Markierung" && MathF.Min(q.Item2.X, MathF.Min(q.Item2.Y, q.Item2.Z)) >= 0.05f && MathF.Max(q.Item2.X, MathF.Max(q.Item2.Y, q.Item2.Z)) <= 0.45f);   // keine Farbklötzchen im Shop (Lord 12.12. v6)
        FabAussenV6(g, info, court);
        FabKasse(g);
        V15Details(g, info);   // v15 (Lord t52u): mehr Details innen und außen, nur fertige Modelle
        V16Innen(g, info);     // v16: Innenraum dichter (Laden-Fluchtspuren, Werkstatt-Wände, Lager)
        V16Details(g, info);   // v16 (Lord t54u/t55u): Fassade, neue Blöcke welle1, Hof
        // Liste S10 ohne Block-Regal (Regale sind jetzt Fab-Modelle): ein umgestürztes Regal auf zwei freien Bodenzellen
        if (!g.Ruine && !p.Props.Any(t => t.name == "Regal umgekippt"))
        {
            // v11b (Lord 12.12.): nur im Verkaufsraum – im schmalen Lager/WC-Seitenraum lag es quer hinter der Tür im Durchgang
            var dcV = Inward(g, b.DoorSide, info.Door, 1); int vk = RoomAt(g, dcV.x, dcV.z);
            bool Vk(int x, int z) => RoomAt(g, x, z) == vk;
            bool done = false;
            for (int x = g.X0 + 1; x < g.X1 - 1 && !done; x++)
                for (int z = g.Z0 + 1; z < g.Z1 && !done; z++)
                    if (RegalOk(p, x, z) && Vk(x, z) && Vk(x + 1, z) && Free(g, x, z) && Free(g, x + 1, z))
                    {
                        p.Props.Add((new Vector3(x + 1f, g.Yg + 0.22f, z + 0.5f), new Vector3(1.9f, 0.4f, 0.95f), "Regal umgekippt", Mat.Wood));
                        g.Used.Add((x, z)); g.Used.Add((x + 1, z)); done = true;
                    }
                    else if (RegalOk(p, x, z) && Vk(x, z) && Vk(x, z + 1) && Free(g, x, z) && Free(g, x, z + 1) && z + 1 < g.Z1)
                    {
                        p.Props.Add((new Vector3(x + 0.5f, g.Yg + 0.22f, z + 1f), new Vector3(0.95f, 0.4f, 1.9f), "Regal umgekippt", Mat.Wood));
                        g.Used.Add((x, z)); g.Used.Add((x, z + 1)); done = true;
                    }
        }
        p.Litter.RemoveAll(q => q.name is "Teppich" or "Fliesen" && q.m == Mat.Carpet);   // kein Wohnzimmerteppich im Tankstellenshop (Lord 12.12.)
        V9Aufraeumen(g);   // v9: keine roten Klötzchen, Ruine S17
    }

    /// <summary>Vorplatz im Grundstück vor dem Kassenhaus: keine Platte (Liste V). Vordach aus Stahlstützen (eigener Fundamentblock je Stütze,
    /// bündig im Gelände) und Blechplatten auf 5 Blöcken (4,5 m lichte Höhe für Lkw), Blende rundum; Zapfinseln aus Halbblöcken mit
    /// Zapfsäulen aus Teilen; Markierung (Haltelinien) als Decal ohne Kollision. Zerstört/Ruine: Vordachplatten fehlen teils (ApplyState).</summary>
    private static Court ForeCourt(Bau g, Info info)
    {
        var b = g.B; var p = g.P;
        if (b.Lot.Size == Vector2.Zero) return null;
        int lx0 = (int)MathF.Round(b.Lot.Position.X - 0.5f), lz0 = (int)MathF.Round(b.Lot.Position.Y - 0.5f);
        int lx1 = lx0 + (int)b.Lot.Size.X - 1, lz1 = lz0 + (int)b.Lot.Size.Y - 1;
        int fx0 = lx0, fz0 = lz0, fx1 = lx1, fz1 = lz1;
        switch (b.DoorSide)
        {
            case 0: fz1 = p.Z0 - 2; break;
            case 2: fz0 = p.Z1 + 2; break;
            case 1: fx0 = p.X1 + 2; break;
            default: fx1 = p.X0 - 2; break;
        }
        if (fx1 - fx0 < 4 || fz1 - fz0 < 4) return null;
        bool alongX = AlongX(b.DoorSide);
        // Vordach: Dorftankstelle klein (über zwei Inseln), sonst über den ganzen Vorplatz mit 1 m Rand
        int cx0 = fx0 + 1, cx1 = fx1 - 1, cz0 = fz0 + 1, cz1 = fz1 - 1;
        if (info.Form == 1)
        {
            int span = Math.Min(alongX ? cx1 - cx0 : cz1 - cz0, 7), c = alongX ? (cx0 + cx1) / 2 : (cz0 + cz1) / 2;
            if (alongX) { cx0 = c - span / 2; cx1 = cx0 + span; } else { cz0 = c - span / 2; cz1 = cz0 + span; }
        }
        int roofY = g.Yg + 5;
        var posts = new List<(int x, int z)>();
        int nx = Math.Max(1, (cx1 - cx0 + 4) / 6), nz = Math.Max(1, (cz1 - cz0 + 4) / 6);
        for (int i = 0; i <= nx; i++)
            for (int k = 0; k <= nz; k++)
                posts.Add((cx0 + 1 + (cx1 - cx0 - 2) * i / nx, cz0 + 1 + (cz1 - cz0 - 2) * k / nz));
        foreach (var (x, z) in posts)
        {
            PoiBlocks.Put(p, x, g.Yg - 1, z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament);
            PoiBlocks.Column(g.W, p, x, g.Yg - 1, z, BMat.Beton);
            for (int y = g.Yg; y < roofY; y++) PoiBlocks.Put(p, x, y, z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
        }
        for (int x = cx0; x <= cx1; x++)
            for (int z = cz0; z <= cz1; z++) PoiBlocks.Put(p, x, roofY, z, BShape.Platte, BMat.Blech, 0, PoiBlocks.Part.Vordach);
        for (int x = cx0; x <= cx1; x++) { PoiBlocks.Put(p, x, roofY - 1, cz0, BShape.Balken, BMat.Blech, 0, PoiBlocks.Part.Vordach); PoiBlocks.Put(p, x, roofY - 1, cz1, BShape.Balken, BMat.Blech, 0, PoiBlocks.Part.Vordach); }
        for (int z = cz0 + 1; z < cz1; z++) { PoiBlocks.Put(p, cx0, roofY - 1, z, BShape.Balken, BMat.Blech, 1, PoiBlocks.Part.Vordach); PoiBlocks.Put(p, cx1, roofY - 1, z, BShape.Balken, BMat.Blech, 1, PoiBlocks.Part.Vordach); }
        foreach (var (x, z) in posts) PoiBlocks.Put(p, x, roofY - 1, z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
        // Zapfinseln quer zur Front, je Insel 3 Halbblöcke auf Fundament und eine Zapfsäule
        int len = alongX ? cx1 - cx0 : cz1 - cz0;
        int islands = Math.Clamp((len - 2) / 4, 1, 3);
        var isl = new List<(int x, int z)>();
        int mid = alongX ? (cz0 + cz1) / 2 : (cx0 + cx1) / 2;
        for (int i = 0; i < islands; i++)
        {
            int a = (alongX ? cx0 : cz0) + 2 + i * 4 + (len - 2 - islands * 4) / 2;
            for (int d = -1; d <= 1; d++)
            {
                int x = alongX ? a : mid + d, z = alongX ? mid + d : a;
                if (posts.Contains((x, z))) continue;
                if (!p.Cells.ContainsKey((x, g.Yg - 1, z))) { PoiBlocks.Put(p, x, g.Yg - 1, z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament); PoiBlocks.Column(g.W, p, x, g.Yg - 1, z, BMat.Beton); }
                PoiBlocks.Put(p, x, g.Yg, z, BShape.Halbblock, BMat.Beton, 0, PoiBlocks.Part.Insel);
            }
            isl.Add(alongX ? (a, mid) : (mid, a));
            var pc = alongX ? new Vector3(a + 0.5f, g.Yg + 0.5f, mid + 0.5f) : new Vector3(mid + 0.5f, g.Yg + 0.5f, a + 0.5f);
            if (g.Ruine && g.R.Chance(0.5)) continue;   // Säule abgerissen
            // Fab-Zapfsäule (Urban Gas Station Pump, 12.12. v6) statt Block-Teilen, Anzeige zur Fahrspur
            p.Deko.Add((new Vector3(pc.X, g.Yg + 0.5f, pc.Z), alongX ? new Vector2(1, 0) : new Vector2(0, 1), "fab:zapfsaeule:h1.85"));
            // Zapfpistole/Schlauch am Boden (Flucht), Ölflecken
            if (!g.Intakt || g.R.Chance(0.4))
                p.Litter.Add((pc + new Vector3(alongX ? 0.2f : 0.9f, -0.48f, alongX ? 0.9f : 0.2f), new Vector3(0.6f, 0.03f, 0.05f), "Schlauch", Mat.Roof));
        }
        // Haltelinien vor den Inseln (Decal, 4 mm), Ölflecken als Farbfläche
        for (int i = 0; i < islands; i++)
        {
            int a = (alongX ? cx0 : cz0) + 2 + i * 4 + (len - 2 - islands * 4) / 2;
            foreach (int sd in new[] { -3, 3 })
            {
                var c = alongX ? new Vector3(a + 0.5f, g.Yg + 0.004f, mid + 0.5f + sd) : new Vector3(mid + 0.5f + sd, g.Yg + 0.004f, a + 0.5f);
                c.Y = g.W.Height(c.X, c.Z) + 0.004f;
                p.Litter.Add((c, alongX ? new Vector3(2.6f, 0.004f, 0.12f) : new Vector3(0.12f, 0.004f, 2.6f), "Markierung", Mat.Plaster));
                var o = c + (alongX ? new Vector3(g.R.Range(-0.6f, 0.6f), 0, -sd * 0.3f) : new Vector3(-sd * 0.3f, 0, g.R.Range(-0.6f, 0.6f)));
                p.Deko.Add((o, new Vector2(0, 1), FormattableString.Invariant($"farbe:0.060:0.058:0.055:0.35:{g.R.Range(0.6f, 1.3f):0.00}:0.004:{g.R.Range(0.5f, 1.0f):0.00}:beton")));
            }
        }
        // Wrack-Anker am Vorplatz (Deko-/Welt-Modul füllt): ein Pkw an einer Insel
        var wa = alongX ? new Vector3(cx0 + 2.5f, 0, mid + 2.5f) : new Vector3(mid + 2.5f, 0, cz0 + 2.5f);
        p.Deko.Add((new Vector3(wa.X, g.W.Height(wa.X, wa.Z), wa.Z), OutV(b.DoorSide), "wrack_pkw"));
        return new Court(fx0, fz0, fx1, fz1, cx0, cz0, cx1, cz1, roofY, alongX, posts, isl);
    }

    /// <summary>Verkaufsraum wie im Vorbild: Kassentresen an der Tür mit Kasse, Wandregale mit Waren (Proviant, Öl, Karten), Kühlschrankreihe
    /// an der Rückwand, Zeitungs-/Kleinregal; Seitenraum Lager mit Regal und Kisten bzw. WC; Werkstattbox mit Werkbank, Reifen, Ölfass.</summary>
    private static void Interior(Bau g, Info info)
    {
        // Verkaufsraum (Kassenbereich, Kühlwand, Regale, Gondel): InteriorPlus in TankstelleAusbau.cs; hier nur der Seitenraum (Kunden-WC bzw. Werkstattbox)
        var b = g.B; int F = b.DoorSide;
        var dc = Inward(g, F, info.Door, 1);
        int verkauf = RoomAt(g, dc.x, dc.z);
        // Seitenraum
        int side = 1 - verkauf;
        bool InS(int x, int z) => RoomAt(g, x, z) == side;
        if (info.Form == 2) { WerkstattBox(g, info); return; }   // v9: 3DAssets.dev-Werkstatt, Rolltor vor der Hebebühne
        if (info.Form == 2)
        {
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InS(x, z) && AtWall(g, x, z) && !g.Keep.Contains((x, z))) is (int, int) wb)
                Fixture(g, wb.Item1, wb.Item2, "arbeitsfl", BMat.Holz, Laden.WallDir(g, wb.Item1, wb.Item2));
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InS(x, z) && AtWall(g, x, z) && !g.Keep.Contains((x, z))) is (int, int) tc)
            { Werkstatt.TiresAt(g, new Vector2(tc.Item1 + 0.5f, tc.Item2 + 0.5f), g.R.Int(2, 5)); g.Used.Add(tc); }
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InS(x, z) && AtWall(g, x, z) && !g.Keep.Contains((x, z))) is (int, int) ac) Crate(g, ac.Item1, ac.Item2, "autowerkstatt");
        }
    }
}

