using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Gemeinsame Bausteine der Gewerbebauten (POI-Plan P3, POI-Bauer 2: Laden, Supermarkt, Werkstatt, Raststätte; lordsurvival/poi/BAUANLEITUNG.md).
/// Nur Katalogblöcke mit Spielerstatik, Öffnungen aus ganzen Blöcken (MASSSTAB 3.2): Tür 1 × 2, Doppeltür 2 × 2, Fenster 1 × 1 über 1,0 m Brüstung,
/// Tor 3 × 3 bis 5 × 3. Schaufenster sind Bänder aus 1 × 1-Fenstern (Sprossen-/Querteilung), bei Hallen zwei Reihen übereinander.
/// Einbauten (Regale, Tresen, Werkbänke, Hebebühne) sind Katalogblöcke (Part.Insel), Waren und Kleinkram Teile (Plan.Props).
/// Der Zustand (ApplyState, Settle) läuft danach in PoiBlocks.Design; Einbauten werden hier schon je Zustand ausgedünnt.
/// </summary>
internal static class Gewerbe
{
    /// <summary>Öffnungsart einer Wandzelle.</summary>
    public enum Op : byte { Wand, Tuer, Fenster, Schau, Tor, Frei }

    /// <summary>Arbeitszustand eines Entwurfs.</summary>
    public sealed class Bau
    {
        public WorldGen W; public Building B; public PoiBlocks.Plan P; public Rng R;
        public int X0, Z0, X1, Z1, Yg;
        /// <summary>Geschosshöhe in Zellen (Laden 3, Hallen 4–5).</summary>
        public int H = PoiBlocks.StoreyCells;
        public BMat Wall = BMat.Ziegel, Corner = BMat.Ziegel, Inner = BMat.Putz, Ceil = BMat.Stahlbeton, Roof = BMat.Beton, Found = BMat.Beton, Floor = BMat.Beton;
        /// <summary>Öffnungen je (Seite, Lage entlang der Seite); fehlt ein Eintrag, ist dort Wand.</summary>
        public readonly Dictionary<(int side, int u), Op> Spec = new();
        /// <summary>Schaufenster: Anzahl Glasreihen (1 = 1,0–2,0 m, 2 = 1,0–3,0 m) und Fensterform.</summary>
        public int ShopRows = 1;
        public string ShopFrame = "sf_q_m";
        public int GateH = 3;
        /// <summary>Belegte Bodenzellen (Einbauten, Kisten) und frei zu haltende Laufwege.</summary>
        public readonly HashSet<(int x, int z)> Used = new(), Keep = new();
        public PoiState State => P.State;
        public bool Intakt => P.State == PoiState.Intakt;
        public bool Ruine => P.State == PoiState.Ruine;
        public (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) Mats => (Wall, Corner, Inner, Ceil, Roof, Found, Floor);
        public int Top => Yg + H;
        /// <summary>Tankstelle (Lord 12.12. t45u): Außen- und Innenwände aus vollen 1×1×1-Blöcken statt ¼-m-Wand auf Zellmitte.</summary>
        public bool Voll;
        /// <summary>Abstand Zellmitte → Wandfläche der Nachbarzelle: alt 0,375 m in die dünne Wand, bei Vollblöcken genau an der Zellgrenze (−0,36).</summary>
        public float Rand(float alt) => Voll ? alt - 0.36f : alt;
    }

    public static Bau Start(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
        => new() { W = w, B = b, P = p, R = r, X0 = p.X0, Z0 = p.Z0, X1 = p.X1, Z1 = p.Z1, Yg = p.Yg };

    /// <summary>Nur Raster aus dem Gebäude (Planung im Generator, ohne Plan): gleiche Zellen wie PoiBlocks.Design.</summary>
    public static Bau FromBuilding(Building b)
    {
        var fp = b.Footprint;
        int x0 = (int)MathF.Round(fp.Position.X - 0.5f), z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        return new Bau { B = b, X0 = x0, Z0 = z0, X1 = x0 + (int)MathF.Round(b.Size.X), Z1 = z0 + (int)MathF.Round(b.Size.Y), Yg = (int)MathF.Round(b.GroundY) };
    }

    /// <summary>Weitere Türen bekommen ein Türblatt (Plan.Leaves); die Haupttür baut PoiBlocks.Build. Gut erhalten stehen sie offen (Flucht).</summary>
    public static void Leaves(Bau g)
    {
        bool first = true;
        foreach (var o in g.B.Openings.Where(o => o.Door))
        {
            if (first) { first = false; continue; }
            if (!g.Intakt && g.R.Chance(0.5)) continue;   // zerstört: Türblatt fehlt zur Hälfte
            if (g.Ruine) continue;
            g.P.Leaves.Add((o.Pos, o.Out, g.Yg, g.Intakt || g.R.Chance(0.5)));
        }
    }

    // ------------------------------------------------------------------ Seiten und Raster

    /// <summary>Normale nach außen (Seite wie DoorSide: 0 −z, 1 +x, 2 +z, 3 −x).</summary>
    public static (int x, int z) Out(int side) => side switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
    public static Vector2 OutV(int side) { var o = Out(side); return new Vector2(o.x, o.z); }
    public static bool AlongX(int side) => side is 0 or 2;
    public static int Lo(Bau g, int side) => AlongX(side) ? g.X0 : g.Z0;
    public static int Hi(Bau g, int side) => AlongX(side) ? g.X1 : g.Z1;
    /// <summary>Wandzelle der Seite an der Lage u (u = x bei Nord/Süd, z bei Ost/West).</summary>
    public static (int x, int z) WallCell(Bau g, int side, int u) => side switch { 0 => (u, g.Z0), 2 => (u, g.Z1), 1 => (g.X1, u), _ => (g.X0, u) };
    /// <summary>Zelle k Schritte innen vor der Wand (k = 1 erste Innenzelle).</summary>
    public static (int x, int z) Inward(Bau g, int side, int u, int k) { var c = WallCell(g, side, u); var o = Out(side); return (c.x - o.x * k, c.z - o.z * k); }
    public static int WallRot(int side) => AlongX(side) ? 0 : 1;
    /// <summary>Tiefe des Gebäudes quer zur Seite (Zellen zwischen den Wandmitten).</summary>
    public static int Depth(Bau g, int side) => AlongX(side) ? g.Z1 - g.Z0 : g.X1 - g.X0;
    public static int Width(Bau g, int side) => Hi(g, side) - Lo(g, side);
    /// <summary>Lage auf der Tiefenachse k Zellen hinter der Wand side (k = 0 Wand).</summary>
    public static int DepthAt(Bau g, int side, int k) => side switch { 0 => g.Z0 + k, 2 => g.Z1 - k, 1 => g.X1 - k, _ => g.X0 + k };
    /// <summary>Raum der Building.Cuts, in dem eine Zelle liegt.</summary>
    public static int RoomAt(Bau g, int x, int z) => g.B.RoomOf(new Vector2(x + 0.5f, z + 0.5f));
    /// <summary>Eigener Zufallsstrom je Gebäude (Lage), unabhängig vom Aufrufer: gleiche Variante in Generator und Entwurf.</summary>
    public static Rng Seeded(Building b, ulong salt) => new(Rng.Mix(((ulong)(uint)MathF.Round(b.Center.X * 2) << 32) ^ (uint)MathF.Round(b.Center.Y * 2), salt));

    public static void Set(Bau g, int side, int u, Op op) => g.Spec[(side, u)] = op;
    public static Op Get(Bau g, int side, int u) => g.Spec.TryGetValue((side, u), out var o) ? o : Op.Wand;

    /// <summary>Fenster gleichmäßig über eine Seite verteilen (nie an den Ecken, nie neben einer Tür oder einem Tor).</summary>
    public static void Windows(Bau g, int side, int every, int from = -1, int to = -1)
    {
        int lo = Lo(g, side), hi = Hi(g, side);
        int a = from < 0 ? lo + 1 : from, e = to < 0 ? hi - 1 : to;
        int n = Math.Max(1, (e - a + 1) / every);
        for (int i = 0; i < n; i++)
        {
            int u = a + (int)MathF.Round((i + 0.5f) * (e - a + 1) / n - 0.5f);
            if (u <= lo || u >= hi) continue;
            if (NearOpening(g, side, u)) continue;
            Set(g, side, u, Op.Fenster);
        }
    }

    public static bool NearOpening(Bau g, int side, int u)
    {
        for (int d = -1; d <= 1; d++) { var o = Get(g, side, u + d); if (o is Op.Tuer or Op.Tor) return true; }
        return false;
    }

    // ------------------------------------------------------------------ Planung (Öffnungen, Räume)

    /// <summary>Öffnungen und Räume für den Generator: Türen und Fenster aus der Fassadenliste, Trennwände (Cuts) aus den Einbaulinien.
    /// Wird idempotent am Anfang des Entwurfs gesetzt (bis der Planungshaken im Generator steht).</summary>
    public static void PublishOpenings(Bau g)
    {
        var b = g.B;
        b.Openings.Clear();
        foreach (var ((side, u), op) in g.Spec.OrderBy(kv => kv.Key))
        {
            if (op is not (Op.Tuer or Op.Fenster or Op.Schau)) continue;
            var c = WallCell(g, side, u);
            b.Openings.Add(new Opening(new Vector2(c.x + 0.5f, c.z + 0.5f), OutV(side), op == Op.Tuer));
        }
        // Haupttür zuerst (Türblatt, Fluchtspuren, Vorschau-Innenansicht)
        var main = b.Openings.Where(o => o.Door).OrderBy(o => SideOf(o) == b.DoorSide ? 0 : 1).ToList();
        var rest = b.Openings.Where(o => !o.Door).ToList();
        b.Openings.Clear(); b.Openings.AddRange(main); b.Openings.AddRange(rest);
    }

    private static int SideOf(Opening o) => MathF.Abs(o.Out.Y) > 0.5f ? (o.Out.Y < 0 ? 0 : 2) : (o.Out.X > 0 ? 1 : 3);

    /// <summary>Trennwände parallel zueinander (wie Building.Cuts): Lage als Zellindex, Durchgang als Zellindex quer dazu.</summary>
    public static void SetRooms(Bau g, bool cutX, IList<int> cuts, IList<int> doors, params RoomKind[] kinds)
    {
        var b = g.B;
        b.CutX = cutX;
        b.Cuts = cuts.Select(c => c + 0.5f).ToArray();
        b.InnerDoor = doors.Select(d => d + 0.5f).ToArray();
        b.RoomKinds = kinds.Length == cuts.Count + 1 ? kinds : Enumerable.Repeat(RoomKind.Laden, cuts.Count + 1).ToArray();
        for (int k = 0; k < cuts.Count; k++)
        {
            // Durchgang frei halten (beidseitig eine Zelle)
            for (int d = -1; d <= 1; d++) g.Keep.Add(cutX ? (cuts[k] + d, doors[k]) : (doors[k], cuts[k] + d));
        }
    }

    // ------------------------------------------------------------------ Rohbau

    /// <summary>Fundament, Außenwände mit Öffnungen, Ecken, Trennwände. Fenster: Brüstung 1,0 m, Rahmen mit Glas, Sturz aus ganzen Blöcken.</summary>
    public static void Shell(Bau g)
    {
        var p = g.P;
        PoiBlocks.Foundation(g.W, p, g.X0, g.Z0, g.X1, g.Z1, g.Found, g.Floor);
        var winFrame = PoiBlocks.WindowFrame;
        int shopId = Blocks.Find(g.ShopFrame);
        var shop = shopId >= 0 ? (BShape)shopId : winFrame;
        var wMid = g.Voll ? BShape.Block : PoiBlocks.WallMid; var wEck = g.Voll ? BShape.Block : PoiBlocks.WallCorner; var wInnen = g.Voll ? BShape.Block : BShape.Wand;
        for (int dy = 0; dy < g.H; dy++)
        {
            int y = g.Yg + dy;
            // Ecken
            foreach (var (x, z) in new[] { (g.X0, g.Z0), (g.X1, g.Z0), (g.X1, g.Z1), (g.X0, g.Z1) })
            {
                int cr = x == g.X0 ? (z == g.Z0 ? 0 : 3) : (z == g.Z0 ? 1 : 2);
                PoiBlocks.Put(p, x, y, z, wEck, g.Corner, g.Voll ? 0 : cr, PoiBlocks.Part.Ecke);
            }
            for (int side = 0; side < 4; side++)
            {
                int rot = WallRot(side);
                for (int u = Lo(g, side) + 1; u < Hi(g, side); u++)
                {
                    var (x, z) = WallCell(g, side, u);
                    switch (Get(g, side, u))
                    {
                        case Op.Frei: break;
                        case Op.Tuer:
                            if (dy >= 2) PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Wand);
                            break;
                        case Op.Tor:
                            if (dy >= g.GateH) PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Wand);   // Sturz aus ganzen Blöcken
                            break;
                        case Op.Fenster:
                            if (dy == 0) PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Fensterbank);
                            else if (dy == 1) PoiBlocks.Put(p, x, y, z, winFrame, BMat.Holz, rot, PoiBlocks.Part.Fenster);
                            else PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Wand);
                            break;
                        case Op.Schau:
                            if (dy == 0) PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Fensterbank);
                            else if (dy <= g.ShopRows) PoiBlocks.Put(p, x, y, z, shop, BMat.Holz, rot, PoiBlocks.Part.Fenster);
                            else PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Wand);
                            break;
                        default:
                            PoiBlocks.Put(p, x, y, z, wMid, g.Wall, g.Voll ? 0 : rot, PoiBlocks.Part.Wand);
                            break;
                    }
                }
            }
        }
        // Laufweg hinter jeder Tür frei halten
        foreach (var ((side, u), op) in g.Spec)
            if (op is Op.Tuer or Op.Tor)
                for (int k = 1; k <= 2; k++) for (int d = -1; d <= 1; d++) g.Keep.Add(Inward(g, side, u + d, k));
        // Trennwände (Wand auf der Zellmitte, Durchgang 1 × 2)
        var b = g.B;
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            int cut = (int)MathF.Floor(b.Cuts[k]), door = (int)MathF.Floor(b.InnerDoor[k]);
            for (int dy = 0; dy < g.H; dy++)
            {
                int y = g.Yg + dy;
                if (b.CutX) for (int z = g.Z0 + 1; z < g.Z1; z++) { if (z == door && dy < 2) continue; PoiBlocks.Put(p, cut, y, z, wInnen, g.Inner, g.Voll ? 0 : 1, PoiBlocks.Part.Innenwand); }
                else for (int x = g.X0 + 1; x < g.X1; x++) { if (x == door && dy < 2) continue; PoiBlocks.Put(p, x, y, cut, wInnen, g.Inner, 0, PoiBlocks.Part.Innenwand); }
            }
            for (int i = (b.CutX ? g.Z0 : g.X0) + 1; i < (b.CutX ? g.Z1 : g.X1); i++) g.Used.Add(b.CutX ? (cut, i) : (i, cut));
        }
        // Außenwandzellen sind keine Stellflächen
        for (int x = g.X0; x <= g.X1; x++) { g.Used.Add((x, g.Z0)); g.Used.Add((x, g.Z1)); }
        for (int z = g.Z0; z <= g.Z1; z++) { g.Used.Add((g.X0, z)); g.Used.Add((g.X1, z)); }
    }

    /// <summary>Außentreppen vor allen Türen (Sockel über 0,35 m), Rampe vor Toren.</summary>
    public static void Steps(Bau g)
    {
        foreach (var ((side, u), op) in g.Spec.OrderBy(kv => kv.Key))
        {
            var c = WallCell(g, side, u);
            if (op == Op.Tuer) PoiBlocks.StepsAt(g.W, g.P, c, Out(side), g.Found, 0, g.Found);
            else if (op == Op.Tor)
            {
                // flache Rampe statt Stufen, wenn das Gelände knapp unter dem Boden liegt (Nachtrag H), sonst Stufen
                var o = Out(side); int rx = c.x + o.x, rz = c.z + o.z;
                float ground = PoiBlocks.PreviewPlinth is float pp ? g.Yg - pp : MinH(g.W, rx, rz);
                if (g.P.Cells.ContainsKey((rx, g.Yg - 1, rz))) continue;
                if (g.Yg - ground <= 0.5f)
                {
                    PoiBlocks.Put(g.P, rx, g.Yg - 1, rz, PoiBlocks.Plate(4, 8), g.Found, PoiBlocks.RiseRot(-o.x, -o.z), PoiBlocks.Part.Fundament);
                    PoiBlocks.Column(g.W, g.P, rx, g.Yg - 1, rz, g.Found);
                }
                else PoiBlocks.StepsAt(g.W, g.P, c, o, g.Found, 0, g.Found);
            }
        }
    }

    public static float MinH(WorldGen w, int x, int z) => MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));

    // ------------------------------------------------------------------ Dächer, Fassade

    /// <summary>Flachdach: Decke als Platte, Attika aus Wandmaterial; an der Front optional eine erhöhte Schaufassade (Vorbild: Ladenzeilen mit
    /// hochgezogener Front), in der Mitte eine Stufe höher. Abdeckung der Attika als halbe Blöcke.</summary>
    public static void FlatRoof(Bau g, int frontSide = -1, int frontRise = 0)
    {
        var p = g.P; int y0 = g.Top;
        for (int x = g.X0; x <= g.X1; x++)
            for (int z = g.Z0; z <= g.Z1; z++)
            {
                bool edge = x == g.X0 || x == g.X1 || z == g.Z0 || z == g.Z1;
                if (edge) PoiBlocks.Put(p, x, y0, z, BShape.Block, g.Wall, 0, PoiBlocks.Part.Dach);
                else PoiBlocks.Put(p, x, y0, z, BShape.Platte, g.Ceil, 0, PoiBlocks.Part.Decke);
            }
        if (frontSide < 0 || frontRise <= 0) return;
        int lo = Lo(g, frontSide), hi = Hi(g, frontSide), mid = (lo + hi) / 2, half = Math.Max(1, (hi - lo) / 5);
        for (int u = lo; u <= hi; u++)
        {
            var (x, z) = WallCell(g, frontSide, u);
            int rise = frontRise + (Math.Abs(u - mid) <= half ? 1 : 0);
            for (int k = 1; k <= rise; k++) PoiBlocks.Put(p, x, y0 + k, z, BShape.Block, g.Wall, 0, PoiBlocks.Part.Dach);
        }
    }

    /// <summary>Gesims (Scheinfassade): vorspringende Leiste über die ganze Front an der Oberkante (y = Oberkante der obersten Zellreihe)
    /// bzw. schmales Band (band = true). Deko-Teil an der Wand, hält an der Wand.</summary>
    public static void Cornice(Bau g, int side, float y, bool band = false)
    {
        var o = OutV(side); bool ax = AlongX(side);
        int lo = Lo(g, side), hi = Hi(g, side);
        var c0 = WallCell(g, side, lo); var c1 = WallCell(g, side, hi);
        var mid = (new Vector2(c0.x + 0.5f, c0.z + 0.5f) + new Vector2(c1.x + 0.5f, c1.z + 0.5f)) / 2;
        float len = hi - lo + 1 + (band ? 0f : 0.3f);
        float depth = band ? 0.12f : 0.3f, h = band ? 0.08f : 0.2f;
        var at = mid + o * (0.5f + depth / 2);
        var sz = ax ? new Vector3(len, h, depth) : new Vector3(depth, h, len);
        g.P.Props.Add((new Vector3(at.X, y - h / 2, at.Y), sz, "Gesims", Mat.Facade));
        if (!band) g.P.Props.Add((new Vector3(at.X, y - h - 0.06f, at.Y) - new Vector3(o.X, 0, o.Y) * 0.08f, ax ? new Vector3(len - 0.1f, 0.1f, depth - 0.12f) : new Vector3(depth - 0.12f, 0.1f, len - 0.1f), "Gesims", Mat.Facade));
    }

    /// <summary>Markise bzw. Vordach über einer Fassade (Blech, steigt zur Wand, Unterkante am Rand ≥ 2,20 m wie Maßstab M-35), von u0 bis u1.</summary>
    public static void Awning(Bau g, int side, int u0, int u1, int depth = 1)
    {
        var o = Out(side);
        int rise = PoiBlocks.RiseRot(-o.x, -o.z);
        for (int u = u0; u <= u1; u++)
        {
            var c = WallCell(g, side, u);
            for (int k = 1; k <= depth; k++)
            {
                var plate = depth == 1 ? PoiBlocks.Plate(4, 8) : k == 1 ? PoiBlocks.Plate(6, 8) : PoiBlocks.Plate(4, 6);
                PoiBlocks.Put(g.P, c.x + o.x * k, g.Top - 1, c.z + o.z * k, plate, BMat.Blech, rise, PoiBlocks.Part.Vordach);
            }
        }
    }

    /// <summary>Vordach auf Stützen vor einer Fassade (Raststätte, Werkstatt): Stahlstützen an den Enden und alle 4 m, Platten flach auf 3,0 m.</summary>
    public static void Canopy(Bau g, int side, int u0, int u1, int depth)
    {
        var o = Out(side);
        for (int u = u0; u <= u1; u++)
        {
            var c = WallCell(g, side, u);
            for (int k = 1; k <= depth; k++)
            {
                int x = c.x + o.x * k, z = c.z + o.z * k;
                PoiBlocks.Put(g.P, x, g.Yg + 3, z, BShape.Platte, BMat.Blech, 0, PoiBlocks.Part.Vordach);
                bool post = k == depth && (u == u0 || u == u1 || (u - u0) % 4 == 0) && !NearOpening(g, side, u);
                if (post)
                {
                    // Stütze bis ins Gelände (Fundament darunter), sichtbar nur die Stahlsäule
                    PoiBlocks.Column(g.W, g.P, x, g.Yg - 1, z, g.Found);
                    PoiBlocks.Put(g.P, x, g.Yg - 1, z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
                    for (int y = g.Yg; y < g.Yg + 3; y++) PoiBlocks.Put(g.P, x, y, z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
                }
            }
        }
    }

    /// <summary>Firmenschild über der Tür bzw. dem Schaufenster: Tafel mit Rahmen und Schriftband aus Teilen, vor der Sturzzone (2,2–2,8 m).</summary>
    public static void Sign(Bau g, int side, int u0, int u1, Mat board, Mat letters, float yc = -1)
    {
        var o = OutV(side); var along = AlongX(side) ? new Vector2(1, 0) : new Vector2(0, 1);
        var c0 = WallCell(g, side, u0); var c1 = WallCell(g, side, u1);
        var mid = (new Vector2(c0.x + 0.5f, c0.z + 0.5f) + new Vector2(c1.x + 0.5f, c1.z + 0.5f)) / 2 + o * (g.Voll ? 0.545f : 0.17f);
        float len = (u1 - u0 + 1) - 0.2f, y = yc > 0 ? yc : g.Top - 0.5f;
        if (yc >= g.Top && !g.Voll) mid += o * 0.4f;   // vor der Attika (voller Block) statt vor der ¼-m-Wand
        Vector3 S(float l, float h, float t) => AlongX(side) ? new Vector3(l, h, t) : new Vector3(t, h, l);
        if (g.B.State == PoiState.Ruine)
        {
            // Ruine: Wand darunter ist weg, das Schild liegt heruntergefallen vor der Front (nichts schwebt)
            var fall = mid + o * 1.4f;
            float gy = g.W != null ? MathF.Max(g.W.Height(fall.X, fall.Y), g.Yg - 0.12f) : g.Yg;
            g.P.Props.Add((new Vector3(fall.X, gy + 0.03f, fall.Y), S(len, 0.06f, 0.55f), "Schild", board));
            g.P.Props.Add((new Vector3(fall.X + along.X * 0.3f, gy + 0.08f, fall.Y + along.Y * 0.3f), S(len * 0.6f, 0.05f, 0.08f), "Schild", Mat.Steel));
            return;
        }
        g.P.Props.Add((new Vector3(mid.X, y, mid.Y), S(len, 0.55f, 0.06f), "Schild", board));
        g.P.Props.Add((new Vector3(mid.X, y + 0.3f, mid.Y), S(len + 0.06f, 0.05f, 0.08f), "Schild", Mat.Steel));
        g.P.Props.Add((new Vector3(mid.X, y - 0.3f, mid.Y), S(len + 0.06f, 0.05f, 0.08f), "Schild", Mat.Steel));
        // Schriftband: Buchstabenblöcke in unregelmäßiger Folge (Wortbild, nicht lesbar)
        int n = Math.Max(3, (int)(len / 0.32f)) - 2;
        var rr = new Rng(Rng.Mix((ulong)(c0.x * 73856093 ^ c0.z * 19349663), 0x5C1D));
        for (int i = 0; i < n; i++)
        {
            if (rr.Chance(0.15)) continue;   // Wortabstand
            float t = (i + 1f) / (n + 1) - 0.5f;
            var at = mid + along * t * len + o * 0.04f;
            float h = rr.Range(0.22f, 0.3f);
            g.P.Props.Add((new Vector3(at.X, y, at.Y), S(0.18f, h, 0.03f), "Schild", letters));
        }
        if (!g.Intakt)
        {
            // zerstört: Schild hängt schief (eine Ecke abgerissen) – als abgesacktes Teilstück
            var at = mid + along * (len * 0.3f);
            g.P.Props.Add((new Vector3(at.X, y - 0.45f, at.Y), S(len * 0.3f, 0.5f, 0.05f), "Schild", board));
        }
    }

    /// <summary>Schornstein aus Ziegel an einer Innenzelle durch Decke und Dach bis 1 m über die höchste Dachzelle dieser Säule.</summary>
    public static void Flue(Bau g, int x, int z, int fromY)
    {
        int top = g.P.Cells.Keys.Where(k => k.x == x && k.z == z).Select(k => k.y).DefaultIfEmpty(g.Top).Max();
        top = Math.Max(top, g.P.Cells.Keys.Where(k => Math.Abs(k.x - x) <= 1 && Math.Abs(k.z - z) <= 1 && k.y >= g.Top).Select(k => k.y).DefaultIfEmpty(g.Top).Max());
        for (int y = fromY; y <= top + 1; y++) PoiBlocks.Put(g.P, x, y, z, BShape.Schornstein, BMat.Ziegel, 0, PoiBlocks.Part.Dach);
        PoiBlocks.Put(g.P, x, top + 2, z, BShape.Platte, BMat.Beton, 0, PoiBlocks.Part.Dach);
    }

    /// <summary>Hallenstützen (Stahl) dort, wo die Decke weiter als ihre Spannweite von Wand, Trennwand oder Stütze entfernt ist
    /// (gleiche Regel wie Settle: +1 je Zelle seitlich). Setzt Stützen an die jeweils fernste Zelle, bis alles trägt.</summary>
    public static int Columns(Bau g, BMat ceil, Func<int, int, bool> avoid = null)
    {
        int span = BaseBuilder.Span(ceil), n = 0;
        var cols = new List<(int x, int z)>();
        for (int it = 0; it < 64; it++)
        {
            // Quellen: Wand bis zum Boden trägt mit 0; Wand über Fenster, Tür oder Tor hängt selbst seitlich am Pfeiler (Sturz), zählt mit 2
            var dist = new Dictionary<(int, int), int>();
            var buckets = new List<(int x, int z)>[64];
            void Push((int x, int z) k, int d) { if (dist.TryGetValue(k, out int o) && o <= d) return; dist[k] = d; (buckets[Math.Min(d, 63)] ??= new()).Add(k); }
            for (int x = g.X0; x <= g.X1; x++)
                for (int z = g.Z0; z <= g.Z1; z++)
                {
                    bool rim = x == g.X0 || x == g.X1 || z == g.Z0 || z == g.Z1;
                    bool inner = cols.Contains((x, z)) || (g.P.Cells.TryGetValue((x, g.Top - 1, z), out var c) && c.Part is PoiBlocks.Part.Innenwand or PoiBlocks.Part.Stuetze);
                    if (!rim && !inner) continue;
                    bool solid = g.P.Cells.TryGetValue((x, g.Yg + 1, z), out var lc) && lc.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Stuetze;
                    Push((x, z), solid || cols.Contains((x, z)) ? 0 : 2);
                }
            for (int d = 0; d < 63; d++)
            {
                if (buckets[d] == null) continue;
                foreach (var (x, z) in buckets[d])
                {
                    if (dist[(x, z)] != d) continue;
                    foreach (var (nx, nz) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
                        if (nx > g.X0 && nx < g.X1 && nz > g.Z0 && nz < g.Z1) Push((nx, nz), d + 1);
                }
            }
            var far = dist.Where(kv => kv.Value > span && (avoid == null || !avoid(kv.Key.Item1, kv.Key.Item2))).OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key).ToList();
            if (far.Count == 0)
            {
                // nur noch frei zu haltende Zellen zu weit weg: Stütze an die nächstgelegene erlaubte Zelle daneben
                var bad = dist.Where(kv => kv.Value > span).Select(kv => kv.Key).ToList();
                if (bad.Count == 0) break;
                far = dist.Keys.Where(k => avoid == null || !avoid(k.Item1, k.Item2)).Where(k => k.Item1 > g.X0 && k.Item1 < g.X1 && k.Item2 > g.Z0 && k.Item2 < g.Z1 && !cols.Contains(k))
                    .OrderBy(k => bad.Min(c => Math.Abs(c.Item1 - k.Item1) + Math.Abs(c.Item2 - k.Item2))).ThenBy(k => k).Take(1).ToList();
                if (far.Count == 0) break;
            }
            var at = far[0];
            cols.Add(at);
            for (int y = g.Yg; y < g.Top; y++) PoiBlocks.Put(g.P, at.Item1, y, at.Item2, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
            g.Used.Add(at); n++;
        }
        return n;
    }

    // ------------------------------------------------------------------ Einbauten

    /// <summary>Drehung (Gieren), bei der die lokale Richtung loc nach want zeigt.</summary>
    public static int Yaw(Vector3 loc, (int x, int z) want)
    {
        for (int r = 0; r < 4; r++)
        {
            var d = Blocks.RotateDir(loc, r);
            if (MathF.Round(d.X) == want.x && MathF.Round(d.Z) == want.z) return r;
        }
        return 0;
    }

    public static bool Free(Bau g, int x, int z) => x > g.X0 && x < g.X1 && z > g.Z0 && z < g.Z1 && !g.Used.Contains((x, z)) && !g.Keep.Contains((x, z))
        && !(g.P.HasShaft && g.P.ShaftCells.Grow(1f).HasPoint(new Vector2(x + 0.5f, z + 0.5f)));

    /// <summary>Katalog-Einbau (Regal, Tresen …) auf Bodenzelle, h Zellen hoch; Rückseite (lokal +z) zeigt nach back.</summary>
    public static bool Fixture(Bau g, int x, int z, string key, BMat m, (int x, int z) back, int h = 1, string extraKey = null)
    {
        int id = Blocks.Find(key);
        if (id < 0 || !Free(g, x, z)) return false;
        int rot = Yaw(new Vector3(0, 0, 1), back);
        for (int k = 0; k < h; k++) PoiBlocks.Put(g.P, x, g.Yg + k, z, (BShape)id, m, rot, PoiBlocks.Part.Insel);
        if (extraKey != null && Blocks.Find(extraKey) is int e && e >= 0)
            for (int k = 0; k < h; k++) g.P.Extra.Add(((x, g.Yg + k, z), new PoiBlocks.Cell((BShape)e, m, Yaw(new Vector3(0, 0, 1), (-back.x, -back.z)), PoiBlocks.Part.Insel)));
        g.Used.Add((x, z));
        return true;
    }

    /// <summary>Einbau je Zustand: gut erhalten fast alle, zerstört 70 %, Ruine 30 % (Rest liegt als Schutt).</summary>
    public static bool Keeps(Bau g) => g.State switch { PoiState.Intakt => g.R.Chance(0.97), PoiState.Zerstoert => g.R.Chance(0.7), _ => g.R.Chance(0.3) };

    /// <summary>Waren in einem Regal rb_3 (Böden bei 0,1/0,5/0,95 m, Tiefe 0,5 m an der Rückseite): Schachteln, Dosen, Flaschen als Teile.
    /// Gut erhalten 60 % gefüllt (geplündert wirkt es trotzdem), zerstört 25 %, dazu heruntergefallene Ware davor.</summary>
    public static void Goods(Bau g, int x, int z, (int x, int z) back, int levels, Mat[] mats)
    {
        if (g.Ruine) return;
        float fill = g.Intakt ? 0.6f : 0.25f;
        var bv = new Vector2(back.x, back.z); var side = new Vector2(-back.z, back.x);
        var c = new Vector2(x + 0.5f, z + 0.5f) + bv * 0.25f;   // Mitte der Regaltiefe
        for (int lv = 0; lv < levels; lv++)
            foreach (float yb in new[] { 0.1f, 0.5f })
            {
                float y = g.Yg + lv + yb;
                for (int i = 0; i < 3; i++)
                {
                    if (!g.R.Chance(fill)) continue;
                    float u = (i - 1) * 0.29f;
                    float w = g.R.Range(0.16f, 0.26f), hgt = g.R.Range(0.12f, 0.3f), d = g.R.Range(0.2f, 0.38f);
                    var at = c + side * u;
                    var sz = Math.Abs(back.x) > 0 ? new Vector3(d, hgt, w) : new Vector3(w, hgt, d);
                    g.P.Props.Add((new Vector3(at.X, y + hgt / 2, at.Y), sz, "Ware", mats[g.R.Int(0, mats.Length)]));
                }
            }
        if (!g.Intakt || g.R.Chance(0.35))
        {
            // heruntergefallene Ware vor dem Regal (Plünderung, Flucht)
            int n = g.R.Int(1, 4);
            for (int i = 0; i < n; i++)
            {
                var at = new Vector2(x + 0.5f, z + 0.5f) - bv * g.R.Range(0.3f, 0.9f) + side * g.R.Range(-0.4f, 0.4f);
                if (g.Used.Contains(((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)))) continue;
                float w = g.R.Range(0.15f, 0.25f);
                g.P.Props.Add((new Vector3(at.X, g.Yg + 0.06f, at.Y), new Vector3(w, 0.12f, w * 0.7f), "Ware", mats[g.R.Int(0, mats.Length)]));
            }
        }
    }

    /// <summary>Regalzeile entlang einer Innenseite der Wand side von u0 bis u1 (Zellen innen vor der Wand), h Zellen hoch, mit Waren.</summary>
    public static int ShelfRow(Bau g, int side, int u0, int u1, int h, string key = "rb_3", BMat m = BMat.Holz, Mat[] goods = null)
    {
        int n = 0;
        for (int u = u0; u <= u1; u++)
        {
            var (x, z) = Inward(g, side, u, 1);
            if (!Free(g, x, z) || !Keeps(g)) continue;
            if (!Fixture(g, x, z, key, m, Out(side), h)) continue;
            n++;
            if (goods != null) Goods(g, x, z, Out(side), h, goods);
        }
        return n;
    }

    /// <summary>Kiste (fab_kisten-Regeln: ebener Boden, Platz 1,5 × 1,5 m, nicht gestapelt) auf einer freien Zelle; Tabelle der Beute (Game Designer).</summary>
    public static bool Crate(Bau g, int x, int z, string table)
    {
        if (g.Ruine || !Free(g, x, z)) return false;
        g.P.ExtraCrates.Add((new Vector3(x + 0.5f, g.Yg, z + 0.5f), table));
        g.Used.Add((x, z));
        for (int d = -1; d <= 1; d += 2) { g.Keep.Add((x + d, z)); g.Keep.Add((x, z + d)); }
        return true;
    }

    /// <summary>Erste freie Zelle in einem Rechteck (Zellen), von einer zufälligen Ecke aus gesucht.</summary>
    public static (int x, int z)? FindCell(Bau g, int x0, int z0, int x1, int z1, Func<int, int, bool> ok = null)
    {
        var cells = new List<(int, int)>();
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (Free(g, x, z) && (ok == null || ok(x, z))) cells.Add((x, z));
        if (cells.Count == 0) return null;
        return cells[g.R.Int(0, cells.Count)];
    }

    /// <summary>Zelle an einer Wand (Innenseite) im Rechteck: Rückseite zeigt zur nächsten Außen- oder Trennwand.</summary>
    public static bool AtWall(Bau g, int x, int z) => !Free(g, x + 1, z) || !Free(g, x - 1, z) || !Free(g, x, z + 1) || !Free(g, x, z - 1);

    // ------------------------------------------------------------------ Kleinteile aus Teilen

    public static void Prop(Bau g, Vector3 c, Vector3 s, string name, Mat m) => g.P.Props.Add((c, s, name, m));

    /// <summary>Registrierkasse auf einem Tresen (Höhe 1,0 m).</summary>
    public static void Register(Bau g, int x, int z, bool open)
    {
        float y = g.Yg + 1.0f; var c = new Vector3(x + 0.5f, y, z + 0.5f);
        Prop(g, c + new Vector3(0, 0.06f, 0), new Vector3(0.38f, 0.12f, 0.36f), "Kasse", Mat.Roof);
        Prop(g, c + new Vector3(0, 0.2f, -0.08f), new Vector3(0.3f, 0.16f, 0.06f), "Kasse", Mat.Plaster);
        if (open) Prop(g, c + new Vector3(0, 0.03f, 0.26f), new Vector3(0.32f, 0.06f, 0.18f), "Kasse", Mat.Steel);   // Schublade offen (geplündert)
    }

    // ------------------------------------------------------------------ Möbelmodelle (Musterhaus-Muster, MOEBEL_RASTER)

    /// <summary>Echtes Möbelmodell (game/assets/moebel_muster, Ursprung unten Mitte, Vorderseite +Z) an pos mit Blick front; optional gekippt
    /// (Grad um x/z, umgestürzt). false, wenn das Modell fehlt (dann baut der Aufrufer den Ersatz).</summary>
    public static bool Model(Bau g, string file, Vector3 pos, Vector2 front, float kx = 0, float kz = 0)
    {
        if (!ResourceLoader.Exists($"res://assets/moebel_muster/{file}.glb")) return false;
        string k = kx == 0 && kz == 0 ? "" : FormattableString.Invariant($":{kx:0.#}:{kz:0.#}");
        g.P.Deko.Add((pos, front, "m:" + file + k));
        return true;
    }

    /// <summary>Wandmöbel im Blockraster (MOEBEL_RASTER 1.7): Zelle (x, z) vor der Wand in Richtung back, Rückseite 2 cm vor der Wandfläche
    /// (dünne Wand 0,25 m mittig in der Nachbarzelle), quer zur Wand auf Zellmitte; depth = Modelltiefe.</summary>
    public static bool ModelAtWall(Bau g, string file, int x, int z, (int x, int z) back, float depth, bool tall = false)
    {
        // nur vor einer echten dünnen Wand (Außenwand, Ecke, Brüstung, Trennwand), sonst stünde das Möbel in der Nachbarzelle
        if (!g.P.Cells.TryGetValue((x + back.x, g.Yg, z + back.z), out var wc) || wc.Part is not (PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Fensterbank or PoiBlocks.Part.Innenwand)) return false;
        if (tall && g.P.Cells.TryGetValue((x + back.x, g.Yg + 1, z + back.z), out var w1) && w1.Part == PoiBlocks.Part.Fenster) return false;   // hohes Möbel nie vor ein Fenster (S-Stellung)
        var bv = new Vector2(back.x, back.z);
        var at = new Vector2(x + 0.5f, z + 0.5f) + bv * (g.Rand(0.855f) - depth / 2);
        if (!Model(g, file, new Vector3(at.X, g.Yg, at.Y), -bv)) return false;
        g.Used.Add((x, z));
        return true;
    }

    /// <summary>Stuhl 1×1 auf Zellmitte mit Blick face; nicht gut erhalten teils umgestürzt. Ersatz aus Teilen, wenn das Modell fehlt.</summary>
    public static void ChairCell(Bau g, int x, int z, Vector2 face, string file = "stuhl_holz_alt")
    {
        var c = new Vector3(x + 0.5f, g.Yg, z + 0.5f);
        bool fallen = g.R.Chance(g.Intakt ? 0.15 : 0.45);
        if (fallen ? Model(g, file, c + new Vector3(0, 0.22f, 0), face, 90, 0) : Model(g, file, c, face)) { g.Used.Add((x, z)); return; }
        if (fallen) foreach (var (pc, sz, _) in PoiFurniture.FallenChair(c)) g.P.Props.Add((pc, sz, "Stuhl", Mat.Wood));
        else foreach (var (pc, sz, m) in PoiFurniture.Chair(c, face)) g.P.Props.Add((pc, sz, "Stuhl", m));
        g.Used.Add((x, z));
    }

    /// <summary>Esstisch 2×1 mit vier Stühlen 1×1 (je zwei an den Langseiten) im Blockraster: Tischzellen (x, z) und (x+1, z) bzw. (x, z+1),
    /// Stühle in den Nachbarreihen. Gut erhalten halb gegessen verlassen (Teller/Becher), Ruine teils ohne Stühle.</summary>
    public static bool TableGroup(Bau g, int x, int z, bool alongX)
    {
        var a = alongX ? (1, 0) : (0, 1); var q = alongX ? (0, 1) : (1, 0);
        var cells = new List<(int x, int z)>();
        for (int i = 0; i < 2; i++) for (int j = -1; j <= 1; j++) cells.Add((x + a.Item1 * i + q.Item1 * j, z + a.Item2 * i + q.Item2 * j));
        if (cells.Any(c => !Free(g, c.x, c.z))) return false;
        var tc = new Vector2(x + 0.5f + a.Item1 * 0.5f, z + 0.5f + a.Item2 * 0.5f);
        var qv = new Vector2(q.Item1, q.Item2);
        if (!Model(g, "esstisch", new Vector3(tc.X, g.Yg, tc.Y), qv))
        {
            var sz = alongX ? new Vector2(1.6f, 0.9f) : new Vector2(0.9f, 1.6f);
            foreach (var (pc, s2, m) in PoiFurniture.Parts(new Furniture(new Rect2(tc - sz / 2, sz), 0.75f, "Tisch"), g.B.Interior, g.Yg, false)) g.P.Props.Add((pc, s2, "Tisch", m));
        }
        g.Used.Add((x, z)); g.Used.Add((x + a.Item1, z + a.Item2));
        string file = Seeded(g.B, 0x57A1).Chance(0.5) ? "stuhl_holz_alt" : "stuhl_holz_weiss";
        foreach (int j in new[] { -1, 1 })
            for (int i = 0; i < 2; i++)
            {
                var c = (x + a.Item1 * i + q.Item1 * j, z + a.Item2 * i + q.Item2 * j);
                if (g.Ruine && g.R.Chance(0.4)) { g.Used.Add(c); continue; }
                ChairCell(g, c.Item1, c.Item2, -qv * j, file);
            }
        if (g.Intakt)
            foreach (int j in new[] { -1, 1 })
            {
                var at = tc + qv * j * 0.22f;
                if (g.R.Chance(0.7)) Prop(g, new Vector3(at.X, g.Yg + 0.76f, at.Y), new Vector3(0.22f, 0.02f, 0.22f), "Teller", Mat.Plaster);
                if (g.R.Chance(0.5)) Prop(g, new Vector3(at.X + 0.3f * a.Item1, g.Yg + 0.8f, at.Y + 0.3f * a.Item2), new Vector3(0.07f, 0.1f, 0.07f), "Becher", Mat.Plaster);
            }
        return true;
    }

    /// <summary>Tisch mit Stühlen (Gastraum): Tisch aus PoiFurniture, Stühle an beiden Seiten; zerstört ein Stuhl umgekippt, einer fehlt.</summary>
    public static void TableSet(Bau g, Vector2 c, bool alongX, int chairs)
    {
        var tbl = alongX ? new Vector2(1.2f, 0.8f) : new Vector2(0.8f, 1.2f);
        var rect = new Rect2(c - tbl / 2, tbl);
        foreach (var (pc, sz, m) in PoiFurniture.Parts(new Furniture(rect, 0.75f, "Tisch"), g.B.Interior, g.Yg, false)) g.P.Props.Add((pc, sz, "Tisch", m));
        var side = alongX ? new Vector2(0, 1) : new Vector2(1, 0);
        var along = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
        int i = 0;
        foreach (int sd in new[] { -1, 1 })
            foreach (float u in chairs > 2 ? new[] { -0.3f, 0.3f } : new[] { 0f })
            {
                i++;
                if (!g.Intakt && g.R.Chance(0.3)) continue;
                bool fallen = g.R.Chance(g.Intakt ? 0.15 : 0.35);
                var at = c + along * u + side * sd * (0.55f + (g.R.Chance(0.3) ? 0.3f : 0f));
                if (fallen) { foreach (var (pc, sz, _) in PoiFurniture.FallenChair(new Vector3(at.X, g.Yg, at.Y) + new Vector3(side.X, 0, side.Y) * sd * 0.3f)) g.P.Props.Add((pc, sz, "Stuhl", Mat.Wood)); }
                else foreach (var (pc, sz, m) in PoiFurniture.Chair(new Vector3(at.X, g.Yg, at.Y), -side * sd)) g.P.Props.Add((pc, sz, "Stuhl", m));
            }
        if (g.Intakt)
        {
            // halb gegessen verlassen: Teller, Becher
            float top = g.Yg + 0.75f;
            foreach (int sd in new[] { -1, 1 })
            {
                var at = c + side * sd * 0.22f;
                if (g.R.Chance(0.7)) Prop(g, new Vector3(at.X, top + 0.01f, at.Y), new Vector3(0.22f, 0.02f, 0.22f), "Teller", Mat.Plaster);
                if (g.R.Chance(0.5)) Prop(g, new Vector3(at.X + 0.15f * along.X, top + 0.05f, at.Y + 0.15f * along.Y), new Vector3(0.07f, 0.1f, 0.07f), "Becher", Mat.Plaster);
            }
        }
    }

    /// <summary>Freistehender Block mit Teilen als Gerät (Kühltheke, Herd, Spüle): Korpus und Deckplatte.</summary>
    public static void Appliance(Bau g, int x, int z, float h, Mat body, Mat top, string name)
    {
        var c = new Vector3(x + 0.5f, g.Yg, z + 0.5f);
        Prop(g, c + new Vector3(0, h / 2 - 0.02f, 0), new Vector3(0.9f, h - 0.04f, 0.9f), name, body);
        Prop(g, c + new Vector3(0, h - 0.02f, 0), new Vector3(0.94f, 0.04f, 0.94f), name, top);
        g.Used.Add((x, z));
    }

    /// <summary>Fluchtspuren eines Geschäfts: Einkaufskörbe, verstreute Waren und Kassenbons nahe der Tür.</summary>
    public static void Flight(Bau g, int n, Mat[] mats, int roomIndex = 0)
    {
        if (!g.Intakt && g.R.Chance(0.5)) return;
        var room = g.B.RoomRect(Math.Clamp(roomIndex, 0, g.B.RoomCount - 1)).Grow(-0.5f);
        for (int i = 0; i < n; i++)
        {
            var at = room.Position + new Vector2((float)g.R.Next() * room.Size.X, (float)g.R.Next() * room.Size.Y);
            var cell = ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y));
            if (g.Used.Contains(cell)) continue;
            if (g.R.Chance(0.3))
            {
                // Einkaufskorb (umgekippt) mit Henkel
                Prop(g, new Vector3(at.X, g.Yg + 0.12f, at.Y), new Vector3(0.45f, 0.24f, 0.32f), "Korb", Mat.Steel);
                Prop(g, new Vector3(at.X, g.Yg + 0.25f, at.Y), new Vector3(0.03f, 0.03f, 0.3f), "Korb", Mat.Roof);
            }
            else Prop(g, new Vector3(at.X, g.Yg + 0.05f, at.Y), new Vector3(g.R.Range(0.12f, 0.25f), 0.1f, g.R.Range(0.1f, 0.2f)), "Ware", mats[g.R.Int(0, mats.Length)]);
        }
    }

    /// <summary>Müll und Streugut am Boden (Lord 8.12. 14:38, Zielbilder Z36/Z37): Papier, Tüten, Flaschen, Dosen, Kartons, vor Schaufenstern
    /// Glasscherben, vor Türen angewehtes Laub; Dichte nach Zustand (gut erhalten wenig, Ruine viel), Ruine zusätzlich Putz- und Ziegelbrocken.
    /// Fläche in Weltkoordinaten (x/z), Höhe vom Gelände. Laufweg vor Türen (1,2 m) bleibt frei, nur Kleinkram ohne Kollision.
    /// Später skaliert WorldGen.DecayMap() (G-Kanal) die Menge, sobald der Welt-Designer sie liefert.</summary>
    static void LitterAdd(Bau g, Vector3 c, Vector3 s, string name, Mat m) => g.P.Litter.Add((c, s, name, m));   // ohne Kollision (Plan.Litter, #18 f366f48)

    public static void Litter(Bau g, Rect2 area, float perM2)
    {
        if (area.Size.X <= 0 || area.Size.Y <= 0) return;
        var b = g.B;
        float k = b.State switch { PoiState.Intakt => 0.6f, PoiState.Zerstoert => 1.0f, _ => 1.4f };
        int n = (int)MathF.Round(area.Size.X * area.Size.Y * perM2 * k);
        var doors = b.Openings.Where(o => o.Door).Select(o => o.Pos + o.Out * 0.6f).ToList();
        var lr = Seeded(b, 0x1177UL + (ulong)(uint)(int)(area.Position.X * 7 + area.Position.Y * 13));
        for (int i = 0; i < n; i++)
        {
            var at = area.Position + new Vector2(lr.Range(0f, area.Size.X), lr.Range(0f, area.Size.Y));
            if (b.Footprint.Grow(0.05f).HasPoint(at) || doors.Any(d => d.DistanceTo(at) < 1.2f)) continue;
            float y = g.W != null ? MathF.Max(g.W.Height(at.X, at.Y), b.Lot.HasPoint(at) ? g.Yg - 0.12f : float.MinValue) : g.Yg;
            if (y < g.Yg - 3f) continue;    // nicht in Gräben
            int t = lr.Int(0, 10);
            float yaw = lr.Range(0f, 1f);
            var sz = t switch
            {
                0 or 1 => new Vector3(0.21f, 0.004f, 0.3f),         // Papier/Zeitung
                2 => new Vector3(0.3f, 0.12f, 0.22f),                 // Plastiktüte
                3 => new Vector3(0.08f, 0.08f, 0.26f),                // Flasche liegend
                4 => new Vector3(0.07f, 0.12f, 0.07f),                // Dose
                5 => new Vector3(lr.Range(0.3f, 0.5f), lr.Range(0.15f, 0.35f), lr.Range(0.25f, 0.45f)),   // Karton
                6 => new Vector3(lr.Range(0.3f, 0.7f), 0.02f, lr.Range(0.3f, 0.6f)),                         // Laubhaufen
                7 => new Vector3(0.4f, 0.06f, 0.3f),                  // Kleidung/Lappen
                _ => b.State == PoiState.Intakt ? new Vector3(0.21f, 0.004f, 0.3f) : new Vector3(lr.Range(0.1f, 0.25f), lr.Range(0.06f, 0.14f), lr.Range(0.1f, 0.2f)),   // Brocken
            };
            if (yaw > 0.5f) sz = new Vector3(sz.Z, sz.Y, sz.X);
            string name = t switch { 0 or 1 => "Papier", 2 => "Tüte", 3 => "Flasche", 4 => "Dose", 5 => "Karton", 6 => "Laub", 7 => "Kleidung", _ => b.State == PoiState.Intakt ? "Papier" : "Brocken" };
            var m = t switch { 0 or 1 => Mat.Plaster, 2 => Mat.Carpet, 3 => Mat.Glass, 4 => Mat.Steel, 5 => Mat.Wood, 6 => Mat.Roof, 7 => Mat.Carpet, _ => b.State == PoiState.Intakt ? Mat.Plaster : (lr.Chance(0.5) ? Mat.Brick : Mat.Concrete) };
            LitterAdd(g, new Vector3(at.X, y + sz.Y / 2, at.Y), sz, name, m);
        }
        // Glasscherben unter Schaufenstern (nicht gut erhalten), Laub vor Türen angeweht
        foreach (var o in b.Openings)
        {
            var at = o.Pos + o.Out * 0.7f;
            if (!area.HasPoint(at)) continue;
            float y = g.W != null ? MathF.Max(g.W.Height(at.X, at.Y), g.Yg - 0.12f) : g.Yg;
            if (o.Door) { LitterAdd(g, new Vector3(at.X + lr.Range(-0.5f, 0.5f), y + 0.01f, at.Y + lr.Range(-0.3f, 0.3f)), new Vector3(0.6f, 0.02f, 0.35f), "Laub", Mat.Roof); continue; }
            if (b.State == PoiState.Intakt) continue;
            for (int j = 0; j < 3; j++)
                LitterAdd(g, new Vector3(at.X + lr.Range(-0.5f, 0.5f), y + 0.006f, at.Y + lr.Range(-0.4f, 0.4f)), new Vector3(lr.Range(0.06f, 0.18f), 0.01f, lr.Range(0.05f, 0.14f)), "Scherben", Mat.Glass);
        }
    }

    /// <summary>Zerstört (7-Days-Bild geplünderter Läden): etwa die Hälfte der Scheiben eingeschlagen (Rahmen samt Glas fehlt, Scherben
    /// davor), ein Teil der übrigen Fenster außen mit Brettern vernagelt. Nur Fensterzellen, die Statik der Wand bleibt.</summary>
    public static void Wreck(Bau g)
    {
        if (g.B.State != PoiState.Zerstoert) return;
        var lr = Seeded(g.B, 0x3EC7);
        var wins = g.P.Cells.Where(kv => kv.Value.Part == PoiBlocks.Part.Fenster).Select(kv => kv.Key).OrderBy(k => k).ToList();
        foreach (var c in wins)
        {
            var (side, inward) = WallDirOf(g, c.x, c.z);
            if (side < 0) continue;
            if (lr.Chance(0.5)) { g.P.Cells.Remove(c); continue; }
            if (!lr.Chance(0.35)) continue;
            // Bretter außen: 3 schräg versetzte Latten über die Öffnung
            var o = OutV(side); bool ax = AlongX(side);
            var cc = new Vector3(c.x + 0.5f + o.X * 0.62f, c.y + 0.5f, c.z + 0.5f + o.Y * 0.62f);
            for (int i = 0; i < 3; i++)
            {
                float dy = -0.3f + i * 0.3f + lr.Range(-0.05f, 0.05f);
                var sz = ax ? new Vector3(1.15f, 0.14f, 0.025f) : new Vector3(0.025f, 0.14f, 1.15f);
                Prop(g, cc + new Vector3(0, dy, 0), sz, "Bretter", Mat.Wood);
            }
        }
    }

    /// <summary>Außenseite einer Wandzelle (Seite wie DoorSide), −1 innen.</summary>
    static (int side, bool inward) WallDirOf(Bau g, int x, int z)
        => z == g.Z0 ? (0, false) : x == g.X1 ? (1, false) : z == g.Z1 ? (2, false) : x == g.X0 ? (3, false) : (-1, false);

    /// <summary>Zustand selbst anwenden (gleiche Regeln wie alle POIs: PoiBlocks.ApplyState, dann Statik), danach fällt alles herunter,
    /// dem der Halt fehlt: Schilder an zerschossenen Wänden, Ware auf eingestürzten Regalen, Rolltorkästen ohne Sturz (nichts schwebt).</summary>
    internal static void Finish(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        p.OwnState = true;
        p.KeepFurniture.AddRange(Enumerable.Range(0, b.Furniture.Count));
        p.KeepCrates.AddRange(Enumerable.Range(0, b.Crates.Count));
        PoiBlocks.ApplyState(b, p, r);
        if (b.Kind == BuildingKind.GasStation) Tankstelle.NachZustand(p, b);   // v10: keine roten Taschen/Kleidung im Shop
        PoiBlocks.Settle(p);
        // keine Grundplatte (Nachtrag H, gemeinsame Prüfung FreeSlabEdges): Betonkanten auf Bodenhöhe, die mehr als 0,2 m (Bordstein) über dem Gelände
        // stehen (Vorplatz, Rampe, Parkplatz, Sockelrand am Hang), werden gemauerte Stützkante (PlinthMat) wie bei den Wohnhäusern
        foreach (var k in p.Cells.Keys.Where(k => k.y == p.Yg - 1).OrderBy(k => k).ToList())
        {
            var c = p.Cells[k];
            if (c.Part != PoiBlocks.Part.Fundament || c.Mat == PoiBlocks.PlinthMat || c.Mat == BMat.Holz) continue;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (p.Cells.ContainsKey((k.x + dx, k.y, k.z + dz))) continue;
                if (k.x + dx > p.X0 && k.x + dx < p.X1 && k.z + dz > p.Z0 && k.z + dz < p.Z1) continue;
                if (p.Yg - w.Height(k.x + 0.5f + dx * 0.6f, k.z + 0.5f + dz * 0.6f) <= 0.18f) continue;
                c.Mat = PoiBlocks.PlinthMat; p.Cells[k] = c; break;
            }
        }
        // v13 (Lord 12.12. t45u): Tankstelle aus vollen 1×1×1-Blöcken – keine Flicken (WandSchluss/BodenAbschluss/Innenhaut) mehr nötig
        Sleepers(b, p, r);
        WallCover(b, p);
        Technik(w, b, p);
        // Hängeleuchten nur unter noch vorhandener Decke, sonst liegen sie am Boden (nichts schwebt)
        int topY = p.Yg + (int)MathF.Round(b.Height);
        for (int i = p.Deko.Count - 1; i >= 0; i--)
        {
            var (pos, dir, set) = p.Deko[i];
            if (set != "m:haengeleuchte" || p.Cells.ContainsKey(((int)MathF.Floor(pos.X), topY, (int)MathF.Floor(pos.Z)))) continue;
            p.Deko.RemoveAt(i);
            p.Litter.Add((new Vector3(pos.X + 0.3f, p.Yg + 0.12f, pos.Z - 0.2f), new Vector3(0.45f, 0.24f, 0.45f), "Lampe am Boden", Mat.Steel));
        }
        // Putzdecke (S16/POI-Designer R2) unter jeder noch vorhandenen Deckenzelle von Verkaufs- und Gasträumen, nach dem Zustand (Löcher bleiben offen)
        if (b.Kind is BuildingKind.Shop or BuildingKind.RestStop)
        {
            int top = p.Yg + (int)MathF.Round(b.Height);
            for (int x = p.X0 + 1; x < p.X1; x++)
                for (int z = p.Z0 + 1; z < p.Z1; z++)
                {
                    if (!p.Cells.TryGetValue((x, top, z), out var dc) || dc.Part != PoiBlocks.Part.Decke) continue;
                    int ri = b.RoomOf(new Vector2(x + 0.5f, z + 0.5f));
                    if (ri < 0 || ri >= b.RoomKinds.Length || b.RoomKinds[ri] is not (RoomKind.Laden or RoomKind.Gastraum)) continue;
                    p.Litter.Add((new Vector3(x + 0.5f, top - 0.012f, z + 0.5f), new Vector3(1.0f, 0.02f, 1.0f), "Putzdecke", Mat.Plaster));
                }
        }
        for (int i = 0; i < p.Props.Count; i++)
        {
            var (c, sz, name, m) = p.Props[i];
            if (Held(p, c, sz, name)) continue;
            // flach hinlegen: kleinste Abmessung wird die Höhe
            var flat = sz;
            if (sz.X < sz.Y && sz.X <= sz.Z) flat = new Vector3(sz.Y, sz.X, sz.Z);
            else if (sz.Z < sz.Y) flat = new Vector3(sz.X, sz.Z, sz.Y);
            float gy = b.Footprint.HasPoint(new Vector2(c.X, c.Z)) ? p.Yg : MathF.Max(w.Height(c.X, c.Z), p.Yg - 0.12f);
            p.Props[i] = (new Vector3(c.X, gy + flat.Y / 2 + 0.01f, c.Z), flat, name, m);
        }
    }

    /// <summary>Haustechnik nach BAUANLEITUNG §7 und MusterhausAussen (nach dem Zustand, nur an noch stehenden glatten Wandzellen, nichts schwebt):
    /// Klima-Außengeräte 1–4 (Gewerbe) an Seiten-/Rückwand, Zählerkasten neben der Front (Unterkante ≥ 1,5 m über Gelände, M-44),
    /// Satellitenschüssel bei ~40 %. Rückseite 0,5 cm vor der Außenwandfläche. Auswahl und Lage aus dem Hausstrom (S-Vielfalt).</summary>
    static void Technik(WorldGen w, Building b, PoiBlocks.Plan p)
    {
        var g = FromBuilding(b); g.P = p; g.W = w; g.X0 = p.X0; g.Z0 = p.Z0; g.X1 = p.X1; g.Z1 = p.Z1; g.Yg = p.Yg;
        var lr = Seeded(b, 0x7EC4);
        int F = b.DoorSide, top = p.Yg + (int)MathF.Round(b.Height);
        bool voll = b.Kind == BuildingKind.GasStation;   // v15: Tankstelle aus Vollblöcken – Haustechnik an der Außenfläche (Zellgrenze)
        bool Glatt(int x, int y, int z) => p.Cells.TryGetValue((x, y, z), out var c) && c.Part == PoiBlocks.Part.Wand && (c.Shape == PoiBlocks.WallMid || voll && c.Shape == BShape.Block);
        var belegt = new HashSet<(int, int)>();
        bool Setze(string file, int side, int u, float y, float halbeTiefe, int rows)
        {
            var c = WallCell(g, side, u);
            if (belegt.Contains(c)) return false;
            int y0 = (int)MathF.Floor(y);
            for (int k = 0; k < rows; k++) if (!Glatt(c.x, y0 + k, c.z)) return false;
            var n = OutV(side);
            var at = new Vector2(c.x + 0.5f, c.z + 0.5f) + n * ((voll ? 0.5f : 0.125f) + halbeTiefe + 0.005f);
            p.Deko.Add((new Vector3(at.X, y, at.Y), n, "m:" + file));
            belegt.Add(c); belegt.Add(WallCell(g, side, u - 1)); belegt.Add(WallCell(g, side, u + 1));
            return true;
        }
        if (!ResourceLoader.Exists("res://assets/moebel_muster/klima_wand.glb")) return;
        // Klima: 1–4 an Seiten und Rückseite (nie Front), Gerät über dem Sockel (~0,3 m über Fußboden)
        int klima = lr.Int(1, 5), gesetzt = 0;
        var seiten = new[] { (F + 1) % 4, (F + 3) % 4, (F + 2) % 4 };
        for (int t = 0; t < 30 && gesetzt < klima; t++)
        {
            int sd = seiten[lr.Int(0, 3)];
            int u = lr.Int(Lo(g, sd) + 2, Hi(g, sd) - 1);
            if (Setze(lr.Chance(0.5) ? "klima_wand_rost" : "klima_wand", sd, u, p.Yg + 0.3f, 0.187f, 2)) gesetzt++;
        }
        // Zählerkasten an einer Seitenwand nahe der Front
        {
            int sd = lr.Chance(0.5) ? (F + 1) % 4 : (F + 3) % 4;
            // Front liegt auf der Seite F; entlang der Seitenwand ist die Front das Ende mit Lo oder Hi
            bool frontHi = F is 2 or 1;
            for (int k = 2; k < 6; k++)
            {
                int u = frontHi ? Hi(g, sd) - k : Lo(g, sd) + k;
                var c = WallCell(g, sd, u); var n = OutV(sd);
                float gr = MathF.Max(MinH(w, c.x + (int)n.X, c.z + (int)n.Y), w.Height(c.x + 0.5f + n.X * 0.6f, c.z + 0.5f + n.Y * 0.6f));
                if (Setze("zaehlerkasten", sd, u, MathF.Max(gr + 1.5f, p.Yg + 0.05f), 0.115f, 2)) break;
            }
        }
        // Satellitenschüssel oben an Seite/Rückseite (Oberkante unter der letzten Wandzeile)
        if (lr.Chance(0.4))
            for (int t = 0; t < 10; t++)
            {
                int sd = seiten[lr.Int(0, 3)];
                if (Setze("sat_schuessel", sd, lr.Int(Lo(g, sd) + 2, Hi(g, sd) - 1), top - 1.0f, 0.413f, 1)) break;
            }
    }

    /// <summary>Schläferplätze (Roadmap R28): je etwa 40 m² ein Platz auf freiem Boden innen (Ruine weniger); der erste ist das Personal
    /// der Art (Building.ZombieArt), die übrigen Kundschaft. Werkstatt nur Mechaniker.</summary>
    static void Sleepers(Building b, PoiBlocks.Plan p, Rng r)
    {
        (string staff, string guest) = b.Kind switch
        {
            BuildingKind.Workshop => ("mechaniker", "mechaniker"),
            BuildingKind.RestStop => ("kellner", "reisender"),
            _ => ("verkaeufer", "kunde"),
        };
        b.ZombieArt = staff;
        var lr = new Rng(Rng.Mix((ulong)(uint)(b.Center.X * 31 + b.Center.Y * 17), 0x51EE9));
        int n = Math.Clamp((int)(b.Size.X * b.Size.Y / 40f), 1, 6);
        if (b.State == PoiState.Ruine) n = Math.Max(1, n / 2);
        var free = new List<(int x, int z)>();
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!p.Cells.ContainsKey((x, p.Yg, z)) && !p.Cells.ContainsKey((x, p.Yg + 1, z)) && p.Cells.ContainsKey((x, p.Yg - 1, z))) free.Add((x, z));
        for (int i = 0; i < n && free.Count > 0; i++)
        {
            int k = lr.Int(0, free.Count); var c = free[k]; free.RemoveAt(k);
            p.Sleepers.Add((new Vector3(c.x + 0.5f, p.Yg, c.z + 0.5f), i == 0 ? staff : guest));
        }
    }

    /// <summary>Gegenstand liegt am Boden (unter 0,3 m) oder berührt einen Block unter oder neben sich (über seine ganze Grundfläche + 1 Zelle).</summary>
    internal static bool Held(PoiBlocks.Plan p, Vector3 c, Vector3 sz, string name = "")
    {
        float bot = c.Y - sz.Y / 2;
        if (bot < p.Yg + 0.3f) return true;
        int x0 = (int)MathF.Floor(c.X - sz.X / 2) - 1, x1 = (int)MathF.Floor(c.X + sz.X / 2) + 1;
        int z0 = (int)MathF.Floor(c.Z - sz.Z / 2) - 1, z1 = (int)MathF.Floor(c.Z + sz.Z / 2) + 1;
        int y0 = (int)MathF.Floor(bot) - 1, y1 = (int)MathF.Floor(bot + 0.05f);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
                for (int y = y0; y <= y1; y++)
                    if (p.Cells.ContainsKey((x, y, z))) return true;
        // hängt an der Decke (Lampe, Kabel): Oberkante berührt eine Zelle darüber
        int yt = (int)MathF.Floor(c.Y + sz.Y / 2 + 0.05f);
        if (c.Y + sz.Y / 2 + 0.05f - yt < 0.1f)
            for (int x = x0 + 1; x <= x1 - 1; x++)
                for (int z = z0 + 1; z <= z1 - 1; z++)
                    if (p.Cells.ContainsKey((x, yt, z))) return true;
        // Lampenschirm am Kabel: Decke höchstens 1,5 m darüber
        if (name == "Lampe")
            for (int y = yt; y <= (int)MathF.Floor(c.Y + sz.Y / 2 + 1.5f); y++)
                if (p.Cells.ContainsKey(((int)MathF.Floor(c.X), y, (int)MathF.Floor(c.Z)))) return true;
        return false;
    }

    // ------------------------------------------------------------------ gegen „steril“ (poi/GEGEN_STERIL.md, S1–S12)

    /// <summary>Umfeld und Verfall für Gewerbe (vor Finish/Settle aufrufen): gemeinsame Bausteine Umfeld (S1 Ring, S3 Zuweg, S6 Vernagelt,
    /// S8 Bewuchs-Anker) plus Hinterhof am Lieferanteneingang (Tonnen, Säcke, Paletten, Kartons; S11), Fallrohre gegen lange glatte Wände (S5),
    /// umgekippte Regale und Putzschäden innen (S10), Wrack-Anker auf Hof/Parkplatz. Ladenfront: Streugut, Scherben, schiefes Schild bei Verfall.</summary>
    public static void Unsterile(Bau g, bool path)
    {
        var u = new Umfeld.Ctx(g.W, g.B, g.P);
        // S6 gut erhalten: mindestens ein Fenster mit Brettern (zerstört: eigene Wreck-Regel, eingeschlagen + vernagelt)
        for (int i = 0; g.Intakt && i < 40 && !g.P.Props.Any(t => t.name == "Brett vernagelt"); i++) Umfeld.Boarded(u);
        if (path) Umfeld.Path(u);
        for (int i = 0; i < 4 && !g.P.Deko.Any(d => d.set == "busch_sockel"); i++) Umfeld.Anchors(u);   // S8 vor dem Ring, sonst ist der Sockel belegt
        BackYard(g, u);
        Umfeld.Ring(u);
        // Wrack-Anker (gefüllt vom Deko-/Welt-Modul wie die Straßenwracks): Parkplatz, Werkhof, Ladefläche
        if (g.B.Kind is BuildingKind.RestStop or BuildingKind.Supermarket or BuildingKind.Workshop)
        {
            var f = OutV(g.B.DoorSide); var at = g.B.Center + f * (Depth(g, g.B.DoorSide) / 2f + 5f) + new Vector2(-f.Y, f.X) * Seeded(g.B, 0x3AC).Range(-3f, 3f);
            if (u.Free(new Rect2(at - new Vector2(1.2f, 1.2f), new Vector2(2.4f, 2.4f))))
                g.P.Deko.Add((new Vector3(at.X, u.Ground(at.X, at.Y), at.Y), f, g.B.Kind == BuildingKind.RestStop ? "wrack_lkw" : "wrack_pkw"));
        }
        Downpipes(g);
        Toppled(g);
        PlasterDamage(g);
        TiltSign(g);
        Dress(g);
    }

    /// <summary>S15–S17 innen (Lord-Bilder 8.12.: Dielen, Teppiche, Ziegel und Vertäfelung, Lampen): je Raum Hängelampen (zerstört teils am Boden),
    /// Fliesen in Küche und WC, Läufer/Teppich in Verkaufs- und Gastraum, Holzvertäfelung unten an Putzwänden (zweiter Wandbelag).</summary>
    static void Dress(Bau g)
    {
        var b = g.B; var lr = Seeded(b, 0xD7E5);
        float ceil = g.Top;   // Unterkante der Decke
        for (int k = 0; k < b.RoomCount; k++)
        {
            var rr = b.RoomRect(k).Grow(-0.35f);
            if (rr.Size.X < 1f || rr.Size.Y < 1f) continue;
            var kind = k < b.RoomKinds.Length ? b.RoomKinds[k] : RoomKind.Laden;
            // Lampen im Raster ~5 m
            int nx = Math.Max(1, (int)MathF.Round(rr.Size.X / 5f)), nz = Math.Max(1, (int)MathF.Round(rr.Size.Y / 5f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var at = rr.Position + new Vector2(rr.Size.X * (i + 0.5f) / nx, rr.Size.Y * (j + 0.5f) / nz);
                    if (!g.Intakt && lr.Chance(0.35))
                    {
                        g.P.Litter.Add((new Vector3(at.X + lr.Range(-0.5f, 0.5f), g.Yg + 0.12f, at.Y + lr.Range(-0.5f, 0.5f)), new Vector3(0.45f, 0.24f, 0.45f), "Lampe am Boden", Mat.Steel));
                        continue;
                    }
                    if (g.P.Cells.ContainsKey(((int)MathF.Floor(at.X), g.Top - 1, (int)MathF.Floor(at.Y)))) continue;
                    // Musterhaus-Hängeleuchte (Modell mit Licht) in kleinen Räumen; Hallen, Werkstatt und Supermarkt behalten Langfeldleuchten
                    if (kind is not (RoomKind.Halle or RoomKind.Werkstatt) && b.Kind != BuildingKind.Supermarket
                        && Model(g, "haengeleuchte", new Vector3(at.X, ceil, at.Y), new Vector2(0, 1))) continue;
                    float hang = kind is RoomKind.Halle or RoomKind.Werkstatt ? 1.2f : 0.6f;
                    g.P.Props.Add((new Vector3(at.X, ceil - hang / 2, at.Y), new Vector3(0.03f, hang, 0.03f), "Lampe", Mat.Steel));
                    g.P.Props.Add((new Vector3(at.X, ceil - hang - 0.1f, at.Y), kind is RoomKind.Halle or RoomKind.Werkstatt ? new Vector3(1.2f, 0.12f, 0.25f) : new Vector3(0.45f, 0.22f, 0.45f), "Lampe", Mat.Steel));
                    g.P.Props.Add((new Vector3(at.X, ceil - hang - 0.22f, at.Y), new Vector3(0.3f, 0.03f, 0.3f), "Lampe", Mat.Glass));
                }
            // Putzdecke in Verkaufs- und Gasträumen (statt nackter Platte), Beton im Lager eines Ladens mit Dielenboden
            if (kind is RoomKind.Laden or RoomKind.Gastraum && b.Kind is BuildingKind.Shop or BuildingKind.RestStop)
            {
                var cr = b.RoomRect(k);
                if (b.Kind == BuildingKind.Shop && g.Floor == BMat.Beton)
                    g.P.Litter.Add((new Vector3(cr.GetCenter().X, g.Yg + 0.006f, cr.GetCenter().Y), new Vector3(cr.Size.X + 0.2f, 0.012f, cr.Size.Y + 0.2f), "Fliesen", Mat.Plaster));
            }
            if (kind == RoomKind.Lager && b.Kind == BuildingKind.Shop && g.Floor == BMat.Holz)
                g.P.Litter.Add((new Vector3(rr.GetCenter().X, g.Yg + 0.006f, rr.GetCenter().Y), new Vector3(rr.Size.X + 0.7f, 0.012f, rr.Size.Y + 0.7f), "Estrich", Mat.Concrete));
            // Boden: Fliesen in Küche und WC (Raststätte: Lager = WC), sonst Läufer/Teppich in Verkaufs- und Gasträumen
            if (kind == RoomKind.Kueche || kind == RoomKind.Lager && b.Kind == BuildingKind.RestStop)
                g.P.Litter.Add((new Vector3(rr.GetCenter().X, g.Yg + 0.006f, rr.GetCenter().Y), new Vector3(rr.Size.X + 0.6f, 0.012f, rr.Size.Y + 0.6f), "Fliesen", Mat.Plaster));
            else if (kind is RoomKind.Laden or RoomKind.Gastraum && b.Kind != BuildingKind.Supermarket)
            {
                var rug = new Vector2(MathF.Min(3f, rr.Size.X * 0.6f), MathF.Min(2f, rr.Size.Y * 0.6f));
                var at = rr.GetCenter() + new Vector2(lr.Range(-0.5f, 0.5f), lr.Range(-0.5f, 0.5f));
                g.P.Litter.Add((new Vector3(at.X, g.Yg + 0.008f, at.Y), new Vector3(rug.X, 0.015f, rug.Y), "Teppich", Mat.Carpet));
            }
        }
        // Eingangsmatte innen hinter jeder Tür
        foreach (var o in b.Openings.Where(o => o.Door))
            g.P.Litter.Add((new Vector3(o.Inside.X, g.Yg + 0.008f, o.Inside.Y), MathF.Abs(o.Out.Y) > 0.5f ? new Vector3(1.0f, 0.015f, 0.6f) : new Vector3(0.6f, 0.015f, 1.0f), "Fußmatte", Mat.Carpet));
        // Wandbelag je Raum: WallCover in Finish (nach dem Zustand, Musterhaus-Muster)
    }

    /// <summary>Wandbelag je Raum nach Musterhaus (Verkleidung, 10.12.): jede Raumseite bekommt eine 8-mm-Fläche im Stoff des Raums
    /// (farbe:…:bmat_&lt;Stoff&gt;_&lt;Raum&gt;), nur vor noch vorhandenen Wandzellen nach dem Zustand (Löcher, Fenster, Türen bleiben frei).
    /// Stoff nach Raumart und Haus: Verkaufsraum Putz gestrichen (Dorfladen/Bäckerei unten Vertäfelung), Gastraum unten Vertäfelung + Tapete,
    /// Küche/WC Putz hell, Lager/Werkstatt/Halle roh (Block sichtbar). Farbe je Haus aus dem Hausstrom (S-Vielfalt).</summary>
    static void WallCover(Building b, PoiBlocks.Plan p)
    {
        const float T = 0.008f;
        int H = (int)MathF.Round(b.Height);
        var lr = Seeded(b, 0xC0FE);
        (float, float, float)[] putz = { (1.62f, 1.50f, 1.22f), (1.45f, 1.55f, 1.40f), (1.40f, 1.50f, 1.62f), (1.60f, 1.45f, 1.35f), (1.55f, 1.55f, 1.55f) };
        var farbe = putz[lr.Int(0, putz.Length)];
        bool dorf = b.Kind == BuildingKind.Shop && p.Cells.TryGetValue((p.X0 + 1, p.Yg - 1, p.Z0 + 1), out var fc) && fc.Mat == BMat.Holz;
        var cuts = b.Cuts.Select(c => (int)MathF.Floor(c)).OrderBy(c => c).ToArray();
        bool cx = b.CutX;
        int lo = cx ? p.X0 : p.Z0, hi = cx ? p.X1 : p.Z1, olo = cx ? p.Z0 : p.X0, ohi = cx ? p.Z1 : p.X1;
        for (int k = 0; k <= cuts.Length; k++)
        {
            var kind = k < b.RoomKinds.Length ? b.RoomKinds[k] : RoomKind.Laden;
            if ((kind is RoomKind.Lager && b.Kind != BuildingKind.RestStop || kind is RoomKind.Werkstatt or RoomKind.Halle) && b.Kind != BuildingKind.GasStation) continue;   // v13: Tankstelle – WC/Lager/Werkstatt einheitlich verputzt (keine Beton/Putz-Mischung an den Vollblockwänden)
            if (b.Kind == BuildingKind.Supermarket && kind != RoomKind.Laden) continue;
            int wa = k == 0 ? lo : cuts[k - 1], we = k == cuts.Length ? hi : cuts[k];   // Wandzellen an den Enden (entlang der Schnittachse)
            float vr = b.Kind == BuildingKind.GasStation ? 0.375f : 0f;   // v13: Tankstelle Vollblock-Wände, Fläche an der Zellgrenze
            float a0 = wa + 0.625f + vr, a1 = we + 0.375f - vr, o0 = olo + 0.625f + vr, o1 = ohi + 0.375f - vr;
            int rid = 1 + k + (int)(Seeded(b, 0x7A9E).Next() * 5) * 3;
            // Seiten: (entlang x?, Wandzelle-Linie, Flächenlage, Richtung nach innen, von, bis) in Weltkoordinaten
            var seiten = new List<(bool alongX, int wand, float fest, float innen, float u0, float u1)>();
            if (cx)
            {
                seiten.Add((false, wa, a0, 1f, o0, o1)); seiten.Add((false, we, a1, -1f, o0, o1));
                seiten.Add((true, olo, o0, 1f, a0, a1)); seiten.Add((true, ohi, o1, -1f, a0, a1));
            }
            else
            {
                seiten.Add((true, wa, a0, 1f, o0, o1)); seiten.Add((true, we, a1, -1f, o0, o1));
                seiten.Add((false, olo, o0, 1f, a0, a1)); seiten.Add((false, ohi, o1, -1f, a0, a1));
            }
            if (b.Kind == BuildingKind.GasStation)   // v16: Bodenbelag je Raum als 4-mm-Fläche (Laden helle Platten, WC/Lager hell, Werkstatt dunkler Beton)
            {
                var (fs, fc2) = kind switch { RoomKind.Werkstatt or RoomKind.Halle => ("Beton", (0.55f, 0.55f, 0.56f)), RoomKind.Lager => ("Stahlbeton", (1.7f, 1.72f, 1.75f)), _ => ("Stahlbeton", (1.45f, 1.42f, 1.36f)) };
                float fx0 = cx ? a0 : o0, fx1 = cx ? a1 : o1, fz0 = cx ? o0 : a0, fz1 = cx ? o1 : a1;
                p.Deko.Add((new Vector3((fx0 + fx1) / 2, p.Yg + 0.005f, (fz0 + fz1) / 2), new Vector2(0, 1), FormattableString.Invariant($"farbe:{fc2.Item1:0.000}:{fc2.Item2:0.000}:{fc2.Item3:0.000}:0.80:{fx1 - fx0:0.000}:0.004:{fz1 - fz0:0.000}:bmat_{fs}_{rid}")));
            }
            foreach (var (alongX, wand, fest, innen, u0, u1) in seiten)
                for (int dy = 0; dy < H; dy++)
                {
                    int y = p.Yg + dy;
                    string stoff; (float, float, float) c;
                    switch (kind)
                    {
                        case RoomKind.Gastraum: (stoff, c) = dy == 0 ? ("Vertaefelung", (1f, 1f, 1f)) : ("Tapete", (1f, 1f, 1f)); break;
                        case RoomKind.Kueche: (stoff, c) = ("Putz", (1.62f, 1.55f, 1.40f)); break;
                        case RoomKind.Lager: (stoff, c) = ("Putz", (1.45f, 1.55f, 1.62f)); break;   // Raststätte: WC
                        case RoomKind.Wohnen or RoomKind.Schlafen: (stoff, c) = ("Tapete", (1f, 1f, 1f)); break;
                        default: (stoff, c) = dorf && dy == 0 ? ("Vertaefelung", (1f, 1f, 1f)) : ("Putz", farbe); break;
                    }
                    if (b.Kind == BuildingKind.GasStation)   // v16 (Lord t55u): Wandbelag je Raum – Laden hell gestrichen, WC/Lager heller Plattenbelag unten, Werkstatt Klinker + Beton
                        (stoff, c) = kind switch
                        {
                            RoomKind.Werkstatt or RoomKind.Halle => dy == 0 ? ("Ziegel", (1f, 1f, 1f)) : ("Stahlbeton", (1.25f, 1.25f, 1.27f)),
                            RoomKind.Lager => ("Putz", (2.0f, 2.0f, 2.0f)),
                            _ => dy == 0 ? ("Stahlbeton", (1.55f, 1.5f, 1.42f)) : ("Putz", (2.1f, 2.06f, 1.96f)),
                        };
                    float start = 0; bool offen = false;
                    void Emit(float end)
                    {
                        if (!offen || end - start < 0.01f) return;
                        float mid = (start + end) / 2, len = end - start, n = fest + innen * (T / 2 + 0.001f);
                        var pos = new Vector3(alongX ? mid : n, y + 0.5f, alongX ? n : mid);
                        var size = alongX ? new Vector3(len, 1f, T) : new Vector3(T, 1f, len);
                        p.Deko.Add((pos, new Vector2(0, 1), FormattableString.Invariant($"farbe:{c.Item1:0.000}:{c.Item2:0.000}:{c.Item3:0.000}:0.90:{size.X:0.000}:{size.Y:0.000}:{size.Z:0.000}:bmat_{stoff}_{rid}")));
                    }
                    for (float a = u0; a < u1 - 0.001f;)
                    {
                        float e = MathF.Min(MathF.Floor(a * 2 + 0.001f) / 2 + 0.5f, u1);
                        int cell = (int)MathF.Floor(a + 0.001f);
                        var key = alongX ? (cell, y, wand) : (wand, y, cell);
                        bool zu = p.Cells.TryGetValue(key, out var wc) && wc.Part is not (PoiBlocks.Part.Fenster or PoiBlocks.Part.Decke or PoiBlocks.Part.Fundament);
                        if (zu != offen) { Emit(a); offen = zu; start = a; }
                        a = e;
                    }
                    Emit(u1);
                }
        }
    }

    /// <summary>S11/S1: Lieferanteneingang – 2–3 Mülltonnen (ab zerstört eine umgekippt), Müllsäcke, Palettenstapel, Kartons, neben der Hintertür.</summary>
    static void BackYard(Bau g, Umfeld.Ctx u)
    {
        var back = g.B.Openings.Where(o => o.Door).Skip(1).FirstOrDefault();
        if (!back.Door) return;
        var lr = Seeded(g.B, 0xBAC4);
        var side = new Vector2(-back.Out.Y, back.Out.X);
        int n = 0;
        foreach (float sgn in new[] { 1f, -1f })
            for (float a = 1.4f; a < 5.5f && n < 12; a += lr.Range(0.6f, 1.1f))
            {
                var at = back.Pos + back.Out * lr.Range(0.5f, 1.6f) + side * sgn * a;
                int t = lr.Int(0, 6);
                (string name, Vector3 sz, Mat m, bool litter) it = t switch
                {
                    0 or 1 => ("Muelltonne", new Vector3(0.6f, 1.05f, 0.7f), Mat.Steel, false),
                    2 => ("Muellsack", new Vector3(0.5f, 0.45f, 0.45f), Mat.Carpet, false),
                    3 => ("Palette", new Vector3(1.2f, 0.14f + 0.14f * lr.Int(0, 4), 0.8f), Mat.Wood, false),
                    4 => ("Karton", new Vector3(0.5f, 0.35f, 0.4f), Mat.Wood, true),
                    _ => ("Muellsack", new Vector3(0.45f, 0.4f, 0.4f), Mat.Carpet, false),
                };
                if (it.name == "Muelltonne" && !g.Intakt && lr.Chance(0.4)) it = ("Muelltonne umgekippt", new Vector3(1.05f, 0.6f, 0.7f), Mat.Steel, false);
                var q = new Rect2(at.X - it.sz.X / 2, at.Y - it.sz.Z / 2, it.sz.X, it.sz.Z);
                if (!u.Free(q)) continue;
                u.Prop(at, it.sz, it.name, it.m, it.litter); n++;
                if (it.name.StartsWith("Muelltonne umgekippt"))
                    for (int k = 0; k < 4; k++) u.Prop(at + back.Out * lr.Range(0.6f, 1.4f) + side * lr.Range(-0.6f, 0.6f), new Vector3(0.3f, 0.06f, 0.25f), "Muell", Mat.Carpet, true);
            }
    }

    /// <summary>S5: Fallrohr (Stahl) an jeder Außenwand, die länger als 5 Zellen ohne Öffnung läuft.</summary>
    static void Downpipes(Bau g)
    {
        // Satteldach: Dachrinne und Fallrohr aus Katalogformen wie am Musterhaus (Rinne dpur/dpure/dpura, Rohr fr_s2/wfr_*; S-Anschluss),
        // Flachdach mit Attika: Innenentwässerung, keine Fallrohr-Kästen mehr (offene Enden)
        if (g.P.Cells.Values.Any(c => c.Shape == PoiBlocks.EaveOver))
        {
            MusterhausAussen.Rinnen(g.P, g.Top - 1);
            return;
        }
        if (true) return;
        for (int side = 0; side < 4; side++)
        {
            int run = 0;
            for (int u = Lo(g, side) + 1; u <= Hi(g, side) - 1; u++)
            {
                var op = Get(g, side, u);
                run = op is Op.Wand ? run + 1 : 0;
                if (run < 5) continue;
                var c = WallCell(g, side, u); var o = OutV(side);
                var at = new Vector2(c.x + 0.5f, c.z + 0.5f) + o * 0.21f;
                float h = g.Top - g.Yg;
                g.P.Props.Add((new Vector3(at.X, g.Yg + h / 2 - 0.1f, at.Y), new Vector3(0.1f, h - 0.2f, 0.1f), "Fallrohr", Mat.Steel));
                g.P.Props.Add((new Vector3(at.X, g.Yg + 0.12f, at.Y) + new Vector3(o.X, 0, o.Y) * 0.12f, new Vector3(0.12f, 0.08f, 0.12f), "Fallrohr", Mat.Steel));
                run = 0;
            }
        }
    }

    /// <summary>S10: ein Regal (gut erhalten) bzw. zwei (zerstört) umgekippt: Einbau entfernt, liegt als Teil am Boden, Ware verstreut.</summary>
    static void Toppled(Bau g)
    {
        if (g.Ruine) return;
        var shelves = new HashSet<int> { Blocks.Find("rb_3"), Blocks.Find("sr_s") };
        var cand = g.P.Cells.Where(kv => kv.Key.y == g.Yg && kv.Value.Part == PoiBlocks.Part.Insel && shelves.Contains((int)kv.Value.Shape)).Select(kv => kv.Key).OrderBy(k => k).ToList();
        var lr = Seeded(g.B, 0x70BB);
        int n = g.Intakt ? 1 : 2;
        for (int i = 0; i < n && cand.Count > 0; i++)
        {
            var c = cand[lr.Int(0, cand.Count)];
            cand.RemoveAll(k => Math.Abs(k.x - c.x) + Math.Abs(k.z - c.z) <= 1);
            for (int y = g.Yg; y < g.Top; y++)
                if (g.P.Cells.TryGetValue((c.x, y, c.z), out var cc) && cc.Part == PoiBlocks.Part.Insel) g.P.Cells.Remove((c.x, y, c.z));
            // Ware, die im Regal stand, fällt mit
            var box = new Rect2(c.x, c.z, 1, 1);
            for (int k = g.P.Props.Count - 1; k >= 0; k--)
                if (box.HasPoint(new Vector2(g.P.Props[k].c.X, g.P.Props[k].c.Z))) g.P.Props.RemoveAt(k);
            bool ax = lr.Chance(0.5);
            var lie = new Vector3(c.x + 0.5f, g.Yg + 0.22f, c.z + 0.5f);
            g.P.Props.Add((lie, ax ? new Vector3(1.9f, 0.4f, 0.95f) : new Vector3(0.95f, 0.4f, 1.9f), "Regal umgekippt", Mat.Wood));
            for (int k = 0; k < 6; k++)
                g.P.Litter.Add((new Vector3(c.x + 0.5f + lr.Range(-1.4f, 1.4f), g.Yg + 0.05f, c.z + 0.5f + lr.Range(-1.4f, 1.4f)), new Vector3(lr.Range(0.12f, 0.3f), 0.1f, lr.Range(0.1f, 0.25f)), "Ware", FoodMats[lr.Int(0, FoodMats.Length)]));
        }
    }

    /// <summary>S10: Putzschäden an Innenwänden (abgeplatzter Putz, Ziegel sichtbar), je etwa 25 m² einer.</summary>
    static void PlasterDamage(Bau g)
    {
        var lr = Seeded(g.B, 0x9AB2);
        int n = Math.Max(2, (g.X1 - g.X0) * (g.Z1 - g.Z0) / 25);
        for (int i = 0, tries = 0; i < n && tries < n * 10; tries++)
        {
            int side = lr.Int(0, 4), u = lr.Int(Lo(g, side) + 1, Hi(g, side));
            if (Get(g, side, u) is not Op.Wand) continue;
            i++;
            var c = WallCell(g, side, u); var o = OutV(side);
            float y = g.Yg + lr.Range(0.6f, 2.4f);
            var at = new Vector2(c.x + 0.5f, c.z + 0.5f) - o * 0.135f;
            var sz = AlongX(side) ? new Vector3(lr.Range(0.4f, 0.9f), lr.Range(0.3f, 0.7f), 0.012f) : new Vector3(0.012f, lr.Range(0.3f, 0.7f), lr.Range(0.4f, 0.9f));
            g.P.Litter.Add((new Vector3(at.X, y, at.Y), sz, "Putzschaden", Mat.Brick));
            g.P.Litter.Add((new Vector3(at.X - o.X * 0.3f, g.Yg + 0.03f, at.Y - o.Y * 0.3f), new Vector3(0.4f, 0.05f, 0.3f), "Putzbrocken", Mat.Plaster));
        }
    }

    /// <summary>S3/S6: zerstört hängt das Schild schief (eine Hälfte abgesackt, ein Buchstabe liegt am Boden).</summary>
    static void TiltSign(Bau g)
    {
        if (g.B.State != PoiState.Zerstoert) return;
        var idx = Enumerable.Range(0, g.P.Props.Count).Where(i => g.P.Props[i].name == "Schild").ToList();
        if (idx.Count == 0) return;
        var mid = idx.Select(i => g.P.Props[i].c).Aggregate(Vector3.Zero, (a, b) => a + b) / idx.Count;
        foreach (int i in idx)
        {
            var (c, sz, name, m) = g.P.Props[i];
            float d = (c.X - mid.X) + (c.Z - mid.Z);
            if (d > 0.2f) g.P.Props[i] = (c - new Vector3(0, MathF.Min(0.35f, d * 0.12f), 0), sz, name, m);
        }
    }

    /// <summary>Streifen vor einer Fassadenseite (Weltkoordinaten), d m tief, ab der Außenwand.</summary>
    public static Rect2 Strip(Building b, int side, float d)
    {
        var f = b.Footprint;
        return side switch
        {
            0 => new Rect2(f.Position.X - 1, f.Position.Y - d, f.Size.X + 2, d),
            2 => new Rect2(f.Position.X - 1, f.End.Y, f.Size.X + 2, d),
            1 => new Rect2(f.End.X, f.Position.Y - 1, d, f.Size.Y + 2),
            _ => new Rect2(f.Position.X - d, f.Position.Y - 1, d, f.Size.Y + 2),
        };
    }

    public static readonly Mat[] FoodMats = { Mat.Plaster, Mat.Carpet, Mat.Roof, Mat.Steel, Mat.Facade };

    /// <summary>Nur Test und Vorschau: Ersatzplätze für Arten, die der Generator noch nicht verteilt (Raststätte neben der Tankstelle einer
    /// Raststätten-Siedlung, Supermarkt auf dem Platz des größten Ladens einer Kleinstadt/Stadt). Die echte Verteilung liefern Welt-Designer
    /// und Stadtplaner; sobald es Gebäude der Art gibt, tut die Methode nichts. Zustände reihum (gut erhalten, zerstört, Ruine).</summary>
    internal static void StandIns(WorldGen w, BuildingKind kind, PoiState? only = null)
    {
        if (kind is not (BuildingKind.RestStop or BuildingKind.Supermarket)) return;
        if (w.Settlements.Any(s => s.Buildings.Any(b => b.Kind == kind))) return;
        int k = (int)(w.SeedHash % 3);
        foreach (var s in w.Settlements)
        {
            Building src = kind == BuildingKind.RestStop
                ? (s.Type == SettlementType.RestStop ? s.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.GasStation) : null)
                : (s.Type is SettlementType.Town or SettlementType.City ? s.Buildings.Where(b => b.Kind == BuildingKind.Shop).OrderByDescending(b => b.Size.X * b.Size.Y).FirstOrDefault() : null);
            if (src == null) continue;
            var b = new Building { Kind = kind, DoorSide = src.DoorSide, Enterable = true };
            if (kind == BuildingKind.RestStop)
            {
                // neben der Tankstelle, quer zur Front, wo kein anderes Gebäude steht
                var side = AlongX(src.DoorSide) ? new Vector2(1, 0) : new Vector2(0, 1);
                var c = new[] { src.Center + side * 22f, src.Center - side * 22f }
                    .OrderBy(c => s.Buildings.Count(o => o.Footprint.Intersects(new Rect2(c - new Vector2(10, 10), new Vector2(20, 20))))).First();
                b.Center = c; b.Size = new Vector2(16, 10);
            }
            else
            {
                var lr = new Rng(Rng.Mix(w.SeedHash, (ulong)s.Id + 0x5E9A11));
                int W = lr.Int(25, 41), D = lr.Int(20, 31);
                var sz = AlongX(src.DoorSide) ? new Vector2(W, D) : new Vector2(D, W);
                float x0 = MathF.Round(src.Center.X - sz.X / 2 - 0.5f) + 0.5f, z0 = MathF.Round(src.Center.Y - sz.Y / 2 - 0.5f) + 0.5f;
                b.Size = sz; b.Center = new Vector2(x0, z0) + sz / 2;
                float hmax = float.MinValue;
                for (float fx = 0; fx <= 1.001f; fx += 0.125f)
                    for (float fz = 0; fz <= 1.001f; fz += 0.125f) hmax = MathF.Max(hmax, w.Height(x0 + sz.X * fx, z0 + sz.Y * fz));
                b.BaseY = (int)MathF.Ceiling(hmax + 0.05f) - 0.1f;
            }
            s.Buildings.Add(b);
            int bi = s.Buildings.Count - 1;
            PoiBlocks.PlanKinds[kind](w, s, b, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xA27C)));
            b.State = only ?? (k++ % 3) switch { 0 => PoiState.Intakt, 1 => PoiState.Zerstoert, _ => PoiState.Ruine };
            b.Ruined = b.State == PoiState.Ruine;
            PoiBlocks.KindOpenings[kind](b, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0x0DD0)));
        }
    }
}
