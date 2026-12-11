using System;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>
/// Bild-in-Bild-Zielfernrohr (Master v19 S19.1): Rohr und Linse als eigene Blöcke aus Grundkörpern, dahinter eine zweite Kamera,
/// die nur beim Zielen rendert. Vergrößerung nur innerhalb der Linse, der Rest des Bildes bleibt unverändert.
/// Lokales -Z des Knotens = Zielrichtung, Ursprung = Mitte der Okularlinse (dem Auge zugewandt).
/// </summary>
public sealed partial class ScopePip : Node3D
{
    public ScopeDef Def { get; private set; }
    /// <summary>Mitte des Okulars (Auge) und des Objektivs: ersetzen Kimme und Korn für die Visierlinie.</summary>
    public Node3D Okular, Objektiv;
    public SubViewport View { get; private set; }
    public Camera3D ViewCam { get; private set; }
    private ShaderMaterial _mat;
    private static Shader _shader;
    private static StandardMaterial3D _metall;

    public static ScopePip Create(ScopeDef d)
    {
        var s = new ScopePip { Def = d, Name = "Zielfernrohr_" + d.Id };
        s.Okular = new Node3D { Name = "Visier_Kimme" }; s.AddChild(s.Okular);
        s.Objektiv = new Node3D { Name = "Visier_Korn", Position = new Vector3(0, 0, -d.LaengeM) }; s.AddChild(s.Objektiv);
        _metall ??= new StandardMaterial3D { AlbedoColor = new Color(0.09f, 0.09f, 0.1f), Metallic = 0.7f, Roughness = 0.45f };
        // Rohr: Zylinder entlang Z, Gehäuse am Okular und Objektiv etwas weiter
        float r = d.LinseM * 1.22f;
        s.Ring(r, d.LaengeM, new Vector3(0, 0, -d.LaengeM * 0.5f));
        s.Ring(r * 1.18f, Math.Min(0.035f, d.LaengeM * 0.35f), new Vector3(0, 0, -0.0175f));
        s.Ring(r * 1.3f, Math.Min(0.05f, d.LaengeM * 0.4f), new Vector3(0, 0, -d.LaengeM + 0.025f));
        // Linse: Scheibe am Okular, zeigt das Bild der zweiten Kamera
        _shader ??= GD.Load<Shader>("res://shaders/scope_lens.gdshader");
        s.View = new SubViewport
        {
            Size = new Vector2I(d.Aufloesung, d.Aufloesung), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            Msaa3D = Viewport.Msaa.Disabled, ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled, TransparentBg = false, HandleInputLocally = false, AudioListenerEnable3D = false,
        };
        s.ViewCam = new Camera3D { Fov = ScopeDefs.KameraFov(d), Near = 0.6f, Far = 600f, Current = true };
        s.View.AddChild(s.ViewCam); s.AddChild(s.View);
        s._mat = new ShaderMaterial { Shader = _shader };
        s._mat.SetShaderParameter("ansicht", s.View.GetTexture());
        s._mat.SetShaderParameter("absehen", d.Absehen);
        s._mat.SetShaderParameter("aktiv", 0f);
        var lens = new MeshInstance3D { Name = "Linse", Mesh = new QuadMesh { Size = new Vector2(d.LinseM * 2f, d.LinseM * 2f) }, MaterialOverride = s._mat, Position = new Vector3(0, 0, 0.002f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        s.AddChild(lens);
        return s;
    }

    private void Ring(float radius, float laenge, Vector3 pos)
    {
        var m = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = laenge, RadialSegments = 20, Rings = 1 }, MaterialOverride = _metall, Position = pos, RotationDegrees = new Vector3(90, 0, 0) };
        m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(m);
    }

    /// <summary>Zweite Kamera nur bei angelegter Waffe (aim &gt; 0,6) rendern lassen; sonst aus (0 ms). Die Kamera sitzt am Auge und blickt entlang der Rohrachse.</summary>
    public void Sync(Camera3D eye, float aim)
    {
        bool an = aim > 0.6f && eye != null && IsInsideTree();
        var mode = an ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (View.RenderTargetUpdateMode != mode) View.RenderTargetUpdateMode = mode;
        _mat.SetShaderParameter("aktiv", an ? Math.Clamp((aim - 0.6f) / 0.4f, 0f, 1f) : 0f);
        if (!an) return;
        ViewCam.GlobalTransform = new Transform3D(GlobalBasis.Orthonormalized(), eye.GlobalPosition);
        ViewCam.Far = eye.Far;
    }
}
