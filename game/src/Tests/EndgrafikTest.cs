using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Env;
using LordSurvival.UI.Menu;

namespace LordSurvival.Tests;

/// <summary>
/// Endgrafik Stufe 2/3 (Master v19 04a „Kamera und Farbe“, 04b „Tageslicht“/„Wetter“, Nachtrag M Z1–Z4):
/// Sonnenfarbe, Farb-LUT, Menü-Stufen und Schwadendichte ohne Grafik prüfen. LS_TEST=EndgrafikTest.
/// </summary>
public static class EndgrafikTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("EndgrafikTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Endgrafik: Sonnenfarbe nach Kelvin (Z1 3200–3800 K tief, Tageslicht hoch)", Sonne);
        Try("Endgrafik: Farb-LUT gedeckt, Grau neutral, Grün zu Gelbgrün (Z2/Z4)", Lut);
        Try("Endgrafik: Menü-Stufen Farbabstimmung/Wolken/Schwaden gespeichert", Menue);
        Try("Endgrafik: Schwadendichte nach Wetter, Stufe aus = 0", Schwaden);
        Try("Endgrafik: Abendhimmel oben grau statt mauve (Z3), Gegenprobe alter Zenit mauve", AbendHimmel);
        Try("Endgrafik: Himmels-Hash ganzzahlig (keine Facettenkanten in Schleierwolken, Fund 15.12.)", HimmelHash);
        Try("Endgrafik: Hochskalierung FSR 2 (Stufen 67/59/50 %, FXAA aus), aus = alter Weg, Standard aus (10e)", HochskalierungPruefen);
        Try("Endgrafik: Hochskalierung verdrahtet (Main.ApplyQuality liest Einstellung + Anwenden, MainUi wendet bei Änderung an)", HochskalierungVerdrahtung);
        Try("Endgrafik: EnvController mit Farbabstimmung 0 = ACES, Sättigung 0,92, keine LUT; 1 = AgX + LUT", Umgebung);
        return res;
    }

    private static (bool, string) Sonne()
    {
        var d65 = Endgrafik.Kelvin(6500);
        float kTief = Endgrafik.SonnenKelvin(0.02f), kHoch = Endgrafik.SonnenKelvin(0.8f);
        var tief = Endgrafik.SonnenFarbe(0.02f); var hoch = Endgrafik.SonnenFarbe(0.8f);
        bool ok = d65.R > 0.97f && d65.G > 0.93f && d65.B > 0.9f
                  && kTief >= 3200 && kTief <= 3800 && kHoch >= 5400
                  && tief.R / tief.B > 1.6f && hoch.B > 0.8f && hoch.R >= 0.99f
                  && Endgrafik.SonnenKelvin(0.1f) < Endgrafik.SonnenKelvin(0.3f);
        return (ok, $"D65 {d65.R:0.00}/{d65.G:0.00}/{d65.B:0.00}, tief {kTief:0} K R/B {tief.R / tief.B:0.00}, hoch {kHoch:0} K B {hoch.B:0.00}");
    }

    private static (bool, string) HochskalierungPruefen()
    {
        var vp = new SubViewport();
        try
        {
            Render.Hochskalierung.Anwenden(vp, 2, 0.85f);
            bool fsr = vp.Scaling3DMode == Viewport.Scaling3DModeEnum.Fsr2 && MathF.Abs(vp.Scaling3DScale - 0.59f) < 0.001f
                       && vp.ScreenSpaceAA == Viewport.ScreenSpaceAAEnum.Disabled && !vp.UseTaa;
            Render.Hochskalierung.Anwenden(vp, 9, 0.85f);   // außerhalb geklemmt auf „Leistung“
            bool klemm = MathF.Abs(vp.Scaling3DScale - 0.5f) < 0.001f;
            Render.Hochskalierung.Anwenden(vp, 0, 0.85f);
            bool aus = vp.Scaling3DMode == Viewport.Scaling3DModeEnum.Bilinear && MathF.Abs(vp.Scaling3DScale - 0.85f) < 0.001f
                       && vp.ScreenSpaceAA == Viewport.ScreenSpaceAAEnum.Fxaa;
            bool std = new GameSettings().Hochskalierung == 0;
            var cf = new ConfigFile(); cf.SetValue("einstellungen", nameof(GameSettings.Hochskalierung), 3);
            bool rund = GameSettings.LoadFrom(cf).Hochskalierung == 3 && GameSettings.LoadFrom(new ConfigFile()).Hochskalierung == 0;
            return (fsr && klemm && aus && std && rund, $"fsr {fsr}, klemm {klemm}, aus {aus}, Standard aus {std}, gespeichert {rund}");
        }
        finally { vp.Free(); }
    }

    /// <summary>Quelltext-Wächter (Code-QS P1): rot, sobald einer der beiden Aufrufwege fehlt.</summary>
    private static (bool, string) HochskalierungVerdrahtung()
    {
        string Lies(string res) => System.IO.File.ReadAllText(ProjectSettings.GlobalizePath(res));
        string main = Lies("res://src/Main.cs"), ui = Lies("res://src/MainUi.cs");
        int a = main.IndexOf("private void ApplyQuality()", StringComparison.Ordinal);
        int e = a < 0 ? -1 : main.IndexOf("\n    }\n", a, StringComparison.Ordinal);
        string rumpf = a < 0 || e < 0 ? "" : main[a..e];
        bool liest = System.Text.RegularExpressions.Regex.IsMatch(rumpf, @"_hochskalierung\s*=\s*Math\.Clamp\(UI\.Menu\.GameSettings\.Current\.Hochskalierung");
        bool wendet = System.Text.RegularExpressions.Regex.IsMatch(rumpf, @"Hochskalierung\.Anwenden\(\s*\w+\s*,\s*_hochskalierung");
        bool uiWeg = System.Text.RegularExpressions.Regex.IsMatch(ui, @"_hochskalierung\s*!=\s*Math\.Clamp\(s\.Hochskalierung[^\n]*ApplyQuality\(\)");
        return (liest && wendet && uiWeg, $"ApplyQuality liest Einstellung {liest}, ruft Anwenden {wendet}, MainUi wendet bei Änderung an {uiWeg}");
    }

    private static float Sat(Vector3 c) { float mx = MathF.Max(c.X, MathF.Max(c.Y, c.Z)), mn = MathF.Min(c.X, MathF.Min(c.Y, c.Z)); return mx <= 0 ? 0 : (mx - mn) / mx; }

    private static (bool, string) Lut()
    {
        var g = Endgrafik.Abstimmung(new Vector3(0.5f, 0.5f, 0.5f));
        float greyDev = MathF.Max(MathF.Abs(g.X - 0.5f), MathF.Max(MathF.Abs(g.Y - 0.5f), MathF.Abs(g.Z - 0.5f)));
        var schwarz = Endgrafik.Abstimmung(Vector3.Zero); var weiss = Endgrafik.Abstimmung(Vector3.One);
        var gras = new Vector3(0.25f, 0.55f, 0.15f); var grasN = Endgrafik.Abstimmung(gras);
        float satVor = Sat(gras), satNach = Sat(grasN);
        bool gelber = grasN.X / grasN.Y > gras.X / gras.Y + 0.05f;
        var schatten = Endgrafik.Abstimmung(new Vector3(0.2f, 0.2f, 0.2f)); var licht = Endgrafik.Abstimmung(new Vector3(0.85f, 0.85f, 0.85f));
        bool kuehl = schatten.Z > schatten.X, warm = licht.X > licht.Z;
        // Graurampe monoton (kein Kippen der Helligkeit)
        bool mono = true; float last = -1;
        for (int i = 0; i <= 64; i++) { var c = Endgrafik.Abstimmung(new Vector3(i / 64f, i / 64f, i / 64f)); float l = c.X * 0.2126f + c.Y * 0.7152f + c.Z * 0.0722f; if (l < last - 1e-4f) mono = false; last = l; }
        var daten = Endgrafik.LutDaten();
        bool len = daten.Length == Endgrafik.LutN * Endgrafik.LutN * Endgrafik.LutN * 3;
        // Texelmitte: Eintrag (x=31,y=0,z=0) = Abstimmung((31,5/32, 0,5/32, 0,5/32))
        var e = Endgrafik.Abstimmung(new Vector3(31.5f / 32f, 0.5f / 32f, 0.5f / 32f));
        int o = 31 * 3;
        bool ort = Math.Abs(daten[o] - MathF.Round(e.X * 255)) <= 1 && Math.Abs(daten[o + 2] - MathF.Round(e.Z * 255)) <= 1;
        bool ok = greyDev < 0.02f && schwarz.Length() < 0.02f && weiss.X > 0.97f && weiss.Y > 0.97f && weiss.Z > 0.95f
                  && satNach < satVor * 0.85f && gelber && kuehl && warm && mono && len && ort;
        return (ok, $"Grau Abw. {greyDev:0.000}, Gras Sättigung {satVor:0.00}→{satNach:0.00}, R/G {gras.X / gras.Y:0.00}→{grasN.X / grasN.Y:0.00}, Schatten B-R {schatten.Z - schatten.X:0.000}, Licht R-B {licht.X - licht.Z:0.000}, monoton {mono}, LUT {daten.Length} B");
    }

    private static (bool, string) Menue()
    {
        var neu = new GameSettings();
        bool std = neu.Farbabstimmung == 1 && neu.Wolken == 1 && neu.Schwaden == 1;
        var cf = new ConfigFile();
        cf.SetValue("einstellungen", nameof(GameSettings.Farbabstimmung), 0);
        cf.SetValue("einstellungen", nameof(GameSettings.Wolken), 0);
        cf.SetValue("einstellungen", nameof(GameSettings.Schwaden), 2);
        var s = GameSettings.LoadFrom(cf);
        bool rund = s.Farbabstimmung == 0 && s.Wolken == 0 && s.Schwaden == 2;
        var alt = GameSettings.LoadFrom(new ConfigFile());   // alte Datei ohne die Schlüssel → Standard
        bool altOk = alt.Farbabstimmung == 1 && alt.Wolken == 1 && alt.Schwaden == 1;
        return (std && rund && altOk, $"Standard {std}, gelesen {rund}, alte Datei {altOk}");
    }

    private static (bool, string) Schwaden()
    {
        float aus = Endgrafik.SchwadenDichte(1f, 1f, 1f, 1f, 1f, 0);
        float mittagKlar = Endgrafik.SchwadenDichte(0f, 0f, 0f, 0f, 1f, 1);
        float abend = Endgrafik.SchwadenDichte(0f, 0f, 0f, 1f, 1f, 1);
        float morgen = Endgrafik.SchwadenDichte(1f, 0f, 0f, 0.6f, 0.7f, 1);
        float nebel = Endgrafik.SchwadenDichte(0.6f, 1f, 0f, 0f, 1f, 2);
        bool ok = aus == 0f && mittagKlar > 0f && abend > mittagKlar && morgen > mittagKlar * 4f && nebel > morgen * 0.9f;
        return (ok, $"aus {aus}, Mittag {mittagKlar:0.000}, Abend {abend:0.000}, Morgennebel {morgen:0.000}, Nebel hoch {nebel:0.000}");
    }

    private static (bool, string) Umgebung()
    {
        var alt = GameSettings.Current;
        var env = new EnvController();
        try
        {
            var s0 = new GameSettings { Farbabstimmung = 0, Wolken = 0, Schwaden = 0 };
            GameSettings.SetzeFuerTest(s0);
            env.Init(0x10D5, 10.0, null);
            bool aus = env.Env.TonemapMode == Godot.Environment.ToneMapper.Aces && Math.Abs(env.Env.AdjustmentSaturation - 0.92f) < 1e-4f
                       && env.Env.AdjustmentColorCorrection == null && !env.Farbabstimmung;
            GameSettings.SetzeFuerTest(new GameSettings { Farbabstimmung = 1, Wolken = 1, Schwaden = 0 });
            env.EndgrafikAnwenden();
            bool an = env.Env.TonemapMode == Godot.Environment.ToneMapper.Agx && env.Env.AdjustmentColorCorrection != null && env.Farbabstimmung;
            GameSettings.SetzeFuerTest(s0);
            env.EndgrafikAnwenden();
            bool zurueck = env.Env.TonemapMode == Godot.Environment.ToneMapper.Aces && env.Env.AdjustmentColorCorrection == null;
            return (aus && an && zurueck, $"aus {aus}, an {an}, zurück {zurueck}");
        }
        finally { GameSettings.SetzeFuerTest(alt); env.Free(); }
    }

    /// <summary>Spiegelt den Himmelsverlauf aus sky.gdshader (Verlauf pow(up,0.45) + Abendhof) bei tiefer Sonne und prüft
    /// über Höhe und Sonnenwinkel, dass kein Mauve entsteht (Rot und Blau beide über Grün). Gegenprobe: der alte blaue Zenit muss es zeigen.</summary>
    private static (bool, string) AbendHimmel()
    {
        const float elev = 0.225f;   // Spielbild „abend“ (18:54 Uhr)
        var sun = Endgrafik.SonnenFarbe(elev);
        var warmAlt = new Color(sun.R, sun.G * 0.64f, sun.B * 0.34f);
        var warm = new Color(sun.R, sun.G * 0.74f, sun.B * 0.42f);   // wie sky.gdshader
        var tagTop = new Color(0.20f, 0.36f, 0.62f);
        float low = 1f - elev / 0.35f, day = Math.Clamp((elev + 0.08f) / 0.35f, 0f, 1f);
        var hor = new Color(0.66f, 0.70f, 0.74f).Lerp(new Color(0.98f, 0.62f, 0.28f), Endgrafik.AbendHorizont(elev, day, 0f));
        int Mauve(Color top, Color warm)
        {
            int n = 0;
            for (float up = 0.05f; up <= 1f; up += 0.05f)
                for (float cs = -1f; cs <= 1f; cs += 0.1f)
                {
                    var c = hor.Lerp(top, MathF.Pow(up, 0.45f));
                    float g = MathF.Pow(MathF.Max(cs, 0f), 3f) * 0.9f + MathF.Pow(MathF.Max(cs, 0f), 24f) * 0.8f;
                    c += warm * (g * low * day * (1f - up * 0.7f) * 0.85f);
                    if (c.R > c.G + 0.02f && c.B > c.G + 0.02f) n++;   // sichtbarer Purpurstich (Rot und Blau über Grün)
                }
            return n;
        }
        var neu = Endgrafik.AbendZenit(tagTop, elev, day, 0f);
        var mittag = Endgrafik.AbendZenit(tagTop, 0.9f, 1f, 0f);
        int nNeu = Mauve(neu, warm), nAlt = Mauve(tagTop, warmAlt);
        float hw = Endgrafik.AbendHorizont(elev, day, 0f);
        bool ok = nNeu == 0 && nAlt > 0 && hw > 0.45f && hw <= 0.55f && Endgrafik.AbendHorizont(0.9f, 1f, 0f) == 0f && mittag.IsEqualApprox(tagTop) && MathF.Abs(neu.B - neu.R) < 0.15f;
        return (ok, $"Horizont-Orange 18:54 {hw:0.00} (alt {Math.Clamp(low * day * 1.25f, 0f, 1f):0.00}), Mauve-Punkte neu {nNeu}, alt {nAlt} (muss > 0), Zenit abends ({neu.R:0.00}, {neu.G:0.00}, {neu.B:0.00}), mittags unverändert {mittag.IsEqualApprox(tagTop)}");
    }

    /// <summary>Wächter: sky.gdshader nutzt den Ganzzahl-Gitter-Hash. Der alte fract(p * 123.34)-Hash ist für ganzzahlige
    /// Gitterpunkte linear (i · 0,34 mod 1) und zeichnete gerade Facettenkanten mit Kreuzungen in die Schleierwolken.</summary>
    private static (bool, string) HimmelHash()
    {
        string sh = Godot.FileAccess.GetFileAsString("res://shaders/sky.gdshader");
        bool alt = sh.Contains("fract(p * vec2(123.34, 456.21))");
        bool neu = sh.Contains("uvec2 v = uvec2(ivec2(floor(p))");
        return (!alt && neu, $"alter Hash {(alt ? "noch drin" : "weg")}, Ganzzahl-Hash {(neu ? "da" : "fehlt")}");
    }
}
