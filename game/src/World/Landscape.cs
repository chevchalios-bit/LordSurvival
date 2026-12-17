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

    sealed class RangeDef { public float Cx, Cz, Dx, Dz, Len, Width, Height; }

    /// <summary>ab ls-gen-3.2: kein Randwall, das Gelände läuft in den letzten 384 m flach aus (wie das Vorbild: flacher Rand + Strahlungszone), Schluchten zum Rand mit Böschung statt senkrechter Wände.</summary>
    public readonly bool SoftRim;
    public const float SoftRimWidth = 384f;

    /// <summary>ab ls-gen-3.3: Hangbegrenzung. Kein Hang wird steiler als SlopeBaseDeg bis SlopeBaseDeg + SlopeMountainDeg (Flachland bis Hochgebirge) im 8-m-Raster;
    /// die Erosion arbeitet damit, statt nachträglich Wände abzuschneiden (Lord 17.12.: Geländewände mit 60–80° darf es in keiner Welt geben).</summary>
    public readonly bool SlopeLimit;
    public const float SlopeBaseDeg = 27f, SlopeMountainDeg = 9f;

    public Landscape(ulong seedHash, float size, bool softRim = false, bool slopeLimit = false)
    {
        SoftRim = softRim; SlopeLimit = slopeLimit;
        Seed = Rng.Mix(seedHash, 0x1A4D5CA9E);
        Size = size; Half = size * 0.5f;
        M = (int)(size / C) + 1;
        _warpA = new Noise2(Seed ^ 0x01); _warpB = new Noise2(Seed ^ 0x02);
        _base = new Noise2(Seed ^ 0x03); _hill = new Noise2(Seed ^ 0x04); _hillMask = new Noise2(Seed ^ 0x05);
        _ridge = new Noise2(Seed ^ 0x06); _ridge2 = new Noise2(Seed ^ 0x07); _detail = new Noise2(Seed ^ 0x08);
        H = new float[M * M]; Fill = new float[M * M]; Down = new int[M * M]; Acc = new float[M * M];
        LakeOf = new short[M * M]; Mountain = new float[M * M];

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
            StreamPower();
            if (it % 3 == 2) Talus(1);
            if (SlopeLimit) Relax(it == Iterations - 1 ? 300 : 4);
        }
        Diffuse(2);
        if (SlopeLimit) Relax(400);
        Hydrology();
        FindLakes();
        TraceRivers();
        CutGorges();
        if (SoftRim) { PlanH = (float[])H.Clone(); PlanMountain = (float[])Mountain.Clone(); FlattenRim(); }
    }

    // ───────── Großform ─────────

    void PlanRanges(Rng r)
    {
        // Hauptzug abseits der Kartenmitte (dort liegt das Startgebiet im Buchenwald)
        int count = r.Chance(0.55) ? 2 : 1;
        float a0 = r.Range(0, MathF.PI * 2);
        for (int k = 0; k < count; k++)
        {
            float side = a0 + (k == 0 ? 0 : r.Range(MathF.PI * 0.6f, MathF.PI * 1.4f));
            float off = Size * (k == 0 ? r.Range(0.24f, 0.33f) : r.Range(0.26f, 0.36f));
            float cx = MathF.Cos(side) * off, cz = MathF.Sin(side) * off;
            // Zug läuft ungefähr quer zur Richtung zur Mitte
            float dirA = side + MathF.PI / 2 + r.Range(-0.45f, 0.45f);
            _ranges.Add(new RangeDef
            {
                Cx = cx, Cz = cz, Dx = MathF.Cos(dirA), Dz = MathF.Sin(dirA),
                Len = Size * (k == 0 ? r.Range(0.55f, 0.8f) : r.Range(0.35f, 0.55f)),
                Width = Size * (k == 0 ? r.Range(0.13f, 0.18f) : r.Range(0.09f, 0.13f)),
                Height = k == 0 ? r.Range(300f, 380f) : r.Range(180f, 260f),
            });
            for (float t = -0.5f; t <= 0.5f; t += 0.25f)
                RangeAxis.Add((cx + MathF.Cos(dirA) * t * _ranges[^1].Len, cz + MathF.Sin(dirA) * t * _ranges[^1].Len));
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
            float wid = g.Width * (0.8f + 0.4f * (0.5f + 0.5f * _hillMask.Get(along * 0.0015f + k * 7, 3.3f)));
            float m = Smooth(1f, 0.15f, MathF.Abs(across) / wid) * Smooth(0.5f, 0.32f, MathF.Abs(along) / g.Len);
            // Vorberge: breiter Gürtel aus Hügeln um den Zug, läuft weich ins Flachland aus
            float foot = Smooth(2.6f, 0.7f, MathF.Abs(across) / wid) * Smooth(0.85f, 0.4f, MathF.Abs(along) / g.Len);
            h += foot * 50f * (0.35f + 0.65f * (0.5f + 0.5f * _hill.Fbm(wx * 0.003f + 17f, wz * 0.003f, 4)));
            if (m <= 0) continue;
            float rid = Ridged(k == 0 ? _ridge : _ridge2, wx * 0.0016f, wz * 0.0016f, 5);
            float hh = MathF.Pow(m, 1.4f) * (g.Height * (0.35f + 0.85f * rid));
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
        float rim = e > 0.86f ? (e - 0.86f) * (e - 0.86f) * 6500f * (1f - 0.6f * gate) : 0f;
        h -= gate * 18f * Smooth(0.55f, 1f, e);
        return (h + rim, mtn, rim);
    }

    /// <summary>
    /// Fernkulisse hinter dem Weltrand (ab 3.2, ohne Kollision): Gelände läuft vom Randwert in die flache Grundebene
    /// und bekommt mit der Entfernung wieder sanfte Hügel bis zum Horizont (wie das Vorbild: hinter der Strahlungszone sichtbares Land).
    /// edgeH = Geländehöhe am nächsten Randpunkt.
    /// </summary>
    public float FarHeight(float x, float z, float edgeH)
    {
        float d = MathF.Max(MathF.Abs(x), MathF.Abs(z)) - Half;
        if (d <= 0) return edgeH;
        float wx = x + 220f * _warpA.Fbm(x * 0.0009f, z * 0.0009f, 3);
        float wz = z + 220f * _warpB.Fbm(x * 0.0009f + 31.7f, z * 0.0009f - 12.3f, 3);
        float flat = 70f + 40f * _base.Fbm(wx * 0.00055f, wz * 0.00055f, 4) + _tilt * ((x - _tiltX) * _tiltDx + (z - _tiltZ) * _tiltDz) * (1f - Smooth(0f, 2000f, d));
        float hm = Smooth(-0.05f, 0.35f, _hillMask.Fbm(wx * 0.0007f + 5.1f, wz * 0.0007f, 3));
        flat += Smooth(300f, 1800f, d) * hm * (18f + 60f * (0.5f + 0.5f * _hill.Fbm(wx * 0.0012f, wz * 0.0012f, 4)));
        return edgeH + (flat - edgeH) * Smooth(0f, 384f, d);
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
        for (int k = 0; k < n; k++) Acc[k] = C * C;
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
            float k0 = 0.0010f + 0.0045f * Mountain[c];
            float f = k0 * MathF.Sqrt(Acc[c]) / dist;
            H[c] = (H[c] + f * H[d]) / (1f + f);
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

    /// <summary>ab 3.3: überschüssiges Gefälle über der Grenzneigung zwischen Nachbarzellen verteilen (Masse bleibt erhalten, Kuppen runden, Fuß füllt sich).
    /// Grenzwinkel wächst mit dem Gebirgsanteil, dazu ein wenig Rauschen, damit die Böschung nicht gleichmäßig wirkt.</summary>
    float[] _relaxTan;
    void Relax(int passes)
    {
        if (_relaxTan == null)
        {
            _relaxTan = new float[M * M];
            Parallel.For(0, M, j => { for (int i = 0; i < M; i++)
            {
                float rough = 0.94f + 0.12f * _detail.Get(i * C * 0.004f + 7f, j * C * 0.004f - 3f);
                _relaxTan[j * M + i] = MathF.Tan((SlopeBaseDeg + SlopeMountainDeg * Mountain[j * M + i]) * rough * (MathF.PI / 180f)) * C;
            } });
        }
        for (int p = 0; p < passes; p++)
        {
            float worst = 0f;
            for (int jj = 1; jj < M - 1; jj++)
            {
                int j = (p & 1) == 0 ? jj : M - 1 - jj;
                for (int ii = 1; ii < M - 1; ii++)
                {
                    int i = (p & 1) == 0 ? ii : M - 1 - ii;
                    int c = j * M + i;
                    float tan = _relaxTan[c] / C;
                    for (int k = 0; k < 8; k++)
                    {
                        int nc = (j + DJ[k]) * M + i + DI[k];
                        float diff = H[c] - H[nc] - tan * C * DL[k];
                        if (diff > 0f) { H[c] -= diff * 0.5f; H[nc] += diff * 0.5f; worst = MathF.Max(worst, diff); }
                        else
                        {
                            diff = H[nc] - H[c] - tan * C * DL[k];
                            if (diff > 0f) { H[nc] -= diff * 0.5f; H[c] += diff * 0.5f; worst = MathF.Max(worst, diff); }
                        }
                    }
                }
            }
            if (worst < 0.25f) break;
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
            if (rp.Count >= 3) { Smooth(rp); Rivers.Add(rp); }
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

    /// <summary>Treppen des Rasters glätten (Chaikin). Wasserspiegel und Breite werden mitgeteilt und bleiben fallend.</summary>
    static void Smooth(RiverPath rp)
    {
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

    /// <summary>
    /// ab 3.2, ganz am Schluss: Randzone (letzte SoftRimWidth m) weich in die Grundebene überführen. Alles davor (Erosion, Abfluss, Seen, Flüsse)
    /// läuft genau wie bis 3.1, das Innere der Welt bleibt dadurch gleich. Wasser in der Zone behält seine Tiefe anteilig und fällt nie.
    /// </summary>
    /// <summary>Gelände vor dem Abflachen des Randes (ab 3.2): Planung (Biomflecken) sieht dasselbe wie 3.1, damit das Innere gleich bleibt.</summary>
    public float[] PlanH, PlanMountain;

    void FlattenRim()
    {
        float a = 1f - SoftRimWidth / Half;
        float T(float x, float z) => Smooth(a, 1f, MathF.Max(MathF.Abs(x), MathF.Abs(z)) / Half);
        float Flat(float x, float z)
        {
            float wx = x + 220f * _warpA.Fbm(x * 0.0009f, z * 0.0009f, 3);
            float wz = z + 220f * _warpB.Fbm(x * 0.0009f + 31.7f, z * 0.0009f - 12.3f, 3);
            return 70f + 40f * _base.Fbm(wx * 0.00055f, wz * 0.00055f, 4) + _tilt * ((x - _tiltX) * _tiltDx + (z - _tiltZ) * _tiltDz)
                   + 2.5f * _detail.Fbm(x * 0.012f, z * 0.012f, 3) - GateFactor(x, z) * 18f;
        }
        // Flüsse zuerst (brauchen das alte Gelände): Spiegel behält den Abstand zum Gelände anteilig, fällt nie
        foreach (var rp in Rivers)
        {
            // Innere Punkte bleiben wie 3.1: oberhalb davon (Fluss kommt aus dem Randstreifen) nie tiefer als der Unterlauf, unterhalb fällt er weiter
            int lastIn = -1;
            for (int k = 0; k < rp.X.Count; k++) if (T(rp.X[k], rp.Z[k]) <= 0) lastIn = k;
            for (int k = 0; k < rp.X.Count; k++)
            {
                float t = T(rp.X[k], rp.Z[k]);
                if (t <= 0) continue;
                float g = Sample(H, rp.X[k], rp.Z[k]), f = Flat(rp.X[k], rp.Z[k]);
                float g2 = g + (f - g) * t;
                rp.Level[k] = MathF.Min(g2 + (rp.Level[k] - g) * (1f - t), g2 - 0.3f * t);
            }
            for (int k = Math.Min(lastIn, rp.X.Count - 1) - 1; k >= 0; k--)
                if (T(rp.X[k], rp.Z[k]) > 0) rp.Level[k] = MathF.Max(rp.Level[k], rp.Level[k + 1]);
            for (int k = Math.Max(lastIn + 1, 1); k < rp.X.Count; k++)
                rp.Level[k] = MathF.Min(rp.Level[k], rp.Level[k - 1]);
        }
        Parallel.For(0, M, j =>
        {
            float z = -Half + j * C;
            for (int i = 0; i < M; i++)
            {
                float x = -Half + i * C, t = T(x, z);
                if (t <= 0) continue;
                int c = j * M + i;
                float h2 = H[c] + (Flat(x, z) - H[c]) * t;
                Fill[c] = h2 + MathF.Max(0f, Fill[c] - H[c]) * (1f - t);
                H[c] = h2; Mountain[c] *= 1f - t;
            }
        });
        if (SlopeLimit)
        {
            // ab 3.3: das Überblenden von Gebirge in die Grundebene darf keine Wand ergeben; Hangbegrenzung nochmals, Wasser und Flussspiegel gehen mit
            var before = (float[])H.Clone();
            Relax(400);
            for (int c = 0; c < H.Length; c++) { float dh = H[c] - before[c]; if (dh != 0f) Fill[c] += dh; }
            foreach (var rp in Rivers)
            {
                for (int k = 0; k < rp.X.Count; k++)
                    if (T(rp.X[k], rp.Z[k]) > 0) rp.Level[k] += Sample(H, rp.X[k], rp.Z[k]) - Sample(before, rp.X[k], rp.Z[k]);
                for (int k = 1; k < rp.X.Count; k++) rp.Level[k] = MathF.Min(rp.Level[k], rp.Level[k - 1]);
            }
        }
        // Seen im Randstreifen: Spiegel nie über dem neuen Ufer (sonst läuft die Wasserfläche über flaches Land), trockene Zellen fallen heraus
        foreach (var lk in Lakes)
        {
            bool inZone = false, inner = false;
            foreach (int c in lk.Cells) { if (T(-Half + (c % M) * C, -Half + (c / M) * C) > 0) inZone = true; else inner = true; }
            if (!inZone) continue;
            int li = Lakes.IndexOf(lk);
            if (inner)
            {
                // See reicht ins Innere: Spiegel bleibt wie 3.1, das abgeflachte Ufer im Randstreifen bleibt knapp darüber
                foreach (int c in lk.Cells)
                    foreach (int nb in new[] { c - 1, c + 1, c - M, c + M })
                    {
                        if (nb < 0 || nb >= M * M || LakeOf[nb] == li || T(-Half + (nb % M) * C, -Half + (nb / M) * C) <= 0) continue;
                        if (H[nb] < lk.Level + 0.3f) { H[nb] = lk.Level + 0.3f; Fill[nb] = MathF.Max(Fill[nb], H[nb]); }
                    }
                continue;
            }
            for (int pass = 0; pass < 8; pass++)
            {
                float shore = float.MaxValue;
                foreach (int c in lk.Cells)
                {
                    int i = c % M, j = c / M;
                    foreach (int nb in new[] { c - 1, c + 1, c - M, c + M })
                    {
                        if (nb < 0 || nb >= M * M || (nb % M == 0 && i == M - 1) || (i == 0 && nb == c - 1)) continue;
                        if (LakeOf[nb] != li) shore = MathF.Min(shore, H[nb]);
                    }
                }
                float lvl = MathF.Min(lk.Level, shore - 0.1f);
                if (lvl >= lk.Level - 1e-4f) break;
                lk.Level = lvl;
                lk.Cells.RemoveAll(c => { if (H[c] < lvl - 0.05f) return false; LakeOf[c] = -1; Fill[c] = H[c]; return true; });
            }
            float maxD = 0;
            foreach (int c in lk.Cells) { Fill[c] = lk.Level; maxD = MathF.Max(maxD, lk.Level - H[c]); }
            lk.MaxDepth = maxD; lk.AreaM2 = lk.Cells.Count * C * C;
        }
        if (SlopeLimit)
        {
            // ab 3.3: Ufer, die der Seenabgleich hochgezogen hat, dürfen ebenfalls keine Stufe bilden
            var before = (float[])H.Clone();
            Relax(400);
            for (int c = 0; c < H.Length; c++) { float dh = H[c] - before[c]; if (dh != 0f) Fill[c] = LakeOf[c] >= 0 ? MathF.Max(Fill[c], H[c]) : Fill[c] + dh; }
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
            // ab 3.2 läuft der Fluss im flachen Randstreifen sichtbar weiter: nicht schnurgerade, sondern mit Schlingen
            int step = 0; float off = 0;
            var wr = new Rng(Rng.Mix(Seed, (ulong)(Rivers.IndexOf(rp) + 1) * 0x51E9D));
            float ph1 = wr.Range(0f, MathF.Tau), ph2 = wr.Range(0f, MathF.Tau), amp = wr.Range(26f, 40f);
            while (MathF.Abs(x) < Half && MathF.Abs(z) < Half)
            {
                x += dx * C; z += dz * C; lvl -= 0.05f * C;
                if (SoftRim && MathF.Max(MathF.Abs(x), MathF.Abs(z)) > Half - SoftRimWidth + 24 * C)
                {
                    step++;
                    float fade = MathF.Min(1f, step / 6f);
                    float o2 = fade * (amp * MathF.Sin(step * 0.16f + ph1) + amp * 0.35f * MathF.Sin(step * 0.41f + ph2)) - fade * amp * (MathF.Sin(ph1) + 0.35f * MathF.Sin(ph2));
                    x += dz * (o2 - off); z += dx * (o2 - off); off = o2;
                }
                rp.X.Add(x); rp.Z.Add(z); rp.Level.Add(lvl); rp.Width.Add(w);
                int i0 = (int)MathF.Round((x + Half) / C), j0 = (int)MathF.Round((z + Half) / C);
                int reach = SoftRim ? 24 : 6;
                for (int o = -reach; o <= reach; o++)
                {
                    int i = i0 + (dz != 0 ? o : 0), j = j0 + (dx != 0 ? o : 0);
                    if (i < 0 || j < 0 || i >= M || j >= M) continue;
                    int c = j * M + i;
                    // bis 3.1 V-förmige Schlucht (endet nach 6 Zellen als senkrechte Wand); ab 3.2 Sohle in Flussbreite, Böschung 1:1,2 bis ans Gelände
                    float bed = SoftRim ? lvl - 1.5f + MathF.Max(0f, MathF.Abs(o) * C - w * 0.5f) * 0.8f
                                        : lvl - 1.5f + MathF.Abs(o) * MathF.Abs(o) * 1.6f;
                    if (H[c] > bed) { H[c] = bed; Fill[c] = MathF.Max(bed, lvl); }
                }
            }
        }
    }

    // ───────── Abfragen ─────────

    public float HeightAt(float x, float z) => Sample(H, x, z);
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
