using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.UI.Preview;

/// <summary>
/// Vorschau der Fenster ohne Spielwelt (scenes/ui_vorschau.tscn). Test-Host mit gefülltem Rucksack und Stationen.
/// Aufruf: godot --path game scenes/ui_vorschau.tscn [-- --bilder &lt;Ordner&gt;]. Mit --bilder werden Bildschirmfotos gespeichert und beendet.
/// Tasten in der Vorschau: F1 Rucksack, F2 Lagerfeuer, F3 Werkbank, F4 Schmiede, F5 Chemie, F6 Betonmischer.
/// </summary>
public partial class UiPreview : Node
{
    private sealed class FakeHost : IUiHost
    {
        public UiPreview Owner;
        public Inventory Inv { get; } = new();
        public HashSet<string> Known { get; } = new() { "schmieden" };
        public string[] Quick { get; } = { "verband", "konserve", null, "wasser", null, null };
        public readonly StationState Hand = new() { Kind = StationKind.Hand };
        public readonly List<StationState> Stations = new();
        public StationState StationOf(int idx) => idx < 0 ? Hand : Stations[idx];
        public int NearbyStorage(int idx) => idx == 0 ? 2 : 0;
        public void Use(string id) { if (Inv.Take(id, 1)) Message($"{Inventory.Defs[id].Name} benutzt."); }
        public void Place(string kit) => Message($"Aufstellen: {kit}");
        public void Read(string id) { Inv.Take(id, 1); Known.Add("arznei"); }
        public string Drop(string id, int n) { Inv.Take(id, n); return null; }
        public void RemoveStation(int idx) { Stations[idx].Removed = true; }
        public void StationChanged(int idx) { }
        public void Message(string text) => GD.Print("Meldung: " + text);
        public void Close() => Owner.CloseWindow();
    }

    private FakeHost _host;
    private CanvasLayer _layer;
    private CraftWindow _win;

    public override void _Ready()
    {
        _host = new FakeHost { Owner = this };
        var inv = _host.Inv;
        inv.Capacity = 32f;
        foreach (var (id, n) in new (string, int)[]
        {
            ("holz", 4), ("stoff", 9), ("schrott", 2), ("naegel", 140), ("brett", 4), ("konserve", 3), ("wasser", 2), ("teichwasser", 2),
            ("verband", 5), ("holzkohle", 3), ("marken", 245), ("forschungsakte", 1), ("antibiotika", 1),
            ("lagerfeuer", 1), 
        }) inv.Add(id, n);
        inv.Add("axt", 1, 3); inv.Add("keule", 1, 1); inv.Add("machete", 1, 5); inv.Add("spitzhacke", 1, 2);
        inv.Inst["keule"][0].Cond = 0.18f; inv.Inst["axt"][0].Cond = 0.62f; inv.Inst["spitzhacke"][0].Cond = 0.9f;
        _host.Hand.Queue.Add(new CraftJob { Recipe = "verband", Count = 2, Done = 2 });

        var fire = new StationState { Kind = StationKind.Lagerfeuer, Burn = 12 };
        fire.Stock["holz"] = 4; fire.Stock["kochtopf"] = 1;
        fire.Queue.Add(new CraftJob { Recipe = Craft.All.First(r => r.Station == StationKind.Lagerfeuer && r.Tool != null).Id, Count = 3, Done = 4 });
        fire.Output["holzkohle"] = 5;
        var bench = new StationState { Kind = StationKind.Werkbank };
        bench.Queue.Add(new CraftJob { Recipe = "bau_holz_block", Count = 2, Done = 5 });
        bench.Output["brett"] = 4;
        var forge = new StationState { Kind = StationKind.Schmiede };
        forge.Stock["schrott"] = 12; forge.Stock["holzkohle"] = 3;
        _host.Stations.AddRange(new[] { fire, bench, forge, new StationState { Kind = StationKind.Chemie }, new StationState { Kind = StationKind.Betonmischer } });

        AddChild(new ColorRect { Color = new Color("39443a") }); // Ersatz für die Spielwelt hinter dem Fenster
        GetChild<ColorRect>(0).SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer = new CanvasLayer();
        AddChild(_layer);

        var args = OS.GetCmdlineUserArgs();
        int bi = System.Array.IndexOf(args, "--bilder");
        if (bi >= 0) _ = Shots(bi + 1 < args.Length ? args[bi + 1] : "user://ui_bilder");
        else Open(-1);
    }

    public void Open(int idx)
    {
        CloseWindow();
        _win = new CraftWindow(_host, idx);
        _layer.AddChild(_win);
    }

    public void CloseWindow() { _win?.QueueFree(); _win = null; }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && k.Keycode >= Key.F1 && k.Keycode <= Key.F6) Open((int)(k.Keycode - Key.F1) - 1);
        else if (e is InputEventKey t && t.Pressed && t.Keycode is Key.Tab && _win == null) Open(-1);
    }

    private async System.Threading.Tasks.Task Shots(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var plan = new (string name, int idx, System.Action<CraftWindow> prep)[]
        {
            ("rucksack_herstellen", -1, null),
            ("rucksack_gegenstand", -1, w => w.SelectItem("axt")),
            ("lagerfeuer", 0, null),
            ("werkbank", 1, null),
            ("werkbank_reparieren", 1, w => w.ShowRepairTab()),
            ("schmiede", 2, null),
            ("chemie_gesperrt", 3, null),
        };
        foreach (var (name, idx, prep) in plan)
        {
            Open(idx);
            for (int f = 0; f < 4; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            prep?.Invoke(_win);
            for (int f = 0; f < 6; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng($"{dir}/{name}.png");
            GD.Print($"UI-Vorschau: {dir}/{name}.png");
        }
        GetTree().Quit();
    }
}
