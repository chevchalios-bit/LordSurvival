using Godot;
using LordSurvival.Env;

namespace LordSurvival.Render;

/// <summary>
/// Streulicht-Ersatz für tiefe Hohlräume (Kamin-Brennraum, Ofenrohr, Nischen): Ohne GI nimmt SSAO dort das Umgebungslicht
/// fast ganz weg (Brennraum Median 1,3). Örtliche ReflectionProbe mit Umgebungslicht im Modus Farbe, das der Tageszeit folgt
/// (Energie = Faktor × aktuelles Spiel-Ambient, Farbe = aktuelle Füllfarbe): nachts dunkel wie der Raum, kein Glimmen
/// (Bild-QS 9.12.). Kein Licht, kein Draw Call. Größe = Kasten des Hohlraums, als Kind des Möbels setzen. Der Kasten muss
/// den GANZEN Hohlraum samt Rückwand umschließen (Fläche außerhalb = kein Licht). Überblendrand 5 cm statt Godot-Standard
/// 1 m (sonst ist ein kleiner Kasten innen nahezu wirkungslos). Richtwert kamin_1 bei Brennraum-Albedo 0,03: Faktor ~12.
/// </summary>
public partial class HohlraumLicht : ReflectionProbe
{
    /// <summary>Anteil des Spiel-Ambients im Hohlraum (Abgleich auf Brennraum-Median 18–30 bei Tag).</summary>
    [Export] public float Faktor = 0.15f;
    private double _t;

    public override void _Ready()
    {
        Interior = true; BoxProjection = false; UpdateMode = UpdateModeEnum.Once; EnableShadows = false;
        Intensity = 0.3f; MaxDistance = 0f; BlendDistance = 0.05f; AmbientMode = AmbientModeEnum.Color;
        Abgleich();
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.5) return;   // zweimal je Sekunde reicht (Tageszeit, Wolken)
        _t = 0; Abgleich();
    }

    private void Abgleich()
    {
        AmbientColor = EnvController.AmbientFarbeJetzt;
        AmbientColorEnergy = Faktor * EnvController.AmbientJetzt;
    }
}
