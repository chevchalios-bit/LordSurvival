using System;
using Godot;

namespace LordSurvival.Render;

/// <summary>
/// Hochskalierung (Master v19 10e „Bildverbesserung“; Lord 15.12. Ja zu FSR 2): rendert die 3D-Szene intern kleiner und rechnet
/// mit AMD FSR 2 (in Godot eingebaut, MIT) auf die Bildschirmauflösung hoch. FSR 2 bringt eine eigene zeitliche Kantenglättung mit,
/// deshalb ist FXAA dabei aus. Godot verschiebt die Mip-Stufen selbst passend zur Skala. „Aus“ = alter Weg (bilinear, Skala nach
/// Qualitätsstufe, FXAA). Die 144 echten FPS gelten ohne Hochskalierung. DLSS/XeSS: vorgemerkt (nicht in Godot enthalten).
/// </summary>
public static class Hochskalierung
{
    public static readonly string[] Stufen = { "aus", "Qualität", "Ausgewogen", "Leistung" };
    /// <summary>Interne Skala je Stufe (FSR-2-Vorgaben: 1,5×, 1,7×, 2,0×).</summary>
    public static readonly float[] Skalen = { 1f, 0.67f, 0.59f, 0.5f };
    public const float Schaerfe = 0.2f;   // FSR-Schärfung (0 = stark … 2 = aus), Godot-Standard

    public static void Anwenden(Viewport vp, int stufe, float basisSkala)
    {
        if (vp == null) return;
        stufe = Math.Clamp(stufe, 0, Skalen.Length - 1);
        if (stufe == 0)
        {
            vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            vp.Scaling3DScale = basisSkala;
            vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
            Melden(vp, stufe);
            return;
        }
        vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2;
        vp.Scaling3DScale = Skalen[stufe];
        vp.FsrSharpness = Schaerfe;
        vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;   // FSR 2 glättet selbst; FXAA darauf macht nur weich
        vp.UseTaa = false;                                          // FSR 2 ersetzt TAA
        Melden(vp, stufe);
    }

    /// <summary>Spielnachweis (Prüfliste W): tatsächliche Viewport-Werte ins Log, nur bei Änderung (kein Text je Bild).</summary>
    private static int _gemeldet = -1;
    private static void Melden(Viewport vp, int stufe)
    {
        if (stufe == _gemeldet) return;
        _gemeldet = stufe;
        GD.Print($"GRAFIK Hochskalierung: Stufe {stufe}, Modus {vp.Scaling3DMode}, Skala {vp.Scaling3DScale:0.00}, AA {vp.ScreenSpaceAA}");
    }
}
