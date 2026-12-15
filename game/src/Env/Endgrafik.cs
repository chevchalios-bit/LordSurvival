using System;
using Godot;

namespace LordSurvival.Env;

/// <summary>
/// Endgrafik Stufe 2/3 (Master v19 04a „Kamera und Farbe“, 04b „Tageslicht“/„Wetter“, Nachtrag M Z1–Z4):
/// Sonnenfarbe nach Farbtemperatur, Farbabstimmung als 3D-LUT (gedeckte Palette, kühle Schatten, warme Lichter,
/// keine knalligen Grüntöne) und Nebelschwaden als FogVolume. Reine Rechenfunktionen sind statisch und ohne Szene testbar.
/// Jede Stufe hat eine eigene Zeile im Grafikmenü (GameSettings.Farbabstimmung, .Wolken, .Schwaden) und einen
/// Messschalter LS_AUS=farblut|wolkenschicht|schwaden.
/// </summary>
public static class Endgrafik
{
    /// <summary>Farbe eines schwarzen Strahlers (Näherung nach Tanner Helland), auf den hellsten Kanal = 1 normiert.</summary>
    public static Color Kelvin(float k)
    {
        float t = Math.Clamp(k, 1000f, 40000f) / 100f;
        float r = t <= 66f ? 255f : 329.698727446f * MathF.Pow(t - 60f, -0.1332047592f);
        float g = t <= 66f ? 99.4708025861f * MathF.Log(t) - 161.1195681661f : 288.1221695283f * MathF.Pow(t - 60f, -0.0755148492f);
        float b = t >= 66f ? 255f : t <= 19f ? 0f : 138.5177312231f * MathF.Log(t - 10f) - 305.0447927307f;
        r = Math.Clamp(r, 0f, 255f); g = Math.Clamp(g, 0f, 255f); b = Math.Clamp(b, 0f, 255f);
        float m = MathF.Max(r, MathF.Max(g, b));
        return new Color(r / m, g / m, b / m);
    }

    /// <summary>Farbtemperatur der Sonne nach Höhe über dem Horizont (Sinus der Höhe): knapp über dem Horizont
    /// etwa 3300 K (Z1: 3200–3800 K), ab etwa 30° Höhe Tageslicht 5600 K.</summary>
    public static float SonnenKelvin(float elevSin)
    {
        float s = Math.Clamp(elevSin / 0.5f, 0f, 1f);
        s = s * s * (3f - 2f * s);
        return 3300f + (5600f - 3300f) * s;
    }

    /// <summary>Sonnenlichtfarbe für das Richtungslicht (linear, hellster Kanal 1).</summary>
    public static Color SonnenFarbe(float elevSin) => Kelvin(SonnenKelvin(elevSin));

    /// <summary>
    /// Zenitfarbe am Abend (Nachtrag M Z3: „Himmel unten orange, oben grau“): Der Tagesblau-Zenit wird mit tiefer Sonne
    /// zu einem gedeckten, leicht warmen Grau gezogen. Ohne das mischt der Verlauf Blau und Orange zu Mauve/Rosa (04a: keine Bonbonfarben).
    /// elevSin = Sinus der Sonnenhöhe (beginnt unter etwa 27°, voll am Horizont; das Spielbild „abend“ 18:54 Uhr hat 0,23),
    /// day = Tageslicht, cloud = Bewölkung (bei Wolken greift schon das Wolkengrau).
    /// </summary>
    public static Color AbendZenit(Color top, float elevSin, float day, float cloud)
    {
        float w = Math.Clamp((1f - Math.Clamp(elevSin / 0.45f, 0f, 1f)) * 1.6f * day * (1f - cloud), 0f, 1f);
        w = w * w * (3f - 2f * w);
        return top.Lerp(AbendGrau, w);
    }

    /// <summary>Anteil Abendorange am Horizont (Z1/Z3 „Himmel unten orange“): setzt wie der Zenit unter etwa 27° Sonnenhöhe ein
    /// (vorher erst unter 20° und nur zu einem Drittel bei 18:54 Uhr = zu blass). Höchstens 0,55 rundum, sonst wird auch die
    /// sonnenabgewandte Seite orange; das kräftige Orange zur Sonne hin kommt aus dem Horizontband im Himmelsshader.</summary>
    public static float AbendHorizont(float elevSin, float day, float cloud)
    {
        float w = Math.Clamp((1f - Math.Clamp(elevSin / 0.45f, 0f, 1f)) * 1.6f * day * (1f - cloud), 0f, 1f);
        return w * (2f - w) * 0.55f;   // rundum nur halb, die Sonnenseite färbt sky.gdshader zusätzlich
    }

    /// <summary>Zielgrau des Abendzenits (linear): warmes Grau (Z3 „oben grau“, zur Sonne hin grau-orange), mit dem Blaurest des Tageszenits ohne Mauve.</summary>
    public static readonly Color AbendGrau = new(0.44f, 0.43f, 0.41f);

    /// <summary>Kantenlänge der Farb-LUT (32³ RGB8 = 96 KB, eine Abtastung im Tonemap-Durchgang).</summary>
    public const int LutN = 32;

    /// <summary>
    /// Farbabstimmung einer Farbe im Anzeigeraum (sRGB 0..1, nach der Tonkurve): gedeckte Palette, kräftige Grüntöne
    /// Richtung Oliv/Gelbgrün (Z4: Gras gelblich-grün), kühle Schatten, warme Lichter (Z2/Z4). Neutralgrau bleibt fast neutral.
    /// </summary>
    public static Vector3 Abstimmung(Vector3 c)
    {
        float l = c.X * 0.2126f + c.Y * 0.7152f + c.Z * 0.0722f;
        // 1) knalliges Grün entsättigen und zu Gelbgrün schieben (nur dort, wo Grün klar überwiegt)
        float gd = Math.Clamp(c.Y - MathF.Max(c.X, c.Z), 0f, 1f);
        float w = Smooth(0.02f, 0.22f, gd);
        c = c.Lerp(new Vector3(l, l, l), 0.30f * w);
        c.X += 0.16f * gd * w;
        c.Z -= 0.04f * gd * w;
        // 2) AgX entsättigt helle Farben schon selbst: Gesamtsättigung nicht weiter senken, Mitten leicht anheben (Z4 gedeckt, nicht grau)
        l = c.X * 0.2126f + c.Y * 0.7152f + c.Z * 0.0722f;
        c = new Vector3(l, l, l).Lerp(c, 1.04f);
        // 3) Teiltonung: Schatten kühl (blau-violett), Lichter warm; Mitten unverändert
        float ws = 1f - Smooth(0.05f, 0.45f, l);
        float wh = Smooth(0.55f, 0.95f, l);
        c += ws * new Vector3(-0.010f, -0.004f, 0.018f) * Smooth(0f, 0.08f, l);   // Schwarz bleibt schwarz
        c += wh * new Vector3(0.016f, 0.004f, -0.018f);
        return new Vector3(Math.Clamp(c.X, 0f, 1f), Math.Clamp(c.Y, 0f, 1f), Math.Clamp(c.Z, 0f, 1f));
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Rohdaten der LUT: Scheibe z = Blau, darin x = Rot, y = Grün. Texelmitten (i+0,5)/N, damit die lineare
    /// Abtastung der Engine bei c die Abstimmung von c liefert.</summary>
    public static byte[] LutDaten(int n = LutN)
    {
        var d = new byte[n * n * n * 3];
        int o = 0;
        for (int z = 0; z < n; z++)
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var g = Abstimmung(new Vector3((x + 0.5f) / n, (y + 0.5f) / n, (z + 0.5f) / n));
                    d[o++] = (byte)MathF.Round(g.X * 255f); d[o++] = (byte)MathF.Round(g.Y * 255f); d[o++] = (byte)MathF.Round(g.Z * 255f);
                }
        return d;
    }

    public static ImageTexture3D LutTextur()
    {
        var raw = LutDaten();
        int n = LutN, sl = n * n * 3;
        var slices = new Godot.Collections.Array<Image>();
        for (int z = 0; z < n; z++)
        {
            var b = new byte[sl];
            Buffer.BlockCopy(raw, z * sl, b, 0, sl);
            slices.Add(Image.CreateFromData(n, n, false, Image.Format.Rgb8, b));
        }
        var t = new ImageTexture3D();
        t.Create(Image.Format.Rgb8, n, n, n, false, slices);
        return t;
    }

    /// <summary>Dichte der Nebelschwaden (Faktor auf den Shader) nach Wetter und Tageszeit: nie ganz null am Tag (Ferndunst
    /// über Wald und Tal, Z3), kräftig bei Morgennebel, Nebelwetter und Regen. Stufe 0 = aus, 1 = niedrig, 2 = hoch.</summary>
    public static float SchwadenDichte(float mist, float fogAmt, float rainAmt, float sunLow, float day, int stufe)
    {
        if (stufe <= 0) return 0f;
        float d = 0.006f + 0.010f * sunLow * day + 0.050f * mist + 0.030f * fogAmt + 0.010f * rainAmt;
        return d * (stufe >= 2 ? 1.15f : 1f);
    }

    /// <summary>Lichtschächte (Godrays, Kap. 04a R2): Bei tief stehender Sonne und wenig Wolken streut die Sonne stärker in den
    /// Volumennebel, Baum- und Hausschatten schneiden darin sichtbare Strahlen aus. Der flache Entfernungs-/Höhennebel wirft
    /// keine Schatten und überdeckt die Strahlen (PC-Bild 15.12.: nur heller Dunst) → bei Lichtschacht wird er zurückgenommen
    /// und als Dichte in den Volumennebel verlegt. Rückgabe: Volumenenergie der Sonne, Zusatzdichte Volumennebel,
    /// Faktor für den flachen Nebel (1 = unverändert), Anisotropie (Vorwärtsstreuung zur Sonne). Mittags/bedeckt/nachts neutral.</summary>
    public static (float energie, float dichte, float flach, float aniso) Lichtschacht(float sunLow, float day, float cloud)
    {
        float k = Math.Clamp(sunLow, 0f, 1f) * Math.Clamp(day, 0f, 1f) * (1f - Math.Clamp(cloud, 0f, 1f));
        k = k * k * (3f - 2f * k);
        return (1f + 5f * k, 0.008f * k, 1f - 0.7f * k, 0.6f + 0.25f * k);
    }

    /// <summary>Halbe Kantenlänge der Schwadenbox: so weit reicht der Volumennebel (VolumetricFogLength 120 m).</summary>
    public const float SchwadenRadius = 120f;

    public static FogVolume SchwadenErzeugen(out ShaderMaterial mat)
    {
        var noise = new FastNoiseLite
        {
            NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.035f, Seed = 1611,
            FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 3,
        };
        var tex = new NoiseTexture3D { Width = 64, Height = 32, Depth = 64, Seamless = true, Noise = noise };
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fog_schwaden.gdshader") };
        mat.SetShaderParameter("noise_tex", tex);
        return new FogVolume
        {
            Shape = RenderingServer.FogVolumeShape.Box,
            Size = new Vector3(SchwadenRadius * 2f, 60f, SchwadenRadius * 2f),
            Material = mat,
        };
    }
}
