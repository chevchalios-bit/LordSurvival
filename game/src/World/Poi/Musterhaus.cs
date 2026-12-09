using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Musterhaus (Lord 8.12. 19:21: erst EIN Haus genau nach Vorstellung, danach alle anderen nach diesem Muster).
/// Leitbild 7 Days (nur intern, referenz/optik_7days ref_02 + ref_06 + lord_8-12): zweigeschossiges Holzhaus, Giebel zur Straße,
/// Veranda über die ganze Front, Ziegelsockel, Ziegelschornstein außen am hinteren Giebel, Grundstück mit Zaun, Weg, Garten.
/// Fester Entwurf (kein Zufall außer Streugut), Grundfläche 8 × 10 m, Tür vorn (+z). Nur Vorschau (LS_POI=Muster), Generator unberührt.
///
/// Erdgeschoss (lokal x 0–8, z 0–10, vorn z = 10): vorn links Küche/Essen (x 0–4, z 5–10), vorn rechts Flur mit Treppe (x 4–8, z 5–10),
/// hinten Wohnzimmer über die ganze Breite (z 0–5) mit Kamin am Giebel. Obergeschoss: vorn links Bad, vorn rechts Flur, hinten Schlafzimmer.
/// </summary>
internal static class Musterhaus
{
    public const int W = 8, D = 10;
    /// <summary>Gebäude, das in der Vorschau zum Musterhaus wird (sonst null: Generator unberührt).</summary>
    public static Building Target;

    /// <summary>Vorschau: ein vorhandenes Wohnhaus der Welt zum Musterhaus umbauen (Lage, Gelände, Grundstück bleiben).</summary>
    public static int OrigDoorSide = -1;
    /// <summary>Länge der Zufahrt vom Zaun bis zum Straßenrand (m), −1 = keine Straße in 12 m (S-Straße).</summary>
    public static float ZufahrtLaenge = -1, WegLaenge = -1;
    public static void Prepare(Building b)
    {
        b.Size = new Vector2(W, D);
        OrigDoorSide = b.DoorSide;   // S-Straße (Lord 9.12.): Haustür zur Straße; Generator-Seite merken
        b.DoorSide = 2; b.Porch = 2; b.AnnexSide = -1; b.GarageSide = -1;
        b.Storeys = 2; b.Enterable = true;
        b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>(); b.RoomKinds = Array.Empty<RoomKind>();
        b.Furniture.Clear(); b.Crates.Clear();
        b.Openings.Clear();
        var fp = b.Footprint;
        int X0 = (int)MathF.Round(fp.Position.X - 0.5f), Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        Vector2 C(int lx, int lz) => new(X0 + lx + 0.5f, Z0 + lz + 0.5f);
        b.Openings.Add(new Opening(C(6, D), new Vector2(0, 1), true));          // Haustür vorn rechts
        b.Openings.Add(new Opening(C(6, 0), new Vector2(0, -1), true));         // Gartentür hinten aus dem Wohnzimmer
        foreach (var (lx, lz, o) in GroundWindows) b.Openings.Add(new Opening(C(lx, lz), o, false));
        Target = b;
    }

    /// <summary>Platte ¼ m (q_r8_r8_r2 gekippt wie der Deckenstreifen, Lage StripRot): Oberkante bündig mit den Deckenstreifen.</summary>
    static BShape UpperFloor => (BShape)Blocks.Find("q_r8_r8_r2");
    const int StairMirror = 32;   // gespiegelt: Geländer zur offenen Flurseite (x 6), Vorschau geprüft
    static BShape StairRail => (BShape)Blocks.Find("trh_3_2");   // Lauf ohne eigenes Geländer; durchgehender Handlauf als Schrägteil (Deko "handlauf")

    static readonly (int x, int z, Vector2 o)[] GroundWindows =
    {
        (2, D, new(0, 1)),                       // Küche vorn zur Veranda
        (0, 7, new(-1, 0)), (0, 2, new(-1, 0)),  // Küche, Wohnzimmer links
        (W, 2, new(1, 0)),                       // Wohnzimmer (Flurwand rechts ohne Fenster: dort läuft die Treppe, Bau/Welt R59)
        (2, 0, new(0, -1)),                      // Wohnzimmer hinten
    };
    static readonly (int x, int z)[] UpperWindows = { (2, D), (6, D), (0, 7), (0, 2), (W, 2), (W, 7), (2, 0), (6, 0) };

    public static void Design(WorldGen w, Building b, Plan p, Rng r)
    {
        p.OwnState = true;
        p.Door = true;
        int Y = p.Yg, Up = p.Yg + StoreyCells, Roof = p.Yg + 2 * StoreyCells;
        (int, int) L(int lx, int lz) => (p.X0 + lx, p.Z0 + lz);
        void Set(int lx, int y, int lz, BShape s, BMat m, int rot, Part part) { var (x, z) = L(lx, lz); Put(p, x, y, z, s, m, rot, part); }

        // Sockel und Böden: Ziegelsockel, innen Holzdielen
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, PlinthMat, BMat.Holz);
        // Dielen bis an die Wand: der Sockel unter den Außenwänden steht innen 0,4 m vor, darüber ein Dielenstreifen
        {
            float y = p.Yg + 0.012f, ix0 = p.X0 + 0.6f, ix1 = p.X1 + 0.4f, iz0 = p.Z0 + 0.6f, iz1 = p.Z1 + 0.4f;
            foreach (var (c, sz) in new[] {
                (new Vector3(ix0 + 0.2f, y, (iz0 + iz1) / 2), new Vector3(0.4f, 0.024f, iz1 - iz0)), (new Vector3(ix1 - 0.2f, y, (iz0 + iz1) / 2), new Vector3(0.4f, 0.024f, iz1 - iz0)),
                (new Vector3((ix0 + ix1) / 2, y, iz0 + 0.2f), new Vector3(ix1 - ix0 - 0.8f, 0.024f, 0.4f)), (new Vector3((ix0 + ix1) / 2, y, iz1 - 0.2f), new Vector3(ix1 - ix0 - 0.8f, 0.024f, 0.4f)) })
                p.Litter.Add((c, sz, "Dielenrand", Mat.Wood));
        }

        // Obergeschoss: Bodenrand an den Außenwänden bündig schließen (Bau/Welt R59b „Bodenstufe an der Fensterwand“: zwischen Wand und erster
        // Bodenplatte lag ein ~0,2 m tieferer Streifen). Dielenkasten mit Kollision bis Oberkante Boden, 0,6–1,0 m in der Wandzelle.
        {
            float top = p.Yg + StoreyCells + 0.25f, h = 0.25f, yc = top - h / 2, ix0 = p.X0 + 0.6f, ix1 = p.X1 + 0.4f, iz0 = p.Z0 + 0.6f, iz1 = p.Z1 + 0.4f;
            foreach (var (c, sz) in new[] {
                (new Vector3(ix0 + 0.2f, yc, (iz0 + iz1) / 2), new Vector3(0.4f, h, iz1 - iz0)), (new Vector3(ix1 - 0.2f, yc, (iz0 + iz1) / 2), new Vector3(0.4f, h, iz1 - iz0)),
                (new Vector3((ix0 + ix1) / 2, yc, iz0 + 0.2f), new Vector3(ix1 - ix0 - 0.8f, h, 0.4f)), (new Vector3((ix0 + ix1) / 2, yc, iz1 - 0.2f), new Vector3(ix1 - ix0 - 0.8f, h, 0.4f)) })
                p.Props.Add((c, sz, "Dielenrand", Mat.Wood));
        }

        // Außenwände beider Geschosse, Holz (verwitterte Bretter); Fenster 1 × 1 über 1 m Brüstung, Türen 1 × 2
        var doors = b.Openings.Where(o => o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winG = b.Openings.Where(o => !o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winU = UpperWindows.Select(t => L(t.x, t.z)).ToHashSet();
        OuterWalls(p, Y, BMat.HolzGestrichen, doors, winG);   // gestrichene Stülpschalung (TA 90bd3466, ref_02/ref_06)
        OuterWalls(p, Up, BMat.HolzGestrichen, new HashSet<(int, int)>(), winU);
        Trim(p, doors);

        // Geschossdecke (Holzbalkendecke), Treppenloch über dem Treppenlauf
        var stairHole = new HashSet<(int, int)> { L(7, 7), L(7, 8), L(7, 9) };
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!stairHole.Contains((x, z))) Put(p, x, Up, z, UpperFloor, BMat.Holz, StripRot(0), Part.Decke);   // ¼ m wie die Deckenstreifen an den Wänden: kein Absatz (Bau/Welt R59)
        LandBau.EdgeStrips(p, Up, BMat.Holz);

        // Innenwände Erdgeschoss: z = 5 quer (Türen x 2 Küche→Wohnen, x 6 Flur→Wohnen), x = 4 längs vorn (Tür z 6 Küche↔Flur)
        InnerLine(p, Y, true, 5, 1, W - 1, new[] { 2, 6 }, BMat.Tapete);
        InnerLine(p, Y, false, 4, 6, D - 1, new[] { 6 }, BMat.Vertaefelung);
        // Obergeschoss: z = 5 quer (Tür x 6 Flur→Schlafzimmer), x = 4 längs vorn (Tür z 6 Flur→Bad)
        InnerLine(p, Up, true, 5, 1, W - 1, new[] { 6 }, BMat.Tapete);
        InnerLine(p, Up, false, 4, 6, D - 1, new[] { 6 }, BMat.Tapete);
        // Unter Innenwänden und Türen im OG lag kein Boden (Innenwand ersetzt die Bodenplatte der Zelle): Spalt 0,375 m je Seite = „Bodenstufe“
        // (Bau/Welt R59b). Bodenplatte als Zusatzteil in diese Zellen.
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!stairHole.Contains((x, z)) && (!p.Cells.TryGetValue((x, Up, z), out var uc) || uc.Shape != UpperFloor))
                    p.Extra.Add(((x, Up, z), new Cell(UpperFloor, BMat.Holz, StripRot(0), Part.Decke)));
        foreach (var (lx, lz, y, alongX) in new[] { (2, 5, Y, true), (6, 5, Y, true), (4, 6, Y, false), (6, 5, Up, true), (4, 6, Up, false) })
        {
            var (x, z) = L(lx, lz);
            p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), alongX ? new Vector2(0, 1) : new Vector2(1, 0), y, true));
        }

        // Treppe im Flur an der rechten Wand: steigt von vorn (z 9) nach hinten (z 7), oben Austritt bei z 6; darunter massiv
        for (int k = 0; k < 3; k++)
        {
            int lz = 9 - k;
            // Ober-QS R1b P1: Lauf mit Geländer zur offenen Flurseite, darunter geschlossen (vertäfelter Treppenverschlag bis zum Boden)
            Set(7, Y + k, lz, StairRail, BMat.Holz, RiseRot(0, -1) | StairMirror, Part.Stuetze);
            for (int y = Y; y < Y + k; y++) Set(7, y, lz, BShape.Block, BMat.Holz, 0, Part.Wand);   // Verschlag im Material des Laufs (Bild-QS R1c: keine Materialgrenze)
        }
        // Geländer oben am Treppenloch (Flurseite x 6)
        // Brüstung am Treppenloch: ganze offene Seite (Flur, x 6) über z 7–9; Austritt ist die Seite z 6
        // Brüstung als Teile (Bild-QS/Ober-QS R1d): steht auf dem Boden an der Lochkante x 7 (−5 cm), z 7 … Wand, Handlauf 1,0 m, Stäbe alle 12 cm, Fußleiste
        {
            var (bx, bz) = L(7, 7);
            float fy = Up + 0.25f, x = bx - 0.06f, z0 = bz + 0.02f, z1 = bz + 3.35f;
            foreach (float pz in new[] { z0 + 0.04f, (z0 + z1) / 2, z1 - 0.04f }) p.Props.Add((new Vector3(x, fy + 0.5f, pz), new Vector3(0.08f, 1.0f, 0.08f), "Bruestung", Mat.Wood));
            p.Props.Add((new Vector3(x, fy + 0.975f, (z0 + z1) / 2), new Vector3(0.09f, 0.05f, z1 - z0), "Bruestung", Mat.Wood));
            p.Props.Add((new Vector3(x, fy + 0.06f, (z0 + z1) / 2), new Vector3(0.06f, 0.08f, z1 - z0), "Bruestung", Mat.Wood));
            for (float pz = z0 + 0.16f; pz < z1 - 0.1f; pz += 0.12f) p.Litter.Add((new Vector3(x, fy + 0.5f, pz), new Vector3(0.025f, 0.9f, 0.025f), "Bruestung", Mat.Wood));
        }
        // Stirnbohle an der Lochkante (Bild-QS R1d): geschlossene Blende unter der Bodenkante, Brüstungsstäbe enden darauf
        { var (bx, bz) = L(7, 7); p.Props.Add((new Vector3(bx - 0.02f, Up + 0.25f - 0.2f, bz + 1.5f), new Vector3(0.04f, 0.4f, 3.0f), "Stirnbohle", Mat.Wood)); }
        // Durchgehender Handlauf über dem Lauf (Ober-QS R1c P1: 0,9–1,0 m über den Stufenkanten, Antritt bis oben) mit Stäben, an der Flurseite
        {
            var (hx, hz) = L(7, 10);
            p.Deko.Add((new Vector3(hx + 0.06f, Y, hz), new Vector2(0, -1), "handlauf:3:3"));
            p.Deko.Add((new Vector3(hx - 0.02f, Y, hz), new Vector2(0, -1), "handlauf:3:3:wange:nur"));
        }

        // Satteldach, First längs (z), Giebel zur Straße und nach hinten; Dachboden mit Giebelfenster vorn
        var keep = (p.X0, p.Z0, p.X1, p.Z1);
        var mats = (BMat.HolzGestrichen, BMat.HolzGestrichen, BMat.Putz, BMat.Holz, BMat.Schindel, PlinthMat, BMat.Holz);   // Dach Bitumenschindeln
        GableRoof(p, Roof, mats, false);
        var gw = L(4, D);
        if (p.Cells.TryGetValue((gw.Item1, Roof + 1, gw.Item2), out var gc) && gc.Part == Part.Giebel)
            p.Cells[(gw.Item1, Roof + 1, gw.Item2)] = new Cell(WindowFrame, BMat.Holz, 0, Part.Fenster);

        // Schornsteinkasten außen am hinteren Giebel (Leitbild: gemauerter Kamin an der Giebelwand), 2 × 1 Zellen, über den First
        int ridge = Roof + W / 2;
        foreach (int lx in new[] { 3, 4 })
        {
            var (x, z) = L(lx, -1);
            for (int y = Y - 1; y <= ridge + 1; y++) Put(p, x, y, z, y > ridge - 1 && lx == 4 ? BShape.Schornstein : BShape.Block, PlinthMat, 0, Part.Wand);
            p.Ground.Add((x, Y - 1, z));
        }
        { var (x, z) = L(4, -1); Put(p, x, ridge + 2, z, BShape.Platte, BMat.Beton, 0, Part.Dach); }
        // Herdkamin (Lord 9.12. S-Feuerstelle, Maßstab M-46): Feuer ist ein 1-m-Block. Brennzelle = Schornsteinzelle L(4,−1) auf Fußbodenhöhe,
        // ganz frei (keine Kollision), Boden = Ziegelblock darunter; Öffnung 1 × 1 durch die Giebelwand L(4,0); Wangen L(3,−1) und L(5,−1),
        // Rückwand L(4,−2), Sturz = Schornstein darüber. Mantel, Sturzband und Sims innen als Teile vor der Wand.
        {
            var (fx, fz) = L(4, -1); p.Cells.Remove((fx, Y, fz));
            var (ox, oz) = L(4, 0); p.Cells.Remove((ox, Y, oz));
            foreach (var (lx, lz, top) in new[] { (5, -1, Y + 1), (4, -2, Y + 1) })
            {
                var (x, z) = L(lx, lz);
                for (int y = Y - 1; y <= top; y++) Put(p, x, y, z, BShape.Block, PlinthMat, 0, Part.Wand);
                p.Ground.Add((x, Y - 1, z));
            }
        }

        // Veranda über die ganze Front mit Pultdach, Holzpfosten, Geländer, Stufen vor der Tür
        int porch = FrontPorch(w, b, p);
        DoorSteps(w, b, p, BMat.Holz, PlinthMat, porch);
        // Gartentür hinten: zwei Holzstufen
        { var (x, z) = L(6, 0); StepsAt(w, p, (x, z), (0, -1), BMat.Holz, 0, PlinthMat); p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), new Vector2(0, -1), Y, false)); }

        Einrichtung(b, p, r);
        Grundstueck(w, b, p);
    }

    // ------------------------------------------------------------------ Einrichtung (S13–S18)

    /// <summary>Möbel aus PoiFurniture-Teilen (bis die Modelle des Asset-Verteilers kommen) mit Rückseite zur Wand back.</summary>
    static void Furn(Plan p, string name, Rect2 r, float h, Vector2 back, float floor, string label = null)
    {
        // Ersatz-Innenraum, dessen nächste Seite back ist (PoiFurniture sucht die Rückwand selbst)
        var fake = back.X < 0 ? new Rect2(r.Position.X - 0.01f, r.Position.Y - 9, 30, 30) : back.X > 0 ? new Rect2(r.End.X + 0.01f - 30, r.Position.Y - 9, 30, 30)
                 : back.Y < 0 ? new Rect2(r.Position.X - 9, r.Position.Y - 0.01f, 30, 30) : new Rect2(r.Position.X - 9, r.End.Y + 0.01f - 30, 30, 30);
        foreach (var (c, sz, m) in PoiFurniture.Parts(new Furniture(r, h, name), fake, floor, true)) p.Props.Add((c, sz, label ?? name, m));
    }

    static void Einrichtung(Building b, Plan p, Rng r)
    {
        float X0 = p.X0, Z0 = p.Z0, fl = p.Yg, fu = p.Yg + StoreyCells + 0.25f;
        Rect2 R(float x0, float z0, float x1, float z1) => new(X0 + x0, Z0 + z0, x1 - x0, z1 - z0);
        void Prop(float x, float y, float z, Vector3 sz, string name, Mat m) => p.Props.Add((new Vector3(X0 + x, y + sz.Y / 2, Z0 + z), sz, name, m));
        void Lit(float x, float y, float z, Vector3 sz, string name, Mat m) => p.Litter.Add((new Vector3(X0 + x, y + sz.Y / 2, Z0 + z), sz, name, m));
        var N = new Vector2(0, -1); var S = new Vector2(0, 1); var Wd = new Vector2(-1, 0); var E = new Vector2(1, 0);
        // Echte Möbelmodelle (Asset-Thread, game/assets/moebel_muster/), sonst Kasten aus Teilen; front = Blickrichtung der Vorderseite
        bool M(string file, float x, float y, float z, Vector2 front)
        {
            if (!ResourceLoader.Exists($"res://assets/moebel_muster/{file}.glb")) return false;
            p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), front, "m:" + file));
            return true;
        }
        void Haenge(float x, float ceil, float z)
        {
            if (M("haengeleuchte", x, ceil, z, S)) return;
            Prop(x, ceil - 0.65f, z, new Vector3(0.42f, 0.22f, 0.42f), "Lampe", Mat.Steel); Lit(x, ceil - 0.43f, z, new Vector3(0.02f, 0.43f, 0.02f), "Lampenkabel", Mat.Steel);
        }

        // Wohnzimmer (hinten, x 0.65–8.35, z 0.65–5.4): Kamin am Giebel, Sofa davor, Sessel, Couchtisch, Teppich, Regal, Bilder, Pflanzen, Lampen
        // Herdkamin: Brennzelle in der Schornsteinzelle (Design), innen Ziegelmantel 3 Zellen breit um die 1-m-Öffnung (x 4–5), Sims auf 1,2 m,
        // Herdplatte ohne Kollision davor. Sitzgruppe davor: Sofa mit Blick zum Kamin, Couchtisch dazwischen, Sessel an der Westwand.
        Prop(3.8f, fl, 0.76f, new Vector3(0.4f, 1.0f, 0.27f), "Kaminmantel", Mat.Brick);
        Prop(5.2f, fl, 0.76f, new Vector3(0.4f, 1.0f, 0.27f), "Kaminmantel", Mat.Brick);
        Prop(4.5f, fl + 1.0f, 0.76f, new Vector3(1.8f, 0.2f, 0.27f), "Kaminsturz", Mat.Brick);
        Prop(4.5f, fl + 1.2f, 0.79f, new Vector3(2.0f, 0.06f, 0.33f), "Kaminsims", Mat.Wood);
        Lit(4.5f, fl, 0.95f, new Vector3(1.8f, 0.03f, 0.6f), "Herdplatte", Mat.Concrete);
        // Ober-QS R1f P1: in der Wandöffnung (Zelle L(4,0), z 0–0,625) sah man die Stirnseiten der Holzwand; Laibung und Sturzunterseite in Ziegel
        Prop(4.015f, fl, 0.3125f, new Vector3(0.03f, 1.0f, 0.625f), "Kaminlaibung", Mat.Brick);
        Prop(4.985f, fl, 0.3125f, new Vector3(0.03f, 1.0f, 0.625f), "Kaminlaibung", Mat.Brick);
        Prop(4.5f, fl + 0.97f, 0.3125f, new Vector3(1.0f, 0.03f, 0.625f), "Kaminlaibung", Mat.Brick);
        // Ober-QS/Bild-QS R1f P1 (Hohlraumregel): gebrauchter Herdkamin – Ruß an Rückwand, Wangen und Decke der Brennzelle (oben dichter), Asche und Glutreste
        // am Boden. Ohne Kollision (Litter), die Brennzelle bleibt frei.
        void Farbe(float x, float y, float z, float r0, float g0, float b0, float rough, float sx, float sy, float sz, float yaw = 0, string art = "beton", string form = "", float kipp = 0)
            => p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), new Vector2(MathF.Sin(yaw), MathF.Cos(yaw)), FormattableString.Invariant($"farbe:{r0:0.000}:{g0:0.000}:{b0:0.000}:{rough:0.00}:{sx:0.000}:{sy:0.000}:{sz:0.000}:{art}:{form}:{kipp:0.0}")));
        // Ruß neutral dunkelgrau (sRGB 0,28 ≈ lin 0,065): Rückwand ganz, Wangen und Decke, Boden; Sturzunterseite in der Öffnung
        Farbe(4.5f, fl + 0.5f, -0.988f, 0.30f, 0.34f, 0.44f, 1f, 0.98f, 0.99f, 0.01f, 0, "ziegel");
        Farbe(4.012f, fl + 0.5f, -0.5f, 0.32f, 0.36f, 0.46f, 1f, 0.01f, 0.99f, 0.98f, 0, "ziegel");
        Farbe(4.988f, fl + 0.5f, -0.5f, 0.32f, 0.36f, 0.46f, 1f, 0.01f, 0.99f, 0.98f, 0, "ziegel");
        Farbe(4.5f, fl + 0.993f, -0.35f, 0.30f, 0.34f, 0.44f, 1f, 0.98f, 0.01f, 1.3f, 0, "ziegel");
        // Boden der Brennzelle und der Öffnung bis zur Vorderkante: Ruß mit Aschestaub (körnig, kein sauberer Ziegel)
        Farbe(4.5f, fl + 0.006f, -0.19f, 0.30f, 0.28f, 0.255f, 1f, 0.97f, 0.01f, 1.6f, 0, "koernig");
        // Asche: viele flache, ineinanderlaufende Kuppen (warmgrau, körnig); Holzkohle: kantige Einzelbrocken und zwei halb verbrannte
        // Scheitreste schräg in der Asche (Bild-QS R1h: keine Platten, kein Balken)
        var ar = new Rng(0xA5C4E);
        for (int i = 0; i < 11; i++)
        {
            float ax = 4.18f + (float)ar.Next() * 0.64f, az = -0.82f + (float)ar.Next() * 0.62f, sx = 0.14f + (float)ar.Next() * 0.22f;
            Farbe(ax, fl + 0.004f, az, 0.33f, 0.30f, 0.26f, 1f, sx, 0.06f + (float)ar.Next() * 0.07f, sx * (0.6f + (float)ar.Next() * 0.5f), (float)ar.Next() * 6.28f, "koernig", "haufen");
        }
        for (int i = 0; i < 9; i++)
        {
            float cx = 4.25f + (float)ar.Next() * 0.5f, cz = -0.75f + (float)ar.Next() * 0.45f, g = 0.05f + (float)ar.Next() * 0.05f;
            Farbe(cx, fl + 0.03f + g * 0.3f, cz, 0.13f, 0.125f, 0.12f, 0.9f, g * 1.4f, g * 0.8f, g, (float)ar.Next() * 6.28f, "koernig", "brocken", (float)ar.Next() * 40f - 20f);
        }
        Farbe(4.45f, fl + 0.06f, -0.5f, 0.15f, 0.14f, 0.13f, 0.9f, 0.34f, 0.075f, 0.07f, 0.5f, "koernig", "scheit", 6f);
        Farbe(4.6f, fl + 0.05f, -0.62f, 0.15f, 0.14f, 0.13f, 0.9f, 0.24f, 0.06f, 0.055f, -0.9f, "koernig", "scheit", -4f);
        Furn(p, "Sofa", R(3.4f, 3.6f, 5.6f, 4.5f), 0.85f, S, fl);
        Furn(p, "Sofa", R(0.65f, 1.8f, 1.55f, 2.7f), 0.85f, Wd, fl, "Sessel");
        if (!M("couchtisch_1", 4.5f, fl, 2.5f, S)) Furn(p, "Tisch", R(3.9f, 2.2f, 5.1f, 2.8f), 0.45f, S, fl, "Couchtisch");
        Lit(4.5f, fl, 2.6f, new Vector3(3.0f, 0.02f, 2.0f), "Teppich", Mat.Carpet);
        Furn(p, "Regal", R(7.95f, 0.65f, 8.37f, 1.9f), 1.9f, E, fl);   // Ostwand vor dem Fenster (z 2–3) frei
        Lit(8.1f, fl + 1.02f, 1.0f, new Vector3(0.3f, 0.2f, 0.25f), "Ablage", Mat.Wood);
        Lit(8.1f, fl + 1.47f, 1.5f, new Vector3(0.3f, 0.2f, 0.25f), "Ablage", Mat.Wood);
        Prop(0.75f, fl + 1.5f, 3.8f, new Vector3(0.03f, 0.5f, 0.6f), "Bilderrahmen", Mat.Wood);
        Prop(6.5f, fl + 1.5f, 5.3f, new Vector3(0.6f, 0.5f, 0.03f), "Bilderrahmen", Mat.Wood);
        Lit(1.1f, fl, 4.9f, new Vector3(0.5f, 0.8f, 0.5f), "Topfpflanze", Mat.Wood);
        Lit(7.6f, fl, 4.9f, new Vector3(0.5f, 0.8f, 0.5f), "Topfpflanze", Mat.Wood);
        if (!M("stehlampe_holz", 1.2f, fl, 1.2f, new Vector2(0.7f, 0.7f))) Prop(1.2f, fl, 1.2f, new Vector3(0.35f, 1.6f, 0.35f), "Lampe", Mat.Wood);
        Lit(4.1f, fl + 0.45f, 2.5f, new Vector3(0.25f, 0.2f, 0.2f), "Ablage", Mat.Wood);
        Lit(2.4f, fl, 2.0f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        // Wohnzimmerkram: Kiste, Dosen, Flasche, Bretter an der Wand, zweites Bild, Zeitungen
        Lit(6.9f, fl, 4.6f, new Vector3(0.6f, 0.4f, 0.45f), "Kiste", Mat.Wood);
        Lit(5.4f, fl, 3.1f, new Vector3(0.07f, 0.12f, 0.07f), "Dose", Mat.Steel);
        Lit(5.0f, fl + 1.26f, 0.8f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Lit(0.85f, fl, 4.3f, new Vector3(0.8f, 1.9f, 0.08f), "Bretter", Mat.Wood);
        Prop(0.68f, fl + 1.5f, 2.0f, new Vector3(0.03f, 0.4f, 0.5f), "Bilderrahmen", Mat.Wood);
        Lit(6.2f, fl, 1.6f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        Lit(8.1f, fl + 0.57f, 1.3f, new Vector3(0.3f, 0.2f, 0.25f), "Ablage", Mat.Wood);
        // Schreibecke an der Ostwand: Tisch, Stuhl, Bürolampe (Ober-QS: Bürolampe nur auf Schreibtisch im Wohn-/Arbeitszimmer)
        Furn(p, "Tisch", R(7.65f, 3.2f, 8.35f, 4.4f), 0.75f, E, fl, "Schreibtisch");
        foreach (var (c, sz, m) in PoiFurniture.Chair(new Vector3(X0 + 7.2f, fl, Z0 + 3.8f), new Vector2(1f, 0.15f).Normalized())) p.Props.Add((c, sz, "Stuhl", m));
        M("tischlampe_buero", 8.05f, fl + 0.75f, 3.5f, new Vector2(-1f, 0.3f).Normalized());
        Lit(7.95f, fl + 0.75f, 4.0f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);

        // Küche/Essen (vorn links, x 0.65–4.4, z 5.6–9.65): Zeile an der linken Wand, Oberschränke, Herd, Esstisch mit Stühlen
        // Küche (x 0,625–4,375, z 5,625–10,375), Lord 9.12. S-Stellung: Kühlschrank in der Ecke an der Westwand, Zeile mit Spüle unter dem Fenster (z 7–8),
        // Oberschrank nur zwischen Kühlschrank und Fenster, Herd in der vorderen Ecke; Esstisch mit Stühlen frei in der Raummitte (Laufweg ≥ 0,8 m)
        Prop(0.95f, fl, 5.975f, new Vector3(0.65f, 1.75f, 0.7f), "Kuehlschrank", Mat.Plaster);
        Furn(p, "Küchenzeile", R(0.63f, 6.35f, 1.25f, 9.75f), 0.9f, Wd, fl);
        Furn(p, "Schrank", R(0.63f, 6.35f, 0.98f, 6.97f), 0.7f, Wd, fl + 1.45f, "Oberschrank");
        if (!M("ofen_alt_1", 0.95f, fl, 10.07f, E)) Prop(0.95f, fl, 10.07f, new Vector3(0.6f, 0.85f, 0.6f), "Herd", Mat.Steel);
        Furn(p, "Tisch", R(2.1f, 6.8f, 3.5f, 7.7f), 0.75f, S, fl, "Esstisch");   // Laufweg Zeile–Tisch 0,85 m, Tisch–Küchentür 0,88 m
        foreach (var (cx, cz, fx, fz) in new[] { (2.45f, 6.4f, 0f, 1f), (3.15f, 6.4f, 0f, 1f), (2.8f, 8.15f, 0f, -1f) })
            if (!M(cz < 7 ? "stuhl_holz_alt" : "stuhl_holz_weiss", cx, fl, cz, new Vector2(fx, fz)))
                foreach (var (c, sz, m) in PoiFurniture.Chair(new Vector3(X0 + cx, fl, Z0 + cz), new Vector2(fx, fz))) p.Props.Add((c, sz, "Stuhl", m));
        foreach (var (c, sz, m) in PoiFurniture.FallenChair(new Vector3(X0 + 2.0f, fl, Z0 + 9.0f))) p.Props.Add((c, sz, "Stuhl", m));
        // Tellerregal (Verteiler: Rückseite −Z an der Wand, Unterkante 1,2–1,5 m): Innenwand zum Flur, Ecke an der Front, Unterkante 1,45 m
        M("tellerregal", 4.335f, fl + 1.45f, 9.0f, new Vector2(-1f, 0f));
        Lit(2.6f, fl + 0.75f, 7.2f, new Vector3(0.25f, 0.05f, 0.25f), "Ablage", Mat.Wood);
        Lit(3.2f, fl + 0.75f, 7.3f, new Vector3(0.25f, 0.05f, 0.25f), "Ablage", Mat.Wood);
        Lit(0.95f, fl + 0.9f, 6.4f, new Vector3(0.25f, 0.15f, 0.25f), "Ablage", Mat.Wood);
        Lit(2.0f, fl, 9.0f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        Lit(3.0f, fl, 8.8f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Haenge(2.9f, fl + 3.0f, 7.25f);
        // Küchenkram (Bild-QS R1: Flächen leer): Dosen auf der Zeile, Flaschen auf dem Tisch, Müll, Eimer, Bild, Teppich unterm Tisch
        Lit(0.9f, fl + 0.9f, 7.6f, new Vector3(0.07f, 0.12f, 0.07f), "Dose", Mat.Steel);
        Lit(1.0f, fl + 0.9f, 8.3f, new Vector3(0.07f, 0.12f, 0.07f), "Dose", Mat.Steel);
        Lit(0.9f, fl + 0.9f, 6.0f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Lit(2.4f, fl + 0.75f, 7.5f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Lit(3.8f, fl, 9.2f, new Vector3(0.5f, 0.45f, 0.45f), "Muellsack", Mat.Carpet);
        Lit(1.6f, fl, 9.35f, new Vector3(0.3f, 0.34f, 0.3f), "Eimer", Mat.Steel);
        Lit(2.8f, fl, 6.2f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        Lit(2.9f, fl, 7.25f, new Vector3(2.0f, 0.02f, 1.5f), "Teppich", Mat.Carpet);
        Prop(3.0f, fl + 1.5f, 5.63f, new Vector3(0.5f, 0.4f, 0.03f), "Bilderrahmen", Mat.Wood);

        // zwei Erdgeschossfenster von außen vernagelt (S: bewohnt-verlassen, ref_02)
        Lit(0.35f, fl + 1.0f, 7.5f, new Vector3(0.03f, 1.0f, 1.1f), "Brett vernagelt", Mat.Wood);
        Lit(W + 0.64f, fl + 1.0f, 2.5f, new Vector3(0.03f, 1.0f, 1.1f), "Brett vernagelt", Mat.Wood);
        // Flur (vorn rechts): Kommode, Bild, kleiner Teppich, Garderobe
        if (!M("kommode_1", 4.855f, fl, 7.45f, E)) Furn(p, "Kommode", R(4.6f, 6.9f, 5.05f, 8.0f), 0.85f, Wd, fl);
        Lit(4.85f, fl + 0.85f, 7.2f, new Vector3(0.3f, 0.3f, 0.3f), "Laterne", Mat.Steel);
        Prop(4.45f, fl + 1.5f, 7.5f, new Vector3(0.03f, 0.5f, 0.4f), "Bilderrahmen", Mat.Wood);
        Lit(6.0f, fl, 8.6f, new Vector3(1.0f, 0.02f, 1.6f), "Teppich", Mat.Carpet);
        Lit(5.0f, fl, 9.4f, new Vector3(0.3f, 0.34f, 0.3f), "Eimer", Mat.Steel);
        Lit(6.4f, fl, 6.3f, new Vector3(0.5f, 0.45f, 0.45f), "Muellsack", Mat.Carpet);
        Lit(5.6f, fl, 7.6f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);

        // Obergeschoss Schlafzimmer (hinten): Bett am Giebel, Nachttische, Schrank, Teppich, Bilder, Kleidung am Boden
        // Lord 9.12. S-Stellung: Bett mit Kopfende an der Giebelwand zwischen den Fenstern, Nachttische beidseits, Kleiderschrank an der Innenwand
        // (nicht vor dem Ostfenster z 2–3), Kommode an der Westwand, Truhe am Bettende; Tür x 6–7 frei
        Furn(p, "Bett", R(3.2f, 0.65f, 4.6f, 2.65f), 0.5f, N, fu);
        Furn(p, "Kommode", R(2.7f, 0.65f, 3.15f, 1.05f), 0.55f, N, fu, "Nachttisch");
        // Tischlampe: Modell 0,20 m wirkt wie Spielzeug (Verteiler 8.12.), größere folgt
        Furn(p, "Kommode", R(4.65f, 0.65f, 5.1f, 1.05f), 0.55f, N, fu, "Nachttisch");
        Lit(2.92f, fu + 0.55f, 0.85f, new Vector3(0.3f, 0.3f, 0.3f), "Laterne", Mat.Steel);
        if (!M("schrank_gross", 1.85f, fu, 5.075f, N)) Furn(p, "Schrank", R(1.0f, 4.75f, 2.7f, 5.37f), 2.0f, S, fu);
        if (!M("kommode_1", 0.855f, fu, 3.65f, E)) Furn(p, "Kommode", R(0.63f, 3.0f, 1.15f, 4.3f), 0.9f, Wd, fu);
        Lit(3.9f, fu, 3.3f, new Vector3(2.4f, 0.02f, 1.6f), "Teppich", Mat.Carpet);
        Prop(3.9f, fu + 1.6f, 0.68f, new Vector3(0.6f, 0.5f, 0.03f), "Bilderrahmen", Mat.Wood);
        Lit(5.6f, fu, 2.2f, new Vector3(0.5f, 0.04f, 0.4f), "Lumpen", Mat.Carpet);
        Lit(6.2f, fu, 3.1f, new Vector3(0.6f, 0.4f, 0.45f), "Kiste", Mat.Wood);
        // Schlafzimmerkram: Ablage auf der Kommode, Kleidung, zweites Bild, Flasche, Läufer am Bett
        Lit(0.86f, fu + 1.03f, 3.4f, new Vector3(0.3f, 0.2f, 0.25f), "Ablage", Mat.Wood);
        Lit(1.8f, fu, 2.6f, new Vector3(0.5f, 0.04f, 0.4f), "Lumpen", Mat.Carpet);
        Lit(5.0f, fu, 4.2f, new Vector3(0.5f, 0.04f, 0.4f), "Lumpen", Mat.Carpet);
        Prop(0.68f, fu + 1.5f, 1.6f, new Vector3(0.03f, 0.4f, 0.5f), "Bilderrahmen", Mat.Wood);
        Lit(4.87f, fu + 0.55f, 0.85f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Lit(6.8f, fu, 1.4f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        Haenge(3.9f, fu + 2.75f, 2.5f);

        // Bad (vorn links oben): Wanne, WC, Waschtisch, Spiegel
        // Bad (x 0,625–4,375, z 5,625–10,375): Wanne in der vorderen Ecke, WC an der Innenwand z 5, Spiegel an der Westwand
        Prop(1.5f, fu, 9.99f, new Vector3(1.7f, 0.55f, 0.75f), "Badewanne", Mat.Plaster);
        Prop(2.6f, fu, 5.93f, new Vector3(0.4f, 0.45f, 0.6f), "WC", Mat.Plaster);
        // Waschtisch: Platzhalter-Kasten entfernt (Bau/Welt R59b „Bodenstufe“); Becken kommt vom Unreal-Thread
        Prop(0.68f, fu + 1.5f, 6.25f, new Vector3(0.03f, 0.6f, 0.5f), "Spiegel", Mat.Glass);
        Haenge(2.4f, fu + 2.75f, 7.5f);
        Lit(2.8f, fu, 7.9f, new Vector3(0.3f, 0.34f, 0.3f), "Eimer", Mat.Steel);
        Lit(1.6f, fu, 8.2f, new Vector3(1.0f, 0.02f, 0.6f), "Teppich", Mat.Carpet);
        Lit(3.4f, fu, 8.6f, new Vector3(0.5f, 0.04f, 0.4f), "Lumpen", Mat.Carpet);

        // Flur oben: Lampe; Schläfer (R28)
        Haenge(5.5f, fu + 2.75f, 7.8f);
        Lit(5.2f, fu, 8.6f, new Vector3(0.8f, 0.02f, 1.8f), "Teppich", Mat.Carpet);
        Prop(4.63f, fu + 1.5f, 8.0f, new Vector3(0.03f, 0.5f, 0.4f), "Bilderrahmen", Mat.Wood);
        Lit(5.0f, fu, 6.2f, new Vector3(0.6f, 0.4f, 0.45f), "Kiste", Mat.Wood);
        p.Sleepers.Add((new Vector3(X0 + 6.0f, fl, Z0 + 3.0f), ""));
        p.Sleepers.Add((new Vector3(X0 + 5.6f, fu, Z0 + 2.4f), ""));
        p.ExtraCrates.Add((new Vector3(X0 + 3.9f, fu, Z0 + 3.05f), "haus"));   // Truhe am Bettende (Schlafzimmer)
    }

    // ------------------------------------------------------------------ Grundstück (S1–S3, S11)

    static void Grundstueck(WorldGen w, Building b, Plan p)
    {
        var u = new Umfeld.Ctx(w, b, p);
        float X0 = p.X0, Z0 = p.Z0;
        Vector2 V(float x, float z) => new(X0 + x, Z0 + z);
        void Prop(float x, float z, Vector3 sz, string name, Mat m, float lift = 0) => u.Prop(V(x, z), sz, name, m, false, lift);
        void Lit(float x, float z, Vector3 sz, string name, Mat m, float lift = 0) => u.Prop(V(x, z), sz, name, m, true, lift);

        // Hof: 3 m seitlich, 6 m vor der Veranda (Vorgarten), 8 m hinten (Garten); Einfahrt links (x −3 … 0)
        int fx0 = -4, fx1 = W + 3, fz0 = -9, fz1 = D + 2 + 6;
        int gate = 6;   // Gartentor vor der Haustür
        // Lord 9.12. (Nachtrag S-Anschluss): Zaun an allen Ecken verbunden und auf dem Boden. Felder „am Rand“ (Latten an der Außenkante der Zelle),
        // Ecken lze_8 (beide Schenkel an der Außenkante), dadurch treffen sich die Lattenlinien in jeder Ecke ohne Spalt.
        int latten = Blocks.Find("lz_8_6_0_r"), corner = Blocks.Find("lze_8");   // gerade Latten wie das Eckstück
        var plotRect = new Rect2(V(fx0, fz0), new Vector2(fx1 - fx0, fz1 - fz0));
        var zaunY = new Dictionary<(int, int), int>();
        bool Offen(int side, int lx, int lz) => side == 2 && (lx == gate || lx >= -3 && lx <= -1);   // Gartentor, Einfahrt
        for (int side = 0; side < 4; side++)
        {
            var f = new LandBau.Frame(p.X0 + fx0, p.Z0 + fz0, p.X0 + fx1, p.Z0 + fz1, side);
            var o = f.Out; var uu = f.U;
            int prevY = int.MinValue;
            for (int k = 0; k <= f.Wu; k++)
            {
                var c = f.At(k, 0);
                int lx = c.x - p.X0, lz = c.z - p.Z0;
                if (Offen(side, lx, lz)) { prevY = int.MinValue; continue; }
                // Lattenlinie: Streifen 0,1 m an der Außenkante der Zelle; Feld steht auf dem höchsten Punkt darunter, Lücke darunter füllt ein Sockelbrett
                var strip = ZaunStreifen(c.x, c.z, o);
                float hi = MathF.Max(MathF.Max(u.Ground(strip.Position.X, strip.Position.Y), u.Ground(strip.End.X, strip.Position.Y)), MathF.Max(u.Ground(strip.Position.X, strip.End.Y), u.Ground(strip.End.X, strip.End.Y)));
                int y = (int)MathF.Ceiling(hi - 0.05f);
                bool ecke = k == 0 || k == f.Wu;
                if (!ecke) Put(p, c.x, y, c.z, (BShape)latten, BMat.Holz, (side + 2) & 3, Part.Gelaender);
                else if (!zaunY.ContainsKey((c.x, c.z)))
                {
                    int r = (c.x == p.X0 + fx0) ? (c.z == p.Z0 + fz0 ? 2 : 1) : (c.z == p.Z0 + fz0 ? 3 : 0);   // Blocks.Rotate: Schenkel bei (1,1) → Außenecke
                    Put(p, c.x, y, c.z, (BShape)corner, BMat.Holz, r, Part.Gelaender);
                }
                if (ecke && zaunY.TryGetValue((c.x, c.z), out int yc)) y = yc;
                zaunY[(c.x, c.z)] = y;
                p.Ground.Add((c.x, y, c.z));
                float lo = u.Low(strip);
                if (y - lo > 0.02f)
                {
                    // Betonsockel unter der Lattenlinie (Bild-QS: Brett hinter den Latten gab ein Zahnmuster): 12 cm breit, 5 cm im Boden, oben bündig unter den Latten
                    var sc = strip.GetCenter(); bool alongX = o.x == 0; float hgt = y - lo + 0.05f;
                    var sz = alongX ? new Vector3(1.0f, hgt, 0.12f) : new Vector3(0.12f, hgt, 1.0f);
                    p.Props.Add((new Vector3(sc.X, lo - 0.05f + hgt / 2, sc.Y), sz, "Zaunsockel", Mat.Concrete));
                }
                // Stufe am Hang: Pfosten an der Zellgrenze schließt beide Felder
                if (prevY != int.MinValue && prevY != y)
                {
                    var b0 = new Vector2(c.x + 0.5f, c.z + 0.5f) - new Vector2(uu.x, uu.z) * 0.5f + new Vector2(o.x, o.z) * 0.45f;
                    float top = MathF.Max(prevY, y) + 1.05f, fb = u.Low(new Rect2(b0 - new Vector2(0.06f, 0.06f), new Vector2(0.12f, 0.12f)));
                    p.Props.Add((new Vector3(b0.X, (fb - 0.05f + top) / 2, b0.Y), new Vector3(0.12f, top - fb + 0.05f, 0.12f), "Zaunpfosten", Mat.Wood));
                }
                prevY = y;
            }
        }
        // Pfosten an jedem offenen Ende (Tor, Einfahrt): Lattenlinie endet nie offen
        foreach (int ex in new[] { gate, gate + 1, -3, 0 })
        {
            var b0 = new Vector2(p.X0 + ex, p.Z0 + fz1 + 0.95f);
            int yy = zaunY.TryGetValue((p.X0 + ex, p.Z0 + fz1), out int y1) ? y1 : zaunY[(p.X0 + ex - 1, p.Z0 + fz1)];
            float fb = u.Low(new Rect2(b0 - new Vector2(0.06f, 0.06f), new Vector2(0.12f, 0.12f))), top = yy + 1.1f;
            p.Props.Add((new Vector3(b0.X, (fb - 0.05f + top) / 2, b0.Y), new Vector3(0.12f, top - fb + 0.05f, 0.12f), "Torpfosten", Mat.Wood));
        }
        // Torpfosten und schief hängendes Tor (Requisit)
        Prop(gate + 0.06f, fz1 + 0.5f + 0.5f, new Vector3(0.06f, 1.0f, 0.9f), "Gartentor", Mat.Wood);   // Tor steht offen nach außen, Angel am linken Pfosten
        // Briefkasten am Tor
        Prop(gate - 0.6f, fz1 + 1.1f, new Vector3(0.09f, 1.1f, 0.09f), "Briefkastenpfosten", Mat.Wood);
        Prop(gate - 0.6f, fz1 + 1.1f, new Vector3(0.22f, 0.25f, 0.45f), "Briefkasten", Mat.Steel, 1.05f);

        // Plattenweg vom Tor zur Verandatreppe
        for (float z = fz1 + 0.2f; z > D + 3.4f; z -= 0.75f)
            Lit(gate + 0.5f + (z % 1.5f < 0.75f ? 0.08f : -0.08f), z, new Vector3(0.6f, 0.06f, 0.48f), "Wegplatte", Mat.Concrete);   // Betonplatten wie ref_06

        // Einfahrt links: Kies, Mülltonnen an der Hauswand
        for (float z = fz1 + 0.4f; z > 1f; z -= 1.0f)
            for (float x = -3f; x < -0.4f; x += 1.0f)
                if (((int)(z * 7 + x * 3)) % 3 == 0) Lit(x + 0.5f, z, new Vector3(0.9f, 0.015f, 0.9f), "Kies", Mat.Roof);
        // S-Straße (Lord 9.12.): Einfahrt bis an den Straßenrand verlängern (Kies und Fahrspuren vor dem Zaun), höchstens 12 m
        {
            bool OnRoad(Vector2 v) => w.Roads.Any(rd => Enumerable.Range(1, rd.Points.Count - 1).Any(i =>
            {
                var a0 = rd.Points[i - 1]; var dd = rd.Points[i] - a0;
                float t = dd.LengthSquared() < 1e-4f ? 0 : Math.Clamp((v - a0).Dot(dd) / dd.LengthSquared(), 0, 1);
                return (a0 + dd * t).DistanceTo(v) < rd.Width / 2;
            }));
            // Ober-QS R1f P1 / Lord 9.12.: Einfahrt in voller Breite und Weg von der Haustür durchgehend bis auf die Straße. Wie im Vorbild führen
            // beide auf kürzestem Weg zur Straße: zuerst 1,5 m gerade aus dem Zaun, dann zum nächsten Punkt des Straßenrands (auch schräg), höchstens 40 m
            Vector2 L(Vector2 v) => new(v.X - X0, v.Y - Z0);
            (Vector2 to, float len) Ziel(Vector2 from)
            {
                float best = 1e9f; Vector2 hit = from;
                foreach (var rd in w.Roads)
                    for (int i = 1; i < rd.Points.Count; i++)
                    {
                        var a0 = rd.Points[i - 1]; var dd = rd.Points[i] - a0;
                        float t = dd.LengthSquared() < 1e-4f ? 0 : Math.Clamp((from - a0).Dot(dd) / dd.LengthSquared(), 0, 1);
                        var c = a0 + dd * t; float dist = c.DistanceTo(from) - rd.Width / 2;
                        if (dist < best) { best = dist; hit = c + (from - c).Normalized() * (rd.Width / 2 - 0.4f); }   // 0,4 m auf die Fahrbahn
                    }
                return (hit, best);
            }
            // Spur von a nach b (örtlich): Stücke alle step m, Querversatz quer, Rückgabe Länge
            void Spur(Vector2 a, Vector2 b, float step, Action<Vector2, Vector2> put)
            {
                var d = b - a; float len = d.Length(); if (len < 0.05f) return; var dir = d / len;
                for (float t = step / 2; t < len + step / 2; t += step) put(a + dir * MathF.Min(t, len), dir);
            }
            ZufahrtLaenge = -1; WegLaenge = -1;
            var g0 = new Vector2(-1.5f, fz1 + 1.5f);
            var (zw, zd) = Ziel(V(g0.X, g0.Y));
            if (zd < 40f)
            {
                var ze = L(zw); var dir = (ze - g0).Normalized(); var quer = new Vector2(-dir.Y, dir.X);
                ZufahrtLaenge = 1.5f + (ze - g0).Length();
                foreach (float o in new[] { -1f, 0f, 1f })
                {
                    Spur(new Vector2(-1.5f + o, fz1 + 1), g0 + quer * o, 0.9f, (q, _) => Lit(q.X, q.Y, new Vector3(0.95f, 0.015f, 0.9f), "Kies", Mat.Roof));
                    Spur(g0 + quer * o, ze + quer * o, 0.9f, (q, dd) => Lit(q.X, q.Y, new Vector3(0.95f, 0.015f, 0.9f), "Kies", Mat.Roof));
                }
                foreach (float o in new[] { -0.7f, 0.7f })   // Fahrspuren (ausgefahrene Erde) bis auf die Straße
                {
                    var a = new Vector2(-1.5f + o, fz1 + 1); var m = g0 + quer * o; var e = ze + quer * o;
                    Bew("erde", a.X, (a.Y + m.Y) / 2, m.Y - a.Y, 0.55f, 0f, 1f);
                    var mid = (m + e) / 2; Bew("erde", mid.X, mid.Y, (e - m).Length() + 0.4f, 0.55f, dir.X, dir.Y);
                }
            }
            var w0 = new Vector2(gate + 0.5f, fz1 + 1.5f);
            var (ww, wd) = Ziel(V(w0.X, w0.Y));
            if (wd < 40f)
            {
                var we = L(ww); var dir = (we - w0).Normalized();
                WegLaenge = 1.5f + (we - w0).Length();
                int k = 0;
                Spur(new Vector2(gate + 0.5f, fz1 + 1), w0, 0.75f, (q, _) => Lit(q.X + ((k++ & 1) == 0 ? 0.08f : -0.08f), q.Y, new Vector3(0.6f, 0.06f, 0.48f), "Wegplatte", Mat.Concrete));
                Spur(w0, we, 0.75f, (q, _) => Lit(q.X + ((k++ & 1) == 0 ? 0.08f : -0.08f), q.Y, new Vector3(0.6f, 0.06f, 0.48f), "Wegplatte", Mat.Concrete));
                var mid = (w0 + we) / 2;
                Bew("erde", gate + 0.5f, fz1 + 1.25f, 0.5f, 0.9f, 0f, 1f);
                Bew("erde", mid.X, mid.Y, (we - w0).Length() + 0.4f, 0.9f, dir.X, dir.Y);
            }
        }
        Prop(-0.5f, 8.3f, new Vector3(0.6f, 1.0f, 0.6f), "Muelltonne", Mat.Steel);
        Prop(-0.5f, 7.4f, new Vector3(0.6f, 1.0f, 0.6f), "Muelltonne", Mat.Steel);
        Lit(-1.2f, 7.9f, new Vector3(0.5f, 0.45f, 0.45f), "Muellsack", Mat.Carpet);
        // Autowrack: Anker folgt, sobald ein verrostetes Modell frei ist (Geländewagen-Modell wirkt neu)

        // Garten hinten: Wäscheleine, Holzstapel am Schornstein, Hackklotz, Schuppen in der Ecke, Fass, Reifen
        foreach (float x in new[] { 1.0f, 6.0f }) Prop(x, -6.0f, new Vector3(0.08f, 2.1f, 0.08f), "Waeschepfahl", Mat.Steel);
        Lit(3.5f, -6.0f, new Vector3(5.0f, 0.01f, 0.01f), "Waescheleine", Mat.Steel, 2.0f);
        foreach (var (x, wdt, h) in new[] { (2.2f, 0.6f, 0.7f), (3.3f, 0.5f, 0.9f), (4.6f, 0.7f, 0.6f) })
            Lit(x, -6.0f, new Vector3(wdt, h, 0.02f), "Waesche", Mat.Carpet, 2.0f - h);
        Prop(1.6f, -1.6f, new Vector3(2.0f, 1.0f, 0.5f), "Holzstapel", Mat.Wood);
        Prop(6.1f, -1.7f, new Vector3(2.0f, 1.0f, 0.5f), "Holzstapel", Mat.Wood);
        Prop(5.0f, -3.2f, new Vector3(0.5f, 0.45f, 0.5f), "Holzstapel", Mat.Wood);
        Prop(9.6f, -7.6f, new Vector3(0.6f, 0.9f, 0.6f), "Fass", Mat.Steel);
        Prop(-2.6f, -7.4f, new Vector3(0.66f, 0.66f, 0.66f), "Reifenstapel", Mat.Steel);
        Lit(-1.6f, -5.0f, new Vector3(1.4f, 0.03f, 0.16f), "Brett", Mat.Wood);
        Lit(9.0f, -3.5f, new Vector3(0.3f, 0.34f, 0.3f), "Eimer", Mat.Steel);
        Prop(8.9f, 4.5f, new Vector3(1.2f, 0.8f, 0.14f), "Palette", Mat.Wood);
        Prop(8.9f, 6.2f, new Vector3(0.8f, 1.9f, 0.08f), "Bretter", Mat.Wood);
        Lit(10.0f, 12.0f, new Vector3(0.3f, 0.01f, 0.22f), "Papier", Mat.Plaster);
        Lit(1.0f, 15.5f, new Vector3(0.07f, 0.12f, 0.07f), "Dose", Mat.Steel);
        Lit(8.5f, 15.0f, new Vector3(0.08f, 0.26f, 0.08f), "Flasche", Mat.Glass);
        Shed(w, p, p.X0 + W - 1, p.Z0 - 7, 3, 3);   // ganz innerhalb des Zauns

        // Veranda: Bank, Stuhl, Laterne
        foreach (var (c, sz, m) in PoiFurniture.Chair(new Vector3(X0 + 2.0f, p.Yg, Z0 + D + 1.3f), new Vector2(0.3f, 1f).Normalized() * 1f)) p.Props.Add((c, sz, "Stuhl", m));
        Prop(7.3f, D + 1.0f, new Vector3(1.6f, 0.5f, 0.45f), "Bank", Mat.Wood, p.Yg - u.Low(new Rect2(V(6.5f, D + 0.8f), new Vector2(1.6f, 0.45f))));
        // Bewuchs (TA Art.Busch/Unkraut/ErdFleck, Liste S6/S8): Büsche am Sockel, Unkraut am Zaun und in Ecken, ausgetretene Erde auf Laufwegen.
        // Set-Name "art:breite:hoehe" bzw. "erde:laenge:breite"; Saat aus der Position (PoiBlocks), Richtung = Drehung.
        void Bew(string art, float x, float z, float a, float h, float nx = 0f, float nz = 1f)
            => p.Deko.Add((new Vector3(X0 + x, u.Ground(X0 + x, Z0 + z), Z0 + z), new Vector2(nx, nz), FormattableString.Invariant($"{art}:{a:0.00}:{h:0.00}")));
        // Büsche: Westwand (neben der Einfahrt nur hinten), Rückwand, Ostwand, Verandaecken; nie vor Tür, Fenstermitte frei genug
        // Dicht wie ref_06 (Bild-QS/TA): je Fassade alle 1,2–2 m ein Busch wechselnder Größe, dazwischen Unkraut; frei bleiben Türen, Tonnen, Schornstein
        var rb = new Rng(Rng.Mix(0xB05C4, (ulong)(p.X0 * 92821 ^ p.Z0 * 68917)));
        // Abstand nach Größe: Kreuzquads reichen a/2 um den Fuß, nie durch die Außenwand (Außenseite Wandzelle 0,375 bzw. W + 0,625; Bild-QS R1c „Efeu innen“)
        void Reihe(float a0, float a1, Func<float, float, (float x, float z)> at, (float, float)[] frei)
        {
            for (float t = a0 + (float)rb.Next() * 0.6f; t < a1; t += 1.2f + (float)rb.Next() * 0.8f)
            {
                if (frei.Any(f => t > f.Item1 && t < f.Item2)) continue;
                float a = 1.0f + (float)rb.Next() * 0.5f, h = 1.3f + (float)rb.Next() * 0.5f;
                var (x, z) = at(t, a / 2 + 0.1f);
                Bew("busch", x, z, a, h);
                float ua = 0.6f + (float)rb.Next() * 0.4f, uh = 0.6f + (float)rb.Next() * 0.4f;
                var (ux, uz) = at(t + 0.6f, ua / 2 + 0.1f);
                if (rb.Next() < 0.7) Bew("unkraut", ux, uz, ua, uh);
            }
        }
        Reihe(0.2f, D + 2f, (t, o) => (0.375f - o, t), new[] { (6.6f, 9.0f) });                // Westwand (Tonnen frei)
        Reihe(0.2f, D + 2f, (t, o) => (W + 0.625f + o, t), Array.Empty<(float, float)>());      // Ostwand
        Reihe(0.2f, W, (t, o) => (t, 0.375f - o), new[] { (2.6f, 7.6f) });       // Rückwand (Schornstein, Hintertür)
        foreach (var (x, z, a, h) in new[] { (0.4f, D + 2.6f, 1.2f, 1.4f), (W - 0.5f, D + 2.6f, 1.4f, 1.5f), (-0.7f, -0.7f, 1.5f, 1.8f), (W + 1.4f, -0.4f, 1.4f, 1.7f) })
            Bew("busch", x, z, a, h);   // Verandaecken vorn, Hausecken hinten dichter
        // Unkraut: an allen Zaunseiten innen (Tor und Einfahrt frei), Hausecken, Schuppen, Fass, Treppenwangen
        var rnd = new Rng(Rng.Mix(0x5EEDB0, (ulong)(p.X0 * 73856093 ^ p.Z0 * 19349663)));
        for (float t = fx0 + 1.4f; t < fx1 - 0.4f; t += 1.1f + (float)rnd.Next() * 0.9f)
        {
            Bew("unkraut", t, fz0 + 1.3f, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f);
            if ((t < gate - 0.6f || t > gate + 1.6f) && (t < -3.4f || t > -0.4f)) Bew("unkraut", t, fz1 + 0.7f, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.4f);
        }
        for (float t = fz0 + 1.6f; t < fz1; t += 1.2f + (float)rnd.Next() * 1.0f)
        {
            Bew("unkraut", fx0 + 1.3f, t, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f, 1f, 0f);
            if (t < 1.8f || t > 4.2f) Bew("unkraut", fx1 + 0.7f, t, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f, 1f, 0f);
        }
        foreach (var (x, z) in new[] { (-0.3f, -0.4f), (W + 1.1f, -0.3f), (W + 1.1f, D + 0.4f), (9.2f, -7.0f), (7.0f, -3.7f), (10.2f, -7.9f), (-2.2f, -6.6f), (gate - 0.2f, D + 2.9f), (gate + 1.2f, D + 2.9f) })
            Bew("unkraut", x, z, 0.7f, 0.8f);
        // Ausgetretene Erde: Fahrspuren der Einfahrt, Trampelpfad zum Schuppen, Fleck am Tor und vor der Verandatreppe
        for (float z = fz1 - 1.0f; z > 2.0f; z -= 3.0f)
        {
            Bew("erde", -2.6f, z, 3.1f, 0.55f, 1f, 0f);
            Bew("erde", -1.2f, z, 3.1f, 0.55f, 1f, 0f);
        }
        Bew("erde", 7.0f, -2.6f, 3.6f, 0.9f, 0.45f, -0.9f);
        Bew("erde", gate + 0.5f, fz1 - 0.6f, 3.2f, 1.0f, 1f, 0f);
        Bew("erde", gate + 0.5f, D + 3.2f, 1.2f, 1.6f, 1f, 0f);
        // Ober-QS/Bild-QS R1b S12 außen: Hof verwildert statt Rasen. Wildwuchs-Horste im ganzen Hof (nicht auf Weg, Einfahrt, Haus),
        // hohe Sträucher in den Zaunecken und am Schuppen (Ersatz bis zum Laubbaum T6), Schmutz und Laub auf der Veranda
        var rw = new Rng(Rng.Mix(0x0DD5EED, (ulong)(p.X0 * 40503 ^ p.Z0 * 30011)));
        bool Frei(float x, float z) => !(x > -0.9f && x < W + 0.9f && z > -0.9f && z < D + 2.9f)    // Haus + Veranda
            && !(x > -3.2f && x < -0.2f && z > 1.0f) && !(x > gate - 0.2f && x < gate + 1.2f && z > D + 2.5f)   // Einfahrt, Plattenweg
            && !(x > W - 1.2f && x < W + 2.2f && z > -7.2f && z < -3.8f);                          // Schuppen
        for (int i = 0; i < 70; i++)
        {
            float x = fx0 + 1.2f + (float)rw.Next() * (fx1 - fx0 - 1.6f), z = fz0 + 1.2f + (float)rw.Next() * (fz1 - fz0 - 1.6f);
            if (!Frei(x, z)) continue;
            int n = 1 + (int)(rw.Next() * 3);
            for (int j = 0; j < n; j++)
                Bew("unkraut", x + ((float)rw.Next() - 0.5f) * 0.9f, z + ((float)rw.Next() - 0.5f) * 0.9f, 0.6f + (float)rw.Next() * 0.5f, 0.6f + (float)rw.Next() * 0.6f);
        }
        foreach (var (x, z, a, h) in new[] { (fx0 + 1.6f, fz0 + 1.6f, 2.2f, 2.2f), (fx1 - 0.6f, fz0 + 1.6f, 2.0f, 2.1f), (fx0 + 1.5f, fz1 - 0.2f, 1.8f, 1.9f),
                                             (fx1 - 0.7f, fz1 - 0.4f, 2.1f, 2.2f), (W + 2.4f, -5.0f, 1.8f, 2.0f), (fx0 + 1.4f, -3.0f, 1.9f, 2.0f), (fx1 - 0.6f, 4.0f, 1.7f, 1.8f) })
            Bew("busch", x, z, a, h);
        foreach (var (x, a) in new[] { (1.3f, 2.6f), (5.4f, 2.2f) })
            p.Deko.Add((new Vector3(X0 + x, p.Yg, Z0 + D + 1.1f), new Vector2(0, 1), FormattableString.Invariant($"erde:{a:0.00}:0.90")));   // Schmutz/Laub auf den Verandadielen
        p.Deko.Add((new Vector3(X0 + 0.4f, u.Ground(X0 - 0.3f, Z0 + 2.2f), Z0 + 2.2f), new Vector2(-1, 0), "efeu_wand"));
        p.Deko.Add((new Vector3(X0 + 6.5f, u.Ground(X0 + 6.5f, Z0 - 0.3f), Z0 + 0.4f), new Vector2(0, -1), "efeu_wand"));
    }

    /// <summary>Weiß gestrichene Zierleisten (7D-Vorbild Holzhaus): Eckbretter, Fenster- und Türbekleidung außen, Fensterbank.</summary>
    static void Trim(Plan p, HashSet<(int, int)> doors)
    {
        const string N = "Zierleiste";
        float fx0 = p.X0 + 0.4f, fx1 = p.X1 + 0.6f, fz0 = p.Z0 + 0.4f, fz1 = p.Z1 + 0.6f;
        void Add(Vector3 c, Vector3 s) => p.Litter.Add((c, s, N, Mat.Plaster));
        // Öffnung auf einer Außenwand: Zelle (x, z), Unterkante y, Höhe h
        void Casing(int x, int z, float y, float h, bool sill)
        {
            bool ez = z == p.Z0 || z == p.Z1;
            float face = ez ? (z == p.Z0 ? fz0 : fz1) : (x == p.X0 ? fx0 : fx1);
            float o = (ez ? (z == p.Z0 ? -1 : 1) : (x == p.X0 ? -1 : 1)) * 0.025f;
            float m = ez ? x + 0.5f : z + 0.5f;
            Vector3 P(float along, float yy, float off) => ez ? new Vector3(along, yy, face + off) : new Vector3(face + off, yy, along);
            Vector3 S(float along, float hh, float d) => ez ? new Vector3(along, hh, d) : new Vector3(d, hh, along);
            Add(P(m, y + h + 0.06f, o), S(1.3f, 0.12f, 0.05f));
            Add(P(m - 0.57f, y + h / 2, o), S(0.1f, h, 0.05f));
            Add(P(m + 0.57f, y + h / 2, o), S(0.1f, h, 0.05f));
            if (sill) Add(P(m, y - 0.03f, o * 2.4f), S(1.3f, 0.06f, 0.12f));
            if (sill)   // Fensterläden (ref_06): dunkel, je Seite 0,42 m, leicht schief bei einem von dreien
                foreach (int sd in new[] { -1, 1 })
                    p.Litter.Add((P(m + sd * 0.84f, y + h / 2 - ((x * 7 + z * 3 + sd) % 3 == 0 ? 0.04f : 0f), o * 1.6f), S(0.42f, h * 1.02f, 0.035f), "Fensterladen", Mat.Roof));
        }
        foreach (var ((x, y, z), c) in p.Cells.ToList())
            if (c.Part == Part.Fenster && (x == p.X0 || x == p.X1 || z == p.Z0 || z == p.Z1)) Casing(x, z, y, 1f, true);
        foreach (var (x, z) in doors) Casing(x, z, p.Yg, 2f, false);
        float h0 = p.Yg - 0.1f, h1 = p.Yg + 2 * StoreyCells;
        foreach (var (cx, cz, ox, oz) in new[] { (fx0, fz0, -1, -1), (fx1, fz0, 1, -1), (fx0, fz1, -1, 1), (fx1, fz1, 1, 1) })
            Add(new Vector3(cx + ox * 0.04f, (h0 + h1) / 2, cz + oz * 0.04f), new Vector3(0.2f, h1 - h0, 0.2f));
    }

    /// <summary>Gartenschuppen 3 × 3 Zellen aus Holz mit Pultdach und offener Tür.</summary>
    /// <summary>Prüfliste S-Anschluss (Lord 9.12.): misst am fertigen Plan unabhängig vom Aufbau je Zaunfeld/-ecke den Spalt zwischen Lattenunterkante
    /// und Gelände unter der Lattenlinie (Sockelbrett/-beton zählt als Boden, wenn es bis ins Gelände reicht) und je Ecke den Spalt zum Nachbarfeld beider Schenkel.
    /// Rückgabe: Felder, Ecken, größter Fußspalt (m), größter Eckspalt (m), offene Enden.</summary>
    public static (int felder, int ecken, float fuss, float eck, int enden) ZaunCheck(Plan p, Func<float, float, float> ground)
    {
        int latten = Blocks.Find("lz_8_6_0_r"), corner = Blocks.Find("lze_8");
        float Low(Rect2 q) => MathF.Min(MathF.Min(ground(q.Position.X, q.Position.Y), ground(q.End.X, q.Position.Y)), MathF.Min(ground(q.Position.X, q.End.Y), ground(q.End.X, q.End.Y)));
        bool Fence((int x, int y, int z) c) => p.Cells.TryGetValue(c, out var cl) && ((int)cl.Shape == latten || (int)cl.Shape == corner);
        bool Post(float x, float z, float y0, float y1) => p.Props.Any(pr => (pr.name is "Zaunpfosten" or "Torpfosten") && MathF.Abs(pr.c.X - x) <= pr.s.X / 2 + 0.02f && MathF.Abs(pr.c.Z - z) <= pr.s.Z / 2 + 0.02f
            && pr.c.Y - pr.s.Y / 2 <= y0 + 0.02f && pr.c.Y + pr.s.Y / 2 >= y1 - 0.02f);
        int felder = 0, ecken = 0, enden = 0; float fuss = 0, eck = 0;
        // Außennormalen der Lattenlinie je Zelle: Feld aus Drehung (am Rand +z, gedreht), Ecke aus beiden Schenkeln
        static (int x, int z) N(int rot) { var d = Blocks.RotateDir(new Vector3(0, 0, 0.5f), rot); return ((int)MathF.Round(d.X * 2), (int)MathF.Round(d.Z * 2)); }
        foreach (var (k, cl) in p.Cells)
        {
            bool isC = (int)cl.Shape == corner;
            if ((int)cl.Shape != latten && !isC) continue;
            var outs = new List<(int x, int z)> { N(cl.Rot) };   // Feld „am Rand“: Latten an der +z-Kante; lze: Schenkel an +z und +x
            if (isC) { var dx = Blocks.RotateDir(new Vector3(0.5f, 0, 0), cl.Rot); outs.Add(((int)MathF.Round(dx.X * 2), (int)MathF.Round(dx.Z * 2))); }
            if (isC) ecken++; else felder++;
            foreach (var o in outs)
            {
                var strip = ZaunStreifen(k.x, k.z, o);
                float lo = Low(strip), gap = k.y - lo;
                var sc = strip.GetCenter();
                bool sockel = p.Props.Any(pr => (pr.name is "Sockelbrett" or "Zaunsockel") && MathF.Abs(pr.c.X - sc.X) < pr.s.X / 2 && MathF.Abs(pr.c.Z - sc.Y) < pr.s.Z / 2
                    && pr.c.Y - pr.s.Y / 2 <= lo + 0.02f && pr.c.Y + pr.s.Y / 2 >= k.y - 0.01f);
                if (!sockel) fuss = MathF.Max(fuss, gap);
                // Enden der Lattenlinie: beide Richtungen entlang der Linie (senkrecht zu o)
                foreach (var d in new[] { (o.z, -o.x), (-o.z, o.x) })
                {
                    var nb = (k.x + d.Item1, k.y, k.z + d.Item2);
                    if (isC && outs.Any(q => q == (d.Item1, d.Item2))) continue;   // Schenkelende in der Ecke trifft den anderen Schenkel
                    var bx = new Vector2(k.x + 0.5f + d.Item1 * 0.5f + o.x * 0.45f, k.z + 0.5f + d.Item2 * 0.5f + o.z * 0.45f);
                    bool same = Fence(nb);
                    bool step = !same && (Fence((nb.Item1, k.y + 1, nb.Item3)) || Fence((nb.Item1, k.y - 1, nb.Item3)));
                    if (same) { if (isC) eck = MathF.Max(eck, 0); continue; }
                    if (step && Post(bx.X, bx.Y, k.y, k.y + 1)) continue;
                    if (!step && Post(bx.X, bx.Y, k.y, k.y + 1)) continue;   // Tor, Einfahrt
                    enden++; if (isC) eck = MathF.Max(eck, 1f);
                }
            }
        }
        return (felder, ecken, fuss, eck, enden);
    }

    /// <summary>Lattenlinie eines Zaunfelds „am Rand“: 0,1-m-Streifen an der Außenkante der Zelle (Außennormale o).</summary>
    internal static Rect2 ZaunStreifen(int cx, int cz, (int x, int z) o) => o switch
    {
        (0, -1) => new Rect2(cx, cz, 1, 0.1f), (0, 1) => new Rect2(cx, cz + 0.9f, 1, 0.1f),
        (-1, 0) => new Rect2(cx, cz, 0.1f, 1), _ => new Rect2(cx + 0.9f, cz, 0.1f, 1),
    };

    static void Shed(WorldGen w, Plan p, int x0, int z0, int wx, int wz)
    {
        float h0 = PreviewPlinth is float pp ? p.Yg - pp : w.Height(x0 + 1.5f, z0 + 1.5f);
        int y0 = (int)MathF.Ceiling(h0 - 0.1f);
        int x1 = x0 + wx - 1, z1 = z0 + wz - 1;
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                Put(p, x, y0 - 1, z, BShape.Block, BMat.Holz, 0, Part.Fundament);
                p.Ground.Add((x, y0 - 1, z));
                bool ex = x == x0 || x == x1, ez = z == z0 || z == z1;
                for (int y = y0; y < y0 + 2; y++)
                {
                    if (!ex && !ez) continue;
                    if (x == x0 + 1 && z == z1 && y < y0 + 2) continue;   // Tür zur Hausseite (+z)
                    if (ex && ez) { Put(p, x, y, z, WallCorner, BMat.Holz, x == x0 ? (z == z0 ? 0 : 3) : (z == z0 ? 1 : 2), Part.Ecke); continue; }
                    Put(p, x, y, z, WallMid, BMat.Holz, ez ? 0 : 1, Part.Wand);
                }
                Put(p, x, y0 + 2, z, BShape.Platte, BMat.Blech, 0, Part.Dach);
            }
    }

    /// <summary>Außenwand-Ring eines Geschosses (3 Lagen ab y0): Ecken wv_em_4, Wände q_r8_r8_m2, Fenster/Türen aus ganzen Blöcken.</summary>
    static void OuterWalls(Plan p, int y0, BMat m, HashSet<(int, int)> doors, HashSet<(int, int)> wins)
    {
        for (int y = y0; y < y0 + StoreyCells; y++)
        {
            int dy = y - y0;
            for (int x = p.X0; x <= p.X1; x++)
                for (int z = p.Z0; z <= p.Z1; z++)
                {
                    bool ex = x == p.X0 || x == p.X1, ez = z == p.Z0 || z == p.Z1;
                    if (!ex && !ez) continue;
                    if (ex && ez) { Put(p, x, y, z, WallCorner, m, x == p.X0 ? (z == p.Z0 ? 0 : 3) : (z == p.Z0 ? 1 : 2), Part.Ecke); continue; }
                    int rot = ez ? 0 : 1;
                    if (doors.Contains((x, z)) && dy < 2) continue;
                    if (wins.Contains((x, z)))
                    {
                        if (dy == 0) Put(p, x, y, z, WallMid, m, rot, Part.Fensterbank);
                        else if (dy == 1) Put(p, x, y, z, WindowFrame, BMat.Holz, rot, Part.Fenster);
                        else Put(p, x, y, z, WallMid, m, rot, Part.Wand);
                        continue;
                    }
                    Put(p, x, y, z, WallMid, m, rot, Part.Wand);
                }
        }
    }

    /// <summary>Innenwand (Wand mittig) entlang x (alongX: Linie z = at) oder entlang z (Linie x = at) von a bis b (lokal), Türen 1 × 2.</summary>
    static void InnerLine(Plan p, int y0, bool alongX, int at, int a, int bEnd, int[] doorsAt, BMat m)
    {
        for (int y = y0; y < y0 + StoreyCells; y++)
            for (int u = a; u <= bEnd; u++)
            {
                if (doorsAt.Contains(u) && y < y0 + 2) continue;
                int x = p.X0 + (alongX ? u : at), z = p.Z0 + (alongX ? at : u);
                if (p.Cells.TryGetValue((x, y, z), out var c) && c.Part != Part.Decke) continue;
                Put(p, x, y, z, BShape.Wand, m, alongX ? 0 : 1, Part.Innenwand);
            }
    }

    /// <summary>Veranda über die ganze Front (2 m): Dielen auf Ziegelpfeilern, Pfosten an den Ecken und je 3 m, Geländer außer vor der Tür, Pultdach.</summary>
    static int FrontPorch(WorldGen w, Building b, Plan p)
    {
        var door = b.Openings.First(o => o.Door);
        var f = new LandBau.Frame(p, b.DoorSide);
        var o = f.Out;
        const int P = 2;
        int rise = RiseRot(-o.x, -o.z);
        int du = Enumerable.Range(0, f.Wu + 1).FirstOrDefault(u => f.At(u, 0) == ((int)MathF.Floor(door.Pos.X), (int)MathF.Floor(door.Pos.Y)));
        for (int k = 1; k <= P; k++)
            for (int u = 0; u <= f.Wu; u++)
            {
                var c = f.At(u, 0); int x = c.x + o.x * k, z = c.z + o.z * k;
                Put(p, x, p.Yg - 1, z, BShape.Block, BMat.Holz, 0, Part.Fundament);
                Column(w, p, x, p.Yg - 1, z, BMat.Ziegel);
                bool post = k == P && (u == 0 || u == f.Wu || u % 3 == 0 && f.Wu - u >= 2);
                if (post) { Put(p, x, p.Yg, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze); Put(p, x, p.Yg + 1, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze); }
                else if (k == P && u != du) Put(p, x, p.Yg, z, Railing, BMat.Holz, f.WallRot(true), Part.Gelaender);
                else if (k < P && (u == 0 || u == f.Wu)) Put(p, x, p.Yg, z, Railing, BMat.Holz, f.WallRot(false), Part.Gelaender);
                Put(p, x, p.Yg + 2, z, k == 1 ? Plate(6, 8) : Plate(4, 6), BMat.Schindel, rise, Part.Vordach);
                if (post) p.Extra.Add(((x, p.Yg + 2, z), new Cell(PostTop, BMat.Holz, PostTopRot, Part.Stuetze)));
            }
        return P;
    }
}
