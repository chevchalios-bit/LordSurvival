using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.UI.Preview;

/// <summary>
/// Vorschau der Fenster ohne Spielwelt (scenes/ui_vorschau.tscn). Test-Host mit gefülltem Rucksack und Stationen.
/// Aufruf: godot --path game scenes/ui_vorschau.tscn [-- --bilder &lt;Ordner&gt;]. Mit --bilder werden Bildschirmfotos gespeichert und beendet.
/// Tasten in der Vorschau: F1 Rucksack, F2 Lagerfeuer, F3 Werkbank, F4 Schmiede, F5 Chemie, F6 Betonmischer, F7 HUD, F8 Karte (Welt LORD-16), F9 Hauptmenü, F10 Pause, F11 Neues Spiel, F12 Einstellungen. -- --hintergrund &lt;png&gt; legt ein Spielbild dahinter.
/// </summary>
public partial class UiPreview : Node
{
    private sealed class FakeHost : IUiHost
    {
        public UiPreview Owner;
        public Inventory Inv { get; } = new();
        public FakeHost() { Mods = new LordSurvival.Weapons.WeaponMods(Inv); Gear = new Gear(Inv); }
        public Gear Gear { get; private set; }
        public HashSet<string> Known { get; } = new() { "schmieden" };
        public string[] Quick { get; } = { "verband", "konserve", null, "wasser", null, null, null, null, "antibiotika", null };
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
        public string Equipped { get; private set; } = "machete";
        public LordSurvival.Weapons.WeaponMods Mods { get; private set; }
        public string WeaponInHand => "makarov_pm";
        public bool CanEquip(string id) => id is "axt" or "keule" or "machete" or "spitzhacke" or "vorschlaghammer" or "rohr" or "schaufel";
        public void Equip(string id) => Equipped = id;
        public bool CanScrap(string id) => id is "axt" or "keule" or "machete" or "spitzhacke" or "vorschlaghammer" or "stoff" or "brett";   // volle Konserve nicht (QS: erst leer)
        public string Scrap(string id, int n) { Inv.Take(id, n); return $"{n} × {Inventory.Defs[id].Name} zerlegt."; }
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
        inv.Add("rucksack_klein", 1); inv.Add("umhaengetasche", 1); inv.Add("makarov_pm", 1, 3); inv.Add("zf_4x", 1); inv.Add("zf_8x", 1); inv.Add("rotpunkt", 1); inv.Add("axt", 1, 3); inv.Add("keule", 1, 1); inv.Add("machete", 1, 5); inv.Add("spitzhacke", 1, 2);
        _host.Gear.Wear("rucksack_klein");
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

        var args0 = OS.GetCmdlineUserArgs();
        int hi = System.Array.IndexOf(args0, "--hintergrund");
        Control bg = new ColorRect { Color = new Color("39443a") }; // Ersatz für die Spielwelt hinter dem Fenster
        if (hi >= 0 && hi + 1 < args0.Length && Image.LoadFromFile(args0[hi + 1]) is { } bimg && !bimg.IsEmpty())
            bg = new TextureRect { Texture = ImageTexture.CreateFromImage(bimg), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        _layer = new CanvasLayer();
        AddChild(_layer);
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.MouseFilter = Control.MouseFilterEnum.Ignore;
        _layer.AddChild(bg);

        var args = OS.GetCmdlineUserArgs();
        int bi = System.Array.IndexOf(args, "--bilder");
        if (System.Array.IndexOf(args, "--hudmessung") >= 0) _ = HudMessung();
        else if (System.Array.IndexOf(args, "--klangtest") >= 0) _ = KlangTest();
        else if (bi >= 0) _ = Shots(bi + 1 < args.Length ? args[bi + 1] : "user://ui_bilder");
        else Open(-1);
    }

    /// <summary>LP-5: Speicher je HUD-Takt (SetMarkers + UpdateHud wie in Main alle 0,1 s) und je gezeichnetem Bild, nach 60 Takten Anlauf.</summary>
    private async System.Threading.Tasks.Task HudMessung()
    {
        ShowHud();
        var marks = new[] { new CompassMark("Basis", 300, 1200, new Color("9cc2a0")), new CompassMark("Auftrag", 40, 340, new Color("e3c56a")), new CompassMark("Horde", 2, 600, new Color("e08a5c")), new CompassMark("Händler", 8, 1500, new Color("6fa3b8")), new CompassMark("Händler", 200, 1000, new Color("6fa3b8")), new CompassMark("Schlafplatz", 160, 300, new Color("9cc2a0")) };
        long upd = 0, draw = 0; int n = 0;
        for (int i = 0; i < 360; i++)
        {
            _fake.Rotation = new Vector3(0, i * 0.02f, 0);   // Kompass dreht sich, Beschriftungen wandern
            long a = System.GC.GetAllocatedBytesForCurrentThread();
            _hud.SetMarkers(marks);
            _hud.UpdateHud(i * 0.1, 0.1f, _fake, "Tag 7 · 21:40 · Regen", "Brandau · Wohngebiet", "", "Blutmond in 3 Tagen", "E  Küchenschrank durchsuchen", 0.4f);
            long b = System.GC.GetAllocatedBytesForCurrentThread();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            long c = System.GC.GetAllocatedBytesForCurrentThread();
            if (i >= 60) { upd += b - a; draw += c - b; n++; }
        }
        GD.Print($"HUD-Messung: {n} Takte, SetMarkers+UpdateHud {upd / n} B je Takt, Zeichnen/Bild {draw / n} B je Takt");
        GetTree().Quit();
    }

    /// <summary>Bedienablauf im Rucksack mit echten Mausereignissen; mit LS_KLANG_LOG=1 erscheint jeder UI-Klang im Protokoll.</summary>
    private async System.Threading.Tasks.Task KlangTest()
    {
        AddChild(new LordSurvival.Audio.AudioHub());
        async System.Threading.Tasks.Task Frames(int n) { for (int f = 0; f < n; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        void Step(string t) => GD.Print("Klangtest: " + t);
        void Move(Vector2 p, MouseButtonMask m = 0) => Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, ButtonMask = m });
        void Btn(Vector2 p, bool down, bool shift = false) => Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = down, ShiftPressed = shift, ButtonMask = down ? MouseButtonMask.Left : 0 });
        Open(-1);
        await Frames(10);
        var slots = new System.Collections.Generic.List<Kit.Slot>(); var buttons = new System.Collections.Generic.List<Button>();
        void Walk(Node n) { if (n is Kit.Slot sl && sl.IsVisibleInTree()) slots.Add(sl); if (n is Button b && b.IsVisibleInTree() && !b.Disabled) buttons.Add(b); foreach (var c in n.GetChildren()) Walk(c); }
        Walk(_win);
        var inv = slots.Where(sl => sl.CanDrag && sl.Id != null).ToList();
        var empty = slots.FirstOrDefault(sl => sl.Id == null && sl.CanDrag);
        Vector2 C(Control c) => c.GetViewport().GetScreenTransform() * c.GetGlobalRect().GetCenter();
        Step("Maus über Fach"); Move(C(inv[0])); await Frames(3);
        Step("hover=" + GetViewport().GuiGetHoveredControl()?.GetType().Name + " slot=" + inv[0].GetGlobalRect());
        Step("Maus über Knopf"); var tab = buttons.First(b => b.Text.Trim() is "‹" or "›" || b.ToggleMode); Move(C(tab)); await Frames(3); Step("hover=" + GetViewport().GuiGetHoveredControl()?.GetType().Name + " meta=" + tab.HasMeta("ui_klang") + " rect=" + tab.GetGlobalRect());
        Step("Knopf klicken: " + tab.Text.Trim()); Btn(C(tab), true); await Frames(1); Btn(C(tab), false); await Frames(3);
        Step("Umschalt+Klick auf " + inv[1].Id); Move(C(inv[1])); await Frames(2); Btn(C(inv[1]), true, true); await Frames(1); Btn(C(inv[1]), false); await Frames(3);
        Step("Ziehen " + inv[0].Id + (empty != null ? " auf leeres Fach" : "")); var a = C(inv[0]); var b2 = empty != null ? C(empty) : C(inv[2]);
        Move(a); await Frames(2); Btn(a, true); await Frames(2);
        Step("Fach noch da: " + GodotObject.IsInstanceValid(inv[0]) + " im Baum: " + inv[0].IsInsideTree());
        for (int k = 1; k <= 8; k++) { var p0 = a.Lerp(b2, (k - 1) / 8f); var p1 = a.Lerp(b2, k / 8f); Input.ParseInputEvent(new InputEventMouseMotion { Position = p1, GlobalPosition = p1, Relative = p1 - p0, ButtonMask = MouseButtonMask.Left }); await Frames(1); }
        Step("dragging=" + GetViewport().GuiIsDragging());
        Step("Loslassen auf " + (empty?.Tag ?? "-")); Btn(b2, false); await Frames(3);
        var quick = slots.FirstOrDefault(sl => sl.Tag == "quick" && sl.Id == null);
        if (quick != null)
        {
            Step("Ziehen konserve in den Gürtel"); var kon = slots.First(sl => sl.Id == "konserve" && sl.Tag == "inv"); var qa = C(kon); var qb = C(quick);
            Move(qa); await Frames(2); Btn(qa, true); await Frames(2);
            for (int k = 1; k <= 8; k++) { var p0 = qa.Lerp(qb, (k - 1) / 8f); var p1 = qa.Lerp(qb, k / 8f); Input.ParseInputEvent(new InputEventMouseMotion { Position = p1, GlobalPosition = p1, Relative = p1 - p0, ButtonMask = MouseButtonMask.Left }); await Frames(1); }
            Btn(qb, false); await Frames(3);
        }
        Step("Rechtsklick-Menü auf konserve"); _win.OpenItemMenu("konserve"); await Frames(3);
        Step("Fenster schließen"); CloseWindow(); await Frames(5);
        Step("fertig");
        GetTree().Quit();
    }

    public void Open(int idx)
    {
        CloseWindow();
        if (_hud != null) _hud.Visible = false;
        _win = new CraftWindow(_host, idx);
        _layer.AddChild(_win);
    }

    public void CloseWindow() { _win?.QueueFree(); _win = null; _mapWin?.QueueFree(); _mapWin = null; }

    private sealed class FakeMap : LordSurvival.UI.Map.IMapHost
    {
        public UiPreview Owner;
        public LordSurvival.World.WorldGen World { get; set; }
        public Vector2 PlayerPos { get; set; }
        public float PlayerHeading => 35;
        public Vector2? Bed { get; set; }
        public IReadOnlyList<LordSurvival.UI.Map.MapPoint> Points { get; set; } = new List<LordSurvival.UI.Map.MapPoint>();
        public List<LordSurvival.UI.Map.MapPoint> Waypoints { get; } = new();
        public string Time => "Tag 7 · 10:35";
        public string Weather => "Bewölkt · 12 °C";
        public bool Explored(Vector2 p) => (p - PlayerPos).Length() < 1100 || p.X < -600;
        public void Close() => Owner.CloseWindow();
    }

    private FakeMap _map;
    private Image _aerial, _schematicImg;
    private Control _mapWin;

    /// <summary>Karte mit echter Welt LORD-16 (Taste F8). Erstes Öffnen erzeugt Welt und Luftbild.</summary>
    public async System.Threading.Tasks.Task ShowMap()
    {
        CloseWindow();
        if (_hud != null) _hud.Visible = false;
        await EnsureMapData();
        var mw = new LordSurvival.UI.Map.MapWindow(_map, _aerial, _schematicImg);
        _layer.AddChild(mw);
        _mapWin = mw;
    }

    private async System.Threading.Tasks.Task EnsureMapData()
    {
        if (_map == null)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var w = await System.Threading.Tasks.Task.Run(() => new LordSurvival.World.WorldGen(new LordSurvival.World.WorldConfig { Seed = "LORD-16" }));
            GD.Print($"Karte: Welt {sw.ElapsedMilliseconds} ms");
            sw.Restart();
            _aerial = await System.Threading.Tasks.Task.Run(() => LordSurvival.UI.Map.AerialMap.Render(w, 2048));
            _schematicImg = await System.Threading.Tasks.Task.Run(() => LordSurvival.UI.Map.AerialMap.Render(w, 1024, true));
            GD.Print($"Karte: Luftbild {sw.ElapsedMilliseconds} ms");
            _aerial.SavePng("/tmp/luftbild_LORD-16.png");
            var town = w.Settlements.OrderByDescending(s => s.Type == LordSurvival.World.SettlementType.Town ? 2 : s.Type == LordSurvival.World.SettlementType.Village ? 1 : 0).First();
            _map = new FakeMap { Owner = this, World = w, PlayerPos = town.Pos + new Vector2(60, 140), Bed = town.Pos + new Vector2(-180, 220) };
            var pts = new List<LordSurvival.UI.Map.MapPoint>();
            foreach (var t in w.Traders.Take(2)) pts.Add(new() { Name = t.Name, Pos = new Vector2(t.Pos.X, t.Pos.Z), Color = new Color("6fa3b8") });
            var b = town.Buildings.Skip(5).FirstOrDefault();
            if (b != null) pts.Add(new() { Name = "Apotheke (Auftrag)", Pos = b.Center, Color = new Color("e08a5c") });
            _map.Points = pts;
            _map.Waypoints.Add(new() { Name = "Kiste am Bach", Pos = town.Pos + new Vector2(320, -150), Color = new Color("8fbf8a"), Own = true });
        }
    }

    private sealed class FakeMenu : LordSurvival.UI.Menu.IMenuHost
    {
        public UiPreview Owner;
        public bool InGame { get; set; }
        public string Version => "M2-0.35.0-cp";
        public LordSurvival.UI.Menu.SaveInfo LastSave => new("Hof Mühlfeld", "Tag 14, 10:35", "vor 4 Minuten");
        public IReadOnlyList<LordSurvival.UI.Menu.SaveInfo> RecentSaves => new LordSurvival.UI.Menu.SaveInfo[] { new("Hof Mühlfeld", "Tag 14", "heute 10:31"), new("Testwelt LORD-16", "Tag 3", "gestern"), new("Pflichttest 600 Zombies", "", "5.12.") };
        public IReadOnlyList<string> Changes => new[] { "Neue Oberfläche: Rucksack, Stationen, HUD und Karte mit Luftbild", "Gürtel mit zehn Plätzen", "Ziegel und 14 Bauteilformen", "Bäume fällen, Werkstoff aus Bauteilen", "Zombies mit echten Modellen" };
        public void Continue() => GD.Print("Menü: Weiterspielen");
        public void Resume() => Owner.CloseWindow();
        public void SaveNow() => GD.Print("Menü: speichern");
        public void NewWorld(LordSurvival.UI.Menu.NewGameOptions o) => GD.Print($"Menü: neue Welt {o.Seed} {o.ZombieDensity}");
        public void ApplySettings(LordSurvival.UI.Menu.GameSettings s) => GD.Print("Menü: Einstellungen übernommen");
        public void Quit() => Owner.GetTree().Quit();
    }

    /// <summary>Menüs: 0 Hauptmenü, 1 Pause, 2 Neues Spiel, 3 Einstellungen, 4 Einstellungen Steuerung.</summary>
    public void ShowMenu(int which)
    {
        CloseWindow();
        if (_hud != null) _hud.Visible = which == 1;
        if (which == 1) ShowHud();
        var host = new FakeMenu { Owner = this, InGame = which == 1 };
        Control c = which switch
        {
            2 => new LordSurvival.UI.Menu.NewGameWindow(host),
            3 or 4 or 5 or 6 => new LordSurvival.UI.Menu.SettingsWindow(host),
            _ => new LordSurvival.UI.Menu.MainMenu(host),
        };
        if (c is LordSurvival.UI.Menu.DesignScreen ds) ds.Back = CloseWindow;
        _layer.AddChild(c);
        _mapWin = c;
        if (which == 4 && c is LordSurvival.UI.Menu.SettingsWindow sw) sw.ShowTab(2);
        if (which == 5 && c is LordSurvival.UI.Menu.SettingsWindow sw2) sw2.ShowTab(1);
        if (which == 6 && c is LordSurvival.UI.Menu.SettingsWindow sw3)
        {
            sw3.ShowTab(5);   // Reiter „Spiel“; erster Regler bekommt den Fokus, damit die Infotafel seine Zeile erklärt
            Callable.From(() => { foreach (var n in sw3.FindChildren("*", "HSlider", true, false)) { ((Control)n).GrabFocus(); break; } }).CallDeferred();
        }
    }

    private HudView _hud;
    private Player _fake;

    /// <summary>HUD mit Beispielwerten (Taste F7).</summary>
    public void ShowHud()
    {
        CloseWindow();
        if (_hud == null)
        {
            _fake = new Player();
            foreach (var (id, n) in _host.Inv.Items) _fake.Inv.Add(id, n);
            _fake.Quick = (string[])_host.Quick.Clone();
            _fake.Inv.Inst["machete"][0].Q = 4;
            _fake.Inv.Inst["machete"][0].Cond = 0.81f;
            var s = _fake.Surv;
            s.Health = 58; s.HealthMax = 85; s.Stamina = 72; s.Food = 46; s.Water = 18;
            s.Effects.Add(new Effect { Type = EffectType.Bleeding, Remaining = -1, Source = "Biss" });
            s.Effects.Add(new Effect { Type = EffectType.Sprain, Remaining = 194, Source = "Sturz" });
            s.Effects.Add(new Effect { Type = EffectType.Infection, Remaining = -1, Level = 23, Source = "Biss" });
            _fake.Rotation = new Vector3(0, -0.6f, 0);
            _hud = new HudView();
            _layer.AddChild(_hud);
            _hud.SetQuest("Auftrag (Stufe 2): Funkgerät aus der Apotheke · Funkgerät finden · Apotheke in Brandau, NO 340 m");
            _hud.SetPerf("124 FPS · 8,1 ms · 99 %: 8,3 ms · Zombies 312");
            _hud.SetMarkers(new[] { new CompassMark("Basis", 300, 1200, new Color("9cc2a0")), new CompassMark("Auftrag", 40, 340, new Color("e3c56a")), new CompassMark("Horde", 2, 600, new Color("e08a5c")), new CompassMark("Händler", 8, 1500, new Color("6fa3b8")), new CompassMark("Händler", 200, 1000, new Color("6fa3b8")), new CompassMark("Schlafplatz", 160, 300, new Color("9cc2a0")) });
            _hud.Message("Viele Schritte aus Nordost", 0, 999);
        }
        _hud.Visible = true;
        _hud.UpdateHud(1, 0.1f, _fake, "Tag 7 · 21:40 · Regen", "Brandau · Wohngebiet", "", "Blutmond in 3 Tagen", "E  Küchenschrank durchsuchen", 0.4f);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey sx && sx.Pressed && sx.ShiftPressed && sx.Keycode is >= Key.F1 and <= Key.F12)
        {
            var list = Extra();
            _extraAt = (int)(sx.Keycode - Key.F1) % list.Count;
            ShowExtra(list[_extraAt].make);
            return;
        }
        if (e is InputEventKey mn && mn.Pressed && mn.Keycode is >= Key.F9 and <= Key.F12) ShowMenu((int)(mn.Keycode - Key.F9));
        else if (e is InputEventKey mk && mk.Pressed && mk.Keycode == Key.F8) _ = ShowMap();
        else if (e is InputEventKey h && h.Pressed && h.Keycode == Key.F7) ShowHud();
        else if (e is InputEventKey k && k.Pressed && k.Keycode >= Key.F1 && k.Keycode <= Key.F6) Open((int)(k.Keycode - Key.F1) - 1);
        else if (e is InputEventKey t && t.Pressed && t.Keycode is Key.Tab && _win == null) Open(-1);
    }

    private async System.Threading.Tasks.Task Shots(string dir)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var plan = new (string name, int idx, System.Action<CraftWindow> prep)[]
        {
            ("rucksack_herstellen", -1, null),
            ("rucksack_gegenstand", -1, w => w.SelectItem("axt")),
            ("rucksack_menue", -1, w => w.OpenItemMenu("axt")),
            ("rucksack_menue_essen", -1, w => w.OpenItemMenu("konserve")),
            ("lagerfeuer", 0, null),
            ("werkbank", 1, null),
            ("werkbank_reparieren", 1, w => w.ShowRepairTab()),
            ("schmiede", 2, null),
            ("chemie_gesperrt", 3, null),
            ("hud", -2, null),
            ("karte", -3, null),
            ("hauptmenue", -10, null),
            ("pause", -11, null),
            ("neues_spiel", -12, null),
            ("einstellungen", -13, null),
            ("einstellungen_steuerung", -14, null),
            ("einstellungen_klang", -15, null),
            ("einstellungen_spiel", -16, null),
        };
        var ua = OS.GetCmdlineUserArgs();
        int ni = System.Array.IndexOf(ua, "--nur");
        string only = ni >= 0 && ni + 1 < ua.Length ? ua[ni + 1] : null;
        foreach (var (name, idx, prep) in plan)
        {
            if (only != null && !name.StartsWith(only)) continue;
            if (idx <= -10) ShowMenu(-10 - idx);
            else if (idx == -3) await ShowMap(); else if (idx == -2) ShowHud(); else Open(idx);
            for (int f = 0; f < 4; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            prep?.Invoke(_win);
            for (int f = 0; f < 6; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng($"{dir}/{name}.png");
            GD.Print($"UI-Vorschau: {dir}/{name}.png");
        }
        if (only == null || "aushang".StartsWith(only) || only.StartsWith("aushang")) await EnsureMapData();
        foreach (var (name, make) in Extra())
        {
            if (only != null && !name.StartsWith(only)) continue;
            ShowExtra(make);
            for (int f = 0; f < 10; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"UI-Vorschau: {dir}/{name}.png");
        }
        GetTree().Quit();
    }

    /// <summary>Weitere Fenster (Tafeln 6/7): in der Vorschau mit Umschalt+F1 … durchschalten.</summary>
    private int _extraAt = -1;
    public void ShowExtra(System.Func<Control> make)
    {
        CloseWindow();
        if (_hud != null) _hud.Visible = false;
        var c = make();
        _layer.AddChild(c);
        _mapWin = c;
    }
}
