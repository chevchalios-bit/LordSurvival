using Godot;

namespace LordSurvival.World;

/// <summary>
/// Glut-Licht einer Feuerstelle (Board M2-29): Kind-Netze (glühende Kohle, Glutrisse) sind nur sichtbar, solange das Licht an ist.
/// Main.UpdateStationLight schaltet LightEnergy; ohne Feuer kein Licht und kein Glühen.
/// </summary>
public partial class GlutLicht : OmniLight3D
{
    private bool _on = true;
    public override void _Process(double delta)
    {
        bool on = LightEnergy > 0f;
        if (on == _on) return;
        _on = on;
        foreach (var c in GetChildren()) if (c is Node3D n) n.Visible = on;
    }
}
