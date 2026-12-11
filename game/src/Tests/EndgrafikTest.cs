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
}
