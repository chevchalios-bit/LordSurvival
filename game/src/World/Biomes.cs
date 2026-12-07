using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Die sieben Biome aus dem Weltplan (Master 01e). Reihenfolge = Gefahrenstufe aufsteigend.</summary>
public enum Biome : byte { Buchenwald, Aue, Bergwald, Brandgebiet, Tagebau, Hochgebirge, Oedland }

/// <summary>
/// Biomkarte (Weltplan W2). Jeder Seed würfelt Lage, Größe, Form und Anteil der Biome neu (Lord 6.12.);
/// fest ist nur, was die Natur vorgibt: Schnee nur in der Höhe, Aue und Moor nur an Wasser und in Senken,
/// Tagebau nur in trockenen Ebenen, Brandgebiet nur dort, wo Wald war. Übergänge sind 150–400 m breite Mischsäume
/// mit Ausläufern und Inseln. Ohne Engine-Abhängigkeit (headless und im Kartenwerkzeug testbar).
/// </summary>
public sealed class BiomeMap
{
    public const int Count = 7;
    public static readonly int[] Tier = { 1, 2, 2, 3, 3, 4, 5 };
    public static readonly string[] Name = { "Buchenwald", "Flussaue und Moor", "Bergwald", "Waldbrandgebiet", "Tagebau und Dünen", "Hochgebirge", "Ödland" };

    readonly Landscape _L;
    public readonly int M;
    /// <summary>Gewichte je Rasterpunkt (8 m) und Biom, Summe 1. Daraus mischen Boden und Bewuchs.</summary>
    public readonly float[] W;
    /// <summary>Vorherrschendes Biom je Rasterpunkt.</summary>
    public readonly byte[] Main;
    public readonly float SnowLine;
    public readonly List<(Biome kind, float x, float z, float r)> Patches = new();
    readonly Noise2 _edge, _edge2, _wet;

    public BiomeMap(Landscape L)
    {
        _L = L; M = L.M;
        var rng = new Rng(Rng.Mix(L.Seed, 0xB10E));
        _edge = new Noise2(L.Seed ^ 0xB1); _edge2 = new Noise2(L.Seed ^ 0xB2); _wet = new Noise2(L.Seed ^ 0xB3);
        SnowLine = rng.Range(330f, 400f);
        W = new float[M * M * Count];
        Main = new byte[M * M];
        var waterDist = WaterDistance();
        PlacePatches(rng, waterDist);
        Parallel.For(0, M, j =>
        {
            Span<float> w = stackalloc float[Count];
            for (int i = 0; i < M; i++)
            {
                int c = j * M + i;
                Raw(i, j, waterDist[c], w);
                // weiche Mischung: Potenz schärft die Kerne, lässt aber 150–400 m Saum
                float sum = 0;
                for (int b = 0; b < Count; b++) { w[b] = MathF.Pow(MathF.Max(0, w[b]), 1.5f); sum += w[b]; }
                int best = 0;
                for (int b = 0; b < Count; b++) { w[b] /= MathF.Max(1e-6f, sum); W[c * Count + b] = w[b]; if (w[b] > w[best]) best = b; }
                Main[c] = (byte)best;
            }
        });
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Abstand zum nächsten See oder Fluss in m (Chamfer-Abstand auf dem 8-m-Raster).</summary>
    float[] WaterDistance()
    {
        int n = M * M;
        var d = new float[n];
        Array.Fill(d, 1e6f);
        for (int c = 0; c < n; c++) if (_L.LakeOf[c] >= 0) d[c] = 0;
        foreach (var rp in _L.Rivers)
            if (rp.Catchment >= Landscape.RiverArea * 0.6f)
                for (int k = 0; k < rp.Count; k++)
                {
                    int i = (int)MathF.Round((rp.X[k] + _L.Half) / Landscape.C), j = (int)MathF.Round((rp.Z[k] + _L.Half) / Landscape.C);
                    if (i >= 0 && j >= 0 && i < M && j < M) d[j * M + i] = 0;
                }
        const float a = Landscape.C, b = Landscape.C * 1.41421356f;
        for (int j = 0; j < M; j++)
            for (int i = 0; i < M; i++)
            {
                int c = j * M + i; float v = d[c];
                if (i > 0) v = MathF.Min(v, d[c - 1] + a);
                if (j > 0) v = MathF.Min(v, d[c - M] + a);
                if (i > 0 && j > 0) v = MathF.Min(v, d[c - M - 1] + b);
                if (i < M - 1 && j > 0) v = MathF.Min(v, d[c - M + 1] + b);
                d[c] = v;
            }
        for (int j = M - 1; j >= 0; j--)
            for (int i = M - 1; i >= 0; i--)
            {
                int c = j * M + i; float v = d[c];
                if (i < M - 1) v = MathF.Min(v, d[c + 1] + a);
                if (j < M - 1) v = MathF.Min(v, d[c + M] + a);
                if (i < M - 1 && j < M - 1) v = MathF.Min(v, d[c + M + 1] + b);
                if (i > 0 && j < M - 1) v = MathF.Min(v, d[c + M - 1] + b);
                d[c] = v;
            }
        return d;
    }

    /// <summary>Zufällige Flecken für Brandgebiet, Tagebau und Ödland an Stellen, die von Natur aus passen.</summary>
    void PlacePatches(Rng r, float[] waterDist)
    {
        float area = (_L.Size / 3072f) * (_L.Size / 3072f);
        void Place(Biome kind, int count, float rMin, float rMax, Func<int, bool> fits)
        {
            for (int k = 0; k < count; k++)
                for (int t = 0; t < 400; t++)
                {
                    float x = r.Range(-_L.Half * 0.8f, _L.Half * 0.8f), z = r.Range(-_L.Half * 0.8f, _L.Half * 0.8f);
                    int i = (int)((x + _L.Half) / Landscape.C), j = (int)((z + _L.Half) / Landscape.C);
                    if (!fits(j * M + i)) continue;
                    float rad = r.Range(rMin, rMax);
                    // die ganze Fläche muss passen, nicht nur die Mitte (sonst zerfällt der Fleck in Splitter) – ab ls-gen-2.6
                    int good = _L.Legacy25 ? 16 : 0;
                    for (int q = 0; q < 16 && !_L.Legacy25; q++)
                    {
                        float qa = q * MathF.Tau / 16f, qr = rad * (q % 2 == 0 ? 0.7f : 0.4f);
                        int qi = Math.Clamp((int)((x + MathF.Cos(qa) * qr + _L.Half) / Landscape.C), 0, M - 1), qj = Math.Clamp((int)((z + MathF.Sin(qa) * qr + _L.Half) / Landscape.C), 0, M - 1);
                        if (fits(qj * M + qi)) good++;
                    }
                    if (good < 13) continue;
                    bool clash = false;
                    foreach (var p in Patches) if (MathF.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)) < (p.r + rad) * 0.85f) clash = true;
                    if (clash) continue;
                    Patches.Add((kind, x, z, rad));
                    break;
                }
        }
        int Roll(double pNone, int max) { if (r.Chance(pNone)) return 0; return 1 + r.Int(0, max); }
        // Ödland: flach bis hügelig, weit unter der Schneegrenze; auf 3 km meist einmal, manchmal gar nicht
        Place(Biome.Oedland, (int)MathF.Round(Roll(0.25, 1) * MathF.Max(1, area * 0.8f)), 380f, 620f, c => _L.Mountain[c] < 0.2f && _L.H[c] < SnowLine - 150f);
        // Tagebau und Dünen: trockene Ebene fern vom Wasser
        Place(Biome.Tagebau, (int)MathF.Round(Roll(0.3, 1) * MathF.Max(1, area * 0.8f)), 300f, 520f, c => _L.Mountain[c] < 0.1f && waterDist[c] > 250f && (_L.Legacy25 ? Slope(c) < 0.08f : SlopeWide(c) < 0.07f));
        // Brandgebiet: Waldland (Buchen- oder Bergwald), ein bis zwei Flecken
        Place(Biome.Brandgebiet, (int)MathF.Round(Roll(0.2, 2) * MathF.Max(1, area)), 240f, 460f, c => _L.H[c] < SnowLine - 60f && waterDist[c] > 80f);
    }

    /// <summary>Neigung über ±24 m (glatter, für Flächen wie den Tagebau).</summary>
    float SlopeWide(int c)
    {
        int i = c % M, j = c / M;
        if (i < 3 || j < 3 || i >= M - 3 || j >= M - 3) return 1;
        float dx = _L.H[c + 3] - _L.H[c - 3], dz = _L.H[c + 3 * M] - _L.H[c - 3 * M];
        return MathF.Sqrt(dx * dx + dz * dz) / (6 * Landscape.C);
    }

    float Slope(int c)
    {
        int i = c % M, j = c / M;
        if (i < 1 || j < 1 || i >= M - 1 || j >= M - 1) return 1;
        float dx = _L.H[c + 1] - _L.H[c - 1], dz = _L.H[c + M] - _L.H[c - M];
        return MathF.Sqrt(dx * dx + dz * dz) / (2 * Landscape.C);
    }

    /// <summary>Rohgewichte 0..1 je Biom vor der Mischung.</summary>
    void Raw(int i, int j, float waterDist, Span<float> w)
    {
        int c = j * M + i;
        float x = -_L.Half + i * Landscape.C, z = -_L.Half + j * Landscape.C;
        float h = _L.H[c], m = _L.Mountain[c];
        // verzerrte Ränder: Ausläufer, Buchten und Inseln
        float e1 = _edge.Fbm(x * 0.0035f, z * 0.0035f, 4), e2 = _edge2.Fbm(x * 0.009f, z * 0.009f, 3);
        float jag = e1 * 0.8f + e2 * 0.35f;
        // Hochgebirge: über der Schneegrenze, Rand mit Schneezungen
        float snow = Smooth(SnowLine - 60f, SnowLine + 30f, h + jag * (_L.Legacy25 ? 45f : 20f));   // Rand wie im Gelände-Shader (±20 m), damit Karte und Bild übereinstimmen
        // Bergwald: Gebirge und Höhen unter der Schneegrenze
        float mountainForest = MathF.Max(Smooth(0.08f, 0.45f, m + jag * 0.12f), Smooth(190f, 260f, h + jag * 40f)) * (1f - snow);
        // Aue und Moor: nah am Wasser und kaum darüber, oder feuchte flache Senken
        float above = h - _L.Fill[c];   // 0 in Senken und am Wasser
        float wet = Smooth(230f, 30f, waterDist + jag * 110f) * Smooth(14f, 2f, MathF.Max(0, h - WaterLevelNear(c)));
        float bog = Smooth(0.5f, 0.85f, _wet.Fbm(x * 0.0025f, z * 0.0025f, 3) * 0.5f + 0.5f) * Smooth(0.05f, 0.02f, Slope(c)) * Smooth(150f, 90f, h);
        float aue = MathF.Max(wet, bog * 0.9f) * (1f - snow) * (1f - Smooth(0.2f, 0.5f, m));
        // Buchenwald: Grundland
        float beech = 0.42f + 0.1f * e2;
        // Flecken
        float burnt = 0, mine = 0, waste = 0;
        for (int pi = 0; pi < Patches.Count; pi++)
        {
            var p = Patches[pi];
            if (_L.Legacy25)
            {
                // ls-gen-2.5 (eingefroren): runde Flecken
                float d0 = MathF.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)) / p.r + jag * 0.35f;
                float v0 = Smooth(1.15f, 0.55f, d0);
                if (p.kind == Biome.Brandgebiet) burnt = MathF.Max(burnt, v0);
                else if (p.kind == Biome.Tagebau) mine = MathF.Max(mine, v0);
                else waste = MathF.Max(waste, v0);
                continue;
            }
            // unregelmäßiger Umriss (QS W-3): gestreckt in zufälliger Richtung, Lappen und Buchten über den Winkel, Ränder verzerrt
            float dx = x - p.x, dz = z - p.z;
            float rot = pi * 2.399f + p.r * 0.013f, cr = MathF.Cos(rot), sr = MathF.Sin(rot);
            float pu = (dx * cr + dz * sr) / 1.45f, pv = (-dx * sr + dz * cr) * 1.15f;
            float rr = MathF.Sqrt(pu * pu + pv * pv), a = MathF.Atan2(pv, pu);
            float lobe = 0.38f * _edge.Fbm(MathF.Cos(a) * 1.2f + pi * 7.3f, MathF.Sin(a) * 1.2f - pi * 3.1f, 2)
                       + 0.18f * _edge2.Fbm(MathF.Cos(a) * 3.1f + pi * 5.9f, MathF.Sin(a) * 3.1f, 2);
            float d = rr / (p.r * (1f + lobe)) + jag * 0.45f;
            // am Gelände ausgerichtet (QS P2): Rand folgt Höhenlinien, bergauf endet der Fleck früher; feine Zacken statt weichem Rand
            int pc = Math.Clamp((int)((p.z + _L.Half) / Landscape.C), 0, M - 1) * M + Math.Clamp((int)((p.x + _L.Half) / Landscape.C), 0, M - 1);
            float dh = h - _L.H[pc];
            d += (p.kind == Biome.Brandgebiet ? 0.004f : 0.011f) * MathF.Max(dh, -dh * 0.4f);
            d += 0.22f * _edge2.Fbm(x * 0.03f + pi * 3.7f, z * 0.03f, 2);
            float v = Smooth(1.14f, 0.72f, d);
            // Übergangssaum: um Tagebau trockenes, kahles Land (Ödland) statt direkt Buchenwald
            if (p.kind == Biome.Tagebau) waste = MathF.Max(waste, 0.75f * Smooth(1.5f, 1.05f, d) * (1f - v));
            if (p.kind == Biome.Brandgebiet) burnt = MathF.Max(burnt, v);
            else if (p.kind == Biome.Tagebau) mine = MathF.Max(mine, v);
            else waste = MathF.Max(waste, v);
        }
        // Naturregeln: Tagebau nur flach und trocken, Brand nicht über Wasser oder Schnee, Ödland und Brand nie am Schnee
        mine *= (_L.Legacy25 ? Smooth(0.14f, 0.06f, Slope(c)) : Smooth(0.14f, 0.06f, SlopeWide(c)) * Smooth(0.2f, 0.13f, Slope(c))) * Smooth(40f, 140f, waterDist) * (1f - Smooth(0.1f, 0.3f, m));
        burnt *= Smooth(20f, 70f, waterDist) * Smooth(SnowLine - 90f, SnowLine - 190f, h);
        waste *= Smooth(SnowLine - 110f, SnowLine - 210f, h);
        w[(int)Biome.Buchenwald] = beech;
        w[(int)Biome.Aue] = aue * 1.1f;
        w[(int)Biome.Bergwald] = mountainForest * 0.95f;
        w[(int)Biome.Brandgebiet] = burnt * 1.05f;
        w[(int)Biome.Tagebau] = mine * 1.1f;
        w[(int)Biome.Hochgebirge] = snow * 1.2f;
        w[(int)Biome.Oedland] = waste * 1.1f;
        _ = above;
    }

    float WaterLevelNear(int c) => _L.LakeOf[c] >= 0 ? _L.Lakes[_L.LakeOf[c]].Level : _L.Fill[c];

    // ───────── Abfragen ─────────

    public Biome At(float x, float z)
    {
        int i = Math.Clamp((int)MathF.Round((x + _L.Half) / Landscape.C), 0, M - 1), j = Math.Clamp((int)MathF.Round((z + _L.Half) / Landscape.C), 0, M - 1);
        return (Biome)Main[j * M + i];
    }

    /// <summary>Gewicht eines Bioms an einer Stelle (bilinear, 0..1).</summary>
    public float Weight(float x, float z, Biome b)
    {
        float fx = Math.Clamp((x + _L.Half) / Landscape.C, 0, M - 1.001f), fz = Math.Clamp((z + _L.Half) / Landscape.C, 0, M - 1.001f);
        int i = (int)fx, j = (int)fz; float u = fx - i, v = fz - j; int k = j * M + i, bi = (int)b;
        return (W[k * Count + bi] * (1 - u) + W[(k + 1) * Count + bi] * u) * (1 - v) + (W[(k + M) * Count + bi] * (1 - u) + W[(k + M + 1) * Count + bi] * u) * v;
    }

    /// <summary>Gefahrenstufe 1..5 gemischt nach Gewichten.</summary>
    public float Danger(float x, float z)
    {
        float d = 0;
        for (int b = 0; b < Count; b++) d += Weight(x, z, (Biome)b) * Tier[b];
        return d;
    }

    // ───────── Stimmigkeit ─────────

    /// <summary>Messwerte je Regel aus Master 01e. Schlüssel → (Wert, bestanden).</summary>
    public List<(string rule, string value, bool ok)> Check()
    {
        var res = new List<(string, string, bool)>();
        int n = M * M, snowLow = 0, mineBad = 0, aueBad = 0, snowTouch = 0;
        var share = new int[Count];
        var wd = WaterDistance();
        for (int c = 0; c < n; c++)
        {
            int b = Main[c]; share[b]++;
            if (b == (int)Biome.Hochgebirge && _L.H[c] < SnowLine - 90f) snowLow++;
            if (b == (int)Biome.Tagebau && (Slope(c) > 0.2f || wd[c] < 25f)) mineBad++;
            if (b == (int)Biome.Aue && wd[c] > 450f && (Slope(c) > 0.08f || _L.H[c] > 160f)) aueBad++;   // fern vom Wasser nur als Moor in flacher Senke
            if (b is (int)Biome.Brandgebiet or (int)Biome.Oedland)
            {
                int i = c % M, j = c / M;
                for (int dj = -4; dj <= 4 && true; dj++)
                    for (int di = -4; di <= 4; di++)
                    {
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= M || jj >= M) continue;
                        if (Main[jj * M + ii] == (int)Biome.Hochgebirge) { snowTouch++; di = 99; dj = 99; }
                    }
            }
        }
        res.Add(("Schnee nur in der Höhe", $"{snowLow} Zellen unter Schneegrenze − 90 m", snowLow == 0));
        res.Add(("Tagebau nur flach und trocken", $"{mineBad} Zellen", mineBad == 0));
        res.Add(("Aue nur am Wasser oder in feuchten Senken", $"{aueBad} Zellen", aueBad <= n / 2000));
        res.Add(("Brand/Ödland nicht am Schnee (32 m)", $"{snowTouch} Zellen", snowTouch == 0));
        // Saumbreite: auf Linien quer über Grenzen messen, wie weit das zweitstärkste Biom über 20 % liegt
        var widths = new List<float>();
        for (int j = 8; j < M - 8; j += 16)
            for (int i = 8; i < M - 8; i++)
            {
                int c = j * M + i;
                if (Main[c] == Main[c + 1]) continue;
                int a = Main[c], b = Main[c + 1];
                int lo = i, hi = i + 1;
                while (lo > 0 && W[(j * M + lo) * Count + b] > 0.2f && lo > i - 80) lo--;
                while (hi < M - 1 && W[(j * M + hi) * Count + a] > 0.2f && hi < i + 80) hi++;
                widths.Add((hi - lo) * Landscape.C);
            }
        widths.Sort();
        float med = widths.Count > 0 ? widths[widths.Count / 2] : 0;
        res.Add(("Übergänge 150–400 m breit (Median)", $"{med:0} m bei {widths.Count} Grenzen", widths.Count == 0 || med is >= 150f and <= 400f));
        var sb = new System.Text.StringBuilder();
        for (int b = 0; b < Count; b++) if (share[b] > 0) sb.Append($"{Name[b]} {100f * share[b] / n:0} % ");
        res.Add(("Anteile", sb.ToString().Trim(), true));
        return res;
    }
}
