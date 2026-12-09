using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Journal;

/// <summary>Ein Tagebucheintrag. Gruppe ordnet die Liste („Erste Schritte“, „Wissen“, „Funde“, „Schatzkarten“, „Herausforderungen“).</summary>
public sealed class JournalEntry
{
    public string Group = "", Title = "", Text = "";
    public bool Unread;
    /// <summary>Fortschritt (Herausforderungen): have / need, need 0 = keiner.</summary>
    public int Have, Need;
    public bool Done;
    /// <summary>Kurzer Zusatz rechts in der Liste („64 / 100“, „offen“).</summary>
    public string Tag = "";
    /// <summary>Tasten, die zum Eintrag passen (Taste, Bedeutung).</summary>
    public List<(string key, string what)> Keys = new();
    /// <summary>Bild zum Eintrag (eigene Szene), optional.</summary>
    public Texture2D Picture;
    /// <summary>Ort auf der Karte (Schatzkarte, Fund), optional.</summary>
    public Vector2? MapPos;
}

public interface IJournalHost
{
    IReadOnlyList<JournalEntry> Entries { get; }
    void MarkRead(JournalEntry e);
    /// <summary>Karte auf den Punkt öffnen.</summary>
    void ShowOnMap(Vector2 pos);
    void Close();
}

/// <summary>
/// Tagebuch nach Tafel 6e (Lord 6.12. 11:50), Aufbau wie windowJournalList + windowJournalEntryDescription im Vorbild:
/// links Suche und Einträge nach Gruppen (ungelesen mit Punkt), rechts Titel, Text, Bild, passende Tasten, Fortschritt.
/// Enthält auch Schatzkarten und Herausforderungen (M5-04). Taste J öffnet und schließt.
/// </summary>
public partial class JournalWindow : UiWindow
{
    private readonly IJournalHost _h;
    private JournalEntry _sel;
    private string _find = "";
    private VBoxContainer _list, _desc;

    public JournalWindow(IJournalHost h) : base(h.Close)
    {
        _h = h;
        CloseKeys = new[] { Key.J, Key.Tab };
        BuildFrame("tagebuch", "Tagebuch", "Esc / J schließen");

        var lp = UiStyle.PanelBox(12);
        lp.CustomMinimumSize = new Vector2(440, 0);
        var lv = new VBoxContainer();
        lv.AddThemeConstantOverride("separation", 8);
        lp.AddChild(lv);
        var find = new LineEdit { PlaceholderText = "Suchen", ClearButtonEnabled = true };
        find.AddThemeFontOverride("font", UiStyle.Body);
        find.AddThemeFontSizeOverride("font_size", 14);
        find.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        find.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        find.TextChanged += s => { _find = s; Refresh(); };
        lv.AddChild(find);
        var (sc, list) = Scroll(3);
        _list = list;
        lv.AddChild(sc);
        Body.AddChild(lp);

        var rp = UiStyle.PanelBox(22);
        rp.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _desc = new VBoxContainer();
        _desc.AddThemeConstantOverride("separation", 8);
        rp.AddChild(_desc);
        Body.AddChild(rp);
    }

    public override void _Ready()
    {
        base._Ready();
        _sel = _h.Entries.FirstOrDefault(e => e.Unread) ?? _h.Entries.FirstOrDefault();
        Refresh();
    }

    private List<JournalEntry> Shown => _h.Entries.Where(e => _find.Length == 0 || e.Title.Contains(_find, StringComparison.CurrentCultureIgnoreCase) || e.Text.Contains(_find, StringComparison.CurrentCultureIgnoreCase)).ToList();

    private void Refresh()
    {
        int unread = _h.Entries.Count(e => e.Unread);
        var ch = _h.Entries.Where(e => e.Need > 0).ToList();
        SetChips(("Ungelesen", unread.ToString(), unread > 0 ? new Color("f0a070") : UiStyle.Faint), ("Herausforderungen", $"{ch.Count(e => e.Done)} / {ch.Count}", null));
        ClearChildren(_list);
        foreach (var g in Shown.GroupBy(e => e.Group))
        {
            int gu = g.Count(e => e.Unread);
            _list.AddChild(UiStyle.Gap(0, 4));
            _list.AddChild(UiStyle.Head(g.Key + (gu > 0 ? $" · {gu} neu" : ""), 13, UiStyle.Dim));
            foreach (var e in g) _list.AddChild(EntryRow(e));
        }
        ShowEntry();
    }

    private Control EntryRow(JournalEntry e)
    {
        bool sel = e == _sel;
        var b = new Button { CustomMinimumSize = new Vector2(0, 38), FocusMode = FocusModeEnum.All };
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(sel ? UiStyle.AccentDark : UiStyle.SlotBg, sel ? UiStyle.Accent : UiStyle.Line, 1, 2, 0));
        b.AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.SlotBg.Lightened(0.08f), UiStyle.Accent, 1, 2, 0));
        b.AddThemeStyleboxOverride("pressed", UiStyle.Box(UiStyle.AccentDark, UiStyle.Accent, 1, 2, 0));
        b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Accent, 2, 2, 0));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 10; row.OffsetRight = -10;
        row.AddThemeConstantOverride("separation", 8);
        b.AddChild(row);
        if (e.Unread) row.AddChild(new ColorRect { Color = UiStyle.Accent, CustomMinimumSize = new Vector2(7, 7), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        if (e.Need > 0) row.AddChild(new ColorRect { Color = e.Done ? UiStyle.Good : new Color("566872"), CustomMinimumSize = new Vector2(7, 7), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        var t = UiStyle.Text(e.Title, 15, e.Done ? UiStyle.Faint : UiStyle.Ink, e.Unread ? UiStyle.BodyBold : UiStyle.Body);
        t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.VerticalAlignment = VerticalAlignment.Center;
        t.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; t.ClipText = true;
        row.AddChild(t);
        string tag = e.Tag.Length > 0 ? e.Tag : e.Need > 0 ? $"{Math.Min(e.Have, e.Need)} / {e.Need}" : "";
        if (tag.Length > 0) { var tl = UiStyle.Text(tag, 13, e.Done ? UiStyle.Good : UiStyle.Faint); tl.VerticalAlignment = VerticalAlignment.Center; row.AddChild(tl); }
        b.Pressed += () => { _sel = e; Refresh(); };
        return b;
    }

    private void ShowEntry()
    {
        ClearChildren(_desc);
        var e = _sel;
        if (e == null) { _desc.AddChild(UiStyle.Text("Noch keine Einträge.", 16, UiStyle.Faint)); return; }
        var list = _h.Entries.Where(x => x.Group == e.Group).ToList();
        _desc.AddChild(UiStyle.Head($"{e.Group} · {list.IndexOf(e) + 1} / {list.Count}", 14, UiStyle.Dim));
        var title = UiStyle.Head(e.Title, 34);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _desc.AddChild(title);
        var cols = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", 28);
        _desc.AddChild(cols);
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 10);
        cols.AddChild(left);
        foreach (var para in e.Text.Split("\n\n"))
        {
            var l = UiStyle.Text(para, 16, UiStyle.Dim);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.CustomMinimumSize = new Vector2(480, 0);
            left.AddChild(l);
        }
        if (e.Need > 0)
        {
            left.AddChild(UiStyle.Gap(0, 6));
            var pr = new HBoxContainer();
            var pl = UiStyle.Head("Fortschritt", 14, UiStyle.Dim); pl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            pr.AddChild(pl);
            pr.AddChild(UiStyle.Text(e.Done ? "erledigt" : $"{Math.Min(e.Have, e.Need)} / {e.Need}", 15, e.Done ? UiStyle.Good : UiStyle.Ink, UiStyle.BodyBold));
            left.AddChild(pr);
            left.AddChild(Bar((float)Math.Min(e.Have, e.Need) / e.Need, e.Done ? UiStyle.Good : UiStyle.Gold, 8));
        }
        if (e.Keys.Count > 0)
        {
            left.AddChild(UiStyle.Gap(0, 6));
            left.AddChild(UiStyle.Head("Passende Tasten", 14, UiStyle.Dim));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 6); flow.AddThemeConstantOverride("v_separation", 6);
            foreach (var (key, what) in e.Keys)
            {
                var p = new PanelContainer();
                p.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Button, UiStyle.ButtonBorder, 1, 2, 6));
                var h = new HBoxContainer();
                h.AddThemeConstantOverride("separation", 6);
                var k = new PanelContainer();
                k.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0, 0, 0, 0.3f), new Color("566872"), 1, 2, 3));
                k.AddChild(UiStyle.Text(key, 13, UiStyle.Ink, UiStyle.CondBold));
                h.AddChild(k);
                h.AddChild(UiStyle.Text(what, 13));
                p.AddChild(h);
                flow.AddChild(p);
            }
            left.AddChild(flow);
        }
        if (e.Picture != null)
        {
            var pv = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) };
            var frame = new PanelContainer { CustomMinimumSize = new Vector2(440, 300), ClipContents = true };
            frame.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.SlotBg, UiStyle.ButtonBorder, 1, 2, 0));
            frame.AddChild(new TextureRect { Texture = e.Picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered });
            pv.AddChild(frame);
            cols.AddChild(pv);
        }

        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 8);
        var prev = KeyBtn("Vorheriger", "Q", false, 150, 42); prev.Pressed += () => Step(-1);
        var next = KeyBtn("Nächster", "E", false, 150, 42); next.Pressed += () => Step(1);
        bar.AddChild(prev); bar.AddChild(next);
        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (e.MapPos is { } mp) { var m = KeyBtn("Auf der Karte", "M", false, 170, 42); m.Pressed += () => _h.ShowOnMap(mp); bar.AddChild(m); }
        var read = KeyBtn("Als gelesen", "Leer", false, 160, 42);
        read.Disabled = !e.Unread;
        read.Pressed += () => { _h.MarkRead(e); e.Unread = false; Refresh(); };
        bar.AddChild(read);
        var close = KeyBtn("Schließen", "Esc", false, 140, 42); close.Pressed += Close;
        bar.AddChild(close);
        _desc.AddChild(bar);
    }

    protected override (string key, string art) OpenSound => ("tagebuch_auf", null);
    protected override (string key, string art) CloseSound => ("tagebuch_zu", null);

    private void Step(int d)
    {
        UiSound.Play("seite");
        var all = Shown;
        if (all.Count == 0) return;
        int i = Math.Max(0, all.IndexOf(_sel));
        _sel = all[(i + d + all.Count) % all.Count];
        Refresh();
    }

    protected override bool OnKey(InputEventKey k)
    {
        switch (k.Keycode)
        {
            case Key.Q or Key.Up: Step(-1); return true;
            case Key.E or Key.Down: Step(1); return true;
            case Key.Space when _sel != null: _h.MarkRead(_sel); _sel.Unread = false; Refresh(); return true;
            case Key.M when _sel?.MapPos is { } p: _h.ShowOnMap(p); return true;
        }
        return false;
    }
}
