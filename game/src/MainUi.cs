using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Env;
using LordSurvival.Save;
using LordSurvival.UI;
using LordSurvival.UI.Map;
using LordSurvival.UI.Menu;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>
/// Anbindung der Oberfläche des UI-Designers (game/src/UI, Master v18 12a): Rucksack/Herstellen (CraftWindow),
/// Spielanzeige (HudView), Karte (MapWindow), Hauptmenü und Einstellungen (MainMenu, GameSettings).
/// Die Fenster sprechen nur über IUiHost, IMapHost und IMenuHost mit dem Spiel.
/// </summary>
public partial class Main : IUiHost, IMapHost, IMenuHost
{
    private CanvasLayer _uiLayer;
    private Control _window;          // offenes Fenster (Rucksack, Station, Karte)
    private MainMenu _menu;
    private Label _status;
    private Task<Image> _aerialTask;
    private Image _aerial;
    private readonly List<MapPoint> _waypoints = new();

    private void InitUi()
    {
        var hv = new HudView();
        _hud.AddChild(hv);
        _hud.MoveChild(hv, 0);
        _hud.View = hv;
        _hud.Menu.Visible = false;
        _uiLayer = new CanvasLayer { Layer = 5 };
        AddChild(_uiLayer);
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _status.AddThemeFontSizeOverride("font_size", 22);
        _status.AddThemeColorOverride("font_outline_color", Colors.Black);
        _status.AddThemeConstantOverride("outline_size", 5);
        _status.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _status.Position = new Vector2(-500, -90); _status.Size = new Vector2(1000, 50);
        _uiLayer.AddChild(_status);
        GameSettings.Current.Apply();
        ApplyGameSettings(GameSettings.Current);
    }

    /// <summary>Hauptmenü (Titel) oder Pausenmenü zeigen bzw. schließen.</summary>
    private void ShowMenu(bool on)
    {
        _menu?.QueueFree(); _menu = null;
        if (!on) return;
        _menu = new MainMenu(this);
        _uiLayer.AddChild(_menu);
        _uiLayer.MoveChild(_status, -1);
    }

    private void SetStatus(string text)
    {
        _status.Text = text ?? "";
        _status.Visible = !string.IsNullOrEmpty(text);
    }

    private void OpenWindow(Control c)
    {
        if (_dialogOpen) CloseDialog();
        _window = c;
        _uiLayer.AddChild(c);
        if (_hud.View != null) _hud.View.Visible = false;   // QS-A28: keine Meldungen durch das Fenster
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void CloseWindow()
    {
        _window?.QueueFree();
        _window = null;
        if (_hud.View != null) _hud.View.Visible = true;
    }

    /// <summary>Rucksack mit Reiter Herstellen (idx -1) oder Station (Kapitel 08) im Fenster nach Tafel 1/2.</summary>
    private void OpenCraftWindow(int idx) => OpenWindow(new CraftWindow(this, idx));

    private void OpenMap()
    {
        if (_aerial == null && _aerialTask is { IsCompleted: true }) _aerial = _aerialTask.Result;
        if (_aerial == null) { _hud.Message("Die Karte wird noch gezeichnet …", _now, 3); return; }
        OpenWindow(new MapWindow(this, _aerial));
    }

    /// <summary>Luftbild im Hintergrund vorbereiten (einmal je Welt, danach aus user://karten).</summary>
    private void PrepareMap()
    {
        _aerial = null;
        var w = _w;
        _aerialTask = Task.Run(() => AerialMap.Cached(w));
    }

    private void ApplyGameSettings(GameSettings s)
    {
        _hud.QualityOpt.Selected = Math.Clamp(s.Quality, 0, 2);
        if (_hud.View != null) { _hud.View.UiScale = s.TextScale; _hud.View.PerfVisible = s.PerfOverlay; }
        _hud.PerfVisible = s.PerfOverlay;
        if (_player != null)
        {
            _player.Cam.Fov = s.Fov;
            _player.MouseSensitivity = 0.0022f * s.MouseSens;
            _player.InvertY = s.InvertY;
        }
        if (VfxSystem.I?.Cfg is { } v) { v.Gore = 2 - Math.Clamp(s.Gore, 0, 2); v.Quality = Math.Clamp(s.Effects, 0, 3); }
        if (_playing && _quality != Math.Clamp(s.Quality, 0, 2)) { _quality = Math.Clamp(s.Quality, 0, 2); ApplyQuality(); }
    }

    // ------------------------------------------------------------------ IUiHost

    Inventory IUiHost.Inv => _player.Inv;
    HashSet<string> IUiHost.Known => _known;
    string[] IUiHost.Quick => _player.Quick;
    StationState IUiHost.StationOf(int idx) => StationOf(idx);
    int IUiHost.NearbyStorage(int idx) => 0;
    void IUiHost.Use(string id) => _player.Use(id);
    void IUiHost.Place(string kit) => PlaceStation(kit);
    void IUiHost.Read(string id)
    {
        if (id != "forschungsakte") return;
        var k = Craft.Knowledge.Keys.FirstOrDefault(x => x != "schmieden" && !_known.Contains(x));
        if (k == null) { _hud.Message("Daraus lernst du nichts Neues.", _now, 3); return; }
        if (!_player.Inv.Take(id, 1)) return;
        _known.Add(k);
        _hud.Message($"Gelernt: {Craft.Knowledge[k].name}.", _now, 5);
    }
    string IUiHost.Drop(string id, int n)
    {
        var inv = _player.Inv;
        n = Math.Min(n, inv.Count(id));
        if (n <= 0) return "Nichts zum Ablegen.";
        Dictionary<string, List<float[]>> dur = null;
        if (inv.Inst.TryGetValue(id, out var list))
        {
            // die schlechtesten Stücke gehen mit, wie Inventory.Take sie entfernt
            var worst = list.OrderBy(x => x.Cond).Take(n).Select(x => new[] { (float)x.Q, x.Cond }).ToList();
            dur = new() { [id] = worst };
        }
        if (!inv.Take(id, n)) return "Nichts zum Ablegen.";
        var f = -_player.Cam.GlobalTransform.Basis.Z; f.Y = 0;
        var p = _player.GlobalPosition + (f.LengthSquared() > 0.01f ? f.Normalized() : Vector3.Forward) * 1.0f;
        PlaceBackpack(p, new Dictionary<string, int> { [id] = n }, dur);
        return null;
    }
    void IUiHost.RemoveStation(int idx) => RemoveStation(idx);
    void IUiHost.StationChanged(int idx) { }
    void IUiHost.Message(string text) => _hud.Message(text, _now, 4);
    void IUiHost.Close() => CloseDialog();

    // ------------------------------------------------------------------ IMapHost

    WorldGen IMapHost.World => _w;
    Vector2 IMapHost.PlayerPos => new(_player.GlobalPosition.X, _player.GlobalPosition.Z);
    float IMapHost.PlayerHeading => ((-_player.Yaw) * 180f / MathF.PI % 360 + 360) % 360;
    Vector2? IMapHost.Bed => _bed >= 0 && _bed < _stations.Count && !_stations[_bed].Removed ? new Vector2(_stations[_bed].X, _stations[_bed].Z) : null;
    IReadOnlyList<MapPoint> IMapHost.Points => MapPoints();
    List<MapPoint> IMapHost.Waypoints => _waypoints;
    string IMapHost.Time => _clock.Format();
    string IMapHost.Weather => EnvController.WeatherName(_env.Weather);
    bool IMapHost.Explored(Vector2 pos) => true;
    void IMapHost.Close() => CloseDialog();

    private static readonly Color MarkTrader = new("6fa86a"), MarkQuest = new("e0a040"), MarkBunker = new("8aa0b8"), MarkPlace = new("c9b458");

    /// <summary>Feste Kartenpunkte: Händler, Auftragsziel, entdeckte Orte und Bunker.</summary>
    private List<MapPoint> MapPoints()
    {
        var res = new List<MapPoint>();
        if (_w == null) return res;
        foreach (var t in _w.Traders) res.Add(new MapPoint { Name = "Händler " + t.Name, Pos = t.P2, Color = MarkTrader });
        if (_quests.Active >= 0 && _quests.Active < _w.Quests.Count)
        {
            var q = _w.Quests[_quests.Active];
            res.Add(new MapPoint { Name = "Auftrag: " + q.Title, Pos = q.TargetPos, Color = MarkQuest });
        }
        foreach (int id in _discovered)
            if (id >= 0 && id < _w.Settlements.Count) res.Add(new MapPoint { Name = _w.Settlements[id].Name, Pos = _w.Settlements[id].Pos, Color = MarkPlace });
        foreach (int id in _bunkersFound)
            if (id >= 0 && id < _w.Bunkers.Count && _w.Bunkers[id].Tier > 0 && _w.Bunkers[id].Level == 0)
                res.Add(new MapPoint { Name = $"Bunker Stufe {_w.Bunkers[id].Tier}", Pos = _w.Bunkers[id].Shaft, Color = MarkBunker });
        return res;
    }

    /// <summary>Kompassmarken für die Spielanzeige (Auftrag, Händler bis 1,5 km, Schlafplatz, eigene Wegpunkte).</summary>
    private List<CompassMark> CompassMarks()
    {
        var res = new List<CompassMark>();
        if (_w == null || _player == null) return res;
        var me = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        void Add(string label, Vector2 p, Color c, float max)
        {
            var d = p - me; float m = d.Length();
            if (m > max || m < 3f) return;
            float bearing = (MathF.Atan2(d.X, -d.Y) * 180f / MathF.PI + 360) % 360;
            res.Add(new CompassMark(label, bearing, m, c));
        }
        if (_quests.Active >= 0 && _quests.Active < _w.Quests.Count) Add("Auftrag", _w.Quests[_quests.Active].TargetPos, MarkQuest, 1e9f);
        foreach (var t in _w.Traders) Add("Händler", t.P2, MarkTrader, 1500f);
        if (((IMapHost)this).Bed is { } b) Add("Schlafplatz", b, new Color("b07ad0"), 1e9f);
        foreach (var wp in _waypoints) Add(wp.Name, wp.Pos, wp.Color, 1e9f);
        return res;
    }

    // ------------------------------------------------------------------ IMenuHost

    bool IMenuHost.InGame => _playing;
    string IMenuHost.Version => Version;
    SaveInfo IMenuHost.LastSave => Saves().FirstOrDefault();
    IReadOnlyList<SaveInfo> IMenuHost.RecentSaves => Saves().Take(4).ToList();
    IReadOnlyList<string> IMenuHost.Changes => new[]
    {
        "Neue Oberfläche: Rucksack und Herstellen, Spielanzeige, Karte (M), Hauptmenü, Einstellungen",
        "Effekte für Treffer, Blut, Splitter und Staub",
        "Zombies laufen im Bildtakt flüssiger",
        "Schnellleiste mit 10 Plätzen (1–9, 0)",
        "Zombies über Brücken, Leiter wie im Vorbild",
        "Blockbaukasten mit Formen, Kollision nach Form",
    };
    void IMenuHost.Continue() { ShowMenu(false); ContinueLast(); }
    void IMenuHost.Resume() => SetPaused(false);
    void IMenuHost.SaveNow() => SaveNow(true);
    void IMenuHost.NewWorld(NewGameOptions o)
    {
        _hud.DensityOpt.Selected = o.ZombieDensity >= 0.99f ? 0 : o.ZombieDensity >= 0.49f ? 1 : 2;
        ShowMenu(false);
        StartWorld(string.IsNullOrWhiteSpace(o.Seed) ? "LORD-16" : o.Seed.Trim(), null, o.StressTest);
    }
    void IMenuHost.ApplySettings(GameSettings s) => ApplyGameSettings(s);
    void IMenuHost.Quit() => Quit();

    /// <summary>Spielstände je Welt, neuester zuerst (Ordner user://saves/&lt;Welt&gt;).</summary>
    private List<SaveInfo> Saves()
    {
        var res = new List<(DateTime t, SaveInfo s)>();
        try
        {
            string root = Path.Combine(SaveRoot, "saves");
            if (!Directory.Exists(root)) return new();
            foreach (var dir in Directory.GetDirectories(root))
            {
                var files = Directory.GetFiles(dir);
                if (files.Length == 0) continue;
                var t = files.Max(File.GetLastWriteTime);
                string folder = Path.GetFileName(dir);
                int cut = folder.IndexOf('_');
                string seed = cut > 0 ? folder[..cut] : folder;
                res.Add((t, new SaveInfo(seed, $"{files.Length} Sicherungen", t.Date == DateTime.Today ? $"heute {t:HH:mm}" : $"{t:dd.MM. HH:mm}")));
            }
        }
        catch (Exception e) { GD.PushWarning("Spielstände lesen: " + e.Message); }
        return res.OrderByDescending(x => x.t).Select(x => x.s).ToList();
    }
}
