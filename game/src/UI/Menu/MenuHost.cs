using System.Collections.Generic;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Menu;

/// <summary>Optionen aus „Neues Spiel“. Was das Spiel noch nicht kann, steht nicht hier, sondern ist auf der Seite als „später“ markiert.</summary>
public sealed class NewGameOptions
{
    public string Name = "";
    public string Seed = "LORD-16";
    public float ZombieDensity = 1f;     // 1 / 0,5 / 0,25 wie bisher
    public bool StressTest;              // Pflichttest: 600 Zombies in der Innenstadt
}

/// <summary>Spielstand für „Weiterspielen“ und „Letzte Sicherungen“.</summary>
public sealed record SaveInfo(string Name, string Detail, string When);

/// <summary>Was die Menüs vom Spiel brauchen. Main setzt es um (Spiel-Thread).</summary>
public interface IMenuHost
{
    /// <summary>true im laufenden Spiel (Pausenmenü), false auf dem Titelbildschirm.</summary>
    bool InGame { get; }
    string Version { get; }
    /// <summary>Letzter gültiger Stand oder null.</summary>
    SaveInfo LastSave { get; }
    IReadOnlyList<SaveInfo> RecentSaves { get; }
    /// <summary>Neuerungen der Version in kurzen Zeilen (aus UEBERGABE/Board).</summary>
    IReadOnlyList<string> Changes { get; }
    void Continue();
    void Resume();
    void SaveNow();
    void NewWorld(NewGameOptions o);
    /// <summary>Einstellungen übernehmen, die das Spiel selbst anwendet (Qualität, Sichtfeld, Gore, Maus, Textgröße …).</summary>
    void ApplySettings(GameSettings s);
    void Quit();
}

/// <summary>Bildschirm im Entwurfsmaß 1600 × 900, gleichmäßig skaliert, mittig.</summary>
public abstract partial class DesignScreen : Control
{
    protected readonly Control Root = new() { Size = new Vector2(1600, 900), MouseFilter = MouseFilterEnum.Ignore };
    protected readonly IMenuHost Host;
    public System.Action Back;

    protected DesignScreen(IMenuHost host, Color? dim = null)
    {
        Host = host;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        if (dim is { } d) AddChild(new ColorRect { Color = d, MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        AddChild(Root);
        Resized += Fit;
    }

    public override void _Ready() { Kit.UiSound.Install(this); Fit(); }

    protected void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = System.Math.Min(vp.X / 1600f, vp.Y / 900f);
        Root.Scale = new Vector2(s, s);
        Root.Position = (vp - new Vector2(1600, 900) * s) / 2;
    }

    protected static T Place<T>(Control parent, T c, float x, float y, float w, float h) where T : Control
    {
        parent.AddChild(c);
        c.Position = new Vector2(x, y);
        c.Size = new Vector2(w, h);
        return c;
    }

    /// <summary>Zeile „Name … ‹ Wert ›“ mit Weiterschalten per Klick, Pfeiltasten oder Controller.</summary>
    protected static HBoxContainer Cycler(string name, string[] values, int index, System.Action<int> changed, bool later = false, string tip = null, System.Action<System.Action<int>> expose = null)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 34), TooltipText = later ? "Kommt später (Master v18)" : tip ?? "" };
        row.AddThemeConstantOverride("separation", 6);
        var l = UiStyle.Text(name, 15, later ? UiStyle.Faint : UiStyle.Ink);
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(l);
        int cur = index;
        var prev = UiStyle.Btn("‹", false, 16); prev.CustomMinimumSize = new Vector2(30, 28);
        var next = UiStyle.Btn("›", false, 16); next.CustomMinimumSize = new Vector2(30, 28);
        var val = UiStyle.Text(values[cur] + (later ? " · später" : ""), 15, later ? UiStyle.Faint : UiStyle.Gold, UiStyle.BodyBold);
        val.CustomMinimumSize = new Vector2(170, 0); val.HorizontalAlignment = HorizontalAlignment.Center; val.VerticalAlignment = VerticalAlignment.Center;
        prev.Disabled = next.Disabled = later;
        void Set(int k) { cur = (k + values.Length) % values.Length; val.Text = values[cur]; changed?.Invoke(cur); }
        expose?.Invoke(k => { cur = k; val.Text = values[k]; });
        prev.Pressed += () => Set(cur - 1);
        next.Pressed += () => Set(cur + 1);
        row.AddChild(prev); row.AddChild(val); row.AddChild(next);
        return row;
    }
}
