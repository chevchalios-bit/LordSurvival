using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Laufzeit-Wandbruch (Lord 15.12. 21:54-21:57, Master v19 Kap. 04d): Einzelstein-Wand mit beliebigen Löchern, deterministisch je Seed,
/// kumulativ durch Einschläge. Ein Bruchkörper (Ellipsoide mit Rauschen) bestimmt, welche Steine fehlen; ein Teil der Randsteine bricht schräg,
/// einige stehen verdreht vor, Fugen öffnen sich, Mörtel bleibt nur am stehenden Stein. Schutt entspricht dem fehlenden Volumen.
/// Läuft ohne Godot-Knoten (nur Vector3/MeshBuilder) und ist damit im Hintergrund-Task und im Test lauffähig.
/// Maße und Farben kommen aus assets/material_defs/ziegel.json (eine Definition für alle Erzeuger).
/// </summary>
public sealed class WandBruch
{
    public enum Art { Explosion, Schlag, Projektil }

    public sealed class Def
    {
        public float L = 0.24f, Hh = 0.071f, Tiefe = 0.115f, Fuge = 0.01f, Versatz = 0.125f, Dicke = 0.24f, Kernfuge = 0.01f, Fugentiefe = 0.01f, Lage = 1f / 12f;
        public Color[] Stein = { new(0.46f, 0.20f, 0.16f), new(0.52f, 0.24f, 0.17f), new(0.41f, 0.19f, 0.15f), new(0.57f, 0.28f, 0.20f), new(0.35f, 0.17f, 0.15f), new(0.49f, 0.26f, 0.20f) };
        public Color Moertel = new(0.66f, 0.63f, 0.57f), Innen = new(0.59f, 0.32f, 0.20f), Staub = new(0.44f, 0.39f, 0.36f);
        public float Randband = 0.16f, RandGebrochen = 0.32f, RandVerdreht = 0.28f, Verdrehung = 0.09f, VersatzMin = 0.005f, VersatzMax = 0.03f, RueckSkala = 0.78f, RissMin = 0.002f, RissMax = 0.005f, SchuttAnteil = 0.6f;
        public bool Durchschiessbar; public float Durchdringung;

        /// <summary>Liest res://assets/material_defs/&lt;name&gt;.json; fehlt die Datei, gelten die eingebauten Standardwerte (gleich der Datei).</summary>
        public static Def Laden(string name = "ziegel")
        {
            var d = new Def();
            try
            {
                string path = ProjectSettings.GlobalizePath("res://assets/material_defs/" + name + ".json");
                if (!System.IO.File.Exists(path)) return d;
                using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path));
                var r = doc.RootElement;
                float F(System.Text.Json.JsonElement e, string k, float dflt) => e.TryGetProperty(k, out var v) ? (float)v.GetDouble() : dflt;
                Color C(System.Text.Json.JsonElement a) => new(a[0].GetInt32() / 255f, a[1].GetInt32() / 255f, a[2].GetInt32() / 255f);
                if (r.TryGetProperty("stein", out var s)) { d.L = F(s, "laenge", d.L); d.Hh = F(s, "hoehe", d.Hh); d.Tiefe = F(s, "tiefe", d.Tiefe); }
                d.Fuge = F(r, "fuge", d.Fuge); d.Lage = F(r, "lage", d.Lage); d.Fugentiefe = F(r, "fugentiefe", d.Fugentiefe); d.Versatz = F(r, "versatz", d.Versatz); d.Dicke = F(r, "wand_dicke", d.Dicke); d.Kernfuge = F(r, "kernfuge", d.Kernfuge);
                if (r.TryGetProperty("farben", out var f))
                {
                    if (f.TryGetProperty("stein", out var st)) { var l = new List<Color>(); foreach (var c in st.EnumerateArray()) l.Add(C(c)); if (l.Count > 0) d.Stein = l.ToArray(); }
                    if (f.TryGetProperty("moertel", out var m)) d.Moertel = C(m);
                    if (f.TryGetProperty("bruch_innen", out var bi)) d.Innen = C(bi);
                    if (f.TryGetProperty("schutt_staub", out var sd)) d.Staub = C(sd);
                }
                if (r.TryGetProperty("bruch", out var b))
                {
                    d.Randband = F(b, "randband", d.Randband); d.RandGebrochen = F(b, "rand_gebrochen", d.RandGebrochen); d.RandVerdreht = F(b, "rand_verdreht", d.RandVerdreht);
                    d.Verdrehung = F(b, "verdrehung", d.Verdrehung); d.VersatzMin = F(b, "versatz_min", d.VersatzMin); d.VersatzMax = F(b, "versatz_max", d.VersatzMax);
                    d.RueckSkala = F(b, "rueckseite_skala", d.RueckSkala); d.RissMin = F(b, "riss_fuge_min", d.RissMin); d.RissMax = F(b, "riss_fuge_max", d.RissMax); d.SchuttAnteil = F(b, "schutt_anteil", d.SchuttAnteil);
                }
                if (r.TryGetProperty("durchschuss", out var ds)) { d.Durchschiessbar = ds.TryGetProperty("durchschiessbar", out var x) && x.GetBoolean(); d.Durchdringung = F(ds, "durchdringung_m", 0f); }
            }
            catch { }
            return d;
        }
    }

    /// <summary>Ein Bruchkörper: Ellipsoid mit Rauschen. Rück = Radiusfaktor der Rückseite (0 = Rückseite bleibt heil).</summary>
    public struct Cutter { public Vector3 C, R; public float Rueck; public Art A; public int Seite; }

    public readonly struct SchuttStueck { public readonly Vector3 Pos, Groesse; public readonly Basis Rot; public readonly Color Farbe; public readonly bool Vorn; public SchuttStueck(Vector3 p, Vector3 g, Basis r, Color c, bool v) { Pos = p; Groesse = g; Rot = r; Farbe = c; Vorn = v; } }

    public readonly struct Box { public readonly Vector3 Min, Max; public Box(Vector3 mn, Vector3 mx) { Min = mn; Max = mx; } public Vector3 Center => (Min + Max) * 0.5f; public Vector3 Size => Max - Min; }

    public sealed class Ergebnis
    {
        public MeshBuilder Mesh = new();
        public List<Box> Kollision = new();
        public int Entfernt, Gebrochen, Verdreht, SchuttStuecke, SchuttVorn, SchuttHinten, Dreiecke;
        /// <summary>Schuttstücke für die Physik-Schicht des Spiels (kurz als Jolt-Starrkörper fallen lassen, zur Ruhe gekommen zu statischem Streugut einfrieren).</summary>
        public List<SchuttStueck> Schutt = new();
        public float Millisekunden;
    }

    public readonly Def D; public readonly float W, H; public readonly int Seed;
    public readonly List<Cutter> Cutters = new();
    public int Hits;

    public WandBruch(Def d, float breite, float hoehe, int seed) { D = d; W = breite; H = hoehe; Seed = seed; }

    // ---------- Einschlag-Schnittstelle (Lord 15.12. 21:56) ----------
    /// <summary>Wirkt kumulativ: jeder Aufruf fügt einen Bruchkörper hinzu; Neuberechnung nur über <see cref="Bauen"/> (Hintergrund-Task).
    /// punkt im Wandraum (x Breite, y Höhe, z Dicke, +z vorn); richtung = Richtung, in die die Wirkung geht (vom Angreifer weg: Forward = Angreifer steht vorn);
    /// energie 0..10 (Schlag ≈ 1, Dynamit ≈ 5, Rakete ≈ 8). Schutt: ohne Durchbruch nur auf der Schlagseite, nach Durchbruch auch auf der Gegenseite (Lord 15.12. 21:59).</summary>
    public void Einschlag(Vector3 punkt, Vector3 richtung, float energie, Art art, int seed)
    {
        uint h = Hash((uint)Seed, (uint)seed, (uint)Hits++, 77u);
        float j = 0.85f + 0.3f * F(h);
        Vector3 c = punkt; int seite = richtung.Z <= 0f ? 1 : -1;
        switch (art)
        {
            case Art.Explosion:
            {
                float r = (0.40f + 0.15f * energie) * j;
                Cutters.Add(new Cutter { C = c, R = new Vector3(r, r * 0.92f, 0.9f), Rueck = 0.82f, A = art, Seite = seite });
                Cutters.Add(new Cutter { C = c + new Vector3((F(h >> 3) - 0.5f) * r, (F(h >> 7) - 0.5f) * r * 0.8f, 0), R = new Vector3(r * 0.6f, r * 0.55f, 0.9f), Rueck = 0.7f, A = art, Seite = seite });
                break;
            }
            case Art.Schlag:
            {
                float r = (0.16f + 0.05f * energie) * j;
                bool tief = Hits > 2 || energie > 2f;       // erste Schläge nur vorn, später durch die Wand
                Cutters.Add(new Cutter { C = c, R = new Vector3(r, r * 0.85f, tief ? 0.6f : 0.14f), Rueck = tief ? 0.75f : 0f, A = art, Seite = seite });
                break;
            }
            default:
            {
                float r = 0.05f + 0.012f * energie;           // Einschuss vorn klein, Rückseite platzt größer ab
                Cutters.Add(new Cutter { C = c, R = new Vector3(r, r, 0.9f), Rueck = 2.4f, A = art, Seite = seite });
                break;
            }
        }
    }

    // ---------- Erzeugung ----------
    public Ergebnis Bauen(bool nurSchaden = false, bool fern = false)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = new Ergebnis();
        int rows = (int)MathF.Ceiling(H / (D.Hh + D.Fuge));
        float pitchX = D.L + D.Fuge, pitchY = D.Lage;
        int cols = (int)MathF.Ceiling(W / pitchX) + 1;
        float zf0 = D.Kernfuge * 0.5f, zf1 = zf0 + D.Tiefe;                 // vorderer Läufer: z von zf0..zf1, hinterer gespiegelt
        var occupied = new List<(int row, int c0, int c1, float z0, float z1, float y0, float y1, float x0, float x1)>();
        var removedCells = new HashSet<(int, int)>();
        int removed = 0; float minR = 1f; foreach (var c in Cutters) minR = MathF.Min(minR, MathF.Min(c.R.X, c.R.Y));
        // Zellbelegung für Kollision: je Reihe und Spalte Front/Back vorhanden + tatsächliche Ausdehnung
        var remF = new int[Math.Max(1, Cutters.Count)]; var remB = new int[Math.Max(1, Cutters.Count)];
        var colFront = new Box?[rows, cols]; var colBack = new Box?[rows, cols];
        for (int r = 0; r < rows; r++)
        {
            float y0 = r * pitchY + D.Fuge * 0.5f, y1 = y0 + D.Hh;
            if (y1 > H + 0.0001f) y1 = H;
            float off = (r & 1) == 0 ? 0f : D.Versatz;
            for (int c = 0; c < cols; c++)
            {
                float x0 = c * pitchX - off + D.Fuge * 0.5f, x1 = x0 + D.L;
                if (x1 <= 0f || x0 >= W) continue;
                x0 = MathF.Max(x0, 0f); x1 = MathF.Min(x1, W);
                if (x1 - x0 < 0.02f) continue;
                for (int side = 0; side < 2; side++)
                {
                    float zA = side == 0 ? zf0 : -zf1, zB = side == 0 ? zf1 : -zf0;
                    var center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (zA + zB) * 0.5f);
                    float dn = CutDist(center, new Vector3(x0, y0, MathF.Min(zA, zB)), new Vector3(x1, y1, MathF.Max(zA, zB)), side, out float gap, out Vector3 awayDir, out int ci);
                    uint hb = Hash((uint)Seed, (uint)r, (uint)(c + 1000), (uint)side);
                    bool nearDamage = Cutters.Count > 0 && gap < D.Randband + 0.5f;
                    if (nurSchaden && !nearDamage) continue;
                    if (dn < 1f) { removed++; if (side == 0) { removedCells.Add((r, c)); remF[ci]++; } else remB[ci]++; continue; }
                    bool edge = gap < D.Randband;
                    var min = new Vector3(x0, y0, MathF.Min(zA, zB)); var max = new Vector3(x1, y1, MathF.Max(zA, zB));
                    var brick = Poly.FromBox(min, max);
                    var mortar = Poly.FromBox(new Vector3(MathF.Max(x0 - D.Fuge * 0.5f, 0f), MathF.Max(y0 - D.Fuge * 0.5f, 0f), side == 0 ? zf0 : -zf1 + D.Fugentiefe),
                                              new Vector3(MathF.Min(x1 + D.Fuge * 0.5f, W), MathF.Min(y1 + D.Fuge * 0.5f, H), side == 0 ? zf1 - D.Fugentiefe : -zf0));
                    Color col = Variation(D.Stein[(int)(hb % (uint)D.Stein.Length)], hb >> 8);
                    Basis rot = Basis.Identity; Vector3 shift = Vector3.Zero;
                    bool broken = false;
                    if (edge && F(hb >> 2) < D.RandGebrochen)
                    {
                        // schräger Bruch durch den Stein; behalten wird der Teil, der vom Loch wegzeigt (30-70 % der Länge)
                        var n = new Vector3(awayDir.X, awayDir.Y, 0f) * -1f;
                        float ang = (F(hb >> 5) - 0.5f) * 1.6f; n = new Vector3(n.X * MathF.Cos(ang) - n.Y * MathF.Sin(ang), n.X * MathF.Sin(ang) + n.Y * MathF.Cos(ang), (F(hb >> 9) - 0.5f) * 0.6f);
                        if (n.LengthSquared() < 1e-4f) n = Vector3.Right; n = n.Normalized();
                        float keep = 0.3f + 0.4f * F(hb >> 11);
                        float ext = MathF.Abs(n.X) * (x1 - x0) * 0.5f + MathF.Abs(n.Y) * (y1 - y0) * 0.5f + MathF.Abs(n.Z) * D.Tiefe * 0.5f;
                        float dd = n.Dot(center) + ext * (1f - 2f * keep);   // Fläche; Teil mit dot <= dd bleibt, Anteil = keep
                        brick.Clip(n, dd, true); mortar.Clip(n, dd, false);
                        broken = true; res.Gebrochen++;
                        if (brick.Faces.Count == 0) { removed++; continue; }
                    }
                    else if (edge && F(hb >> 4) < D.RandVerdreht)
                    {
                        float a = (F(hb >> 6) - 0.5f) * 2f * D.Verdrehung;
                        rot = new Basis(F(hb >> 13) < 0.5f ? Vector3.Up : Vector3.Right, a);
                        float push = D.VersatzMin + (D.VersatzMax - D.VersatzMin) * F(hb >> 15);
                        shift = new Vector3(0, 0, side == 0 ? push : -push); res.Verdreht++;
                    }
                    else if (gap < D.Randband * 2.5f && F(hb >> 17) < 0.14f)
                    {
                        // Treppenriss: Stein rückt 2-5 mm weg von der Mitte des Loches, die Fuge öffnet sich
                        float g = D.RissMin + (D.RissMax - D.RissMin) * F(hb >> 19);
                        shift = MathF.Abs(awayDir.X) > MathF.Abs(awayDir.Y) ? new Vector3(MathF.Sign(awayDir.X) * g, 0, 0) : new Vector3(0, MathF.Sign(awayDir.Y) * g, 0);
                    }
                    if (!fern)
                    {
                        brick.Emit(res.Mesh, col, D.Innen, rot, shift, center);
                        // Mörtelzelle (nur am stehenden Stein, 1 cm zurückgesetzt)
                        if (mortar.Faces.Count > 0) mortar.Emit(res.Mesh, D.Moertel, D.Moertel * 0.9f, rot, shift, center);
                    }
                    var bb = brick.Bounds();
                    var cell = new Box(bb.Min + shift, bb.Max + shift);
                    if (side == 0) colFront[r, c] = cell; else colBack[r, c] = cell;
                    _ = broken;
                }
            }
        }
        res.Entfernt = removed;
        // Kollision: je Reihe zusammenhängende Zellen (Front oder Back vorhanden) zu einem Quader über die volle Wanddicke verschmelzen.
        for (int r = 0; r < rows; r++)
        {
            int c = 0;
            while (c < cols)
            {
                if (colFront[r, c] == null && colBack[r, c] == null) { c++; continue; }
                var mn = new Vector3(float.MaxValue, float.MaxValue, -D.Dicke * 0.5f); var mx = new Vector3(float.MinValue, float.MinValue, D.Dicke * 0.5f);
                int c0 = c;
                while (c < cols && (colFront[r, c] != null || colBack[r, c] != null))
                {
                    foreach (var b in new[] { colFront[r, c], colBack[r, c] }) if (b != null) { mn.X = MathF.Min(mn.X, b.Value.Min.X); mn.Y = MathF.Min(mn.Y, b.Value.Min.Y); mx.X = MathF.Max(mx.X, b.Value.Max.X); mx.Y = MathF.Max(mx.Y, b.Value.Max.Y); }
                    c++;
                }
                // Fugenlücken zwischen Steinen werden überbrückt; Spalt entsteht nur, wo ein Stein fehlt
                if (mx.X - mn.X > 0.02f) res.Kollision.Add(new Box(new Vector3(mn.X, mn.Y - D.Fuge * 0.5f, mn.Z), new Vector3(mx.X, mx.Y + D.Fuge * 0.5f, mx.Z)));
                _ = c0;
            }
        }
        if (fern) { var fc = D.Stein[0]; foreach (var b in res.Kollision) res.Mesh.Box(b.Center, b.Size, fc); }
        else Schutt(res, remF, remB);
        res.Dreiecke = res.Mesh.Count / 3;
        res.Millisekunden = (float)sw.Elapsed.TotalMilliseconds;
        return res;
    }

    // ---------- Schutt ----------
    /// <summary>Schutt nach gelöstem Volumen und Einschlagart (Lord 15.12. 21:59): ohne Durchbruch nur auf der Schlagseite (Abplatzer, Splitter),
    /// nach Durchbruch fallen herausgedrückte Steine auf die Gegenseite, Explosionen streuen auf beide Seiten.</summary>
    private void Schutt(Ergebnis res, int[] remF, int[] remB)
    {
        for (int ci = 0; ci < Cutters.Count; ci++)
        {
            var c = Cutters[ci];
            int attackerRem = c.Seite > 0 ? remF[ci] : remB[ci], farRem = c.Seite > 0 ? remB[ci] : remF[ci];
            int total = Math.Min(260, (int)((attackerRem + farRem) * D.SchuttAnteil));
            if (total <= 0) continue;
            bool durch = farRem > 0;
            float farFrac = !durch ? 0f : c.A == Art.Explosion ? 0.6f : c.A == Art.Projektil ? 0.8f : 0.75f;
            for (int i = 0; i < total; i++)
            {
                uint h = Hash((uint)Seed, (uint)i, (uint)(9001 + ci), 5u);
                bool far = F(h >> 25) < farFrac;
                int sideSign = far ? -c.Seite : c.Seite;
                float sp = c.R.X * (c.A == Art.Explosion ? 1.5f : 1.1f) + 0.2f;
                float x = Math.Clamp(c.C.X + (F(h >> 3) - 0.5f) * 2f * sp, 0.1f, W - 0.1f);
                float dist = 0.10f + F(h >> 6) * F(h >> 9) * (c.A == Art.Explosion ? 1.9f : 1.1f);
                float z = sideSign * (D.Dicke * 0.5f + dist);
                float k = F(h >> 12), lx, ly = D.Hh, lz = D.Tiefe;
                if (!durch && c.A != Art.Explosion) { lx = k < 0.5f ? 0.08f : 0.13f; lz = 0.07f; }      // nur Abplatzer und Brocken
                else if (k < 0.30f) lx = D.L; else if (k < 0.62f) lx = D.L * 0.5f; else if (k < 0.85f) { lx = 0.11f; lz = 0.08f; } else { lx = 0.06f; ly = 0.04f; lz = 0.05f; }
                int lagen = dist < 0.4f ? 3 : dist < 0.8f ? 2 : 1;
                float y = ly * 0.5f + (int)(F(h >> 15) * lagen) * ly * 0.8f;
                var rot = new Basis(Vector3.Up, F(h >> 18) * MathF.Tau) * new Basis(Vector3.Right, (F(h >> 21) - 0.5f) * 0.5f);
                Color col = Variation(D.Stein[(int)((h >> 4) % (uint)D.Stein.Length)], h >> 10) * 0.92f;
                var pos = new Vector3(x, MathF.Max(y, 0.03f), z); var size = new Vector3(lx, ly, lz);
                res.Schutt.Add(new SchuttStueck(pos, size, rot, col, sideSign > 0));
                res.Mesh.Box(pos, size, col, rot);
                if (sideSign > 0) res.SchuttVorn++; else res.SchuttHinten++;
                res.SchuttStuecke++;
                if (i % 2 == 0)
                {   // Mörtelbrocken
                    float m = 0.03f + 0.05f * F(h >> 24);
                    var mp = new Vector3(x + (F(h >> 2) - 0.5f) * 0.3f, m * 0.5f, z + (F(h >> 5) - 0.5f) * 0.3f);
                    res.Mesh.Box(mp, new Vector3(m, m * 0.7f, m), D.Moertel * (0.8f + 0.2f * F(h >> 8)), new Basis(Vector3.Up, F(h >> 11) * MathF.Tau));
                    if (sideSign > 0) res.SchuttVorn++; else res.SchuttHinten++;
                    res.SchuttStuecke++;
                }
            }
        }
    }

    // ---------- Hilfen ----------
    /// <summary>Normierter Abstand zur Bruchform (&lt;1 = innen). gap = Abstand zur Fläche in Metern, awayDir = Richtung weg vom Lochzentrum (x,y).</summary>
    private float CutDist(Vector3 p0, Vector3 bmin, Vector3 bmax, int side, out float gap, out Vector3 awayDir, out int idx)
    {
        gap = 99f; awayDir = Vector3.Right; float best = 99f; idx = 0;
        for (int ci = 0; ci < Cutters.Count; ci++)
        {
            var c = Cutters[ci];
            // winzige Bruchkörper (Einschuss): der Stein, der den Mittelpunkt trifft, bricht heraus (Auflösung = Stein)
            Vector3 p = MathF.Min(c.R.X, c.R.Y) < 0.2f ? new Vector3(Math.Clamp(c.C.X, MathF.Min(bmin.X, bmax.X), bmax.X), Math.Clamp(c.C.Y, MathF.Min(bmin.Y, bmax.Y), bmax.Y), p0.Z) : p0;
            float k = side == 0 ? 1f : c.Rueck;
            if (k <= 0f) continue;
            var rr = new Vector3(c.R.X * k, c.R.Y * k, c.R.Z);
            var d = p - c.C;
            float nz = 1f + 0.30f * (Noise(p * 3.1f + new Vector3(Seed % 97, 0, 0)) - 0.5f) + 0.12f * (Noise(p * 9.3f) - 0.5f);
            var q = new Vector3(d.X / (rr.X * nz), d.Y / (rr.Y * nz), d.Z / rr.Z);
            float len = q.Length();
            if (len < best)
            {
                best = len; idx = ci;
                gap = (len - 1f) * MathF.Min(rr.X, rr.Y) * nz;
                awayDir = new Vector3(d.X, d.Y, 0f); if (awayDir.LengthSquared() < 1e-6f) awayDir = Vector3.Right; awayDir = awayDir.Normalized();
            }
        }
        return best;
    }

    private static Color Variation(Color c, uint h) { float k = 0.92f + 0.16f * F(h); return new Color(c.R * k, c.G * k, c.B * k); }

    internal static uint Hash(uint a, uint b, uint c, uint d)
    {
        uint h = 2166136261u;
        h = (h ^ a) * 16777619u; h = (h ^ b) * 16777619u; h = (h ^ c) * 16777619u; h = (h ^ d) * 16777619u;
        h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
        return h;
    }
    internal static float F(uint h) => (h & 0xFFFFFF) / 16777216f;

    private static float Noise(Vector3 p)
    {
        int xi = (int)MathF.Floor(p.X), yi = (int)MathF.Floor(p.Y), zi = (int)MathF.Floor(p.Z);
        float fx = p.X - xi, fy = p.Y - yi, fz = p.Z - zi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float V(int a, int b, int c) => F(Hash((uint)a, (uint)b, (uint)c, 31u));
        float x00 = Mathf.Lerp(V(xi, yi, zi), V(xi + 1, yi, zi), fx), x10 = Mathf.Lerp(V(xi, yi + 1, zi), V(xi + 1, yi + 1, zi), fx);
        float x01 = Mathf.Lerp(V(xi, yi, zi + 1), V(xi + 1, yi, zi + 1), fx), x11 = Mathf.Lerp(V(xi, yi + 1, zi + 1), V(xi + 1, yi + 1, zi + 1), fx);
        return Mathf.Lerp(Mathf.Lerp(x00, x10, fy), Mathf.Lerp(x01, x11, fy), fz);
    }

    // ---------- Durchschuss (Kollision, getrennt von Mesh) ----------
    /// <summary>Strahl gegen die Kollisionsquader (Wandraum). Gibt den Abstand des ersten Treffers zurück oder -1.</summary>
    public static float Raycast(List<Box> boxen, Vector3 o, Vector3 dir, float maxLen = 100f)
    {
        float best = -1f;
        foreach (var b in boxen)
        {
            float t0 = 0f, t1 = maxLen; bool ok = true;
            for (int a = 0; a < 3 && ok; a++)
            {
                float oa = a == 0 ? o.X : a == 1 ? o.Y : o.Z, da = a == 0 ? dir.X : a == 1 ? dir.Y : dir.Z;
                float mn = a == 0 ? b.Min.X : a == 1 ? b.Min.Y : b.Min.Z, mx = a == 0 ? b.Max.X : a == 1 ? b.Max.Y : b.Max.Z;
                if (MathF.Abs(da) < 1e-8f) { if (oa < mn || oa > mx) ok = false; }
                else { float ta = (mn - oa) / da, tb = (mx - oa) / da; if (ta > tb) (ta, tb) = (tb, ta); t0 = MathF.Max(t0, ta); t1 = MathF.Min(t1, tb); if (t0 > t1) ok = false; }
            }
            if (ok && (best < 0f || t0 < best)) best = t0;
        }
        return best;
    }

    /// <summary>Freie Durchschussfläche (m²) in einer Rasterung von 0,05 m über die Wandfläche: Zellen, durch die ein Strahl in z-Richtung nichts trifft.</summary>
    public float DurchschussFlaeche(List<Box> boxen)
    {
        float cell = 0.05f; int nx = (int)(W / cell), ny = (int)(H / cell); int free = 0;
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
                if (Raycast(boxen, new Vector3((i + 0.5f) * cell, (j + 0.5f) * cell, 2f), Vector3.Back * -1f, 10f) < 0f) free++;
        return free * cell * cell;
    }

    // ---------- konvexes Polyeder mit Schnitt ----------
    internal sealed class Poly
    {
        public readonly List<(List<Vector3> P, bool Cut)> Faces = new();
        public static Poly FromBox(Vector3 mn, Vector3 mx)
        {
            var p = new Poly(); var c = (mn + mx) * 0.5f; var h = (mx - mn) * 0.5f;
            Vector3[] ns = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
            foreach (var n in ns)
            {
                var u = MathF.Abs(n.Y) > 0.5f ? Vector3.Right : Vector3.Up; var v = n.Cross(u); u = v.Cross(n);
                var eu = u.Normalized() * (MathF.Abs(u.X) * h.X + MathF.Abs(u.Y) * h.Y + MathF.Abs(u.Z) * h.Z);
                var ev = v.Normalized() * (MathF.Abs(v.X) * h.X + MathF.Abs(v.Y) * h.Y + MathF.Abs(v.Z) * h.Z);
                var m = c + n * (MathF.Abs(n.X) * h.X + MathF.Abs(n.Y) * h.Y + MathF.Abs(n.Z) * h.Z);
                var f = new List<Vector3> { m - eu - ev, m + eu - ev, m + eu + ev, m - eu + ev };
                // Ausrichtung prüfen und ggf. drehen
                var nn = (f[1] - f[0]).Cross(f[2] - f[0]); if (nn.Dot(n) < 0) f.Reverse();
                p.Faces.Add((f, false));
            }
            return p;
        }

        public void Clip(Vector3 n, float d, bool capFlag)
        {
            var neu = new List<(List<Vector3>, bool)>(); var onPlane = new List<Vector3>();
            foreach (var (pts, cut) in Faces)
            {
                var o = new List<Vector3>();
                for (int i = 0; i < pts.Count; i++)
                {
                    var a = pts[i]; var b = pts[(i + 1) % pts.Count];
                    float da = n.Dot(a) - d, db = n.Dot(b) - d;
                    if (da <= 0) o.Add(a);
                    if ((da < 0 && db > 0) || (da > 0 && db < 0)) { var q = a + (b - a) * (da / (da - db)); o.Add(q); onPlane.Add(q); }
                    if (da == 0) onPlane.Add(a);
                }
                if (o.Count >= 3) neu.Add((o, cut));
            }
            Faces.Clear(); Faces.AddRange(neu);
            if (onPlane.Count >= 3)
            {
                var uniq = new List<Vector3>();
                foreach (var q in onPlane) { bool dup = false; foreach (var u in uniq) if ((u - q).LengthSquared() < 1e-8f) { dup = true; break; } if (!dup) uniq.Add(q); }
                if (uniq.Count >= 3)
                {
                    var cen = Vector3.Zero; foreach (var q in uniq) cen += q; cen /= uniq.Count;
                    var e1 = (uniq[0] - cen).Normalized(); var e2 = n.Cross(e1);
                    uniq.Sort((a, b) => MathF.Atan2((a - cen).Dot(e2), (a - cen).Dot(e1)).CompareTo(MathF.Atan2((b - cen).Dot(e2), (b - cen).Dot(e1))));
                    Faces.Add((uniq, capFlag));
                }
            }
            if (Faces.Count < 4) Faces.Clear();
        }

        public Box Bounds()
        {
            var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); var mx = -mn;
            foreach (var (pts, _) in Faces) foreach (var p in pts) { mn = new Vector3(MathF.Min(mn.X, p.X), MathF.Min(mn.Y, p.Y), MathF.Min(mn.Z, p.Z)); mx = new Vector3(MathF.Max(mx.X, p.X), MathF.Max(mx.Y, p.Y), MathF.Max(mx.Z, p.Z)); }
            return new Box(mn, mx);
        }

        public void Emit(MeshBuilder mb, Color col, Color cutCol, Basis rot, Vector3 shift, Vector3 pivot)
        {
            foreach (var (pts, cut) in Faces)
            {
                var q = new Vector3[pts.Count];
                for (int i = 0; i < q.Length; i++) q[i] = pivot + rot * (pts[i] - pivot) + shift;
                for (int i = 1; i + 1 < q.Length; i++) mb.Tri(q[0], q[i + 1], q[i], cut ? cutCol : col, false);
            }
        }
    }
}
