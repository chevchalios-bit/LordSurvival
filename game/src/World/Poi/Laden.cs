using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Laden aus Blöcken (POI-Plan P3, BuildingKind.Shop) in drei Arten: Dorfladen, Bäckerei, Apotheke. Vorbild sind die kleinen Läden
/// in 7 Days (Ladenzeile mit Schaufenster, Schild, Markise oder Vordach), realistischer, nichts nachgebaut.
/// Aufbau: Verkaufsraum zur Straße mit Schaufensterbändern beidseits der Ladentür, dahinter Lager (Bäckerei: Backstube, Apotheke: Rezeptur)
/// mit Hintertür. Drei Bauformen: Flachdach mit hochgezogener Schaufassade und Markise, Satteldach mit Giebel zur Straße,
/// Flachdach mit Vordach auf Stützen. Einbauten aus Katalogblöcken (Regal rb_3, Tresen, Schwerlastregal, Arbeitsfläche, Backofen aus Ziegel).
/// </summary>
internal static class Laden
{
    public enum Art { Dorfladen, Baeckerei, Apotheke }

    /// <summary>Art des Ladens aus der Lage (gleich in Generator, Vorschau und Spiel).</summary>
    public static Art ArtOf(Building b) => (Art)Seeded(b, 0x1ADE).Int(0, 3);
    public static int FormOf(Building b) => Seeded(b, 0xF0E3).Int(0, 3);
    public static string FormName(int f) => f switch { 0 => "Schaufassade", 1 => "Satteldach", _ => "Vordach" };

    /// <summary>Ladengeschoss 4 m (Schaufenster 1,0–3,0 m, darüber Schildband), wie Läden im Vorbild und in echt höher als Wohngeschosse.</summary>
    public const int Storey = 4;

    /// <summary>Generator (PlanKinds): Höhe.</summary>
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r) { b.Height = Storey; }

    /// <summary>Generator (KindOpenings): Türen, Schaufenster, Fenster und Trennwand aus derselben Vorlage wie der Entwurf.</summary>
    internal static void Openings(Building b, Rng r) { var g = FromBuilding(b); Layout(g); PublishOpenings(g); }

    private sealed record Info(Art Art, int Form, int Door, int CutK, int Kb, int Front);

    /// <summary>Grundriss und Fassade (nur aus der Lage, gleich in Generator und Entwurf).</summary>
    private static Info Layout(Bau g)
    {
        var b = g.B;
        var art = ArtOf(b);
        int form = FormOf(b);
        var lr = Seeded(b, 0x1A9E);
        g.H = Storey; g.ShopRows = 2;
        int F = b.DoorSide, L = (F + 3) % 4, R = (F + 1) % 4, B = (F + 2) % 4;
        int W = Width(g, F), D = Depth(g, F);
        int lo = Lo(g, F), hi = Hi(g, F);

        // Räume: Verkauf vorn, Lager/Backstube/Rezeptur hinten (Trennwand parallel zur Front), Durchgang seitlich
        int kb = D >= 11 ? 4 : 3;               // Tiefe des hinteren Raums
        int cutK = D - kb;                       // Trennwand k Zellen hinter der Front
        bool cutX = !AlongX(F);
        int cut = DepthAt(g, F, cutK);
        int innerDoor = lr.Chance(0.5) ? lo + 2 : hi - 2;
        int front = F is 0 or 3 ? 0 : 1, back = 1 - front;
        var kinds = new RoomKind[2]; kinds[front] = RoomKind.Laden; kinds[back] = art == Art.Baeckerei ? RoomKind.Kueche : RoomKind.Lager;
        SetRooms(g, cutX, new[] { cut }, new[] { innerDoor }, kinds);

        // Front: Ladentür, beidseits Schaufenster in Gruppen zu höchstens 3 Feldern (Pfeiler dazwischen, trägt das Schildband);
        // Wandpfeiler an den Ecken (ab 10 m) und neben der Tür
        int door = Math.Clamp((lo + hi) / 2 + lr.Int(-1, 2), lo + 2, hi - 2);
        if (art == Art.Apotheke && lr.Chance(0.5)) door = lr.Chance(0.5) ? lo + 2 : hi - 2;   // Eckeingang
        Set(g, F, door, Op.Tuer);
        foreach (int dir in new[] { -1, 1 })
        {
            int run = 0;
            for (int u = door + 2 * dir; u > lo && u < hi; u += dir)
            {
                bool corner = W >= 10 && (u == lo + 1 || u == hi - 1);
                if (corner || run == 3) { run = 0; continue; }
                Set(g, F, u, Op.Schau); run++;
            }
        }
        // Seiten: Fenster im Verkaufsraum, eins im hinteren Raum; Rückseite: Hintertür und ein Fenster
        foreach (int sd in new[] { L, R })
        {
            int a = Math.Min(DepthAt(g, F, 2), DepthAt(g, F, cutK - 1)), e = Math.Max(DepthAt(g, F, 2), DepthAt(g, F, cutK - 1));
            if (lr.Chance(0.8)) Windows(g, sd, 3, a, e);
            int bw = DepthAt(g, F, cutK + 1 + (kb - 1) / 2);
            if (lr.Chance(0.5) && bw > Lo(g, sd) && bw < Hi(g, sd)) Set(g, sd, bw, Op.Fenster);
        }
        int backDoor = innerDoor == lo + 2 ? hi - 2 : lo + 2;
        if (lr.Chance(0.5)) backDoor = Math.Clamp((lo + hi) / 2, lo + 2, hi - 2);
        Set(g, B, backDoor, Op.Tuer);
        int bwin = backDoor > (lo + hi) / 2 ? lo + 2 : hi - 2;
        if (Math.Abs(bwin - backDoor) > 1) Set(g, B, bwin, Op.Fenster);
        g.ShopFrame = art == Art.Apotheke ? "sf_s_m" : "sf_q_m";
        return new Info(art, form, door, cutK, kb, front);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        var g = Start(w, b, p, r);
        var info = Layout(g);
        var art = info.Art; int form = info.Form, door = info.Door, cutK = info.CutK, front = info.Front;
        var lr = Seeded(b, 0x1A9F);
        int F = b.DoorSide, L = (F + 3) % 4, R = (F + 1) % 4;
        int W = Width(g, F), D = Depth(g, F);
        int lo = Lo(g, F), hi = Hi(g, F);
        // Baustoffe: Ziegel oder Putz, Dorfladen auch Holzverschalung unter Satteldach; Decke nach Spannweite (wie Spieler)
        g.Wall = art switch
        {
            Art.Apotheke => lr.Chance(0.7) ? BMat.Ziegel : BMat.Putz,
            Art.Baeckerei => lr.Chance(0.6) ? BMat.Putz : BMat.Ziegel,
            _ => form == 1 && lr.Chance(0.5) ? BMat.Holz : lr.Chance(0.5) ? BMat.Ziegel : BMat.Putz,
        };
        g.Corner = g.Wall; g.Inner = BMat.Putz; g.Found = BMat.Beton;
        g.Floor = art == Art.Dorfladen ? BMat.Holz : BMat.Beton;   // Dorfladen Dielen, Bäckerei/Apotheke Fliesen (Dress), Lager Beton
        g.Roof = form == 1 ? BMat.Holz : BMat.Beton;
        int halfSpan = (int)MathF.Ceiling((Math.Min(W, D) - 1) / 2f);
        g.Ceil = halfSpan <= BaseBuilder.Span(BMat.Holz) && form == 1 ? BMat.Holz : halfSpan <= BaseBuilder.Span(BMat.Beton) ? BMat.Beton : BMat.Stahlbeton;
        // Öffnungen wie im Generator (idempotent), Generator-Möbel entfallen: Einbauten kommen aus der Vorlage
        PublishOpenings(g);
        b.Furniture.Clear(); b.Crates.Clear();
        Shell(g);

        // Dach
        int schauLo = Enumerable.Range(lo, hi - lo + 1).Where(u => Get(g, F, u) == Op.Schau).DefaultIfEmpty(lo + 1).Min();
        int schauHi = Enumerable.Range(lo, hi - lo + 1).Where(u => Get(g, F, u) == Op.Schau).DefaultIfEmpty(hi - 1).Max();
        switch (form)
        {
            case 0:
                // Flachdach mit hochgezogener Schaufassade, Markise über Schaufenstern und Tür, Schild auf der Schaufassade
                // Scheinfassade (Kleinstadt-Laden): Front 2 Zellen über das Dach, Mitte 3, Gesims oben und Band unter dem Schild
                FlatRoof(g, F, 2);
                Cornice(g, F, g.Top + 2);
                Cornice(g, F, g.Top + 0.15f, true);
                Awning(g, F, schauLo, schauHi);
                Sign(g, F, schauLo + 1, schauHi - 1, SignBoard(art), Mat.Plaster, g.Top + 1.1f);
                break;
            case 1:
                // Satteldach (First über der langen Seite: Giebel zur Straße bei tiefen Läden), Schild über der Tür
                PoiBlocks.GableRoof(p, g.Top, g.Mats, art == Art.Dorfladen && lr.Chance(0.5));
                Sign(g, F, door - 1, door + 1, SignBoard(art), Mat.Plaster, g.Yg + 2.55f);   // über der Tür, unter dem Dachüberstand sichtbar
                break;
            default:
                // Flachdach mit Attika, Vordach auf Stahlstützen über die ganze Front (2 Zellen), Schild auf dem Vordach
                // niedrige Scheinfassade mit Gesims, Vordach auf Stahlstützen über die ganze Front, Schild auf der Scheinfassade
                FlatRoof(g, F, 1);
                Cornice(g, F, g.Top + 1);
                Canopy(g, F, lo, hi, 2);
                Sign(g, F, schauLo, schauHi, SignBoard(art), Mat.Plaster, g.Top + 0.6f);
                break;
        }
        if (art == Art.Apotheke) PharmacyCross(g, F, door, form);
        Steps(g);
        Leaves(g);
        Wreck(g);
        // Müll und Streugut (Zielbilder Z36/Z37): vor der Front dichter, hinten weniger
        Litter(g, Strip(b, b.DoorSide, 4f), 0.25f);
        Litter(g, Strip(b, (b.DoorSide + 2) % 4, 2f), 0.15f);

        // Einbauten
        var R2 = g.R; g.R = lr;
        int k1 = 1, k2 = cutK - 1;    // Verkaufsraum (Zellen hinter der Front)
        switch (art)
        {
            case Art.Dorfladen: Grocery(g, F, L, R, k1, k2, door); break;
            case Art.Baeckerei: Bakery(g, F, L, R, k1, k2, door); break;
            default: Pharmacy(g, F, L, R, k1, k2, door); break;
        }
        BackRoom(g, F, L, R, cutK + 1, D - 1, art);
        Flight(g, art == Art.Dorfladen ? 6 : 3, FoodMats, front);
        g.R = R2;
        Unsterile(g, true);   // GEGEN_STERIL S1–S12
    }

    private static Mat SignBoard(Art a) => a switch { Art.Apotheke => Mat.Plaster, Art.Baeckerei => Mat.Wood, _ => Mat.Facade };

    /// <summary>Apothekenzeichen: Ausleger mit Kreuz (aus Teilen) neben der Tür, quer zur Fassade.</summary>
    private static void PharmacyCross(Bau g, int F, int door, int form)
    {
        if (g.B.State == PoiState.Ruine) return;   // Wand weg: kein Ausleger in der Luft
        var o = OutV(F); var along = AlongX(F) ? new Vector2(1, 0) : new Vector2(0, 1);
        var c = WallCell(g, F, door);
        var at = new Vector2(c.x + 0.5f, c.z + 0.5f) + along * 1.5f + o * 0.55f;
        float y = g.Yg + (form == 0 ? 2.4f : 3.0f);
        Vector3 S(float a, float h, float t) => AlongX(F) ? new Vector3(t, h, a) : new Vector3(a, h, t);   // Fläche quer zur Fassade
        Prop(g, new Vector3(at.X - o.X * 0.25f, y + 0.45f, at.Y - o.Y * 0.25f), AlongX(F) ? new Vector3(0.04f, 0.04f, 0.6f) : new Vector3(0.6f, 0.04f, 0.04f), "Apothekenzeichen", Mat.Steel);   // Ausleger
        Prop(g, new Vector3(at.X, y, at.Y), S(0.15f, 0.55f, 0.08f), "Apothekenzeichen", Mat.Plaster);
        Prop(g, new Vector3(at.X, y, at.Y), S(0.55f, 0.15f, 0.08f), "Apothekenzeichen", Mat.Plaster);
        if (!g.Intakt) Prop(g, new Vector3(at.X, g.Yg + 0.05f, at.Y + 0.4f), S(0.5f, 0.1f, 0.5f), "Apothekenzeichen", Mat.Plaster);   // heruntergefallene Leuchte
    }

    /// <summary>Dorfladen: Wandregale (2 m) an beiden Seiten, Mittelregal doppelseitig, Kassentresen neben der Tür, Kühltruhe.</summary>
    private static void Grocery(Bau g, int F, int L, int R, int k1, int k2, int door)
    {
        foreach (int sd in new[] { L, R })
        {
            int a = Math.Min(DepthAt(g, F, k1 + 1), DepthAt(g, F, k2)), e = Math.Max(DepthAt(g, F, k1 + 1), DepthAt(g, F, k2));
            ShelfRow(g, sd, a, e, 2, "rb_3", BMat.Holz, FoodMats);
        }
        // Mittelregal (Gondel) doppelseitig, 1,0 m hoch, längs zur Tiefe, Gänge ≥ 1 m beidseits
        int lo = Lo(g, F), hi = Hi(g, F), mid = (lo + hi) / 2;
        if (hi - lo >= 8)
            for (int k = k1 + 2; k <= k2 - 1; k++)
            {
                var (x, z) = Inward(g, F, mid, k);
                if (!Keeps(g)) continue;
                var bk = Out(L);
                if (Fixture(g, x, z, "rb_3", BMat.Holz, bk, 1, "rb_3")) { Goods(g, x, z, bk, 1, FoodMats); Goods(g, x, z, Out(R), 1, FoodMats); }
            }
        // Kassentresen: zwei Zellen neben der Tür (Kunde zur Tür), Kasse
        int side = door - lo > hi - door ? -1 : 1;
        int tu = door + side * 2;
        var t0 = Inward(g, F, tu, 2); var t1 = Inward(g, F, tu + side, 2);
        if (Fixture(g, t0.x, t0.z, "tresen", BMat.Holz, Out(F))) Register(g, t0.x, t0.z, !g.Intakt || g.R.Chance(0.5));
        Fixture(g, t1.x, t1.z, "tresen", BMat.Holz, Out(F));
        // Kühltruhe (Gerät aus Teilen) an der Wand gegenüber
        if (FindCell(g, Math.Min(g.X0 + 1, g.X1 - 1), Math.Min(g.Z0 + 1, g.Z1 - 1), g.X1 - 1, g.Z1 - 1, (x, z) => AtWall(g, x, z) && RoomAt(g, x, z) == RoomAt(g, t0.x, t0.z)) is (int, int) kc)
            Appliance(g, kc.Item1, kc.Item2, 0.85f, Mat.Plaster, Mat.Glass, "Kühltruhe");
        // Ladenkisten (Beute „laden“)
        for (int i = 0; i < 2; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => RoomAt(g, x, z) == RoomAt(g, t0.x, t0.z) && AtWall(g, x, z)) is (int, int) c) Crate(g, c.Item1, c.Item2, "laden");
    }

    /// <summary>Bäckerei: Verkaufstresen quer durch den Raum mit Glasvitrine, dahinter Brotregale an der Trennwand.</summary>
    private static void Bakery(Bau g, int F, int L, int R, int k1, int k2, int door)
    {
        int lo = Lo(g, F), hi = Hi(g, F);
        int kt = Math.Max(k1 + 2, k2 - 1);   // Tresenreihe
        int gap = (int)MathF.Floor(g.B.InnerDoor[0]) <= (lo + hi) / 2 ? lo + 1 : hi - 1;   // Durchgang auf der Seite der Innentür
        for (int u = lo + 1; u < hi; u++)
        {
            if (u == gap) continue;
            var (x, z) = Inward(g, F, u, kt);
            if (!Keeps(g)) continue;
            if (!Fixture(g, x, z, "tresen", BMat.Holz, Out(F))) continue;
            // Glasvitrine auf dem Tresen mit Backwaren
            var c = new Vector3(x + 0.5f, g.Yg + 1.0f, z + 0.5f);
            if (g.Intakt || g.R.Chance(0.4)) Prop(g, c + new Vector3(0, 0.2f, 0), new Vector3(0.8f, 0.4f, 0.8f) * new Vector3(AlongX(F) ? 1 : 0.6f, 1, AlongX(F) ? 0.6f : 1), "Vitrine", Mat.Glass);
            if (g.Intakt && g.R.Chance(0.5)) Prop(g, c + new Vector3(0.1f, 0.05f, 0.1f), new Vector3(0.25f, 0.08f, 0.15f), "Brot", Mat.Wood);
            if (u == (lo + hi) / 2) Register(g, x, z, !g.Intakt || g.R.Chance(0.5));
        }
        // Brotregale an der Trennwand hinter dem Tresen
        int bk = (F + 2) % 4;
        for (int u = lo + 1; u < hi; u++)
        {
            var (x, z) = Inward(g, F, u, k2);
            if (!Free(g, x, z) || !Keeps(g)) continue;
            if (Fixture(g, x, z, "rb_3", BMat.Holz, Out(bk), 2)) Goods(g, x, z, Out(bk), 2, new[] { Mat.Wood, Mat.Plaster });
        }
        // Stehtisch/Sitzecke am Schaufenster: kleiner Tisch mit zwei Stühlen
        var tc = Inward(g, F, door + (door - lo > hi - door ? -2 : 2), 2);
        if (Free(g, tc.x, tc.z) && g.State != PoiState.Ruine) { TableSet(g, new Vector2(tc.x + 0.5f, tc.z + 0.5f), AlongX(F), 2); g.Used.Add(tc); }
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => RoomAt(g, x, z) == RoomAt(g, tc.x, tc.z) && AtWall(g, x, z)) is (int, int) c2) Crate(g, c2.Item1, c2.Item2, "baeckerei");
    }

    /// <summary>Apotheke: Tresen (HV-Tisch) quer, dahinter hohe Regale an der Trennwand, Sichtwahl-Gondel im Kundenraum.</summary>
    private static void Pharmacy(Bau g, int F, int L, int R, int k1, int k2, int door)
    {
        int lo = Lo(g, F), hi = Hi(g, F);
        int kt = Math.Max(k1 + 2, k2 - 1);
        int gap = (int)MathF.Floor(g.B.InnerDoor[0]) <= (lo + hi) / 2 ? lo + 1 : hi - 1;
        int reg = 0;
        for (int u = lo + 2; u < hi - 1; u++)
        {
            if (Math.Abs(u - gap) <= 0) continue;
            var (x, z) = Inward(g, F, u, kt);
            if (!Keeps(g)) continue;
            if (Fixture(g, x, z, "tresen", BMat.Holz, Out(F)) && reg++ % 3 == 0) Register(g, x, z, !g.Intakt || g.R.Chance(0.6));
        }
        int bk = (F + 2) % 4;
        var meds = new[] { Mat.Plaster, Mat.Plaster, Mat.Facade, Mat.Carpet };
        for (int u = lo + 1; u < hi; u++)
        {
            var (x, z) = Inward(g, F, u, k2);
            if (!Free(g, x, z) || !Keeps(g)) continue;
            if (Fixture(g, x, z, "rb_3", BMat.Holz, Out(bk), 2)) Goods(g, x, z, Out(bk), 2, meds);
        }
        // Freiwahlregale an den Seitenwänden vor dem Tresen (1 m)
        foreach (int sd in new[] { L, R })
        {
            int a = Math.Min(DepthAt(g, F, k1 + 1), DepthAt(g, F, kt - 1)), e = Math.Max(DepthAt(g, F, k1 + 1), DepthAt(g, F, kt - 1));
            ShelfRow(g, sd, a, e, 1, "rb_3", BMat.Holz, meds);
        }
        // Wartestühle am Schaufenster
        var wc = Inward(g, F, door + (door - lo > hi - door ? -2 : 2), 1);
        if (Free(g, wc.x, wc.z) && !g.Ruine)
        {
            var face = -OutV(F);
            foreach (float s in new[] { -0.3f, 0.3f })
            {
                var at = new Vector2(wc.x + 0.5f, wc.z + 0.5f) + (AlongX(F) ? new Vector2(s, 0) : new Vector2(0, s));
                if (g.Intakt) foreach (var (pc, sz, m) in PoiFurniture.Chair(new Vector3(at.X, g.Yg, at.Y), face)) Prop(g, pc, sz, "Stuhl", m);
                else foreach (var (pc, sz, _) in PoiFurniture.FallenChair(new Vector3(at.X, g.Yg, at.Y))) Prop(g, pc, sz, "Stuhl", Mat.Wood);
            }
            g.Used.Add(wc);
        }
        // Arzneikisten hinter dem Tresen
        var behind = Inward(g, F, gap == lo + 1 ? hi - 1 : lo + 1, kt + 1 <= k2 - 1 ? kt + 1 : k2);
        Crate(g, behind.x, behind.z, "apotheke");
    }

    /// <summary>Hinterer Raum: Lager (Schwerlastregale, Paletten, Kisten), Backstube (Backofen aus Ziegel mit Schornstein, Arbeitsflächen,
    /// Mehlsäcke) oder Rezeptur (Arbeitsflächen, Aktenregal).</summary>
    private static void BackRoom(Bau g, int F, int L, int R, int k1, int k2, Art art)
    {
        int lo = Lo(g, F), hi = Hi(g, F), B = (F + 2) % 4;
        var room = RoomAt(g, Inward(g, F, (lo + hi) / 2, k1).x, Inward(g, F, (lo + hi) / 2, k1).z);
        bool InRoom(int x, int z) => RoomAt(g, x, z) == room;
        if (art == Art.Baeckerei)
        {
            // Backofen: Feuerraum (Kaminöffnung) an der Rückwand, darüber Ziegel und Schornstein durch Decke und Dach
            int ou = Enumerable.Range(lo + 2, Math.Max(1, hi - lo - 3)).FirstOrDefault(u => Free(g, Inward(g, B, u, 1).x, Inward(g, B, u, 1).z) && !NearOpening(g, B, u));
            if (ou > 0)
            {
                var (x, z) = Inward(g, B, ou, 1);
                PoiBlocks.Put(g.P, x, g.Yg, z, BShape.Kaminoeffnung, BMat.Ziegel, Yaw(new Vector3(0, 0, -1), Out(F)), PoiBlocks.Part.Insel);
                PoiBlocks.Put(g.P, x, g.Yg + 1, z, BShape.Block, BMat.Ziegel, 0, PoiBlocks.Part.Insel);
                g.Used.Add((x, z));
                Flue(g, x, z, g.Yg + 2);
                // Ofenseiten aus Ziegel
                foreach (int d in new[] { -1, 1 })
                {
                    var s = Inward(g, B, ou + d, 1);
                    if (Free(g, s.x, s.z)) { PoiBlocks.Put(g.P, s.x, g.Yg, s.z, BShape.Block, BMat.Ziegel, 0, PoiBlocks.Part.Insel); g.Used.Add(s); }
                }
            }
            for (int i = 0; i < 3; i++)
                if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) c)
                    Fixture(g, c.Item1, c.Item2, "arbeitsfl", BMat.Holz, WallDir(g, c.Item1, c.Item2));
            // Mehlsäcke
            if (!g.Ruine && FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z)) is (int, int) sc)
            {
                int n = g.Intakt ? 4 : 2;
                for (int i = 0; i < n; i++) Prop(g, new Vector3(sc.Item1 + 0.3f + (i % 2) * 0.4f, g.Yg + 0.15f + (i / 2) * 0.3f, sc.Item2 + 0.5f), new Vector3(0.38f, 0.28f, 0.6f), "Mehlsack", Mat.Plaster);
                g.Used.Add(sc);
            }
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) kc) Crate(g, kc.Item1, kc.Item2, "baeckerei");
            return;
        }
        // Lager / Rezeptur: Schwerlastregale an den Wänden, Paletten, Kisten
        int racks = art == Art.Apotheke ? 2 : 4;
        for (int i = 0; i < racks; i++)
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) c && Keeps(g))
            {
                var bk = WallDir(g, c.Item1, c.Item2);
                if (Fixture(g, c.Item1, c.Item2, art == Art.Apotheke ? "rb_3" : "sr_s", BMat.Stahl, bk, 2) && art == Art.Apotheke) Goods(g, c.Item1, c.Item2, bk, 2, new[] { Mat.Plaster, Mat.Carpet });
            }
        if (art == Art.Apotheke)
        {
            if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) c)
                Fixture(g, c.Item1, c.Item2, "arbeitsfl", BMat.Holz, WallDir(g, c.Item1, c.Item2));
        }
        else
            for (int i = 0; i < 2; i++)
                if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z)) is (int, int) c && Keeps(g))
                    Fixture(g, c.Item1, c.Item2, i == 0 ? "pal_s" : "kiste_s", BMat.Holz, (0, 1));
        if (FindCell(g, g.X0 + 1, g.Z0 + 1, g.X1 - 1, g.Z1 - 1, (x, z) => InRoom(x, z) && AtWall(g, x, z)) is (int, int) lc) Crate(g, lc.Item1, lc.Item2, "lager");
    }

    /// <summary>Richtung zur nächsten Wand (belegte Nachbarzelle) für die Rückseite eines Einbaus.</summary>
    internal static (int x, int z) WallDir(Bau g, int x, int z)
    {
        foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            if (x + d.Item1 <= g.X0 || x + d.Item1 >= g.X1 || z + d.Item2 <= g.Z0 || z + d.Item2 >= g.Z1) return d;
        foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            if (!Free(g, x + d.Item1, z + d.Item2)) return d;
        return (0, 1);
    }
}
