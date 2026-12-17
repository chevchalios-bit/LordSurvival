using System.IO;
using Godot;
using LordSurvival.UI;
using LordSurvival.Vehicles;

namespace LordSurvival.Render;

/// <summary>
/// Spielbilder des Fahrzeug-HUD (Lord 17.12.): echtes FahrzeugHud-Control mit festen Werten über der Spielszene.
/// Aufruf über SpielVorschau: --klasse LordSurvival.Render.TachoVorschau (optional Umgebungsvariable LS_TACHO=motorrad|fahrrad|quad|gelaendewagen).
/// Schreibt tests/results/bilder/vorschau/tacho/tacho_&lt;id&gt;.png (volles Bild 1920×1080 und Ausschnitt unten mittig).
/// </summary>
public partial class TachoVorschau : Node
{
    private FahrzeugHud _hud;
    private Vehicle _v;
    private int _frame;
    private string _id;
    private string _out;

    public override void _Ready()
    {
        _id = OS.GetEnvironment("LS_TACHO"); if (string.IsNullOrEmpty(_id)) _id = "motorrad";
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "vorschau", "tacho"));
        Directory.CreateDirectory(_out);
        if (_id == "ohne") { _id = "ohne"; return; }
        var def = VehicleDef.All[_id];
        _v = new Vehicle(); _v.Init(def); _v._Ready();
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);
        _hud = new FahrzeugHud { Manuell = true };
        layer.AddChild(_hud);
        float v = _id switch { "fahrrad" => 21f, "motorrad" => 41f, "quad" => 52f, _ => 67f };
        _hud.Werte = new FahrzeugAnzeige { Kmh = v, Tank = _id == "quad" ? 0.15f : 0.62f, Zustand = _id == "gelaendewagen" ? 0.22f : 0.78f, Last = 0.45f, LastKg = def.Zuladung * 0.45f, LastMax = def.Zuladung, Licht = _id != "quad", Motor = def.Treibstoff, Reserve = _id == "quad", Schaden = _id == "gelaendewagen" };
        _hud.Setze(_v, true, int.TryParse(OS.GetEnvironment("LS_TACHO_GROESSE"), out var gr) ? gr : 2);
    }

    public override void _Process(double delta)
    {
        _frame++;
        if (_frame == 40)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(_out, $"tacho_{_id}.png"));
            var r = new Rect2I(img.GetWidth() / 2 - 400, img.GetHeight() - 320, 800, 320);
            img.GetRegion(r).SavePng(Path.Combine(_out, $"tacho_{_id}_ausschnitt.png"));
            GetTree().Quit();
        }
    }
}
