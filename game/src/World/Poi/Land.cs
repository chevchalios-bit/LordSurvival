using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Gemeinsame Bausteine der ländlichen POIs (POI-Bauer 1: Bauernhaus, Scheune, Stall, Schuppen, Unterstand, Hof; ls-gen-3.1).
/// Nur Katalogblöcke mit Spielerstatik (PoiBlocks), keine Modelle. Öffnungen aus ganzen Blöcken (MASSSTAB 3.2).
/// </summary>
internal static class LandBau
{
    public static readonly (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) Wood =
        (BMat.Holz, BMat.Holz, BMat.Holz, BMat.Holz, BMat.Holz, BMat.Ziegel, BMat.Beton);

    /// <summary>Zellrahmen wie PoiBlocks.Design (Ecken auf Zellmitten).</summary>
    public static (int x0, int z0, int x1, int z1) Box(Building b)
    {
        var fp = b.Footprint;
        int x0 = (int)MathF.Round(fp.Position.X - 0.5f), z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        return (x0, z0, x0 + (int)MathF.Round(b.Size.X), z0 + (int)MathF.Round(b.Size.Y));
    }

    /// <summary>Stabile Variante je Gebäude (aus der Lage, unabhängig vom Zufallsstrom): 0 .. n-1.</summary>
    public static int Variant(Building b, int n, ulong salt = 0) => b.Style >= 0 ? b.Style % n : (int)(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E37 + (ulong)(long)MathF.Round(b.Center.Y * 2), 0xFA21 + salt) % (ulong)n);

    /// <summary>Örtlicher Rahmen einer Seite: u läuft entlang der Wand dieser Seite (0 .. Wu), v von ihr nach innen (0 .. Wv).</summary>
    public readonly struct Frame
    {
        public readonly int X0, Z0, X1, Z1, Side, Wu, Wv;
        public Frame(int x0, int z0, int x1, int z1, int side)
        {
            X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Side = side & 3;
            Wu = Side is 0 or 2 ? x1 - x0 : z1 - z0; Wv = Side is 0 or 2 ? z1 - z0 : x1 - x0;
        }
        public Frame(Plan p, int side) : this(p.X0, p.Z0, p.X1, p.Z1, side) { }
        public (int x, int z) At(int u, int v) => Side switch
        {
            0 => (X0 + u, Z0 + v), 2 => (X1 - u, Z1 - v), 1 => (X1 - v, Z0 + u), _ => (X0 + v, Z1 - u),
        };
        /// <summary>Normale der Seite nach außen.</summary>
        public (int x, int z) Out => Side switch { 0 => (0, -1), 2 => (0, 1), 1 => (1, 0), _ => (-1, 0) };
        /// <summary>Richtung von u in Weltzellen.</summary>
        public (int x, int z) U => Side switch { 0 => (1, 0), 2 => (-1, 0), 1 => (0, 1), _ => (0, -1) };
        /// <summary>Drehung eines Wandblocks parallel zu u (true) bzw. v (false): entlang x = 0, entlang z = 1.</summary>
        public int WallRot(bool alongU) => (Side is 0 or 2) == alongU ? 0 : 1;
        public Vector2 Pos(int u, int v) { var c = At(u, v); return new Vector2(c.x + 0.5f, c.z + 0.5f); }
        public Vector2 OutV => new(Out.x, Out.z);
    }

    /// <summary>Außenwand-Ring einer Lage (Ecken wv_em_4, Wände q_r8_r8_m2 mittig), z. B. 4. Lage der Scheune oder Kniestock.</summary>
    public static void Ring(Plan p, int y, BMat m, Func<int, int, bool> skip = null)
    {
        for (int x = p.X0; x <= p.X1; x++)
            for (int z = p.Z0; z <= p.Z1; z++)
            {
                bool ex = x == p.X0 || x == p.X1, ez = z == p.Z0 || z == p.Z1;
                if (!ex && !ez) continue;
                if (skip != null && skip(x, z)) continue;
                if (ex && ez) Put(p, x, y, z, WallCorner, m, x == p.X0 ? (z == p.Z0 ? 0 : 3) : (z == p.Z0 ? 1 : 2), Part.Ecke);
                else Put(p, x, y, z, WallMid, m, ez ? 0 : 1, Part.Wand);
            }
    }

    /// <summary>Tor oder Doppeltür aus ganzen Blöcken: Wandzellen der Seite f (v = 0) von u0 für w Zellen und h Lagen ab Boden frei.</summary>
    public static void Carve(Plan p, Frame f, int u0, int w, int h)
    {
        for (int u = u0; u < u0 + w; u++)
        {
            var c = f.At(u, 0);
            for (int y = p.Yg; y < p.Yg + h; y++) p.Cells.Remove((c.x, y, c.z));
        }
    }

    /// <summary>Zufahrt vor einem Tor: flache Rampe (dp_4_8) auf Bodenhöhe, wo das Gelände knapp darunter liegt, sonst Stufen.</summary>
    public static void GateRamp(WorldGen w, Plan p, Frame f, int u0, int width, BMat m)
    {
        var o = f.Out;
        for (int u = u0; u < u0 + width; u++)
        {
            var c = f.At(u, 0);
            int rx = c.x + o.x, rz = c.z + o.z;
            if (p.Cells.ContainsKey((rx, p.Yg - 1, rz))) continue;
            float hmin = MathF.Min(MathF.Min(w.Height(rx, rz), w.Height(rx + 1, rz)), MathF.Min(w.Height(rx, rz + 1), w.Height(rx + 1, rz + 1)));
            float ground = PreviewPlinth is float pp ? p.Yg - pp : hmin;
            if (p.Yg - ground <= 0.6f)
            {
                Put(p, rx, p.Yg - 1, rz, Plate(4, 8), m, RiseRot(-o.x, -o.z), Part.Fundament);
                Column(w, p, rx, p.Yg - 1, rz, BMat.Ziegel);   // Bohlenrampe auf Ziegelunterbau
            }
            else StepsAt(w, p, c, o, m, 0, BMat.Ziegel);
        }
    }

    /// <summary>
    /// Flügel eines Katalog-Tors (BuildDoors, z. B. scheunentor_4x3, doppeltuer_2x2) in der Öffnung u0 … u0+w der Seite f, als Quader am Plan.
    /// Gut erhalten offen (fluchtartig verlassen), zerstört ein Flügel offen und einer abgerissen am Boden, Ruine ohne Flügel.
    /// Die Angeln liegen an der Wandaußenfläche (Wand q_r8_r8_m2 mittig in der Zelle).
    /// </summary>
    public static void GateLeaves(Plan p, Frame f, int u0, int w, string key, int? yBase = null, float inset = 0.5f - 0.125f)
    {
        var d = BuildDoors.Find(key);
        if (d == null || p.State == PoiState.Ruine) return;
        int yb = yBase ?? p.Yg;
        var cells = new HashSet<(int, int, int)>();
        for (int u = u0; u < u0 + w; u++) { var c = f.At(u, 0); for (int y = yb; y < yb + d.H; y++) cells.Add((c.x, y, c.z)); }
        var o = f.Out;
        int rot = o.z < 0 ? 0 : o.x > 0 ? 1 : o.z > 0 ? 2 : 3;   // lokal −z = außen
        (int x, int y, int z)? anchor = null;
        foreach (var (cx, cy, cz) in cells)
            if (cy == yb && BuildDoors.Cells(d, (cx, cy, cz), rot).ToHashSet().SetEquals(cells)) { anchor = (cx, cy, cz); break; }
        if (anchor is not { } a) return;
        var shift = new Vector3(-o.x, 0, -o.z) * inset;   // von der Zellkante an die Wandaußenfläche (Zaun am Rand: 0,05)
        var boxes = BuildDoors.WorldLeaves(d, a, rot, 3).ToList();
        for (int i = 0; i < boxes.Count; i++)
        {
            var (mn, mx) = boxes[i];
            mn += shift; mx += shift;
            if (p.State == PoiState.Zerstoert && i == boxes.Count - 1)
            {
                // abgerissener Flügel liegt flach vor dem Tor
                var size = mx - mn; float len = MathF.Max(size.X, size.Z), hgt = size.Y;
                var c0 = (mn + mx) / 2;
                var at = new Vector3(c0.X, yb + d.Thick / 2 + 0.02f, c0.Z) + new Vector3(o.x, 0, o.z) * (hgt / 2 - len / 2);
                var sz = o.x != 0 ? new Vector3(hgt, d.Thick, len) : new Vector3(len, d.Thick, hgt);
                bool blocked = false;
                for (int x = (int)MathF.Floor(at.X - sz.X / 2 + 0.02f); x <= (int)MathF.Floor(at.X + sz.X / 2 - 0.02f); x++)
                    for (int z = (int)MathF.Floor(at.Z - sz.Z / 2 + 0.02f); z <= (int)MathF.Floor(at.Z + sz.Z / 2 - 0.02f); z++)
                        if (p.Cells.TryGetValue((x, yb, z), out var bc) && bc.Part != Part.Fundament) blocked = true;
                if (!blocked) p.Props.Add((at, sz, "Torfluegel", Mat.Wood));
                continue;
            }
            p.Props.Add(((mn + mx) / 2, mx - mn, "Torfluegel", Mat.Wood));
        }
    }

    /// <summary>Holzleiter (Katalog lt_h) in einer Zelle, an der Fläche zur Richtung d, von y0 für n Lagen.</summary>
    public static void Ladder(Plan p, int x, int z, int y0, int n, (int x, int z) d)
    {
        int id = Blocks.Find("lt_h");
        if (id < 0) return;
        for (int y = y0; y < y0 + n; y++) Put(p, x, y, z, (BShape)id, BMat.Holz, RiseRot(d.x, d.z), Part.Stuetze);
    }

    /// <summary>Pfosten aus Holz (Säule) von y0 für n Lagen.</summary>
    public static void Post(Plan p, int x, int z, int y0, int n, BMat m = BMat.Holz)
    {
        for (int y = y0; y < y0 + n; y++) Put(p, x, y, z, BShape.Saeule, m, 0, Part.Stuetze);
    }

    /// <summary>Deckenstreifen innen an der Wandzelle (schließt die Fuge zwischen Wand auf Zellmitte und Boden-/Deckenplatte), nur an geraden Wänden.</summary>
    public static void EdgeStrips(Plan p, int y, BMat m)
    {
        for (int x = p.X0 + 1; x < p.X1; x++) { Strip(p, (x, y, p.Z0), 2, m); Strip(p, (x, y, p.Z1), 0, m); }
        for (int z = p.Z0 + 1; z < p.Z1; z++) { Strip(p, (p.X0, y, z), 1, m); Strip(p, (p.X1, y, z), 3, m); }
    }

    private static void Strip(Plan p, (int x, int y, int z) c, int dir, BMat m)
    {
        if (p.Cells.TryGetValue(c, out var host) && host.Part is Part.Wand or Part.Giebel) p.Extra.Add((c, new Cell(CeilStrip, m, StripRot(dir), Part.Decke)));
    }

    // ------------------------------------------------------------------ Requisiten aus Teilen (keine Modelle)

    /// <summary>Strohballen (rechteckig 1,1 × 0,5 × 0,4 m) als Stapel; at = Mitte unten.</summary>
    public static void Bales(Plan p, Vector3 at, bool alongX, int layers, int perLayer)
    {
        var sz = alongX ? new Vector3(1.1f, 0.4f, 0.5f) : new Vector3(0.5f, 0.4f, 1.1f);
        var step = alongX ? new Vector3(0, 0, 0.52f) : new Vector3(0.52f, 0, 0);
        for (int l = 0; l < layers; l++)
            for (int i = 0; i < perLayer - l; i++)
                p.Props.Add((at + step * (i - (perLayer - l - 1) / 2f) + new Vector3(0, 0.2f + l * 0.41f, 0), sz, "Strohballen", Mat.Wood));
    }

    /// <summary>Brennholzstapel (Scheite quer) 0,4 m tief; at = Mitte unten, length entlang der Achse.</summary>
    public static void Firewood(Plan p, Vector3 at, bool alongX, float length, float height)
    {
        var axis = alongX ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
        int n = Math.Max(1, (int)(length / 0.5f));
        for (int i = 0; i < n; i++)
        {
            float h = height * (i == 0 || i == n - 1 ? 0.8f : 1f);
            var c = at + axis * ((i + 0.5f) * length / n - length / 2) + new Vector3(0, h / 2, 0);
            p.Props.Add((c, alongX ? new Vector3(length / n - 0.02f, h, 0.4f) : new Vector3(0.4f, h, length / n - 0.02f), "Brennholz", Mat.Wood));
        }
        // Abdeckbrett oben
        p.Props.Add((at + new Vector3(0, height + 0.015f, 0), alongX ? new Vector3(length + 0.1f, 0.03f, 0.5f) : new Vector3(0.5f, 0.03f, length + 0.1f), "Brett", Mat.Wood));
    }

    /// <summary>Leiterwagen/Anhänger aus Teilen (2 × 1,3 m Ladefläche, Räder, Deichsel); at = Mitte unten.</summary>
    public static void Cart(Plan p, Vector3 at, bool alongX, bool tipped)
    {
        void P(float a, float y, float c, float sa, float sy, float sc, Mat m, string name = "Wagen")
            => p.Props.Add((at + (alongX ? new Vector3(a, y, c) : new Vector3(c, y, a)), alongX ? new Vector3(sa, sy, sc) : new Vector3(sc, sy, sa), name, m));
        float lift = tipped ? 0.1f : 0.45f;
        P(0, lift + 0.05f, 0, 2.0f, 0.06f, 1.3f, Mat.Wood);                     // Ladefläche
        foreach (int s in new[] { -1, 1 }) P(0, lift + 0.3f, s * 0.62f, 2.0f, 0.45f, 0.04f, Mat.Wood);   // Bordwände
        P(-0.98f, lift + 0.3f, 0, 0.04f, 0.45f, 1.2f, Mat.Wood);
        if (!tipped)
        {
            foreach (int s in new[] { -1, 1 }) foreach (float a in new[] { -0.6f, 0.6f }) P(a, 0.33f, s * 0.72f, 0.66f, 0.66f, 0.08f, Mat.Steel);   // Räder
            P(0, 0.33f, 0, 0.08f, 0.08f, 1.5f, Mat.Steel);                                                                                       // Achse
            P(1.45f, 0.45f, 0, 0.9f, 0.06f, 0.06f, Mat.Wood);                                                                                     // Deichsel
        }
    }

    /// <summary>Futtertrog/Krippe aus Teilen; at = Mitte unten.</summary>
    public static void Trough(Plan p, Vector3 at, bool alongX, float length)
    {
        var sz = alongX ? new Vector3(length, 0.12f, 0.5f) : new Vector3(0.5f, 0.12f, length);
        p.Props.Add((at + new Vector3(0, 0.06f, 0), sz, "Krippe", Mat.Concrete));
        foreach (int s in new[] { -1, 1 })
            p.Props.Add((at + (alongX ? new Vector3(0, 0.3f, s * 0.22f) : new Vector3(s * 0.22f, 0.3f, 0)), alongX ? new Vector3(length, 0.36f, 0.06f) : new Vector3(0.06f, 0.36f, length), "Krippe", Mat.Concrete));
    }

    /// <summary>Lose Stroheinstreu auf dem Boden (flach).</summary>
    public static void Straw(Plan p, Vector2 c, Vector2 sz, float y) => p.Props.Add((new Vector3(c.X, y + 0.02f, c.Y), new Vector3(sz.X, 0.04f, sz.Y), "Stroh", Mat.Wood));

    /// <summary>Werkzeug an der Wand (Rechen, Schaufel, Heugabel) als schmale Teile; at = Fuß, d = zur Wand.</summary>
    public static void Tools(Plan p, Vector3 at, (int x, int z) along)
    {
        for (int i = 0; i < 3; i++)
        {
            var c = at + new Vector3(along.x, 0, along.z) * (i * 0.25f);
            p.Props.Add((c + new Vector3(0, 0.75f, 0), new Vector3(0.04f, 1.5f, 0.04f), "Werkzeug", Mat.Wood));
            p.Props.Add((c + new Vector3(0, 0.08f, 0), along.x != 0 ? new Vector3(0.22f, 0.16f, 0.03f) : new Vector3(0.03f, 0.16f, 0.22f), "Werkzeug", Mat.Steel));
        }
    }

    /// <summary>Ausrichtung eines Gebäudes zu einem Punkt: Seite (wie DoorSide), deren Normale am ehesten zum Punkt zeigt.</summary>
    public static int SideToward(Vector2 from, Vector2 to)
    {
        var d = to - from;
        return MathF.Abs(d.X) > MathF.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
    }

    /// <summary>Bauplatz um n Zellen an Seite side verkleinern (wie PoiPlan.Articulate).</summary>
    public static void Cut(Building b, int side, int n)
    {
        var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
        bool z = side is 0 or 2;
        b.Size -= z ? new Vector2(0, n) : new Vector2(n, 0);
        b.Center -= o * (n / 2f);
    }

    public static IEnumerable<(int x, int y, int z)> CellsOf(Plan p, Part part) => p.Cells.Where(kv => kv.Value.Part == part).Select(kv => kv.Key);
}
