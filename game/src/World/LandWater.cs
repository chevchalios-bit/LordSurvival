using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Großlandschaft ab ls-gen-2.5 (Weltplan W1): Gelände aus <see cref="Landscape"/>, Flussbetten im 2-m-Raster,
/// Wasserabfrage für Seen, Flüsse und Teiche. Ältere Generatorversionen bleiben unverändert (Land == null).
/// </summary>
public sealed partial class WorldGen
{
    /// <summary>Großlandschaft (nur ab ls-gen-2.5).</summary>
    public Landscape Land { get; private set; }
    /// <summary>Großlandschaft in der Fassung ab ls-gen-2.6 (neue Gebirgsformen, Böschungen, Trassen). 2.5 bleibt bit-gleich.</summary>
    private bool L26 => Land != null && !Land.Legacy25;
    /// <summary>Biomkarte (ls-gen-2.5, Stufe W2): 7 Biome mit weichen Übergängen, null in älteren Welten.</summary>
    public BiomeMap Biomes { get; private set; }
    /// <summary>Gibt es in dieser Welt Wasser (Teiche, Seen oder Flüsse)?</summary>
    public bool HasWater => Ponds.Count > 0 || Land != null;

    const float SegBucket = 32f;
    readonly Dictionary<long, List<(int river, int seg)>> _riverGrid = new();

    private void InitLandscape()
    {
        if (!Cfg.AtLeast("ls-gen-2.5")) return;
        Land = new Landscape(SeedHash, Cfg.Size, legacy25: !Cfg.AtLeast("ls-gen-2.6"));
        Log.AppendLine(Land.Report());
        var bad = Land.Check();
        Log.AppendLine(bad.Count == 0 ? "Stimmigkeitsprüfung Landschaft: stimmig" : "Stimmigkeitsprüfung Landschaft: " + string.Join("; ", bad));
        Biomes = new BiomeMap(Land);
        var bb = Biomes.Check().Where(c => !c.ok).Select(c => $"{c.rule} ({c.value})").ToList();
        Log.AppendLine(bb.Count == 0 ? "Stimmigkeitsprüfung Biome: stimmig" : "Stimmigkeitsprüfung Biome: " + string.Join("; ", bb));
    }

    /// <summary>
    /// Biom-Gewichte für die Optik (Gelände-Shader, Bewuchs): zwei RGBA8-Bilder, je Pixel eine 8-m-Zelle, Summe aller 8 Kanäle = 1.
    /// a = (Buchenwald, Aue/Moor, Bergwald, Brandgebiet), b = (Tagebau/Dünen, Hochgebirge, Ödland, frei = 0).
    /// Abtastung: uv = (Weltposition.xz − origin) / size, Filter linear, Wiederholung aus. null in Welten vor ls-gen-2.5.
    /// </summary>
    /// <summary>Versatz der Schneegrenze je Rasterzelle (Biomkarte b, Alpha): 0,5 = keiner, 0 = −V, 1 = +V (V setzt die Optik, 25 m).
    /// In Rinnen tiefer, an Graten höher (Krümmung über 24 m), dazu großräumiges Rauschen. ls-gen-2.5: neutral.</summary>
    float SnowOffset(int i, int j)
    {
        if (!L26) return 0.5f;
        int n = Land.M; float G(int a, int b) { a = Math.Clamp(a, 0, n - 1); b = Math.Clamp(b, 0, n - 1); float x = -Land.Half + a * Landscape.C, z = -Land.Half + b * Landscape.C; return Land.H[b * n + a] + Land.RockDetail(x, z, Land.H[b * n + a]); }
        float h = G(i, j), ring = (G(i + 3, j) + G(i - 3, j) + G(i, j + 3) + G(i, j - 3)) * 0.25f;
        float off = (h - ring) * 1.4f + 8f * _n2.Get(i * 0.05f + 7.1f, j * 0.05f - 3.3f);   // Grat (h > Umgebung) höher, Rinne tiefer
        return 0.5f + Math.Clamp(off / 25f, -1f, 1f) * 0.5f;
    }

    public (Image a, Image b, Vector2 origin, float size) BiomeMaps()
    {
        if (Biomes == null) return (null, null, Vector2.Zero, 0f);
        int m = Biomes.M; var da = new byte[m * m * 4]; var db = new byte[m * m * 4];
        for (int c = 0; c < m * m; c++)
        {
            for (int k = 0; k < 4; k++) da[c * 4 + k] = (byte)Math.Clamp((int)MathF.Round(Biomes.W[c * BiomeMap.Count + k] * 255f), 0, 255);
            for (int k = 0; k < 3; k++) db[c * 4 + k] = (byte)Math.Clamp((int)MathF.Round(Biomes.W[c * BiomeMap.Count + 4 + k] * 255f), 0, 255);
            db[c * 4 + 3] = (byte)Math.Clamp((int)MathF.Round(SnowOffset(c % m, c / m) * 255f), 0, 255);
        }
        var a = Image.CreateFromData(m, m, false, Image.Format.Rgba8, da);
        var b = Image.CreateFromData(m, m, false, Image.Format.Rgba8, db);
        float cell = Landscape.C;
        return (a, b, new Vector2(-Cfg.Size * 0.5f - cell * 0.5f, -Cfg.Size * 0.5f - cell * 0.5f), m * cell);
    }

    /// <summary>
    /// Startort (Kapitel 01c, Weltplan: Start im Buchenwald, nicht zwingend in der Mitte). Ältere Welten: Hof nahe der Mitte.
    /// ls-gen-2.5: ein Hof (sonst Ort) überwiegend im Buchenwald, im inneren Bereich der Karte, je Seed zufällig gewählt.
    /// </summary>
    public Settlement StartSettlement()
    {
        Settlement Old() => Settlements.Where(s => s.Type == SettlementType.Farm).OrderBy(s => s.Pos.Length()).FirstOrDefault()
                            ?? Settlements.OrderBy(s => s.Pos.Length()).First();
        if (Biomes == null) return Old();
        bool Fits(Settlement s) => Biomes.Weight(s.Pos.X, s.Pos.Y, Biome.Buchenwald) >= 0.7f && Biomes.Danger(s.Pos.X, s.Pos.Y) < 1.5f
                                   && MathF.Max(MathF.Abs(s.Pos.X), MathF.Abs(s.Pos.Y)) < Half * 0.6f;
        var pick = Settlements.Where(s => s.Type == SettlementType.Farm && Fits(s)).OrderBy(s => s.Id).ToList();
        if (pick.Count == 0) pick = Settlements.Where(s => s.Type is SettlementType.Hamlet or SettlementType.Village && Fits(s)).OrderBy(s => s.Id).ToList();
        if (pick.Count == 0 && !L26) return Old();
        if (pick.Count == 0)
            return Settlements.Where(s => s.Type is SettlementType.Farm or SettlementType.Hamlet && MathF.Max(MathF.Abs(s.Pos.X), MathF.Abs(s.Pos.Y)) < Half * 0.8f)
                       .OrderByDescending(s => Biomes.Weight(s.Pos.X, s.Pos.Y, Biome.Buchenwald)).FirstOrDefault() ?? Old();
        return pick[(int)(Rng.Mix(SeedHash, 0x57A27UL) % (ulong)pick.Count)];
    }

    /// <summary>Fließgeschwindigkeit eines Flussabschnitts (m/s, Manning n = 0,035, Tiefe aus der Breite), Richtung flussab.</summary>
    public static Vector2 RiverFlow(RiverPath rp, int s)
    {
        int s1 = Math.Min(rp.Count - 1, s + 1), s0 = s1 - 1;
        var d = new Vector2(rp.X[s1] - rp.X[s0], rp.Z[s1] - rp.Z[s0]);
        float len = MathF.Max(d.Length(), 0.01f);
        float slope = MathF.Max(0f, (rp.Level[s0] - rp.Level[s1]) / len);
        float depth = MathF.Min(1.3f, 0.25f + 0.09f * rp.Width[s]);
        float v = Math.Clamp(28.6f * MathF.Pow(depth, 2f / 3f) * MathF.Sqrt(MathF.Max(slope, 0.0004f)), 0.15f, 3.5f);
        return d / len * v;
    }

    /// <summary>Strömung an einer Stelle (m/s, x/z), für Physik (Treiben, Schwimmen) und Partikel; 0 außerhalb von Flüssen.</summary>
    public Vector2 FlowAt(float x, float z)
    {
        if (Land == null) return Vector2.Zero;
        var q = new Vector2(x, z);
        float best = float.MaxValue; Vector2 flow = Vector2.Zero;
        long key = ((long)(int)MathF.Floor(z / SegBucket) << 32) ^ (uint)(int)MathF.Floor(x / SegBucket);
        if (!_riverGrid.TryGetValue(key, out var segs)) return Vector2.Zero;
        foreach (var (ri, s) in segs)
        {
            var rp = Land.Rivers[ri];
            var a = new Vector2(rp.X[s], rp.Z[s]); var b = new Vector2(rp.X[s + 1], rp.Z[s + 1]);
            var ab = b - a; float l2 = MathF.Max(ab.LengthSquared(), 1e-6f);
            float t = Math.Clamp((q - a).Dot(ab) / l2, 0f, 1f);
            float dd = q.DistanceTo(a + ab * t), half = (rp.Width[s] + (rp.Width[s + 1] - rp.Width[s]) * t) * 0.5f;
            if (dd > half || dd >= best) continue;
            best = dd;
            float bank = 1f - 0.6f * (dd / MathF.Max(half, 0.1f)) * (dd / MathF.Max(half, 0.1f));   // am Ufer langsamer
            flow = RiverFlow(rp, s) * bank;
        }
        return flow;
    }

    /// <summary>Gelände der Großlandschaft mit Feinform: felsige Grate im Gebirge, leichte Wellen im Flachland.</summary>
    private float LandHeight(float x, float z)
    {
        float h = Land.HeightAt(x, z);
        float m = Land.MountainAt(x, z);
        h += 1.2f * _n2.Fbm(x * 0.02f, z * 0.02f, 3);
        if (L26) h += Land.RockDetail(x, z, h);   // Grate, Rinnen, Felsstufen (gleich wie in der Karte)
        else if (m > 0.05f)
        {
            float rid = 1f - MathF.Abs(_n3.Get(x * 0.011f, z * 0.011f));   // ls-gen-2.5 (eingefroren)
            h += m * m * (rid * rid * 7f - 2.5f);
        }
        return h;
    }

    /// <summary>Flussbetten ins 2-m-Höhenfeld graben: Rinne unter dem Wasserspiegel, Uferböschung, niedrige Ufer leicht aufgehöht.</summary>
    private void CarveRivers()
    {
        if (Land == null) return;
        int n = N * N;
        var bestD = new float[n]; Array.Fill(bestD, float.MaxValue);
        var bestL = new float[n]; var bestW = new float[n];
        for (int ri = 0; ri < Land.Rivers.Count; ri++)
        {
            var rp = Land.Rivers[ri];
            for (int s = 0; s < rp.Count - 1; s++)
            {
                float ax = rp.X[s], az = rp.Z[s], bx = rp.X[s + 1], bz = rp.Z[s + 1];
                float reach = MathF.Max(rp.Width[s], rp.Width[s + 1]) * 0.5f + 7f;
                AddSegment(ri, s, ax, az, bx, bz, reach);
                int i0 = Math.Max(0, (int)((MathF.Min(ax, bx) - reach + Half) / Cell)), i1 = Math.Min(N - 1, (int)((MathF.Max(ax, bx) + reach + Half) / Cell) + 1);
                int j0 = Math.Max(0, (int)((MathF.Min(az, bz) - reach + Half) / Cell)), j1 = Math.Min(N - 1, (int)((MathF.Max(az, bz) + reach + Half) / Cell) + 1);
                float dx = bx - ax, dz = bz - az, l2 = MathF.Max(1e-4f, dx * dx + dz * dz);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = -Half + i * Cell, z = -Half + j * Cell;
                        float t = Math.Clamp(((x - ax) * dx + (z - az) * dz) / l2, 0, 1);
                        float px = ax + dx * t - x, pz = az + dz * t - z;
                        float d = MathF.Sqrt(px * px + pz * pz);
                        int k = j * N + i;
                        if (d >= bestD[k] || d > reach) continue;
                        bestD[k] = d;
                        bestL[k] = rp.Level[s] + (rp.Level[s + 1] - rp.Level[s]) * t;
                        bestW[k] = rp.Width[s] + (rp.Width[s + 1] - rp.Width[s]) * t;
                    }
            }
        }
        for (int k = 0; k < n; k++)
        {
            if (bestD[k] == float.MaxValue) continue;
            float d = bestD[k], half = bestW[k] * 0.5f, lvl = bestL[k];
            float depth = MathF.Min(1.3f, 0.25f + 0.09f * bestW[k]);   // Bäche knietief, Flüsse bis gut 1 m
            if (d < half)
            {
                float u = d / half;
                float bed = lvl - 0.15f - depth * (1f - u * u);
                _h[k] = MathF.Min(_h[k], bed);
                _dirt[k] = 255;
            }
            else
            {
                float w0 = d - half;
                float bank = lvl + 0.15f + w0 * (L26 ? 0.7f : 0.45f);   // Böschung etwa 1:1,4 (2.5: 1:2)
                if (_h[k] > bank) _h[k] = Mathf.Lerp(bank, _h[k], Math.Clamp((w0 - 3f) / 4f, 0, 1));
                else if (_h[k] < lvl + 0.15f && lvl + 0.15f - _h[k] < 1.6f) _h[k] = lvl + 0.15f;   // Wasser bleibt im Bett
                if (w0 < 2.5f) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(255 * (1f - w0 / 2.5f) * 0.7f));
            }
        }
        // Seeufer: Schlammsaum
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                int li = LakeIndex(x, z);
                if (li < 0) continue;
                int k = j * N + i;
                float lv = Land.Lakes[li].Level;
                if (_h[k] > lv - 0.6f && _h[k] < lv + 0.8f) _dirt[k] = (byte)Math.Max((int)_dirt[k], 170);
            }
    }

    /// <summary>Ort trocken und nicht im Gebirgskern: kein See und kein Fluss im Umkreis (Flüsse dürfen am Rand vorbeifließen).</summary>
    private bool LandSiteDry(Vector2 p, float rad, bool checkRelief = true, bool city = false)
    {
        if (Land.MountainAt(p.X, p.Y) > 0.55f) return false;
        // Ort samt Angleichungssaum (StampSettlements) und Ortsstraßen bleibt trocken
        float outer = city && L26 ? rad + 130f : rad * 1.6f + 24f;   // Stadt: Saum 120 m (StampSettlements)
        for (int ring = 0; ring <= 4; ring++)
            for (int k = 0; k < (ring == 0 ? 1 : 16); k++)
            {
                float a = k * MathF.Tau / 16f, d = outer * ring / 4f;
                float x = p.X + MathF.Cos(a) * d, z = p.Y + MathF.Sin(a) * d;
                if (LakeIndex(x, z) >= 0) return false;
                if (!float.IsNaN(RiverLevelAt(x, z, out float w))) return false;
            }
        if (!L26) return true;   // ls-gen-2.5 (eingefroren): nur trocken
        // nicht in steilen Hang gegraben: Höhenunterschied im Ortsbereich begrenzt (sonst tiefe Einschnitte, See darüber)
        var (lo, hi) = LandRelief(p, rad);
        if (checkRelief && hi - lo > 14f + rad * 0.12f) return false;   // Ortsplatz nicht tief in den Hang (Stufen am Ortsrand)
        // kein See oberhalb des Ortes in der Nähe
        foreach (var lk in Land.Lakes)
        {
            float reach = rad + 150f + MathF.Sqrt(lk.AreaM2 / MathF.PI);
            if (lk.Level > lo + 4f && (lk.Cx - p.X) * (lk.Cx - p.X) + (lk.Cz - p.Y) * (lk.Cz - p.Y) < reach * reach) return false;
        }
        return true;
    }

    /// <summary>Nasse Proben (See oder Fluss) im Ortsbereich samt Saum, für die Wahl des Stadtplatzes.</summary>
    private bool _cityLakeStrict = true;
    internal int LandWetCount(Vector2 p, float outer)
    {
        int wet = 0;
        // Seen nie im Ort und nie oberhalb davon in der Nähe (sonst Einschnitt unter den Seespiegel)
        float lo = LandRelief(p, outer - 130f).lo;
        foreach (var lk in Land.Lakes)
        {
            float lr = MathF.Sqrt(lk.AreaM2 / MathF.PI), dx = lk.Cx - p.X, dz = lk.Cz - p.Y, d = MathF.Sqrt(dx * dx + dz * dz);
            if (_cityLakeStrict)
            {
                if (d < outer + lr || (lk.Level > lo + 4f && d < outer + lr + 60f)) return 99;
            }
            else if (d < outer - 130f + lr * 0.5f || (lk.Level > lo + 4f && d < outer + lr)) return 99;   // Runde 2: See am Stadtrand erlaubt, wenn tiefer
        }
        for (int ring = 0; ring <= 4; ring++)
            for (int k = 0; k < (ring == 0 ? 1 : 16); k++)
            {
                float a = k * MathF.Tau / 16f, d = outer * ring / 4f;
                float x = p.X + MathF.Cos(a) * d, z = p.Y + MathF.Sin(a) * d;
                if (LakeIndex(x, z) >= 0 || !float.IsNaN(RiverLevelAt(x, z, out _))) wet++;
            }
        return wet;
    }

    /// <summary>Tiefster und höchster Punkt der Großlandschaft im Ortsbereich (3 Ringe à 16 Proben).</summary>
    internal (float lo, float hi) LandRelief(Vector2 p, float rad)
    {
        float h0 = Land.HeightAt(p.X, p.Y), lo = h0, hi = h0;
        for (int ring = 1; ring <= 3; ring++)
            for (int k = 0; k < 16; k++)
            {
                float a = k * MathF.Tau / 16f, d = (rad + 12f) * ring / 3f;
                float hh = Land.HeightAt(p.X + MathF.Cos(a) * d, p.Y + MathF.Sin(a) * d);
                lo = MathF.Min(lo, hh); hi = MathF.Max(hi, hh);
            }
        return (lo, hi);
    }

    /// <summary>Zusatzkosten der Straßensuche: Seen fast gesperrt, Flussquerung kostet nach Breite (führt zu kurzen, rechtwinkligen Querungen).</summary>
    private float LandWaterCost(float x, float z)
    {
        if (!L26)
        {
            // ls-gen-2.5 (eingefroren)
            for (int k = 0; k < 49; k++)
            {
                float ox = (k % 7 - 3) * 8f, oz = (k / 7 - 3) * 8f;
                if (LakeIndex(x + ox, z + oz) >= 0) return MathF.Abs(ox) <= 8f && MathF.Abs(oz) <= 8f ? 400f : 40f;
            }
            float lv0 = RiverLevelAt(x, z, out float w0);
            return float.IsNaN(lv0) ? 0f : 6f + w0 * 3f;
        }
        // Seen praktisch gesperrt: Straßen führen außen herum (eine Seequerung ist Sache der Brücken in W3)
        if (LakeIndex(x, z) >= 0) return 20000f;
        float c = 0;
        for (int k = 0; k < 49; k++)
        {
            float ox = (k % 7 - 3) * 8f, oz = (k / 7 - 3) * 8f;
            if (LakeIndex(x + ox, z + oz) >= 0) c = MathF.Max(c, MathF.Abs(ox) <= 8f && MathF.Abs(oz) <= 8f ? 2000f : 40f);
        }
        if (c > 0) return c;
        float lv = RiverLevelAt(x, z, out float w);
        return float.IsNaN(lv) ? 0f : 6f + w * 3f;
    }

    /// <summary>Mindesthöhe der Fahrbahn je Straßenpunkt: über Seen 1,2 m, über Flüssen 0,8 m über dem Wasserspiegel.</summary>
    private float[] WaterFloor(Road road)
    {
        var f = new float[road.Points.Count];
        for (int k = 0; k < f.Length; k++)
        {
            float best = float.MinValue;
            // Punkt und die halben Wege zu den Nachbarpunkten (Stützpunkte liegen bis ~20 m auseinander)
            for (int o = 0; o < (L26 ? 75 : 9); o++)
            {
                if (!L26)
                {
                    // ls-gen-2.5 (eingefroren): nur der Punkt selbst
                    var p0 = road.Points[k];
                    float x0 = p0.X + (o % 3 - 1) * road.Width * 0.5f, z0 = p0.Y + (o / 3 - 1) * road.Width * 0.5f;
                    int li0 = LakeIndex(x0, z0);
                    if (li0 >= 0) best = MathF.Max(best, Land.Lakes[li0].Level + 1.2f);
                    float rl0 = RiverLevelAt(x0, z0, out _);
                    if (!float.IsNaN(rl0)) best = MathF.Max(best, rl0 + 0.8f);
                    continue;
                }
                int part = o / 25, oo = o % 25;
                var p = part == 0 ? road.Points[k] : part == 1 ? (k > 0 ? (road.Points[k] + road.Points[k - 1]) * 0.5f : road.Points[k])
                                                               : (k < f.Length - 1 ? (road.Points[k] + road.Points[k + 1]) * 0.5f : road.Points[k]);
                float x = p.X + (oo % 5 - 2) * road.Width * 0.5f, z = p.Y + (oo / 5 - 2) * road.Width * 0.5f;   // bis eine Fahrbahnbreite seitlich (Uferzellen)
                int li = LakeIndex(x, z);
                if (li >= 0) best = MathF.Max(best, Land.Lakes[li].Level + 1.2f);
                float rl = RiverLevelAt(x, z, out _);
                if (!float.IsNaN(rl)) best = MathF.Max(best, rl + 0.8f);
            }
            f[k] = best;
        }
        return f;
    }

    void AddSegment(int river, int seg, float ax, float az, float bx, float bz, float reach)
    {
        int c0 = (int)MathF.Floor((MathF.Min(ax, bx) - reach) / SegBucket), c1 = (int)MathF.Floor((MathF.Max(ax, bx) + reach) / SegBucket);
        int r0 = (int)MathF.Floor((MathF.Min(az, bz) - reach) / SegBucket), r1 = (int)MathF.Floor((MathF.Max(az, bz) + reach) / SegBucket);
        for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
            {
                long key = ((long)r << 32) ^ (uint)c;
                if (!_riverGrid.TryGetValue(key, out var l)) _riverGrid[key] = l = new List<(int, int)>();
                l.Add((river, seg));
            }
    }

    int LakeIndex(float x, float z)
    {
        int i = (int)MathF.Round((x + Half) / Landscape.C), j = (int)MathF.Round((z + Half) / Landscape.C);
        if (i < 0 || j < 0 || i >= Land.M || j >= Land.M) return -1;
        return Land.LakeOf[j * Land.M + i];
    }

    /// <summary>Abstand zum nächsten Flussufer in m (groß, wenn kein Fluss in der Nähe).</summary>
    public float RiverBankDistance(float x, float z)
    {
        if (Land == null) return 1e6f;
        long key = ((long)(int)MathF.Floor(z / SegBucket) << 32) ^ (uint)(int)MathF.Floor(x / SegBucket);
        if (!_riverGrid.TryGetValue(key, out var list)) return 1e6f;
        float best = 1e6f;
        foreach (var (ri, s) in list)
        {
            var rp = Land.Rivers[ri];
            float ax = rp.X[s], az = rp.Z[s], dx = rp.X[s + 1] - ax, dz = rp.Z[s + 1] - az;
            float t = Math.Clamp(((x - ax) * dx + (z - az) * dz) / MathF.Max(1e-4f, dx * dx + dz * dz), 0, 1);
            float px = ax + dx * t - x, pz = az + dz * t - z;
            best = MathF.Min(best, MathF.Sqrt(px * px + pz * pz) - (rp.Width[s] + (rp.Width[s + 1] - rp.Width[s]) * t) * 0.5f);
        }
        return best;
    }

    /// <summary>Wasserspiegel eines Flusses an dieser Stelle (NaN = kein Fluss).</summary>
    public float RiverLevelAt(float x, float z, out float width)
    {
        width = 0;
        if (Land == null) return float.NaN;
        long key = ((long)(int)MathF.Floor(z / SegBucket) << 32) ^ (uint)(int)MathF.Floor(x / SegBucket);
        if (!_riverGrid.TryGetValue(key, out var list)) return float.NaN;
        float best = float.MaxValue, lvl = float.NaN;
        foreach (var (ri, s) in list)
        {
            var rp = Land.Rivers[ri];
            float ax = rp.X[s], az = rp.Z[s], dx = rp.X[s + 1] - ax, dz = rp.Z[s + 1] - az;
            float t = Math.Clamp(((x - ax) * dx + (z - az) * dz) / MathF.Max(1e-4f, dx * dx + dz * dz), 0, 1);
            float px = ax + dx * t - x, pz = az + dz * t - z, d = MathF.Sqrt(px * px + pz * pz);
            float w = rp.Width[s] + (rp.Width[s + 1] - rp.Width[s]) * t;
            if (d < w * 0.5f + 0.6f && d < best) { best = d; lvl = rp.Level[s] + (rp.Level[s + 1] - rp.Level[s]) * t; width = w; }
        }
        return lvl;
    }

    /// <summary>Wasserspiegel an einer Stelle: Teich, See oder Fluss (NaN = trocken).</summary>
    public float WaterLevelAt(float x, float z)
    {
        var p = PondAt(x, z);
        if (p != null) return p.Level;
        if (Land == null) return float.NaN;
        float h = Height(x, z);
        int li = LakeIndex(x, z);
        // Uferzelle unter einer Straße (Damm knapp am Spiegel): trocken, die Fahrbahn liegt höchstens eine Handbreit tiefer
        if (li >= 0 && Land.Lakes[li].Level > h && !(L26 && Land.Lakes[li].Level - h < 0.4f && RoadMask(x, z) >= 0.12f)) return Land.Lakes[li].Level;
        float rl = RiverLevelAt(x, z, out _);
        if (!float.IsNaN(rl) && rl > h && RoadMask(x, z) < 0.12f) return rl;
        return float.NaN;
    }
}

/// <summary>Wasserflächen der Großlandschaft: Seen als Rasternetz, Flüsse als Band entlang des Laufs. UV.x = Nähe zum Ufer (0 Mitte, 1 Ufer).</summary>
public static class LandWaterMesh
{
    public static Node3D Build(WorldGen w)
    {
        WaterMesh.Mat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
        var root = new Node3D { Name = "Landgewaesser" };
        var L = w.Land;
        if (L == null) return root;
        // Seen: Quadrate des 8-m-Rasters mit einer Zelle Rand, das Gelände schneidet die Uferlinie
        for (int li = 0; li < L.Lakes.Count; li++)
        {
            var lk = L.Lakes[li];
            var cells = new HashSet<int>();
            foreach (int c in lk.Cells)
            {
                int ci = c % L.M, cj = c / L.M;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int i = ci + di, j = cj + dj;
                        if (i >= 0 && j >= 0 && i < L.M - 1 && j < L.M - 1) cells.Add(j * L.M + i);
                    }
            }
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            void V(float x, float z)
            {
                float depth = lk.Level - w.Height(x, z);
                st.SetNormal(Vector3.Up); st.SetUV(new Vector2(Math.Clamp(1f - depth / 2.5f, 0f, 1f), 0));
                st.AddVertex(new Vector3(x, lk.Level, z));
            }
            foreach (int c in cells)
            {
                float x0 = -L.Half + (c % L.M) * Landscape.C - Landscape.C * 0.5f, z0 = -L.Half + (c / L.M) * Landscape.C - Landscape.C * 0.5f, s = Landscape.C;
                V(x0, z0); V(x0 + s, z0); V(x0 + s, z0 + s);
                V(x0, z0); V(x0 + s, z0 + s); V(x0, z0 + s);
            }
            var mi = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = WaterMesh.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 1800f };
            mi.SetInstanceShaderParameter("depth", lk.MaxDepth);
            root.AddChild(mi);
        }
        // Flüsse: Band am Wasserspiegel, an Straßen unterbrochen (Durchlass, bis Stufe W3 Brücken bringt)
        foreach (var rp in L.Rivers)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            int quads = 0;
            for (int s = 0; s < rp.Count - 1; s++)
            {
                float ax = rp.X[s], az = rp.Z[s], bx = rp.X[s + 1], bz = rp.Z[s + 1];
                if (w.RoadMask((ax + bx) * 0.5f, (az + bz) * 0.5f) > 0.3f) continue;
                Vector2 Nrm(int k)
                {
                    int k0 = Math.Max(0, k - 1), k1 = Math.Min(rp.Count - 1, k + 1);
                    var d = new Vector2(rp.X[k1] - rp.X[k0], rp.Z[k1] - rp.Z[k0]).Normalized();
                    return new Vector2(-d.Y, d.X);
                }
                var na = Nrm(s); var nb = Nrm(s + 1);
                float ha = rp.Width[s] * 0.5f + 0.9f, hb = rp.Width[s + 1] * 0.5f + 0.9f;
                var a0 = new Vector3(ax - na.X * ha, rp.Level[s], az - na.Y * ha); var a1 = new Vector3(ax + na.X * ha, rp.Level[s], az + na.Y * ha);
                var b0 = new Vector3(bx - nb.X * hb, rp.Level[s + 1], bz - nb.Y * hb); var b1 = new Vector3(bx + nb.X * hb, rp.Level[s + 1], bz + nb.Y * hb);
                var am = new Vector3(ax, rp.Level[s], az); var bm = new Vector3(bx, rp.Level[s + 1], bz);
                // UV2 = Strömung (vx, vz) in m/s für den Wasser-Shader (Optik T7), am Ufer 40 % der Mitte
                var fa = WorldGen.RiverFlow(rp, s); var fb = WorldGen.RiverFlow(rp, Math.Min(s + 1, rp.Count - 2));
                Vector2 cur = fa;
                void V(Vector3 p, float u) { st.SetNormal(Vector3.Up); st.SetUV(new Vector2(u, 0)); st.SetUV2(cur * (1f - 0.6f * u * u)); st.AddVertex(p); }
                void VA(Vector3 p, float u) { cur = fa; V(p, u); }
                void VB(Vector3 p, float u) { cur = fb; V(p, u); }
                VA(a0, 1); VA(am, 0); VB(bm, 0); VA(a0, 1); VB(bm, 0); VB(b0, 1);
                VA(am, 0); VA(a1, 1); VB(b1, 1); VA(am, 0); VB(b1, 1); VB(bm, 0);
                quads++;
            }
            if (quads == 0) continue;
            var mi = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = WaterMesh.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 1500f };
            mi.SetInstanceShaderParameter("depth", MathF.Min(1.3f, 0.25f + 0.09f * rp.Width[^1]));
            root.AddChild(mi);
        }
        return root;
    }
}
