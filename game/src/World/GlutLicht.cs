using Godot;

namespace LordSurvival.World;

/// <summary>
/// Glut-Licht einer Feuerstelle (Board M2-29): Kind-Netze (glühende Kohle, Glutrisse) sind nur sichtbar, solange das Licht an ist.
/// Main.UpdateStationLight schaltet LightEnergy; ohne Feuer kein Licht und kein Glühen.
/// Führt außerdem das Restlicht der Feuerraum-Wände mit dem Umgebungslicht nach (nachts fast aus).
/// </summary>
public partial class GlutLicht : OmniLight3D
{
    private bool _on = true;
    public override void _Process(double delta)
    {
        var env = GetWorld3D()?.Environment ?? GetViewport()?.World3D?.Environment;
        if (env != null) Fireplace.SetRestlicht(env.AmbientLightEnergy);   // Restlicht im Feuerraum folgt dem Tageslicht
        bool on = LightEnergy > 0f;
        if (on == _on) return;
        _on = on;
        foreach (var c in GetChildren()) if (c is Node3D n) n.Visible = on;
    }
}
