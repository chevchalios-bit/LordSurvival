using System;
using System.Linq;
using System.IO;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vorschau-Szene der Optik-Rolle (assets/materials/material_vorschau.tscn), unabhängig von Main:
/// je Blockmaterial eine Wand aus 8 × 3 einzelnen 1-m-Blöcken mit Ecke und Mauerkrone, davor 4 × 3 Bodenplatten, (eigene Flächen je Block, wie im Spiel)
/// plus Treppe und Schräge, damit Nahtlosigkeit über Blockkanten und Kachelmuster sichtbar werden.
/// Bilder nach tests/results/bilder/material/.
/// Start (Cloud): VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24"
///   godot --rendering-driver vulkan --path game res://assets/materials/material_vorschau.tscn
/// </summary>
public partial class MaterialVorschau : Node3D
{
    private Camera3D _cam;
    private string _out;
    private int _shot = -1, _wait;
    private (string name, Vector3 eye, Vector3 look)[] _shots;

    public override void _Ready()
    {
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "material"));
        Directory.CreateDirectory(_out);
        GetWindow().Size = new Vector2I(1600, 900);

        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.32f, 0.46f, 0.68f), SkyHorizonColor = new Color(0.68f, 0.72f, 0.76f), GroundHorizonColor = new Color(0.52f, 0.50f, 0.46f), GroundBottomColor = new Color(0.42f, 0.40f, 0.36f) } };   // Boden hell wie im Spiel (Gelände reflektiert), sonst Schattenseiten zu dunkel
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f,
            SsaoEnabled = true, SsaoRadius = 1.0f, SsaoIntensity = 1.4f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        var sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.6f, LightColor = new Color(1f, 0.96f, 0.9f), DirectionalShadowMaxDistance = 80f };
        sun.RotationDegrees = new Vector3(-38f, 150f, 0f);
        AddChild(sun);

        // Boden aus Beton-Blöcken (16 × 1 × 60 m), damit auch die Bodenansicht geprüft wird
        AddMesh(BMat.Beton, b => { for (int x = -8; x < 8; x++) for (int z = -4; z < 56; z++) b.Box(new Vector3(x + 0.5f, -0.5f, z + 0.5f), Vector3.One, Colors.White); });

        var mats = Enum.GetValues<BMat>();
        _shots = new (string, Vector3, Vector3)[mats.Length * 2 + 1];
        for (int i = 0; i < mats.Length; i++)
        {
            float z = 4 + i * 9f;
            AddMesh(mats[i], b =>
            {
                // Zerstörungsstufen von links nach rechts: 0 0 1 1 2 2 3 4 (COLOR.a = 1 - Stufe / 4)
                for (int x = -4; x < 4; x++) for (int y = 0; y < 3; y++) b.Box(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), Vector3.One, new Color(1, 1, 1, 1f - Stufe(x) / 4f));
                // Treppe (3 Stufen) und Schräge rechts neben der Wand
                for (int s = 0; s < 3; s++) for (int t = 0; t <= s; t++) b.Box(new Vector3(5.5f, t + 0.5f, z - 1.5f + s), Vector3.One, Colors.White);
                // Bodenplatten 4 × 3 vor der Wand (Deckflächen), 20 cm stark
                for (int x = -4; x < 0; x++) for (int q = 1; q <= 3; q++) b.Box(new Vector3(x + 0.5f, 0.1f, z - q + 0.5f), new Vector3(1f, 0.2f, 1f), Colors.White);
                b.Quad(new Vector3(-6f, 0, z - 2f), new Vector3(-6f, 0, z + 1f), new Vector3(-5f, 2f, z + 1f), new Vector3(-5f, 2f, z - 2f), Colors.White, true);
            });
            _shots[mats.Length + i] = ("schaden_" + mats[i].ToString().ToLowerInvariant(), new Vector3(0f, 1.6f, z - 6.6f), new Vector3(0f, 1.5f, z));
            _shots[i] = ("wand_" + mats[i].ToString().ToLowerInvariant(), new Vector3(-5.6f, 3.6f, z - 4.6f), new Vector3(-1.2f, 0.9f, z + 0.3f));
        }
        _shots[^1] = ("uebersicht", new Vector3(10f, 6f, -6f), new Vector3(0f, 1f, 14f));

        // Nahaufnahmen für die QS (A31): je Material fünf Blöcke mit Stufe 0–4 als echtes Spielnetz (Structure mit Batter/Krater),
        // in einer Reihe bei x = 20..28, Kamera 1600×900 aus 3,2 m. Einzelblöcke nebeneinander, damit Kanten frei liegen.
        var st = new Structure(9, "Nahaufnahme", 11);
        var nah = new System.Collections.Generic.List<(string, Vector3, Vector3)>();
        float[] frac = { 1f, 0.7f, 0.45f, 0.2f, 0.06f };
        for (int i = 0; i < mats.Length; i++)
        {
            float z = 4 + i * 9f;
            for (int k = 0; k < 5; k++)
            {
                var c = new Vector3(27.5f - k * 1.6f, 0.5f, z + 0.5f);   // von links nach rechts Stufe 0 … 4 (Kamera blickt nach +z)
                int id = st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (byte)BShape.Block, Rot4 = 0, Mat = Mat.Wood, Block = (sbyte)mats[i], C = c, S = Vector3.One, FloorY = 0, MaxHp = 1000f });
                st.Pieces[id].Hp = 1000f * frac[k];
            }
            // Wandstück 4 × 3 Blöcke in Stufe 0 (Kachelprüfung, Bild-QS)
            for (int x = 0; x < 4; x++) for (int y = 0; y < 3; y++)
                st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (byte)BShape.Block, Rot4 = 0, Mat = Mat.Wood, Block = (sbyte)mats[i], C = new Vector3(34.5f + x, y + 0.5f, z + 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f });
            nah.Add(("wand4x3_" + mats[i].ToString().ToLowerInvariant(), new Vector3(36f, 1.6f, z - 4.2f), new Vector3(36f, 1.5f, z + 0.5f)));
            nah.Add(("nah_" + mats[i].ToString().ToLowerInvariant(), new Vector3(24.3f, 1.65f, z - 3.1f), new Vector3(24.3f, 0.45f, z + 0.5f)));
        }
        AddChild(st.Instantiate());
        AddMesh(BMat.Beton, b => { for (int x = 18; x < 40; x++) for (int z = -4; z < 66; z++) b.Box(new Vector3(x + 0.5f, -0.5f, z + 0.5f), Vector3.One, Colors.White); });
        // Ziegelfassade mit dem Gebäudeshader (QS: Moiré), 30 × 9 m bei x = −60, nah und fern von derselben Stelle aus gesehen
        Art.Init();
        Structure.InitMaterials();
        var fass = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.4f, 9f, 30f) }, MaterialOverride = Structure.Mats[1], Position = new Vector3(-60f, 4.5f, 20f) };
        AddChild(fass);
        nah.Add(("fassade_nah", new Vector3(-56.5f, 1.7f, 18f), new Vector3(-60f, 2.5f, 21f)));
        nah.Add(("fassade_fern", new Vector3(-10f, 2.0f, -8f), new Vector3(-60f, 4f, 20f)));
        nah.Add(("fassade_schraeg", new Vector3(-50f, 1.7f, -12f), new Vector3(-60f, 4f, 20f)));
        _shots = _shots.Concat(nah).ToArray();
        if (OS.GetEnvironment("LS_NUR_NAH") == "1") _shots = nah.ToArray();
        var nur = OS.GetEnvironment("LS_NUR");   // z. B. LS_NUR=fassade: nur Aufnahmen mit diesem Namensanfang
        if (!string.IsNullOrEmpty(nur)) _shots = _shots.Where(x => x.name.StartsWith(nur)).ToArray();   // nur die Nahaufnahmen (schneller)
        _cam = new Camera3D { Fov = 70f, Current = true };
        AddChild(_cam);
    }

    private static float Stufe(int x) => x < 3 ? (x + 4) / 2 : 4;

    private void AddMesh(BMat m, Action<MeshBuilder> build)
    {
        var b = new MeshBuilder();
        build(b);
        AddChild(new MeshInstance3D { Mesh = b.Commit(Art.BlockMaterial(m)) });
    }

    public override void _Process(double delta)
    {
        if (_wait-- > 0) return;
        if (_shot >= 0)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(_out, _shots[_shot].name + ".png"));
            GD.Print("BILD: " + _shots[_shot].name);
        }
        _shot++;
        if (_shot >= _shots.Length) { GetTree().Quit(); return; }
        var s = _shots[_shot];
        _cam.GlobalPosition = s.eye;
        _cam.LookAt(s.look, Vector3.Up);
        _wait = 20;
    }
}
