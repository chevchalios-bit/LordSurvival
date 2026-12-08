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
    public static Texture2D BloodPool, BloodPoolNormal, BloodPoolOrm, BloodTongue, BloodTongueNormal, BloodTongueOrm;
    /// <summary>Angetrocknete Glanzkarte je nasser (gleiche Form, matt): VfxSystem tauscht nach einiger Zeit.</summary>
    public static readonly System.Collections.Generic.Dictionary<Texture2D, Texture2D> DryOrm = new();
    public static Texture2D[] BloodDrip, BloodDripNormal, BloodDripOrm, BloodRun, BloodRunNormal, BloodRunOrm;
    private static bool _done;

    public static void Init()
    {
        if (_done) return;
        _done = true;
        SoftPuff = ImageTexture.CreateFromImage(Puff(64, new Rng(11)));
        Spark = ImageTexture.CreateFromImage(Radial(32, 2.2f));
        Drop = ImageTexture.CreateFromImage(Radial(32, 1.4f));
        const int ns = 8;
        BloodSplat = new Texture2D[ns]; BloodSplatNormal = new Texture2D[ns]; BloodSplatOrm = new Texture2D[ns];
        for (int v = 0; v < ns; v++)
        {
            var img = Splat(256, new Rng(100 + (ulong)v), v);
            BloodSplat[v] = ImageTexture.CreateFromImage(img);
            BloodSplatNormal[v] = ImageTexture.CreateFromImage(NormalFrom(img));
            BloodSplatOrm[v] = ImageTexture.CreateFromImage(OrmFrom(img)); DryOrm[BloodSplatOrm[v]] = ImageTexture.CreateFromImage(OrmFrom(img, true));
        }
        // Läufe an Wänden: dickes Blut rinnt kurz nach unten und endet in Tropfen
        BloodDrip = new Texture2D[4]; BloodDripNormal = new Texture2D[4]; BloodDripOrm = new Texture2D[4];
        for (int v = 0; v < 4; v++)
        {
            var img = Drip(256, new Rng(300 + (ulong)v), v);
            BloodDrip[v] = ImageTexture.CreateFromImage(img);
            BloodDripNormal[v] = ImageTexture.CreateFromImage(NormalFrom(img));
            BloodDripOrm[v] = ImageTexture.CreateFromImage(OrmFrom(img)); DryOrm[BloodDripOrm[v]] = ImageTexture.CreateFromImage(OrmFrom(img, true));
        }
        // Spur eines Rinnsals: schmal, nach +X, dicker Tropfen am Kopf
        BloodRun = new Texture2D[3]; BloodRunNormal = new Texture2D[3]; BloodRunOrm = new Texture2D[3];
        for (int v = 0; v < 3; v++)
        {
            var img = Run(256, new Rng(500 + (ulong)v));
            BloodRun[v] = ImageTexture.CreateFromImage(img);
            BloodRunNormal[v] = ImageTexture.CreateFromImage(NormalFrom(img));
            BloodRunOrm[v] = ImageTexture.CreateFromImage(OrmFrom(img)); DryOrm[BloodRunOrm[v]] = ImageTexture.CreateFromImage(OrmFrom(img, true));
        }
        var pool = Pool(256, new Rng(77));
        BloodPool = ImageTexture.CreateFromImage(pool);
        BloodPoolNormal = ImageTexture.CreateFromImage(NormalFrom(pool));
        BloodPoolOrm = ImageTexture.CreateFromImage(OrmFrom(pool)); DryOrm[BloodPoolOrm] = ImageTexture.CreateFromImage(OrmFrom(pool, true));
        var tongue = Tongue(256, new Rng(91));
        BloodTongue = ImageTexture.CreateFromImage(tongue);
        BloodTongueNormal = ImageTexture.CreateFromImage(NormalFrom(tongue));
        BloodTongueOrm = ImageTexture.CreateFromImage(OrmFrom(tongue)); DryOrm[BloodTongueOrm] = ImageTexture.CreateFromImage(OrmFrom(tongue, true));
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
        // eine unregelmäßige, in Flugrichtung (+X) gestreckte Fläche statt runder Stempel (QS)
        CoreInto(a, n, c, n * 0.5f, n * (0.1f + (float)r.Next() * 0.04f), 1.35f, variant * 3.1f + 1f);
        SatellitesInto(a, n, r, c, n * 0.5f, n * 0.12f, 0f, 0.55f, 10 + variant % 6);
        // Ausläufer und Tropfen in Schlagrichtung
        int streaks = 4 + variant % 5;   // dickes Blut: wenige, kräftige Ausläufer
        for (int s = 0; s < streaks; s++)
        {
            float ang = (float)(r.Next() - 0.5) * 1.4f;
            float len = n * (0.15f + (float)r.Next() * 0.4f);
            float w = n * (0.014f + (float)r.Next() * 0.02f);
            for (float t = 0; t < 1; t += 0.02f)
                Blob(c + MathF.Cos(ang) * len * t, n * 0.5f + MathF.Sin(ang) * len * t, w * (1 - t * 0.6f), 1f);
            Blob(c + MathF.Cos(ang) * len * 1.05f, n * 0.5f + MathF.Sin(ang) * len * 1.05f, w * 2.0f, 1f);   // runder Tropfen am Ende
        }
        // feine Sprühtropfen
        for (int i = 0; i < 18 + variant * 3; i++)
        {
            float ang = (float)(r.Next() - 0.5) * 2.2f, d = n * (0.1f + (float)r.Next() * 0.5f);
            Blob(c + MathF.Cos(ang) * d, n * 0.5f + MathF.Sin(ang) * d, n * (0.007f + (float)r.Next() * 0.014f), 1f);
        }
        return ToBlood(a, n, 0.96f, 0.12f, 0.3f);
    }

    /// <summary>Unregelmäßiger Kern (eine Fläche mit Ausbuchtungen statt vieler runder Stempel).</summary>
    private static void CoreInto(float[] a, int n, float cx, float cy, float rad, float stretchX, float seed)
    {
        int x0 = Math.Max(0, (int)(cx - rad * 1.6f * stretchX)), x1 = Math.Min(n - 1, (int)(cx + rad * 1.6f * stretchX));
        int y0 = Math.Max(0, (int)(cy - rad * 1.6f)), y1 = Math.Min(n - 1, (int)(cy + rad * 1.6f));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - cx) / stretchX, dy = y - cy;
                float ang = MathF.Atan2(dy, dx);
                float rr = rad * (0.72f + 0.5f * Fbm(MathF.Cos(ang) * 2.4f + seed, MathF.Sin(ang) * 2.4f + seed * 0.7f, 7) + 0.08f * MathF.Sin(ang * 5 + seed));
                float d = MathF.Sqrt(dx * dx + dy * dy) / rr;
                float fr = (Fbm(x / 5f + seed, y / 5f, 41) - 0.5f) * 0.25f;
                a[y * n + x] = MathF.Max(a[y * n + x], Math.Clamp((1 - d + fr) * 4f, 0, 1));
            }
    }

    /// <summary>Satellitentropfen in Schlagrichtung: länglich, Spitze zum Kern, je weiter weg desto kleiner.</summary>
    private static void SatellitesInto(float[] a, int n, Rng r, float cx, float cy, float rad, float dirAng, float spread, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float ang = dirAng + r.Range(-spread, spread);
            float dist = rad * r.Range(1.15f, 3.4f);
            float size = n * r.Range(0.004f, 0.012f) * (1.6f - dist / (rad * 3.4f));
            float ux = MathF.Cos(ang), uy = MathF.Sin(ang);
            float px = cx + ux * dist, py = cy + uy * dist;
            BlobInto(a, n, px, py, size);
            BlobInto(a, n, px - ux * size * 1.2f, py - uy * size * 1.2f, size * 0.6f);   // Schweif zum Kern
            BlobInto(a, n, px - ux * size * 2.1f, py - uy * size * 2.1f, size * 0.3f);
        }
    }

    private static void BlobInto(float[] a, int n, float cx, float cy, float rad)
    {
        int x0 = Math.Max(0, (int)(cx - rad - 2)), x1 = Math.Min(n - 1, (int)(cx + rad + 2));
        int y0 = Math.Max(0, (int)(cy - rad - 2)), y1 = Math.Min(n - 1, (int)(cy + rad + 2));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rad;
                a[y * n + x] = MathF.Max(a[y * n + x], Math.Clamp((1 - d) * 3f, 0, 1));
            }
    }

    /// <summary>
    /// Wandlauf (QS): ein gerichteter Spritzer (unregelmäßiger Kern, Satellitentropfen in Schlagrichtung), darunter
    /// 2–5 Läufe Richtung +X (im Spiel nach unten) mit unterschiedlicher Länge und Breite, die sich verjüngen;
    /// nur die dickeren enden in einem Tropfen.
    /// </summary>
    private static Image Drip(int n, Rng r, int variant)
    {
        var a = new float[n * n];
        float cx = n * 0.2f, cy = n * 0.5f, rad = n * r.Range(0.075f, 0.1f);
        float impact = r.Range(-2.4f, 2.4f);   // Richtung der Satelliten in der Wandebene (0 = nach unten)
        CoreInto(a, n, cx, cy, rad, 1f, variant * 2.3f + 5f);
        SatellitesInto(a, n, r, cx, cy, rad, MathF.PI + impact, 0.5f, 12 + variant * 2);
        int runs = 2 + (variant + (int)(r.Next() * 3)) % 4;
        for (int k = 0; k < runs; k++)
        {
            float y0 = cy + r.Range(-0.75f, 0.75f) * rad;
            float len = n * r.Range(0.12f, 0.7f);
            float w0 = n * r.Range(0.005f, 0.02f);
            float wig = r.Range(-0.012f, 0.012f) * n, ph = r.Range(0, 6.28f);
            float x0 = cx + rad * 0.5f;
            for (float t = 0; t < 1; t += 0.006f)
            {
                float w = w0 * (1f - 0.55f * t) * (0.85f + 0.3f * Fbm(t * 6f + k, ph, 51));
                BlobInto(a, n, x0 + len * t, y0 + MathF.Sin(t * 4f + ph) * wig * t, w);
            }
            if (w0 > n * 0.009f) BlobInto(a, n, x0 + len, y0 + MathF.Sin(4f + ph) * wig, w0 * 0.9f);   // Tropfen nur am dicken Lauf
        }
        return ToBlood(a, n, 0.96f, 0.12f, 0.3f);
    }

    /// <summary>Rinnsal-Spur: dünn am Anfang (links), leicht gewellt, am Kopf (rechts) ein runder, dicker Tropfen.</summary>
    private static Image Run(int n, Rng r)
    {
        var a = new float[n * n];
        float ph = r.Range(0, 6.28f), wig = r.Range(0.01f, 0.03f) * n;
        for (float t = 0.02f; t < 0.88f; t += 0.004f)
            BlobInto(a, n, t * n, n * 0.5f + MathF.Sin(t * 7f + ph) * wig * t, n * (0.07f + 0.12f * t));
        BlobInto(a, n, 0.88f * n, n * 0.5f + MathF.Sin(0.88f * 7f + ph) * wig * 0.88f, n * 0.11f);
        return ToBlood(a, n, 0.96f, 0.12f, 0.3f);
    }

    /// <summary>Ausläufer einer Lache: längliche Zunge Richtung +X mit rundem, dickem Ende.</summary>
    private static Image Tongue(int n, Rng r)
    {
        var a = new float[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n * 2 - 1;
                float wid = 0.38f * MathF.Sqrt(MathF.Max(0f, MathF.Sin(MathF.Min(u, 0.97f) * MathF.PI * 0.95f))) * (0.85f + 0.3f * Fbm(u * 4 + 3, 1.7f, 31));
                float d = MathF.Abs(v) / MathF.Max(0.01f, wid);
                float fr = (Fbm(x / 6f, y / 6f, 33) - 0.5f) * 0.2f;
                a[y * n + x] = Math.Clamp((1 - d + fr) * 4f, 0, 1) * Math.Clamp((0.98f - u) * 12f, 0, 1);
            }
        return ToBlood(a, n, 0.97f, 0.06f, 0.22f);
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
                float rad = 0.55f + 0.3f * Fbm(MathF.Cos(ang) * 2.2f + 7, MathF.Sin(ang) * 2.2f + 3, 9) + 0.06f * MathF.Sin(ang * 3 + 1.3f) + 0.04f * MathF.Sin(ang * 7 + 0.4f);
                float d = MathF.Sqrt(dx * dx + dy * dy) / rad;
                // weicher, leicht ausgefranster Rand (Befund PC 6.12.: Rand zu kantig)
                float fr = (Fbm(x / 6f, y / 6f, 21) - 0.5f) * 0.18f;
                a[y * n + x] = Math.Clamp((1 - d + fr) * 4.5f, 0, 1);
            }
        return ToBlood(a, n, 0.97f, 0.06f, 0.22f);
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
                // dickes Blut: Rand (Meniskus) etwas dunkler, Mitte tief rot
                float rim = MathF.Max(0f, 1f - MathF.Abs(v - 0.35f) * 4f);
                var col = new Color(0.22f + nz * 0.06f + edge * 0.03f - rim * 0.015f, 0.026f + edge * 0.02f, 0.004f + edge * 0.006f);   // wenig Blau: unter blauem Himmel kippt Rot sonst ins Magenta (QS 10b)
                float al = Math.Clamp((v - lo) / width, 0, 1);
                al = al * al * (3 - 2 * al);
                img.SetPixel(x, y, new Color(col.R, col.G, col.B, al * alpha));
            }
        img.GenerateMipmaps();
        return img;
    }

    /// <summary>ORM-Karte für Decals: innen nass und glatt (Rauheit 0,12), am Rand stumpf (0,6).</summary>
    private static Image OrmFrom(Image src, bool dry = false)
    {
        int n = src.GetWidth();
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = src.GetPixel(x, y).A;
                float rough = dry ? 0.86f - 0.08f * a : 0.72f - 0.27f * a * a;   // min. 0,45 und AO bis 0,2: flache Lachen spiegelten sonst den Himmel, Rot wirkte magenta (QS 10b)
                img.SetPixel(x, y, new Color(1f - (dry ? 0.45f : 0.8f) * a, rough, 0f, a));   // Alpha = Blutform: außerhalb bleibt der Untergrund unverändert
            }
        img.GenerateMipmaps();
        return img;
    }

    /// <summary>Normalkarte aus der Alpha-Form: wulstiger Rand, damit das Blut im Licht glänzt.</summary>
    private static Image NormalFrom(Image src)
    {
        int n = src.GetWidth();
        var img = Image.CreateEmpty(n, n, true, Image.Format.Rgba8);
        // flacher Film mit Randwulst (QS): Höhe steigt nur am Rand steil an, innen eben, keine Blasen
        float H(int x, int y) { float a = src.GetPixel(Math.Clamp(x, 0, n - 1), Math.Clamp(y, 0, n - 1)).A; return MathF.Min(1f, a * 2.4f) - MathF.Max(0f, MathF.Min(a * 2.4f, 2.4f - a * 2.4f) - 0.6f) * 0.08f; }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (H(x - 1, y) - H(x + 1, y)) * 1.6f, dy = (H(x, y - 1) - H(x, y + 1)) * 1.6f;
                var v = new Vector3(dx, dy, 1).Normalized();
                img.SetPixel(x, y, new Color(v.X * 0.5f + 0.5f, v.Y * 0.5f + 0.5f, v.Z * 0.5f + 0.5f, 1));
            }
        img.GenerateMipmaps();
        return img;
    }
}
