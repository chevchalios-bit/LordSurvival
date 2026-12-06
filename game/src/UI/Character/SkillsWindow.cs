using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Character;

public sealed class PerkView
{
    public string Id = "", Name = "", Icon = "werk", Desc = "";
    public int Level, Max = 5, Cost = 1;
    /// <summary>Wirkung je Stufe („+30 % Stein“), Index 0 = Stufe 1.</summary>
    public List<string> Steps = new();
    /// <summary>Bedingung für die nächste Stufe, z. B. „Kraft 4“; leer = keine.</summary>
    public string Req = "";
    public bool ReqMet = true;
}

public sealed class AttrView
{
    public string Name = "", Icon = "muskel";
    public int Level, Max = 10;
    public List<PerkView> Perks = new();
}

/// <summary>Tätigkeitsfortschritt nach UL („lernen durch Tun“).</summary>
public sealed record ActionSkillView(string Name, int Level, float Frac);
/// <summary>Wissen: State 0 dauerhaft gelernt · 1 in Arbeit (Forschung) · 2 gesperrt.</summary>
public sealed record KnowledgeView(string Name, string Detail, int State);
public sealed record BookSeriesView(string Name, int Have, int Total, string Reward);
public sealed record ChallengeView(string Title, int Have, int Need, bool Done, string Reward);

public interface ISkillsHost
{
    int Points { get; }
    IReadOnlyList<AttrView> Attributes { get; }
    IReadOnlyList<ActionSkillView> Actions { get; }
    IReadOnlyList<KnowledgeView> Knowledge { get; }
    IReadOnlyList<BookSeriesView> Books { get; }
    IReadOnlyList<ChallengeView> Challenges { get; }
    /// <summary>Nächste Stufe lernen. Rückgabe Fehlermeldung oder null.</summary>
    string Learn(PerkView p);
    void Close();
}

/// <summary>
/// Fertigkeiten und Wissen nach Tafel 7e (Lord 6.12. 11:50), Aufbau wie windowSkillList + windowSkillPerkInfo im Vorbild:
/// links Bereiche mit Stufe und Tätigkeiten (UL), Mitte Vorteile des Bereichs oder die Reiter Wissen · Bücher · Herausforderungen,
/// rechts die Infotafel mit Stufen und Bedingung. Master 07: Plan und dauerhaftes Wissen getrennt. Taste K.
/// Solange das Spiel noch keine Bereiche führt, zeigt die Mitte nur die vorhandenen Teile (Wissen, Herausforderungen).
/// </summary>
public partial class SkillsWindow : UiWindow
{
    private enum Tab { Fertigkeiten, Wissen, Buecher, Herausforderungen }
    private readonly ISkillsHost _h;
    private Tab _tab;
    private int _attr;
    private PerkView _perk;
    private VBoxContainer _left, _mid;
    private InfoPanel _info;
    private readonly Dictionary<Tab, Button> _tabs = new();

    public SkillsWindow(ISkillsHost h) : base(h.Close)
    {
        _h = h;
        CloseKeys = new[] { Key.K, Key.Tab };
        _tab = h.Attributes.Count > 0 ? Tab.Fertigkeiten : Tab.Wissen;
        BuildFrame("hut", "Fertigkeiten und Wissen", "Esc / K schließen");
        foreach (var (t, name) in new[] { (Tab.Fertigkeiten, "Fertigkeiten"), (Tab.Wissen, "Wissen"), (Tab.Buecher, "Bücher"), (Tab.Herausforderungen, "Herausforderungen") })
        {
            var b = UiStyle.Btn(name, false, 14, true);
            b.CustomMinimumSize = new Vector2(0, 36);
            var tt = t;
            b.Pressed += () => { _tab = tt; Refresh(); };
            _tabs[t] = b;
            AddHeadControl(b);
        }
        var lp = UiStyle.PanelBox(14);
        lp.CustomMinimumSize = new Vector2(400, 0);
        _left = new VBoxContainer();
        _left.AddThemeConstantOverride("separation", 4);
        lp.AddChild(_left);
        Body.AddChild(lp);
        var mp = UiStyle.PanelBox(14);
        mp.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var (sc, mid) = Scroll(6);
        _mid = mid;
        mp.AddChild(sc);
        Body.AddChild(mp);
        _info = new InfoPanel { CustomMinimumSize = new Vector2(400, 0) };
        Body.AddChild(_info);
    }

    public override void _Ready() { base._Ready(); Refresh(); }

    /// <summary>Reiter wählen: 0 Fertigkeiten, 1 Wissen, 2 Bücher, 3 Herausforderungen.</summary>
    public void ShowTab(int t) { _tab = (Tab)Math.Clamp(t, 0, 3); Refresh(); }

    private void Refresh()
    {
        foreach (var (t, b) in _tabs)
        {
            bool on = t == _tab;
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentButton : UiStyle.Button, on ? UiStyle.Accent : UiStyle.ButtonBorder, 1, 2, 8));
            b.Disabled = t == Tab.Fertigkeiten && _h.Attributes.Count == 0;
            b.TooltipText = b.Disabled ? "Bereiche und Vorteile kommen mit Kapitel 07" : "";
        }
        BuildLeft();
        ClearChildren(_mid);
        switch (_tab)
        {
            case Tab.Fertigkeiten: BuildPerks(); break;
            case Tab.Wissen: BuildKnowledge(); break;
            case Tab.Buecher: BuildBooks(); break;
            default: BuildChallenges(); break;
        }
        ShowInfo();
    }

    private void BuildLeft()
    {
        ClearChildren(_left);
        var head = new HBoxContainer();
        var t = UiStyle.Head("Bereiche", 18); t.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(t);
        if (_h.Attributes.Count > 0) head.AddChild(UiStyle.Text($"{_h.Points} Punkte frei", 14, _h.Points > 0 ? UiStyle.Gold : UiStyle.Faint));
        _left.AddChild(head);
        _left.AddChild(UiStyle.Gap(0, 4));
        if (_h.Attributes.Count == 0)
        {
            var l = UiStyle.Text("Bereiche wie Kraft, Wahrnehmung und Handwerk mit ihren Vorteilen kommen mit Kapitel 07. Bis dahin lernst du über Forschungsunterlagen (Wissen) und Herausforderungen.", 14, UiStyle.Faint);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _left.AddChild(l);
        }
        for (int k = 0; k < _h.Attributes.Count; k++)
        {
            var a = _h.Attributes[k];
            bool sel = k == _attr && _tab == Tab.Fertigkeiten;
            var b = new Button { CustomMinimumSize = new Vector2(0, 54), FocusMode = FocusModeEnum.All };
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(sel ? UiStyle.AccentDark : UiStyle.SlotBg, sel ? UiStyle.Accent : UiStyle.Line, 1, 2, 0));
            b.AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.SlotBg.Lightened(0.08f), UiStyle.Accent, 1, 2, 0));
            b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Accent, 2, 2, 0));
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 12; row.OffsetRight = -12;
            row.AddThemeConstantOverride("separation", 10);
            b.AddChild(row);
            row.AddChild(new TextureRect { Texture = UiStyle.Icon(a.Icon), CustomMinimumSize = new Vector2(26, 26), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var n = UiStyle.Text(a.Name, 16, UiStyle.Ink, UiStyle.BodyBold); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(n);
            var lv = UiStyle.Text($"{a.Level} / {a.Max}", 17, UiStyle.Ink, UiStyle.CondBold); lv.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(lv);
            int kk = k;
            b.Pressed += () => { _attr = kk; _tab = Tab.Fertigkeiten; _perk = null; Refresh(); };
            _left.AddChild(b);
        }
        if (_h.Actions.Count > 0)
        {
            _left.AddChild(UiStyle.Gap(0, 10));
            _left.AddChild(UiStyle.Head("Tätigkeiten · lernen durch Tun", 13, UiStyle.Dim));
            foreach (var a in _h.Actions)
            {
                var r = new HBoxContainer();
                var n = UiStyle.Text(a.Name, 14); n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                r.AddChild(n);
                r.AddChild(UiStyle.Text($"Stufe {a.Level} · {a.Frac * 100:0} %", 13, UiStyle.Faint));
                _left.AddChild(UiStyle.Gap(0, 4));
                _left.AddChild(r);
                _left.AddChild(Bar(a.Frac, UiStyle.Good, 5));
            }
        }
    }

    private void BuildPerks()
    {
        if (_h.Attributes.Count == 0) return;
        var a = _h.Attributes[Math.Clamp(_attr, 0, _h.Attributes.Count - 1)];
        _perk ??= a.Perks.FirstOrDefault();
        _mid.AddChild(UiStyle.Head($"{a.Name} · Vorteile", 18));
        var g = new GridContainer { Columns = 2 };
        g.AddThemeConstantOverride("h_separation", 6); g.AddThemeConstantOverride("v_separation", 6);
        foreach (var p in a.Perks)
        {
            bool sel = p == _perk;
            var b = new Button { CustomMinimumSize = new Vector2(316, 66), FocusMode = FocusModeEnum.All };
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(sel ? UiStyle.AccentDark : UiStyle.SlotBg, sel ? UiStyle.Accent : UiStyle.Line, 1, 2, 0));
            b.AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.SlotBg.Lightened(0.08f), UiStyle.Accent, 1, 2, 0));
            b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Accent, 2, 2, 0));
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 12; row.OffsetRight = -12;
            row.AddThemeConstantOverride("separation", 12);
            b.AddChild(row);
            row.AddChild(new TextureRect { Texture = UiStyle.Icon(p.Icon), CustomMinimumSize = new Vector2(30, 30), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var v = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            v.AddThemeConstantOverride("separation", 6);
            v.AddChild(UiStyle.Text(p.Name, 15, UiStyle.Ink, UiStyle.BodyBold));
            v.AddChild(new Pips(p.Level, p.Max) { CustomMinimumSize = new Vector2(p.Max * 21, 6), MouseFilter = MouseFilterEnum.Ignore });
            row.AddChild(v);
            var pp = p;
            b.Pressed += () => { _perk = pp; Refresh(); };
            g.AddChild(b);
        }
        _mid.AddChild(g);
        _mid.AddChild(UiStyle.Gap(0, 10));
        var bs = _h.Books.FirstOrDefault();
        if (bs != null) { BookRow(bs); }
    }

    private sealed partial class Pips : Control
    {
        private readonly int _l, _m;
        public Pips(int l, int m) { _l = l; _m = m; }
        public override void _Draw() { for (int k = 0; k < _m; k++) DrawRect(new Rect2(k * 21, 0, 18, 6), k < _l ? new Color("c9a63a") : new Color("3d382e")); }
    }

    private void BookRow(BookSeriesView b)
    {
        _mid.AddChild(UiStyle.Head($"Bücher und Hefte · {b.Name}", 14, UiStyle.Dim));
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", 4);
        for (int k = 0; k < b.Total; k++)
        {
            var s = new Slot(56) { CanDrag = false, Dim = k >= b.Have, Background = k < b.Have ? new Color("2d2a22") : null };
            s.Set("forschungsakte", 1);
            s.TooltipText = $"{b.Name} {k + 1}" + (k < b.Have ? " · gelesen" : " · fehlt");
            r.AddChild(s);
        }
        _mid.AddChild(r);
        _mid.AddChild(UiStyle.Text($"{b.Have} / {b.Total} gelesen · alle {b.Total}: {b.Reward}", 13, UiStyle.Faint));
        _mid.AddChild(UiStyle.Gap(0, 8));
    }

    private void BuildKnowledge()
    {
        _mid.AddChild(UiStyle.Head("Wissen und Pläne", 18));
        _mid.AddChild(UiStyle.Text("Dauerhaft gelerntes Wissen bleibt. Ein Plan im Rucksack gilt nur, solange du ihn hast (Master 07).", 13, UiStyle.Faint));
        if (_h.Knowledge.Count == 0) _mid.AddChild(UiStyle.Text("Noch nichts gelernt.", 14, UiStyle.Faint));
        foreach (var k in _h.Knowledge)
            _mid.AddChild(Row(k.Name, k.Detail, k.State == 0 ? UiStyle.Good : k.State == 1 ? UiStyle.Gold : UiStyle.Bad, k.State == 0 ? "buch" : k.State == 1 ? "kolben" : "schloss", 34));
    }

    private void BuildBooks()
    {
        _mid.AddChild(UiStyle.Head("Bücher und Hefte", 18));
        if (_h.Books.Count == 0) _mid.AddChild(UiStyle.Text("Buchreihen kommen mit Kapitel 07.", 14, UiStyle.Faint));
        foreach (var b in _h.Books) BookRow(b);
    }

    private void BuildChallenges()
    {
        int done = _h.Challenges.Count(c => c.Done);
        _mid.AddChild(UiStyle.Head($"Herausforderungen · {done} / {_h.Challenges.Count}", 18));
        foreach (var c in _h.Challenges)
        {
            var r = new HBoxContainer { CustomMinimumSize = new Vector2(0, 28) };
            var n = UiStyle.Text(c.Title, 15, c.Done ? UiStyle.Faint : UiStyle.Ink, UiStyle.BodyBold); n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            r.AddChild(n);
            r.AddChild(UiStyle.Text(c.Done ? "erledigt" : $"{Math.Min(c.Have, c.Need)} / {c.Need}", 14, c.Done ? UiStyle.Good : UiStyle.Dim));
            _mid.AddChild(r);
            _mid.AddChild(Bar((float)Math.Min(c.Have, c.Need) / Math.Max(1, c.Need), c.Done ? UiStyle.Good : UiStyle.Gold, 5));
            _mid.AddChild(UiStyle.Text($"Belohnung: {c.Reward}", 12, UiStyle.Faint));
            _mid.AddChild(UiStyle.Gap(0, 4));
        }
    }

    private void ShowInfo()
    {
        if (_tab != Tab.Fertigkeiten || _perk == null)
        {
            _info.Empty(_tab switch
            {
                Tab.Wissen => "Wissen lernst du durch Forschungsunterlagen (Lesen im Rucksack) und später durch Forschung an Stationen. Gesperrte Rezepte siehst du ausgegraut im Herstellen.",
                Tab.Buecher => "Jede Buchreihe schaltet am Ende etwas frei. Einzelne Hefte bringen schon unterwegs kleine Vorteile.",
                Tab.Herausforderungen => "Herausforderungen zahlen Marken aus, sobald du sie erfüllt hast. Den Stand siehst du auch im Tagebuch (J).",
                _ => "Vorteil wählen.",
            });
            return;
        }
        var p = _perk;
        var a = _h.Attributes[Math.Clamp(_attr, 0, _h.Attributes.Count - 1)];
        _info.Clear();
        _info.Head(0, p.Name, $"Vorteil · {a.Name} · Stufe {p.Level} / {p.Max}", p.Icon);
        bool max = p.Level >= p.Max;
        bool can = !max && _h.Points >= p.Cost && p.ReqMet;
        _info.Actions(new[] { new InfoAction(max ? "Höchste Stufe" : "Lernen", "↵", () => { var e = _h.Learn(p); if (e != null) _info.Desc(e, UiStyle.Bad); else Refresh(); }, true, can, can ? null : max ? "" : !p.ReqMet ? $"Bedingung: {p.Req}" : "Keine Punkte frei") });
        if (!max)
        {
            var req = new List<InfoStat> { new("stern", "Punkte", $"{_h.Points} frei · {p.Cost} nötig", _h.Points >= p.Cost ? UiStyle.Good : UiStyle.Bad) };
            if (p.Req.Length > 0) req.Add(new(a.Icon, "Bedingung", p.Req, p.ReqMet ? UiStyle.Good : UiStyle.Bad));
            _info.Stats(req);
        }
        var st = new List<InfoStat>();
        for (int k = 0; k < p.Steps.Count; k++) st.Add(new(k < p.Level ? "stern" : "auf", $"Stufe {k + 1}", p.Steps[k], k < p.Level ? UiStyle.Good : k == p.Level ? UiStyle.Ink : UiStyle.Faint));
        _info.Stats(st);
        _info.Desc(p.Desc);
        _info.Footer(max ? "Ausgelernt" : "Nächste Stufe", max ? "" : $"Stufe {p.Level + 1}");
    }

    protected override bool OnKey(InputEventKey k)
    {
        if (k.Keycode is Key.Enter or Key.KpEnter && _tab == Tab.Fertigkeiten && _perk != null && GetViewport().GuiGetFocusOwner() is not Button)
        {
            var e = _h.Learn(_perk);
            if (e == null) Refresh();
            return true;
        }
        if (k.Keycode is Key.Q or Key.E)
        {
            int t = ((int)_tab + (k.Keycode == Key.E ? 1 : 3)) % 4;
            if (t == 0 && _h.Attributes.Count == 0) t = k.Keycode == Key.E ? 1 : 3;
            _tab = (Tab)t; Refresh();
            return true;
        }
        return false;
    }
}
