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
public partial class Main : IUiHost, IMapHost, IMenuHost, UI.Journal.IJournalHost, UI.Build.IShapeHost
{
    private CanvasLayer _uiLayer;
    private UI.FahrzeugHud _fahrzeugHud;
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
        _fahrzeugHud = new UI.FahrzeugHud { FaustR = () => _riderArms != null && GodotObject.IsInstanceValid(_riderArms) && _riderArms.Visible ? _riderArms.FaustWelt(true) : _player?.Riding?.GripR?.GlobalPosition ?? Vector3.Zero }; _hud.AddChild(_fahrzeugHud);   // Tacho beim Fahren (Lord 17.12.)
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
        long th = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_hud.View != null) _hud.View.Visible = false;   // QS-A28: keine Meldungen durch das Fenster
        HudHideMs = (System.Diagnostics.Stopwatch.GetTimestamp() - th) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (c.GetParent() == _uiLayer && c is UI.Kit.UiWindow kw) { _uiLayer.MoveChild(c, -1); kw.Reopen(); }   // wiederverwendetes Fenster
        else if (c.GetParent() == _uiLayer && c is CraftWindow cw) { _uiLayer.MoveChild(c, -1); cw.Reopen(); }
        else _uiLayer.AddChild(c);
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void CloseWindow()
    {
        if (_window != null && _window == _boxWin) _boxWin.HideKeep();   // wiederverwendbar: ausblenden, nicht freigeben
        else if (_window != null && _window == _bagWin) _bagWin.HideKeep();
        else if (_window != null && _window == _shapeWin) _shapeWin.HideKeep();
        else if (_window != null && _window == _charWin) _charWin.HideKeep();
        else _window?.QueueFree();
        _window = null;
        // Tab-Fehler 17.12.: Der Rucksack wird nur aus dem Bild geschoben (bleibt sichtbar), sein Platz behielt den Fokus. Godot
        // wertet Tab dann als „nächstes Steuerelement“ und verschluckt es, bevor _UnhandledInput den Rucksack öffnen kann.
        UI.Kit.UiFocus.Release(GetViewport());
        if (_hud.View != null) _hud.View.Visible = true;
    }

    /// <summary>Rucksack mit Reiter Herstellen (idx -1) oder Station (Kapitel 08) im Fenster nach Tafel 1/2.</summary>
    private void OpenCraftWindow(int idx)
    {
        if (idx >= 0) { OpenWindow(new CraftWindow(this, idx)); return; }
        _bagWin ??= new CraftWindow(this, -1);   // Rucksack: ein Fenster, nur neu gefüllt (Leistungsprüfer 8.12. P1)
        OpenWindow(_bagWin);
    }
    private CraftWindow _bagWin;
    /// <summary>Ladezeit des Vorwärmens (Rauchtest-Ausgabe).</summary>
    private double WarmMs;
    private void DropPooledWindows()
    {
        if (_window != null && (_window == _bagWin || _window == _boxWin)) { _window = null; _dialogOpen = false; }
        _bagWin?.QueueFree(); _bagWin = null;
        _boxWin?.QueueFree(); _boxWin = null;
        if (_window != null && _window == _shapeWin) { _window = null; _dialogOpen = false; }
        _shapeWin?.QueueFree(); _shapeWin = null;
        if (_window != null && _window == _charWin) { _window = null; _dialogOpen = false; }
        _charWin?.QueueFree(); _charWin = null;
    }

    /// <summary>
    /// Behälterfenster nach Tafel 6c (Board V9): Beutekiste in der Welt (<paramref name="loot"/> ≥ 0, nach dem Durchsuchen)
    /// oder eigene Lagerkiste (<paramref name="station"/> ≥ 0). Inhalte hält World/Containers.cs, sie gehen in den Spielstand.
    /// </summary>
    private void OpenContainerWindow(int loot, int station = -1, bool searching = false)
    {
        UI.Loot.ContainerData c;
        _boxPos = station >= 0 ? new Vector3(_stations[station].X, _stations[station].Y, _stations[station].Z) : _containers[loot].Pos;
        if (station >= 0)
            c = _boxes.StorageData(station, _stations[station], _w, null, () => RemoveStation(station));
        else
        {
            var info = _containers[loot];
            bool fresh = !_boxes.HasLoot(loot);
            long tl = System.Diagnostics.Stopwatch.GetTimestamp();
            c = _boxes.LootData(info, _w, null, LootStageAt(info.Pos, info.PlaceTier));
            BoxLootMs = (System.Diagnostics.Stopwatch.GetTimestamp() - tl) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (fresh) { _player.Noise(5f, 0.5f); if (c.Box.Items.Count == 0) _hud.Message("Nichts Brauchbares.", _now, 3); }
        }
        // Leistungsprüfer 8.12. P1: ein Kistenfenster für alle Kisten, nur neu gebunden (kein Neuaufbau beim Öffnen)
        long tb = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_boxWin == null) _boxWin = new UI.Loot.ContainerWindow(this, c); else _boxWin.Rebind(c);
        long tw = System.Diagnostics.Stopwatch.GetTimestamp();
        OpenWindow(_boxWin);
        _boxWin.SetSearch(searching ? 0f : 1f);
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        (BoxBindMs, BoxOpenMs) = ((tw - tb) * f, (System.Diagnostics.Stopwatch.GetTimestamp() - tw) * f);
    }

    private UI.Loot.ContainerWindow _boxWin;
    /// <summary>Ort der geöffneten Kiste (für das Schließen bei Entfernung wie in 7 Days).</summary>
    private Vector3 _boxPos;
    private const float BoxReach = 4.2f;
    /// <summary>Rauchtest-Abschnitte beim Kistenöffnen (Leistungsprüfer 9.12.: erstes Öffnen 30 ms am PC).</summary>
    private double BoxLootMs, BoxBindMs, BoxOpenMs, HudHideMs;
    private int WarmSounds;
    private double WarmShapeMs;
    /// <summary>Alle Knoten: im Baum plus verwaiste (ein Fenster, das nur ein- oder ausgehängt wird, zählt nicht als neu).</summary>
    private static long NodesTotal() => (long)(ulong)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount) + (long)(ulong)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
    private static int CountNodes(Node n) { if (n == null) return 0; int c = 1; foreach (var ch in n.GetChildren()) c += CountNodes(ch); return c; }
    /// <summary>Kistenfenster vorab bauen (beim Weltstart), damit auch das erste Öffnen nichts anlegt.</summary>
    private void PrebuildWindows()
    {
        var swWarm = System.Diagnostics.Stopwatch.StartNew();
        _uiLayer.AddChild(new UI.Kit.UiWarm());   // alle Gegenstandsbilder, Symbole und Schriftglyphen vorab (Leistungsprüfer PC-Lauf 18:31)
        WarmShapeMs = UI.Build.ShapeMenu.WarmLabels();   // Formenmenü-Beschriftungen (Regex, Maße) nicht erst beim ersten Öffnen
        WarmSounds = LordSurvival.Audio.AudioHub.WarmUi("kiste_", "rucksack_", "fenster_", "gegenstand_", "lagerkiste_");   // erster Klang ohne Hänger
        WarmMs = swWarm.Elapsed.TotalMilliseconds;
        if (_boxWin == null)
        {
            // Ober-QS 8.12.: im Ladeablauf mit gefüllten Plätzen vorwärmen (Symbole, Glyphen, Shader), nicht leer
            var warm = new UI.Loot.ContainerData { Title = "Kiste" };
            int n = 0;
            foreach (var id in Inventory.Defs.Keys) { warm.Box.Add(id, 1); if (++n >= 12) break; }
            _boxWin = new UI.Loot.ContainerWindow(this, warm);
            _boxWin.WarmUp(_uiLayer);
        }
        if (_bagWin == null) { _bagWin = new CraftWindow(this, -1); _bagWin.WarmUp(_uiLayer); }
        // Ober-QS/Leistungsprüfer 10.12. P1: Formenmenü ebenso vorbauen und zwei Bilder fast durchsichtig zeichnen (Glyphen, Symbole, Shader)
        if (_shapeWin == null) { _shapeWin = new UI.Build.ShapeMenu(this); _shapeWin.WarmUp(_uiLayer); }
        // Ausrüstungsfenster ebenso: ein Fenster, vorgewärmt, beim Öffnen nur neu gefüllt (PC-Release 17.12.: erstes Öffnen 22 ms)
        if (_charWin == null) { _charWin = new UI.Character.CharacterWindow(this, new CharHost(this)); _charWin.WarmUp(_uiLayer); }
    }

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
        BloodMoon.EnemyCount = BloodMoon.EnemyCountSteps[Math.Clamp(s.HordePerPlayer, 0, BloodMoon.EnemyCountSteps.Length - 1)];   // 10g Einstellung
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

    // ------------------------------------------------------------------ Händler und Tod (Tafeln 6a, 7b)

    private UI.Death.DeathScreen _deathScreen;
    private bool DeathOpen => _deathScreen != null || _hud.Death.Visible;

    private void OpenTradeWindow(int id)
    {
        var t = _w.Traders[id];
        var st = _traders[id];
        Trade.Refresh(t, st, _clock.GameMinutes, _w.SeedHash);
        int openQ = _w.Quests.Count(q => q.Trader == id && _quests.IsOpen(q));
        OpenWindow(new UI.Trade.TradeWindow(this, t, st, _clock.GameMinutes, () => OpenTraderQuests(id), openQ));
    }

    private void ShowDeathScreen()
    {
        var d = new UI.Death.DeathInfo
        {
            When = _clock.Format(),
            Cause = _player.Surv.Effects.Any(e => e.Type == EffectType.Infection && e.Level >= 100) ? "Die Infektion hat gewonnen." : "Von den Befallenen überrannt.",
        };
        d.Facts.Add(("Besiegt", _kills.ToString(), null));
        d.Facts.Add(("Erfahrungsmalus", _xpLost > 0 ? $"−{_xpLost} Erfahrung" : "keiner", null));
        d.Facts.Add(("Rucksack", _player.Inv.Items.Count > 0 ? "liegt an der Todesstelle" : "leer", null));
        d.Facts.Add(("Wiedereinstieg", $"mit {Math.Min(_player.Surv.HealthMax, LordSurvival.Core.GameRules.RespawnHealth):0} Gesundheit, Wirkungen geheilt", null));
        var opts = new List<UI.Death.RespawnOption>
        {
            new("Schlafsack", "am eigenen Schlafplatz aufwachen", () => Respawn(true), _bed >= 0, "Kein Schlafsack ausgelegt"),
            new("Startpunkt", "am Hof, an dem alles begann", () => Respawn(false)),
            new("Zufälliger Ort", "irgendwo im Tal", null, false, "kommt später"),
            new("Koop", "bei einem Mitspieler", null, false, "nur im Koop, später"),
        };
        _deathScreen = new UI.Death.DeathScreen(d, opts, ReturnToTitle);
        _uiLayer.AddChild(_deathScreen);
    }

    /// <summary>Vom Todesbildschirm ins Hauptmenü: am Startpunkt wiederbeleben, sichern, Welt schließen.</summary>
    private void ReturnToTitle()
    {
        Respawn(false);
        SaveNow(false);
        try { _saveTask?.Wait(5000); } catch (Exception e) { GD.PushWarning("Sicherung vor dem Hauptmenü: " + e.Message); }
        TearDown();
        _hud.Show(false);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        ShowMenu(true);
    }

    // ------------------------------------------------------------------ Tagebuch (Tafel 6e)

    private readonly HashSet<string> _journalRead = new();

    private void OpenJournalWindow() => OpenWindow(new UI.Journal.JournalWindow(this));

    IReadOnlyList<UI.Journal.JournalEntry> UI.Journal.IJournalHost.Entries
    {
        get
        {
            var res = new List<UI.Journal.JournalEntry>();
            UI.Journal.JournalEntry E(string g, string t, string text) { var e = new UI.Journal.JournalEntry { Group = g, Title = t, Text = text }; e.Unread = !_journalRead.Contains(g + "|" + t); res.Add(e); return e; }
            var a = E("Erste Schritte", "Überleben", "Behalte Gesundheit, Ausdauer, Hunger und Durst im Blick. Konserven und abgekochtes Wasser helfen, Verbände stoppen Blutungen.");
            a.Keys.Add(("Tab", "Rucksack und Herstellen")); a.Keys.Add(("1–0", "Gürtelplatz wählen")); a.Keys.Add(("Rechte Maustaste", "Gürtelplatz benutzen"));
            var b = E("Erste Schritte", "Bauen", "Bauteile stellst du an Stationen her. Im Baumodus setzt du sie im 1-m-Raster; ohne Halt stürzen sie ein.");
            b.Keys.Add(("B", "Baumodus")); b.Keys.Add(("Q", "Form")); b.Keys.Add(("T", "Material")); b.Keys.Add(("R", "Drehen"));
            var c = E("Erste Schritte", "Orientierung", "Die Karte zeigt das Tal als Luftbild. Mit Rechtsklick setzt du Wegpunkte, sie erscheinen auch im Kompass.");
            c.Keys.Add(("M", "Karte")); c.Keys.Add(("J", "Tagebuch"));
            foreach (var k in _known)
                if (Craft.Knowledge.TryGetValue(k, out var kn)) E("Wissen", kn.name, $"Gelernt. Quelle: {kn.source}.");
            foreach (var m in _maps)
            {
                var e = E("Schatzkarten", m.Found ? $"Ausgegraben (Stufe {m.Tier})" : $"Schatzkarte Stufe {m.Tier}", m.Hint ?? "");
                e.Done = m.Found; e.Tag = m.Found ? "erledigt" : "offen"; if (!m.Found) e.MapPos = m.Spot;
            }
            foreach (var ch in Challenges.All)
            {
                bool done = _challengesDone.Contains(ch.Id);
                var e = E("Herausforderungen", ch.Title, $"{ch.Target} {Challenges.StatName(ch.Stat)}. Belohnung {ch.Reward} Marken.");
                e.Have = Math.Min(ChallengeStat(ch.Stat), ch.Target); e.Need = ch.Target; e.Done = done; e.Tag = $"{e.Have} / {e.Need}";
            }
            return res;
        }
    }
    void UI.Journal.IJournalHost.MarkRead(UI.Journal.JournalEntry e) => _journalRead.Add(e.Group + "|" + e.Title);
    void UI.Journal.IJournalHost.ShowOnMap(Vector2 pos) { CloseDialog(); OpenMap(); }
    void UI.Journal.IJournalHost.Close() => CloseDialog();

    // ------------------------------------------------------------------ Formenmenü (Tafel 7c, Baumodus)

    private readonly HashSet<string> _shapeFavs = new();
    private void OpenShapeMenu()
    {
        if (_shapeWin == null) { _shapeWin = new UI.Build.ShapeMenu(this); OpenWindow(_shapeWin); return; }
        _shapeWin.Rebind();   // wiederverwendet: nur aktualisieren, kein Neuaufbau (Regel R)
        OpenWindow(_shapeWin);
    }
    private UI.Build.ShapeMenu _shapeWin;
    BShape UI.Build.IShapeHost.Shape => _bShape;
    BMat UI.Build.IShapeHost.Mat => _bMat;
    int UI.Build.IShapeHost.Have(BShape sh, BMat m) => _player.Inv.Count(BaseBuilder.ItemOf(sh, m));
    bool UI.Build.IShapeHost.Known(BShape sh, BMat m)
    {
        var r = Craft.All.FirstOrDefault(x => x.Id == BaseBuilder.ItemOf(sh, m));
        return r != null && (r.Knowledge == null || _known.Contains(r.Knowledge));
    }
    HashSet<string> UI.Build.IShapeHost.Favorites => _shapeFavs;
    void UI.Build.IShapeHost.Choose(BShape sh, BMat m) { _bDoor = null; _bShape = sh; _bMat = m; CloseDialog(); }
    void UI.Build.IShapeHost.Close() => CloseDialog();

    // Öffnungsblöcke im Formenmenü (M2-27h, Ober-QS P1-2: Türwahl im Spiel erreichbar)
    private static readonly IReadOnlyList<UI.Build.ShapeDoor> _shapeDoors =
        BuildDoors.All.Select(d => new UI.Build.ShapeDoor(d.Key, d.Name, d.W, d.H, d.Units, BuildDoors.Opens(d))).ToArray();
    IReadOnlyList<UI.Build.ShapeDoor> UI.Build.IShapeHost.Doors => _shapeDoors;
    string UI.Build.IShapeHost.Door => _bDoor;
    bool UI.Build.IShapeHost.DoorMatOk(string key, BMat m) => BuildDoors.Find(key) is { } d && BaseBuilder.DoorMatOk(d, m);
    bool UI.Build.IShapeHost.DoorKnown(string key, BMat m)
    {
        if (BuildDoors.Find(key) is not { } d || !BaseBuilder.DoorMatOk(d, m)) return false;
        var r = Craft.All.FirstOrDefault(x => x.Id == BaseBuilder.KitOf(m));   // Formbausatz des Materials herstellbar
        return r != null && (r.Knowledge == null || _known.Contains(r.Knowledge));
    }
    /// <summary>Wie viele dieser Öffnungsblöcke die Formbausätze im Rucksack ergeben.</summary>
    int UI.Build.IShapeHost.DoorHave(string key, BMat m) => BuildDoors.Find(key) is { } d ? _player.Inv.Count(BaseBuilder.KitOf(m)) / d.Units : 0;
    void UI.Build.IShapeHost.ChooseDoor(string key, BMat m) => ChooseDoor(key, m);

    // ------------------------------------------------------------------ IUiHost

    Inventory IUiHost.Inv => _player.Inv;
    HashSet<string> IUiHost.Known => _known;
    string[] IUiHost.Quick => _player.Quick;
    StationState IUiHost.StationOf(int idx) => StationOf(idx);
    int IUiHost.NearbyStorage(int idx) => 0;
    void IUiHost.Use(string id) => _player.Use(id);
    // 0.41 Rechtsklick „Ausrüsten“ (UI-PR #3, Master v18 12a): Hand = aktiver Gürtelplatz, sonst Player.Equipped
    string IUiHost.Equipped => _player.Held;
    bool IUiHost.CanEquip(string id) => Craft.IsWeapon(id) && _player.Inv.Count(id) > 0;
    void IUiHost.Equip(string id) => _player.Equip(id);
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

/// <summary>Auftragsfenster (Tafel 6d) für einen Aushang (Siedlung) oder einen Händler (Master 09a/09b).</summary>
public partial class Main
{
    private void OpenQuestWindow(int settlement, int trader)
    {
        if (_quests.Active >= 0) _quests.Evaluate(_w.Quests[_quests.Active], FactsFor(_w.Quests[_quests.Active]));
        CloseDialog();
        OpenWindow(new UI.Quests.QuestWindow(new QuestCtx(this, settlement, trader)));
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private static readonly Dictionary<QuestType, string> QuestKinds = new()
    {
        [QuestType.Suche] = "Suche", [QuestType.Raeumen] = "Räumen", [QuestType.Bergen] = "Bergung", [QuestType.Strom] = "Strom",
        [QuestType.Liefern] = "Lieferung", [QuestType.Verteidigen] = "Verteidigung", [QuestType.Erkunden] = "Erkundung", [QuestType.Reparieren] = "Reparatur",
    };

    private sealed class QuestCtx : UI.Quests.IQuestHost
    {
        private readonly Main _m; private readonly int _si, _tr;
        public QuestCtx(Main m, int si, int tr) { _m = m; _si = si; _tr = tr; }
        private bool Mine_(QuestDef q) => _tr >= 0 ? q.Trader == _tr : q.Trader < 0 && q.Settlement == _si;
        private int Lvl => _tr >= 0 ? Trade.RepLevel(_m._traders[_tr].Rep) : 0;

        public string BoardTitle => _tr >= 0 ? $"Aufträge · {_m._w.Traders[_tr].Name}" : $"Aushang · {_m._w.Settlements[_si].Name}";
        public string Reputation => _tr >= 0 ? Trade.RepName(Lvl) : "";
        public IReadOnlyList<UI.Quests.QuestView> Offers => _m._w.Quests.Where(q => Mine_(q) && _m._quests.IsOpen(q)).OrderBy(q => q.Tier).Select(q => _m.ViewOf(q, Lvl)).ToList();
        public IReadOnlyList<UI.Quests.QuestView> Mine => _m._quests.Active >= 0 ? new List<UI.Quests.QuestView> { _m.ViewOf(_m._w.Quests[_m._quests.Active], Lvl, Mine_(_m._w.Quests[_m._quests.Active])) } : new();
        public IReadOnlyList<UI.Quests.QuestView> Finished => _m._w.Quests.Where(q => Mine_(q) && (_m._quests.Done.Contains(q.Id) || _m._quests.Failed.Contains(q.Id))).Select(q => _m.ViewOf(q, Lvl)).ToList();
        public int MaxActive => 1;
        public Image Aerial { get { if (_m._aerial == null && _m._aerialTask is { IsCompleted: true }) _m._aerial = _m._aerialTask.Result; return _m._aerial; } }
        public float WorldHalf => _m._w.Half;

        public string Accept(int id)
        {
            var q = _m._w.Quests[id];
            if (_m._quests.Active >= 0) return "Erst den laufenden Auftrag erledigen oder aufgeben.";
            if (!Mine_(q) || !_m._quests.IsOpen(q)) return "Dieser Auftrag ist nicht mehr zu haben.";
            if (_tr >= 0 && Lvl < q.MinRepLevel) return $"Erst ab Ruf „{Trade.RepName(q.MinRepLevel)}“.";
            _m.AcceptQuest(q, false);
            return null;
        }
        public string Abandon(int id)
        {
            if (_m._quests.Active != id) return "Kein laufender Auftrag.";
            _m.AbandonQuest(_m._w.Quests[id]);
            return null;
        }
        public string TurnIn(int id, int reward)
        {
            var q = _m._w.Quests[id];
            if (_m._quests.Active != id) return "Kein laufender Auftrag.";
            if (!Mine_(q)) return $"Abgabe nur bei {_m.ReturnPlace(q)}.";
            _m._quests.Evaluate(q, _m.FactsFor(q));
            if (_m._quests.Stage != QuestLog.Ready) return "Noch nicht alle Ziele erfüllt.";
            return _m.CompleteQuest(q, q.Rewards[Math.Clamp(reward, 0, q.Rewards.Length - 1)], false);
        }
        public void ShowOnMap(Vector2 pos) { _m.CloseDialog(); _m.OpenMap(); }
        public void Close() => _m.CloseDialog();
    }

    /// <summary>Spielstand eines Auftrags als Ansicht für das Fenster (Ziele, Belohnungen, Entfernung).</summary>
    private UI.Quests.QuestView ViewOf(QuestDef q, int lvl, bool here = true)
    {
        bool act = _quests.Active == q.Id, ready = act && _quests.Stage == QuestLog.Ready;
        var me = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        string dir = QuestGen.Direction(me, q.TargetPos, out float dist);
        var tl = TimeLeft(q);
        var v = new UI.Quests.QuestView
        {
            Id = q.Id, Tier = q.Tier, TierName = QuestGen.TierNames[Math.Clamp(q.Tier, 0, QuestGen.MaxTier)],
            Kind = QuestKinds.GetValueOrDefault(q.Type, q.Type.ToString()) + (q.Combo ? " mit Strom" : ""),
            Title = q.Title, Giver = q.Giver, Place = q.Place ?? "", Text = ready ? q.DoneText : q.Text,
            Meters = dist, Dir = dir, Vague = q.Type == QuestType.Suche,
            TimeLimit = tl == null ? "keins" : act ? $"noch {tl}" : tl,
            Enemies = q.AtBuilding && q.Count > 0 ? $"{q.Count} Befallene" : q.Type == QuestType.Verteidigen ? "Wellen" : q.Bunker >= 0 ? "Anlage befallen" : "unbekannt",
            Locked = q.Trader >= 0 && lvl < q.MinRepLevel && !act,
            LockText = q.Trader >= 0 ? $"Erst ab Ruf „{Trade.RepName(q.MinRepLevel)}“" : "",
            Target = q.TargetPos, Start = ReturnPos(q), Ready = ready && here,
        };
        if (_quests.Done.Contains(q.Id)) v.Note = _quests.Chosen.TryGetValue(q.Id, out var c) ? $"Erledigt · Belohnung: {c}" : "Erledigt";
        else if (_quests.Failed.Contains(q.Id)) v.Note = "Gescheitert";
        else if (ready && !here) v.Note = $"Abgabe bei {ReturnPlace(q)}";
        else if (act && _quests.Stage == QuestLog.Carried) v.Note = "Auftragsgut im Rucksack an der Todesstelle";
        foreach (var r in q.Rewards) v.Rewards.Add(new UI.Quests.QuestRewardView(r.Label, r.Items));
        v.Goals.AddRange(GoalsOf(q, act));
        return v;
    }

    private List<UI.Quests.QuestGoal> GoalsOf(QuestDef q, bool act)
    {
        var g = new List<UI.Quests.QuestGoal>();
        bool ready = act && _quests.Stage == QuestLog.Ready;
        QuestFacts f = act ? FactsFor(q) : default;
        int S(bool done) => ready || (act && done) ? 1 : 0;
        if (q.Combo) g.Add(new("Strom der Anlage herstellen", "", S(f.Powered)));
        switch (q.Type)
        {
            case QuestType.Suche: g.Add(new("Zugang im Suchgebiet finden", "", S(f.Found))); break;
            case QuestType.Raeumen when q.AtBuilding:
                g.Add(new($"Zu {QuestGen.KindName(_w.Settlements[q.TargetSettlement].Buildings[q.TargetBuilding].Kind)} gehen", "", S(_quests.Spawned)));
                g.Add(new("Befallene ausschalten", act && _quests.Spawned ? $"{q.Count - f.Alive} / {q.Count}" : $"0 / {q.Count}", S(_quests.Spawned && f.Alive == 0)));
                break;
            case QuestType.Raeumen: g.Add(new("Anlage aufsuchen", "", S(f.Populated))); g.Add(new("Anlage räumen", act && f.Populated ? $"noch {f.Alive}" : "", S(f.Populated && f.Alive == 0))); break;
            case QuestType.Bergen: g.Add(new($"{q.Cargo} finden", "", S(f.Carrying))); break;
            case QuestType.Strom: g.Add(new("Strom wiederherstellen", "", S(f.Powered))); break;
            case QuestType.Liefern: g.Add(new($"{Inventory.Defs[q.Item].Name} sammeln", $"{Math.Min(_player.Inv.Count(q.Item), q.Count)} / {q.Count}", S(f.HasItems))); break;
            case QuestType.Verteidigen: g.Add(new($"Stellung bei {q.Place} halten (25 m)", act ? $"{_quests.Progress:0} / {q.Hold:0} s" : $"{q.Hold:0} s", S(false))); break;
            case QuestType.Erkunden:
                for (int k = 0; k < q.Waypoints.Length; k++) g.Add(new($"{_w.Settlements[q.Waypoints[k]].Name} erkunden", "", S((_quests.Visited & (1 << k)) != 0)));
                break;
            case QuestType.Reparieren:
                if (q.Needs != null) g.Add(new("Teile besorgen: " + string.Join(", ", q.Needs.Select(x => $"{x.n} × {Inventory.Defs[x.id].Name}")), "", S(HasNeeds(q))));
                g.Add(new($"{q.Device} reparieren", "", S(f.Repaired)));
                break;
        }
        g.Add(new(q.Trader >= 0 ? $"Zurück zu {_w.Traders[q.Trader].Name}" : $"Zurück zum Aushang in {_w.Settlements[q.Settlement].Name}", "", ready ? 0 : 2));
        return g;
    }
}
