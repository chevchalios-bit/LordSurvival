using System;

namespace LordSurvival.Core;

/// <summary>Deterministischer Zufallsgenerator (SplitMix64). Gleicher Seed ergibt auf jedem Rechner dieselbe Folge.</summary>
public sealed class Rng
{
    private ulong _s;

    public Rng(ulong seed)
    {
        _s = seed ^ 0x9E3779B97F4A7C15UL;
        if (_s == 0) _s = 1;
    }

    public ulong NextU()
    {
        ulong z = (_s += 0x9E3779B97F4A7C15UL);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>0 bis unter 1.</summary>
    public double Next() => (NextU() >> 11) * (1.0 / 9007199254740992.0);

    public float Range(float a, float b) => a + (float)Next() * (b - a);

    /// <summary>Ganzzahl von a bis unter b.</summary>
    public int Int(int a, int bExclusive) => a + (int)(Next() * (bExclusive - a));

    public bool Chance(double p) => Next() < p;

    public static ulong Hash(string s)
    {
        ulong h = 1469598103934665603UL;
        foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
        return h;
    }

    public static ulong Mix(ulong a, ulong b)
    {
        ulong h = a * 0x9E3779B97F4A7C15UL ^ (b + 0x632BE59BD9B4E019UL + (a << 6) + (a >> 2));
        h ^= h >> 31; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 29;
        return h;
    }
}

/// <summary>Gradientenrauschen 2D mit Seed, ohne Engine-Abhängigkeit (für Tests und Hintergrund-Threads).</summary>
public sealed class Noise2
{
    private readonly int[] _p = new int[512];

    public Noise2(ulong seed)
    {
        var r = new Rng(seed);
        var q = new int[256];
        for (int i = 0; i < 256; i++) q[i] = i;
        for (int i = 255; i > 0; i--) { int j = r.Int(0, i + 1); (q[i], q[j]) = (q[j], q[i]); }
        for (int i = 0; i < 512; i++) _p[i] = q[i & 255];
    }

    private static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Grad(int h, float x, float y) => (h & 7) switch
    {
        0 => x + y, 1 => -x + y, 2 => x - y, 3 => -x - y,
        4 => x, 5 => -x, 6 => y, _ => -y,
    };

    /// <summary>Ungefähr -1 bis 1.</summary>
    public float Get(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float xf = x - xi, yf = y - yi;
        int X = xi & 255, Y = yi & 255;
        float u = Fade(xf), v = Fade(yf);
        int aa = _p[_p[X] + Y], ab = _p[_p[X] + Y + 1], ba = _p[_p[X + 1] + Y], bb = _p[_p[X + 1] + Y + 1];
        float x1 = Lerp(Grad(aa, xf, yf), Grad(ba, xf - 1, yf), u);
        float x2 = Lerp(Grad(ab, xf, yf - 1), Grad(bb, xf - 1, yf - 1), u);
        return Lerp(x1, x2, v);
    }

    public float Fbm(float x, float y, int octaves)
    {
        float sum = 0, amp = 0.5f, f = 1, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Get(x * f, y * f);
            norm += amp; amp *= 0.5f; f *= 2.03f;
        }
        return sum / norm;
    }
}
