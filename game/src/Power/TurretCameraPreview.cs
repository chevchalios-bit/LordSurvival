using System;
using Godot;

namespace LordSurvival.Power;

/// <summary>
/// Kamera-Vorschau zum Ausrichten eines Geschützturms (7 Days: Vorschaubild unten links im Turm-Fenster, Klick ins Bild richtet aus;
/// blauer Kegel zeigt den Schwenkbereich). Leistung: Das SubViewport gibt es nur, solange das Fenster offen ist (geschlossen 0 Kosten),
/// kleine Auflösung, eigene Kamera, keine Schatten/Effekte darin (Einstellung „Vorschau-Qualität“ im Grafikmenü später).
/// </summary>
public partial class TurretCameraPreview : Node
{
    public static readonly Vector2I Size = new(384, 216);
    public const float FovDeg = 60f;
    public SubViewport View { get; private set; }
    private Camera3D _cam;
    public bool IsOpen => View != null;

    /// <summary>Öffnet die Vorschau an der Mündung des Turms (Blickrichtung = eingestellte Ausrichtung).</summary>
    public void Open(Vector3 muzzle, float yawDeg, float pitchDeg)
    {
        if (View != null) { Aim(muzzle, yawDeg, pitchDeg); return; }
        View = new SubViewport { Size = Size, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Disabled, PositionalShadowAtlasSize = 0 };
        _cam = new Camera3D { Fov = FovDeg, Near = 0.05f, Far = 60f, Current = true };
        View.AddChild(_cam);
        AddChild(View);
        Aim(muzzle, yawDeg, pitchDeg);
    }

    public void Aim(Vector3 muzzle, float yawDeg, float pitchDeg)
    {
        if (_cam == null) return;
        _cam.Position = muzzle;
        // Welt-Gier 0 = +Z (wie TurretSystem); Godot-Kamera blickt nach -Z → 180° drehen
        _cam.Rotation = new Vector3(Mathf.DegToRad(pitchDeg), Mathf.DegToRad(yawDeg + 180f), 0);
    }

    public void Close()
    {
        if (View == null) return;
        View.QueueFree(); View = null; _cam = null;
    }

    public override void _ExitTree() => Close();

    /// <summary>Klick ins Vorschaubild (uv 0..1, 0,5/0,5 = Mitte) → neue Ausrichtung. Gier frei, Neigung im Bereich des Turms.</summary>
    public static (float yaw, float pitch) ClickToAim(float u, float v, float curYaw, float curPitch, float pitchRange, float aspect = 16f / 9f)
    {
        float vHalf = FovDeg * 0.5f;
        float hHalf = MathF.Atan(MathF.Tan(vHalf * MathF.PI / 180f) * aspect) * 180f / MathF.PI;
        float yaw = curYaw + (u - 0.5f) * 2f * hHalf;
        float pitch = curPitch - (v - 0.5f) * 2f * vHalf;
        yaw %= 360f; if (yaw > 180f) yaw -= 360f; if (yaw < -180f) yaw += 360f;
        return (yaw, Math.Clamp(pitch, -pitchRange * 0.5f, pitchRange * 0.5f));
    }
}
