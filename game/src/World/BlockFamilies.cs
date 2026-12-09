using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Formfamilien des Blockkatalogs (Board M2-27b, Master v18 04d: mindestens so viele Blockformen wie das Vorbild, lieber mehr).
/// Jede Familie erzeugt Formen aus wenigen Maßen (Viertel- und Achtelraster), eigene Entwürfe und eigene Namen.
/// Formen, die nur gedreht, gekippt oder gespiegelt einer anderen gleichen, verwirft der Katalog (keine Dubletten).
/// Schlüssel bleiben fest: neue Familien nur hinten anhängen, bestehende Schlüssel nie umbenennen (Spielstände).
/// Alle Teile sind konvex (Kästen oder beschnittene Kästen); hohle oder runde Formen bestehen aus mehreren Teilen.
/// </summary>
public static class BlockFamilies
{
    private static List<Blocks.Def> _o;
    private static string _cat, _grp;

    private static void Add(string key, string name, params BlockPoly[] parts)
    {
        var p = parts.Where(x => x != null).ToArray();
        if (p.Length == 0) return;
        _o.Add(new Blocks.Def { Key = key, Name = name, Cat = _cat, Group = _grp ?? name, Parts = p });
    }
    /// <summary>Form mit Beiteilen (fester Baustoff Blech, z. B. Rinne am Dachüberstand): erst die Teile im Blockbaustoff, dann die Beiteile.</summary>
    private static void AddT(string key, string name, BlockPoly[] main, params BlockPoly[] trim)
    {
        var m = main.Where(x => x != null).ToArray();
        var t = trim.Where(x => x != null).ToArray();
        if (m.Length == 0 || t.Length == 0) { Add(key, name, m.Concat(t).ToArray()); return; }
        _o.Add(new Blocks.Def { Key = key, Name = name, Cat = _cat, Group = _grp ?? name, Parts = m.Concat(t).ToArray(), TrimFrom = m.Length });
    }
    private static void AddWidthsT(string key, string name, int count, BlockPoly[] main, BlockPoly[] trim)
    {
        for (int i = 0; i < count && i < Widths.Length; i++)
        {
            var w = Widths[i];
            AddT(key + w.key, name + w.name, Narrow(main, w.x0, w.x1), Narrow(trim, w.x0, w.x1));
        }
    }
    /// <summary>Konvexes Prisma entlang x aus einem Vieleck in der z-y-Ebene.</summary>
    private static BlockPoly PrismX(IList<Vector2> zy, float x0, float x1) => BlockPoly.PrismY(zy, x0, x1).Map(v => new Vector3(v.Y, v.Z, v.X));
    private static void Cat(string c, string g = null) { _cat = c; _grp = g; }

    private static BlockPoly Bx(float x0, float y0, float z0, float x1, float y1, float z1) =>
        x1 - x0 < 1e-4f || y1 - y0 < 1e-4f || z1 - z0 < 1e-4f ? null : BlockPoly.Box(x0, y0, z0, x1, y1, z1);

    /// <summary>Bruch als Text (⅛-Raster).</summary>
    public static string Fr(float v)
    {
        int e = (int)MathF.Round(v * 8);
        if (MathF.Abs(v * 8 - e) > 1e-3f) return v.ToString("0.##");
        return e switch { 0 => "0", 1 => "⅛", 2 => "¼", 3 => "⅜", 4 => "½", 5 => "⅝", 6 => "¾", 7 => "⅞", 8 => "1", 12 => "1½", 16 => "2", _ => (e / 8f).ToString("0.###") };
    }
    private static string K(float v) => ((int)MathF.Round(v * 8)).ToString();
    private static int Deg(float rise, float run) => (int)MathF.Round(MathF.Atan2(rise, run) * 180f / MathF.PI);

    /// <summary>Breiten entlang x (ganze Zelle, halbe am Rand/mittig, Viertel am Rand/mittig).</summary>
    private static readonly (float x0, float x1, string key, string name)[] Widths =
    {
        (0, 1, "", ""), (0, 0.5f, "_h", ", halbe Breite"), (0.25f, 0.75f, "_hm", ", halbe Breite mittig"), (0, 0.25f, "_v", ", Viertelbreite"), (0.375f, 0.625f, "_vm", ", Viertelbreite mittig"),
    };
    private static BlockPoly[] Narrow(BlockPoly[] parts, float x0, float x1)
    {
        if (x0 == 0 && x1 == 1) return parts;
        var r = new List<BlockPoly>();
        foreach (var p in parts)
        {
            var q = p.Clip(1, 0, 0, x1)?.Clip(-1, 0, 0, -x0);
            if (q != null) r.Add(q);
        }
        return r.ToArray();
    }
    private static void AddWidths(string key, string name, int count, params BlockPoly[] parts)
    {
        for (int i = 0; i < count && i < Widths.Length; i++)
        {
            var w = Widths[i];
            Add(key + w.key, name + w.name, Narrow(parts, w.x0, w.x1));
        }
    }

    // ------------------------------------------------------------------ Profile (Querschnitt in y-z, entlang x gezogen)

    /// <summary>Bereich über einer Kurve y = f(z) in der Zelle, als senkrechte Streifen (je Streifen ein konvexes Teil).</summary>
    private static BlockPoly[] AboveCurve(Func<float, float> f, int n, float x0 = 0, float x1 = 1, float yTop = 1)
    {
        var r = new List<BlockPoly>();
        for (int i = 0; i < n; i++)
        {
            float za = i / (float)n, zb = (i + 1) / (float)n;
            float ya = Math.Clamp(f(za), 0, yTop), yb = Math.Clamp(f(zb), 0, yTop);
            if (ya >= yTop - 1e-4f && yb >= yTop - 1e-4f) continue;
            var p = Bx(x0, 0, za, x1, yTop, zb);
            if (p == null) continue;
            // y ≥ ya + (yb − ya)·(z − za)/(zb − za)
            float k = (yb - ya) / (zb - za);
            p = p.Clip(new Vector3(0, -1, k), -(ya - k * za));
            if (p != null) r.Add(p);
        }
        return r.ToArray();
    }

    /// <summary>Bereich unter einer Kurve y = f(z) in der Zelle (Streifen).</summary>
    private static BlockPoly[] BelowCurve(Func<float, float> f, int n, float x0 = 0, float x1 = 1)
    {
        var r = new List<BlockPoly>();
        for (int i = 0; i < n; i++)
        {
            float za = i / (float)n, zb = (i + 1) / (float)n;
            float ya = Math.Clamp(f(za), 0, 1), yb = Math.Clamp(f(zb), 0, 1);
            if (ya <= 1e-4f && yb <= 1e-4f) continue;
            var p = Bx(x0, 0, za, x1, 1, zb);
            float k = (yb - ya) / (zb - za);
            p = p?.Clip(new Vector3(0, 1, -k), ya - k * za);
            if (p != null) r.Add(p);
        }
        return MergeBoxes(r);
    }

    private static BlockPoly[] MergeBoxes(List<BlockPoly> r) => r.ToArray();

    /// <summary>Konvexes Vieleck in der x-z-Ebene (Grundriss), Höhe y0..y1.</summary>
    private static BlockPoly Prism(float y0, float y1, params Vector2[] xz) => BlockPoly.PrismY(xz, y0, y1)?.Clip(0, -1, 0, 0)?.Clip(0, 1, 0, 1);
    /// <summary>Rohr von a nach b (Achsrichtung beliebig, 8-eckig umschrieben), beschnitten auf die Zelle.</summary>
    private static BlockPoly Tube(Vector3 a, Vector3 b, float r)
    {
        float len = (b - a).Length();
        var basis = new Basis(new Quaternion(Vector3.Up, (b - a) / len));
        return ClipCell(BlockPoly.PrismY(Arc(0, 0, r / MathF.Cos(MathF.PI / 12), 0, 360, 12, false), 0, len).Map(v => a + basis * v));
    }

    private static BlockPoly ClipCell(BlockPoly p) => p?.Clip(-1, 0, 0, 0)?.Clip(1, 0, 0, 1)?.Clip(0, -1, 0, 0)?.Clip(0, 1, 0, 1)?.Clip(0, 0, -1, 0)?.Clip(0, 0, 1, 1);

    /// <summary>Kreis-Vieleck um (cx, cz), Radius r, Winkel a0..a1 (Grad), n Abschnitte; mit Mittelpunkt bei Teilkreisen.</summary>
    private static Vector2[] Arc(float cx, float cz, float r, float a0, float a1, int n, bool center)
    {
        var l = new List<Vector2>();
        if (center) l.Add(new Vector2(cx, cz));
        for (int i = 0; i <= n; i++)
        {
            float a = (a0 + (a1 - a0) * i / n) * MathF.PI / 180f;
            l.Add(new Vector2(cx + r * MathF.Cos(a), cz + r * MathF.Sin(a)));
        }
        if (!center && MathF.Abs(a1 - a0) >= 359.9f) l.RemoveAt(l.Count - 1);
        return l.ToArray();
    }
    private static int Seg(float r) => r <= 0.13f ? 8 : r <= 0.3f ? 12 : 16;

    /// <summary>Zylinder (Achse senkrecht) mit Umschreibung durch Tangentialebenen, beschnitten auf die Zelle.</summary>
    private static BlockPoly Cyl(float cx, float cz, float r, float y0, float y1, float a0 = 0, float a1 = 360)
    {
        int n = Seg(r) * (int)MathF.Ceiling((a1 - a0) / 360f * 4) / 4;
        n = Math.Max(n, 4);
        bool full = a1 - a0 >= 359.9f;
        var pts = Arc(cx, cz, r, a0, a1, full ? Seg(r) : n, !full);
        return ClipCell(BlockPoly.PrismY(pts, y0, y1));
    }

    /// <summary>Kugel (umschrieben durch Ebenen), beschnitten auf die Zelle und optional auf weitere Halbräume.</summary>
    private static BlockPoly Ball(Vector3 c, float r, int lat = 6, int lon = 12)
    {
        var p = BlockPoly.Box(c - Vector3.One * r, c + Vector3.One * r);
        for (int i = 1; i < lat; i++)
        {
            float th = MathF.PI * i / lat - MathF.PI / 2;
            for (int j = 0; j < lon; j++)
            {
                float ph = 2 * MathF.PI * (j + 0.5f * (i & 1)) / lon;
                var n = new Vector3(MathF.Cos(th) * MathF.Cos(ph), MathF.Sin(th), MathF.Cos(th) * MathF.Sin(ph));
                p = p?.Clip(n, n.Dot(c) + r);
            }
        }
        return ClipCell(p);
    }

    // ------------------------------------------------------------------ Katalog

    public static List<Blocks.Def> Build()
    {
        _o = new List<Blocks.Def>();
        Quader();
        Achtel();
        Rampen();
        Keile();
        Rund();
        Traeger();
        Treppen();
        Dach();
        Zierleisten();
        Rahmen();
        Zaeune();
        Bau();
        Ruinen();
        Wandverbindungen();
        Schrift();
        Ausbau();
        Saeulen();
        Gelaendertreppen();
        Fasen();
        ZaunExtras();
        RuinenExtras();
        Ergaenzungen();
        Entwaesserung();
        var r = _o; _o = null;
        return r;
    }

    // ---- Dachentwässerung (am Katalogende angehängt, damit bestehende Kennungen und Stichproben gleich bleiben)

    private static void Entwaesserung()
    {
        Cat("Dach", "Rinnen und Fallrohre");
        // Dachentwässerung (Lord 9.12. „Dachrinnen … an und auf den Häusern“, Musterhaus): Vorbild hat Rinnen und dünne Rohre als Formen.
        // Rinne am Dachüberstand dpu (Lage 0: Wand auf +z, Traufkante/Stirnbrett bei z 0,47–0,5): hängt vor dem Stirnbrett, Oberkante unter der Tropfkante.
        {
            // Halbrundrinne Ø 15 cm (Mitte z 0,395 / y 0,47, Blech 1,5 mm → 1,5 cm Wand) mit Wulst vorn; Rinne, Stutzen, Rohre und Schellen sind Beiteile aus Blech.
            const float gz0 = 0.32f, gz1 = 0.47f, gy1 = 0.47f, gw = 0.015f, cz = 0.395f, gr = 0.075f;
            Vector2 R(float a, float r) => new(cz + r * MathF.Cos(a * MathF.PI / 180f), gy1 + r * MathF.Sin(a * MathF.PI / 180f));
            BlockPoly[] Gutter(float x0, float x1)
            {
                var l = new List<BlockPoly>();
                for (int i = 0; i < 6; i++) { float a0 = 180 + 30 * i, a1 = a0 + 30; l.Add(PrismX(new[] { R(a0, gr), R(a1, gr), R(a1, gr - gw), R(a0, gr - gw) }, x0, x1)); }
                l.Add(Tube(new Vector3(x0, gy1, gz0 + 0.006f), new Vector3(x1, gy1, gz0 + 0.006f), 0.012f));   // Wulst
                return l.ToArray();
            }
            BlockPoly Cap(float x0, float x1) => PrismX(Arc(cz, gy1, gr, 180, 360, 6, false), x0, x1);
            const float px = 0.15f, pz = 0.395f, wz = 0.94f, pr = 0.045f;   // Ablauf 0,15 vom Zellrand, Fallrohr an der Wand bei z 0,94
            BlockPoly Clamp(float y, float z) => Tube(new Vector3(px, y, z), new Vector3(px, y + 0.03f, z), pr + 0.008f);
            foreach (var t in new[] { 0.125f, 0.25f })
            {
                float d = t * 1.4142f;
                var over = new[] { Ramp(0, 1)?.Clip(new Vector3(0, -1, 1), d)?.Clip(0, 0, -1, -0.5f), Bx(0, 0.5f - d - 0.06f, 0.47f, 1, 0.5f, 0.5f) };
                AddWidthsT($"dpur_{K(t)}", $"Dachüberstand 45° {Fr(t)} mit Dachrinne", 3, over, Gutter(0, 1));
                AddWidthsT($"dpure_{K(t)}", $"Dachüberstand 45° {Fr(t)} mit Rinnenende", 2, over, Gutter(0, 1).Append(Cap(0, gw)).ToArray());
                AddT($"dpura_{K(t)}", $"Dachüberstand 45° {Fr(t)} mit Rinnenablauf", over, Gutter(0, 1).Append(Cyl(px, pz, pr, 0, gy1 - gr + 0.005f)).ToArray());
            }
            Add("fr_s", "Fallrohr-Knie vom Rinnenablauf an die Wand",
                Tube(new Vector3(px, 1, pz), new Vector3(px, 0.93f, pz), pr), Tube(new Vector3(px, 0.95f, pz), new Vector3(px, 0.4f, wz), pr), Tube(new Vector3(px, 0.42f, wz), new Vector3(px, 0, wz), pr));
            Add("fr_g", "Fallrohr an der Wand mit Schelle", Tube(new Vector3(px, 0, wz), new Vector3(px, 1, wz), pr), Clamp(0.6f, wz), Bx(px - 0.02f, 0.6f, wz, px + 0.02f, 0.63f, 1));
            Add("fr_a", "Fallrohr-Auslauf unten", Tube(new Vector3(px, 1, wz), new Vector3(px, 0.2f, wz), pr), Tube(new Vector3(px, 0.22f, wz), new Vector3(px, 0.05f, wz - 0.17f), pr));
            // freie Rinne (Profil wie „rinne“): Ende und Außenecke
            var rn = new[] { Bx(0, 0.88f, 0, 1, 0.9f, 0.15f), Bx(0, 0.88f, 0, 1, 1, 0.02f), Bx(0, 0.88f, 0.13f, 1, 1, 0.15f) };
            Add("rinne_e", "Dachrinne, Ende", rn.Append(Bx(0, 0.88f, 0, gw, 1, 0.15f)).ToArray());
            var rz = new[] { Bx(0, 0.88f, 0.15f, 0.15f, 0.9f, 1), Bx(0, 0.88f, 0.15f, 0.02f, 1, 1), Bx(0.13f, 0.88f, 0.15f, 0.15f, 1, 1) };
            Add("rinne_ea", "Dachrinne, Außenecke", rn.Concat(rz).ToArray());
            // Dünne Wand mittig (q_r8_r8_m2, z 0,375–0,625, Musterhaus): Fallrohr liegt in der Wandzelle an der Außenseite (z 0,32), Rohr als Beiteil aus Blech.
            // Knie über zwei Zellen: fr_s2 in der Überstandsspalte unter dem Ablauf, wfr_s in der Wandzelle daneben (eine gerade Linie).
            const float tz = 0.32f;
            var a0 = new Vector3(px, 0.9f, pz); var a1 = new Vector3(px, 0.1f, 1 + tz);
            BlockPoly[] Wall() => new[] { Bx(0, 0, 0.375f, 1, 1, 0.625f) };
            Add("fr_s2", "Fallrohr-Knie vom Rinnenablauf zur dünnen Wand (Teil vor der Wand)", Tube(new Vector3(px, 1, pz), new Vector3(px, 0.88f, pz), pr), Tube(a0, a1, pr));
            AddT("wfr_s", "Wand dünn mit Fallrohr-Knie (Teil in der Wandzelle)", Wall(), Tube(a0 - new Vector3(0, 0, 1), a1 - new Vector3(0, 0, 1), pr), Tube(new Vector3(px, 0.12f, tz), new Vector3(px, 0, tz), pr));
            AddT("wfr_g", "Wand dünn mit Fallrohr und Schelle", Wall(), Tube(new Vector3(px, 0, tz), new Vector3(px, 1, tz), pr), Clamp(0.6f, tz), Bx(px - 0.02f, 0.6f, tz, px + 0.02f, 0.63f, 0.375f));
            AddT("wfr_a", "Wand dünn mit Fallrohr-Auslauf", Wall(), Tube(new Vector3(px, 1, tz), new Vector3(px, 0.2f, tz), pr), Tube(new Vector3(px, 0.22f, tz), new Vector3(px, 0.05f, tz - 0.17f), pr));
        }
    }

    // ---- Würfel, Platten, Wände, Balken, Klötze: alle Kästen aus Achtel-/Viertelmaßen

    private static void Quader()
    {
        // Abschnitt je Achse: Länge und Lage (am Rand oder mittig)
        var iv = new List<(float a, float b, string k, float len, bool mid)>();
        foreach (var len in new[] { 1f, 0.75f, 0.625f, 0.5f, 0.375f, 0.25f, 0.125f })
        {
            iv.Add((0, len, "r" + K(len), len, false));
            if (len < 1 && len != 0.625f && len != 0.375f) iv.Add(((1 - len) / 2, (1 + len) / 2, "m" + K(len), len, true));
        }
        iv.Add((0.125f, 0.375f, "q2", 0.25f, true));   // Viertel mit Achtelabstand (Vorsatzschale, Sockel)
        foreach (var x in iv) foreach (var y in iv) foreach (var z in iv)
        {
            var axes = new[] { x, y, z };
            int full = axes.Count(a => a.len >= 1);
            if (full == 3) continue;
            string key = $"q_{x.k}_{y.k}_{z.k}";
            var dims = axes.Where(a => a.len < 1).OrderByDescending(a => a.len).ToArray();
            string lage = dims.All(a => !a.mid) ? "" : dims.All(a => a.mid) ? ", mittig" : ", Kante mittig";
            string name;
            if (full == 2)
            {
                var t = dims[0];
                Cat("Platten und Wände", "Platten");
                name = t.len >= 0.5f ? $"Teilblock {Fr(t.len)}" : $"Platte {Fr(t.len)}";
                name += t.mid ? (t.a == 0.125f ? ", Achtel versetzt" : ", mittig") : "";
            }
            else if (full == 1)
            {
                bool thin = dims[0].len <= 0.25f;
                Cat(thin ? "Säulen und Träger" : "Würfel", thin ? "Leisten und Stangen" : "Teilblöcke");
                name = (thin ? "Leiste " : "Teilblock ") + $"{Fr(dims[0].len)} × {Fr(dims[1].len)}" + lage;
            }
            else
            {
                Cat("Würfel", "Klötze");
                name = $"Klotz {Fr(dims[0].len)} × {Fr(dims[1].len)} × {Fr(dims[2].len)}" + lage;
            }
            Add(key, name, Bx(x.a, y.a, z.a, x.b, y.b, z.b));
        }
    }

    // ---- Kombinationen aus Achtelwürfeln (½ × ½ × ½), zusammenhängend

    private static void Achtel()
    {
        Cat("Würfel", "Achtelkombinationen");
        for (int mask = 1; mask < 255; mask++)
        {
            int n = System.Numerics.BitOperations.PopCount((uint)mask);
            if (n < 3) continue;   // 1 und 2 sind Klötze/Teilblöcke
            if (!Connected(mask)) continue;
            Add($"o_{mask}", $"Stufenblock {n}/8", OctParts(mask));
        }
    }
    private static bool Connected(int mask)
    {
        int first = System.Numerics.BitOperations.TrailingZeroCount(mask);
        int seen = 1 << first; var st = new Stack<int>(); st.Push(first);
        while (st.Count > 0)
        {
            int c = st.Pop();
            for (int b = 0; b < 3; b++)
            {
                int nb = c ^ (1 << b);
                if ((mask >> nb & 1) == 1 && (seen >> nb & 1) == 0) { seen |= 1 << nb; st.Push(nb); }
            }
        }
        return seen == mask;
    }
    private static BlockPoly[] OctParts(int mask)
    {
        // gierig zu Kästen zusammenfassen (Bit 0 = x, Bit 1 = y, Bit 2 = z)
        var used = 0; var r = new List<BlockPoly>();
        for (int c = 0; c < 8; c++)
        {
            if ((mask >> c & 1) == 0 || (used >> c & 1) == 1) continue;
            int cells = 1 << c;
            for (int b = 0; b < 3; b++)
            {
                int ext = 0;
                for (int k = 0; k < 8; k++) if ((cells >> k & 1) == 1) ext |= 1 << (k | (1 << b));
                if ((ext & mask & ~used) == ext && (ext & cells) == 0) cells |= ext;
            }
            used |= cells;
            float x0 = 1, y0 = 1, z0 = 1, x1 = 0, y1 = 0, z1 = 0;
            for (int k = 0; k < 8; k++) if ((cells >> k & 1) == 1)
            {
                float x = (k & 1) * 0.5f, y = (k >> 1 & 1) * 0.5f, z = (k >> 2 & 1) * 0.5f;
                x0 = MathF.Min(x0, x); y0 = MathF.Min(y0, y); z0 = MathF.Min(z0, z);
                x1 = MathF.Max(x1, x + 0.5f); y1 = MathF.Max(y1, y + 0.5f); z1 = MathF.Max(z1, z + 0.5f);
            }
            r.Add(Bx(x0, y0, z0, x1, y1, z1));
        }
        return r.ToArray();
    }

    // ---- Rampen (steigen nach +z), Rampen mit Absatz, Steilrampen, Grat- und Kehlecken, Spitzen

    private static readonly float[] Lv = { 0, 0.25f, 0.5f, 0.75f, 1 };
    /// <summary>Achtelstufen für flache Dachneigungen (über 2, 4 oder 8 Felder durchlaufend).</summary>
    private static readonly float[] Lv8 = { 0, 0.125f, 0.25f, 0.375f, 0.5f, 0.625f, 0.75f, 0.875f, 1 };

    private static BlockPoly Ramp(float y0, float y1) => BlockPoly.Cell().BelowZ(y0, y1);
    /// <summary>Steilrampe: beginnt bei z0 auf dem Boden und erreicht y1 an der Rückseite.</summary>
    private static BlockPoly Steep(float z0, float y1) => BlockPoly.Cell().Clip(new Vector3(0, 1 - z0, -y1), -y1 * z0);
    /// <summary>Rampe mit Absatz: steigt von y0 bis 1 bei z1, dahinter eben.</summary>
    private static BlockPoly Shoulder(float y0, float z1) => BlockPoly.Cell().Clip(new Vector3(0, z1, -(1 - y0)), y0 * z1);
    /// <summary>Gleiche Rampe in x-Richtung (steigt nach +x).</summary>
    private static BlockPoly RampX(float y0, float y1) => BlockPoly.Cell().Clip(new Vector3(-(y1 - y0), 1, 0), y0);
    private static BlockPoly SteepX(float x0, float y1) => BlockPoly.Cell().Clip(new Vector3(-y1, 1 - x0, 0), -y1 * x0);

    private static void Rampen()
    {
        Cat("Rampen und Keile", "Rampen");
        foreach (var y0 in Lv8) foreach (var y1 in Lv8)
        {
            if (y1 <= y0) continue;
            string n = $"Rampe {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : "");
            AddWidths($"r_{K(y0)}_{K(y1)}", n, 5, Ramp(y0, y1));
        }
        Cat("Rampen und Keile", "Steilrampen");
        foreach (var z0 in new[] { 0.25f, 0.5f, 0.75f }) foreach (var y1 in new[] { 0.25f, 0.5f, 0.75f, 1f })
            AddWidths($"rs_{K(z0)}_{K(y1)}", $"Steilrampe {Deg(y1, 1 - z0)}°, Kopf {Fr(y1)}, Anlauf {Fr(z0)}", 5, Steep(z0, y1));
        Cat("Rampen und Keile", "Rampen mit Absatz");
        foreach (var y0 in new[] { 0f, 0.25f, 0.5f, 0.75f }) foreach (var z1 in new[] { 0.25f, 0.5f, 0.75f })
            AddWidths($"ra_{K(y0)}_{K(z1)}", $"Rampe mit Absatz {Deg(1 - y0, z1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + $", eben ab {Fr(z1)}", 5, Shoulder(y0, z1));

        Cat("Rampen und Keile", "Gratecken");
        foreach (var y0 in Lv8) foreach (var y1 in Lv8)
        {
            if (y1 <= y0) continue;
            Add($"rg_{K(y0)}_{K(y1)}", $"Gratecke {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), Ramp(y0, y1)?.Clip(new Vector3(-(y1 - y0), 1, 0), y0));
            Cat("Rampen und Keile", "Kehlecken");
            Add($"rk_{K(y0)}_{K(y1)}", $"Kehlecke {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), KehleParts(Ramp(y0, y1), RampX(y0, y1)));
            Cat("Rampen und Keile", "Gratecken");
        }
        foreach (var z0 in new[] { 0.25f, 0.5f, 0.75f }) foreach (var y1 in new[] { 0.25f, 0.5f, 0.75f, 1f })
        {
            Cat("Rampen und Keile", "Gratecken");
            Add($"rgs_{K(z0)}_{K(y1)}", $"Steile Gratecke {Deg(y1, 1 - z0)}°, Kopf {Fr(y1)}", Steep(z0, y1)?.Clip(new Vector3(-y1, 1 - z0, 0), -y1 * z0));
            Cat("Rampen und Keile", "Kehlecken");
            Add($"rks_{K(z0)}_{K(y1)}", $"Steile Kehlecke {Deg(y1, 1 - z0)}°, Kopf {Fr(y1)}", KehleParts(Steep(z0, y1), SteepX(z0, y1)));
        }
        foreach (var y0 in new[] { 0f, 0.25f, 0.5f, 0.75f }) foreach (var z1 in new[] { 0.25f, 0.5f, 0.75f })
        {
            Cat("Rampen und Keile", "Gratecken");
            var a = Shoulder(y0, z1);
            var b = BlockPoly.Cell().Clip(new Vector3(-(1 - y0), z1, 0), y0 * z1);
            Add($"rga_{K(y0)}_{K(z1)}", $"Gratecke mit Absatz {Deg(1 - y0, z1)}°, eben ab {Fr(z1)}", a?.Clip(new Vector3(-(1 - y0), z1, 0), y0 * z1));
            Cat("Rampen und Keile", "Kehlecken");
            Add($"rka_{K(y0)}_{K(z1)}", $"Kehlecke mit Absatz {Deg(1 - y0, z1)}°, eben ab {Fr(z1)}", KehleParts(a, b));
        }

        Cat("Rampen und Keile", "Spitzen");
        foreach (var h in new[] { 0.25f, 0.5f, 0.75f, 1f })
        {
            var c = BlockPoly.Cell();
            // Zeltspitze: vier Flächen steigen zur Mitte
            var p = c.Clip(new Vector3(0, 0.5f, -h), 0).Clip(new Vector3(0, 0.5f, h), h).Clip(new Vector3(-h, 0.5f, 0), 0).Clip(new Vector3(h, 0.5f, 0), h);
            Add($"sp4_{K(h)}", $"Zeltspitze, Höhe {Fr(h)}", p);
            // Walmende: drei Flächen
            var w = c.Clip(new Vector3(0, 0.5f, -h), 0).Clip(new Vector3(-h, 0.5f, 0), 0).Clip(new Vector3(h, 0.5f, 0), h);
            Add($"sp3_{K(h)}", $"Walmende, Höhe {Fr(h)}", w);
            // Eckspitze: zwei Flächen zur Ecke
            Add($"sp2_{K(h)}", $"Eckspitze, Höhe {Fr(h)}", c.Clip(new Vector3(0, 1, -h), 0).Clip(new Vector3(-h, 1, 0), 0).Clip(new Vector3(0, 1, h), h).Clip(new Vector3(h, 1, 0), h));
        }
        // Diagonalrampen: steigen über die Zellendiagonale
        foreach (var h in new[] { 0.5f, 1f })
        {
            Add($"rdg_{K(h)}", $"Diagonalrampe, Höhe {Fr(h)}", BlockPoly.Cell().Clip(new Vector3(-h / 2, 1, -h / 2), 0));
            Add($"rdg2_{K(h)}", $"Steile Diagonalrampe, Höhe {Fr(h)}", BlockPoly.Cell().Clip(new Vector3(-h, 1, -h), 0));
        }
        // Eckkeile (dreiseitig, über alle drei Achsen)
        foreach (var s in new[] { 1f, 1.5f, 2f })
        {
            Add($"ek_{K(s)}", $"Eckkeil {s:0.#}", BlockPoly.Cell().Clip(new Vector3(1, 1, 1), s));
            Add($"eki_{K(s)}", $"Eckkeil hohl {s:0.#}", BlockPoly.Cell().Clip(new Vector3(-1, -1, -1), -s));
        }
    }

    /// <summary>Vereinigung zweier Rampen (Kehle) ohne doppelte Flächen: zweite Rampe nur, wo die erste fehlt (x &gt; z).</summary>
    private static BlockPoly[] KehleParts(BlockPoly a, BlockPoly b)
    {
        var a1 = a?.Clip(new Vector3(1, 0, -1), 0);   // x ≤ z: Rampe in z
        var b1 = b?.Clip(new Vector3(-1, 0, 1), 0);   // x ≥ z: Rampe in x
        return new[] { a1, b1 }.Where(p => p != null).ToArray();
    }

    // ---- Senkrechte Keile, abgeschrägte Ecken, Diagonalwände

    private static void Keile()
    {
        Cat("Rampen und Keile", "Keile");
        var legs = new[] { 0.25f, 0.5f, 0.75f, 1f };
        var hs = new[] { 0.25f, 0.5f, 0.75f, 1f };
        foreach (var a in legs) foreach (var b in legs)
        {
            if (b < a) continue;
            foreach (var h in hs)
                Add($"k_{K(a)}_{K(b)}_{K(h)}", $"Keil {Fr(a)} × {Fr(b)}, Höhe {Fr(h)}", Prism(0, h, new Vector2(0, 0), new Vector2(a, 0), new Vector2(0, b)));
        }
        Cat("Rampen und Keile", "Abgeschrägte Ecken");
        foreach (var a in new[] { 0.25f, 0.5f, 0.75f }) foreach (var b in new[] { 0.25f, 0.5f, 0.75f })
        {
            if (b < a) continue;
            foreach (var h in hs)
                Add($"ka_{K(a)}_{K(b)}_{K(h)}", $"Abgeschrägte Ecke {Fr(a)} × {Fr(b)}, Höhe {Fr(h)}", Prism(0, h, new Vector2(a, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, b)));
        }
        // Keil 60° und 30° (eigene Winkel, nicht im Viertelraster)
        float t = MathF.Tan(MathF.PI / 6);
        foreach (var h in hs)
        {
            Add($"k60_{K(h)}", $"Keil 60°, Höhe {Fr(h)}", Prism(0, h, new Vector2(0, 0), new Vector2(t, 0), new Vector2(0, 1)));
            Add($"k60b_{K(h)}", $"Keil 60° breit, Höhe {Fr(h)}", Prism(0, h, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1 - t), new Vector2(0, 1)));
        }
        Add("r30", "Rampe 30°", Ramp(0, t));
        Add("r60", "Rampe 60°", Steep(1 - t, 1));
        Cat("Platten und Wände", "Diagonalwände");
        foreach (var th in new[] { 0.125f, 0.25f, 0.5f })
            foreach (var h in new[] { 0.5f, 1f })
            {
                float s2 = MathF.Sqrt(2) / 2;
                var p = Prism(0, h, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1))
                    ?.Clip(new Vector3(s2, 0, s2), s2 + th / 2)?.Clip(new Vector3(-s2, 0, -s2), -(s2 - th / 2));
                Add($"dw_{K(th)}_{K(h)}", $"Diagonalwand {Fr(th)}" + (h < 1 ? $", Höhe {Fr(h)}" : ""), p);
                var e = Prism(0, h, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1))?.Clip(new Vector3(s2, 0, s2), s2 * (1 + th));
                Add($"dwe_{K(th)}_{K(h)}", $"Diagonalwand an der Ecke {Fr(th)}" + (h < 1 ? $", Höhe {Fr(h)}" : ""), e?.Clip(new Vector3(-s2, 0, -s2), -s2 * (1 - th)));
            }
    }

    // ---- Runde Formen: Zylinder, Viertelrund, Kehlen, Bögen, Kuppeln, Rohre, gerundete Kanten

    private static void Rund()
    {
        var hs = new[] { 1f, 0.75f, 0.5f, 0.25f };
        Cat("Rund", "Rundsäulen");
        foreach (var r in new[] { 0.125f, 0.25f, 0.375f, 0.5f })
            foreach (var h in hs)
            {
                string hn = h < 1 ? $", Höhe {Fr(h)}" : "";
                Add($"zy_m_{K(r)}_{K(h)}", $"Rundsäule Ø {Fr(2 * r)}{hn}", Cyl(0.5f, 0.5f, r, 0, h));
                if (r < 0.5f)
                {
                    Add($"zy_k_{K(r)}_{K(h)}", $"Rundsäule Ø {Fr(2 * r)} an der Kante{hn}", Cyl(0.5f, r, r, 0, h));
                    Add($"zy_e_{K(r)}_{K(h)}", $"Rundsäule Ø {Fr(2 * r)} in der Ecke{hn}", Cyl(r, r, r, 0, h));
                }
            }
        Cat("Rund", "Halb- und Viertelrund");
        foreach (var h in hs)
        {
            string hn = h < 1 ? $", Höhe {Fr(h)}" : "";
            Add($"hz_{K(h)}", $"Halbrund{hn}", Cyl(0.5f, 0.5f, 0.5f, 0, h, 0, 180));
            Add($"hzr_{K(h)}", $"Halbrund am Rand{hn}", Cyl(0.5f, 0, 0.5f, 0, h, 0, 180));
            Add($"vz1_{K(h)}", $"Viertelrund groß{hn}", Cyl(0, 0, 1, 0, h, 0, 90));
            Add($"vz2_{K(h)}", $"Viertelrund klein{hn}", Cyl(0, 0, 0.5f, 0, h, 0, 90));
            Add($"vz3_{K(h)}", $"Viertelrund mittel{hn}", Cyl(0, 0, 0.75f, 0, h, 0, 90));
            // Block mit gerundeter Ecke (konvex)
            foreach (var r in new[] { 0.25f, 0.5f })
            {
                var p = Prism(0, h, Arc(1 - r, 1 - r, r, 0, 90, 6, false).Concat(new[] { new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) }).ToArray());
                Add($"gr1_{K(r)}_{K(h)}", $"Block, eine Kante gerundet {Fr(r)}{hn}", p);
                var p2 = Prism(0, h, Arc(1 - r, 1 - r, r, 0, 90, 6, false).Concat(Arc(r, 1 - r, r, 90, 180, 6, false)).Concat(new[] { new Vector2(0, 0), new Vector2(1, 0) }).ToArray());
                Add($"gr2_{K(r)}_{K(h)}", $"Block, zwei Kanten gerundet {Fr(r)}{hn}", p2);
                var p4 = Prism(0, h, Arc(1 - r, 1 - r, r, 0, 90, 6, false).Concat(Arc(r, 1 - r, r, 90, 180, 6, false)).Concat(Arc(r, r, r, 180, 270, 6, false)).Concat(Arc(1 - r, r, r, 270, 360, 6, false)).ToArray());
                Add($"gr4_{K(r)}_{K(h)}", $"Block, alle Kanten gerundet {Fr(r)}{hn}", p4);
            }
        }
        Cat("Rund", "Kehlen");
        foreach (var r in new[] { 0.5f, 0.75f, 1f })
            foreach (var h in hs)
            {
                // Zelle ohne Viertelkreis an der Ecke (0, 0): Fächer vom Gegenpunkt (1, 1)
                var arc = Arc(0, 0, r, 0, 90, 8, false);
                var parts = new List<BlockPoly>();
                var chain = new List<Vector2> { new(1, 0) };
                chain.AddRange(arc); chain.Add(new Vector2(0, 1));
                for (int i = 0; i + 1 < chain.Count; i++)
                    parts.Add(Prism(0, h, new Vector2(1, 1), chain[i], chain[i + 1]));
                Add($"kz_{K(r)}_{K(h)}", $"Hohlkehle {Fr(r)}" + (h < 1 ? $", Höhe {Fr(h)}" : ""), parts.Where(p => p != null && p.Volume() > 1e-5f).ToArray());
            }
        Cat("Rund", "Liegende Rundungen");
        foreach (var (x0, x1, wk, wn) in Widths)
        {
            // Wulst (Viertelrund liegend) und Rundkopf (oben halbrund)
            Add($"wl_{wk}", "Viertelrund liegend" + wn, BelowCurve(z => MathF.Sqrt(MathF.Max(0, 1 - z * z)), 8, x0, x1));
            Add($"wlk_{wk}", "Viertelrund liegend klein" + wn, BelowCurve(z => MathF.Sqrt(MathF.Max(0, 0.25f - z * z)), 8, x0, x1));
            Add($"rkopf_{wk}", "Rundkopf" + wn, BelowCurve(z => 0.5f + MathF.Sqrt(MathF.Max(0, 0.25f - (z - 0.5f) * (z - 0.5f))), 12, x0, x1));
            Add($"tonne_{wk}", "Tonnendach" + wn, BelowCurve(z => MathF.Sqrt(MathF.Max(0, 0.25f - (z - 0.5f) * (z - 0.5f))) * 2, 12, x0, x1));
            Add($"kl_{wk}", "Hohlkehle liegend" + wn, AboveCurve(z => 1 - MathF.Sqrt(MathF.Max(0, 1 - (1 - z) * (1 - z))), 8, x0, x1));
        }
        Cat("Rund", "Bögen");
        foreach (var (x0, x1, wk, wn) in Widths.Take(4))
            foreach (int span in new[] { 1, 2, 3, 4 })
            {
                float R = span / 2f;
                int rows = (int)MathF.Ceiling(R);
                for (int col = 0; col < (span + 1) / 2; col++)
                    for (int row = 0; row < rows + 1; row++)
                    {
                        // Zelle (col, row) im Bogenfeld; Bogen um (span/2, 0), Bereich über dem Bogen
                        float cx = R - col;
                        var parts = AboveCurve(z => { float dz = (col + z) - R; float y = MathF.Sqrt(MathF.Max(0, R * R - dz * dz)) - row; return MathF.Max(0, y); }, span == 1 ? 8 : 6, x0, x1);
                        if (parts.Length == 0) continue;
                        float vol = parts.Sum(p => p.Volume()) / (x1 - x0);
                        if (vol > 0.999f) continue;
                        Add($"bg_{span}_{col}_{row}{wk}", $"Rundbogen {span} m, Teil {col + 1}/{row + 1}{wn}", parts);
                    }
            }
        foreach (var (x0, x1, wk, wn) in Widths.Take(3))
            foreach (int span in new[] { 2, 3, 4 })
            {
                // Segmentbogen: Stich ½ m
                float s = 0.5f, half = span / 2f, R = (half * half + s * s) / (2 * s);
                for (int col = 0; col < (span + 1) / 2; col++)
                {
                    var parts = AboveCurve(z => { float dz = (col + z) - half; return MathF.Max(0, MathF.Sqrt(MathF.Max(0, R * R - dz * dz)) - (R - s)); }, 6, x0, x1);
                    if (parts.Length == 0) continue;
                    Add($"sb_{span}_{col}{wk}", $"Segmentbogen {span} m, Teil {col + 1}{wn}", parts);
                }
                // Spitzbogen: zwei Kreise mit Radius = Spannweite
                float Rs = span;
                for (int col = 0; col < (span + 1) / 2; col++)
                    for (int row = 0; row < span; row++)
                    {
                        var parts = AboveCurve(z => { float zz = col + z; float y = zz <= half ? MathF.Sqrt(MathF.Max(0, Rs * Rs - (zz - Rs) * (zz - Rs))) : MathF.Sqrt(MathF.Max(0, Rs * Rs - zz * zz)); return MathF.Max(0, y - row); }, 6, x0, x1);
                        if (parts.Length == 0) continue;
                        float vol = parts.Sum(p => p.Volume()) / (x1 - x0);
                        if (vol > 0.999f) continue;
                        Add($"spb_{span}_{col}_{row}{wk}", $"Spitzbogen {span} m, Teil {col + 1}/{row + 1}{wn}", parts);
                    }
            }
        Cat("Rund", "Kuppeln und Kugeln");
        Add("kugel", "Kugel", Ball(new Vector3(0.5f, 0.5f, 0.5f), 0.5f, 8, 16));
        Add("kugel_k", "Kugel klein", Ball(new Vector3(0.5f, 0.25f, 0.5f), 0.25f));
        Add("kuppel", "Halbkuppel", Ball(new Vector3(0.5f, 0, 0.5f), 0.5f, 8, 16));
        Add("kuppel_v", "Viertelkuppel", Ball(new Vector3(0.5f, 0, 0), 0.5f, 8, 16));
        Add("kuppel_g", "Großkuppel, Achtel", Ball(new Vector3(0, 0, 0), 1f, 8, 16));
        Add("kuppel_g2", "Großkuppel 2 m, Achtel unten", Ball(new Vector3(0, 0, 0), 2f, 10, 24));
        Add("kugel_rand", "Halbkugel am Rand", Ball(new Vector3(0.5f, 0.5f, 0), 0.5f, 8, 16));
        foreach (var h in new[] { 0.5f, 1f })
        {
            var cone = Cyl(0.5f, 0.5f, 0.5f, 0, h);
            int n = 16;
            for (int i = 0; i < n && cone != null; i++)
            {
                float a = 2 * MathF.PI * i / n;
                var nn = new Vector3(MathF.Cos(a) * h, 0.5f, MathF.Sin(a) * h);
                cone = cone.Clip(nn, nn.Dot(new Vector3(0.5f, h, 0.5f)));
            }
            Add($"kegel_{K(h)}", $"Kegel, Höhe {Fr(h)}", cone);
        }
        Cat("Rund", "Rohre");
        foreach (var (ro, th) in new[] { (0.5f, 0.0625f), (0.375f, 0.0625f), (0.25f, 0.0625f), (0.5f, 0.125f) })
            foreach (var h in new[] { 1f, 0.5f })
            {
                var parts = new List<BlockPoly>();
                int n = 16;
                for (int i = 0; i < n; i++)
                {
                    float a0 = 2 * MathF.PI * i / n, a1 = 2 * MathF.PI * (i + 1) / n, ri = ro - th;
                    var c = new Vector2(0.5f, 0.5f);
                    var q = new[] { c + ri * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + ro * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + ro * new Vector2(MathF.Cos(a1), MathF.Sin(a1)), c + ri * new Vector2(MathF.Cos(a1), MathF.Sin(a1)) };
                    parts.Add(Prism(0, h, q));
                }
                Add($"rohr_{K(ro)}_{(int)(th * 16)}_{K(h)}", $"Rohr Ø {Fr(2 * ro)}, Wand {(th >= 0.1f ? "dick" : "dünn")}" + (h < 1 ? $", Höhe {Fr(h)}" : ""), parts.ToArray());
            }
        Cat("Rund", "Runde Platten");
        foreach (var t in new[] { 0.125f, 0.25f, 0.5f })
        {
            Add($"rp_k_{K(t)}", $"Runde Platte {Fr(t)}", Cyl(0.5f, 0.5f, 0.5f, 0, t));
            Add($"rp_v_{K(t)}", $"Viertelkreisplatte {Fr(t)}", Cyl(0, 0, 1, 0, t, 0, 90));
            Add($"rp_h_{K(t)}", $"Halbkreisplatte {Fr(t)}", Cyl(0.5f, 0, 0.5f, 0, t, 0, 180));
        }
    }

    // ---- Träger und Profile

    private static void Traeger()
    {
        Cat("Säulen und Träger", "Stahlprofile");
        foreach (var (h, fw, k) in new[] { (1f, 0.5f, "g"), (0.5f, 0.25f, "m"), (0.25f, 0.125f, "k") })
        {
            float t = h >= 1 ? 0.0625f : 0.03125f, c = 0.5f;
            Add($"ip_{k}", $"Doppel-T-Träger {Fr(h)}", Bx(0, 0, c - fw / 2, 1, t, c + fw / 2), Bx(0, h - t, c - fw / 2, 1, h, c + fw / 2), Bx(0, t, c - t / 2, 1, h - t, c + t / 2));
            Add($"ipo_{k}", $"Doppel-T-Träger {Fr(h)} oben", Bx(0, 1 - h, c - fw / 2, 1, 1 - h + t, c + fw / 2), Bx(0, 1 - t, c - fw / 2, 1, 1, c + fw / 2), Bx(0, 1 - h + t, c - t / 2, 1, 1 - t, c + t / 2));
            Add($"tp_{k}", $"T-Träger {Fr(h)}", Bx(0, h - t, c - fw / 2, 1, h, c + fw / 2), Bx(0, 0, c - t / 2, 1, h - t, c + t / 2));
            Add($"up_{k}", $"U-Profil {Fr(h)}", Bx(0, 0, c - fw / 2, 1, h, c - fw / 2 + t), Bx(0, 0, c - fw / 2 + t, 1, t, c + fw / 2 - t), Bx(0, 0, c + fw / 2 - t, 1, h, c + fw / 2));
            Add($"lp_{k}", $"Winkelprofil {Fr(h)}", Bx(0, 0, 0, 1, h, t), Bx(0, 0, t, 1, t, fw));
            Add($"vk_{k}", $"Vierkantrohr {Fr(h)}", Bx(0, 0, c - h / 2, 1, t, c + h / 2), Bx(0, h - t, c - h / 2, 1, h, c + h / 2), Bx(0, t, c - h / 2, 1, h - t, c - h / 2 + t), Bx(0, t, c + h / 2 - t, 1, h - t, c + h / 2));
            Add($"ipk_{k}", $"Doppel-T-Kreuzung {Fr(h)}", Bx(0, 0, c - fw / 2, 1, t, c + fw / 2), Bx(c - fw / 2, 0, 0, c + fw / 2, t, c - fw / 2), Bx(c - fw / 2, 0, c + fw / 2, c + fw / 2, t, 1),
                Bx(0, h - t, c - fw / 2, 1, h, c + fw / 2), Bx(c - fw / 2, h - t, 0, c + fw / 2, h, c - fw / 2), Bx(c - fw / 2, h - t, c + fw / 2, c + fw / 2, h, 1),
                Bx(0, t, c - t / 2, 1, h - t, c + t / 2), Bx(c - t / 2, t, 0, c + t / 2, h - t, c - t / 2), Bx(c - t / 2, t, c + t / 2, c + t / 2, h - t, 1));
            Add($"ipe_{k}", $"Doppel-T-Ecke {Fr(h)}", Bx(0, 0, c - fw / 2, c + fw / 2, t, c + fw / 2), Bx(c - fw / 2, 0, c + fw / 2, c + fw / 2, t, 1),
                Bx(0, h - t, c - fw / 2, c + fw / 2, h, c + fw / 2), Bx(c - fw / 2, h - t, c + fw / 2, c + fw / 2, h, 1),
                Bx(0, t, c - t / 2, c + t / 2, h - t, c + t / 2), Bx(c - t / 2, t, c + t / 2, c + t / 2, h - t, 1));
        }
        Cat("Säulen und Träger", "Knoten");
        foreach (var (w, k) in new[] { (0.25f, "4"), (0.125f, "8") })
        {
            float a = 0.5f - w / 2, b = 0.5f + w / 2;
            var post = Bx(a, 0, a, b, 1, b);
            var east = Bx(b, 1 - w, a, 1, 1, b); var west = Bx(0, 1 - w, a, a, 1, b); var north = Bx(a, 1 - w, b, b, 1, 1); var south = Bx(a, 1 - w, 0, b, 1, a);
            Add($"kn_l_{k}", $"Pfosten mit Eckanschluss {Fr(w)}", post, east, north);
            Add($"kn_t_{k}", $"Pfosten mit T-Anschluss {Fr(w)}", post, east, west, north);
            Add($"kn_x_{k}", $"Pfosten mit Kreuzanschluss {Fr(w)}", post, east, west, north, south);
            Add($"kn_1_{k}", $"Pfosten mit Anschluss {Fr(w)}", post, east);
            Add($"kn_bx_{k}", $"Balkenkreuz {Fr(w)}", Bx(0, 1 - w, a, 1, 1, b), north, south);
            Add($"kn_bl_{k}", $"Balkenecke {Fr(w)}", Bx(a, 1 - w, a, 1, 1, b), north);
            Add($"kn_bt_{k}", $"Balken-T {Fr(w)}", Bx(0, 1 - w, a, 1, 1, b), north);
            // Eckpfosten (in der Zellecke) mit Balken
            var cp = Bx(0, 0, 0, w, 1, w);
            Add($"kn_e1_{k}", $"Eckpfosten mit Balken {Fr(w)}", cp, Bx(w, 1 - w, 0, 1, 1, w));
            Add($"kn_e2_{k}", $"Eckpfosten mit zwei Balken {Fr(w)}", cp, Bx(w, 1 - w, 0, 1, 1, w), Bx(0, 1 - w, w, w, 1, 1));
        }
        Cat("Säulen und Träger", "Streben");
        float s2 = MathF.Sqrt(2) / 2;
        foreach (var (w, k) in new[] { (0.125f, "8"), (0.25f, "4") })
            foreach (var (x0, x1, xk, xn) in new[] { (0.5f - w / 2, 0.5f + w / 2, "m", ", mittig"), (0f, w, "r", ", am Rand") })
            {
                var cell = Bx(x0, 0, 0, x1, 1, 1);
                Add($"st_{k}_{xk}", $"Strebe 45° {Fr(w)}{xn}", cell.Clip(new Vector3(0, s2, -s2), w / 2 * 1.4142f * s2).Clip(new Vector3(0, -s2, s2), w / 2 * 1.4142f * s2));
                Add($"stk_{k}_{xk}", $"Kopfband {Fr(w)}{xn}", cell.Clip(new Vector3(0, -s2, -s2), -s2 * (1.5f - w * 0.7f)).Clip(new Vector3(0, s2, s2), s2 * (1.5f + w * 0.7f)).Clip(0, -1, 0, -0.5f).Clip(0, 0, -1, -0.5f));
                var d1 = cell.Clip(new Vector3(0, s2, -s2), w / 2 * s2 * 1.4142f).Clip(new Vector3(0, -s2, s2), w / 2 * s2 * 1.4142f);
                var d2a = cell.Clip(new Vector3(0, s2, s2), s2 + w / 2).Clip(new Vector3(0, -s2, -s2), -(s2 - w / 2));
                // Andreaskreuz: zweite Strebe nur außerhalb der ersten
                var d2l = d2a?.Clip(new Vector3(0, 1, -1), -w * 0.7072f); var d2r = d2a?.Clip(new Vector3(0, -1, 1), -w * 0.7072f);
                Add($"stx_{k}_{xk}", $"Andreaskreuz {Fr(w)}{xn}", d1, d2l, d2r);
            }
    }

    // ---- Treppen, Laufstege, Leitern

    private static void Treppen()
    {
        Cat("Treppen und Stege", "Treppen");
        foreach (int n in new[] { 2, 4, 5, 6, 8 })
        {
            var steps = new BlockPoly[n];
            for (int i = 0; i < n; i++) steps[i] = Bx(0, i / (float)n, i / (float)n, 1, (i + 1) / (float)n, 1);
            // gefüllt: Stufe i reicht bis zum Boden
            var filled = new BlockPoly[n];
            for (int i = 0; i < n; i++) filled[i] = Bx(0, 0, i / (float)n, 1, (i + 1) / (float)n, (i + 1) / (float)n);
            AddWidths($"tr_{n}", $"Treppe {n} Stufen", 4, filled);
        }
        AddWidths("tr_3", "Treppe 3 Stufen", 4, Bx(0, 0, 0, 1, 1 / 3f, 1 / 3f), Bx(0, 0, 1 / 3f, 1, 2 / 3f, 2 / 3f), Bx(0, 0, 2 / 3f, 1, 1, 1));
        Cat("Treppen und Stege", "Flache Treppen");
        foreach (int n in new[] { 2, 3 })
            foreach (var y0 in new[] { 0f, 0.5f })
            {
                var parts = new List<BlockPoly>();
                if (y0 > 0) parts.Add(Bx(0, 0, 0, 1, y0, 1));
                for (int i = 0; i < n; i++) parts.Add(Bx(0, y0, i / (float)n, 1, y0 + 0.5f * (i + 1) / n, (i + 1) / (float)n));
                AddWidths($"trf_{n}_{K(y0)}", $"Flache Treppe {n} Stufen, " + (y0 > 0 ? "oberer Teil" : "unterer Teil"), 4, parts.ToArray());
            }
        Cat("Treppen und Stege", "Hohle Treppen");
        foreach (int n in new[] { 3, 4 })
            foreach (var th in new[] { 0.25f, 0.125f })
            {
                // Stufen über einer schrägen Unterseite (Abstand th senkrecht gemessen)
                var parts = new List<BlockPoly>();
                for (int i = 0; i < n; i++)
                {
                    var p = Bx(0, 0, i / (float)n, 1, (i + 1) / (float)n, (i + 1) / (float)n)?.Clip(new Vector3(0, -1, 1), th * 1.4142f - 0.0001f + 0);
                    if (p != null) parts.Add(p);
                }
                AddWidths($"trh_{n}_{K(th)}", $"Hohle Treppe {n} Stufen, Lauf {(th > 0.2f ? "dick" : "dünn")}", 4, parts.ToArray());
            }
        Cat("Treppen und Stege", "Wangentreppen");
        foreach (int n in new[] { 3, 4 })
        {
            var parts = new List<BlockPoly>();
            float t = 0.0625f;
            for (int i = 0; i < n; i++) parts.Add(Bx(t, (i + 1) / (float)n - t, i / (float)n, 1 - t, (i + 1) / (float)n, (i + 1) / (float)n));
            var cheek = Bx(0, 0, 0, t, 1, 1)?.Clip(new Vector3(0, 1, -1), 0.25f)?.Clip(new Vector3(0, -1, 1), 0.2f);
            var cheek2 = Bx(1 - t, 0, 0, 1, 1, 1)?.Clip(new Vector3(0, 1, -1), 0.25f)?.Clip(new Vector3(0, -1, 1), 0.2f);
            Add($"trw_{n}", $"Wangentreppe {n} Stufen", parts.Append(cheek).Append(cheek2).ToArray());
            Add($"trw1_{n}", $"Wangentreppe {n} Stufen, eine Wange", parts.Append(cheek).ToArray());
            Add($"tro_{n}", $"Offene Treppe {n} Stufen", parts.ToArray());
        }
        Cat("Treppen und Stege", "Treppenecken");
        foreach (int n in new[] { 3, 4 })
        {
            var outer = new List<BlockPoly>(); var inner = new List<BlockPoly>();
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)n, y = (i + 1) / (float)n;
                outer.Add(Bx(s, 0, s, 1, y, 1));
                // Innenecke: Stufe i ist L-förmig (zwei Kästen), steigt nach +x und +z
                inner.Add(Bx(0, 0, s, 1, y, (i + 1) / (float)n));
                inner.Add(Bx(s, 0, 0, (i + 1) / (float)n, y, s));
            }
            Add($"tre_a_{n}", $"Treppe Außenecke {n} Stufen", outer.ToArray());
            Add($"tre_i_{n}", $"Treppe Innenecke {n} Stufen", inner.ToArray());
        }
        Cat("Treppen und Stege", "Wendeltreppen");
        foreach (int n in new[] { 4, 8 })
            foreach (bool pole in new[] { true, false })
            {
                var parts = new List<BlockPoly>();
                for (int i = 0; i < n; i++)
                {
                    float a0 = 360f * i / n, a1 = 360f * (i + 1) / n, y = (i + 1) / (float)n;
                    var sector = Prism(y - 0.125f, y, SquareSector(a0, a1));
                    if (sector != null) parts.Add(sector);
                }
                if (pole) parts.Add(Cyl(0.5f, 0.5f, 0.0625f, 0, 1));
                Add($"tww_{n}_{(pole ? 1 : 0)}", $"Wendeltreppe {n} Stufen" + (pole ? ", mit Spindel" : ""), parts.ToArray());
            }
        foreach (int n in new[] { 3, 4 })
        {
            // Viertel einer großen Wendeltreppe (2 × 2 m), Mitte in der Zellecke (0, 0)
            var parts = new List<BlockPoly>();
            for (int i = 0; i < n; i++)
            {
                float a0 = 90f * i / n, a1 = 90f * (i + 1) / n, y = (i + 1) / (float)n;
                var poly = new List<Vector2> { new(0, 0) };
                poly.AddRange(SquareRay(0, 0, a0, a1));
                parts.Add(Prism(0, y, poly.ToArray()));
            }
            Add($"twg_{n}", $"Große Wendeltreppe, Viertel {n} Stufen", parts.ToArray());
        }
        Cat("Treppen und Stege", "Leitern");
        {
            float t = 0.05f;
            var rungs = Enumerable.Range(0, 4).Select(i => Bx(0.15f, 0.125f + i * 0.25f - 0.02f, 0.9f, 0.85f, 0.125f + i * 0.25f + 0.02f, 0.94f)).ToArray();
            Add("lt_h", "Holzleiter", rungs.Concat(new[] { Bx(0.1f, 0, 0.88f, 0.1f + t, 1, 0.96f), Bx(0.9f - t, 0, 0.88f, 0.9f, 1, 0.96f) }).ToArray());
            Add("lt_s", "Steigeisen", rungs.Concat(rungs.Select(r => Bx(0.15f, r.Min.Y, 0.94f, 0.2f, r.Max.Y, 1f))).Concat(rungs.Select(r => Bx(0.8f, r.Min.Y, 0.94f, 0.85f, r.Max.Y, 1f))).ToArray());
            var cage = new List<BlockPoly>(rungs) { Bx(0.1f, 0, 0.88f, 0.1f + t, 1, 0.96f), Bx(0.9f - t, 0, 0.88f, 0.9f, 1, 0.96f) };
            cage.Add(Bx(0.05f, 0.45f, 0.15f, 0.95f, 0.5f, 0.2f)); cage.Add(Bx(0.05f, 0.45f, 0.2f, 0.1f, 0.5f, 0.88f)); cage.Add(Bx(0.9f, 0.45f, 0.2f, 0.95f, 0.5f, 0.88f));
            cage.Add(Bx(0.475f, 0, 0.15f, 0.525f, 1, 0.2f)); cage.Add(Bx(0.05f, 0, 0.5f, 0.1f, 1, 0.55f)); cage.Add(Bx(0.9f, 0, 0.5f, 0.95f, 1, 0.55f));
            Add("lt_k", "Leiter mit Rückenschutz", cage.ToArray());
            Add("lt_hm", "Holzleiter mittig", rungs.Select(r => Bx(r.Min.X, r.Min.Y, 0.48f, r.Max.X, r.Max.Y, 0.52f)).Concat(new[] { Bx(0.1f, 0, 0.46f, 0.1f + t, 1, 0.54f), Bx(0.9f - t, 0, 0.46f, 0.9f, 1, 0.54f) }).ToArray());
        }
        Cat("Treppen und Stege", "Laufstege");
        {
            float t = 0.0625f, rh = 1f, post = 0.05f;
            var floor = Bx(0, 0, 0, 1, t, 1);
            BlockPoly Rail(float z0) => Bx(0, rh - 0.05f, z0, 1, rh, z0 + 0.05f);
            BlockPoly Mid(float z0) => Bx(0, 0.5f, z0, 1, 0.54f, z0 + 0.04f);
            BlockPoly Post(float x, float z0) => Bx(x, t, z0, x + post, rh - 0.05f, z0 + post);
            BlockPoly RailX(float x0) => Bx(x0, rh - 0.05f, 0, x0 + 0.05f, rh, 1);
            BlockPoly MidX(float x0) => Bx(x0, 0.5f, 0, x0 + 0.04f, 0.54f, 1);
            var side1 = new[] { Rail(0.95f), Mid(0.955f), Post(0, 0.95f), Post(0.95f, 0.95f) };
            var side2 = new[] { Rail(0), Mid(0.005f), Post(0, 0), Post(0.95f, 0) };
            var sideX = new[] { RailX(0.95f), MidX(0.955f), Post(0.95f, 0.475f) };
            Add("ls_0", "Laufsteg ohne Geländer", floor);
            Add("ls_1", "Laufsteg, Geländer einseitig", side1.Prepend(floor).ToArray());
            Add("ls_2", "Laufsteg, Geländer beidseitig", side1.Concat(side2).Prepend(floor).ToArray());
            Add("ls_e", "Laufsteg, Geländer über Eck", side1.Concat(sideX).Prepend(floor).ToArray());
            Add("ls_3", "Laufsteg, Geländer dreiseitig", side1.Concat(side2).Concat(sideX).Prepend(floor).ToArray());
            Add("ls_o", "Laufsteg oben", Bx(0, 1 - t, 0, 1, 1, 1));
            var ramp = BlockPoly.Cell().BelowZ(t * 1.4142f, 1 + t * 1.4142f).Clip(new Vector3(0, -1, 1), 0);
            Add("lsr_0", "Laufstegrampe", ramp);
            Add("lsr_1", "Laufstegrampe, Geländer einseitig", ramp, Bx(0.95f, 0, 0, 1, 1, 1).Clip(new Vector3(0, 1, -1), 1f).Clip(new Vector3(0, -1, 1), -0.9f));
            Add("ls_g", "Gitterrost", Enumerable.Range(0, 8).Select(i => Bx(0, 0, i / 8f + 0.01f, 1, t, (i + 1) / 8f - 0.01f)).Concat(new[] { Bx(0, 0, 0, 0.04f, t, 1), Bx(0.96f, 0, 0, 1, t, 1) }).ToArray());
        }
    }

    /// <summary>Sektor einer Zelle von der Mitte aus (Winkel in Grad, 0 = +x, gegen den Uhrzeigersinn in x-z), bis zum Zellrand.</summary>
    private static Vector2[] SquareSector(float a0, float a1)
    {
        var l = new List<Vector2> { new(0.5f, 0.5f) };
        l.AddRange(SquareRay(0.5f, 0.5f, a0, a1));
        return l.ToArray();
    }
    private static IEnumerable<Vector2> SquareRay(float cx, float cz, float a0, float a1)
    {
        Vector2 Hit(float a)
        {
            float r = a * MathF.PI / 180f; var d = new Vector2(MathF.Cos(r), MathF.Sin(r));
            float t = float.MaxValue;
            if (d.X > 1e-6f) t = MathF.Min(t, (1 - cx) / d.X); if (d.X < -1e-6f) t = MathF.Min(t, -cx / d.X);
            if (d.Y > 1e-6f) t = MathF.Min(t, (1 - cz) / d.Y); if (d.Y < -1e-6f) t = MathF.Min(t, -cz / d.Y);
            return new Vector2(cx, cz) + d * t;
        }
        yield return Hit(a0);
        // Zellecken zwischen den Winkeln
        var corners = new[] { new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) };
        var inside = corners.Select(c => (c, a: (MathF.Atan2(c.Y - cz, c.X - cx) * 180f / MathF.PI + 360f) % 360f)).Where(x => x.c != new Vector2(cx, cz)).ToList();
        foreach (var (c, a) in inside.OrderBy(x => x.a)) if (a > a0 + 1e-3f && a < a1 - 1e-3f) yield return c;
        yield return Hit(a1);
    }

    // ---- Dach: Firste, Giebelwände, Dachplatten, Traufen, Gauben

    private static void Dach()
    {
        Cat("Dach", "Firste");
        foreach (var h in new[] { 0.25f, 0.5f, 0.75f, 1f })
        {
            // steigt von beiden Seiten zur Mitte (z = ½)
            var p = BlockPoly.Cell().Clip(new Vector3(0, 0.5f, -h), 0).Clip(new Vector3(0, 0.5f, h), h);
            AddWidths($"fi_{K(h)}", $"First {Deg(h, 0.5f)}°, Höhe {Fr(h)}", 3, p);
            foreach (var b in new[] { 0.25f, 0.5f })
                if (b + h <= 1) AddWidths($"fib_{K(h)}_{K(b)}", $"First {Deg(h, 0.5f)}° auf Sockel {Fr(b)}", 1, BlockPoly.Cell().Clip(new Vector3(0, 0.5f, -h), b * 0.5f).Clip(new Vector3(0, 0.5f, h), h + b * 0.5f).Clip(0, 1, 0, b + h));
        }
        Cat("Dach", "Dachplatten");
        foreach (var y0 in Lv8) foreach (var y1 in Lv8)
        {
            if (y1 <= y0) continue;
            foreach (var t in new[] { 0.125f, 0.25f })
            {
                var p = Ramp(y0, y1)?.Clip(new Vector3(0, -1, (y1 - y0)), -(y0 - t * MathF.Sqrt(1 + (y1 - y0) * (y1 - y0))));
                AddWidths($"dp_{K(y0)}_{K(y1)}_{K(t)}", $"Dachplatte {Deg(y1 - y0, 1)}° {Fr(t)}" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), 3, p);
            }
        }
        foreach (var z0 in new[] { 0.5f }) foreach (var t in new[] { 0.125f, 0.25f })
        {
            float k = 1 / (1 - z0);
            var p = Steep(z0, 1)?.Clip(new Vector3(0, -(1 - z0), 1), z0 + t * MathF.Sqrt(1 + k * k) * (1 - z0));
            AddWidths($"dps_{K(z0)}_{K(t)}", $"Steile Dachplatte {Deg(1, 1 - z0)}° {Fr(t)}", 3, p);
        }
        Cat("Dach", "Giebelwände");
        foreach (var y0 in Lv8) foreach (var y1 in Lv8)
        {
            if (y1 <= y0) continue;
            foreach (var (z0, z1, wk, wn) in new[] { (0f, 0.25f, "r", ", am Rand"), (0.375f, 0.625f, "m", ", mittig"), (0f, 0.125f, "d", ", dünn"), (0.4f, 0.6f, "w", ", Wandstärke") })
            {
                // Wand in der y-x-Ebene (dünn in z), Oberkante steigt nach +x
                var p = RampX(y0, y1)?.Clip(0, 0, 1, z1)?.Clip(0, 0, -1, -z0);
                Add($"gw_{K(y0)}_{K(y1)}_{wk}", $"Giebelwand {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : "") + wn, p);
            }
        }
        foreach (var h in new[] { 0.5f, 1f })
            foreach (var (z0, z1, wk, wn) in new[] { (0f, 0.25f, "r", ", am Rand"), (0.375f, 0.625f, "m", ", mittig"), (0.4f, 0.6f, "w", ", Wandstärke") })
                Add($"gwf_{K(h)}_{wk}", $"Giebelspitze {Deg(h, 0.5f)}°{wn}", BlockPoly.Cell().Clip(new Vector3(-h, 0.5f, 0), 0).Clip(new Vector3(h, 0.5f, 0), h).Clip(0, 0, 1, z1).Clip(0, 0, -1, -z0));
        Cat("Dach", "Traufen und Ortgänge");
        foreach (var t in new[] { 0.125f, 0.25f })
        {
            Add($"tf_{K(t)}", $"Traufe {Fr(t)}", Bx(0, 1 - t, 0, 1, 1, 1), Bx(0, 1 - t - 0.25f, 0, 1, 1 - t, 0.05f));
            Add($"tfr_{K(t)}", $"Traufe mit Rinne {Fr(t)}", Bx(0, 1 - t, 0.15f, 1, 1, 1), Bx(0, 1 - t - 0.12f, 0, 1, 1 - t - 0.1f, 0.15f), Bx(0, 1 - t - 0.12f, 0, 1, 1 - t + 0.02f, 0.02f), Bx(0, 1 - t - 0.12f, 0.13f, 1, 1 - t, 0.15f));
            Add($"og_{K(t)}", $"Ortgangbrett {Fr(t)}", Ramp(0, 1)?.Clip(new Vector3(0, -1, 1), t * 1.4142f)?.Clip(1, 0, 0, 0.05f));
        }
        // Glatte Untersicht am 45°-Dach (Bau/Welt + Bild-QS, Schaubild Haus): Die Dachplatte dp_0_8_t endet an den Zellecken, darunter bliebe
        // eine Stufe. Der Zwickel füllt in der Zelle neben der Platte genau das fehlende Dreieck, der Überstand ist eine halbe Zelle tief mit Stirnbrett.
        foreach (var t in new[] { 0.125f, 0.25f })
        {
            float d = t * 1.4142f;   // senkrechte Tiefe der 45°-Platte
            AddWidths($"dpz_{K(t)}", $"Dachplatten-Zwickel 45° {Fr(t)}", 3, BlockPoly.Cell().Clip(new Vector3(0, -1, 1), -(1 - d)));
            AddWidths($"dpu_{K(t)}", $"Dachüberstand 45° {Fr(t)}, halbe Tiefe, mit Stirnbrett", 3,
                Ramp(0, 1)?.Clip(new Vector3(0, -1, 1), d)?.Clip(0, 0, -1, -0.5f), Bx(0, 0.5f - d - 0.06f, 0.47f, 1, 0.5f, 0.5f));
        }
        Add("rinne", "Dachrinne", Bx(0, 0.88f, 0, 1, 0.9f, 0.15f), Bx(0, 0.88f, 0, 1, 1, 0.02f), Bx(0, 0.88f, 0.13f, 1, 1, 0.15f));
        Add("fallrohr", "Fallrohr", Cyl(0.5f, 0.06f, 0.05f, 0, 1));
        Cat("Dach", "Gauben");
        foreach (var h in new[] { 0.5f, 1f })
        {
            var roof = BlockPoly.Cell().Clip(new Vector3(-h, 0.5f, 0), 0.5f * (1 - h)).Clip(new Vector3(h, 0.5f, 0), h + 0.5f * (1 - h));
            var hollow = roof?.Clip(new Vector3(h, -0.5f, 0), -0.5f * (1 - h) + 0.1f);
            Add($"gb_{K(h)}", $"Gaubendach {Deg(h, 0.5f)}°", roof?.Clip(new Vector3(h, -0.5f, 0), -0.5f * (1 - h) + 0.1f) is { } rr ? new[] { BlockPoly.Cell().Clip(new Vector3(-h, 0.5f, 0), 0.5f * (1 - h)).Clip(new Vector3(h, -0.5f, 0), -(0.5f * (1 - h)) + 0.1f).Clip(-1, 0, 0, -0f).Clip(1, 0, 0, 0.5f), BlockPoly.Cell().Clip(new Vector3(h, 0.5f, 0), h + 0.5f * (1 - h)).Clip(new Vector3(-h, -0.5f, 0), -(h + 0.5f * (1 - h)) + 0.1f).Clip(-1, 0, 0, -0.5f) } : new[] { roof });
            Add($"gbf_{K(h)}", $"Gaubenfront {Deg(h, 0.5f)}° mit Fenster", BlockPoly.Cell().Clip(new Vector3(-h, 0.5f, 0), 0.5f * (1 - h)).Clip(new Vector3(h, 0.5f, 0), h + 0.5f * (1 - h)).Clip(0, 0, 1, 0.1f).Clip(0, -1, 0, -0.6f),
                Bx(0, 0, 0, 0.15f, 0.6f, 0.1f), Bx(0.85f, 0, 0, 1, 0.6f, 0.1f), Bx(0.15f, 0, 0, 0.85f, 0.1f, 0.1f));
        }
    }

    // ---- Zierleisten: Sockel-, Stuhl-, Deckenleisten an Wänden und frei, Gesimse, Fensterbänke

    private static void Zierleisten()
    {
        // Leistenprofile an der Innenseite einer Fläche bei z = z0 (Raumseite nach −z), entlang x
        BlockPoly[] Prof(string kind, float zf, float x0, float x1, bool flip)
        {
            float s = flip ? 1 : -1;   // Richtung in den Raum
            BlockPoly B(float ya, float yb, float da, float db) { float za = zf + s * da, zb = zf + s * db; return Bx(x0, ya, MathF.Min(za, zb), x1, yb, MathF.Max(za, zb)); }
            return kind switch
            {
                "s" => new[] { B(0, 0.1f, 0, 0.025f) },
                "sh" => new[] { B(0, 0.16f, 0, 0.025f), B(0, 0.04f, 0.025f, 0.04f) },
                "st" => new[] { B(0.85f, 0.9f, 0, 0.025f) },
                "d" => new[] { B(0.92f, 1, 0, 0.03f), B(0.96f, 1, 0.03f, 0.06f) },
                "sd" => new[] { B(0, 0.1f, 0, 0.025f), B(0.92f, 1, 0, 0.03f), B(0.96f, 1, 0.03f, 0.06f) },
                "sdt" => new[] { B(0, 0.1f, 0, 0.025f), B(0.85f, 0.9f, 0, 0.025f), B(0.92f, 1, 0, 0.03f), B(0.96f, 1, 0.03f, 0.06f) },
                "p" => new[] { B(0, 0.9f, 0, 0.02f), B(0.9f, 0.95f, 0, 0.045f), B(0, 0.1f, 0.02f, 0.035f) },
                "v" => new[] { B(0, 1, 0, 0.02f), B(0, 0.1f, 0.02f, 0.04f), B(0.45f, 0.5f, 0.02f, 0.04f), B(0.92f, 1, 0.02f, 0.04f) },
                "f" => new[] { B(0, 0.15f, 0, 0.02f), B(0.15f, 0.17f, 0, 0.03f) },
                "k" => new[] { B(0, 0.1f, 0, 0.06f), B(0, 0.12f, 0, 0.025f) },
                _ => Array.Empty<BlockPoly>(),
            };
        }
        var kinds = new[] { ("s", "Sockelleiste"), ("sh", "hohe Sockelleiste"), ("st", "Stuhlleiste"), ("d", "Deckenleiste"), ("sd", "Sockel- und Deckenleiste"), ("sdt", "Sockel-, Stuhl- und Deckenleiste"), ("p", "Holzpaneel halbhoch"), ("v", "Wandvertäfelung"), ("f", "Fliesensockel"), ("k", "Sockelleiste mit Kabelkanal") };
        Cat("Zierleisten", "Wände mit Leisten");
        foreach (var (k, kn) in kinds)
        {
            foreach (var (t, tk) in new[] { (0.125f, "8"), (0.25f, "4"), (0.5f, "2") })
            {
                // Wand am Rand (z = 1 − t … 1), Leiste raumseitig
                Add($"zl_wr_{tk}_{k}", $"Wand {Fr(t)} mit {kn}", Prof(k, 1 - t, 0, 1, false).Prepend(Bx(0, 0, 1 - t, 1, 1, 1)).ToArray());
            }
            foreach (var (t, tk) in new[] { (0.125f, "8"), (0.25f, "4"), (0.5f, "2") })
            {
                float a = 0.5f - t / 2, b = 0.5f + t / 2;
                Add($"zl_wm1_{tk}_{k}", $"Wand {Fr(t)} mittig mit {kn}, eine Seite", Prof(k, a, 0, 1, false).Prepend(Bx(0, 0, a, 1, 1, b)).ToArray());
                Add($"zl_wm2_{tk}_{k}", $"Wand {Fr(t)} mittig mit {kn}, beide Seiten", Prof(k, a, 0, 1, false).Concat(Prof(k, b, 0, 1, true)).Prepend(Bx(0, 0, a, 1, 1, b)).ToArray());
                // Wandecke (L) mit Leisten innen bzw. außen
                var wallZ = Bx(0, 0, 1 - t, 1, 1, 1); var wallX = Bx(1 - t, 0, 0, 1, 1, 1 - t);
                var inner = Prof(k, 1 - t, 0, 1 - t, false).Concat(ProfX(k, 1 - t, 0, 1 - t - 0.06f)).ToArray();
                if (t < 0.5f) Add($"zl_ei_{tk}_{k}", $"Wandecke {Fr(t)} mit {kn} innen", inner.Prepend(wallX).Prepend(wallZ).ToArray());
                if (t < 0.5f && k is "s" or "sh" or "f" or "k") Add($"zl_wb_{tk}_{k}", $"Wand {Fr(t)} mit Boden und {kn}", Prof(k, 1 - t, 0, 1, false).Select(q => q.Map(v => new Vector3(v.X, v.Y * 0.88f + 0.12f, v.Z), false)).Prepend(Bx(0, 0, 0, 1, 0.12f, 1 - t)).Prepend(Bx(0, 0, 1 - t, 1, 1, 1)).ToArray());
            }
        }
        BlockPoly[] ProfX(string kind, float xf, float z0, float z1)
        {
            // gleiches Profil an einer Fläche bei x = xf, Raumseite nach −x
            return Prof(kind, 0, 0, 1, false).Select(p => p.Map(v => new Vector3(xf + v.Z, v.Y, z0 + (z1 - z0) * v.X), true)).ToArray();
        }
        Cat("Zierleisten", "Freie Leisten");
        foreach (var (k, kn) in kinds)
        {
            // Leiste ohne Wand, an einer Zellseite, die an einen Block grenzt (Fläche bei z = 1)
            var one = Prof(k, 1, 0, 1, false);
            Add($"zf1_{k}", $"{kn}, eine Seite", one);
            Add($"zf2_{k}", $"{kn}, Innenecke", one.Concat(ProfX(k, 1, 0, 1 - 0.06f)).ToArray());
            Add($"zf2g_{k}", $"{kn}, zwei gegenüberliegende Seiten", one.Concat(Prof(k, 0, 0, 1, true)).ToArray());
            Add($"zf3_{k}", $"{kn}, drei Seiten", one.Concat(Prof(k, 0, 0, 1, true)).Concat(ProfX(k, 1, 0.06f, 1 - 0.06f)).ToArray());
            Add($"zf4_{k}", $"{kn}, rundum", one.Concat(Prof(k, 0, 0, 1, true)).Concat(ProfX(k, 1, 0.06f, 1 - 0.06f)).Concat(ProfX(k, 0, 0.06f, 1 - 0.06f).Select(p => p.Map(v => new Vector3(-v.X, v.Y, v.Z), true))).Where(p => p.Min.X >= -1e-4f).ToArray());
        }
        Cat("Zierleisten", "Gesimse und Bänke");
        Add("ge_1", "Gesims einfach", Bx(0, 0.8f, 0.9f, 1, 1, 1), Bx(0, 0.9f, 0.8f, 1, 1, 0.9f));
        Add("ge_2", "Gesims gestuft", Bx(0, 0.7f, 0.9f, 1, 1, 1), Bx(0, 0.8f, 0.8f, 1, 1, 0.9f), Bx(0, 0.9f, 0.7f, 1, 1, 0.8f));
        Add("ge_3", "Gesims mit Schräge", Bx(0, 0.75f, 0.85f, 1, 1, 1), BlockPoly.Cell().Clip(0, -1, 0, -0.75f).Clip(0, 0, 1, 0.85f).Clip(new Vector3(0, -1, -1), -1.6f));
        Add("ge_b", "Gesims auf Block", Bx(0, 0, 0.25f, 1, 1, 1), Bx(0, 0.85f, 0, 1, 1, 0.25f), Bx(0, 0.75f, 0.1f, 1, 0.85f, 0.25f));
        Add("fb_i", "Fensterbank innen", Bx(0, 0, 0.75f, 1, 0.05f, 1));
        Add("fb_a", "Fensterbank außen", Bx(0, 0, 0.8f, 1, 0.04f, 1)?.Clip(new Vector3(0, 1, 0.2f), 0.04f + 0.2f * 0.8f), Bx(0, 0, 0.8f, 1, 0.06f, 0.83f));
        Add("fb_m", "Fensterbank auf Mauer", Bx(0, 0, 0, 1, 0.45f, 1), Bx(0, 0.45f, 0, 1, 0.5f, 1));
        Add("ks_1", "Kantenschutz", Bx(0, 0, 0, 0.04f, 1, 0.12f), Bx(0.04f, 0, 0, 0.12f, 1, 0.04f));
        Add("lisene", "Lisene", Bx(0.35f, 0, 0.85f, 0.65f, 1, 1));
        Add("sockel_a", "Außensockel", Bx(0, 0, 0.8f, 1, 0.35f, 1), BlockPoly.Cell().Clip(0, -1, 0, -0.35f).Clip(0, 1, 0, 0.45f).Clip(0, 0, -1, -0.8f).Clip(new Vector3(0, 1, -1), 0.35f - 0.8f));
        Add("sockel_e", "Außensockel, Außenecke", Bx(0.8f, 0, 0.8f, 1, 0.35f, 1), BlockPoly.Cell().Clip(0, -1, 0, -0.35f).Clip(0, 1, 0, 0.45f).Clip(0, 0, -1, -0.8f).Clip(-1, 0, 0, -0.8f).Clip(new Vector3(0, 1, -1), 0.35f - 0.8f).Clip(new Vector3(-1, 1, 0), 0.35f - 0.8f));
    }

    // ---- Fenster- und Türrahmen in Wänden, Rahmenteile für große Öffnungen, Luken

    private static void Rahmen()
    {
        var walls = new[] { (0.375f, 0.625f, "m", ", mittig"), (0.75f, 1f, "r", ", am Rand"), (0.25f, 0.75f, "d", ", dicke Wand") };
        Cat("Fenster und Türen", "Fensteröffnungen");
        foreach (var (z0, z1, wk, wn) in walls)
        {
            foreach (var w in new[] { 0.5f, 0.75f })
                foreach (var (s, t) in new[] { (0.25f, 0.75f), (0.25f, 0.875f), (0.5f, 0.875f), (0.375f, 0.875f), (0.125f, 0.875f), (0.5f, 1f), (0.25f, 1f) })
                {
                    float a = (1 - w) / 2, b = 1 - a;
                    Add($"fo_{K(w)}_{K(s)}_{K(t)}_{wk}", $"Fensteröffnung {Fr(w)} breit, Brüstung {Fr(s)}" + (t < 1 ? $", Sturz ab {Fr(t)}" : ", oben offen") + wn,
                        Bx(0, 0, z0, 1, s, z1), Bx(0, t, z0, 1, 1, z1), Bx(0, s, z0, a, t, z1), Bx(b, s, z0, 1, t, z1));
                }
            foreach (var w in new[] { 0.5f, 0.75f, 0.875f })
                foreach (var t in new[] { 0.875f, 1f })
                {
                    float a = (1 - w) / 2, b = 1 - a;
                    Add($"to_{K(w)}_{K(t)}_{wk}", $"Türöffnung {Fr(w)} breit" + (t < 1 ? $", Sturz ab {Fr(t)} (Oberteil)" : ", oben offen (Unterteil)") + (w < 0.8f ? ", Durchreiche, nicht begehbar" : "") + wn, Bx(0, t, z0, 1, 1, z1), Bx(0, 0, z0, a, t, z1), Bx(b, 0, z0, 1, t, z1));
                }
        }
        // Tür aus zwei Zellen zum Grund-Türrahmen (Maßstab M-04): Oberteil mit Sturz ab ⅞, lichte Höhe 1,875 m, lichte Breite 0,80 m
        // Kaminöffnung mit Segmentbogen (Ober-QS P2, Kamin-Thread): Herd, Rückwand und Wangen wie „kaminoeffnung“ (Feuerraum 0,18–0,82, bis 0,75 frei),
        // der Bogen steigt von 0,75 an den Wangen auf 0,86 im Scheitel und greift nicht in den Feuerraum
        Cat("Bau", "Kamine");
        {
            var ko = new List<BlockPoly> { Bx(0, 0, 0, 1, 0.1f, 1), Bx(0, 0.1f, 0.8f, 1, 1, 1), Bx(0, 0.1f, 0, 0.18f, 1, 0.8f), Bx(0.82f, 0.1f, 0, 1, 1, 0.8f) };
            const int n = 8; float xs = 0.18f, xe = 0.82f;
            float Y(float x) { float t = (x - xs) / (xe - xs) * 2 - 1; return 0.75f + 0.11f * (1 - t * t); }
            for (int i = 0; i < n; i++)
            {
                float xa = xs + (xe - xs) * i / n, xb = xs + (xe - xs) * (i + 1) / n, ya = Y(xa), yb = Y(xb), k = (yb - ya) / (xb - xa);
                var p = Bx(xa, 0.1f, 0, xb, 1, 0.25f)?.Clip(new Vector3(k, -1, 0), -(ya - k * xa));
                if (p != null) ko.Add(p);
            }
            Add("kaminoeffnung_bogen", "Kaminöffnung mit Bogen", ko.ToArray());
            // Rauchfang (Lord 9.12. „Feuer 1x1 Block“, Kamin-Thread): Zelle über der freien Feuerzelle, unten ganz offen.
            // Vorn Sturz über die volle Breite (z 0–0,25 unten, Öffnung nach −z wie kaminoeffnung), Seiten und Rückwand 0,15;
            // innen verjüngt sich der Sturz zum Trichter, oben bleibt 0,7 × 0,7 offen (0,15–0,85) und passt auf „schornstein“.
            Add("rauchfang", "Rauchfang über Feuerstelle",
                Bx(0, 0, 0, 0.15f, 1, 1), Bx(0.85f, 0, 0, 1, 1, 1), Bx(0.15f, 0, 0.85f, 0.85f, 1, 1),
                Bx(0.15f, 0, 0, 0.85f, 1, 0.15f),
                Bx(0.15f, 0, 0.15f, 0.85f, 1, 0.25f)?.Clip(new Vector3(0, 0.1f, 1), 0.25f));
        }
        Cat("Fenster und Türen", "Türrahmen");
        Add("tuer_sturz", "Türrahmen (oben, Sturz ab ⅞)", Bx(0, 0, 0.4f, 0.1f, 0.875f, 0.6f), Bx(0.9f, 0, 0.4f, 1, 0.875f, 0.6f), Bx(0, 0.875f, 0.4f, 1, 1, 0.6f));
        Cat("Fenster und Türen", "Rahmenteile");
        // Rahmen an beliebigen Zellkanten für große Öffnungen über mehrere Felder (links, rechts, oben, unten)
        foreach (var (z0, z1, wk, wn) in walls)
            foreach (var f in new[] { 0.125f, 0.25f })
                for (int m = 1; m < 16; m++)
                {
                    bool l = (m & 1) != 0, r = (m & 2) != 0, top = (m & 4) != 0, bot = (m & 8) != 0;
                    var parts = new List<BlockPoly>();
                    float y0 = bot ? f : 0, y1 = top ? 1 - f : 1;
                    if (bot) parts.Add(Bx(0, 0, z0, 1, f, z1));
                    if (top) parts.Add(Bx(0, 1 - f, z0, 1, 1, z1));
                    if (l) parts.Add(Bx(0, y0, z0, f, y1, z1));
                    if (r) parts.Add(Bx(1 - f, y0, z0, 1, y1, z1));
                    string nm = string.Join(", ", new[] { l ? "links" : null, r ? "rechts" : null, top ? "oben" : null, bot ? "unten" : null }.Where(x => x != null));
                    Add($"rt_{m}_{K(f)}_{wk}", $"Rahmenteil {Fr(f)} ({nm}){wn}", parts.ToArray());
                }
        Cat("Fenster und Türen", "Brüstungen und Stürze");
        foreach (var (z0, z1, wk, wn) in walls)
            foreach (var sill in new[] { 0.25f, 0.375f, 0.5f })
                foreach (var top in new[] { 0.75f, 0.875f })
                {
                    Add($"bst_{K(sill)}_{K(top)}_{wk}", $"Brüstung {Fr(sill)} und Sturz ab {Fr(top)}{wn}", Bx(0, 0, z0, 1, sill, z1), Bx(0, top, z0, 1, 1, z1));
                    Add($"bstl_{K(sill)}_{K(top)}_{wk}", $"Brüstung {Fr(sill)} und Sturz ab {Fr(top)} mit Laibung{wn}", Bx(0, 0, z0, 1, sill, z1), Bx(0, top, z0, 1, 1, z1), Bx(0, sill, z0, 0.125f, top, z1));
                }
        Cat("Fenster und Türen", "Türen mit Oberlicht");
        foreach (var (z0, z1, wk, wn) in walls)
            foreach (var w in new[] { 0.5f, 0.75f, 0.875f })
            {
                float a = (1 - w) / 2, b = 1 - a;
                Add($"tol_{K(w)}_{wk}", $"Türöffnung {Fr(w)} mit Oberlicht{wn}", Bx(0, 0.95f, z0, 1, 1, z1), Bx(0, 0, z0, a, 0.95f, z1), Bx(b, 0, z0, 1, 0.95f, z1), Bx(a, 0.72f, (z0 + z1) / 2 - 0.03f, b, 0.77f, (z0 + z1) / 2 + 0.03f));
            }
        Cat("Fenster und Türen", "Sprossenfenster");
        foreach (var (z0, z1, wk, wn) in walls.Take(2))
        {
            float f = 0.125f, sp = 0.04f, zm0 = (z0 + z1) / 2 - 0.02f, zm1 = (z0 + z1) / 2 + 0.02f;
            var frame = new[] { Bx(0, 0, z0, 1, f, z1), Bx(0, 1 - f, z0, 1, 1, z1), Bx(0, f, z0, f, 1 - f, z1), Bx(1 - f, f, z0, 1, 1 - f, z1) };
            Add($"sf_k_{wk}", $"Sprossenfenster Kreuz{wn}", frame.Concat(new[] { Bx(0.5f - sp / 2, f, zm0, 0.5f + sp / 2, 1 - f, zm1), Bx(f, 0.5f - sp / 2, zm0, 0.5f - sp / 2, 0.5f + sp / 2, zm1), Bx(0.5f + sp / 2, 0.5f - sp / 2, zm0, 1 - f, 0.5f + sp / 2, zm1) }).ToArray());
            Add($"sf_q_{wk}", $"Sprossenfenster Querteilung{wn}", frame.Append(Bx(f, 0.6f, zm0, 1 - f, 0.6f + sp, zm1)).ToArray());
            Add($"sf_s_{wk}", $"Sprossenfenster Längsteilung{wn}", frame.Append(Bx(0.5f - sp / 2, f, zm0, 0.5f + sp / 2, 1 - f, zm1)).ToArray());
            Add($"sf_6_{wk}", $"Sprossenfenster sechs Felder{wn}", frame.Concat(new[] { Bx(1 / 3f, f, zm0, 1 / 3f + sp, 1 - f, zm1), Bx(2 / 3f - sp, f, zm0, 2 / 3f, 1 - f, zm1), Bx(f, 0.5f - sp / 2, zm0, 1 / 3f, 0.5f + sp / 2, zm1), Bx(1 / 3f + sp, 0.5f - sp / 2, zm0, 2 / 3f - sp, 0.5f + sp / 2, zm1), Bx(2 / 3f, 0.5f - sp / 2, zm0, 1 - f, 0.5f + sp / 2, zm1) }).ToArray());
        }
        Cat("Fenster und Türen", "Runde Öffnungen");
        foreach (var (z0, z1, wk, wn) in walls.Take(2))
            foreach (var r in new[] { 0.25f, 0.375f })
            {
                // Wand mit runder Öffnung: Fächer von den vier Zellecken
                var parts = new List<BlockPoly>();
                int n = 16;
                var ring = Arc(0.5f, 0.5f, r, 0, 360, n, false);
                Vector2 Corner(int i) { float a = 360f * (i + 0.5f) / n; return a < 90 ? new(1, 1) : a < 180 ? new(0, 1) : a < 270 ? new(0, 0) : new(1, 0); }
                for (int i = 0; i < n; i++)
                {
                    var p0 = ring[i]; var p1 = ring[(i + 1) % n]; var c0 = Corner(i); var c1 = Corner((i + 1) % n);
                    var poly = c0 == c1 ? new[] { p0, c0, p1 } : new[] { p0, c0, c1, p1 };
                    parts.Add(WallPrism(z0, z1, poly));
                    if (c0 != c1) { }
                }
                // Zwischenstücke an den Ecken sind in den Fächern enthalten
                Add($"rf_{K(r)}_{wk}", $"Rundfenster Ø {Fr(2 * r)}{wn}", parts.Where(p => p != null).ToArray());
            }
        foreach (var (z0, z1, wk, wn) in walls.Take(2))
        {
            // Rundbogenfenster: Öffnung ½ breit, oben halbrund
            var parts = new List<BlockPoly> { Bx(0, 0, z0, 1, 0.25f, z1), Bx(0, 0.25f, z0, 0.25f, 1, z1), Bx(0.75f, 0.25f, z0, 1, 1, z1) };
            var arc = Arc(0.5f, 0.625f, 0.25f, 0, 180, 8, false);
            for (int i = 0; i < arc.Length - 1; i++) parts.Add(WallPrism(z0, z1, new[] { arc[i], new Vector2(arc[i].X, 1), new Vector2(arc[i + 1].X, 1), arc[i + 1] }));
            Add($"rbf_{wk}", $"Rundbogenfenster{wn}", parts.Where(p => p != null).ToArray());
        }
        Cat("Fenster und Türen", "Luken");
        foreach (var t in new[] { 0.125f, 0.25f })
            foreach (var hole in new[] { 0.5f, 0.75f })
            {
                float a = (1 - hole) / 2, b = 1 - a;
                Add($"lk_{K(t)}_{K(hole)}", $"Bodenluke {Fr(hole)}, Platte {Fr(t)}", Bx(0, 0, 0, 1, t, a), Bx(0, 0, b, 1, t, 1), Bx(0, 0, a, a, t, b), Bx(b, 0, a, 1, t, b));
                Add($"lko_{K(t)}_{K(hole)}", $"Deckenluke {Fr(hole)}, Platte {Fr(t)}", Bx(0, 1 - t, 0, 1, 1, a), Bx(0, 1 - t, b, 1, 1, 1), Bx(0, 1 - t, a, a, 1, b), Bx(b, 1 - t, a, 1, 1, b));
            }
        Cat("Fenster und Türen", "Schaufenster");
        foreach (var (z0, z1, wk, wn) in walls.Take(2))
        {
            Add($"sch_u_{wk}", $"Schaufenster unten{wn}", Bx(0, 0, z0, 1, 0.35f, z1), Bx(0, 0.35f, z0 - 0.05f, 1, 0.4f, z1));
            Add($"sch_o_{wk}", $"Schaufenster oben{wn}", Bx(0, 0.85f, z0, 1, 1, z1));
            Add($"sch_p_{wk}", $"Schaufensterpfosten{wn}", Bx(0.45f, 0, z0, 0.55f, 1, z1));
        }
    }
    /// <summary>Vieleck in der x-y-Ebene (Wandansicht), Dicke z0..z1.</summary>
    private static BlockPoly WallPrism(float z0, float z1, Vector2[] xy)
    {
        var p = BlockPoly.PrismY(xy, z0, z1);   // x-z-Prisma, danach y und z tauschen
        return p?.Map(v => new Vector3(v.X, v.Z, v.Y), true);
    }

    // ---- Zäune, Geländer, Gitter

    private static void Zaeune()
    {
        var pos = new[] { (0.45f, 0.55f, "m", ", mittig"), (0.9f, 1f, "r", ", am Rand") };
        Cat("Zäune und Gitter", "Lattenzäune");
        foreach (var (z0, z1, wk, wn) in pos)
            foreach (var h in new[] { 0.5f, 1f })
                foreach (int n in new[] { 4, 6 })
                    foreach (bool spitz in new[] { false, true })
                    {
                        var parts = new List<BlockPoly>();
                        float w = 1f / n * 0.6f;
                        for (int i = 0; i < n; i++)
                        {
                            float x0 = (i + 0.2f) / n, x1 = x0 + w;
                            var p = Bx(x0, 0, z0, x1, h, z1);
                            if (spitz) p = p?.Clip(new Vector3(1, 0.6f, 0), x0 + w / 2 + 0.6f * h - 0.0001f + 0.6f * 0)?.Clip(new Vector3(-1, 0.6f, 0), -(x0 + w / 2) + 0.6f * h);
                            parts.Add(p);
                        }
                        float zb0 = z0 < 0.5f ? z1 : z0 - 0.04f, zb1 = zb0 + 0.04f;
                        parts.Add(Bx(0, h * 0.2f, zb0, 1, h * 0.2f + 0.06f, zb1)); parts.Add(Bx(0, h * 0.75f, zb0, 1, h * 0.75f + 0.06f, zb1));
                        Add($"lz_{K(h)}_{n}_{(spitz ? 1 : 0)}_{wk}", $"Lattenzaun {n} Latten" + (spitz ? ", spitz" : "") + (h < 1 ? ", halbhoch" : "") + wn, parts.ToArray());
                    }
        Cat("Zäune und Gitter", "Koppelzäune");
        foreach (int rails in new[] { 2, 3 })
            foreach (bool corner in new[] { false, true })
            {
                var parts = new List<BlockPoly> { Bx(0.44f, 0, 0.44f, 0.56f, 1.0f, 0.56f) };
                for (int i = 0; i < rails; i++) { float y = 0.3f + i * 0.6f / (rails - 1); parts.Add(Bx(0, y, 0.47f, 0.44f, y + 0.08f, 0.53f)); parts.Add(Bx(0.56f, y, 0.47f, 1, y + 0.08f, 0.53f)); if (corner) parts.Add(Bx(0.47f, y, 0.56f, 0.53f, y + 0.08f, 1)); }
                if (corner) parts.RemoveAll(p => p != null && p.Min.X < 0.01f && p.Max.X < 0.5f);
                Add($"kop_{rails}_{(corner ? 1 : 0)}", $"Koppelzaun {rails} Riegel" + (corner ? ", Ecke" : ""), parts.ToArray());
            }
        Cat("Zäune und Gitter", "Geländer");
        foreach (var (z0, z1, wk, wn) in pos)
            foreach (int n in new[] { 0, 3, 5 })
                foreach (var hh in new[] { 1f, 0.75f })
                {
                    var parts = new List<BlockPoly> { Bx(0, hh - 0.08f, z0, 1, hh, z1), Bx(0, 0, z0, 0.06f, hh - 0.08f, z1) };
                    for (int i = 1; i <= n; i++) { float x = i / (float)(n + 1); parts.Add(Bx(x - 0.02f, 0, z0 + 0.02f, x + 0.02f, hh - 0.08f, z1 - 0.02f)); }
                    if (n == 0) parts.Add(Bx(0, hh * 0.5f, z0 + 0.02f, 1, hh * 0.5f + 0.04f, z1 - 0.02f));
                    Add($"gl_{n}_{K(hh)}_{wk}", $"Geländer {(n == 0 ? "mit Knieleiste" : $"{n} Stäbe")}" + (hh < 1 ? ", niedrig" : "") + wn, parts.ToArray());
                }
        foreach (var (z0, z1, wk, wn) in pos)
        {
            Add($"glg_{wk}", $"Glasgeländer{wn}", Bx(0, 0.95f, z0, 1, 1, z1), Bx(0, 0.05f, (z0 + z1) / 2 - 0.01f, 1, 0.95f, (z0 + z1) / 2 + 0.01f), Bx(0, 0, z0, 1, 0.05f, z1));
            Add($"gle_{wk}", $"Geländer Ecke{wn}", Bx(0, 0.92f, z0, z1, 1, z1), Bx(z0, 0.92f, z1, z1, 1, 1), Bx(z0, 0, z0, z1, 0.92f, z1));
        }
        Cat("Zäune und Gitter", "Gitter");
        foreach (var (z0, z1, wk, wn) in pos)
            foreach (int n in new[] { 4, 6, 8 })
            {
                var parts = new List<BlockPoly> { Bx(0, 0, z0, 1, 0.05f, z1), Bx(0, 0.95f, z0, 1, 1, z1) };
                for (int i = 0; i < n; i++) { float x = (i + 0.5f) / n; parts.Add(Bx(x - 0.015f, 0.05f, (z0 + z1) / 2 - 0.015f, x + 0.015f, 0.95f, (z0 + z1) / 2 + 0.015f)); }
                Add($"gi_{n}_{wk}", $"Gitter {n} Stäbe{wn}", parts.ToArray());
                var parts2 = new List<BlockPoly>(parts);
                parts2.RemoveRange(0, 2);
                Add($"gio_{n}_{wk}", $"Gitterstäbe {n}, ohne Rahmen{wn}", parts2.Select(p => Bx(p.Min.X, 0, p.Min.Z, p.Max.X, 1, p.Max.Z)).ToArray());
            }
        foreach (var (z0, z1, wk, wn) in pos)
        {
            var parts = new List<BlockPoly>();
            float zm = (z0 + z1) / 2;
            for (int i = 0; i < 5; i++) { float c = (i + 0.5f) / 5; parts.Add(Bx(c - 0.01f, 0, zm - 0.02f, c + 0.01f, 1, zm)); }
            for (int i = 0; i < 5; i++) { float c = (i + 0.5f) / 5; parts.Add(Bx(0, c - 0.01f, zm, 1, c + 0.01f, zm + 0.02f)); }
            Add($"gk_{wk}", $"Kreuzgitter{wn}", parts.ToArray());
            Add($"md_{wk}", $"Maschendrahtzaun{wn}", Bx(0, 0, zm - 0.005f, 1, 1, zm + 0.005f), Bx(0.47f, 0, zm - 0.03f, 0.53f, 1, zm + 0.03f), Bx(0, 0.96f, zm - 0.015f, 1, 0.99f, zm + 0.015f));
            Add($"bz_{wk}", $"Bauzaun{wn}", Bx(0, 0.02f, zm - 0.005f, 1, 0.98f, zm + 0.005f), Bx(0, 0, zm - 0.02f, 0.03f, 1, zm + 0.02f), Bx(0.97f, 0, zm - 0.02f, 1, 1, zm + 0.02f), Bx(0, 0, MathF.Max(0, zm - 0.15f), 0.1f, 0.08f, MathF.Min(1, zm + 0.15f)));
        }
    }

    // ---- Bau: Gerüste, Balkenlagen, Ständerwände, Dachstuhl, Bewehrung

    private static void Bau()
    {
        Cat("Bau", "Gerüst");
        float p = 0.05f;
        var posts = new[] { Bx(0, 0, 0, p, 1, p), Bx(1 - p, 0, 0, 1, 1, p), Bx(0, 0, 1 - p, p, 1, 1), Bx(1 - p, 0, 1 - p, 1, 1, 1) };
        var planks = Bx(0, 0.95f, 0, 1, 1, 1);
        BlockPoly Diag() => Bx(p, 0, 0, p + 0.04f, 1, 0.04f + 0.0001f + 0.03f)?.Map(v => v, false);
        Add("gr_0", "Gerüstfeld", posts);
        Add("gr_b", "Gerüstfeld mit Belag", posts.Append(planks).ToArray());
        Add("gr_g", "Gerüstfeld mit Belag und Geländer", posts.Append(planks).Append(Bx(0, 0.45f, 0, 1, 0.5f, p)).ToArray());
        Add("gr_l", "Gerüstfeld mit Leiter", posts.Append(Bx(0.3f, 0, 0.95f, 0.35f, 1, 1)).Append(Bx(0.65f, 0, 0.95f, 0.7f, 1, 1)).Concat(Enumerable.Range(0, 4).Select(i => Bx(0.35f, 0.1f + i * 0.25f, 0.96f, 0.65f, 0.14f + i * 0.25f, 0.99f))).ToArray());
        Add("gr_s", "Gerüst mit Diagonale", posts.Append(Bx(0, 0, 0, 1, 1, p).Clip(new Vector3(-0.7071f, 0.7071f, 0), 0.03f).Clip(new Vector3(0.7071f, -0.7071f, 0), 0.03f)).ToArray());
        Cat("Bau", "Balkenlagen");
        foreach (int n in new[] { 2, 3, 4 })
            foreach (var (h, hk) in new[] { (0.25f, "4"), (0.125f, "8") })
            {
                var parts = new List<BlockPoly>();
                for (int i = 0; i < n; i++) { float c = (i + 0.5f) / n; parts.Add(Bx(c - 0.05f, 1 - h, 0, c + 0.05f, 1, 1)); }
                Add($"bl_{n}_{hk}", $"Balkenlage {n} Balken {Fr(h)}", parts.ToArray());
                Add($"blb_{n}_{hk}", $"Balkenlage {n} Balken {Fr(h)} mit Dielen", parts.Append(Bx(0, 1, 0, 1, 1, 1)).Where(x => x != null).Append(Bx(0, 1 - h - 0.0f, 0, 1, 1 - h + 0.03f, 1)).ToArray());
            }
        Cat("Bau", "Ständerwände");
        foreach (int n in new[] { 2, 3, 4 })
            foreach (bool brace in new[] { false, true })
            {
                var parts = new List<BlockPoly> { Bx(0, 0, 0.45f, 1, 0.08f, 0.55f), Bx(0, 0.92f, 0.45f, 1, 1, 0.55f) };
                for (int i = 0; i < n; i++) { float c = n == 1 ? 0.5f : 0.04f + i * (0.92f / (n - 1)); parts.Add(Bx(c - 0.04f, 0.08f, 0.45f, c + 0.04f, 0.92f, 0.55f)); }
                if (brace) parts.Add(Bx(0, 0.08f, 0.46f, 1, 0.92f, 0.54f).Clip(new Vector3(-0.64f, 0.77f, 0), 0.05f).Clip(new Vector3(0.64f, -0.77f, 0), 0.05f));
                Add($"sw_{n}_{(brace ? 1 : 0)}", $"Ständerwand {n} Ständer" + (brace ? ", mit Strebe" : ""), parts.ToArray());
            }
        Cat("Bau", "Dachstuhl");
        foreach (var y0 in Lv8) foreach (var y1 in Lv8)
        {
            if (y1 <= y0) continue;
            // Sparren: schräger Balken unter der Dachfläche
            var rafter = Ramp(y0, y1)?.Clip(new Vector3(0, -1, (y1 - y0)), -(y0 - 0.15f * MathF.Sqrt(1 + (y1 - y0) * (y1 - y0))))?.Clip(1, 0, 0, 0.55f)?.Clip(-1, 0, 0, -0.45f);
            Add($"sp_{K(y0)}_{K(y1)}", $"Sparren {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), rafter);
            var rafters2 = new[] { 0.1f, 0.9f }.Select(c => Ramp(y0, y1)?.Clip(new Vector3(0, -1, (y1 - y0)), -(y0 - 0.15f * MathF.Sqrt(1 + (y1 - y0) * (y1 - y0))))?.Clip(1, 0, 0, c + 0.05f)?.Clip(-1, 0, 0, -(c - 0.05f))).ToArray();
            Add($"spp_{K(y0)}_{K(y1)}", $"Sparrenpaar {Deg(y1 - y0, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), rafters2);
        }
        Add("pfette", "Pfette", Bx(0, 0.8f, 0.4f, 1, 1, 0.6f));
        Add("kehlbalken", "Kehlbalken", Bx(0, 0.4f, 0.45f, 1, 0.55f, 0.55f));
        Cat("Bau", "Bewehrung");
        {
            var parts = new List<BlockPoly>();
            for (int i = 0; i < 4; i++) { float c = (i + 0.5f) / 4; parts.Add(Bx(c - 0.01f, 0.05f, 0, c + 0.01f, 0.07f, 1)); parts.Add(Bx(0, 0.07f, c - 0.01f, 1, 0.09f, c + 0.01f)); }
            Add("bw_m", "Bewehrungsmatte", parts.ToArray());
            var bars = new List<BlockPoly>();
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { float x = (i + 0.5f) / 3, z = (j + 0.5f) / 3; bars.Add(Bx(x - 0.01f, 0, z - 0.01f, x + 0.01f, 1, z + 0.01f)); }
            Add("bw_s", "Bewehrungseisen senkrecht", bars.ToArray());
            Add("bw_h", "Betonblock mit Bewehrung", Bx(0, 0, 0, 1, 0.5f, 1), Bx(0.24f, 0.5f, 0.24f, 0.26f, 1, 0.26f), Bx(0.74f, 0.5f, 0.24f, 0.76f, 1, 0.26f), Bx(0.24f, 0.5f, 0.74f, 0.26f, 1, 0.76f), Bx(0.74f, 0.5f, 0.74f, 0.76f, 1, 0.76f));
        }
        Cat("Bau", "Fundamente und Sockel");
        Add("fu_s", "Streifenfundament", Bx(0, 0, 0.2f, 1, 1, 0.8f), Bx(0, 0, 0, 1, 0.3f, 1));
        Add("fu_p", "Punktfundament", Bx(0.25f, 0, 0.25f, 0.75f, 1, 0.75f), Bx(0, 0, 0, 1, 0.3f, 1));
        Add("fu_t", "Stufensockel", Bx(0, 0, 0, 1, 0.5f, 1), Bx(0.125f, 0.5f, 0.125f, 0.875f, 0.75f, 0.875f), Bx(0.25f, 0.75f, 0.25f, 0.75f, 1, 0.75f));
        Add("fu_k", "Kellerlichtschacht", Bx(0, 0, 0, 1, 1, 0.1f), Bx(0, 0, 0.1f, 0.1f, 1, 0.6f), Bx(0.9f, 0, 0.1f, 1, 1, 0.6f), Bx(0, 0, 0.5f, 1, 0.1f, 0.6f), Bx(0, 0, 0.6f, 1, 0.1f, 1));
        Cat("Bau", "Leitungen");
        Add("ka_w", "Kabelkanal an der Wand", Bx(0, 0.8f, 0.9f, 1, 0.9f, 1));
        Add("ka_b", "Kabelkanal am Boden", Bx(0, 0, 0.85f, 1, 0.06f, 1));
        Add("lt_w", "Leitungen an der Wand", Cyl(0.5f, 0.92f, 0.05f, 0, 1), Cyl(0.3f, 0.94f, 0.03f, 0, 1));
        Add("lt_d", "Leitungen unter der Decke", Bx(0, 0.88f, 0.4f, 1, 0.92f, 0.6f).Map(v => v), Bx(0, 0.92f, 0.45f, 1, 1, 0.47f), Bx(0, 0.92f, 0.53f, 1, 1, 0.55f));
    }

    // ---- Ruinen: abgebrochene Wände, Platten und Blöcke (feste Bruchbilder, gleich nach dem Laden)

    private static void Ruinen()
    {
        Cat("Ruinen", "Abgebrochene Wände");
        uint h = 0x9E3779B9u;
        float Rnd() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xFFFF) / 65535f; }
        foreach (var (z0, z1, wk, wn) in new[] { (0.375f, 0.625f, "m", ", mittig"), (0.75f, 1f, "r", ", am Rand"), (0f, 1f, "b", ", ganzer Block"), (0.25f, 0.75f, "d", ", dicke Wand") })
            for (int v = 1; v <= 8; v++)
            {
                int n = 5;
                float baseY = 0.25f + 0.5f * Rnd(), slope = (Rnd() - 0.5f) * 0.6f;
                var parts = new List<BlockPoly>();
                float prev = baseY;
                for (int i = 0; i < n; i++)
                {
                    float x0 = i / (float)n, x1 = (i + 1) / (float)n;
                    float ya = prev, yb = Math.Clamp(baseY + slope * (x1 - 0.5f) + (Rnd() - 0.5f) * 0.35f, 0.08f, 1f);
                    var p = Bx(x0, 0, z0, x1, 1, z1)?.Clip(new Vector3(-(yb - ya) / (x1 - x0), 1, 0), ya - (yb - ya) / (x1 - x0) * x0);
                    if (p != null) parts.Add(p);
                    prev = yb;
                }
                Add($"ru_w_{wk}_{v}", $"Mauerrest {v}{wn}", parts.ToArray());
            }
        Cat("Ruinen", "Abgebrochene Platten");
        foreach (var t in new[] { 0.125f, 0.25f })
            for (int v = 1; v <= 6; v++)
            {
                int n = 5; var parts = new List<BlockPoly>();
                float baseZ = 0.3f + 0.4f * Rnd(), prev = baseZ;
                for (int i = 0; i < n; i++)
                {
                    float x0 = i / (float)n, x1 = (i + 1) / (float)n;
                    float za = prev, zb = Math.Clamp(baseZ + (Rnd() - 0.5f) * 0.4f, 0.1f, 1f);
                    var p = Bx(x0, 0, 0, x1, t, 1)?.Clip(new Vector3(-(zb - za) / (x1 - x0), 0, 1), za - (zb - za) / (x1 - x0) * x0);
                    if (p != null) parts.Add(p);
                    prev = zb;
                }
                Add($"ru_p_{K(t)}_{v}", $"Abgebrochene Platte {Fr(t)}, Bruch {v}", parts.ToArray());
            }
        Cat("Ruinen", "Abgeschlagene Blöcke");
        for (int v = 1; v <= 12; v++)
        {
            var p = BlockPoly.Cell();
            int cuts = 1 + v % 3;
            for (int c = 0; c < cuts && p != null; c++)
            {
                var n = new Vector3(Rnd() - 0.5f, Rnd() * 0.8f + 0.2f, Rnd() - 0.5f).Normalized();
                float d = n.Dot(new Vector3(0.5f, 0.5f, 0.5f)) + 0.15f + 0.3f * Rnd();
                p = p.Clip(n, d);
            }
            Add($"ru_b_{v}", $"Abgeschlagener Block {v}", p);
        }
        Cat("Ruinen", "Schutt");
        for (int v = 1; v <= 6; v++)
        {
            var parts = new List<BlockPoly>();
            int n = 3 + v % 3;
            for (int i = 0; i < n; i++)
            {
                float x = Rnd() * 0.6f, z = Rnd() * 0.6f, s = 0.15f + Rnd() * 0.25f, hh = 0.08f + Rnd() * 0.2f;
                var b = Bx(x, 0, z, MathF.Min(1, x + s), hh, MathF.Min(1, z + s));
                b = b?.Clip(new Vector3(Rnd() - 0.5f, 1, Rnd() - 0.5f).Normalized(), hh * 0.8f + 0.05f);
                if (b != null) parts.Add(b);
            }
            Add($"ru_s_{v}", $"Schutthaufen {v}", parts.ToArray());
        }
    }
    // ---- Wandverbindungen: Ecken, T-Stöße, Kreuzungen, Wand mit Boden/Decke, Kastenprofile

    private static void Wandverbindungen()
    {
        Cat("Platten und Wände", "Wandverbindungen");
        foreach (var (t, tk) in new[] { (0.125f, "8"), (0.25f, "4"), (0.5f, "2") })
        {
            float a = 0.5f - t / 2, b = 0.5f + t / 2;
            foreach (var (h, hk, hn) in new[] { (1f, "", ""), (0.5f, "_h", ", halbhoch") })
            {
                Add($"wv_er_{tk}{hk}", $"Wandecke {Fr(t)} am Rand{hn}", Bx(0, 0, 1 - t, 1, h, 1), Bx(1 - t, 0, 0, 1, h, 1 - t));
                Add($"wv_em_{tk}{hk}", $"Wandecke {Fr(t)} mittig{hn}", Bx(a, 0, a, 1, h, b), Bx(a, 0, b, b, h, 1));
                Add($"wv_t_{tk}{hk}", $"Wand-T-Stoß {Fr(t)}{hn}", Bx(0, 0, a, 1, h, b), Bx(a, 0, b, b, h, 1));
                Add($"wv_x_{tk}{hk}", $"Wandkreuzung {Fr(t)}{hn}", Bx(0, 0, a, 1, h, b), Bx(a, 0, b, b, h, 1), Bx(a, 0, 0, b, h, a));
                Add($"wv_tr_{tk}{hk}", $"Wand-T-Stoß {Fr(t)} am Rand{hn}", Bx(0, 0, 1 - t, 1, h, 1), Bx(a, 0, 0, b, h, 1 - t));
                Add($"wv_e3_{tk}{hk}", $"Wandende {Fr(t)} mit Pfeiler{hn}", Bx(0, 0, a, 1 - t * 1.5f, h, b), Bx(1 - t * 1.5f, 0, a - t / 4, 1, h, b + t / 4));
            }
            foreach (var (t2, t2k) in new[] { (0.125f, "8"), (0.25f, "4"), (0.5f, "2") })
            {
                Add($"wv_wb_{tk}_{t2k}", $"Wand {Fr(t)} mit Boden {Fr(t2)}", Bx(0, 0, 1 - t, 1, 1, 1), Bx(0, 0, 0, 1, t2, 1 - t));
                Add($"wv_wbd_{tk}_{t2k}", $"Wand {Fr(t)} mit Boden und Decke {Fr(t2)}", Bx(0, 0, 1 - t, 1, 1, 1), Bx(0, 0, 0, 1, t2, 1 - t), Bx(0, 1 - t2, 0, 1, 1, 1 - t));
                Add($"wv_ewb_{tk}_{t2k}", $"Wandecke {Fr(t)} mit Boden {Fr(t2)}", Bx(0, 0, 1 - t, 1, 1, 1), Bx(1 - t, 0, 0, 1, 1, 1 - t), Bx(0, 0, 0, 1 - t, t2, 1 - t));
                Add($"wv_mb_{tk}_{t2k}", $"Wand {Fr(t)} mittig auf Boden {Fr(t2)}", Bx(0, 0, 0, 1, t2, 1), Bx(0, t2, a, 1, 1, b));
            }
            Add($"wv_k_{tk}", $"Schacht {Fr(t)}", Bx(0, 0, 0, 1, 1, t), Bx(0, 0, 1 - t, 1, 1, 1), Bx(0, 0, t, t, 1, 1 - t), Bx(1 - t, 0, t, 1, 1, 1 - t));
            Add($"wv_u_{tk}", $"U-Wand {Fr(t)}", Bx(0, 0, 1 - t, 1, 1, 1), Bx(0, 0, 0, t, 1, 1 - t), Bx(1 - t, 0, 0, 1, 1, 1 - t));
            Add($"wv_kd_{tk}", $"Kasten offen {Fr(t)}", Bx(0, 0, 0, 1, t, 1), Bx(0, t, 0, 1, 1, t), Bx(0, t, 1 - t, 1, 1, 1), Bx(0, t, t, t, 1, 1 - t), Bx(1 - t, t, t, 1, 1, 1 - t));
            Add($"wv_tu_{tk}", $"Tunnelstück {Fr(t)}", Bx(0, 0, 0, 1, t, 1), Bx(0, 1 - t, 0, 1, 1, 1), Bx(0, t, 0, t, 1 - t, 1), Bx(1 - t, t, 0, 1, 1 - t, 1));
            Add($"wv_ra_{tk}", $"Rahmenblock {Fr(t)}", Bx(0, 0, 0, 1, t, 1), Bx(0, 1 - t, 0, 1, 1, 1), Bx(0, t, 0, t, 1 - t, t), Bx(1 - t, t, 0, 1, 1 - t, t), Bx(0, t, 1 - t, t, 1 - t, 1), Bx(1 - t, t, 1 - t, 1, 1 - t, 1));
        }
        Cat("Platten und Wände", "Teilplatten");
        foreach (var (t, tk) in new[] { (0.125f, "8"), (0.25f, "4") })
        {
            Add($"tp_l_{tk}", $"Winkelplatte {Fr(t)}", Bx(0, 0, 0, 1, t, 0.5f), Bx(0, 0, 0.5f, 0.5f, t, 1));
            Add($"tp_l2_{tk}", $"Winkelplatte schmal {Fr(t)}", Bx(0, 0, 0, 1, t, 0.25f), Bx(0, 0, 0.25f, 0.25f, t, 1));
            Add($"tp_r_{tk}", $"Randplatte {Fr(t)}", Bx(0, 0, 0, 1, t, 0.25f), Bx(0, 0, 0.75f, 1, t, 1), Bx(0, 0, 0.25f, 0.25f, t, 0.75f), Bx(0.75f, 0, 0.25f, 1, t, 0.75f));
            Add($"tp_u_{tk}", $"U-Platte {Fr(t)}", Bx(0, 0, 0, 1, t, 0.25f), Bx(0, 0, 0.25f, 0.25f, t, 1), Bx(0.75f, 0, 0.25f, 1, t, 1));
            Add($"tp_x_{tk}", $"Kreuzplatte {Fr(t)}", Bx(0, 0, 0.375f, 1, t, 0.625f), Bx(0.375f, 0, 0, 0.625f, t, 0.375f), Bx(0.375f, 0, 0.625f, 0.625f, t, 1));
            Add($"tp_t_{tk}", $"T-Platte {Fr(t)}", Bx(0, 0, 0.375f, 1, t, 0.625f), Bx(0.375f, 0, 0.625f, 0.625f, t, 1));
            Add($"tp_d_{tk}", $"Dreieckplatte {Fr(t)}", Prism(0, t, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1)));
            Add($"tp_dk_{tk}", $"Platte mit Schräge {Fr(t)}", Prism(0, t, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 1)));
        }
    }

    // ---- Schrift: Buchstaben, Ziffern, Zeichen als Formen (eigene 5 × 7-Pixelschrift, für Schilder)

    private static readonly (char c, string key, string rows)[] Font =
    {
        ('A', "a", "01110 10001 10001 11111 10001 10001 10001"), ('B', "b", "11110 10001 10001 11110 10001 10001 11110"), ('C', "c", "01111 10000 10000 10000 10000 10000 01111"),
        ('D', "d", "11110 10001 10001 10001 10001 10001 11110"), ('E', "e", "11111 10000 10000 11110 10000 10000 11111"), ('F', "f", "11111 10000 10000 11110 10000 10000 10000"),
        ('G', "g", "01111 10000 10000 10011 10001 10001 01111"), ('H', "h", "10001 10001 10001 11111 10001 10001 10001"), ('I', "i", "01110 00100 00100 00100 00100 00100 01110"),
        ('J', "j", "00111 00010 00010 00010 00010 10010 01100"), ('K', "k", "10001 10010 10100 11000 10100 10010 10001"), ('L', "l", "10000 10000 10000 10000 10000 10000 11111"),
        ('M', "m", "10001 11011 10101 10101 10001 10001 10001"), ('N', "n", "10001 11001 10101 10011 10001 10001 10001"), ('O', "o", "01110 10001 10001 10001 10001 10001 01110"),
        ('P', "p", "11110 10001 10001 11110 10000 10000 10000"), ('Q', "q", "01110 10001 10001 10001 10101 10010 01101"), ('R', "r", "11110 10001 10001 11110 10100 10010 10001"),
        ('S', "s", "01111 10000 10000 01110 00001 00001 11110"), ('T', "t", "11111 00100 00100 00100 00100 00100 00100"), ('U', "u", "10001 10001 10001 10001 10001 10001 01110"),
        ('V', "v", "10001 10001 10001 10001 10001 01010 00100"), ('W', "w", "10001 10001 10001 10101 10101 10101 01010"), ('X', "x", "10001 10001 01010 00100 01010 10001 10001"),
        ('Y', "y", "10001 10001 01010 00100 00100 00100 00100"), ('Z', "z", "11111 00001 00010 00100 01000 10000 11111"),
        ('Ä', "ae", "01010 00000 01110 10001 11111 10001 10001"), ('Ö', "oe", "01010 00000 01110 10001 10001 10001 01110"), ('Ü', "ue", "01010 00000 10001 10001 10001 10001 01110"),
        ('ß', "sz", "01110 10001 10010 10110 10001 10001 10110"),
        ('0', "0", "01110 10011 10101 10101 10101 11001 01110"), ('1', "1", "00100 01100 00100 00100 00100 00100 01110"), ('2', "2", "01110 10001 00001 00010 00100 01000 11111"),
        ('3', "3", "11110 00001 00001 01110 00001 00001 11110"), ('4', "4", "00010 00110 01010 10010 11111 00010 00010"), ('5', "5", "11111 10000 11110 00001 00001 10001 01110"),
        ('6', "6", "00110 01000 10000 11110 10001 10001 01110"), ('7', "7", "11111 00001 00010 00100 01000 01000 01000"), ('8', "8", "01110 10001 10001 01110 10001 10001 01110"),
        ('9', "9", "01110 10001 10001 01111 00001 00010 01100"),
        ('-', "minus", "00000 00000 00000 11111 00000 00000 00000"), ('+', "plus", "00000 00100 00100 11111 00100 00100 00000"), ('.', "punkt", "00000 00000 00000 00000 00000 01100 01100"),
        ('!', "ausruf", "00100 00100 00100 00100 00100 00000 00100"), ('?', "frage", "01110 10001 00001 00010 00100 00000 00100"), (':', "doppelpunkt", "00000 01100 01100 00000 01100 01100 00000"),
        ('/', "schraeg", "00001 00010 00010 00100 01000 01000 10000"), ('&', "und", "01100 10010 10100 01000 10101 10010 01101"), ('→', "pfeil", "00000 00100 00010 11111 00010 00100 00000"),
        ('×', "kreuz", "00000 10001 01010 00100 01010 10001 00000"), ('#', "raute", "01010 01010 11111 01010 11111 01010 01010"), ('%', "prozent", "11001 11010 00010 00100 01000 01011 10011"),
    };

    private static void Schrift()
    {
        Cat("Bau", "Schrift");
        const float px = 0.12f, x0 = 0.2f, y0 = 0.08f, t = 0.08f;
        foreach (var (c, key, rows) in Font)
        {
            var r = rows.Split(' ');
            var parts = new List<BlockPoly>();
            for (int row = 0; row < 7; row++)
            {
                int y = 6 - row;
                for (int col = 0; col < 5;)
                {
                    if (r[row][col] != '1') { col++; continue; }
                    int e = col; while (e + 1 < 5 && r[row][e + 1] == '1') e++;
                    parts.Add(Bx(x0 + col * px, y0 + y * px, 1 - t, x0 + (e + 1) * px, y0 + (y + 1) * px, 1));
                    col = e + 1;
                }
            }
            Add($"zei_{key}", $"Schriftzeichen {c}", parts.ToArray());
        }
    }

    // ---- Ausbau: Straße, Schutz, Lager (Formen für Orte und Bauten)

    private static void Ausbau()
    {
        Cat("Bau", "Straße");
        Add("bs_g", "Bordstein", Bx(0, 0, 0.8f, 1, 0.3f, 1)?.Clip(new Vector3(0, 1, -0.5f), 0.3f - 0.4f));
        Add("bs_e", "Bordstein Außenecke", Bx(0.8f, 0, 0.8f, 1, 0.3f, 1), Bx(0, 0, 0.8f, 0.8f, 0.3f, 1), Bx(0.8f, 0, 0, 1, 0.3f, 0.8f));
        Add("bs_i", "Bordstein Innenecke", Bx(0, 0, 0.8f, 1, 0.3f, 1), Bx(0.8f, 0, 0, 1, 0.3f, 0.8f), Bx(0, 0, 0, 0.8f, 0.15f, 0.8f));
        Add("bs_a", "Bordstein abgesenkt", Bx(0, 0, 0.8f, 1, 0.12f, 1));
        Add("bs_r", "Bordsteinrampe", Bx(0, 0, 0.8f, 1, 0.3f, 1)?.Clip(new Vector3(-0.18f, 1, 0), 0.12f));
        Add("gw_p", "Gehwegplatte erhöht", Bx(0, 0, 0, 1, 0.3f, 1));
        Add("ri_s", "Straßenrinne", Bx(0, 0, 0, 1, 0.1f, 0.3f)?.Clip(new Vector3(0, 1, -0.2f), 0.04f), Bx(0, 0, 0.3f, 1, 0.1f, 1));
        Add("sw_b", "Bodenschwelle", Bx(0, 0, 0.3f, 1, 0.08f, 0.7f)?.Clip(new Vector3(0, 1, -0.4f), 0.08f - 0.4f * 0.5f + 0.2f)?.Clip(new Vector3(0, 1, 0.4f), 0.08f + 0.4f * 0.5f - 0.0f));
        Add("lpl_g", "Leitplanke", Bx(0, 0.5f, 0.85f, 1, 0.8f, 0.9f), Bx(0.45f, 0, 0.9f, 0.55f, 0.75f, 1));
        Add("lpl_b", "Betonschutzwand", Bx(0, 0, 0.6f, 1, 0.3f, 1)?.Clip(new Vector3(0, 0.2f, -1), -0.6f + 0.06f), Bx(0, 0.3f, 0.7f, 1, 0.85f, 0.9f));
        Add("pf_r", "Poller rund", Cyl(0.5f, 0.5f, 0.1f, 0, 0.9f));
        Add("pf_e", "Poller eckig", Bx(0.4f, 0, 0.4f, 0.6f, 0.9f, 0.6f));
        Add("pf_b", "Betonpoller", Cyl(0.5f, 0.5f, 0.3f, 0, 0.6f));
        Cat("Bau", "Schutz");
        Add("sk_r", "Sandsackreihe", Enumerable.Range(0, 3).Select(i => Bx(i / 3f + 0.01f, 0, 0.3f, (i + 1) / 3f - 0.01f, 0.25f, 0.7f)?.Clip(new Vector3(0, 1, 0.6f), 0.25f + 0.6f * 0.6f)?.Clip(new Vector3(0, 1, -0.6f), 0.25f - 0.6f * 0.4f)).Concat(Enumerable.Range(0, 2).Select(i => Bx(i / 2f + 0.17f, 0.25f, 0.32f, i / 2f + 0.48f, 0.48f, 0.68f))).ToArray());
        Add("sk_w", "Sandsackwall", Enumerable.Range(0, 4).SelectMany(row => Enumerable.Range(0, 3).Select(i => Bx(i / 3f + (row % 2) * 0.08f, row * 0.24f, 0.2f + row * 0.05f, MathF.Min(1, (i + 1) / 3f + (row % 2) * 0.08f - 0.02f), (row + 1) * 0.24f, 0.8f - row * 0.05f))).ToArray());
        Add("ps_h", "Panzersperre", Bx(0.1f, 0, 0.45f, 0.9f, 0.1f, 0.55f), Bx(0.45f, 0, 0.1f, 0.55f, 0.1f, 0.9f),
            Bx(0.45f, 0, 0.45f, 0.55f, 0.8f, 0.55f), Bx(0.2f, 0.1f, 0.45f, 0.3f, 0.6f, 0.55f), Bx(0.7f, 0.1f, 0.45f, 0.8f, 0.6f, 0.55f));
        Add("st_w", "Stahlplattenwand", Bx(0, 0, 0.9f, 1, 1, 0.95f), Bx(0.1f, 0, 0.95f, 0.2f, 1, 1), Bx(0.8f, 0, 0.95f, 0.9f, 1, 1));
        Add("sp_g", "Spitzpfahlreihe", Enumerable.Range(0, 4).Select(i => Bx(i / 4f + 0.05f, 0, 0.4f, (i + 1) / 4f - 0.05f, 1, 0.6f)?.Clip(new Vector3(1, 0.25f, 0), (i + 0.5f) / 4f + 0.25f)?.Clip(new Vector3(-1, 0.25f, 0), -(i + 0.5f) / 4f + 0.25f)).ToArray());
        Add("sp_s", "Spitzpfahlsperre schräg", Enumerable.Range(0, 4).Select(i => Bx(i / 4f + 0.05f, 0, 0, (i + 1) / 4f - 0.05f, 1, 1)?.Clip(new Vector3(0, 0.7071f, -0.7071f), 0.06f)?.Clip(new Vector3(0, -0.7071f, 0.7071f), 0.06f)).ToArray());
        Add("zinne", "Zinnenkranz", Bx(0, 0, 0.75f, 1, 0.5f, 1), Bx(0, 0.5f, 0.75f, 0.35f, 1, 1), Bx(0.65f, 0.5f, 0.75f, 1, 1, 1));
        Add("schiess", "Wand mit Schießscharte", Bx(0, 0, 0.75f, 1, 0.45f, 1), Bx(0, 0.55f, 0.75f, 1, 1, 1), Bx(0, 0.45f, 0.75f, 0.45f, 0.55f, 1), Bx(0.55f, 0.45f, 0.75f, 1, 0.55f, 1));
        Cat("Bau", "Lager");
        Add("rb_1", "Regalboden", Bx(0, 0.45f, 0.5f, 1, 0.5f, 1));
        Add("rb_3", "Regal drei Böden", Bx(0, 0, 0.5f, 0.05f, 1, 1), Bx(0.95f, 0, 0.5f, 1, 1, 1), Bx(0.05f, 0.05f, 0.5f, 0.95f, 0.1f, 1), Bx(0.05f, 0.45f, 0.5f, 0.95f, 0.5f, 1), Bx(0.05f, 0.9f, 0.5f, 0.95f, 0.95f, 1));
        Add("sr_s", "Schwerlastregal", Bx(0, 0, 0, 0.08f, 1, 0.08f), Bx(0.92f, 0, 0, 1, 1, 0.08f), Bx(0, 0, 0.92f, 0.08f, 1, 1), Bx(0.92f, 0, 0.92f, 1, 1, 1), Bx(0, 0.45f, 0, 1, 0.52f, 1), Bx(0, 0.93f, 0, 1, 1, 1));
        Add("pal", "Palette", Bx(0, 0.1f, 0, 1, 0.15f, 1), Bx(0, 0, 0, 1, 0.1f, 0.15f), Bx(0, 0, 0.425f, 1, 0.1f, 0.575f), Bx(0, 0, 0.85f, 1, 0.1f, 1));
        Add("pal_s", "Palettenstapel", Enumerable.Range(0, 4).SelectMany(i => new[] { Bx(0, i * 0.15f + 0.1f, 0, 1, i * 0.15f + 0.15f, 1), Bx(0, i * 0.15f, 0, 1, i * 0.15f + 0.1f, 0.15f), Bx(0, i * 0.15f, 0.425f, 1, i * 0.15f + 0.1f, 0.575f), Bx(0, i * 0.15f, 0.85f, 1, i * 0.15f + 0.1f, 1) }).ToArray());
        Add("fass", "Fass", Cyl(0.5f, 0.5f, 0.3f, 0, 0.9f));
        Add("fass_l", "Fass liegend", Cyl(0.5f, 0.5f, 0.3f, 0, 0.9f)?.Map(v => new Vector3(v.X, v.Z - 0.2f, v.Y + 0.05f), true)?.Map(v => new Vector3(v.X, v.Y, v.Z), false));
        Add("kiste_g", "Holzkiste groß", Bx(0.05f, 0, 0.05f, 0.95f, 0.8f, 0.95f));
        Add("kiste_k", "Holzkiste klein", Bx(0.2f, 0, 0.2f, 0.8f, 0.45f, 0.8f));
        Add("kiste_s", "Kistenstapel", Bx(0.02f, 0, 0.02f, 0.62f, 0.5f, 0.62f), Bx(0.4f, 0, 0.5f, 0.95f, 0.5f, 0.98f), Bx(0.1f, 0.5f, 0.15f, 0.6f, 0.95f, 0.6f));
        Add("tank", "Tank stehend", Cyl(0.5f, 0.5f, 0.45f, 0, 1));
        Add("rohrb", "Rohrbündel", Cyl(0.3f, 0.3f, 0.18f, 0, 1), Cyl(0.7f, 0.3f, 0.18f, 0, 1), Cyl(0.5f, 0.65f, 0.18f, 0, 1));
        Cat("Bau", "Ausstattung");
        Add("tisch_b", "Tischplatte auf Böcken", Bx(0, 0.72f, 0, 1, 0.77f, 1), Bx(0.1f, 0, 0.1f, 0.15f, 0.72f, 0.9f), Bx(0.85f, 0, 0.1f, 0.9f, 0.72f, 0.9f));
        Add("tresen", "Tresen", Bx(0, 0, 0.3f, 1, 1, 0.9f), Bx(0, 1 - 0.06f, 0.15f, 1, 1, 1));
        Add("tresen_e", "Tresen Ecke", Bx(0.3f, 0, 0.3f, 0.9f, 1, 0.9f), Bx(0.15f, 0.94f, 0.15f, 1, 1, 1), Bx(0.9f, 0, 0.3f, 1, 1, 0.9f), Bx(0.3f, 0, 0.9f, 0.9f, 1, 1));
        Add("bank", "Sitzbank gemauert", Bx(0, 0, 0.45f, 1, 0.45f, 1));
        Add("arbeitsfl", "Arbeitsfläche", Bx(0, 0, 0.4f, 1, 0.9f, 1), Bx(0, 0.9f, 0.35f, 1, 0.94f, 1));
        Add("hochbeet", "Hochbeet", Bx(0, 0, 0, 1, 0.6f, 0.08f), Bx(0, 0, 0.92f, 1, 0.6f, 1), Bx(0, 0, 0.08f, 0.08f, 0.6f, 0.92f), Bx(0.92f, 0, 0.08f, 1, 0.6f, 0.92f), Bx(0.08f, 0, 0.08f, 0.92f, 0.5f, 0.92f));
        Add("pflanzk", "Pflanzkübel", Bx(0.15f, 0, 0.15f, 0.85f, 0.55f, 0.85f));
        Add("brunnen", "Brunnenring", Enumerable.Range(0, 12).Select(i => { float a0 = MathF.Tau * i / 12, a1 = MathF.Tau * (i + 1) / 12; var c = new Vector2(0.5f, 0.5f); return Prism(0, 0.7f, c + 0.38f * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + 0.5f * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + 0.5f * new Vector2(MathF.Cos(a1), MathF.Sin(a1)), c + 0.38f * new Vector2(MathF.Cos(a1), MathF.Sin(a1))); }).ToArray());
        Add("kamin_k", "Kaminkopf", Bx(0.15f, 0, 0.15f, 0.85f, 0.8f, 0.85f), Bx(0.1f, 0.8f, 0.1f, 0.9f, 0.9f, 0.9f));
        Add("lueftung", "Lüftungsschacht", Bx(0.2f, 0, 0.2f, 0.8f, 1, 0.8f));
        Add("lueftung_k", "Lüftungsknie", Bx(0.2f, 0, 0.2f, 0.8f, 0.8f, 0.8f), Bx(0.2f, 0.2f, 0.8f, 0.8f, 0.8f, 1));
        Add("klima", "Klimagerät auf dem Dach", Bx(0.1f, 0, 0.15f, 0.9f, 0.7f, 0.85f), Cyl(0.5f, 0.5f, 0.3f, 0.7f, 0.75f));
    }
    // ---- Säulen mit Fuß und Kopf, Vieleck-Säulen

    private static BlockPoly NGon(int n, float cx, float cz, float r, float y0, float y1, float rot = 0)
    {
        var pts = new Vector2[n];
        for (int i = 0; i < n; i++) { float a = MathF.Tau * i / n + rot; pts[i] = new Vector2(cx + r * MathF.Cos(a), cz + r * MathF.Sin(a)); }
        return ClipCell(BlockPoly.PrismY(pts, y0, y1));
    }

    private static void Saeulen()
    {
        Cat("Säulen und Träger", "Säulen mit Fuß und Kopf");
        foreach (var w in new[] { 0.25f, 0.5f, 0.75f })
        {
            float a = 0.5f - w / 2, b = 0.5f + w / 2, e = MathF.Min(0.125f, (1 - w) / 2), hb = 0.15f;
            var shaft = Bx(a, 0, a, b, 1, b);
            var foot = Bx(a - e, 0, a - e, b + e, hb, b + e); var head = Bx(a - e, 1 - hb, a - e, b + e, 1, b + e);
            Add($"sfk_f_{K(w)}", $"Pfeiler {Fr(w)} mit Fuß", Bx(a, hb, a, b, 1, b), foot);
            Add($"sfk_k_{K(w)}", $"Pfeiler {Fr(w)} mit Kopf", Bx(a, 0, a, b, 1 - hb, b), head);
            Add($"sfk_b_{K(w)}", $"Pfeiler {Fr(w)} mit Fuß und Kopf", Bx(a, hb, a, b, 1 - hb, b), foot, head);
            Add($"sfk_r_{K(w)}", $"Rundsäule Ø {Fr(w)} mit Fuß und Kopf", Cyl(0.5f, 0.5f, w / 2, hb, 1 - hb), foot, head);
            Add($"sfk_rf_{K(w)}", $"Rundsäule Ø {Fr(w)} mit Fuß", Cyl(0.5f, 0.5f, w / 2, hb, 1), foot);
            Add($"sfk_rk_{K(w)}", $"Rundsäule Ø {Fr(w)} mit Kopf", Cyl(0.5f, 0.5f, w / 2, 0, 1 - hb), head);
            Add($"sfk_ka_{K(w)}", $"Säulenkopf ausladend {Fr(w)}", Bx(a, 0, a, b, 0.6f, b), BlockPoly.Box(a - e * 2 < 0 ? 0 : a - e * 2, 0.6f, a - e * 2 < 0 ? 0 : a - e * 2, b + e * 2 > 1 ? 1 : b + e * 2, 1, b + e * 2 > 1 ? 1 : b + e * 2).Clip(new Vector3(0, -1, 0), -0.6f));
        }
        Cat("Säulen und Träger", "Vieleck-Säulen");
        foreach (int n in new[] { 6, 8 })
            foreach (var r in new[] { 0.125f, 0.25f, 0.375f, 0.5f })
                foreach (var h in new[] { 1f, 0.75f, 0.5f, 0.25f })
                    Add($"ng_{n}_{K(r)}_{K(h)}", $"{(n == 6 ? "Sechseck" : "Achteck")}säule Ø {Fr(2 * r)}" + (h < 1 ? $", Höhe {Fr(h)}" : ""), NGon(n, 0.5f, 0.5f, r / MathF.Cos(MathF.PI / n), 0, h, MathF.PI / n));
        foreach (int n in new[] { 6, 8 })
            foreach (var t in new[] { 0.125f, 0.25f })
                Add($"ngp_{n}_{K(t)}", $"{(n == 6 ? "Sechseck" : "Achteck")}platte {Fr(t)}", NGon(n, 0.5f, 0.5f, 0.5f / MathF.Cos(MathF.PI / n), 0, t, MathF.PI / n));
    }

    // ---- Treppen mit Geländer, Podeste

    private static void Gelaendertreppen()
    {
        Cat("Treppen und Stege", "Treppen mit Geländer");
        foreach (int n in new[] { 3, 4, 5 })
            foreach (int sides in new[] { 1, 2 })
            {
                var parts = new List<BlockPoly>();
                for (int i = 0; i < n; i++) parts.Add(Bx(0, 0, i / (float)n, 1, (i + 1) / (float)n, (i + 1) / (float)n));
                // Handlauf schräg über den Stufen (y − z zwischen 0,85 und 0,9), höher als die Zelle wird abgeschnitten
                BlockPoly Rail(float x0) => Bx(x0, 0, 0, x0 + 0.05f, 1, 1)?.Clip(new Vector3(0, 1, -1), 0.9f)?.Clip(new Vector3(0, -1, 1), -0.82f);
                BlockPoly Post(float x0) => Bx(x0 + 0.01f, 1f / n, 0.05f, x0 + 0.04f, 0.88f, 0.08f);
                parts.Add(Rail(0.02f)); parts.Add(Post(0.02f));
                if (sides == 2) { parts.Add(Rail(0.93f)); parts.Add(Post(0.93f)); }
                Add($"tgl_{n}_{sides}", $"Treppe {n} Stufen mit Geländer " + (sides == 2 ? "beidseitig" : "einseitig"), parts.Where(p => p != null).ToArray());
            }
        Cat("Treppen und Stege", "Podeste");
        foreach (var h in new[] { 0.25f, 0.5f, 1f })
        {
            Add($"pod_{K(h)}", $"Podest {Fr(h)} mit Geländer", Bx(0, 0, 0, 1, h, 1), Bx(0, h, 0.95f, 1, MathF.Min(1, h + 0.9f), 1), Bx(0.95f, h, 0, 1, MathF.Min(1, h + 0.9f), 0.95f));
            Add($"podh_{K(h)}", $"Podest {Fr(h)} hohl", Bx(0, h - 0.1f, 0, 1, h, 1), Bx(0, 0, 0, 0.1f, h - 0.1f, 0.1f), Bx(0.9f, 0, 0, 1, h - 0.1f, 0.1f), Bx(0, 0, 0.9f, 0.1f, h - 0.1f, 1), Bx(0.9f, 0, 0.9f, 1, h - 0.1f, 1));
        }
    }
    // ---- Fasen: Blöcke mit abgeschrägten Kanten (Bossenquader, Sockel)

    private static void Fasen()
    {
        Cat("Würfel", "Fasen");
        foreach (var (c, ck) in new[] { (0.125f, "8"), (0.25f, "4"), (0.0625f, "16") })
            foreach (var (h, hk, hn) in new[] { (1f, "", ""), (0.5f, "_h", ", Halbblock") })
            {
                BlockPoly Body() => Bx(0, 0, 0, 1, h, 1);
                // senkrechte Kante bei (1, 1): x + z ≤ 2 − c
                BlockPoly V(BlockPoly p, int corner) => corner switch
                {
                    0 => p.Clip(new Vector3(1, 0, 1), 2 - c), 1 => p.Clip(new Vector3(-1, 0, 1), 1 - c), 2 => p.Clip(new Vector3(-1, 0, -1), -c), _ => p.Clip(new Vector3(1, 0, -1), 1 - c),
                };
                BlockPoly T(BlockPoly p, int side) => side switch
                {
                    0 => p.Clip(new Vector3(0, 1, 1), h + 1 - c), 1 => p.Clip(new Vector3(1, 1, 0), h + 1 - c), 2 => p.Clip(new Vector3(0, 1, -1), h - c), _ => p.Clip(new Vector3(-1, 1, 0), h - c),
                };
                Add($"fa_v1_{ck}{hk}", $"Fase {Fr(c)} an einer Kante{hn}", V(Body(), 0));
                Add($"fa_v2_{ck}{hk}", $"Fase {Fr(c)} an zwei Kanten{hn}", V(V(Body(), 0), 1));
                Add($"fa_v4_{ck}{hk}", $"Fase {Fr(c)} an allen Seitenkanten{hn}", V(V(V(V(Body(), 0), 1), 2), 3));
                Add($"fa_t1_{ck}{hk}", $"Fase {Fr(c)} an einer Oberkante{hn}", T(Body(), 0));
                Add($"fa_t2_{ck}{hk}", $"Fase {Fr(c)} an zwei Oberkanten{hn}", T(T(Body(), 0), 1));
                Add($"fa_t4_{ck}{hk}", $"Fase {Fr(c)} an allen Oberkanten{hn}", T(T(T(T(Body(), 0), 1), 2), 3));
                var all = T(T(T(T(V(V(V(V(Body(), 0), 1), 2), 3), 0), 1), 2), 3);
                Add($"fa_a_{ck}{hk}", $"Bossenquader, Fase {Fr(c)}{hn}", all);
            }
        Cat("Rund", "Halb- und Viertelrund");
        foreach (var h in new[] { 1f, 0.75f, 0.5f, 0.25f })
        {
            string hn = h < 1 ? $", Höhe {Fr(h)}" : "";
            float r = 0.125f;
            Add($"gr1_{K(r)}_{K(h)}", $"Block, eine Kante gerundet {Fr(r)}{hn}", Prism(0, h, Arc(1 - r, 1 - r, r, 0, 90, 4, false).Concat(new[] { new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0) }).ToArray()));
            Add($"gr4_{K(r)}_{K(h)}", $"Block, alle Kanten gerundet {Fr(r)}{hn}", Prism(0, h, Arc(1 - r, 1 - r, r, 0, 90, 4, false).Concat(Arc(r, 1 - r, r, 90, 180, 4, false)).Concat(Arc(r, r, r, 180, 270, 4, false)).Concat(Arc(1 - r, r, r, 270, 360, 4, false)).ToArray()));
        }
    }

    // ---- Zaun-Ergänzungen: Ecken, Enden, Spitzgitter, Mauer mit Aufsatz, Dachfenster

    private static void ZaunExtras()
    {
        Cat("Zäune und Gitter", "Lattenzäune");
        foreach (var h in new[] { 0.5f, 1f })
        {
            var parts = new List<BlockPoly>();
            for (int i = 0; i < 3; i++) { float x0 = 0.1f + i * 0.3f; parts.Add(Bx(x0, 0, 0.9f, x0 + 0.15f, h, 1)); parts.Add(Bx(0.9f, 0, x0, 1, h, x0 + 0.15f)); }
            parts.Add(Bx(0, h * 0.75f, 0.86f, 0.9f, h * 0.75f + 0.06f, 0.9f)); parts.Add(Bx(0.86f, h * 0.75f, 0, 0.9f, h * 0.75f + 0.06f, 0.86f));
            Add($"lze_{K(h)}", "Lattenzaun Ecke" + (h < 1 ? ", halbhoch" : ""), parts.ToArray());
            Add($"lzp_{K(h)}", "Zaunpfosten" + (h < 1 ? ", halbhoch" : ""), Bx(0.42f, 0, 0.42f, 0.58f, MathF.Min(1, h + 0.1f), 0.58f));
        }
        Cat("Zäune und Gitter", "Gitter");
        foreach (var (z0, z1, wk, wn) in new[] { (0.45f, 0.55f, "m", ", mittig"), (0.9f, 1f, "r", ", am Rand") })
            foreach (int n in new[] { 5, 8 })
            {
                var parts = new List<BlockPoly> { Bx(0, 0.1f, z0, 1, 0.15f, z1), Bx(0, 0.75f, z0, 1, 0.8f, z1) };
                float zm = (z0 + z1) / 2;
                for (int i = 0; i < n; i++) { float x = (i + 0.5f) / n; parts.Add(Bx(x - 0.015f, 0, zm - 0.015f, x + 0.015f, 0.95f, zm + 0.015f)?.Clip(new Vector3(1, 0.3f, 0), x + 0.3f - 0.0f)?.Clip(new Vector3(-1, 0.3f, 0), -x + 0.3f)); }
                Add($"gsp_{n}_{wk}", $"Spitzgitter {n} Stäbe{wn}", parts.Where(p => p != null).ToArray());
                Add($"mgz_{n}_{wk}", $"Mauer mit Gitteraufsatz {n} Stäbe{wn}", parts.Where(p => p != null).Select(p => p.Map(v => new Vector3(v.X, 0.5f + v.Y * 0.5f, v.Z), false)).Prepend(Bx(0, 0, z0 - 0.05f < 0 ? 0 : z0 - 0.05f, 1, 0.5f, MathF.Min(1, z1 + 0.05f))).ToArray());
            }
        foreach (var (z0, z1, wk, wn) in new[] { (0.45f, 0.55f, "m", ", mittig"), (0.9f, 1f, "r", ", am Rand") })
        {
            float zm = (z0 + z1) / 2;
            Add($"std_{wk}", $"Mauer mit Stacheldraht{wn}", Bx(0, 0, MathF.Max(0, z0 - 0.1f), 1, 0.7f, MathF.Min(1, z1 + 0.05f)), Bx(0.05f, 0.7f, zm - 0.02f, 0.09f, 1, zm + 0.02f), Bx(0.91f, 0.7f, zm - 0.02f, 0.95f, 1, zm + 0.02f),
                Bx(0, 0.78f, zm - 0.01f, 1, 0.8f, zm + 0.01f), Bx(0, 0.86f, zm - 0.01f, 1, 0.88f, zm + 0.01f), Bx(0, 0.94f, zm - 0.01f, 1, 0.96f, zm + 0.01f));
            Add($"tor_{wk}", $"Torpfosten mit Bogen{wn}", Bx(0, 0, z0, 0.15f, 1, z1), Bx(0.85f, 0, z0, 1, 1, z1), Bx(0.15f, 0.85f, z0, 0.85f, 0.92f, z1));
        }
        Cat("Dach", "Dachfenster");
        foreach (var y0 in Lv) foreach (var y1 in Lv)
        {
            if (y1 <= y0) continue;
            float t = 0.125f, k = y1 - y0;
            var plate = Ramp(y0, y1)?.Clip(new Vector3(0, -1, k), -(y0 - t * MathF.Sqrt(1 + k * k)));
            if (plate == null) continue;
            var parts = new[] { plate.Clip(0, 0, 1, 0.25f), plate.Clip(0, 0, -1, -0.75f), plate.Clip(0, 0, -1, -0.25f)?.Clip(0, 0, 1, 0.75f)?.Clip(1, 0, 0, 0.25f), plate.Clip(0, 0, -1, -0.25f)?.Clip(0, 0, 1, 0.75f)?.Clip(-1, 0, 0, -0.75f) };
            Add($"dfe_{K(y0)}_{K(y1)}", $"Dachplatte mit Dachfenster {Deg(k, 1)}°" + (y0 > 0 ? $", Fuß {Fr(y0)}" : "") + (y1 < 1 ? $", Kopf {Fr(y1)}" : ""), parts.Where(p => p != null).ToArray());
        }
        Cat("Bau", "Straße");
        foreach (var r in new[] { 1f, 1.4f })
        {
            // Bordstein im Viertelkreis um die Zellecke (0, 0), Radius r (Teil in dieser Zelle)
            var parts = new List<BlockPoly>();
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a0 = 90f * i / n * MathF.PI / 180, a1 = 90f * (i + 1) / n * MathF.PI / 180;
                var q = new[] { new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * (r - 0.2f), new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * r, new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * r, new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * (r - 0.2f) };
                var pp = ClipCell(Prism(0, 0.3f, q));
                if (pp != null && pp.Volume() > 1e-4f) parts.Add(pp);
            }
            Add($"bs_k_{(int)(r * 10)}", $"Bordstein Kurve {r:0.#} m", parts.ToArray());
        }
    }

    // ---- Ruinen-Ergänzungen: zerbrochene Treppen und Dachplatten mit Loch

    private static void RuinenExtras()
    {
        Cat("Ruinen", "Zerbrochene Treppen");
        uint h = 0x85EBCA6Bu;
        float Rnd() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xFFFF) / 65535f; }
        for (int v = 1; v <= 8; v++)
        {
            var parts = new List<BlockPoly>();
            for (int i = 0; i < 4; i++)
            {
                if (Rnd() < 0.3f) continue;
                var p = Bx(0, 0, i / 4f, 1, (i + 1) / 4f, (i + 1) / 4f);
                p = p?.Clip(new Vector3(Rnd() - 0.5f, 0.3f, Rnd() - 0.5f).Normalized(), 0.6f + Rnd() * 0.3f);
                if (p != null) parts.Add(p);
            }
            if (parts.Count > 0) Add($"ru_t_{v}", $"Zerbrochene Treppe {v}", parts.ToArray());
        }
        Cat("Ruinen", "Eingebrochene Dächer");
        for (int v = 1; v <= 8; v++)
        {
            float y0 = (v % 2) * 0.5f, y1 = y0 + 0.5f, t = 0.125f, k = y1 - y0;
            var plate = Ramp(y0, y1)?.Clip(new Vector3(0, -1, k), -(y0 - t * MathF.Sqrt(1 + k * k)));
            float hx = 0.2f + Rnd() * 0.5f, hz = 0.2f + Rnd() * 0.5f, hw = 0.2f + Rnd() * 0.25f;
            var parts = new[] { plate?.Clip(0, 0, 1, hz), plate?.Clip(0, 0, -1, -(hz + hw)), plate?.Clip(0, 0, -1, -hz)?.Clip(0, 0, 1, hz + hw)?.Clip(1, 0, 0, hx), plate?.Clip(0, 0, -1, -hz)?.Clip(0, 0, 1, hz + hw)?.Clip(-1, 0, 0, -(hx + hw)) };
            Add($"ru_d_{v}", $"Eingebrochene Dachplatte {v}", parts.Where(p => p != null && p.Volume() > 1e-4f).ToArray());
        }
    }
    // ---- Ergänzungen: seitliche Öffnungen für Doppelfenster, Pilaster, Zaunarten, Rinnen, Kugelecken, Säulenreste

    private static void Ergaenzungen()
    {
        var walls = new[] { (0.375f, 0.625f, "m", ", mittig"), (0.75f, 1f, "r", ", am Rand"), (0.25f, 0.75f, "d", ", dicke Wand") };
        Cat("Fenster und Türen", "Seitliche Öffnungen");
        foreach (var (z0, z1, wk, wn) in walls)
        {
            foreach (var w in new[] { 0.5f, 0.75f })
                foreach (var (sl, t) in new[] { (0.25f, 0.75f), (0.25f, 0.875f), (0.5f, 0.875f), (0.375f, 0.875f), (0.125f, 0.875f), (0.5f, 1f), (0.25f, 1f) })
                    Add($"fs_{K(w)}_{K(sl)}_{K(t)}_{wk}", $"Fensteröffnung {Fr(w)} seitlich, Brüstung {Fr(sl)}" + (t < 1 ? $", Sturz ab {Fr(t)}" : ", oben offen") + wn,
                        Bx(0, 0, z0, 1, sl, z1), Bx(0, t, z0, 1, 1, z1), Bx(w, sl, z0, 1, t, z1));
            foreach (var w in new[] { 0.5f, 0.75f, 0.875f })
                foreach (var t in new[] { 0.875f, 1f })
                    Add($"ts_{K(w)}_{K(t)}_{wk}", $"Türöffnung {Fr(w)} seitlich" + (t < 1 ? $", Sturz ab {Fr(t)}" : ", oben offen") + wn, Bx(0, t, z0, 1, 1, z1), Bx(w, 0, z0, 1, t, z1));
        }
        Cat("Säulen und Träger", "Pilaster");
        foreach (var w in new[] { 0.25f, 0.5f })
        {
            float a = 0.5f - w / 2, b = 0.5f + w / 2, d = w / 2;
            Add($"pil_e_{K(w)}", $"Pilaster {Fr(w)}", Bx(a, 0, 1 - d, b, 1, 1));
            Add($"pil_ek_{K(w)}", $"Pilaster {Fr(w)} mit Fuß und Kopf", Bx(a, 0.15f, 1 - d, b, 0.85f, 1), Bx(a - 0.05f, 0, 1 - d - 0.05f, b + 0.05f, 0.15f, 1), Bx(a - 0.05f, 0.85f, 1 - d - 0.05f, b + 0.05f, 1, 1));
            Add($"pil_r_{K(w)}", $"Halbsäule Ø {Fr(w)}", Cyl(0.5f, 1, w / 2, 0, 1, 180, 360));
            Add($"pil_rk_{K(w)}", $"Halbsäule Ø {Fr(w)} mit Fuß und Kopf", Cyl(0.5f, 1, w / 2, 0.15f, 0.85f, 180, 360), Bx(a - 0.05f, 0, 1 - d - 0.05f, b + 0.05f, 0.15f, 1), Bx(a - 0.05f, 0.85f, 1 - d - 0.05f, b + 0.05f, 1, 1));
        }
        Cat("Zäune und Gitter", "Holzzäune");
        foreach (var (z0, z1, wk, wn) in new[] { (0.45f, 0.55f, "m", ", mittig"), (0.9f, 1f, "r", ", am Rand") })
            foreach (var h in new[] { 0.5f, 1f })
            {
                Add($"btz_{K(h)}_{wk}", "Bretterzaun" + (h < 1 ? ", halbhoch" : "") + wn, Enumerable.Range(0, 8).Select(i => Bx(i / 8f + 0.005f, 0, z0, (i + 1) / 8f - 0.005f, h, z1)).ToArray());
                float zm = (z0 + z1) / 2, s2 = 0.7071f;
                var lath1 = Bx(0, 0, zm - 0.02f, 1, h, zm)?.Clip(new Vector3(-s2 * h, s2, 0), 0.03f)?.Clip(new Vector3(s2 * h, -s2, 0), 0.03f);
                var lath2 = Bx(0, 0, zm, 1, h, zm + 0.02f)?.Clip(new Vector3(s2 * h, s2, 0), s2 * h + 0.03f)?.Clip(new Vector3(-s2 * h, -s2, 0), -(s2 * h) + 0.03f);
                Add($"jgz_{K(h)}_{wk}", "Jägerzaun" + (h < 1 ? ", halbhoch" : "") + wn, lath1, lath2, Bx(0, h * 0.85f, zm - 0.04f, 1, h * 0.85f + 0.05f, zm - 0.02f));
                Add($"pal_{K(h)}_{wk}", "Palisade" + (h < 1 ? ", halbhoch" : "") + wn, Enumerable.Range(0, 4).Select(i => Cyl((i + 0.5f) / 4f, zm, 0.12f, 0, h)).ToArray());
            }
        Cat("Rund", "Rinnen und Kugelecken");
        foreach (var (ro, k) in new[] { (0.5f, "g"), (0.25f, "k") })
        {
            var parts = new List<BlockPoly>();
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a0 = MathF.PI + MathF.PI * i / n, a1 = MathF.PI + MathF.PI * (i + 1) / n, ri = ro - 0.06f;
                var c = new Vector2(0.5f, ro);
                var q = new[] { c + ri * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + ro * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), c + ro * new Vector2(MathF.Cos(a1), MathF.Sin(a1)), c + ri * new Vector2(MathF.Cos(a1), MathF.Sin(a1)) };
                var pr = WallPrism(0, 1, q);
                if (pr != null) parts.Add(pr.Map(v => new Vector3(v.Z, v.Y, v.X), true));
            }
            Add($"rin_{k}", $"Halbrundrinne {(k == "g" ? "groß" : "klein")}", parts.Where(p => p != null).ToArray());
        }
        foreach (var r in new[] { 0.5f, 1f })
            Add($"kac_{K(r)}", $"Kugelachtel {Fr(r)}", Ball(Vector3.Zero, r, 8, 16));
        foreach (var r in new[] { 0.25f, 0.5f })
        {
            var c = new Vector3(1 - r, 1 - r, 1 - r);
            var p = BlockPoly.Cell();
            for (int i = 0; i <= 4; i++) for (int j = 0; j <= 4; j++)
            {
                float th = MathF.PI / 2 * i / 4, ph = MathF.PI / 2 * j / 4;
                var n = new Vector3(MathF.Cos(th) * MathF.Cos(ph), MathF.Sin(th), MathF.Cos(th) * MathF.Sin(ph));
                p = p?.Clip(n, n.Dot(c) + r);
            }
            Add($"kec_{K(r)}", $"Block, Ecke rund {Fr(r)}", p);
        }
        Cat("Ruinen", "Säulenreste");
        uint hh = 0x27D4EB2Fu;
        float Rnd() { hh ^= hh << 13; hh ^= hh >> 17; hh ^= hh << 5; return (hh & 0xFFFF) / 65535f; }
        for (int v = 1; v <= 6; v++)
        {
            var n = new Vector3(Rnd() - 0.5f, 1, Rnd() - 0.5f).Normalized();
            float top = 0.3f + Rnd() * 0.5f;
            var col = v % 2 == 0 ? Cyl(0.5f, 0.5f, 0.25f, 0, 1) : Bx(0.25f, 0, 0.25f, 0.75f, 1, 0.75f);
            Add($"ru_s{v}", $"Säulenrest {v}", col?.Clip(n, n.Dot(new Vector3(0.5f, top, 0.5f))));
        }
        Cat("Dach", "Firste");
        Add("fz_r", "Firstziegel rund", Cyl(0.5f, 0.5f, 0.12f, 0, 1)?.Map(v => new Vector3(v.Y, v.Z - 0.5f + 0.0f, v.X), true)?.Clip(0, -1, 0, 0));
        Add("tf_s", "Traufe mit Sparrenköpfen", Bx(0, 0.88f, 0, 1, 1, 1), Bx(0.1f, 0.75f, 0, 0.2f, 0.88f, 1), Bx(0.6f, 0.75f, 0, 0.7f, 0.88f, 1));
        Cat("Treppen und Stege", "Laufstege");
        Add("ls_d", "Laufsteg diagonal", Prism(0, 0.0625f, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(1, 0.5f), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0.5f)));
        Add("ls_t", "Laufsteg T-Stück", Bx(0, 0, 0.25f, 1, 0.0625f, 0.75f), Bx(0.25f, 0, 0.75f, 0.75f, 0.0625f, 1));
        Add("ls_x", "Laufsteg Kreuzung", Bx(0, 0, 0.25f, 1, 0.0625f, 0.75f), Bx(0.25f, 0, 0.75f, 0.75f, 0.0625f, 1), Bx(0.25f, 0, 0, 0.75f, 0.0625f, 0.25f));
        Add("ls_s", "Laufsteg schmal", Bx(0.25f, 0, 0, 0.75f, 0.0625f, 1));
        Add("ls_se", "Laufsteg schmal, Ecke", Bx(0.25f, 0, 0.25f, 0.75f, 0.0625f, 1), Bx(0.75f, 0, 0.25f, 1, 0.0625f, 0.75f));
    }
}
