using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.World;
using LordSurvival.Core;

namespace LordSurvival.Render;

/// <summary>
/// Prüfszene Verdeckungs-Culling (Optik T9, QS-Auflage): eine Straße aus Häusern (Structure wie im Spiel, mit Fensteröffnungen
/// und Möbeln), dahinter dichter Bewuchs und Kisten in 16-m-Zellen. Die Kamera fährt um eine Hausecke; jede Lage wird zweimal
/// gerendert, einmal mit und einmal ohne Culling. Ergebnis: Bildpaare, Pixelabweichung, Zeichenaufrufe und Zeiten je Lage
/// in tests/results/bilder/occ_fahrt/. Die Szene ist statisch, an/aus müssen also pixelgleich sein (kein Aufploppen).
/// Start (Cloud): VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24"
///   godot --rendering-driver vulkan --path game res://assets/materials/occlusion_fahrt.tscn
/// </summary>
public partial class OcclusionFahrt : Node3D
{
    private const int Poses = 24;
    private Camera3D _cam;
    private string _out;
    private int _frame, _pose, _phase;   // Phase 0 = an, 1 = aus
    private Image _imgOn;
    private readonly List<string> _rows = new();
    private (long d, long o, long p, double c, double g) _statOn;

    public override void _Ready()
    {
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "occ_fahrt"));
        Directory.CreateDirectory(_out);
        GetWindow().Size = new Vector2I(1600, 900);
        Art.Init();
        Structure.InitMaterials();

        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx } });
        var sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMaxDistance = 120f };
        sun.RotationDegrees = new Vector3(-45f, 140f, 0f);
        AddChild(sun);
        var ground = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(400, 400), Material = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.32f, 0.22f) } } };
        AddChild(ground);

        // Häuserzeile entlang x = 0..90, Häuser 10 × 8 m, zwei Geschosse, Fensteröffnungen, Möbel innen
        var st = new Structure(1, "Fahrt", 7);
        for (int h = 0; h < 6; h++)
        {
            float x0 = h * 15f, z0 = 0f, w = 10f, d = 8f, t = 0.3f;
            for (int fl = 0; fl < 2; fl++)
            {
                float y = fl * 3f;
                // Längswände mit zwei Fenstern (Pfeiler + Brüstung + Sturz)
                foreach (float z in new[] { z0, z0 + d })
                {
                    float[] cuts = { 0f, 2f, 3.2f, 6.8f, 8f, 10f };
                    for (int k = 0; k < 5; k++)
                    {
                        float a = cuts[k], b = cuts[k + 1], cx = x0 + (a + b) / 2;
                        bool win = k == 1 || k == 3;
                        if (!win) st.Box(Mat.Plaster, new Vector3(cx, y + 1.5f, z), new Vector3(b - a, 3f, t), 0);
                        else
                        {
                            st.Box(Mat.Plaster, new Vector3(cx, y + 0.5f, z), new Vector3(b - a, 1f, t), 0);
                            st.Box(Mat.Plaster, new Vector3(cx, y + 2.6f, z), new Vector3(b - a, 0.8f, t), 0);
                        }
                    }
                }
                foreach (float x in new[] { x0, x0 + w }) st.Box(Mat.Brick, new Vector3(x, y + 1.5f, z0 + d / 2), new Vector3(t, 3f, d), 0);
                st.Box(Mat.Concrete, new Vector3(x0 + w / 2, y + 3f, z0 + d / 2), new Vector3(w, 0.25f, d), 0);
                // Möbel
                for (int m = 0; m < 4; m++)
                {
                    int id = st.Box(Mat.Wood, new Vector3(x0 + 1.5f + m * 2.2f, y + 0.45f, z0 + 1.2f + (m % 2) * 5f), new Vector3(1.6f, 0.9f, 0.7f), y);
                    st.Pieces[id].Detail = true;
                }
            }
        }
        AddChild(st.Instantiate());

        // Hinter den Häusern (z > 8): 16-m-Zellen mit je 120 Büschen (MultiMesh) und 20 Kisten, wie Gras-/Baumzellen im Spiel
        var bush = new SphereMesh { Radius = 0.6f, Height = 1.0f, RadialSegments = 12, Rings = 6, Material = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.3f, 0.12f) } };
        var crate = new BoxMesh { Size = new Vector3(1f, 0.8f, 0.7f), Material = Art.Crate };
        var rng = new Rng(42);
        for (int cx = -2; cx < 8; cx++)
            for (int cz = 1; cz < 6; cz++)
            {
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = bush, InstanceCount = 120 };
                for (int i = 0; i < 120; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(cx * 16 + rng.Range(0f, 16f), 0.4f, cz * 16 + rng.Range(0f, 16f))));
                AddChild(new MultiMeshInstance3D { Multimesh = mm });
                for (int i = 0; i < 20; i++)
                    AddChild(new MeshInstance3D { Mesh = crate, Position = new Vector3(cx * 16 + rng.Range(0f, 16f), 0.4f, cz * 16 + rng.Range(0f, 16f)) });
            }

        _cam = new Camera3D { Fov = 70f, Current = true };
        AddChild(_cam);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        GetViewport().UseOcclusionCulling = true;   // Phase „an“ unabhängig von der Projekteinstellung
        Place(0);
    }

    // Fahrt: Straße vor der Häuserzeile (z = -6), Blick schräg auf die Häuser, dann um die Ecke von Haus 3 (x = 55) in die Lücke
    private void Place(int k)
    {
        float t = k / (float)(Poses - 1);
        Vector3 eye, look;
        if (t < 0.5f) { float u = t / 0.5f; eye = new Vector3(40f + u * 13f, 1.7f, -6f + u * 3f); look = eye + new Vector3(0.6f, -0.05f, 1f); }
        else { float u = (t - 0.5f) / 0.5f; float a = Mathf.Lerp(-0.3f, 1.4f, u); eye = new Vector3(55f + 2.5f + MathF.Sin(a) * 2f, 1.7f, 2f + u * 6f); look = eye + new Vector3(MathF.Sin(a * 0.7f), -0.05f, MathF.Cos(a * 0.7f)); }
        _cam.GlobalPosition = eye;
        _cam.LookAt(look, Vector3.Up);
    }

    public override void _Process(double delta)
    {
        _frame++;
        if (_frame < 8) return;          // Aufbau abwarten
        if (_frame % 4 != 0) return;     // je Zustand 4 Bilder Vorlauf (Puffer, Zeitmessung)
        var vp = GetViewport();
        var rid = vp.GetViewportRid();
        long d = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        long o = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame);
        long p = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        double c = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid), g = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        var img = vp.GetTexture().GetImage();
        if (_phase == 0)
        {
            _imgOn = img; _statOn = (d, o, p, c, g);
            img.SavePng(Path.Combine(_out, $"f{_pose:00}_an.png"));
            vp.UseOcclusionCulling = false; _phase = 1;
            return;
        }
        img.SavePng(Path.Combine(_out, $"f{_pose:00}_aus.png"));
        // Pixelabweichung an/aus
        int diff = 0; float maxd = 0;
        for (int y = 0; y < img.GetHeight(); y += 2)
            for (int x = 0; x < img.GetWidth(); x += 2)
            {
                var a = _imgOn.GetPixel(x, y); var b = img.GetPixel(x, y);
                float dd = MathF.Max(MathF.Abs(a.R - b.R), MathF.Max(MathF.Abs(a.G - b.G), MathF.Abs(a.B - b.B)));
                if (dd > 0.02f) diff++;
                maxd = MathF.Max(maxd, dd);
            }
        _rows.Add($"| f{_pose:00} | {_statOn.d} | {d} | {_statOn.o} | {o} | {_statOn.p / 1000} | {p / 1000} | {_statOn.c:F2} | {c:F2} | {_statOn.g:F2} | {g:F2} | {diff} | {maxd:F3} |");
        GD.Print("LAGE " + _pose + " an " + _statOn.d + " aus " + d + " abweichend " + diff);
        vp.UseOcclusionCulling = true; _phase = 0;
        _pose++;
        if (_pose >= Poses)
        {
            var lines = new List<string>
            {
                "# Kamerafahrt Verdeckungs-Culling an/aus (Optik T9)",
                "",
                $"Stand {DateTime.Now:yyyy-MM-dd HH:mm}, {RenderingServer.GetCurrentRenderingMethod()}, {DisplayServer.WindowGetSize()}. Statische Szene: an und aus müssen pixelgleich sein.",
                "Abweichende Pixel = Pixel (jedes zweite in x und y) mit mehr als 2 % Unterschied. Zeiten in der Cloud (lavapipe) nur zum Vergleich.",
                "",
                "| Lage | Aufrufe an | aus | Objekte an | aus | Dreiecke an (Tsd.) | aus | CPU ms an | aus | GPU ms an | aus | abweichende Pixel | größte Abweichung |",
                "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |",
            };
            lines.AddRange(_rows);
            File.WriteAllLines(Path.Combine(_out, "fahrt.md"), lines);
            GetTree().Quit();
            return;
        }
        Place(_pose);
    }
}
