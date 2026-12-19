using System;
using System.Globalization;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Env;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>
/// Debug-Menü (Lord 8.12.): F10 öffnet ein Fenster mit Zeitsprung, Hordennacht sofort, Horde rufen, Wetter, Teleport
/// (Koordinaten oder feste Orte der Testwelt), Gegenstände geben, Unverwundbarkeit, FPS-Anzeige, Zombies entfernen und Fehlerbericht.
/// F12 schreibt jederzeit einen Fehlerbericht von Hand. Abschaltbar für ein späteres Release über die Projekteinstellung
/// <c>lordsurvival/debug/menue=false</c> (Standard an, solange das Grundgerüst entsteht).
/// Das Fenster wird erst beim ersten Öffnen gebaut; geschlossen kostet es nichts.
/// </summary>
public partial class Main
{
    internal bool DebugUnverwundbar;
    private bool _debugErlaubt;
    private CanvasLayer _debugEbene;
    private PanelContainer _debugFenster;
    private LineEdit _debugX, _debugZ;
    private OptionButton _debugDing;
    private SpinBox _debugMenge;
    private CheckButton _debugGott, _debugFps;
    private Label _debugInfo;

    private void DebugMenueInit()
    {
        _debugErlaubt = ProjectSettings.GetSetting("lordsurvival/debug/menue", true).AsBool();
    }

    /// <summary>Tasten F10/F12 aus dem Werkzeug-Knoten (läuft auch in der Pause).</summary>
    internal void DebugTaste(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (!GameRules.DebugMenu) return;   // Einstellung debug_menue (F10 und F12)
        if (k.Keycode == Godot.Key.F12 && _playing) { Bericht("manuell", "Fehlerbericht von Hand (F12)", "Von Hand ausgelöst.", true); GetViewport().SetInputAsHandled(); return; }
        if (!_debugErlaubt || !_playing || _busy) return;
        if (k.Keycode == Godot.Key.F10 || (k.Keycode == Godot.Key.Escape && DebugOffen))
        {
            DebugUmschalten(!DebugOffen);
            GetViewport().SetInputAsHandled();
        }
    }

    private bool DebugOffen => _debugFenster != null && _debugFenster.Visible;

    private void DebugUmschalten(bool auf)
    {
        if (auf && _debugFenster == null) DebugBauen();
        if (_debugFenster == null) return;
        _debugFenster.Visible = auf;
        if (_player != null) _player.Frozen = auf || _paused || _dialogOpen;
        Input.MouseMode = auf || _paused || _dialogOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        if (auf) DebugInfoAuffrischen();
    }

    private void DebugMenueTick()
    {
        if (DebugOffen && Engine.GetProcessFrames() % 30 == 0) DebugInfoAuffrischen();
    }

    private void DebugInfoAuffrischen()
    {
        if (_debugInfo == null || _player == null || _w == null) return;
        var p = _player.GlobalPosition;
        _debugInfo.Text = string.Format(CultureInfo.GetCultureInfo("de-DE"), "Seed {0} · Tag {1}, {2} · Position {3:0.0} / {4:0.0} / {5:0.0} · Zombies {6} · Blutmond {7}",
            _w.Cfg.Seed, _clock.Day, _clock.Format(), p.X, p.Y, p.Z, _sim.Active, _bm.ActiveDay >= 0 ? "aktiv" : "aus");
    }

    private void DebugBauen()
    {
        _debugEbene = new CanvasLayer { Layer = 20, Name = "DebugMenue" };
        _werkzeug.AddChild(_debugEbene);
        _debugFenster = new PanelContainer { Visible = false };
        _debugFenster.SetAnchorsPreset(Control.LayoutPreset.CenterLeft);
        _debugFenster.Position = new Vector2(24, 80);
        var stil = new StyleBoxFlat { BgColor = new Color(0.06f, 0.06f, 0.06f, 0.92f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10 };
        stil.SetBorderWidthAll(1); stil.BorderColor = new Color(0.55f, 0.15f, 0.12f);
        _debugFenster.AddThemeStyleboxOverride("panel", stil);
        _debugEbene.AddChild(_debugFenster);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", 6);
        _debugFenster.AddChild(spalte);

        spalte.AddChild(new Label { Text = "DEBUG-MENÜ (F10 schließt)" });
        _debugInfo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(520, 0) };
        spalte.AddChild(_debugInfo);

        var zeit = Zeile(spalte, "Zeit");
        Knopf(zeit, "+1 Stunde", () => _clock.Skip(60));
        Knopf(zeit, "+6 Stunden", () => _clock.Skip(360));
        Knopf(zeit, "Nächster Morgen", () => { double t = _clock.GameMinutes % 1440; _clock.Skip((t < 8 * 60 ? 8 * 60 : 1440 + 8 * 60) - t); });
        Knopf(zeit, "Nacht (22 Uhr)", () => { double t = _clock.GameMinutes % 1440; _clock.Skip((t < 22 * 60 ? 22 * 60 : 1440 + 22 * 60) - t); });

        var gegner = Zeile(spalte, "Gegner");
        Knopf(gegner, "Hordennacht jetzt", HordennachtJetzt);
        Knopf(gegner, "Horde rufen", () =>
        {
            HordeDirector.SampleEvent(new Rng((ulong)_rnd.NextInt64()), out int cls, out int size, out _);
            _hordes.Spawn(cls, size, _clock.TotalHours, new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z), _sim, _rnd);
        });
        Knopf(gegner, "Zombies im Umkreis 60 m entfernen", () =>
        {
            var p = _player.GlobalPosition;
            for (int i = 0; i < ZombieSim.Capacity; i++)
                if (_sim.State[i] != ZState.Free && new Vector2(_sim.X[i] - p.X, _sim.Z[i] - p.Z).LengthSquared() < 3600) _sim.Remove(i);
        });

        var wetter = Zeile(spalte, "Wetter");
        foreach (var wk in new[] { WeatherKind.Klar, WeatherKind.Regen, WeatherKind.Nebel })
            Knopf(wetter, wk.ToString(), () =>
            {
                _env.Weather = wk; _env.Target = wk; _env.NextChangeHours = _clock.TotalHours + 2;
                (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(wk); _env.Rain.Emitting = _env.RainAmt > 0.15f;
            });

        var tele = Zeile(spalte, "Teleport");
        _debugX = new LineEdit { PlaceholderText = "x", CustomMinimumSize = new Vector2(80, 0) };
        _debugZ = new LineEdit { PlaceholderText = "z", CustomMinimumSize = new Vector2(80, 0) };
        tele.AddChild(_debugX); tele.AddChild(_debugZ);
        Knopf(tele, "Hin", () =>
        {
            if (float.TryParse(_debugX.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(_debugZ.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) DebugTeleport(new Vector2(x, z));
        });
        var orte = Zeile(spalte, "Orte");
        Knopf(orte, "Start", () => DebugTeleport(_spawn));
        Knopf(orte, "Testdorf", () => { var (d, _) = TestweltOrte(_w); DebugTeleport(d.Pos); });
        Knopf(orte, "Testhof", () => { var (_, h) = TestweltOrte(_w); if (h != null) DebugTeleport(h.Pos); });
        Knopf(orte, "Stadt", () => { var c = _w.Settlements.FirstOrDefault(s => s.Type == SettlementType.City); if (c != null) DebugTeleport(c.Pos + new Vector2(0, c.CoreRadius * 0.5f)); });
        Knopf(orte, "Händler", () => { if (_w.Traders.Count > 0) DebugTeleport(_w.Traders[0].P2 + new Vector2(6, 6)); });

        var dinge = Zeile(spalte, "Geben");
        _debugDing = new OptionButton { CustomMinimumSize = new Vector2(240, 0) };
        foreach (var d in Inventory.Defs.Values.OrderBy(d => d.Name)) { _debugDing.AddItem(d.Name); _debugDing.SetItemMetadata(_debugDing.ItemCount - 1, d.Id); }
        _debugMenge = new SpinBox { MinValue = 1, MaxValue = 999, Value = 10 };
        dinge.AddChild(_debugDing); dinge.AddChild(_debugMenge);
        Knopf(dinge, "Geben", () => { string id = _debugDing.GetItemMetadata(_debugDing.Selected).AsString(); _player.Inv.Add(id, (int)_debugMenge.Value); _hud.Message($"Debug: {(int)_debugMenge.Value}× {Inventory.Defs[id].Name}", _now, 2); });
        Knopf(dinge, "Grundausstattung", () =>
        {
            foreach (var (id, n) in new[] { ("makarov_pm", 1), ("munition_9x18", 120), ("rohr", 1), ("axt", 1), ("spitzhacke", 1), ("konserve", 10), ("wasser", 10), ("verband", 10), ("holz", 200), ("schrott", 100), ("stoff", 50) })
                if (Inventory.Defs.ContainsKey(id)) _player.Inv.Add(id, n);
            _player.AutoBelt(false);
        });

        var figur = Zeile(spalte, "Figur");
        _debugGott = new CheckButton { Text = "Unverwundbar", ButtonPressed = DebugUnverwundbar };
        _debugGott.Toggled += an => { DebugUnverwundbar = an; if (!an && _player != null) _player.Surv.Protect = 0; };
        figur.AddChild(_debugGott);
        Knopf(figur, "Heilen + satt", () => { _player.Surv.Health = _player.Surv.HealthMax; _player.Surv.Food = 100; _player.Surv.Water = 100; _player.Surv.Stamina = _player.Surv.StaminaMax; _player.Surv.Effects.Clear(); });
        _debugFps = new CheckButton { Text = "FPS-Anzeige", ButtonPressed = _hud.PerfVisible };
        _debugFps.Toggled += an => _hud.PerfVisible = an;
        figur.AddChild(_debugFps);

        var rest = Zeile(spalte, "Sonst");
        Knopf(rest, "Fehlerbericht schreiben (F12)", () => Bericht("manuell", "Fehlerbericht von Hand (Debug-Menü)", "Von Hand ausgelöst.", false));
        Knopf(rest, "Speichern", () => SaveNow(true));
        Knopf(rest, "Schließen", () => DebugUmschalten(false));
    }

    private void DebugTeleport(Vector2 xz)
    {
        float y = _w.Height(xz.X, xz.Y);
        float wl = _w.WaterLevelAt(xz.X, xz.Y);
        if (!float.IsNaN(wl) && wl > y) y = wl;
        _terrain.LoadBlocking(new Vector3(xz.X, y, xz.Y), 120f);
        _player.GlobalPosition = new Vector3(xz.X, y + 0.3f, xz.Y); _player.ResetMotion();
        DebugInfoAuffrischen();
    }

    private static HBoxContainer Zeile(VBoxContainer v, string titel)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 6);
        h.AddChild(new Label { Text = titel, CustomMinimumSize = new Vector2(80, 0) });
        v.AddChild(h);
        return h;
    }

    private static void Knopf(Container c, string text, Action a)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += a;
        c.AddChild(b);
    }
}

public partial class Testwerkzeug
{
    public override void _Input(InputEvent e) => Spiel?.DebugTaste(e);
}
