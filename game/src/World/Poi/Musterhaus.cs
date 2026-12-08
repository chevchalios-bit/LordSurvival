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
    public static void Prepare(Building b)
    {
        b.Size = new Vector2(W, D);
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

    static readonly (int x, int z, Vector2 o)[] GroundWindows =
    {
        (2, D, new(0, 1)),                       // Küche vorn zur Veranda
        (0, 7, new(-1, 0)), (0, 2, new(-1, 0)),  // Küche, Wohnzimmer links
        (W, 2, new(1, 0)), (W, 7, new(1, 0)),    // Wohnzimmer, Flur rechts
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

        // Außenwände beider Geschosse, Holz (verwitterte Bretter); Fenster 1 × 1 über 1 m Brüstung, Türen 1 × 2
        var doors = b.Openings.Where(o => o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winG = b.Openings.Where(o => !o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winU = UpperWindows.Select(t => L(t.x, t.z)).ToHashSet();
        OuterWalls(p, Y, BMat.Holz, doors, winG);
        OuterWalls(p, Up, BMat.Holz, new HashSet<(int, int)>(), winU);

        // Geschossdecke (Holzbalkendecke), Treppenloch über dem Treppenlauf
        var stairHole = new HashSet<(int, int)> { L(7, 7), L(7, 8), L(7, 9) };
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!stairHole.Contains((x, z))) Put(p, x, Up, z, BShape.Platte, BMat.Holz, 0, Part.Decke);
        LandBau.EdgeStrips(p, Up, BMat.Holz);

        // Innenwände Erdgeschoss: z = 5 quer (Türen x 2 Küche→Wohnen, x 6 Flur→Wohnen), x = 4 längs vorn (Tür z 6 Küche↔Flur)
        InnerLine(p, Y, true, 5, 1, W - 1, new[] { 2, 6 }, BMat.Putz);
        InnerLine(p, Y, false, 4, 6, D - 1, new[] { 6 }, BMat.Putz);
        // Obergeschoss: z = 5 quer (Tür x 6 Flur→Schlafzimmer), x = 4 längs vorn (Tür z 6 Flur→Bad)
        InnerLine(p, Up, true, 5, 1, W - 1, new[] { 6 }, BMat.Putz);
        InnerLine(p, Up, false, 4, 6, D - 1, new[] { 6 }, BMat.Putz);
        foreach (var (lx, lz, y, alongX) in new[] { (2, 5, Y, true), (6, 5, Y, true), (4, 6, Y, false), (6, 5, Up, true), (4, 6, Up, false) })
        {
            var (x, z) = L(lx, lz);
            p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), alongX ? new Vector2(0, 1) : new Vector2(1, 0), y, true));
        }

        // Treppe im Flur an der rechten Wand: steigt von vorn (z 9) nach hinten (z 7), oben Austritt bei z 6; darunter massiv
        for (int k = 0; k < 3; k++)
        {
            int lz = 9 - k;
            for (int y = Y; y < Y + k; y++) Set(7, y, lz, BShape.Block, BMat.Holz, 0, Part.Stuetze);
            Set(7, Y + k, lz, BShape.Treppe, BMat.Holz, RiseRot(0, -1), Part.Stuetze);
        }
        // Geländer oben am Treppenloch (Flurseite x 6)
        foreach (int lz in new[] { 8, 9 }) Set(6, Up, lz, Railing, BMat.Holz, 1, Part.Gelaender);

        // Satteldach, First längs (z), Giebel zur Straße und nach hinten; Dachboden mit Giebelfenster vorn
        var keep = (p.X0, p.Z0, p.X1, p.Z1);
        var mats = (BMat.Holz, BMat.Holz, BMat.Putz, BMat.Holz, BMat.Holz, PlinthMat, BMat.Holz);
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

        // Veranda über die ganze Front mit Pultdach, Holzpfosten, Geländer, Stufen vor der Tür
        int porch = FrontPorch(w, b, p);
        DoorSteps(w, b, p, BMat.Holz, PlinthMat, porch);
        // Gartentür hinten: zwei Holzstufen
        { var (x, z) = L(6, 0); StepsAt(w, p, (x, z), (0, -1), BMat.Holz, 0, PlinthMat); p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), new Vector2(0, -1), Y, false)); }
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
                Put(p, x, p.Yg + 2, z, k == 1 ? Plate(6, 8) : Plate(4, 6), BMat.Holz, rise, Part.Vordach);
                if (post) p.Extra.Add(((x, p.Yg + 2, z), new Cell(PostTop, BMat.Holz, PostTopRot, Part.Stuetze)));
            }
        return P;
    }
}
