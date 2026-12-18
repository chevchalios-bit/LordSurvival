using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Werkzeug (Stufe 5 Endgrafik, Kapitel 04a/13d): backt je Scan-Baum 8 Ansichten rundum (orthografisch) in 3 Höhenringen
/// (0°, 25°, 50° von oben, Lord 17.12. „Impostor wie GTA VI“: Wald auch vom Hügel richtig) als Albedo und Baumraum-Normale.
/// Bildrahmen in allen Ringen Rahmen × (Breite, Höhe) um die halbe Baumhöhe, damit die Krone von schräg oben nicht abgeschnitten wird. Aufruf: Szene res://assets/materials/baum_backen.tscn (Vulkan, nicht headless), Ausgabe
/// LS_BACKEN_AUS (Standard /tmp/impostor). Der Atlas entsteht danach mit tools/baeume/impostor_atlas.py.
/// </summary>
public partial class BaumImpostorBacken : Node3D
{
    public const int Ansichten = 8, BildB = 256, BildH = 384;
    public static readonly float[] RingGrad = { 0f, 25f, 50f };
    public const float Rahmen = 1.2f;

    public override async void _Ready()
    {
        string aus = System.Environment.GetEnvironmentVariable("LS_BACKEN_AUS") ?? "/tmp/impostor";
        Directory.CreateDirectory(aus);
        var vp = new SubViewport { Size = new Vector2I(BildB, BildH), TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X };
        AddChild(vp);
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Near = 0.1f, Far = 200f };
        vp.AddChild(cam);
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.ClearColor, BackgroundColor = new Color(0, 0, 0, 0) };
        vp.AddChild(new WorldEnvironment { Environment = env });
        var sh = GD.Load<Shader>("res://shaders/baum_backen.gdshader");
        var info = new List<string>();
        foreach (var name in TreeModels.BirkenNamen.Concat(TreeModels.NadelNamen))
        {
            var mesh = TreeModels.Birke(name);
            if (mesh == null) { GD.PrintErr($"BACKEN: {name} fehlt"); continue; }
            var aabb = mesh.GetAabb();
            float rad = MathF.Max(MathF.Max(MathF.Abs(aabb.Position.X), MathF.Abs(aabb.End.X)), MathF.Max(MathF.Abs(aabb.Position.Z), MathF.Abs(aabb.End.Z)));
            float h = aabb.End.Y * 1.02f, w = 2f * rad * 1.02f;
            h = MathF.Max(h, 1.5f * w); w = h / 1.5f;   // Seitenverhältnis 2:3
            var mi = new MeshInstance3D { Mesh = mesh };
            vp.AddChild(mi);
            var mats = new ShaderMaterial[2];
            for (int s = 0; s < mesh.GetSurfaceCount() && s < 2; s++)
            {
                var src = (ShaderMaterial)mesh.SurfaceGetMaterial(s);
                var m = new ShaderMaterial { Shader = sh };
                m.SetShaderParameter("is_laub", s == 1);
                m.SetShaderParameter("albedo_tex", src.GetShaderParameter("albedo_tex"));
                m.SetShaderParameter("normal_tex", src.GetShaderParameter("normal_tex"));
                mats[s] = m; mi.SetSurfaceOverrideMaterial(s, m);
            }
            cam.Size = h * Rahmen;
            for (int modus = 0; modus < 2; modus++)
            {
                foreach (var m in mats) m?.SetShaderParameter("modus", modus);
                for (int ring = 0; ring < RingGrad.Length; ring++)
                for (int k = 0; k < Ansichten; k++)
                {
                    float ang = MathF.Tau * k / Ansichten;   // Blickrichtung zum Baum: Kamera bei (sin, cos) · 80 m, Ring hebt sie an
                    float el = Mathf.DegToRad(RingGrad[ring]);
                    var c = new Vector3(0, h * 0.5f, 0);
                    cam.Position = c + new Vector3(MathF.Sin(ang) * MathF.Cos(el), MathF.Sin(el), MathF.Cos(ang) * MathF.Cos(el)) * 80f;
                    cam.LookAt(c, Vector3.Up);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    var img = vp.GetTexture().GetImage();
                    img.SavePng($"{aus}/{name}_{(modus == 0 ? "albedo" : "normal")}_{ring}_{k}.png");
                }
            }
            info.Add($"{name} {w.ToString(System.Globalization.CultureInfo.InvariantCulture)} {h.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            mi.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        File.WriteAllLines($"{aus}/masse.txt", info);
        GD.Print($"BACKEN fertig: {info.Count} Bäume nach {aus}");
        GetTree().Quit();
    }
}
