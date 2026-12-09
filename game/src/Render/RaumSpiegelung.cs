using Godot;

namespace LordSurvival.Render;

/// <summary>
/// Spiegelung im Innenraum für Metall, Spiegel und Glanz (Armaturen, Goldrahmen, Badspiegel, Wasserhähne): Innen schaltet
/// EnvController die Himmelsspiegelung ab (sonst leuchtet Metall im dunklen Raum mit Himmelslicht), dadurch wird Metall ohne
/// Probe schwarz. Eine ReflectionProbe je Raum, Kasten = Raum (Box-Projektion, damit Spiegel/Hähne die Wände an der
/// richtigen Stelle zeigen), einmal beim Laden aufgenommen, ohne Umgebungslicht (das liefert weiter das Spiel-Ambient).
/// Kein Draw Call im Betrieb; Kosten einmalig (6 Seiten beim Laden) + Atlasplatz. Nur in Räumen mit Metall/Spiegel setzen.
/// Grafikoption T8: Erlaubt = false oder LS_AUS=raumspiegel schaltet alle ab (Metall wird dann dunkel, aber nicht schwarz,
/// wenn das Material Rauheit ≥ 0,3 hat).
/// </summary>
public partial class RaumSpiegelung : ReflectionProbe
{
    public static bool Erlaubt = !LordSurvival.Env.EnvController.Aus("raumspiegel");

    public override void _Ready()
    {
        Visible = Erlaubt;
        Interior = true; BoxProjection = true; UpdateMode = UpdateModeEnum.Once; EnableShadows = false;
        Intensity = 1f; MaxDistance = 0f;
        BlendDistance = 0.05f;   // Kasten = Raum + 0,2 m je Seite; ein größerer Rand würde Wandspiegel ausblenden
        AmbientMode = AmbientModeEnum.Color;
        Abgleich();
    }

    private double _t;
    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.5) return;
        _t = 0; Abgleich();
    }

    /// <summary>Eine Interior-Probe ersetzt das Ambient im Raum: hier dasselbe Spiel-Ambient wie sonst (folgt der Tageszeit).</summary>
    private void Abgleich()
    {
        AmbientColor = LordSurvival.Env.EnvController.AmbientFarbeJetzt;
        AmbientColorEnergy = LordSurvival.Env.EnvController.AmbientJetzt;
    }
}
