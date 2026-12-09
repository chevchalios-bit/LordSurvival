using Godot;
using LordSurvival.Env;

namespace LordSurvival.Render;

/// <summary>
/// Streulicht-Ersatz für Kamin-Brennräume und tiefe Nischen, Nachfolger von <see cref="HohlraumLicht"/>: Ein Probe-Ambient wird von
/// SSAO/SSIL bildschirmabhängig verdeckt, das gibt runde Lichtkegel und Säume an Gitterstäben (Bild-QS 9.12., kamin_1). Dieses
/// schattenlose Punktlicht ohne Glanzanteil (LightSpecular 0) wirkt wie gestreutes Raumlicht und wird von SSAO/SSIL nicht verdeckt.
/// Energie = Faktor × aktuelles Spiel-Ambient, Farbe = Füllfarbe: folgt der Tageszeit, nachts dunkel wie der Raum, kein Glimmen.
/// Kein Schatten, kein Draw Call. Als Kind des Möbels an die Öffnung setzen (leicht vor die Rückwand), Reichweite = Hohlraumtiefe.
/// </summary>
public partial class HohlraumFuelllicht : OmniLight3D
{
    /// <summary>Anteil des Spiel-Ambients (Abgleich auf Rückplatte Median 18–30 bei Tag).</summary>
    [Export] public float Faktor = 0.14f;   // kamin_1: 0,18 gab Rückplatte 31 → 0,14 ≈ 27
    /// <summary>Grafikoption (T8, docs/GRAFIKOPTIONEN.md): in jeder Qualitätsstufe abschaltbar. LS_AUS=fuelllicht schaltet es zum Messen ab.</summary>
    public static bool Erlaubt = !EnvController.Aus("fuelllicht");
    /// <summary>Ober-QS Liste A: höchstens 16 gleichzeitig aktiv (die nächsten zur Kamera), Abschaltdistanz ≤ 15 m.</summary>
    public static readonly int MaxAktiv = int.TryParse(System.Environment.GetEnvironmentVariable("LS_FUELLLICHT"), out var n) ? n : 16;   // Messlauf: LS_FUELLLICHT=0/16/64
    public const float AbschaltM = 15f;
    private static readonly System.Collections.Generic.List<HohlraumFuelllicht> _alle = new();
    private static ulong _rangFrame;
    private double _t;

    public override void _Ready()
    {
        ShadowEnabled = false; LightSpecular = 0f; OmniAttenuation = 0.6f;
        if (OmniRange > 2f) OmniRange = 0.7f;
        DistanceFadeEnabled = true; DistanceFadeBegin = AbschaltM - 3f; DistanceFadeLength = 3f;   // aus ab 15 m
        Abgleich();
    }

    public override void _EnterTree() => _alle.Add(this);
    public override void _ExitTree() => _alle.Remove(this);

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.5) return;
        _t = 0; Abgleich();
        Rang();
    }

    /// <summary>Höchstens 16 nächste Lichter in ≤ 15 m an, Rest aus (einmal je Bild, vom ersten Licht, das dran ist).</summary>
    private void Rang()
    {
        ulong f = Engine.GetProcessFrames();
        if (f == _rangFrame) return;
        _rangFrame = f;
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        var p = cam.GlobalPosition;
        _alle.Sort((a, b) => a.GlobalPosition.DistanceSquaredTo(p).CompareTo(b.GlobalPosition.DistanceSquaredTo(p)));
        for (int i = 0; i < _alle.Count; i++)
            _alle[i].Visible = Erlaubt && i < MaxAktiv && _alle[i].GlobalPosition.DistanceTo(p) <= AbschaltM;
    }

    private void Abgleich()
    {
        LightColor = EnvController.AmbientFarbeJetzt;
        LightEnergy = Faktor * EnvController.AmbientJetzt;
    }
}
