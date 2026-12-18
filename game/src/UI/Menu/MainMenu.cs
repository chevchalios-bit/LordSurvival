using System;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Menu;

/// <summary>
/// Hauptmenü nach Tafel 5b (abgenommen 6.12. 11:41; Lord: richtiges Hauptmenü mit Hintergrundbild und Optionen wie im Vorbild).
/// Titelbildschirm: Weiterspielen mit Spielstand, Neues Spiel, Spiel laden, Mehrspieler, Editoren, Einstellungen, Mitwirkende, Beenden;
/// rechts „Zuletzt neu“ und „Letzte Sicherungen“. Im Spiel als Pausenmenü (Fortsetzen, Speichern, Einstellungen, Beenden).
/// Bedienung mit Maus, Pfeiltasten/Enter/Esc und Controller (A/B über ui_accept/ui_cancel).
/// </summary>
public partial class MainMenu : DesignScreen
{
    /// <summary>Versionszeile im Fuß des Hauptmenüs.</summary>
    public static string VersionText(string version) => $"Version {version} · Godot 4";

    public const string Background = "res://assets/ui/menu/hintergrund.jpg";
    private Control _sub;
    private Button _first;

    public MainMenu(IMenuHost host) : base(host)
    {
        if (!host.InGame)
        {
            var bg = new TextureRect { Texture = LoadBackground(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = MouseFilterEnum.Ignore };
            AddChild(bg); MoveChild(bg, 0);
            bg.SetAnchorsPreset(LayoutPreset.FullRect);
            var shade = new TextureRect { Texture = Gradient(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
            AddChild(shade); MoveChild(shade, 1);
            shade.SetAnchorsPreset(LayoutPreset.FullRect);
        }
        else
        {
            var dim = new ColorRect { Color = new Color(0.025f, 0.035f, 0.042f, 0.82f), MouseFilter = MouseFilterEnum.Ignore };
            AddChild(dim); MoveChild(dim, 0); dim.SetAnchorsPreset(LayoutPreset.FullRect);
        }
        Build();
    }

    private static Texture2D LoadBackground()
    {
        if (ResourceLoader.Exists(Background)) return GD.Load<Texture2D>(Background);
        var img = Image.LoadFromFile(ProjectSettings.GlobalizePath(Background));
        return img == null || img.IsEmpty() ? null : ImageTexture.CreateFromImage(img);
    }

    /// <summary>Dunkler Verlauf von links, damit die Schrift auf dem Bild lesbar bleibt.</summary>
    private static Texture2D Gradient()
    {
        var g = new Gradient();
        g.SetColor(0, new Color(0.025f, 0.035f, 0.042f, 0.92f));
        g.SetColor(1, new Color(0.025f, 0.035f, 0.042f, 0.15f));
        g.AddPoint(0.45f, new Color(0.025f, 0.035f, 0.042f, 0.55f));
        return new GradientTexture2D { Gradient = g, Width = 256, Height = 4, FillFrom = Vector2.Zero, FillTo = new Vector2(1, 0) };
    }

    private void Build()
    {
        bool game = Host.InGame;
        var left = Place(Root, new VBoxContainer(), 80, game ? 150 : 70, 520, 780);
        left.AddThemeConstantOverride("separation", 6);
        var title = UiStyle.Text("LORD SURVIVAL", game ? 56 : 84, UiStyle.Bright, UiStyle.CondBold);
        title.AddThemeConstantOverride("line_spacing", -10);
        left.AddChild(title);
        left.AddChild(UiStyle.Text(game ? "Pause" : "Das verlassene Tal", 20, UiStyle.Accent, UiStyle.Cond));
        left.AddChild(UiStyle.Gap(0, game ? 20 : 34));

        if (!game)
        {
            var last = Host.LastSave;
            var cont = Card("Weiterspielen", last == null ? "Noch kein Spielstand" : $"{last.Name} · {last.Detail} · {last.When}", true);
            cont.Disabled = last == null;
            cont.Pressed += () => Host.Continue();
            left.AddChild(cont);
            left.AddChild(UiStyle.Gap(0, 8));
            Item(left, "Neues Spiel", "Welt erzeugen, Seed und Regeln wählen", () => Open(new NewGameWindow(Host) { Back = CloseSub }));
            Item(left, "Spiel laden", "Welten verwalten, kopieren, löschen · kommt später", null);
            Item(left, "Mehrspieler", "Beitreten, selbst hosten, Server · kommt später", null);
            Item(left, "Editoren", "POI-Editor: Gebäude als Prefab bauen und prüfen", ShowEditors);
            Item(left, "Einstellungen", "Grafik, Ton, Steuerung, Gore", () => Open(new SettingsWindow(Host) { Back = CloseSub }));
            Item(left, "Mitwirkende", "Wer daran arbeitet, Lizenzen", ShowCredits);
            Item(left, "Beenden", "", () => Host.Quit());
        }
        else
        {
            Item(left, "Fortsetzen", "zurück ins Spiel", () => Host.Resume());
            Item(left, "Jetzt speichern", Host.LastSave is { } ls ? $"zuletzt {ls.When}" : "", () => { Host.SaveNow(); });
            Item(left, "Einstellungen", "Grafik, Ton, Steuerung, Gore", () => Open(new SettingsWindow(Host) { Back = CloseSub }));
            Item(left, "Beenden", "Spiel wird vorher gesichert", () => Host.Quit());
        }

        if (!game)
        {
            var right = Place(Root, new VBoxContainer(), 1080, 120, 440, 640);
            right.AddThemeConstantOverride("separation", 14);
            var news = UiStyle.PanelBox(16);
            var nv = new VBoxContainer(); nv.AddThemeConstantOverride("separation", 6); news.AddChild(nv);
            nv.AddChild(UiStyle.Head("Zuletzt neu", 18, UiStyle.Gold));
            foreach (var c in Host.Changes.Take(6))
            {
                var l = UiStyle.Text("• " + c, 15, UiStyle.Ink);
                l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(400, 0);
                nv.AddChild(l);
            }
            right.AddChild(news);
            if (Host.RecentSaves.Count > 0)
            {
                var saves = UiStyle.PanelBox(16);
                var sv = new VBoxContainer(); sv.AddThemeConstantOverride("separation", 4); saves.AddChild(sv);
                sv.AddChild(UiStyle.Head("Letzte Sicherungen", 18, UiStyle.Gold));
                foreach (var s in Host.RecentSaves.Take(4))
                {
                    var row = new HBoxContainer();
                    var n = UiStyle.Text(s.Name + (string.IsNullOrEmpty(s.Detail) ? "" : " · " + s.Detail), 15); n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    row.AddChild(n); row.AddChild(UiStyle.Text(s.When, 14, UiStyle.Dim));
                    sv.AddChild(row);
                }
                right.AddChild(saves);
            }
        }

        var foot = Place(Root, new HBoxContainer(), 80, 858, 1440, 24);
        var v = UiStyle.Text(VersionText(Host.Version), 13, UiStyle.Faint); v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foot.AddChild(v);
        foot.AddChild(UiStyle.Text("↑ ↓ wählen · Enter bestätigen · Esc zurück · Controller: A / B", 13, UiStyle.Faint));
    }

    private Button Card(string title, string sub, bool primary)
    {
        var b = new Button { CustomMinimumSize = new Vector2(460, 78), FocusMode = FocusModeEnum.All };
        var bg = primary ? UiStyle.AccentButton : new Color(0.10f, 0.135f, 0.155f, 0.78f);
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(bg, primary ? UiStyle.Accent : UiStyle.PanelBorder, 1, 3, 0));
        b.AddThemeStyleboxOverride("hover", UiStyle.Box(bg.Lightened(0.1f), UiStyle.Accent, 1, 3, 0));
        b.AddThemeStyleboxOverride("pressed", UiStyle.Box(bg.Darkened(0.15f), UiStyle.Accent, 1, 3, 0));
        b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Bright, 2, 3, 0));
        b.AddThemeStyleboxOverride("disabled", UiStyle.Box(new Color(0.10f, 0.12f, 0.14f, 0.6f), UiStyle.PanelBorder, 1, 3, 0));
        var m = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", 18); m.AddThemeConstantOverride("margin_top", 10);
        m.SetAnchorsPreset(LayoutPreset.FullRect);
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", -2);
        v.AddChild(UiStyle.Text(title.ToUpperInvariant(), 28, UiStyle.Bright, UiStyle.CondBold));
        v.AddChild(UiStyle.Text(sub, 14, primary ? new Color("f6dcc8") : UiStyle.Dim));
        m.AddChild(v); b.AddChild(m);
        _first ??= b;
        return b;
    }

    private void Item(Control parent, string title, string sub, Action run)
    {
        var b = new Button { CustomMinimumSize = new Vector2(460, sub.Length > 0 ? 58 : 46), FocusMode = FocusModeEnum.All, Disabled = run == null };
        var clear = UiStyle.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 0, 0);
        b.AddThemeStyleboxOverride("normal", clear);
        b.AddThemeStyleboxOverride("disabled", clear);
        var hot = UiStyle.Box(new Color(0.23f, 0.16f, 0.12f, 0.75f), new Color(0, 0, 0, 0), 0, 2, 0);
        hot.BorderWidthLeft = 4; hot.BorderColor = UiStyle.Accent;
        b.AddThemeStyleboxOverride("hover", hot); b.AddThemeStyleboxOverride("focus", hot); b.AddThemeStyleboxOverride("pressed", hot);
        var m = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", 18); m.AddThemeConstantOverride("margin_top", 6);
        m.SetAnchorsPreset(LayoutPreset.FullRect);
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", -4);
        v.AddChild(Shadow(UiStyle.Text(title.ToUpperInvariant(), 26, run == null ? UiStyle.Faint : UiStyle.Ink, UiStyle.CondBold)));
        if (sub.Length > 0) v.AddChild(Shadow(UiStyle.Text(sub, 14, UiStyle.Dim)));
        m.AddChild(v); b.AddChild(m);
        if (run != null) b.Pressed += run;
        parent.AddChild(b);
        if (run != null) _first ??= b;
    }

    private static Label Shadow(Label l)
    {
        l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.8f));
        l.AddThemeConstantOverride("shadow_offset_x", 1); l.AddThemeConstantOverride("shadow_offset_y", 2);
        return l;
    }

    /// <summary>Editoren (13.12.): Untermenü mit dem fest eingebauten POI-Editor; weitere Editoren kommen später dazu.</summary>
    private void ShowEditors()
    {
        var p = UiStyle.PanelBox(20);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 8); p.AddChild(v);
        v.AddChild(UiStyle.Head("Editoren", 22, UiStyle.Gold));
        Item(v, "POI-Editor", "Gebäude als POI-Prefab bauen, prüfen und speichern (.lspoi.json)", () =>
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
            GetTree().Paused = false;
            System.Environment.SetEnvironmentVariable("LS_POI_EDITOR_DATEI", null);   // immer neu beginnen, keine alte Startdatei
            GetTree().ChangeSceneToFile(LordSurvival.Tools.PoiEditor.PoiEditorScene.ScenePath);
        });
        var poi = v.GetChild<Button>(v.GetChildCount() - 1);
        Item(v, "Karteneditor", "kommt später", null);
        var back = UiStyle.Btn("Zurück", true, 15); back.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        back.Pressed += CloseSub;
        v.AddChild(back);
        var holder = new CenterContainer { Size = new Vector2(1600, 900) };
        holder.AddChild(p);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(1600, 900) };
        dim.AddChild(holder);
        _sub = dim;
        Root.AddChild(dim);
        poi.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void ShowCredits()
    {
        var p = UiStyle.PanelBox(20);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 8); p.AddChild(v);
        v.AddChild(UiStyle.Head("Mitwirkende", 22, UiStyle.Gold));
        foreach (var line in new[]
        {
            "Idee, Masterdokument, Abnahme: Lord",
            "Umsetzung im Studio-Ablauf: Direktor, QS, Spielcode, Grafik, UI-Design, VFX, Beta-Test (Claude)",
            "Engine: Godot 4 (MIT-Lizenz)",
            "Schrift: Barlow und Barlow Condensed (SIL Open Font License)",
            "Test-Zombies: MakeHuman/MPFB (CC0), Bewegungen siehe docs/LIZENZEN.md",
            "Inspiriert von 7 Days to Die und Undead Legacy, mit eigenen Karten, Texten, Modellen und Klängen.",
        })
        {
            var l = UiStyle.Text(line, 15); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(560, 0);
            v.AddChild(l);
        }
        var back = UiStyle.Btn("Zurück", true, 15); back.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        back.Pressed += CloseSub;
        v.AddChild(back);
        var holder = new CenterContainer { Size = new Vector2(1600, 900) };
        holder.AddChild(p);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f), Size = new Vector2(1600, 900) };
        dim.AddChild(holder);
        _sub = dim;
        Root.AddChild(dim);
        back.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Open(Control screen)
    {
        CloseSub();
        _sub = screen;
        AddChild(screen);
    }

    private void CloseSub()
    {
        _sub?.QueueFree();
        _sub = null;
        _first?.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Ready()
    {
        base._Ready();
        _first?.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Input(InputEvent e)
    {
        if (_sub != null)
        {
            if (_sub.GetParent() == Root && e.IsActionPressed("ui_cancel")) { CloseSub(); GetViewport().SetInputAsHandled(); }
            return;
        }
        if (e.IsActionPressed("ui_cancel") && Host.InGame) { Host.Resume(); GetViewport().SetInputAsHandled(); }
    }
}
