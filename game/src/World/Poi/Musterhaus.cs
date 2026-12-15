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
/// hinten Wohnzimmer über die ganze Breite (z 0–5) mit Kamin am Giebel. Obergeschoss (Lord 9.12. „Räume passen zum Haus“): vorn rechts Flur mit Treppe, davon links ein Querflur (z 5–7), vorn links Bad (z 7–10),
/// hinten Elternschlafzimmer links und Kinderzimmer rechts (je 3,75 × 4,75 m), jedes Zimmer mit eigener Tür vom Flur, kein Durchgangszimmer.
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
    /// <summary>Innenwandzellen vor der Statik (letzter Entwurf), für MusterhausTest: keine darf bei Settle wegfallen.</summary>
    public static HashSet<(int x, int y, int z)> GeplanteInnenwand = new();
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
        b.Openings.Add(new Opening(C(7, 0), new Vector2(0, -1), true));         // Gartentür hinten aus dem Wohnzimmer (x 7: 1 Zelle Abstand zur Kaminwange x 5, BAUANLEITUNG §12)
        foreach (var (lx, lz, o) in GroundWindows) b.Openings.Add(new Opening(C(lx, lz), o, false));
        Target = b;
    }

    /// <summary>Platte ¼ m (q_r8_r8_r2 gekippt wie der Deckenstreifen, Lage StripRot): Oberkante bündig mit den Deckenstreifen.</summary>
    static BShape UpperFloor => (BShape)Blocks.Find("q_r8_r8_r2");
    public const int Geschoss = 4;   // Lord 9.12. S13: 3 Blöcke lichte Höhe + 1 Block Decke (Balken, Leitungen)
    const int StairMirror = 32;   // gespiegelt: Geländer zur offenen Flurseite (x 6), Vorschau geprüft
    static BShape StairRail => (BShape)Blocks.Find("trh_3_2");   // Lauf ohne eigenes Geländer; durchgehender Handlauf als Schrägteil (Deko "handlauf")

    internal static readonly (int x, int z, Vector2 o)[] GroundWindows =
    {
        (2, D, new(0, 1)),                       // Küche vorn zur Veranda
        (0, 7, new(-1, 0)), (0, 2, new(-1, 0)),  // Küche, Wohnzimmer links
        (W, 2, new(1, 0)),                       // Wohnzimmer (Flurwand rechts ohne Fenster: dort läuft die Treppe, Bau/Welt R59)
        (1, 0, new(0, -1)),                      // Wohnzimmer hinten (x 1: 1 Zelle Abstand zum Schornstein x 3, BAUANLEITUNG §12)
    };
    static readonly (int x, int z)[] UpperWindows = { (2, D), (6, D), (0, 8), (0, 2), (W, 2), (W, 7), (1, 0), (7, 0) };   // Westfenster vorn ins Bad (z 8), nicht in die Querwand z 7

    /// <summary>BAUANLEITUNG §12 (Lord 10.12.): Kamine/Anbauten verdecken keine Öffnung. Für jede Außentür und jedes Außenfenster (EG + OG):
    /// die Zelle davor und ihre beiden seitlichen Nachbarn (Ladenzone) auf Öffnungshöhe ohne Wand/Ecke/Giebel (Schornstein, Wange, Anbau),
    /// und kein Gartenteil (Holzstapel, Fass, Palette …) im 1-m-Streifen vor der Öffnung. Rückgabe: Verstöße (leer = frei).</summary>
    static int Roof0(Plan p) => p.Yg + Geschoss + StoreyCells + W / 2 - 1;

    public static List<string> OeffnungenFrei(Plan p)
    {
        var bad = new List<string>();
        int Y = p.Yg, Up = p.Yg + Geschoss;
        var list = new List<(int x, int z, Vector2 o, int y0, int y1, string art)>
        {
            (6, D, new Vector2(0, 1), Y, Y + 1, "Haustür"), (7, 0, new Vector2(0, -1), Y, Y + 1, "Gartentür"),
        };
        foreach (var (x, z, o) in GroundWindows) list.Add((x, z, o, Y + 1, Y + 1, "Fenster EG"));
        foreach (var (x, z) in UpperWindows)
            list.Add((x, z, z == 0 ? new Vector2(0, -1) : z == D ? new Vector2(0, 1) : x == 0 ? new Vector2(-1, 0) : new Vector2(1, 0), Up + 1, Up + 1, "Fenster OG"));
        string[] garten = { "Holzstapel", "Fass", "Reifenstapel", "Palette", "Bretter", "Schuppen", "Tonne" };
        // S14 verschärft (Lord 10.12., Ober-QS/Bau-Welt R77d): zwischen Außenkante Laden (Fenster: 1,05 m ab Mitte) bzw. Bekleidung (Tür: 0,55 m)
        // und jedem Kamin-/Sockel-/Wangen-/Anbauteil vor der Wand ≥ 1,00 m freie Wand, über die ganze Öffnungshöhe. Hausecken zählen nicht.
        foreach (var (x, z, o, y0, y1, art) in list)
        {
            int ox = (int)o.X, oz = (int)o.Y, tx = oz != 0 ? 1 : 0, tz = ox != 0 ? 1 : 0;
            float mitte = (tx != 0 ? p.X0 + x : p.Z0 + z) + 0.5f, reich = (art.Contains("Tür") ? 0.55f : 1.05f) + 1.0f;
            int fx = p.X0 + x + ox, fz = p.Z0 + z + oz;
            var gemeldet = new HashSet<string>();
            for (int y = y0; y <= y1; y++)
                for (int s = -3; s <= 3; s++)
                {
                    int cx = fx + s * tx, cz = fz + s * tz;
                    if (!p.Cells.TryGetValue((cx, y, cz), out var c) || c.Part is not (Part.Wand or Part.Ecke or Part.Giebel)) continue;
                    if (s != 0 && c.Mat == BMat.Blech) continue;   // wandbündiges Fallrohr
                    float a0 = tx != 0 ? cx : cz;                 // Zelle a0 … a0 + 1 entlang der Wand
                    float frei = a0 + 1 <= mitte ? mitte - reich + 1.0f - (a0 + 1) : a0 - (mitte + reich - 1.0f);
                    if (a0 < mitte + reich && a0 + 1 > mitte - reich && gemeldet.Add($"{a0}"))
                        bad.Add(FormattableString.Invariant($"{art} x{x}/z{z}: {c.Part} bei {(tx != 0 ? cx - p.X0 : cz - p.Z0)} – freie Wand {MathF.Max(0, frei):0.00} m < 1,00"));
                }
            var zone = new Aabb(new Vector3(fx + 0.02f, y0, fz + 0.02f), new Vector3(0.96f, y1 - y0 + 1f, 0.96f));
            foreach (var pr in p.Props.Where(pr => garten.Any(g => pr.name.StartsWith(g))))
                if (new Aabb(pr.c - pr.s / 2, pr.s).Intersects(zone)) bad.Add($"{art} x{x}/z{z}: {pr.name} davor");
            // Efeu-Matten (Bild-QS 10.12.): auf derselben Wand nicht über Öffnung + Ladenzone (1 Zelle je Seite), Höhe Fuß … Fuß + EfeuHoehe
            foreach (var (pos, dir, set) in p.Deko.Where(d => d.Item3 == "efeu_wand" || d.Item3.StartsWith("efeu_wand:")))
            {
                if (dir.Dot(o) < 0.9f) continue;
                float eb = set.Length > 10 ? float.Parse(set[10..], System.Globalization.CultureInfo.InvariantCulture) : PoiBlocks.EfeuBreite;
                float ec = tx != 0 ? pos.X : pos.Z, o0 = tx != 0 ? p.X0 + x - 1 : p.Z0 + z - 1;
                float wand = tx != 0 ? p.Z0 + z + (oz > 0 ? 1 : 0) : p.X0 + x + (ox > 0 ? 1 : 0), ep = tx != 0 ? pos.Z : pos.X;
                if (MathF.Abs(ep - wand) > 0.8f) continue;
                if (ec + eb / 2 > o0 && ec - eb / 2 < o0 + 3 && pos.Y < y1 + 1 && pos.Y + PoiBlocks.EfeuHoehe > y0) bad.Add($"{art} x{x}/z{z}: Efeu über Öffnung/Laden");
            }
        }
        // Kamin in EINER Flucht (S14): außen vor der Rückwand (Reihe z −1) gleicher Querschnitt vom Boden bis zum First
        {
            var reihen = p.Cells.Where(kv => kv.Key.z == p.Z0 - 1 && kv.Value.Part == Part.Wand && kv.Key.y >= Y && kv.Key.y <= Roof0(p))
                .GroupBy(kv => kv.Key.y).Select(g => string.Join(",", g.Select(kv => kv.Key.x - p.X0).OrderBy(v => v))).Distinct().ToList();
            if (reihen.Count > 1) bad.Add("Kamin versetzt/gestuft: Querschnitte " + string.Join(" | ", reihen));
        }
        return bad;
    }

    public static void Design(WorldGen w, Building b, Plan p, Rng r)
    {
        // Ebenes Grundstück (Lord 10.12.): Zaunfläche örtlich x −4…W+4, z −9…D+9 (MusterhausAussen) 0,35 unter Fundament-Oberkante, Übergang 6 m
        w.GrundstueckEbnen(new Rect2(p.X0 - 4.5f, p.Z0 - 9.5f, W + 9f, D + 19f), p.Yg - 0.35f, 6f);
        Koerper(w, b, p, r);
        MusterhausAussen.Aussen(w, p, b, p.X0, p.Z0, r);   // Fassade/Grundstück/Haustechnik (Helfer-Thread, Lord 9.12. 11:24)
    }

    /// <summary>Haus ohne Grundstück (Wände, Decke, Treppe, Dach, Kamin, Veranda, Einrichtung): Musterhaus.Design ruft es mit den abgenommenen
    /// Baustoffen, das Bauernhaus (POI-Bauer 1, Lord 10.12. „Musterhaus als Maßstab“) mit seinen Varianten. Örtlich: Haustür +z, Grundriss 8 × 10.</summary>
    internal static void Koerper(WorldGen w, Building b, Plan p, Rng r, BMat wandEG = BMat.HolzGestrichen, BMat wandOG = BMat.HolzGestrichen, BMat dach = BMat.Schindel)
    {
        p.OwnState = true;
        p.Door = true;
        int Y = p.Yg, Up = p.Yg + Geschoss, Roof = Up + StoreyCells;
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
            float top = p.Yg + Geschoss, h = 1.0f, yc = top - h / 2, ix0 = p.X0 + 0.6f, ix1 = p.X1 + 0.4f, iz0 = p.Z0 + 0.6f, iz1 = p.Z1 + 0.4f;
            foreach (var (c, sz) in new[] {
                (new Vector3(ix0 + 0.2f, yc, (iz0 + iz1) / 2), new Vector3(0.4f, h, iz1 - iz0)), (new Vector3(ix1 - 0.2f, yc, (iz0 + iz1) / 2), new Vector3(0.4f, h, iz1 - iz0)),
                (new Vector3((ix0 + ix1) / 2, yc, iz0 + 0.2f), new Vector3(ix1 - ix0 - 0.8f, h, 0.4f)), (new Vector3((ix0 + ix1) / 2, yc, iz1 - 0.2f), new Vector3(ix1 - ix0 - 0.8f, h, 0.4f)) })
                p.Props.Add((c, sz, "Dielenrand", Mat.Wood));
        }

        // Außenwände beider Geschosse, Holz (verwitterte Bretter); Fenster 1 × 1 über 1 m Brüstung, Türen 1 × 2
        var doors = b.Openings.Where(o => o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winG = b.Openings.Where(o => !o.Door).Select(o => ((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))).ToHashSet();
        var winU = UpperWindows.Select(t => L(t.x, t.z)).ToHashSet();
        OuterWalls(p, Y, wandEG, doors, winG, Geschoss);   // gestrichene Stülpschalung (TA 90bd3466, ref_02/ref_06)
        OuterWalls(p, Up, wandOG, new HashSet<(int, int)>(), winU);
        Trim(p, doors);

        // Geschossdecke (Holzbalkendecke), Treppenloch über dem Treppenlauf
        var stairHole = new HashSet<(int, int)> { L(6, 6), L(7, 6), L(6, 7), L(7, 7), L(6, 8) };   // Podest + Lauf 2 + oberes Ende Lauf 1
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!stairHole.Contains((x, z))) Put(p, x, Up - 1, z, BShape.Block, BMat.Holz, 0, Part.Decke);   // Decke 1 Block (S13), Oberkante = OG-Boden

        // Innenwände Erdgeschoss: z = 5 quer (Türen x 2 Küche→Wohnen, x 6 Flur→Wohnen), x = 4 längs vorn (Tür z 6 Küche↔Flur)
        InnerLine(p, Y, true, 5, 1, W - 1, new[] { 2, 5 }, BMat.Tapete);   // Wohnzimmertür x 5 (x 6–7 Podest)
        InnerLine(p, Y, false, 4, 6, D - 1, new[] { 6 }, BMat.Vertaefelung);
        // Obergeschoss (Lord 9.12.: sinnvoller Grundriss, 2 Schlafzimmer + Flur + Bad): z = 5 quer (Türen x 2 Querflur→Elternschlafzimmer,
        // x 6 Flur→Kinderzimmer), x = 4 längs hinten (trennt die Schlafzimmer) und vorn (Durchgang z 6 Flur→Querflur), z = 7 quer links (Tür x 3 Querflur→Bad)
        InnerLine(p, Up, true, 5, 1, W - 1, new[] { 2, 5 }, BMat.Tapete);   // Kinderzimmertür x 5 (x 6 Treppenloch)
        InnerLine(p, Up, false, 4, 1, 4, Array.Empty<int>(), BMat.Holz);   // Holz (Spannweite 3): steht auf der Holzdecke über dem Wohnzimmer, Tapete (2) fiel bei Settle an z 2 weg (Bauer 1/Ober-QS 10.12. P1); Verkleidung deckt beide Seiten
        InnerLine(p, Up, false, 4, 6, D - 1, new[] { 6 }, BMat.Tapete);
        InnerLine(p, Up, true, 7, 1, 3, new[] { 3 }, BMat.Tapete);
        GeplanteInnenwand = p.Cells.Where(kv => kv.Value.Part == Part.Innenwand).Select(kv => kv.Key).ToHashSet();   // Statik-Test: alle müssen Settle überstehen
        // Bild-QS/Bau-Welt R1j P1: innen sah man die gestrichene Außen-Stülpschalung. Bis der Anstrich je Blockseite kommt (Lord 9.12.,
        // 7D-Vorbild: Wandblock innen tapeziert), deckt eine 8-mm-Verkleidung die Innenseite der Außenwände: Tapete in Wohn-/Schlafräumen
        // und Fluren, Putz in Küche und Bad. Fenster, Türen und die Kaminöffnung bleiben frei; Bahnen gleichen Stoffs zusammengefasst.
        Verkleidung(p, Y, doors.Select(d => (d.Item1 - p.X0, d.Item2 - p.Z0)).ToHashSet(), winG.Select(d => (d.Item1 - p.X0, d.Item2 - p.Z0)).ToHashSet(), false);
        Verkleidung(p, Up, new HashSet<(int, int)>(), UpperWindows.Select(t => (t.x, t.z)).ToHashSet(), true);
        foreach (var (lx, lz, y, alongX) in new[] { (2, 5, Y, true), (5, 5, Y, true), (4, 6, Y, false), (5, 5, Up, true), (2, 5, Up, true), (3, 7, Up, true) })   // OG x 4/z 6 = offener Durchgang Flur→Querflur
        {
            var (x, z) = L(lx, lz);
            p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), alongX ? new Vector2(0, 1) : new Vector2(1, 0), y, true));
            Zarge(x, z, y, alongX);
        }
        foreach (var (dx, dz) in doors)
        {
            bool ax = dz == p.Z0 || dz == p.Z1;
            Zarge(dx, dz, Y, ax);
            // Seitenstücke der Zarge an Außentüren: deckt die Stirn der gestrichenen Außenschalung in der Laibung (R1l)
            foreach (float sgn in new[] { -1f, 1f })
                p.Props.Add((new Vector3(dx + 0.5f + (ax ? sgn * 0.485f : 0), Y + 1.0f, dz + 0.5f + (ax ? 0 : sgn * 0.485f)), ax ? new Vector3(0.03f, 2.0f, 0.27f) : new Vector3(0.27f, 2.0f, 0.03f), "Tuerzarge", Mat.Wood));   // innen ±0,47 > Blatt ±0,46 (Bau/Welt R73)
            // Anschlagleiste (Bau/Welt R73b/R75): überdeckt das geschlossene Blatt (±0,46, Oberkante 1,935) seitlich und oben um 2 cm,
            // liegt 1 cm außen vor der Blattfläche (Blatt 6 cm in Wandmitte) → keine Lichtlinie durch die Fuge
            float innen = ax ? (dz == p.Z0 ? 1f : -1f) : (dx == p.X0 ? 1f : -1f), off = -(0.03f + 0.01f + 0.01f);   // Bau/Welt R75: Haustür schlägt nach innen auf (OpenYaw) → Leiste AUSSEN vor dem Blatt, sonst schwenkt es durch
            Vector3 At(float u, float y) => new(dx + 0.5f + (ax ? u : innen * off), y, dz + 0.5f + (ax ? innen * off : u));
            foreach (float sgn in new[] { -1f, 1f })
                p.Props.Add((At(sgn * 0.46f, Y + 0.975f), ax ? new Vector3(0.04f, 1.95f, 0.02f) : new Vector3(0.02f, 1.95f, 0.04f), "Anschlagleiste", Mat.Wood));
            p.Props.Add((At(0, Y + 1.935f), ax ? new Vector3(0.96f, 0.04f, 0.02f) : new Vector3(0.02f, 0.04f, 0.96f), "Anschlagleiste", Mat.Wood));
        }
        // Bild-QS R1k P1 (Durchsicht über dem Türblatt): Blatt 1,92 m hoch, Öffnung 2,00 m. Zargen-Kopfstück 5 cm unter dem Sturz über die
        // ganze Wanddicke schließt den Streifen (Türblatt schlägt darunter an)
        void Zarge(int x, int z, int y, bool alongX)
            => p.Props.Add((new Vector3(x + 0.5f, y + 1.975f, z + 0.5f), alongX ? new Vector3(1.0f, 0.05f, 0.27f) : new Vector3(0.27f, 0.05f, 1.0f), "Tuerzarge", Mat.Wood));

        // Treppe (Lord 9.12. S13: Geschoss 4 Blöcke = 3 licht + 1 Decke) als U-Lauf 2 + 2 mit Podest auf 2 m im Flur rechts:
        // Lauf 1 an der Außenwand x 7 von z 8 nach z 7 (Antritt aus dem Flur vorn, x 7/z 9), Podest x 6–7/z 6, Lauf 2 x 6 von z 7 nach z 8,
        // Austritt oben x 6/z 9. Darunter massiv (Verschlag im Material des Laufs). Treppenloch nach Maßstab: ≥ 2,0 m Kopfhöhe über jeder Stufe.
        Set(7, Y, 8, StairRail, BMat.Holz, RiseRot(0, -1) | StairMirror, Part.Stuetze);
        Set(7, Y, 7, BShape.Block, BMat.Holz, 0, Part.Wand);
        Set(7, Y + 1, 7, StairRail, BMat.Holz, RiseRot(0, -1) | StairMirror, Part.Stuetze);
        foreach (int lx in new[] { 6, 7 }) { Set(lx, Y, 6, BShape.Block, BMat.Holz, 0, Part.Wand); Set(lx, Y + 1, 6, BShape.Block, BMat.Holz, 0, Part.Wand); }   // Podest
        for (int y = Y; y < Y + 2; y++) Set(6, y, 7, BShape.Block, BMat.Holz, 0, Part.Wand);
        Set(6, Y + 2, 7, StairRail, BMat.Holz, RiseRot(0, 1), Part.Stuetze);
        for (int y = Y; y < Y + 3; y++) Set(6, y, 8, BShape.Block, BMat.Holz, 0, Part.Wand);
        Set(6, Y + 3, 8, StairRail, BMat.Holz, RiseRot(0, 1), Part.Stuetze);
        // Lauf 2: Handlauf + Wange zur offenen Flurseite (x 6) und zur Seite über Lauf 1 (x 7)
        {
            var (hx, hz) = L(6, 7);
            p.Deko.Add((new Vector3(hx + 0.06f, Y + 2, hz), new Vector2(0, 1), "handlauf:2:2"));
            p.Deko.Add((new Vector3(hx - 0.016f, Y + 2, hz), new Vector2(0, 1), "handlauf:2:2:wange:nur"));
            // Seite x 7 nur über z 7–8 offen (darunter Lauf 1); ab z 8 liegt dort die Decke (7, 8) mit der Nischenbrüstung – kein doppeltes Geländer (R1k)
            p.Deko.Add((new Vector3(hx + 0.94f, Y + 2, hz), new Vector2(0, 1), "handlauf:1:1"));
            p.Deko.Add((new Vector3(hx + 1.016f, Y + 2, hz), new Vector2(0, 1), "handlauf:2:2:wange:nur"));   // Wange ganz: deckt die hohle Laufunterseite über Lauf 1 (Bild-QS R1k schwarzer Schlitz)
            // Lauf 1 (x 7, Antritt z 9 → z 7): Wandhandlauf an der Außenwand (Bild-QS R1j P1), Halter zur Wand (+x)
            var (wx, wz) = L(8, 9);
            p.Deko.Add((new Vector3(wx + 0.375f - 0.07f, Y, wz), new Vector2(0, -1), "handlauf:2:2:wand"));
        }
        // Brüstungen 1,0 m (Pfosten, Handlauf, Stäbe alle 12 cm, Fußleiste) an allen offenen Kanten: Podest zur Flurseite, Treppenloch im OG
        void Bruestung(float x0, float z0, float x1, float z1, float fy)
        {
            bool ax = MathF.Abs(x1 - x0) > MathF.Abs(z1 - z0);
            float len = ax ? x1 - x0 : z1 - z0;
            Vector3 At(float t, float h) => ax ? new Vector3(x0 + t, h, z0) : new Vector3(x0, h, z0 + t);
            Vector3 Sz(float a, float h, float q) => ax ? new Vector3(a, h, q) : new Vector3(q, h, a);
            foreach (float t in new[] { 0.04f, len / 2, len - 0.04f }) p.Props.Add((At(t, fy + 0.5f), Sz(0.08f, 1.0f, 0.08f), "Bruestung", Mat.Wood));
            p.Props.Add((At(len / 2, fy + 0.975f), Sz(len, 0.05f, 0.09f), "Bruestung", Mat.Wood));
            p.Props.Add((At(len / 2, fy + 0.06f), Sz(len, 0.08f, 0.06f), "Bruestung", Mat.Wood));
            for (float t = 0.16f; t < len - 0.1f; t += 0.12f) p.Litter.Add((At(t, fy + 0.5f), Sz(0.025f, 0.9f, 0.025f), "Bruestung", Mat.Wood));
        }
        {
            var (ox, oz) = L(0, 0);
            Bruestung(ox + 6.06f, oz + 5.65f, ox + 6.06f, oz + 7.0f, Y + 2);    // Podest zur Flurseite
            Bruestung(ox + 5.94f, oz + 5.65f, ox + 5.94f, oz + 9.0f, Up);       // OG: Lochkante zum Flur
            Bruestung(ox + 7.0f, oz + 8.06f, ox + 8.35f, oz + 8.06f, Up);       // OG: Nische x 7/z 8 zum Loch über Lauf 1
            Bruestung(ox + 7.06f, oz + 8.06f, ox + 7.06f, oz + 9.0f, Up);       // OG: Nische zum Austritt von Lauf 2
        }
        // Satteldach, First längs (z), Giebel zur Straße und nach hinten; Dachboden mit Giebelfenster vorn
        var keep = (p.X0, p.Z0, p.X1, p.Z1);
        var mats = (wandOG, wandOG, BMat.Putz, BMat.Holz, dach, PlinthMat, BMat.Holz);   // Dach Bitumenschindeln
        GableRoof(p, Roof, mats, false);
        var gw = L(4, D);
        if (p.Cells.TryGetValue((gw.Item1, Roof + 1, gw.Item2), out var gc) && gc.Part == Part.Giebel)
            p.Cells[(gw.Item1, Roof + 1, gw.Item2)] = new Cell(WindowFrame, BMat.Holz, 0, Part.Fenster);

        // Kamin (Lord 10.12. „versetzt/Türme“, Referenzen referenz/kamin_7days, Ober-QS S14 verschärft): Feuerstelle INNEN als geschlossener
        // Ziegelblock 3 × 1 × 2 (x 3–5, z 1) mit Brennzelle 1 × 1 × 1 mittig L(4,1) auf Fußbodenhöhe; Rückwand = Giebelwandzelle L(4,0) als
        // Ziegelblock, außen ein Schornstein 1 × 1 (L(4,−1)) in EINER Flucht vom Boden bis über den First. Außen ≥ 1 m freie Wand zu Laden/Tür.
        int ridge = Roof + W / 2;
        foreach (int lz in new[] { -1, 0 })
        {
            var (x, z) = L(4, lz);
            // Wandzelle L(4,0): nur bis Oberkante Feuerstelle Ziegel (Rückwand), darüber bleibt die normale Außenwand – innen kein Pfeiler über dem Kamin
            for (int y = Y - 1; y <= ridge + 1; y++) { if (lz == 0 && y > Y + 1) continue; Put(p, x, y, z, y > ridge - 1 && lz == -1 ? BShape.Schornstein : BShape.Block, PlinthMat, 0, Part.Wand); }
            if (lz == -1) p.Ground.Add((x, Y - 1, z));
        }
        {
            // Bild-QS R1j P1 „weißes Quadrat am Kamin“: Abdeckung im Schornsteinmaterial
            var (x, z) = L(4, -1); Put(p, x, ridge + 2, z, BShape.Platte, PlinthMat, 0, Part.Dach);
        }
        {
            // Feuerstelle innen: Wangen L(3,1)/L(5,1) und Sturz L(4,1) oben, Brennzelle L(4,1) unten frei (Boden = Decke/Fundament darunter)
            foreach (int lx in new[] { 3, 4, 5 })
                for (int y = Y; y <= Y + 1; y++)
                    if (!(lx == 4 && y == Y)) Set(lx, y, 1, BShape.Block, PlinthMat, 0, Part.Wand);
        }

        // Veranda über die ganze Front mit Pultdach, Holzpfosten, Geländer, Stufen vor der Tür
        int porch = FrontPorch(w, b, p);
        DoorSteps(w, b, p, BMat.Holz, PlinthMat, porch);
        // Gartentür hinten: zwei Holzstufen
        { var (x, z) = L(7, 0); StepsAt(w, p, (x, z), (0, -1), BMat.Holz, 0, PlinthMat); p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), new Vector2(0, -1), Y, false)); }

        Einrichtung(b, p, r);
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
        float X0 = p.X0, Z0 = p.Z0, fl = p.Yg, fu = p.Yg + Geschoss;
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
        // Feuerstelle = Ziegelblock 3 × 1 × 2 (Design), davor Holzsims über der Öffnung und Herdplatte (Referenz: geschlossener Block, Öffnung mittig, Sims)
        Prop(4.5f, fl + 1.05f, 2.07f, new Vector3(3.0f, 0.06f, 0.14f), "Kaminsims", Mat.Wood);
        Lit(4.5f, fl, 2.3f, new Vector3(1.8f, 0.03f, 0.6f), "Herdplatte", Mat.Concrete);
        // Ober-QS/Bild-QS R1f P1 (Hohlraumregel): gebrauchter Herdkamin – Ruß an Rückwand, Wangen und Decke der Brennzelle (oben dichter), Asche und Glutreste
        // am Boden. Ohne Kollision (Litter), die Brennzelle bleibt frei.
        void Farbe(float x, float y, float z, float r0, float g0, float b0, float rough, float sx, float sy, float sz, float yaw = 0, string art = "beton", string form = "", float kipp = 0)
            => p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), new Vector2(MathF.Sin(yaw), MathF.Cos(yaw)), FormattableString.Invariant($"farbe:{r0:0.000}:{g0:0.000}:{b0:0.000}:{rough:0.00}:{sx:0.000}:{sy:0.000}:{sz:0.000}:{art}:{form}:{kipp:0.0}")));
        // Ruß neutral dunkelgrau (sRGB 0,28 ≈ lin 0,065): Rückwand ganz, Wangen und Decke, Boden; Sturzunterseite in der Öffnung
        Farbe(4.5f, fl + 0.5f, 1.012f, 0.60f, 0.63f, 0.76f, 1f, 0.98f, 0.99f, 0.01f, 0, "ziegel");
        Farbe(4.012f, fl + 0.5f, 1.5f, 0.48f, 0.51f, 0.62f, 1f, 0.01f, 0.99f, 0.98f, 0, "ziegel");
        Farbe(4.988f, fl + 0.5f, 1.5f, 0.48f, 0.51f, 0.62f, 1f, 0.01f, 0.99f, 0.98f, 0, "ziegel");
        Farbe(4.5f, fl + 0.993f, 1.65f, 0.44f, 0.47f, 0.58f, 1f, 0.98f, 0.01f, 1.3f, 0, "ziegel");
        // Boden der Brennzelle und der Öffnung bis zur Vorderkante: Ruß mit Aschestaub (körnig, kein sauberer Ziegel)
        Farbe(4.5f, fl + 0.006f, 1.81f, 0.30f, 0.28f, 0.255f, 1f, 0.97f, 0.01f, 1.6f, 0, "koernig");
        // Asche: viele flache, ineinanderlaufende Kuppen (warmgrau, körnig); Holzkohle: kantige Einzelbrocken und zwei halb verbrannte
        // Scheitreste schräg in der Asche (Bild-QS R1h: keine Platten, kein Balken)
        var ar = new Rng(0xA5C4E);
        for (int i = 0; i < 11; i++)
        {
            float ax = 4.18f + (float)ar.Next() * 0.64f, az = 1.18f + (float)ar.Next() * 0.62f, sx = 0.14f + (float)ar.Next() * 0.22f;
            Farbe(ax, fl + 0.004f, az, 0.33f, 0.30f, 0.26f, 1f, sx, 0.06f + (float)ar.Next() * 0.07f, sx * (0.6f + (float)ar.Next() * 0.5f), (float)ar.Next() * 6.28f, "koernig", "haufen");
        }
        for (int i = 0; i < 9; i++)
        {
            float cx = 4.25f + (float)ar.Next() * 0.5f, cz = 1.25f + (float)ar.Next() * 0.45f, g = 0.05f + (float)ar.Next() * 0.05f;
            Farbe(cx, fl + 0.03f + g * 0.3f, cz, 0.17f, 0.15f, 0.13f, 0.9f, g * 1.4f, g * 0.8f, g, (float)ar.Next() * 6.28f, "koernig", "brocken", (float)ar.Next() * 40f - 20f);
        }
        // Scheitreste als längliche, kantige Kohlestücke (Bild-QS R1i: kein runder Zylinder)
        foreach (var (cx, cz, len, d, yaw) in new[] { (4.45f, 1.5f, 0.30f, 0.07f, 0.5f), (4.62f, 1.38f, 0.22f, 0.06f, -0.9f) })
            Farbe(cx, fl + 0.035f, cz, 0.18f, 0.16f, 0.14f, 0.9f, len, d, d * 1.2f, yaw, "koernig", "brocken", 8f);
        // Möbel, Deko, Lampen, Schläfer und Beute: Inneneinrichter (MusterhausEinrichtung.cs, 9.12.)
        MusterhausEinrichtung.Einrichten(b, p, r);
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
        // Gartenweg als ausgetretener Erdweg (Geländetextur wie im Vorbild, keine losen Platten; Ober-QS Prüfliste V)
        Bew("erde", gate + 0.5f, (fz1 + D + 3.2f) / 2, fz1 - D - 3.0f, 1.0f, 1f, 0f);

        // Einfahrt links: Kies, Mülltonnen an der Hauswand
        // Kiesfläche als Geländetextur (Erd-/Schotter-Decal wie die Wege im Vorbild, keine losen Kästen; Ober-QS Prüfliste V)
        Bew("erde", -1.5f, (fz1 + 1.4f) / 2, fz1 - 0.6f, 2.8f, 1f, 0f);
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
                // Einfahrt als Geländetextur in voller Breite (3 m), darin zwei ausgefahrene Spuren
                Bew("erde", -1.5f, fz1 + 1.25f, 0.9f, 2.9f, 1f, 0f);
                { var mm = (g0 + ze) / 2; Bew("erde", mm.X, mm.Y, (ze - g0).Length() + 1.2f, 2.9f, dir.Y, -dir.X); }
                foreach (float o in new[] { -0.7f, 0.7f })   // Fahrspuren (ausgefahrene Erde) bis auf die Straße
                {
                    var a = new Vector2(-1.5f + o, fz1 + 1); var m = g0 + quer * o; var e = ze + quer * o;
                    Bew("erde", a.X, (a.Y + m.Y) / 2, m.Y - a.Y, 0.55f, 1f, 0f);
                    var mid = (m + e) / 2; Bew("erde", mid.X, mid.Y, (e - m).Length() + 0.4f, 0.55f, dir.Y, -dir.X);
                }
            }
            var w0 = new Vector2(gate + 0.5f, fz1 + 1.5f);
            var (ww, wd) = Ziel(V(w0.X, w0.Y));
            if (wd < 40f)
            {
                var we = L(ww); var dir = (we - w0).Normalized();
                WegLaenge = 1.5f + (we - w0).Length();
                var mid = (w0 + we) / 2;
                Bew("erde", gate + 0.5f, fz1 + 1.25f, 0.6f, 1.0f, 1f, 0f);
                Bew("erde", mid.X, mid.Y, (we - w0).Length() + 0.6f, 1.0f, dir.Y, -dir.X);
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
        float h0 = p.Yg - 0.1f, h1 = p.Yg + Geschoss + StoreyCells;
        foreach (var (cx, cz, ox, oz) in new[] { (fx0, fz0, -1, -1), (fx1, fz0, 1, -1), (fx0, fz1, -1, 1), (fx1, fz1, 1, 1) })
            Add(new Vector3(cx + ox * 0.04f, (h0 + h1) / 2, cz + oz * 0.04f), new Vector3(0.2f, h1 - h0, 0.2f));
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
    static void OuterWalls(Plan p, int y0, BMat m, HashSet<(int, int)> doors, HashSet<(int, int)> wins, int hoehe = StoreyCells)
    {
        for (int y = y0; y < y0 + hoehe; y++)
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

    /// <summary>Wandbelag je Raum (Bild-QS R1j/R1k): jede Raumseite bekommt eine 8-mm-Verkleidung im Stoff des Raums, Tapete mit eigener
    /// Raumkennung (Muster und Wasserflecken je Raum verschieden, S-Vielfalt). Öffnungen bleiben frei: Außentüren/Fenster (lokale Zellen),
    /// Innentüren/Durchgänge, Kaminöffnung. Übergang bis zum Anstrich je Blockseite (Lord 9.12.).</summary>
    static void Verkleidung(Plan p, int y0, HashSet<(int, int)> doors, HashSet<(int, int)> wins, bool og)
    {
        const float T = 0.008f;
        var innenTueren = og ? new HashSet<(int, int)> { (2, 5), (5, 5), (3, 7), (4, 6) } : new HashSet<(int, int)> { (2, 5), (5, 5), (4, 6) };
        // Räume: Innenflächen (x0, z0, x1, z1), Stoff, Raumkennung (Tapetenmuster)
        var raeume = og
            ? new[] { (0.625f, 0.625f, 4.375f, 5.375f, "Tapete", 2), (4.625f, 0.625f, 8.375f, 5.375f, "Kinder", 3), (0.625f, 5.625f, 4.375f, 7.375f, "Tapete", 4),
                      (0.625f, 7.625f, 4.375f, 10.375f, "PutzBad", 0), (4.625f, 5.625f, 8.375f, 10.375f, "Tapete", 4) }
            : new[] { (0.625f, 0.625f, 8.375f, 5.375f, "Tapete", 1), (0.625f, 5.625f, 4.375f, 10.375f, "PutzKueche", 0), (4.625f, 5.625f, 8.375f, 10.375f, "Vertaefelung", 0) };
        foreach (var (rx0, rz0, rx1, rz1, stoff, rid) in raeume)
            // Seiten: (entlang x?, Fläche, Richtung nach innen, von, bis)
            foreach (var (alongX, fest, innen, u0, u1) in new[] { (true, rz0, 1f, rx0, rx1), (true, rz1, -1f, rx0, rx1), (false, rx0, 1f, rz0, rz1), (false, rx1, -1f, rz0, rz1) })
            {
                int wand = (int)MathF.Floor(fest - innen * 0.1f);   // Wandzelle hinter der Fläche
                bool aussen = alongX ? wand == 0 || wand == D : wand == 0 || wand == W;
                int baender = !og && stoff == "Vertaefelung" ? 4 : 3;   // EG-Flur: auch im Deckenband, das man im Treppenloch sieht
                for (int dy = 0; dy < baender; dy++)
                {
                    float start = 0; bool offen = false;
                    void Emit(float end)
                    {
                        if (!offen || end - start < 0.01f) return;
                        float mid = (start + end) / 2, len = end - start, n = fest + innen * (T / 2 + 0.001f);
                        var pos = new Vector3(p.X0 + (alongX ? mid : n), y0 + dy + 0.5f, p.Z0 + (alongX ? n : mid));
                        var size = alongX ? new Vector3(len, 1f, T) : new Vector3(T, 1f, len);
                        // Putz gestrichen (Scan mittelgrau, wirkte roh wie Beton): Küche cremeweiß, Bad hell blaugrau
                        // Kinderzimmer (Ober-QS R1m Auflage: deutlich anders als Eltern, Tönung auf Tapete wirkte kaum): unten Vertäfelung, darüber
                        // Putz in hellem Mintgrün gestrichen
                        bool kiUnten = stoff == "Kinder" && dy == 0;
                        var c = stoff switch { "PutzKueche" => (1.62f, 1.50f, 1.22f), "PutzBad" => (1.45f, 1.55f, 1.62f), "Kinder" => kiUnten ? (1f, 1f, 1f) : (1.20f, 1.55f, 1.30f), _ => (1f, 1f, 1f) };
                        var bm = stoff == "Kinder" ? (kiUnten ? "Vertaefelung" : "Putz") : stoff.StartsWith("Putz") ? "Putz" : stoff;
                        p.Deko.Add((pos, new Vector2(0, 1), FormattableString.Invariant($"farbe:{c.Item1:0.000}:{c.Item2:0.000}:{c.Item3:0.000}:0.90:{size.X:0.000}:{size.Y:0.000}:{size.Z:0.000}:bmat_{bm}_{rid}")));
                    }
                    for (float a = u0; a < u1 - 0.001f;)
                    {
                        float b = MathF.Min(MathF.Floor(a * 2 + 0.001f) / 2 + 0.5f, u1);
                        int cell = (int)MathF.Floor(a + 0.001f);
                        var key = alongX ? (cell, wand) : (wand, cell);
                        bool zu = aussen
                            ? (doors.Contains(key) && dy < 2) || (wins.Contains(key) && dy == 1) || (!og && alongX && wand == 0 && cell == 4 && dy == 0)   // Kaminöffnung
                            : innenTueren.Contains(key) && dy < 2;
                        if (!zu != offen) { Emit(a); offen = !zu; start = a; }
                        a = b;
                    }
                    Emit(u1);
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
