using Godot;

namespace LordSurvival.World;

/// <summary>
/// Glut-Licht einer Feuerstelle (Board M2-29): Kind-Netze (glühende Kohle, Glutrisse) sind nur sichtbar, solange das Licht an ist.
/// Main.UpdateStationLight schaltet LightEnergy; ohne Feuer kein Licht und kein Glühen.
/// Führt außerdem das Restlicht der Feuerraum-Wände mit dem Umgebungslicht nach (nachts fast aus).
/// </summary>
public partial class GlutLicht : OmniLight3D
{
    private int _state = -1;   // -1 = noch nicht geschaltet (Scheite und Glut beim ersten Bild sicher setzen)
    public override void _Process(double delta)
    {
        var env = GetWorld3D()?.Environment ?? GetViewport()?.World3D?.Environment;
        if (env != null) Fireplace.SetRestlicht(env.AmbientLightEnergy);   // Restlicht im Feuerraum folgt dem Tageslicht
        bool on = LightEnergy > 0f;
        if ((on ? 1 : 0) == _state) return;
        _state = on ? 1 : 0;
        foreach (var c in GetChildren()) if (c is Node3D n) n.Visible = on;
        Fireplace.Burning(this, on);   // Scheite: Rinde kalt, Holzkohle brennend
    }
}
