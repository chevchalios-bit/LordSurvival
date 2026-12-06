using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Ein Fluss- oder Bachlauf von der Quelle bis zur Mündung (in Fluss, See oder Kartenrand).</summary>
public sealed class RiverPath
{
    public readonly List<float> X = new(), Z = new();
    /// <summary>Wasserspiegel je Punkt. Fällt flussabwärts oder bleibt gleich, steigt nie.</summary>
    public readonly List<float> Level = new();
    public readonly List<float> Width = new();
    /// <summary>Einzugsgebiet an der Mündung in m².</summary>
    public float Catchment;
    /// <summary>Mündet in einen anderen Fluss (Index), sonst -1.</summary>
    public int JoinsRiver = -1;
    /// <summary>Mündet in einen See (Index), sonst -1.</summary>
    public int EndsInLake = -1;
    public bool ReachesEdge;
    public bool IsRiver => Catchment >= Landscape.RiverArea;
    public int Count => X.Count;
}

/// <summary>Ein See in einer Senke. Wasserspiegel eben, Abfluss über die tiefste Stelle des Randes.</summary>
public sealed class LakeBody
{
    public float Level, MaxDepth, AreaM2, Cx, Cz;
    public int OutletCell = -1;          // erste Zelle außerhalb des Sees, über die er abfließt
    public readonly List<int> Cells = new();
}

/// <summary>
/// Großlandschaft (Weltplan Stufe W1): Gebirgszüge mit Graten und Pässen, Hügelland, Ebenen,
/// ausgewaschene Täler, Flüsse nach Gefälle und Seen in echten Senken.
/// Rechnet auf einem groben 8-m-Raster ohne Engine-Abhängigkeit (headless und im Kartenwerkzeug testbar).
/// Die Regeln sind dieselben für 3 km und später 8–10 km.
/// </summary>
public sealed class Landscape
{
    public const float C = 8f;                  // Rasterweite in m
    public const float BrookArea = 0.15e6f;     // ab diesem Einzugsgebiet fließt ein Bach (m²)
    public const float RiverArea = 1.5e6f;      // ab hier Fluss
    const float Eps = 1e-4f;

    public readonly float Size, Half;
    public readonly int M;                       // Stützpunkte je Kante
    public readonly ulong Seed;
    /// <summary>Gelände nach Erosion (ohne Wasser).</summary>
    public readonly float[] H;
    /// <summary>Wasseroberfläche bzw. aufgefülltes Gelände (Senken bis zum Überlauf gefüllt).</summary>
    public readonly float[] Fill;
    public readonly int[] Down;                  // Abflussnachbar oder -1 am Kartenrand
    public readonly float[] Acc;                 // Einzugsgebiet m²
    public readonly short[] LakeOf;              // Seeindex oder -1
    public readonly float[] Mountain;            // 0..1 Gebirgsanteil (für Biome)
    public readonly List<RiverPath> Rivers = new();
    public readonly List<LakeBody> Lakes = new();
    public readonly List<(float x, float z)> RangeAxis = new();   // Kammlinie der Gebirgszüge (für Bericht)
    public readonly List<(float x, float z)> Gates = new();       // Talausgänge durch den Randwall

    readonly Noise2 _warpA, _warpB, _base, _hill, _hillMask, _ridge, _ridge2, _detail;
    readonly List<RangeDef> _ranges = new();
    float _tilt, _tiltX, _tiltZ, _tiltDx, _tiltDz;

    sealed class RangeDef { public int Kind, Spurs; public float Cx, Cz, Dx, Dz, Len, Width, Height, Bend, Phase; }

    /// <summary>true: Welt mit Generator ls-gen-2.5, Gelände aus der eingefrorenen Fassung <see cref="Landscape25"/>.</summary>
    public readonly bool Legacy25;

    public Landscape(ulong seedHash, float size, bool legacy25 = false)
    {
        Seed = Rng.Mix(seedHash, 0x1A4D5CA9E);
        Size = size; Half = size * 0.5f;
        M = (int)(size / C) + 1;
        _warpA = new Noise2(Seed ^ 0x01); _warpB = new Noise2(Seed ^ 0x02);
        _base = new Noise2(Seed ^ 0x03); _hill = new Noise2(Seed ^ 0x04); _hillMask = new Noise2(Seed ^ 0x05);
        _ridge = new Noise2(Seed ^ 0x06); _ridge2 = new Noise2(Seed ^ 0x07); _detail = new Noise2(Seed ^ 0x08);
        H = new float[M * M]; Fill = new float[M * M]; Down = new int[M * M]; Acc = new float[M * M];
        LakeOf = new short[M * M]; Mountain = new float[M * M];
        if (legacy25)
        {
            // ls-gen-2.5 bleibt bit-gleich (Spielstände von 0.40): Gelände, Seen und Flüsse aus der eingefrorenen Fassung
            var o = new Landscape25(seedHash, size);
            Array.Copy(o.H, H, H.Length); Array.Copy(o.Fill, Fill, Fill.Length); Array.Copy(o.Down, Down, Down.Length);
            Array.Copy(o.Acc, Acc, Acc.Length); Array.Copy(o.LakeOf, LakeOf, LakeOf.Length); Array.Copy(o.Mountain, Mountain, Mountain.Length);
            Rivers.AddRange(o.Rivers); Lakes.AddRange(o.Lakes); RangeAxis.AddRange(o.RangeAxis); Gates.AddRange(o.Gates);
            Legacy25 = true;
            return;
        }

        var rng = new Rng(Seed ^ 0xC0FFEE);
        _rough = new float[M * M]; _rimAdd = new float[M * M];
        Parallel.For(0, M, j => { for (int i = 0; i < M; i++) _rough[j * M + i] = 1.6f * _detail.Fbm((i * C) * 0.006f + 50f, (j * C) * 0.006f, 3) + 0.6f * _detail.Get(i * C * 0.03f, j * C * 0.03f + 9f); });
        PlanRanges(rng);
        PlanGates(rng);
        Parallel.For(0, M, j =>
        {
            float z = -Half + j * C;
            for (int i = 0; i < M; i++) { var (h, m, rim) = Macro(-Half + i * C, z); H[j * M + i] = h; Mountain[j * M + i] = m; _rimAdd[j * M + i] = rim; }
        });
        // Erosion: Flüsse graben ihr Tal nach dem Einzugsgebiet (Stream-Power, implizit nach Braun und Willett),
        // Hänge kriechen und rutschen nach. Ergibt verzweigte Täler statt Rauschbuckel.
        for (int it = 0; it < Iterations; it++)
        {
            Hydrology();
            { var before = (float[])H.Clone(); StreamPower(); WidenChannels(before); }
            if (it % 3 == 2) Talus(1);
        }
        Diffuse(2);
        SoftenChannels(3);
        Hydrology();
        FindLakes();
        TraceRivers();
        CutGorges();
    }

    // ───────── Großform ─────────

    // Gebirgsformen (QS W-3): je Seed verschieden, immer ganz in der Karte, laufen über Vorberge aus
    const int Chain = 0, Massif = 1, Peak = 2;

    void PlanRanges(Rng r)
    {
        double pick = r.Next();
        float a0 = r.Range(0, MathF.PI * 2);
        if (pick < 0.4)
        {
            // Kette mit gekrümmter Achse, dazu oft ein Einzelberg oder eine kleine Nebenkette
            AddRange(r, Chain, a0, r.Range(0.5f, 0.68f), r.Range(0.09f, 0.125f), r.Range(310f, 390f));
            if (r.Chance(0.55)) AddRange(r, r.Chance(0.5) ? Peak : Chain, a0 + r.Range(MathF.PI * 0.6f, MathF.PI * 1.4f), r.Range(0.22f, 0.32f), r.Range(0.06f, 0.085f), r.Range(200f, 280f));
        }
        else if (pick < 0.7)
        {
            // breites Massiv mit mehreren Gipfeln
            AddRange(r, Massif, a0, r.Range(0.38f, 0.5f), r.Range(0.15f, 0.2f), r.Range(320f, 400f));
            if (r.Chance(0.45)) AddRange(r, Peak, a0 + r.Range(MathF.PI * 0.6f, MathF.PI * 1.4f), 0, r.Range(0.07f, 0.095f), r.Range(200f, 290f));
        }
        else
        {
            // einzelne Berge, ein hoher und ein bis zwei niedrigere
            AddRange(r, Peak, a0, 0, r.Range(0.12f, 0.15f), r.Range(340f, 420f));
            int more = r.Chance(0.5) ? 2 : 1;
            for (int k = 0; k < more; k++)
                AddRange(r, Peak, a0 + (k == 0 ? 1 : -1) * r.Range(MathF.PI * 0.45f, MathF.PI * 0.9f), 0, r.Range(0.065f, 0.09f), r.Range(190f, 300f));
        }
    }

    /// <summary>Gebirge anlegen und so weit zur Mitte rücken (notfalls verkürzen), bis der Kern samt Ausfransung in der Karte bleibt.</summary>
    void AddRange(Rng r, int kind, float side, float lenF, float widF, float height)
    {
        float len = Size * lenF, wid = Size * widF;
        float dirA = side + MathF.PI / 2 + r.Range(-0.5f, 0.5f);
        float bend = kind == Chain ? r.Range(0.12f, 0.32f) * (r.Chance(0.5) ? 1 : -1) : 0;
        int spurs = r.Int(4, 7);
        float phase = r.Range(0, MathF.PI * 2);
        float limit = Half * 0.85f - 130f;      // Kern + Verzerrung bleibt vor dem Randwall
        float off = Half * r.Range(0.5f, 0.66f);
        for (int tries = 0; tries < 60; tries++)
        {
            var g = new RangeDef
            {
                Kind = kind, Cx = MathF.Cos(side) * off, Cz = MathF.Sin(side) * off, Dx = MathF.Cos(dirA), Dz = MathF.Sin(dirA),
                Len = len, Width = wid, Height = height, Bend = bend, Spurs = spurs, Phase = phase,
            };
            float ext = 0;
            for (int q = 0; q < 64; q++)
            {
                float t = q / 63f * 2f - 1f;
                foreach (float s in new[] { -1f, 1f })
                {
                    float al, ac;
                    if (kind == Peak) { float th = t * MathF.PI; al = MathF.Cos(th) * wid * 1.3f; ac = MathF.Sin(th) * wid * 1.3f * s; }
                    else { al = t * len * 0.5f; ac = bend * al * al / (len * 0.5f) + s * wid * 1.4f * (kind == Massif ? MathF.Sqrt(MathF.Max(0, 1 - t * t)) : 1f); }
                    float x = g.Cx + al * g.Dx - ac * g.Dz, z = g.Cz + al * g.Dz + ac * g.Dx;
                    ext = MathF.Max(ext, MathF.Max(MathF.Abs(x), MathF.Abs(z)));
                }
            }
            bool clash = false;
            foreach (var o in _ranges)
            {
                float dx = o.Cx - g.Cx, dz = o.Cz - g.Cz;
                if (MathF.Sqrt(dx * dx + dz * dz) < (o.Kind == Peak ? o.Width : o.Len * 0.5f) * 0.6f + (kind == Peak ? wid : len * 0.5f) * 0.6f) clash = true;
            }
            if (ext <= limit && (!clash || tries > 50))
            {
                _ranges.Add(g);
                if (kind == Peak) RangeAxis.Add((g.Cx, g.Cz));
                else for (float t = -0.5f; t <= 0.5f; t += 0.25f)
                    {
                        float al = t * len, ac = bend * al * al / (len * 0.5f);
                        RangeAxis.Add((g.Cx + al * g.Dx - ac * g.Dz, g.Cz + al * g.Dz + ac * g.Dx));
                    }
                return;
            }
            if (ext > limit) { if (off > Half * 0.2f) off -= Half * 0.03f; else { len *= 0.93f; wid *= 0.96f; } }
            else { side += 0.35f; }
        }
    }

    void PlanGates(Rng r)
    {
        // Ein bis zwei Talausgänge durch den Randwall, weg vom Gebirge: dorthin entwässert die Welt
        var g = _ranges[0];
        float away = MathF.Atan2(-g.Cz, -g.Cx);
        int n = r.Chance(0.5) ? 2 : 1;
        for (int k = 0; k < n; k++)
        {
            float a = away + (k == 0 ? r.Range(-0.6f, 0.6f) : r.Range(1.3f, 2.2f) * (r.Chance(0.5) ? 1 : -1));
            float dx = MathF.Cos(a), dz = MathF.Sin(a);
            float s = Half / MathF.Max(MathF.Abs(dx), MathF.Abs(dz));
            Gates.Add((dx * s, dz * s));
        }
        // Gefälle Richtung erster Talausgang
        float gl = MathF.Sqrt(Gates[0].x * Gates[0].x + Gates[0].z * Gates[0].z);
        _tiltDx = -Gates[0].x / gl; _tiltDz = -Gates[0].z / gl; _tiltX = 0; _tiltZ = 0;
        _tilt = r.Range(0.008f, 0.016f);
    }

    float GateFactor(float x, float z)
    {
        float best = 0;
        foreach (var (gx, gz) in Gates)
        {
            float d = MathF.Sqrt((x - gx) * (x - gx) + (z - gz) * (z - gz));
            best = MathF.Max(best, MathF.Exp(-d * d / (2 * 420f * 420f)));
        }
        return best;
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    float Ridged(Noise2 n, float x, float z, int oct)
    {
        float sum = 0, amp = 0.5f, f = 1, w = 1, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            float v = 1f - MathF.Abs(n.Get(x * f, z * f));
            v *= v; v *= w;
            w = Math.Clamp(v * 1.6f, 0, 1);
            sum += v * amp; norm += amp;
            amp *= 0.5f; f *= 2.1f;
        }
        return sum / norm;
    }

    /// <summary>Höhe der Großform und Gebirgsanteil an einem Punkt.</summary>
    (float h, float mountain, float rim) Macro(float x, float z)
    {
        float wx = x + 220f * _warpA.Fbm(x * 0.0009f, z * 0.0009f, 3);
        float wz = z + 220f * _warpB.Fbm(x * 0.0009f + 31.7f, z * 0.0009f - 12.3f, 3);
        // Ebenen und flache Wellen
        float h = 70f + 40f * _base.Fbm(wx * 0.00055f, wz * 0.00055f, 4);
        // Hügelland in Flecken
        float hm = Smooth(-0.05f, 0.35f, _hillMask.Fbm(wx * 0.0007f + 5.1f, wz * 0.0007f, 3));
        h += hm * (18f + 34f * (0.5f + 0.5f * _hill.Fbm(wx * 0.0024f, wz * 0.0024f, 4)));
        // Gebirgszüge mit Graten (gekrümmt durch die Verzerrung)
        float mtn = 0;
        for (int k = 0; k < _ranges.Count; k++)
        {
            var g = _ranges[k];
            float px = wx - g.Cx, pz = wz - g.Cz;
            float along = px * g.Dx + pz * g.Dz, across = -px * g.Dz + pz * g.Dx;
            {
                // Umriss und Flanken verbiegen: keine radialsymmetrischen Kegel, Grate laufen schief und ungleich lang (QS P1)
                float wf = 1f / MathF.Max(g.Width, 1f), wa = g.Width * 0.38f;
                float n1 = _warpA.Fbm(along * wf * 0.9f + k * 11.3f, across * wf * 0.9f, 3), n2 = _warpB.Fbm(along * wf * 0.9f - k * 7.9f, across * wf * 0.9f + 3.3f, 3);
                along += wa * n1; across += wa * n2;
            }
            // d: 0 in der Mitte, 1 am Rand des Kerns; Vorberge reichen bis d ≈ 2
            float d, prof, flankCut = 0f;
            if (g.Kind == Peak)
            {
                // Einzelberg: Grate strahlen vom Gipfel aus (Spornrücken), dazwischen Kare/Täler
                float th = MathF.Atan2(across, along), rr = MathF.Sqrt(along * along + across * across);
                // Umriss aus Rauschen über den Umfang (kein Stern): einige längere Rücken, dazwischen Buchten
                // Rauschen über die Fläche statt über den Winkel: Winkelrauschen erzeugt Speichen und einen Krater in der Mitte
                float sf = 1.3f / g.Width;
                float spur = _hill.Fbm(along * sf + k * 4.1f + g.Phase, across * sf - k * 2.3f, 2);
                float rad = g.Width * (0.8f + 0.55f * Math.Clamp(0.5f + 0.8f * spur, 0f, 1f));
                // innen: Grate laufen nicht bis zum Fuß gleich, das Rauschen auf dem Abstand zerfranst die Flanke
                rr *= 1f + 0.12f * _ridge2.Get(along * 0.004f + k, across * 0.004f);
                _ = th;
                d = rr / rad;
                prof = 1.7f;
            }
            else
            {
                float half = g.Len * 0.5f;
                float ac = across - g.Bend * along * along / half;
                float wid = g.Width * (0.8f + 0.4f * (0.5f + 0.5f * _hillMask.Get(along * 0.0015f + k * 7, across * 0.0015f + 3.3f)));
                // ausgefranster Umriss mit Seitenrücken statt gleichmäßiger Kapsel
                float lobe = _hill.Fbm(along * 0.0042f + k * 13.1f, ac * 0.0021f - k * 5.7f, 3);
                wid *= 0.75f + 0.5f * Math.Clamp(0.5f + 0.7f * lobe, 0f, 1f);
                float ua = MathF.Abs(along) / (half * (1f + 0.15f * _hillMask.Get(ac * 0.004f + k * 3.1f, along * 0.002f + 9.4f))), ub = MathF.Abs(ac) / wid;
                // Kette: lange Grate, Enden laufen über ein Drittel der Länge aus; Massiv: rundlicher Block
                float p = g.Kind == Chain ? 3.2f : 2.2f;
                d = MathF.Pow(MathF.Pow(ua, p) + MathF.Pow(ub, p), 1f / p);
                prof = g.Kind == Chain ? 1.4f : 1.3f;
                // Seitengrate und Quertäler an den Flanken (quer zur Kammlinie, ~300 m Abstand, unregelmäßig)
                float spurN = 0.5f + 0.8f * _hill.Fbm(along * 0.0048f + k * 9.1f, ac * 0.0012f - 4.2f, 2);
                flankCut = (g.Kind == Chain ? 0.6f : 0.35f) * (1f - Math.Clamp(spurN, 0f, 1f)) * Smooth(0.12f, 0.65f, ub);
            }
            float m = Smooth(1f, g.Kind == Peak ? 0f : 0.12f, d);
            // Vorberge: Hügelgürtel um das Gebirge, läuft weich ins Flachland aus
            float foot = Smooth(2.1f, 0.8f, d);
            h += foot * 50f * (0.35f + 0.65f * (0.5f + 0.5f * _hill.Fbm(wx * 0.003f + 17f, wz * 0.003f, 4)));
            if (m <= 0) continue;
            float rid = Ridged(k == 0 ? _ridge : _ridge2, wx * 0.0016f, wz * 0.0016f, 5);
            // grobe Gratstruktur (verzerrt, Wellenlänge ~1 km): verzweigte Haupt- und Seitengrate, dazwischen Kare und Täler
            float qx = wx + 300f * _warpB.Fbm(wx * 0.0011f + k * 5f, wz * 0.0011f, 2), qz = wz + 300f * _warpA.Fbm(wx * 0.0011f, wz * 0.0011f - k * 5f, 2);
            float ridLow = Ridged(k == 0 ? _ridge2 : _ridge, qx * 0.00085f + 40f, qz * 0.00085f, 3);
            float hh = g.Kind == Peak
                ? MathF.Pow(m, prof) * g.Height * (0.4f + 0.55f * ridLow + 0.3f * rid)
                : MathF.Pow(m, prof) * g.Height * (0.25f + 0.6f * ridLow + 0.45f * rid);
            hh *= 1f - flankCut;
            h += hh;
            mtn = MathF.Max(mtn, m);
        }
        // Großräumiges Gefälle vom Gebirge zu den Talausgängen (die Welt entwässert dorthin)
        h += _tilt * ((x - _tiltX) * _tiltDx + (z - _tiltZ) * _tiltDz);
        // Feine Unebenheit
        h += 2.5f * _detail.Fbm(x * 0.012f, z * 0.012f, 3);
        // Randwall als Weltgrenze, offen an den Talausgängen
        float e = MathF.Max(MathF.Abs(x), MathF.Abs(z)) / Half;
        float gate = GateFactor(x, z);
        // Randwall als natürliches Bergland (Bild-QS): Beginn und Höhe schwanken, Kammlinie mit Gipfeln und Sätteln statt Tafelwand
        float ej = e + 0.035f * _hillMask.Fbm(x * 0.0016f + 77f, z * 0.0016f - 31f, 3);
        float rr0 = MathF.Max(0f, ej - 0.85f);
        float rimRid = Ridged(_ridge2, x * 0.0021f + 55f, z * 0.0021f - 13f, 4);
        float rim = rr0 > 0 ? rr0 * rr0 * 5000f * (0.55f + 0.8f * rimRid) * (1f - 0.6f * gate) + Smooth(0.85f, 0.95f, ej) * 45f * rimRid * (1f - gate) : 0f;
        h -= gate * 18f * Smooth(0.55f, 1f, e);

        return (h + rim, mtn, rim);
    }

    // ───────── Abfluss ─────────

    static readonly int[] DI = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] DJ = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static readonly float[] DL = { 1, 1, 1, 1, 1.41421356f, 1.41421356f, 1.41421356f, 1.41421356f };

    int[] _order = Array.Empty<int>();
    float[] _rough;
    /// <summary>Gelände plus leichte Unebenheit für die Wasserwege: Flüsse in Ebenen schlängeln sich statt gerade zu laufen.</summary>
    float Hr(int c) => H[c] + _rough[c] * (1f + 3f * Mountain[c]);
    float[] _rimAdd;
    bool IsRim(int i, int j) => MathF.Max(MathF.Abs(i - (M - 1) * 0.5f), MathF.Abs(j - (M - 1) * 0.5f)) / ((M - 1) * 0.5f) >= RimStart;
    public const float RimStart = 0.88f;

    /// <summary>
    /// Senken bis zum Überlauf füllen (Priority-Flood mit kleinem Gefälle), Abflussrichtung nach steilstem Gefälle
    /// auf der gefüllten Fläche, Einzugsgebiete aufsummieren. Danach hat jede Zelle einen Weg zum Rand, der nie steigt.
    /// </summary>
    void Hydrology()
    {
        int n = M * M;
        var done = new bool[n];
        var pq = new PriorityQueue<int, float>(n / 8);
        _order = new int[n];
        int cnt = 0;
        // Abfluss aus der Welt: Kartenrand und der Randwall (ab 88 % des Halbmessers). Der Wall staut kein Wasser auf,
        // Flüsse verlassen die Welt durch eine Schlucht im Wall (CutGorges).
        for (int j = 0; j < M; j++)
            for (int i = 0; i < M; i++)
            {
                int c = j * M + i;
                if (!IsRim(i, j)) continue;
                done[c] = true; Fill[c] = Hr(c) - _rimAdd[c]; pq.Enqueue(c, Fill[c]);
            }
        while (pq.TryDequeue(out int c, out _))
        {
            _order[cnt++] = c;
            int ci = c % M, cj = c / M;
            for (int k = 0; k < 8; k++)
            {
                int ni = ci + DI[k], nj = cj + DJ[k];
                if (ni < 0 || nj < 0 || ni >= M || nj >= M) continue;
                int nc = nj * M + ni;
                if (done[nc]) continue;
                done[nc] = true;
                Fill[nc] = MathF.Max(Hr(nc), Fill[c] + Eps * DL[k]);
                pq.Enqueue(nc, Fill[nc]);
            }
        }
        // Abfluss: steilstes Gefälle auf der gefüllten Fläche
        Parallel.For(0, M, j =>
        {
            for (int i = 0; i < M; i++)
            {
                int c = j * M + i;
                if (IsRim(i, j)) { Down[c] = -1; continue; }
                int best = -1; float bs = 0;
                for (int k = 0; k < 8; k++)
                {
                    int nc = (j + DJ[k]) * M + i + DI[k];
                    float s = (Fill[c] - Fill[nc]) / DL[k];
                    if (s > bs) { bs = s; best = nc; }
                }
                Down[c] = best;
            }
        });
        // Einzugsgebiete: von hoch nach tief
        // Niederschlag: im Gebirge Steigungsregen (bis 4-fach), auf dem Randwall (Kulisse) kaum → Quellen liegen im Gebirge
        for (int k = 0; k < n; k++) Acc[k] = IsRim(k % M, k / M) ? C * C * 0.1f : C * C * (1f + 3f * Mountain[k]);
        for (int k = n - 1; k >= 0; k--)
        {
            int c = _order[k];
            if (Down[c] >= 0) Acc[Down[c]] += Acc[c];
        }
    }

    public const int Iterations = 24;

    void StreamPower()
    {
        int n = M * M;
        for (int k = 0; k < n; k++)
        {
            int c = _order[k], d = Down[c];
            if (d < 0) continue;
            if (H[d] >= H[c]) continue;              // Senke oder Seeboden: dort wird abgelagert, nicht gegraben
            int ci = c % M, cj = c / M, di = d % M, dj = d / M;
            float dist = (ci != di && cj != dj ? 1.41421356f : 1f) * C;
            float k0 = 0.0010f + 0.0050f * Mountain[c];
            float f = k0 * MathF.Sqrt(Acc[c]) / dist;
            H[c] = (H[c] + f * H[d]) / (1f + f);
        }
    }

    /// <summary>
    /// Abtrag eines Erosionsschritts im Gebirge auf die Nachbarn verteilen: aus schnurgeraden Ein-Zellen-Rinnen entlang
    /// der Rasterachsen werden breitere Täler (gegen die „Speichen“, Bild-QS).
    /// </summary>
    void WidenChannels(float[] before)
    {
        int n = M * M;
        var d = new float[n];
        for (int c = 0; c < n; c++) d[c] = H[c] - before[c];
        for (int p = 0; p < 2; p++)
        {
            var o = (float[])d.Clone();
            Parallel.For(1, M - 1, j =>
            {
                for (int i = 1; i < M - 1; i++)
                {
                    int c = j * M + i;
                    float w = Smooth(0.03f, 0.3f, Mountain[c]);
                    if (w <= 0) continue;
                    float avg = (o[c - 1] + o[c + 1] + o[c - M] + o[c + M]) * 0.15f + (o[c - M - 1] + o[c - M + 1] + o[c + M - 1] + o[c + M + 1]) * 0.1f;
                    d[c] = o[c] + (avg - o[c]) * w;
                }
            });
        }
        for (int c = 0; c < n; c++) H[c] = before[c] + d[c];
    }

    /// <summary>
    /// Rasterrinnen glätten: der D8-Abfluss gräbt im Gebirge schnurgerade Ein-Zellen-Rinnen entlang der Rasterachsen
    /// (in der Karte als feine Strahlen sichtbar, Bild-QS). Gewichtet nach Gebirgsanteil weichzeichnen; Grate und
    /// Rinnen im Spiel kommen aus dem Feinrelief (LandWater.LandHeight).
    /// </summary>
    void SoftenChannels(int passes)
    {
        for (int p = 0; p < passes; p++)
        {
            var o = (float[])H.Clone();
            Parallel.For(1, M - 1, j =>
            {
                for (int i = 1; i < M - 1; i++)
                {
                    int c = j * M + i;
                    float w = 0.7f * Smooth(0.05f, 0.5f, Mountain[c]);
                    if (w <= 0) continue;
                    float avg = (o[c - 1] + o[c + 1] + o[c - M] + o[c + M]) * 0.15f + (o[c - M - 1] + o[c - M + 1] + o[c + M - 1] + o[c + M + 1]) * 0.1f;
                    H[c] = o[c] + (avg / 1f - o[c] * 1f) * w;
                }
            });
        }
    }

    /// <summary>Hangkriechen: rundet Kuppen und Talflanken ab (stärker im Flachland).</summary>
    void Diffuse(int passes)
    {
        int n = M * M;
        for (int p = 0; p < passes; p++)
        {
            var o = (float[])H.Clone();
            Parallel.For(1, M - 1, j =>
            {
                for (int i = 1; i < M - 1; i++)
                {
                    int c = j * M + i;
                    float avg = (o[c - 1] + o[c + 1] + o[c - M] + o[c + M]) * 0.25f;
                    H[c] = o[c] + (avg - o[c]) * (0.35f - 0.25f * Mountain[c]);
                }
            });
        }
    }

    /// <summary>Täler entlang der Abflussbahnen auswaschen: Tiefe wächst mit dem Einzugsgebiet, Hänge laufen V-förmig aus.</summary>
    void CarveValleys(float strength)
    {
        int n = M * M;
        var v = new float[n];
        for (int c = 0; c < n; c++)
        {
            float a = Acc[c];
            if (a < 4e4f) continue;
            float steep = 1f + 1.5f * Mountain[c];
            v[c] = MathF.Min(28f, 5.5f * MathF.Log10(1f + a / 3e4f) * steep) * strength;
        }
        // Talflanken: Ausbreitung mit Abklingen (je Zelle 8 m)
        for (int it = 0; it < 14; it++)
        {
            var nv = (float[])v.Clone();
            Parallel.For(1, M - 1, j =>
            {
                for (int i = 1; i < M - 1; i++)
                {
                    int c = j * M + i;
                    float m = nv[c];
                    float fall = 0.80f + 0.1f * Mountain[c];
                    m = MathF.Max(m, v[c - 1] * fall); m = MathF.Max(m, v[c + 1] * fall);
                    m = MathF.Max(m, v[c - M] * fall); m = MathF.Max(m, v[c + M] * fall);
                    nv[c] = m;
                }
            });
            v = nv;
        }
        for (int c = 0; c < n; c++) H[c] -= v[c];
    }

    /// <summary>Hänge steiler als die natürliche Böschung rutschen ab (Fels bis etwa 50°, sonst 35°).</summary>
    void Talus(int passes)
    {
        int n = M * M;
        for (int p = 0; p < passes; p++)
        {
            var d = new float[n];
            for (int j = 1; j < M - 1; j++)
                for (int i = 1; i < M - 1; i++)
                {
                    int c = j * M + i;
                    float maxDrop = C * (0.7f + 0.5f * Mountain[c]);
                    for (int k = 0; k < 4; k++)
                    {
                        int nc = (j + DJ[k]) * M + i + DI[k];
                        float diff = H[c] - H[nc] - maxDrop;
                        if (diff > 0) { d[c] -= diff * 0.25f; d[nc] += diff * 0.25f; }
                    }
                }
            for (int c = 0; c < n; c++) H[c] += d[c];
        }
    }

    // ───────── Seen ─────────

    void FindLakes()
    {
        Array.Fill(LakeOf, (short)-1);
        int n = M * M;
        var seen = new bool[n];
        var stack = new Stack<int>();
        for (int s = 0; s < n; s++)
        {
            if (seen[s] || Fill[s] - Hr(s) < 0.4f) continue;
            var cells = new List<int>();
            float maxD = 0, maxF = 0;
            seen[s] = true; stack.Push(s);
            while (stack.Count > 0)
            {
                int c = stack.Pop(); cells.Add(c);
                maxD = MathF.Max(maxD, Fill[c] - Hr(c)); maxF = MathF.Max(maxF, Fill[c]);
                int ci = c % M, cj = c / M;
                for (int k = 0; k < 4; k++)
                {
                    int ni = ci + DI[k], nj = cj + DJ[k];
                    if (ni < 0 || nj < 0 || ni >= M || nj >= M) continue;
                    int nc = nj * M + ni;
                    if (seen[nc] || Fill[nc] - Hr(nc) < 0.4f) continue;
                    seen[nc] = true; stack.Push(nc);
                }
            }
            float area = cells.Count * C * C;
            if (area >= 6000f && maxD >= 2.0f && Lakes.Count < short.MaxValue)
            {
                var lk = new LakeBody { Level = maxF, MaxDepth = maxD, AreaM2 = area };
                double sx = 0, sz = 0;
                foreach (int c in cells) { LakeOf[c] = (short)Lakes.Count; lk.Cells.Add(c); sx += c % M; sz += c / M; Fill[c] = maxF; }
                lk.Cx = -Half + (float)(sx / cells.Count) * C; lk.Cz = -Half + (float)(sz / cells.Count) * C;
                Lakes.Add(lk);
            }
            else
            {
                // Kleine Mulden werden eingeebnet (Schwemmland), kein Tümpel im Hang
                foreach (int c in cells) H[c] = Fill[c] - 0.05f;
            }
        }
        // Abfluss je See: dorthin, wohin der Wasserweg den See verlässt
        foreach (var lk in Lakes)
        {
            int li = Lakes.IndexOf(lk);
            foreach (int c in lk.Cells)
            {
                int d = Down[c];
                if (d >= 0 && LakeOf[d] != li) { lk.OutletCell = d; break; }
                if (d < 0) { lk.OutletCell = c; break; }
            }
        }
    }

    // ───────── Flüsse ─────────

    void TraceRivers()
    {
        int n = M * M;
        var riverAt = new int[n];
        Array.Fill(riverAt, -1);
        // Quellen: Zellen über der Bachschwelle, deren Zuflüsse alle darunter liegen
        var hasUp = new bool[n];
        for (int c = 0; c < n; c++)
            if (Acc[c] >= BrookArea && Down[c] >= 0 && Acc[Down[c]] >= BrookArea) hasUp[Down[c]] = true;
        // Seeabflüsse sind ebenfalls Quellen
        var sources = new List<int>();
        for (int c = 0; c < n; c++)
            if (Acc[c] >= BrookArea && !hasUp[c] && LakeOf[c] < 0) sources.Add(c);
        foreach (var lk in Lakes) if (lk.OutletCell >= 0 && LakeOf[lk.OutletCell] < 0 && Acc[lk.OutletCell] >= BrookArea) sources.Add(lk.OutletCell);
        // Längste Läufe zuerst (nach Einzugsgebiet an der Quelle absteigend wäre falsch: höchste Quelle zuerst)
        sources.Sort((a, b) => Fill[b].CompareTo(Fill[a]));
        foreach (int s in sources)
        {
            if (riverAt[s] >= 0) continue;
            var rp = new RiverPath();
            int idx = Rivers.Count;
            int c = s;
            float lastLevel = float.MaxValue;
            while (true)
            {
                if (LakeOf[c] >= 0) { rp.EndsInLake = LakeOf[c]; AddPoint(rp, c, ref lastLevel); break; }
                if (riverAt[c] >= 0) { rp.JoinsRiver = riverAt[c]; AddPoint(rp, c, ref lastLevel); break; }
                riverAt[c] = idx;
                AddPoint(rp, c, ref lastLevel);
                rp.Catchment = Acc[c];
                if (Down[c] < 0) { rp.ReachesEdge = true; break; }
                c = Down[c];
            }
            if (rp.Count >= 3) { Smooth(rp); Incise(rp); Rivers.Add(rp); }
            else foreach (var k in new List<int>()) { }
        }
    }

    void AddPoint(RiverPath rp, int c, ref float last)
    {
        float lvl = MathF.Min(last, LakeOf[c] >= 0 ? Lakes[LakeOf[c]].Level : Fill[c]);
        last = lvl;
        rp.X.Add(-Half + (c % M) * C); rp.Z.Add(-Half + (c / M) * C);
        rp.Level.Add(lvl);
        float a = Acc[c];
        rp.Width.Add(Math.Clamp(1.4f + 2.6f * MathF.Sqrt(a / 1e6f), 1.4f, 18f));
    }

    /// <summary>
    /// Wasserspiegel unter die Talaue legen (QS: Fluss mit Uferböschung statt bündig): Bäche ~0,4 m, Flüsse bis 1,6 m.
    /// Ab der Quelle auf 80 m eingeblendet, an einer Seemündung nie unter den Seespiegel. Bleibt fallend, weil Breite und
    /// Einblendung flussab nur wachsen.
    /// </summary>
    static void Incise(RiverPath rp)
    {
        float end = rp.EndsInLake >= 0 ? rp.Level[^1] : float.MinValue, dist = 0;
        for (int k = 0; k < rp.Count; k++)
        {
            if (k > 0) dist += MathF.Sqrt((rp.X[k] - rp.X[k - 1]) * (rp.X[k] - rp.X[k - 1]) + (rp.Z[k] - rp.Z[k - 1]) * (rp.Z[k] - rp.Z[k - 1]));
            float inc = Math.Clamp(0.3f + 0.07f * rp.Width[k], 0.3f, 1.6f) * MathF.Min(1f, dist / 80f);
            rp.Level[k] = MathF.Max(rp.Level[k] - inc, end);
        }
        for (int k = 1; k < rp.Count; k++) rp.Level[k] = MathF.Min(rp.Level[k], rp.Level[k - 1]);
    }

    /// <summary>Treppen des Rasters glätten (Chaikin). Wasserspiegel und Breite werden mitgeteilt und bleiben fallend.</summary>
    static void Smooth(RiverPath rp)
    {
        // Wasserspiegel durchgehend fallend statt flacher Stufen mit Absätzen (QS W-2): zwischen den Anfängen der
        // flachen Abschnitte linear verteilen. Jeder Wert bleibt ≤ dem bisherigen, also nie über dem Gelände.
        {
            int n = rp.Count;
            var knots = new List<int> { 0 };
            for (int k = 1; k < n; k++) if (rp.Level[k] < rp.Level[k - 1] - 1e-4f) knots.Add(k);
            var dist = new float[n];
            for (int k = 1; k < n; k++) dist[k] = dist[k - 1] + MathF.Sqrt((rp.X[k] - rp.X[k - 1]) * (rp.X[k] - rp.X[k - 1]) + (rp.Z[k] - rp.Z[k - 1]) * (rp.Z[k] - rp.Z[k - 1]));
            for (int q = 0; q + 1 < knots.Count; q++)
            {
                int a = knots[q], b = knots[q + 1];
                float la = rp.Level[a], lb = rp.Level[b], span = MathF.Max(dist[b] - dist[a], 1e-3f);
                for (int k = a + 1; k < b; k++) rp.Level[k] = MathF.Min(rp.Level[k], la + (lb - la) * (dist[k] - dist[a]) / span);
            }
        }
        for (int it = 0; it < 2; it++)
        {
            int n = rp.Count;
            var x = new List<float> { rp.X[0] }; var z = new List<float> { rp.Z[0] };
            var l = new List<float> { rp.Level[0] }; var w = new List<float> { rp.Width[0] };
            for (int k = 0; k < n - 1; k++)
            {
                foreach (float t in new[] { 0.25f, 0.75f })
                {
                    x.Add(rp.X[k] + (rp.X[k + 1] - rp.X[k]) * t); z.Add(rp.Z[k] + (rp.Z[k + 1] - rp.Z[k]) * t);
                    l.Add(rp.Level[k] + (rp.Level[k + 1] - rp.Level[k]) * t); w.Add(rp.Width[k] + (rp.Width[k + 1] - rp.Width[k]) * t);
                }
            }
            x.Add(rp.X[n - 1]); z.Add(rp.Z[n - 1]); l.Add(rp.Level[n - 1]); w.Add(rp.Width[n - 1]);
            rp.X.Clear(); rp.X.AddRange(x); rp.Z.Clear(); rp.Z.AddRange(z);
            rp.Level.Clear(); rp.Level.AddRange(l); rp.Width.Clear(); rp.Width.AddRange(w);
        }
    }

    /// <summary>Flüsse, die den Randwall erreichen, schneiden eine Schlucht bis zum Kartenrand (Wasser fällt weiter).</summary>
    void CutGorges()
    {
        foreach (var rp in Rivers)
        {
            if (!rp.ReachesEdge) continue;
            float x = rp.X[^1], z = rp.Z[^1], lvl = rp.Level[^1];
            // Richtung nach außen: zur nächsten Kartenkante
            float dx = 0, dz = 0;
            if (MathF.Abs(x) >= MathF.Abs(z)) dx = MathF.Sign(x); else dz = MathF.Sign(z);
            float w = rp.Width[^1];
            while (MathF.Abs(x) < Half && MathF.Abs(z) < Half)
            {
                x += dx * C; z += dz * C; lvl -= 0.05f * C;
                rp.X.Add(x); rp.Z.Add(z); rp.Level.Add(lvl); rp.Width.Add(w);
                int i0 = (int)MathF.Round((x + Half) / C), j0 = (int)MathF.Round((z + Half) / C);
                for (int o = -16; o <= 16; o++)
                {
                    int i = i0 + (dz != 0 ? o : 0), j = j0 + (dx != 0 ? o : 0);
                    if (i < 0 || j < 0 || i >= M || j >= M) continue;
                    int c = j * M + i;
                    float bed = lvl - 1.5f + MathF.Abs(o) * MathF.Abs(o) * 0.3f;   // Kerbtal, weit offen (kein Schlitz, Flanken ≤ 1:0,8)
                    if (H[c] > bed) { H[c] = bed; Fill[c] = MathF.Max(bed, lvl); }
                }
            }
        }
    }

    // ───────── Abfragen ─────────

    public float HeightAt(float x, float z) => Sample(H, x, z);

    /// <summary>
    /// Feinrelief im Gebirge (Grate, Rinnen, Rippen, Felsstufen), gleich für Spielgelände (2-m-Raster) und Karte,
    /// damit die Übersicht zeigt, was im Spiel steht. h = Grundhöhe an der Stelle (für die Felsstufen).
    /// </summary>
    float _hTop = -1f;
    public float RockDetail(float x, float z, float h)
    {
        if (Legacy25) return 0f;
        float m = MountainAt(x, z);
        if (m <= 0.05f) return 0f;
        float d = 0f;
        // Rippen und Rinnen (~220 m und ~90 m, verzerrt): Hangrinnen mit Graten dazwischen
        float wx = x + 90f * _warpA.Get(x * 0.003f + 3.1f, z * 0.003f), wz = z + 90f * _warpB.Get(x * 0.003f, z * 0.003f - 7.7f);
        // Grate mit gerundetem Kamm (weiches |n|): wo sich zwei Grate kreuzen, entsteht eine Kuppe, keine Nadel (QS Runde 22)
        float g1 = 1f - SoftAbs(_ridge.Get(wx * 0.0045f - 21f, wz * 0.0045f + 5f), 0.22f);
        float g2 = 1f - SoftAbs(_ridge2.Get(wx * 0.011f + 13f, wz * 0.011f - 2f), 0.18f);
        float g3 = 1f - MathF.Abs(_detail.Get(x * 0.03f + 17.3f, z * 0.03f - 4.1f));
        float a = Smooth(0.12f, 0.5f, m);   // schon an den unteren Flanken kräftig, nicht erst am Grat
        d += a * (g1 * g1 * 52f - 20f) + a * (g2 * g2 * 24f - 9f) + a * (g3 * g3 * 5f - 2f);   // Rinnen ~90 m kräftiger (QS Runde 5: Flanke glatt)
        // Gipfelzone: scharfe Grate, Zacken und Scharten statt glatter Kuppe (QS Runde 4)
        if (_hTop < 0) { float t = 0; foreach (var v in H) t = MathF.Max(t, v); _hTop = t; }
        float s = Smooth(0.45f, 0.85f, m) * Smooth(_hTop * 0.55f, _hTop * 0.85f, h);   // obere Gipfelzone, je Welt nach ihrer Gipfelhöhe
        if (s > 0f)
        {
            // breite Grate (~200 m) mit Scharten, dazu kleine Zacken; keine Felsnadeln
            float g4 = 1f - SoftAbs(_ridge2.Get(wx * 0.005f + 41f, wz * 0.005f - 9f), 0.12f);
            float g5 = 1f - SoftAbs(_detail.Get(wx * 0.018f - 7f, wz * 0.018f + 23f), 0.10f);
            d += s * (g4 * g4 * 34f - 14f) + s * (g5 * g5 * 9f - 4f);   // Grate mit runden Kämmen, keine Felsnadeln
            // Kuppel brechen (QS Runde 22): eine Seite der Gipfelzone tiefer (schief), dazu eine Scharte quer über den Gipfel
            float tilt = _warpA.Get(x * 0.0016f - 31f, z * 0.0016f + 12f);
            float notch = 1f - SoftAbs(_warpB.Get(wx * 0.0028f + 9f, wz * 0.0028f - 17f), 0.08f);
            d += s * (tilt * 26f - MathF.Pow(notch, 6f) * 30f);
        }
        // spitze Kegel der Grundform abrunden: wo die Großform rundum steil über ihre Umgebung (24 m) ragt, Spitze kappen
        if (m > 0.3f)
        {
            float h0 = HeightAt(x, z);
            float r24 = (HeightAt(x + 24f, z) + HeightAt(x - 24f, z) + HeightAt(x, z + 24f) + HeightAt(x, z - 24f)) * 0.25f;
            float r48 = (HeightAt(x + 34f, z + 34f) + HeightAt(x - 34f, z + 34f) + HeightAt(x + 34f, z - 34f) + HeightAt(x - 34f, z - 34f)) * 0.25f;
            float over = MathF.Max(h0 - r24 - 6f, (h0 - r48 - 12f) * 0.9f);
            if (over > 0f) d -= over * 0.85f * Smooth(0.3f, 0.6f, m);
        }
        // Felsstufen: in hohen Lagen terrassenartige Abbrüche (gequantelte Höhe weich gemischt)
        // Stufenhöhe schwankt in der Fläche (±14 m, Schritt 7–12 m), damit die flacheren Bänder nicht als Höhenlinie um den Berg laufen (QS Runde 22)
        float sh = 14f * _warpB.Get(x * 0.0035f + 51f, z * 0.0035f - 33f), step = 9.5f + 2.5f * _warpA.Get(x * 0.002f - 8f, z * 0.002f + 44f);
        float hh = h + d + sh, q = MathF.Floor(hh / step) * step, f = (hh - q) / step;
        d += (q + step * f * f * (3f - 2f * f) * 0.5f + step * f * 0.5f - hh) * 0.35f * a * m;   // weiche Stufen (keine senkrechten Sägezähne)
        return d;
    }
    static float SoftAbs(float v, float e) => MathF.Sqrt(v * v + e * e) - e;
    public float WaterAt(float x, float z) => Sample(Fill, x, z);
    public float MountainAt(float x, float z) => Sample(Mountain, x, z);

    float Sample(float[] a, float x, float z)
    {
        float fx = Math.Clamp((x + Half) / C, 0, M - 1.001f), fz = Math.Clamp((z + Half) / C, 0, M - 1.001f);
        int i = (int)fx, j = (int)fz; float u = fx - i, v = fz - j;
        int k = j * M + i;
        return (a[k] * (1 - u) + a[k + 1] * u) * (1 - v) + (a[k + M] * (1 - u) + a[k + M + 1] * u) * v;
    }

    // ───────── Stimmigkeitsprüfung ─────────

    /// <summary>Prüft die Regeln aus dem Weltplan. Gibt Verstöße als Text zurück (leer = stimmig).</summary>
    public List<string> Check()
    {
        var bad = new List<string>();
        for (int r = 0; r < Rivers.Count; r++)
        {
            var rp = Rivers[r];
            for (int k = 1; k < rp.Count; k++)
                if (rp.Level[k] > rp.Level[k - 1] + 1e-3f) { bad.Add($"Fluss {r} steigt bei Punkt {k} ({rp.Level[k - 1]:0.00} → {rp.Level[k]:0.00} m)"); break; }
            if (rp.JoinsRiver < 0 && rp.EndsInLake < 0 && !rp.ReachesEdge) bad.Add($"Fluss {r} endet im Nichts");
        }
        for (int l = 0; l < Lakes.Count; l++)
            if (Lakes[l].OutletCell < 0) bad.Add($"See {l} ohne Abfluss");
        // Wasser bleibt im Bett: Gelände neben dem Fluss (2,5 Breiten seitlich) nicht deutlich unter dem Wasserspiegel
        int spill = 0, tested = 0;
        foreach (var rp in Rivers)
            for (int k = 1; k < rp.Count - 1; k += 3)
            {
                float dx = rp.X[k + 1] - rp.X[k - 1], dz = rp.Z[k + 1] - rp.Z[k - 1];
                float len = MathF.Sqrt(dx * dx + dz * dz); if (len < 1e-3f) continue;
                float nx = -dz / len, nz = dx / len, off = MathF.Max(12f, rp.Width[k] * 2.5f);
                foreach (int sgn in new[] { -1, 1 })
                {
                    float x = rp.X[k] + nx * off * sgn, z = rp.Z[k] + nz * off * sgn;
                    if (MathF.Abs(x) > Half - 2 * C || MathF.Abs(z) > Half - 2 * C) continue;
                    tested++;
                    if (WaterAt(x, z) < rp.Level[k] - 1.0f) spill++;
                }
            }
        if (tested > 0 && spill > tested * 0.03f) bad.Add($"Uferprüfung: {spill} von {tested} Uferpunkten liegen mehr als 1 m unter dem Wasserspiegel");
        return bad;
    }

    /// <summary>
    /// Formmesswerte je Regel (QS B18): Rasterrinnen im Gebirge, Ringstreuung um den Hauptgipfel (Kegelform),
    /// kleinstes Flussgefälle, Randkamm (Höhenstreuung und Steilheit). Werte auf dem Gelände wie im Spiel (mit Feinrelief).
    /// </summary>
    public List<(string rule, string value, bool ok)> ShapeMetrics()
    {
        var res = new List<(string, string, bool)>();
        var G = new float[M * M];
        for (int c = 0; c < M * M; c++) G[c] = H[c] + RockDetail(-Half + (c % M) * C, -Half + (c / M) * C, H[c]);
        // 1) Rasterrinnen: Ein-Zellen-Kerben (>1,5 m unter beiden Nachbarn einer Achse) im Gebirge
        int mc = 0, notch = 0;
        for (int j = 2; j < M - 2; j++)
            for (int i = 2; i < M - 2; i++)
            {
                int c = j * M + i;
                if (Mountain[c] < 0.3f) continue;
                mc++;
                if (G[c] < MathF.Min(G[c - 1], G[c + 1]) - 1.5f || G[c] < MathF.Min(G[c - M], G[c + M]) - 1.5f) notch++;
            }
        float notchPct = mc > 0 ? 100f * notch / mc : 0;
        res.Add(("Rasterrinnen im Gebirge ≤ 2 %", $"{notchPct:0.0} % von {mc} Zellen", notchPct <= 2f));
        // 2) Kegelform: Höhenstreuung auf Ringen um den höchsten Punkt (150–450 m); ein glatter Kegel streut kaum
        int top = 0; for (int c = 1; c < M * M; c++) if (G[c] > G[top]) top = c;
        float tx = -Half + (top % M) * C, tz = -Half + (top / M) * C, sum = 0; int rings = 0;
        for (float r = 150; r <= 450; r += 50)
        {
            float mean = 0, sq = 0; int cnt = 0;
            for (int q = 0; q < 48; q++)
            {
                float a = q * MathF.Tau / 48f, x = tx + MathF.Cos(a) * r, z = tz + MathF.Sin(a) * r;
                if (MathF.Abs(x) > Half * 0.85f || MathF.Abs(z) > Half * 0.85f) continue;
                int ci = Math.Clamp((int)MathF.Round((x + Half) / C), 0, M - 1), cj = Math.Clamp((int)MathF.Round((z + Half) / C), 0, M - 1);
                float v = G[cj * M + ci]; mean += v; sq += v * v; cnt++;
            }
            if (cnt < 24) continue;
            mean /= cnt; sum += MathF.Sqrt(MathF.Max(0, sq / cnt - mean * mean)); rings++;
        }
        float ringStd = rings > 0 ? sum / rings : 0;
        res.Add(("Kein Kegel: Ringstreuung um den Hauptgipfel ≥ 15 m", $"{ringStd:0} m", ringStd >= 15f));
        // 3) Flüsse: nie steigend, kleinstes mittleres Gefälle eines Laufs
        float minGrad = float.MaxValue; int rising = 0;
        foreach (var rp in Rivers)
        {
            float len = 0;
            for (int k = 1; k < rp.Count; k++) { len += MathF.Sqrt((rp.X[k] - rp.X[k - 1]) * (rp.X[k] - rp.X[k - 1]) + (rp.Z[k] - rp.Z[k - 1]) * (rp.Z[k] - rp.Z[k - 1])); if (rp.Level[k] > rp.Level[k - 1] + 1e-3f) rising++; }
            if (len > 200) minGrad = MathF.Min(minGrad, (rp.Level[0] - rp.Level[^1]) / len * 1000f);
        }
        res.Add(("Flüsse fallen (steigende Punkte 0), kleinstes Gefälle", $"steigend {rising}, kleinstes {(minGrad == float.MaxValue ? 0 : minGrad):0.0} ‰", rising == 0));
        // 4) Randkamm: Höhenstreuung entlang des Kamms (≥ 12 m = Gipfel und Sättel statt Tafel) und größte Steigung
        float rm = 0, rsq = 0; int rn = 0; var slopes = new List<float>();
        for (int q = 0; q < 4 * (M - 1); q += 2)
        {
            int side = q / (M - 1), t = q % (M - 1), e = (int)(0.06f * (M - 1));
            int i = side switch { 0 => t, 1 => M - 1 - e, 2 => M - 1 - t, _ => e }, j = side switch { 0 => e, 1 => t, 2 => M - 1 - e, _ => M - 1 - t };
            if (i < 1 || j < 1 || i >= M - 1 || j >= M - 1) continue;
            int c = j * M + i; float v = G[c]; rm += v; rsq += v * v; rn++;
            float sx = (G[c + 1] - G[c - 1]) / (2 * C), sz = (G[c + M] - G[c - M]) / (2 * C);
            slopes.Add(MathF.Sqrt(sx * sx + sz * sz));
        }
        slopes.Sort(); float rmax = slopes.Count > 0 ? slopes[(int)(slopes.Count * 0.98f)] : 0;
        rm /= MathF.Max(rn, 1); float rstd = MathF.Sqrt(MathF.Max(0, rsq / MathF.Max(rn, 1) - rm * rm));
        res.Add(("Randkamm unregelmäßig (Höhenstreuung ≥ 12 m), keine Wand (98 % der Steigungen ≤ 1,2)", $"Streuung {rstd:0} m, Steigung 98 % {rmax:0.00}", rstd >= 12f && rmax <= 1.2f));
        // 5) Keine Felsnadeln in der Gipfelzone (QS Runde 22): Spitze, die rundum steil abfällt (24 m: ≥ 18 m, 48 m: ≥ 36 m)
        float gTop = 0; foreach (var v in G) gTop = MathF.Max(gTop, v);
        int needles = 0;
        for (int j = 8; j < M - 8; j++)
            for (int i = 8; i < M - 8; i++)
            {
                int c = j * M + i;
                if (Mountain[c] < 0.3f || G[c] < gTop * 0.55f) continue;
                bool max = true;
                for (int dj = -3; dj <= 3 && max; dj++) for (int di = -3; di <= 3; di++) if ((di | dj) != 0 && G[c + dj * M + di] > G[c]) { max = false; break; }
                if (!max) continue;
                float r3 = 0, r6 = 0;
                for (int k = 0; k < 16; k++)
                {
                    float an = k * MathF.Tau / 16;
                    r3 += G[(j + (int)MathF.Round(3 * MathF.Sin(an))) * M + i + (int)MathF.Round(3 * MathF.Cos(an))];
                    r6 += G[(j + (int)MathF.Round(6 * MathF.Sin(an))) * M + i + (int)MathF.Round(6 * MathF.Cos(an))];
                }
                if (G[c] - r3 / 16 >= 18f && G[c] - r6 / 16 >= 36f) needles++;
            }
        res.Add(("Keine Felsnadeln in der Gipfelzone (höchstens 1 Grathöcker je Welt)", $"{needles}", needles <= 1));
        return res;
    }

    public string Report()
    {
        float minH = float.MaxValue, maxH = float.MinValue;
        foreach (float h in H) { minH = MathF.Min(minH, h); maxH = MathF.Max(maxH, h); }
        int rivers = 0, brooks = 0; float len = 0;
        foreach (var r in Rivers)
        {
            if (r.IsRiver) rivers++; else brooks++;
            for (int k = 1; k < r.Count; k++) len += MathF.Sqrt((r.X[k] - r.X[k - 1]) * (r.X[k] - r.X[k - 1]) + (r.Z[k] - r.Z[k - 1]) * (r.Z[k] - r.Z[k - 1]));
        }
        float lakeArea = 0; foreach (var l in Lakes) lakeArea += l.AreaM2;
        return $"Landschaft: Höhe {minH:0}–{maxH:0} m, Gebirgszüge {_ranges.Count}, Talausgänge {Gates.Count}, Flüsse {rivers}, Bäche {brooks}, Gewässerlänge {len / 1000f:0.0} km, Seen {Lakes.Count} ({lakeArea / 1e4f:0.0} ha)";
    }
}
