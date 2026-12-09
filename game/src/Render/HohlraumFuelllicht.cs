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
    private double _t;

    public override void _Ready()
    {
        ShadowEnabled = false; LightSpecular = 0f; OmniAttenuation = 0.6f;
        if (OmniRange > 2f) OmniRange = 0.7f;
        DistanceFadeEnabled = true; DistanceFadeBegin = 20f; DistanceFadeLength = 5f;
        Abgleich();
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.5) return;
        _t = 0; Abgleich();
    }

    private void Abgleich()
    {
        LightColor = EnvController.AmbientFarbeJetzt;
        LightEnergy = Faktor * EnvController.AmbientJetzt;
    }
}
