using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.Vfx;

/// <summary>
/// Prozedurale Texturen für Effekte, beim Start einmal erzeugt (keine fremden Inhalte, keine Dateien nötig).
/// </summary>
public static class VfxTextures
{
    public static Texture2D SoftPuff, Spark, Drop;
    public static Texture2D[] BloodSplat, BloodSplatNormal, BloodSplatOrm;
    public static Texture2D BloodPool, BloodPoolNormal, BloodPoolOrm;
    private static bool _done;

    public static void Init()
    {
        if (_done) return;
        _done = true;
        SoftPuff = ImageTexture.CreateFromImage(Puff(64, new Rng(11)));
        Spark = ImageTexture.CreateFromImage(Radial(32, 2.2f));
        Drop = ImageTexture.CreateFromImage(Radial(32, 1.4f));
        BloodSplat = new Texture2D[4]; BloodSplatNormal = new Texture2D[4]; BloodSplatOrm = new Texture2D[4];
        for (int v = 0; v < 4; v++)
        {
            var img = Splat(256, new Rng(100 + (ulong)v), v);
            BloodSplat[v] = ImageTexture.CreateFromImage(img);
            BloodSplatNormal[v] = ImageTexture.CreateFromImage(NormalFrom(img));
            BloodSplatOrm[v] = ImageTexture.CreateFromImage(OrmFrom(img));
        }
        var pool = Pool(256, new Rng(77));
        BloodPool = ImageTexture.CreateFromImage(pool);
        BloodPoolNormal = ImageTexture.CreateFromImage(NormalFrom(pool));
        BloodPoolOrm = ImageTexture.CreateFromImage(OrmFrom(pool));
    }

    private static Image Radial(int n, float pow)
    {
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                float a = MathF.Pow(Math.Clamp(1 - MathF.Sqrt(dx * dx + dy * dy), 0, 1), pow);
                img.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        img.GenerateMipmaps();
        return img;
    }

    private static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
    private static float Noise(float x, float y, int s)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }
    private static float Fbm(float x, float y, int s) => Noise(x, y, s) * 0.55f + Noise(x * 2.1f, y * 2.1f, s + 1) * 0.3f + Noise(x * 4.3f, y * 4.3f, s + 2) * 0.15f;

    /// <summary>Weiche Staub- oder Rauchwolke mit Rauschen am Rand.</summary>
    private static Image Puff(int n, Rng r)
    {
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float nz = Fbm(x / 9f, y / 9f, 5);
                float a = Math.Clamp((1 - d) * 1.6f - 0.25f + (nz - 0.5f) * 0.9f, 0, 1);
                a = a * a * (3 - 2 * a);
                img.SetPixel(x, y, new Color(1, 1, 1, a * 0.9f));
            }
        img.GenerateMipmaps();
        return img;
    }

    /// <summary>
    /// Blutspritzer: dunkler Kern, Tropfen und Ausläufer in eine Richtung (+X), damit der Spritzer der Schlagrichtung folgt.
    /// Farbe dunkelrot, Alpha trägt die Form; Ränder etwas dunkler (eingetrocknet).
    /// </summary>
    private static Image Splat(int n, Rng r, int variant)
    {
        var a = new float[n * n];
        void Blob(float cx, float cy, float rad, float strength)
        {
            int x0 = Math.Max(0, (int)(cx - rad - 2)), x1 = Math.Min(n - 1, (int)(cx + rad + 2));
            int y0 = Math.Max(0, (int)(cy - rad - 2)), y1 = Math.Min(n - 1, (int)(cy + rad + 2));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rad;
                    float v = Math.Clamp((1 - d) * 3f, 0, 1) * strength;
                    a[y * n + x] = MathF.Max(a[y * n + x], v);
                }
        }
        float c = n * 0.38f;
        // Kern aus mehreren Klecksen
        int core = 5 + variant;
        for (int i = 0; i < core; i++) Blob(c + (float)(r.Next() - 0.4) * n * 0.16f, n * 0.5f + (float)(r.Next() - 0.5) * n * 0.16f, n * (0.06f + (float)r.Next() * 0.07f), 1f);
        // Ausläufer und Tropfen in Schlagrichtung
        int streaks = 6 + variant * 2;
        for (int s = 0; s < streaks; s++)
        {
            float ang = (float)(r.Next() - 0.5) * 1.4f;
            float len = n * (0.15f + (float)r.Next() * 0.4f);
            float w = n * (0.008f + (float)r.Next() * 0.016f);
            for (float t = 0; t < 1; t += 0.02f)
                Blob(c + MathF.Cos(ang) * len * t, n * 0.5f + MathF.Sin(ang) * len * t, w * (1 - t * 0.6f), 1f);
            Blob(c + MathF.Cos(ang) * len * 1.05f, n * 0.5f + MathF.Sin(ang) * len * 1.05f, w * 1.6f, 1f);
        }
        // feine Sprühtropfen
        for (int i = 0; i < 40; i++)
        {
            float ang = (float)(r.Next() - 0.5) * 2.2f, d = n * (0.1f + (float)r.Next() * 0.5f);
            Blob(c + MathF.Cos(ang) * d, n * 0.5f + MathF.Sin(ang) * d, n * (0.004f + (float)r.Next() * 0.01f), 1f);
        }
        return ToBlood(a, n, 0.96f, 0.12f, 0.3f);
    }

    /// <summary>Blutlache: unregelmäßig runde Fläche mit Ausbuchtungen.</summary>
    private static Image Pool(int n, Rng r)
    {
        var a = new float[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                float ang = MathF.Atan2(dy, dx);
                // Rauschen auf dem Kreis (cos/sin), damit keine Naht bei ±180° entsteht
                float rad = 0.58f + 0.22f * Fbm(MathF.Cos(ang) * 1.6f + 7, MathF.Sin(ang) * 1.6f + 3, 9) + 0.05f * MathF.Sin(ang * 3 + 1.3f);
                float d = MathF.Sqrt(dx * dx + dy * dy) / rad;
                // weicher, leicht ausgefranster Rand (Befund PC 6.12.: Rand zu kantig)
                float fr = (Fbm(x / 6f, y / 6f, 21) - 0.5f) * 0.18f;
                a[y * n + x] = Math.Clamp((1 - d + fr) * 4.5f, 0, 1);
            }
        return ToBlood(a, n, 0.95f, 0.05f, 0.45f);
    }

    private static Image ToBlood(float[] a, int n, float alpha, float lo, float width)
    {
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = a[y * n + x];
                float nz = Fbm(x / 14f, y / 14f, 3);
                // sRGB: Mitte frisch dunkelrot, Rand dünner, bräunlich angetrocknet (Befund PC 6.12.: Lache fast schwarz)
                float edge = Math.Clamp(1 - v, 0, 1);
                var col = new Color(0.22f + nz * 0.06f - edge * 0.05f, 0.014f + edge * 0.025f, 0.012f + edge * 0.012f);
                float al = Math.Clamp((v - lo) / width, 0, 1);
                al = al * al * (3 - 2 * al);
                img.SetPixel(x, y, new Color(col.R, col.G, col.B, al * alpha));
            }
        img.GenerateMipmaps();
        return img;
    }

    /// <summary>ORM-Karte für Decals: innen nass und glatt (Rauheit 0,12), am Rand stumpf (0,6).</summary>
    private static Image OrmFrom(Image src)
    {
        int n = src.GetWidth();
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = src.GetPixel(x, y).A;
                float rough = 0.6f - 0.48f * a * a;
                img.SetPixel(x, y, new Color(1f, rough, 0f, 1f));
            }
        img.GenerateMipmaps();
        return img;
    }

    /// <summary>Normalkarte aus der Alpha-Form: wulstiger Rand, damit das Blut im Licht glänzt.</summary>
    private static Image NormalFrom(Image src)
    {
        int n = src.GetWidth();
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        float H(int x, int y) => src.GetPixel(Math.Clamp(x, 0, n - 1), Math.Clamp(y, 0, n - 1)).A;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (H(x - 1, y) - H(x + 1, y)) * 2.5f, dy = (H(x, y - 1) - H(x, y + 1)) * 2.5f;
                var v = new Vector3(dx, dy, 1).Normalized();
                img.SetPixel(x, y, new Color(v.X * 0.5f + 0.5f, v.Y * 0.5f + 0.5f, v.Z * 0.5f + 0.5f, 1));
            }
        img.GenerateMipmaps();
        return img;
    }
}
