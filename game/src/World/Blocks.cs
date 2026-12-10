using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Blockkatalog (Board M2-27/M2-27b, Master v18 04d): Formen im 1-m-Raster. Jede Form besteht aus konvexen Teilen
/// (<see cref="BlockPoly"/>: Kästen oder beschnittene Kästen); daraus entstehen Netz, Kollision nach Form (nicht Würfel)
/// und das Distanzfeld der Krater. Lokale Zelle: x, y, z in [0, 1].
///
/// Lage einer Form (rot): Bit 0–1 Drehung um die Hochachse (90°-Schritte, wie bisher), Bit 2–4 Ausrichtung der
/// Oberseite (0 oben, 1 kopfüber, 2–5 seitlich), Bit 5 gespiegelt. Damit gibt es 24 Lagen und gespiegelt 48.
///
/// Kennungen 0–13 sind die ersten Formen (Spielstände, Gegenstände bau_&lt;mat&gt;_&lt;form&gt;). Alle weiteren Formen
/// entstehen aus Formfamilien (<see cref="BlockFamilies"/>), werden mit Formbausätzen gesetzt und im Spielstand
/// zusätzlich über ihren Schlüssel gefunden, damit neue Familien alte Stände nicht verschieben.
/// </summary>
public static class Blocks
{
    public sealed class Def
    {
        public int Id;
        public string Key, Name, Cat, Group;
        public BlockPoly[] Parts;
        public float Volume;
        /// <summary>Formbausätze (je ¼ Würfel) zum Setzen.</summary>
        public int Units;
        public bool Legacy;
        /// <summary>Dünnstes Teil (m). Unter 10 cm keine Krater (Gitter des Distanzfelds zu grob), nur Schadensfarbe im Shader.</summary>
        public float MinThick;
        /// <summary>Beiteile (Rinne, Fallrohr): Teile ab diesem Index haben festen Baustoff <see cref="TrimMat"/>, unabhängig vom Baustoff des Blocks. 0 = keine.</summary>
        public int TrimFrom;
    }
    /// <summary>Baustoff der Beiteile (Blech: Rinnen, Rohre, Schellen).</summary>
    public const BMat TrimMat = BMat.Blech;

    /// <summary>Kategorien des Formenmenüs, in dieser Reihenfolge.</summary>
    public static readonly string[] Categories =
    {
        "Würfel", "Platten und Wände", "Rampen und Keile", "Rund", "Säulen und Träger", "Treppen und Stege", "Dach", "Zierleisten",
        "Fenster und Türen", "Zäune und Gitter", "Bau", "Ruinen",
    };

    /// <summary>Erste Formen mit eigenen Gegenständen (BShape 0–13). 12/13 für Kamin (M2-29) vorgehalten.</summary>
    public const int LegacyCount = 14;

    public static readonly List<Def> All;
    public static readonly BlockPoly[][] Shapes;
    public static readonly float[] Share;
    public static readonly string[] Keys, Names;
    private static readonly Dictionary<string, int> _byKey = new();
    /// <summary>Beim Aufbau wegen gleicher Form verworfene Schlüssel (nur Statistik/Test).</summary>
    public static int Duplicates;
    /// <summary>Gleiche Außenform wie eine frühere Form, nur anders in Teile zerlegt (SameOutlineTest, Belegung 48³ über 48 Lagen, Bau-QS 6.12.).
    /// Schlüssel bleiben reserviert, damit Spielstände nicht auf andere Formen zeigen.</summary>
    private static readonly HashSet<string> SameOutline = new() { "o_53", "o_87", "o_118", "o_215", "o_246", "ls_g", "fi_4", "dp_7_8_1", "dp_7_8_1_h", "dp_7_8_1_hm", "fb_m", "fo_6_2_6_m", "fo_6_2_6_r", "fo_6_2_6_d", "rt_13_1_m", "rt_13_2_m", "rt_13_1_r", "rt_13_2_r", "rt_13_1_d", "rt_13_2_d", "bstl_2_6_m", "bstl_2_6_r", "bstl_2_6_d", "bw_s", "bw_h", "wv_wbd_8_2", "wv_wb_4_8", "wv_wbd_4_2", "wv_wb_2_8", "wv_wb_2_4", "wv_wbd_2_2", "wv_k_2", "fs_4_2_6_m", "fs_4_1_7_m", "fs_6_1_7_m", "fs_6_4_8_m", "fs_4_2_6_r", "fs_4_1_7_r", "fs_6_1_7_r", "fs_6_4_8_r", "fs_4_2_6_d", "fs_4_1_7_d", "fs_6_1_7_d", "fs_6_4_8_d" };

    private static BlockPoly B(float x0, float y0, float z0, float x1, float y1, float z1) => BlockPoly.Box(x0, y0, z0, x1, y1, z1);
    /// <summary>Alter Keil: Grundfläche min..max, steigt nach +z bis max.y (back: nach −z).</summary>
    private static BlockPoly W(Vector3 mn, Vector3 mx, bool back = false)
    {
        var p = BlockPoly.Box(mn, mx);
        float h = mx.Y - mn.Y, d = mx.Z - mn.Z;
        return back ? p.Clip(new Vector3(0, d, h), mn.Y * d + h * mx.Z) : p.Clip(new Vector3(0, d, -h), mn.Y * d - h * mn.Z);
    }

    /// <summary>Kaltstart des Katalogs (statischer Konstruktor inkl. Dubletten-Abgleich) in ms.</summary>
    public static readonly long BuildMs;

    static Blocks()
    {
        var swBuild = System.Diagnostics.Stopwatch.StartNew();
        All = new List<Def>();
        void L(string key, string name, string cat, float share, params BlockPoly[] parts) => All.Add(new Def { Key = key, Name = name, Cat = cat, Group = name, Parts = parts, Legacy = true, Volume = share });
        L("block", "Block", "Würfel", 1f, B(0, 0, 0, 1, 1, 1));
        L("boden", "Boden/Decke", "Platten und Wände", 0.5f, B(0, 0, 0, 1, 0.2f, 1));
        L("wand", "Wand", "Platten und Wände", 0.5f, B(0, 0, 0.4f, 1, 1, 0.6f));
        L("halb", "Halbblock", "Würfel", 0.5f, B(0, 0, 0, 1, 0.5f, 1));
        L("treppe", "Treppe", "Treppen und Stege", 0.75f, B(0, 0, 0, 1, 1 / 3f, 1), B(0, 1 / 3f, 1 / 3f, 1, 2 / 3f, 1), B(0, 2 / 3f, 2 / 3f, 1, 1, 1));
        L("schraege", "Schräge", "Rampen und Keile", 0.5f, W(Vector3.Zero, Vector3.One));
        L("fenster", "Fensterrahmen", "Fenster und Türen", 0.6f, B(0, 0, 0.4f, 1, 0.3f, 0.6f), B(0, 0.85f, 0.4f, 1, 1, 0.6f), B(0, 0.3f, 0.4f, 0.15f, 0.85f, 0.6f), B(0.85f, 0.3f, 0.4f, 1, 0.85f, 0.6f));
        L("balken", "Balken", "Säulen und Träger", 0.25f, B(0, 0.75f, 0.375f, 1, 1, 0.625f));
        L("saeule", "Säule", "Säulen und Träger", 0.25f, B(0.35f, 0, 0.35f, 0.65f, 1, 0.65f));
        L("gelaender", "Geländer", "Zäune und Gitter", 0.25f, B(0, 0.85f, 0.45f, 1, 0.95f, 0.55f), B(0.45f, 0, 0.45f, 0.55f, 0.85f, 0.55f));
        // Türrahmen (Maßstab-Wächter M-04, docs/MASSSTAB.md): stapelbares Rahmenteil ohne Sturz, lichte Breite 0,80 m.
        // Tür = 2 Zellen: unten „tuer“, oben „tuer_sturz“ (Sturz ab ⅞) → lichte Höhe 1,875 m.
        L("tuer", "Türrahmen (unten, ohne Sturz)", "Fenster und Türen", 0.45f, B(0, 0, 0.4f, 0.1f, 1, 0.6f), B(0.9f, 0, 0.4f, 1, 1, 0.6f));
        L("first", "Dachfirst", "Dach", 0.5f, W(new Vector3(0, 0, 0), new Vector3(1, 0.5f, 0.5f)), W(new Vector3(0, 0, 0.5f), new Vector3(1, 0.5f, 1), true));
        // Kamin (Board M2-29, World/Fireplace.cs): gleiche Teile wie im Kamin-Zweig, damit beide zusammenpassen
        L("kaminoeffnung", "Kaminöffnung", "Bau", 0.6f, B(0, 0, 0, 1, 0.1f, 1), B(0, 0.1f, 0.8f, 1, 1, 1), B(0, 0.1f, 0, 0.18f, 1, 0.8f), B(0.82f, 0.1f, 0, 1, 1, 0.8f), B(0.18f, 0.75f, 0, 0.82f, 1, 0.25f));
        L("schornstein", "Schornstein", "Bau", 0.55f, B(0, 0, 0, 1, 1, 0.15f), B(0, 0, 0.85f, 1, 1, 1), B(0, 0, 0.15f, 0.15f, 1, 0.85f), B(0.85f, 0, 0.15f, 1, 1, 0.85f));

        // Dubletten: erst ein lageunabhängiger Kurzwert (Abstände zur Zellmitte), nur bei Gleichstand die volle Signatur über 48 Lagen
        var buckets = new Dictionary<long, List<(BlockPoly[] parts, string sig)>>();
        bool Seen(BlockPoly[] parts)
        {
            long h = Invariant(parts);
            if (!buckets.TryGetValue(h, out var l)) { buckets[h] = new List<(BlockPoly[], string)> { (parts, null) }; return false; }
            string sig = Signature(parts);
            for (int i = 0; i < l.Count; i++)
            {
                var o = l[i];
                if (o.sig == null) { o.sig = Signature(o.parts); l[i] = o; }
                if (o.sig == sig) return true;
            }
            l.Add((parts, sig));
            return false;
        }
        foreach (var d in All) { Seen(d.Parts); _byKeyTmp.Add(d.Key); }
        foreach (var d in BlockFamilies.Build())
        {
            if (d.Parts == null || d.Parts.Length == 0 || d.Parts.Any(p => p == null)) continue;
            if (_byKeyTmp.Contains(d.Key)) throw new InvalidOperationException("Formschlüssel doppelt: " + d.Key);
            _byKeyTmp.Add(d.Key);
            if (Seen(d.Parts) || SameOutline.Contains(d.Key)) { Duplicates++; continue; }
            d.Volume = d.Parts.Sum(p => p.Volume());
            All.Add(d);
        }
        _byKeyTmp = null;
        for (int i = 0; i < All.Count; i++)
        {
            var d = All[i];
            d.Id = i;
            if (!d.Legacy) d.Volume = MathF.Min(1f, d.Volume);
            d.Units = Math.Clamp((int)MathF.Ceiling(d.Volume * 4f - 0.05f), 1, 4);
            d.Group ??= d.Name;
            d.MinThick = d.Parts.Min(Thickness);
            _byKey[d.Key] = i;
        }
        UniqueNames();
        Shapes = All.Select(d => d.Parts).ToArray();
        Share = All.Select(d => d.Legacy ? d.Volume : MathF.Max(0.05f, d.Volume)).ToArray();
        Keys = All.Select(d => d.Key).ToArray();
        Names = All.Select(d => d.Name).ToArray();
        BuildMs = swBuild.ElapsedMilliseconds;
    }
    private static HashSet<string> _byKeyTmp = new();

    /// <summary>Gleichnamige Formen (z. B. gleiche Maße, andere Lage in der Zelle) bekommen die Lage als Zusatz, damit jedes Feld im Formenmenü eindeutig heißt.
    /// Nur Achsen, in denen sich die Gruppe unterscheidet; bleibt dann noch Gleichheit, zählt „Variante n“.</summary>
    private static void UniqueNames()
    {
        static string Fr8(float v) { int e = (int)MathF.Round(v * 8); return e switch { 0 => "0", 8 => "1", 4 => "½", 2 => "¼", 6 => "¾", _ => $"{e}/8" }; }
        static string Pos(float lo, float hi, string a, string b)
        {
            if (lo < 0.01f && hi > 0.99f) return "";
            if (lo < 0.01f) return a;
            if (hi > 0.99f) return b;
            if (MathF.Abs(lo + hi - 1) < 0.01f) return "mittig";
            return "ab " + Fr8(lo);
        }
        foreach (var g in All.Where(d => !d.Legacy).GroupBy(d => d.Name).Where(g => g.Count() > 1).ToList())
        {
            var list = g.ToList();
            var desc = new List<string[]>();
            foreach (var d in list)
            {
                var mn = new Vector3(9, 9, 9); var mx = -mn;
                foreach (var p in d.Parts) { mn = mn.Min(p.Min); mx = mx.Max(p.Max); }
                desc.Add(new[] { Pos(mn.X, mx.X, "links", "rechts"), Pos(mn.Y, mx.Y, "unten", "oben"), Pos(mn.Z, mx.Z, "hinten", "vorn"),
                    d.Parts.Length > 1 ? $"{d.Parts.Length} Teile" : "" });
            }
            var axisName = new[] { "quer ", "Höhe ", "Tiefe ", "" };
            for (int i = 0; i < list.Count; i++)
            {
                var parts = new List<string>();
                for (int a = 0; a < 4; a++)
                    if (desc.Select(x => x[a]).Distinct().Count() > 1 && desc[i][a] != "") parts.Add(axisName[a] + desc[i][a]);
                if (parts.Count > 0) list[i].Name += " · " + string.Join(", ", parts);
            }
            var seen = new Dictionary<string, int>();
            foreach (var d in list)
            {
                int n = seen.GetValueOrDefault(d.Name) + 1; seen[d.Name] = n;
                if (n > 1 || list.Count(x => x.Name == d.Name) > 1) d.Name += $" · Variante {n}";
            }
        }
    }

    public static int Count => All.Count;
    /// <summary>Ungefährer Speicher der Formdaten (Punkte, Flächen, Objektköpfe) in Bytes.</summary>
    public static long MemoryBytes() => All.Sum(d => 96L + d.Parts.Sum(p => 64L + p.P.Length * 12L + p.F.Sum(f => 32L + f.Length * 4L)));
    /// <summary>Krater nach Zerstörungsstufe möglich (keine Drähte, Stäbe, dünnen Leisten, keine Kleinteile unter 0,12 m³: Krater sind für Blockgröße bemessen).</summary>
    public static bool CraterOk(int shape) => shape >= 0 && shape < All.Count && All[shape].MinThick >= 0.1f && All[shape].Volume >= 0.12f;
    private static float Thickness(BlockPoly p)
    {
        float t = float.MaxValue;
        for (int i = 0; i < p.F.Length; i++)
        {
            var n = p.Normal(i); float mn = float.MaxValue, mx = float.MinValue;
            foreach (var q in p.P) { float d = n.Dot(q); mn = MathF.Min(mn, d); mx = MathF.Max(mx, d); }
            t = MathF.Min(t, mx - mn);
        }
        return t;
    }
    public static int Find(string key) => key != null && _byKey.TryGetValue(key, out int i) ? i : -1;

    // ------------------------------------------------------------------ Lage

    /// <summary>Punkt der lokalen Zelle in die Lage rot bringen (um die Zellmitte).</summary>
    public static Vector3 Rotate(Vector3 p, int rot)
    {
        float x = p.X - 0.5f, y = p.Y - 0.5f, z = p.Z - 0.5f;
        if ((rot & 32) != 0) x = -x;
        switch ((rot >> 2) & 7)
        {
            case 1: y = -y; z = -z; break;                 // kopfüber
            case 2: (y, z) = (-z, y); break;               // Oberseite nach +z
            case 3: (y, z) = (z, -y); break;               // Oberseite nach −z
            case 4: (x, y) = (-y, x); break;               // Oberseite nach −x
            case 5: (x, y) = (y, -x); break;               // Oberseite nach +x
        }
        for (int k = 0; k < (rot & 3); k++) (x, z) = (-z, x);
        return new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
    }

    /// <summary>Richtung (ohne Verschiebung) in die Lage rot bringen.</summary>
    public static Vector3 RotateDir(Vector3 v, int rot) => Rotate(v + new Vector3(0.5f, 0.5f, 0.5f), rot) - new Vector3(0.5f, 0.5f, 0.5f);
    public static bool Mirrored(int rot) => (rot & 32) != 0;
    /// <summary>Alle gültigen Lagen (24 ohne, 48 mit Spiegeln).</summary>
    public static IEnumerable<int> Orientations(bool mirror = true)
    {
        for (int m = 0; m < (mirror ? 2 : 1); m++) for (int up = 0; up < 6; up++) for (int y = 0; y < 4; y++) yield return y | (up << 2) | (m << 5);
    }
    /// <summary>Nächste Lage beim Bauen: Taste Drehen = Hochachse, Kippen = Oberseite, Spiegeln = Bit 5.</summary>
    public static int NextYaw(int rot) => (rot & ~3) | ((rot + 1) & 3);
    public static int NextUp(int rot) => (rot & ~(7 << 2)) | (((((rot >> 2) & 7) + 1) % 6) << 2);
    public static int ToggleMirror(int rot) => rot ^ 32;

    // ------------------------------------------------------------------ Geometrie

    public static Vector3[] WorldPoints(BlockPoly p, Vector3 origin, int rot)
    {
        var r = new Vector3[p.P.Length];
        for (int i = 0; i < r.Length; i++) r[i] = origin + Rotate(p.P[i], rot);
        return r;
    }

    /// <summary>Welt-Ecken eines Kastenteils nach Drehung (bleibt achsparallel).</summary>
    public static (Vector3 min, Vector3 max) BoxWorld(BlockPoly p, Vector3 origin, int rot)
    {
        var a = Rotate(p.Min, rot); var b = Rotate(p.Max, rot);
        return (origin + a.Min(b), origin + a.Max(b));
    }

    /// <summary>Hülle aller Teile (für Hindernisse der Zombie-Wege).</summary>
    public static (Vector3 min, Vector3 max) Bounds(int shape, Vector3 origin, int rot)
    {
        var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); var mx = -mn;
        foreach (var p in Shapes[shape])
        {
            var (a, b) = BoxWorld(p, origin, rot);
            mn = mn.Min(a); mx = mx.Max(b);
        }
        return (mn, mx);
    }

    /// <summary>Netz einer Form in den Baukasten schreiben (geschlossene Körper, Flächen nach außen).</summary>
    public static void Mesh(MeshBuilder mb, int shape, Vector3 origin, int rot, Color col, int from = 0, int to = int.MaxValue)
    {
        bool mir = Mirrored(rot);
        var parts = Shapes[shape];
        for (int i = from; i < parts.Length && i < to; i++)
        {
            var p = parts[i];
            if (p.IsBox)
            {
                var (a, b) = BoxWorld(p, origin, rot);
                mb.Box((a + b) / 2, b - a, col, Basis.Identity);
                continue;
            }
            var w = WorldPoints(p, origin, rot);
            foreach (var f in p.F)
                for (int k = 1; k + 1 < f.Length; k++)
                {
                    if (!mir) mb.Tri(w[f[0]], w[f[k + 1]], w[f[k]], col, false);
                    else mb.Tri(w[f[0]], w[f[k]], w[f[k + 1]], col, false);
                }
        }
    }

    /// <summary>Dreiecke einer Form (für Zählung und Leistungsbudget).</summary>
    public static int Triangles(int shape) => Shapes[shape].Sum(p => p.IsBox ? 12 : p.F.Sum(f => f.Length - 2));

    /// <summary>Kollisionsformen nach Form (Kästen und konvexe Hüllen), je Teil eine.</summary>
    public static List<(Shape3D shape, Transform3D xf)> Collision(int shape, Vector3 origin, int rot)
    {
        var o = new List<(Shape3D, Transform3D)>();
        foreach (var p in Shapes[shape])
        {
            if (p.IsBox)
            {
                var (a, b) = BoxWorld(p, origin, rot);
                o.Add((new BoxShape3D { Size = b - a }, new Transform3D(Basis.Identity, (a + b) / 2)));
            }
            else o.Add((new ConvexPolygonShape3D { Points = WorldPoints(p, origin, rot) }, Transform3D.Identity));
        }
        return o;
    }

    /// <summary>Ebenen eines Teils in Weltlage (Normale nach außen, Abstand) für Distanzfelder.</summary>
    public static (Vector3 n, float d)[] Planes(BlockPoly p, Vector3 origin, int rot)
    {
        var w = WorldPoints(p, origin, rot);
        var r = new (Vector3, float)[p.F.Length];
        for (int i = 0; i < p.F.Length; i++)
        {
            var n = RotateDir(p.Normal(i), rot).Normalized();
            r[i] = (n, n.Dot(w[p.F[i][0]]));
        }
        return r;
    }

    /// <summary>Volumen der Form in m³ (für Ausbeute).</summary>
    public static float Volume(int shape) => All[shape].Volume;

    // ------------------------------------------------------------------ Gleiche Formen erkennen

    /// <summary>Kennzeichen einer Form unabhängig von Lage und Spiegelung (kleinste Punktliste über alle 48 Lagen).</summary>
    public static string Signature(BlockPoly[] parts)
    {
        long[] best = null;
        var buf = new List<long>();
        foreach (int rot in Orientations())
        {
            buf.Clear();
            foreach (var p in parts)
            {
                foreach (var q in p.P) buf.Add(Code(Rotate(q, rot), 0));
                // Flächenmitten unterscheiden Formen mit gleichen Ecken
                for (int i = 0; i < p.F.Length; i++)
                {
                    var c = Vector3.Zero; foreach (int k in p.F[i]) c += p.P[k]; c /= p.F[i].Length;
                    buf.Add(Code(Rotate(c, rot), 1));
                }
            }
            buf.Sort();
            if (best == null || Less(buf, best)) best = buf.ToArray();
        }
        return string.Join(",", best);
    }

    /// <summary>Lageunabhängiger Kurzwert: sortierte Abstände der Ecken und Flächenmitten zur Zellmitte.</summary>
    private static long Invariant(BlockPoly[] parts)
    {
        // exakt in Ganzzahlen (1/96-Raster um die Zellmitte), damit gedrehte Formen sicher denselben Wert bekommen
        var l = new List<long>();
        foreach (var p in parts)
        {
            var qi = new (int x, int y, int z)[p.P.Length];
            for (int i = 0; i < qi.Length; i++) qi[i] = ((int)MathF.Round(p.P[i].X * 96) - 48, (int)MathF.Round(p.P[i].Y * 96) - 48, (int)MathF.Round(p.P[i].Z * 96) - 48);
            foreach (var q in qi) l.Add(q.x * q.x + q.y * q.y + q.z * q.z);
            foreach (var f in p.F)
            {
                long sx = 0, sy = 0, sz = 0; foreach (int k in f) { sx += qi[k].x; sy += qi[k].y; sz += qi[k].z; }
                l.Add((1L << 40) | ((sx * sx + sy * sy + sz * sz) << 4) | (long)f.Length);
            }
        }
        l.Sort();
        long h = 1469598103934665603L;
        foreach (long x in l) { h ^= x; h *= 1099511628211L; }
        return h;
    }

    private static long Code(Vector3 r, int kind) => kind * 1000000000L + (long)MathF.Round(r.X * 96 + 200) * 1000000L + (long)MathF.Round(r.Y * 96 + 200) * 1000L + (long)MathF.Round(r.Z * 96 + 200);
    private static bool Less(List<long> a, long[] b)
    {
        if (a.Count != b.Length) return a.Count < b.Length;
        for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return a[i] < b[i];
        return false;
    }
}
