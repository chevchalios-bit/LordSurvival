using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Quests;

/// <summary>Ein Teilziel: Text, Zähler („0 / 2“), Zustand 0 offen · 1 erledigt · 2 später (noch nicht dran).</summary>
public sealed record QuestGoal(string Text, string Count = "", int State = 0);

/// <summary>Eine wählbare Belohnung (Master 09a: Belohnungswahl je Stufe). Erstes Item bestimmt das Bild.</summary>
public sealed record QuestRewardView(string Label, (string id, int n)[] Items);

/// <summary>Ansicht eines Auftrags. Das Spiel füllt sie aus QuestDef/QuestLog; das Fenster kennt keine Spielregeln.</summary>
public sealed class QuestView
{
    public int Id;
    public int Tier;                 // 1–6
    public string TierName = "";     // „leicht“ … „tödlich“ (QuestGen.TierNames)
    public string Kind = "";         // „Lieferung“, „Gebäude räumen“ …
    public string Title = "", Giver = "", Place = "", Text = "";
    public float Meters;             // Entfernung vom Spieler
    public string Dir = "";          // „NO“
    public string TimeLimit = "";    // „keins“ oder „noch 5 h“
    public string Enemies = "";      // „wenige“, „8 Befallene“
    public bool Vague;               // Suchauftrag: nur ungefähres Gebiet
    public bool Locked; public string LockText = "";
    public List<QuestGoal> Goals = new();
    public List<QuestRewardView> Rewards = new();
    public Vector2 Target;           // Weltposition (Karte)
    public Vector2 Start;            // Aushang / Händler
    public bool Ready;               // alle Ziele erfüllt, abgeben möglich
    public string Note = "";         // z. B. „Auftragsgut im Rucksack an der Todesstelle“
}

public interface IQuestHost
{
    /// <summary>„Aushang · Rodenbach“ oder „Aufträge · Kessler“.</summary>
    string BoardTitle { get; }
    /// <summary>Ruf bei der Siedlung / dem Händler, z. B. „geschätzt“ (leer = nicht anzeigen).</summary>
    string Reputation { get; }
    IReadOnlyList<QuestView> Offers { get; }
    IReadOnlyList<QuestView> Mine { get; }
    IReadOnlyList<QuestView> Finished { get; }
    int MaxActive { get; }
    /// <summary>Luftbild der Welt (AerialMap) und halbe Weltgröße in Metern; null = ohne Kartenausschnitt.</summary>
    Image Aerial { get; }
    float WorldHalf { get; }
    /// <summary>Annehmen, Aufgeben, Abgeben mit gewählter Belohnung. Rückgabe: Fehlermeldung oder null.</summary>
    string Accept(int id);
    string Abandon(int id);
    string TurnIn(int id, int reward);
    /// <summary>Karte öffnen und auf den Punkt stellen.</summary>
    void ShowOnMap(Vector2 pos);
    void Close();
}

/// <summary>
/// Aushang und Aufträge nach Tafel 6d (Lord 6.12. 11:50), Aufbau wie windowQuestList + windowQuestDescription im Vorbild:
/// links Reiter Aushang · Meine · Erledigt mit Liste (Stufe als farbiges Kästchen, Art, Entfernung), rechts die Beschreibung
/// mit Auftraggeber, Text, Zielen, Belohnungswahl, Luftbildausschnitt und Kennzahlen. Annehmen direkt hier (Master 09a).
/// </summary>
public partial class QuestWindow : UiWindow
{
    public static readonly Color[] TierColors = { new("8a8578"), new("8fd08a"), new("c9d06a"), new("d6a04a"), new("d0693a"), new("d04a4a"), new("a04ad0") };
    private enum Tab { Aushang, Meine, Erledigt }

    private readonly IQuestHost _h;
    private Tab _tab = Tab.Aushang;
    private QuestView _sel;
    private int _reward;
    private readonly Dictionary<Tab, Button> _tabs = new();
    private VBoxContainer _list, _desc;
    private Label _listHead;
    private ImageTexture _aerialTex;

    public QuestWindow(IQuestHost h) : base(h.Close)
    {
        _h = h;
        CloseKeys = new[] { Key.Tab };
        BuildFrame("ausruf", h.BoardTitle);
        if (h.Aerial != null) _aerialTex = ImageTexture.CreateFromImage(h.Aerial);
        Body.AddChild(BuildList());
        var p = UiStyle.PanelBox(20);
        p.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _desc = new VBoxContainer();
        _desc.AddThemeConstantOverride("separation", 8);
        p.AddChild(_desc);
        Body.AddChild(p);
    }

    public override void _Ready()
    {
        base._Ready();
        if (_h.Offers.Count == 0 && _h.Mine.Count > 0) _tab = Tab.Meine;
        Refresh();
    }

    /// <summary>Reiter wählen (0 Aushang, 1 Meine, 2 Erledigt), z. B. Taste für „Meine Aufträge“.</summary>
    public void ShowTab(int t) { _tab = (Tab)Math.Clamp(t, 0, 2); _sel = null; Refresh(); }

    private Control BuildList()
    {
        var p = UiStyle.PanelBox(12);
        p.CustomMinimumSize = new Vector2(440, 0);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 4);
        foreach (var (t, name) in new[] { (Tab.Aushang, "Aushang"), (Tab.Meine, "Meine"), (Tab.Erledigt, "Erledigt") })
        {
            var b = UiStyle.Btn(name, false, 15, true);
            b.CustomMinimumSize = new Vector2(110, 34);
            var tt = t;
            b.Pressed += () => { _tab = tt; _sel = null; Refresh(); };
            _tabs[t] = b;
            tabs.AddChild(b);
        }
        v.AddChild(tabs);
        _listHead = UiStyle.Head("", 13, UiStyle.Dim);
        v.AddChild(_listHead);
        var (sc, list) = Scroll(4);
        _list = list;
        v.AddChild(sc);
        return p;
    }

    private IReadOnlyList<QuestView> Current => _tab switch { Tab.Meine => _h.Mine, Tab.Erledigt => _h.Finished, _ => _h.Offers };

    private void Refresh()
    {
        SetChips(("Aktive Aufträge", $"{_h.Mine.Count} / {_h.MaxActive}", _h.Mine.Count >= _h.MaxActive ? UiStyle.Gold : UiStyle.Good));
        if (!string.IsNullOrEmpty(_h.Reputation)) AddHeadControl(Chip("Ruf", _h.Reputation));
        foreach (var (t, b) in _tabs)
        {
            var bg = t == _tab ? UiStyle.AccentButton : UiStyle.Button;
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(bg, t == _tab ? UiStyle.Accent : UiStyle.ButtonBorder, 1, 2, 6));
        }
        var cur = Current;
        _listHead.Text = (_tab switch { Tab.Meine => "Meine Aufträge", Tab.Erledigt => "Erledigt", _ => "Angebote" }).ToUpperInvariant() + $" · {cur.Count}";
        if (_sel == null || !cur.Contains(_sel)) { _sel = cur.FirstOrDefault(); _reward = 0; }
        ClearChildren(_list);
        if (cur.Count == 0)
        {
            var l = UiStyle.Text(_tab switch { Tab.Meine => "Kein Auftrag angenommen. Am Aushang einer Siedlung oder beim Händler gibt es welche.", Tab.Erledigt => "Noch nichts erledigt.", _ => "Hier hängt gerade nichts." }, 14, UiStyle.Faint);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _list.AddChild(l);
        }
        foreach (var q in cur) _list.AddChild(ListRow(q));
        ShowDesc();
    }

    private Control ListRow(QuestView q)
    {
        bool sel = q == _sel;
        var b = new Button { CustomMinimumSize = new Vector2(0, 58), FocusMode = FocusModeEnum.All };
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(sel ? UiStyle.AccentDark : UiStyle.SlotBg, sel ? UiStyle.Accent : UiStyle.Line, 1, 2, 0));
        b.AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.SlotBg.Lightened(0.08f), UiStyle.Accent, 1, 2, 0));
        b.AddThemeStyleboxOverride("pressed", UiStyle.Box(UiStyle.AccentDark, UiStyle.Accent, 1, 2, 0));
        b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Accent, 2, 2, 0));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 10; row.OffsetRight = -10;
        row.AddThemeConstantOverride("separation", 10);
        b.AddChild(row);
        row.AddChild(TierBox(q.Tier, 34));
        var tv = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        tv.AddThemeConstantOverride("separation", -1);
        var title = UiStyle.Text(q.Title, 15, q.Locked ? UiStyle.Faint : UiStyle.Ink, UiStyle.BodyBold);
        title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; title.ClipText = true;
        tv.AddChild(title);
        var sub = UiStyle.Text($"{q.Kind} · {q.Place}", 12, UiStyle.Faint);
        sub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; sub.ClipText = true;
        tv.AddChild(sub);
        row.AddChild(tv);
        Label tag;
        if (_tab == Tab.Meine) tag = UiStyle.Text(q.Ready ? "ABGEBEN" : "AKTIV", 12, q.Ready ? UiStyle.Gold : UiStyle.Good, UiStyle.CondBold);
        else if (_tab == Tab.Erledigt) tag = UiStyle.Text("erledigt", 12, UiStyle.Faint);
        else if (q.Locked) tag = UiStyle.Text("gesperrt", 12, UiStyle.Bad);
        else tag = UiStyle.Text(Km(q.Meters), 14, UiStyle.Dim);
        tag.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(tag);
        b.Pressed += () => { _sel = q; _reward = 0; Refresh(); };
        return b;
    }

    public static Control TierBox(int tier, float size)
    {
        var c = TierColors[Math.Clamp(tier, 0, 6)];
        var p = new PanelContainer { CustomMinimumSize = new Vector2(size * 0.85f, size), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0, 0, 0, 0.25f), c, 2, 2, 0));
        var l = UiStyle.Text(tier.ToString(), (int)(size * 0.6f), c, UiStyle.CondBold);
        l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center;
        p.AddChild(l);
        return p;
    }

    private static string Km(float m) => m < 950 ? $"{Math.Round(m / 10) * 10:0} m" : $"{UiStyle.Num(m / 1000f, "0.0")} km";

    private void ShowDesc()
    {
        ClearChildren(_desc);
        var q = _sel;
        if (q == null)
        {
            _desc.AddChild(UiStyle.Text("Auftrag in der Liste wählen.", 16, UiStyle.Faint));
            return;
        }
        var cols = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", 20);
        _desc.AddChild(cols);
        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 6);
        cols.AddChild(left);
        var tc = TierColors[Math.Clamp(q.Tier, 0, 6)];
        left.AddChild(UiStyle.Head($"Stufe {q.Tier} / 6 · {q.TierName} · {q.Kind}", 15, tc));
        var title = UiStyle.Head(q.Title, 34);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        left.AddChild(title);
        left.AddChild(UiStyle.Text($"Auftraggeber: {q.Giver}", 14, UiStyle.Faint));
        var text = UiStyle.Text(q.Text, 16, UiStyle.Dim);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.CustomMinimumSize = new Vector2(560, 0);
        left.AddChild(UiStyle.Gap(0, 4));
        left.AddChild(text);
        if (q.Locked) left.AddChild(UiStyle.Text(q.LockText, 15, UiStyle.Bad, UiStyle.BodyBold));
        if (!string.IsNullOrEmpty(q.Note)) { var n = UiStyle.Text(q.Note, 14, UiStyle.Gold); n.AutowrapMode = TextServer.AutowrapMode.WordSmart; left.AddChild(n); }

        left.AddChild(UiStyle.Gap(0, 6));
        left.AddChild(UiStyle.Head("Ziele", 15, UiStyle.Dim));
        foreach (var g in q.Goals) left.AddChild(GoalRow(g));

        if (q.Rewards.Count > 0)
        {
            left.AddChild(UiStyle.Gap(0, 8));
            bool choose = _tab == Tab.Meine && q.Ready;
            left.AddChild(UiStyle.Head(q.Rewards.Count > 1 ? (choose ? "Belohnung wählen" : "Belohnung · eine zur Wahl") : "Belohnung", 15, UiStyle.Dim));
            var rr = new HBoxContainer();
            rr.AddThemeConstantOverride("separation", 8);
            for (int k = 0; k < q.Rewards.Count; k++) rr.AddChild(RewardCard(q.Rewards[k], k, choose || _tab == Tab.Aushang));
            left.AddChild(rr);
        }

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(400, 0) };
        right.AddThemeConstantOverride("separation", 0);
        cols.AddChild(right);
        right.AddChild(MiniMap(q));
        right.AddChild(UiStyle.Gap(0, 10));
        right.AddChild(Row("Entfernung", q.Vague ? $"ungefähr {Km(q.Meters)} {q.Dir}" : $"{Km(q.Meters)} {q.Dir}", null, "pfeil", 34));
        right.AddChild(Row("Zeitlimit", string.IsNullOrEmpty(q.TimeLimit) ? "keins" : q.TimeLimit, string.IsNullOrEmpty(q.TimeLimit) ? null : UiStyle.Gold, "uhr", 34));
        if (!string.IsNullOrEmpty(q.Enemies)) right.AddChild(Row("Erwartete Gegner", q.Enemies, null, "zombie", 34));
        right.AddChild(Row("Ort", q.Place, null, "karte", 34));
        right.AddChild(Row("Koop", "Gruppe teilt den Auftrag", UiStyle.Faint, "gruppe", 34));

        _desc.AddChild(BottomBar(q));
    }

    private Control GoalRow(QuestGoal g)
    {
        var c = g.State == 1 ? UiStyle.Good : g.State == 2 ? new Color("566872") : new Color("e07a6a");
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 33) };
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new ColorRect { Color = c, CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var t = UiStyle.Text(g.Text, 15, g.State == 2 ? UiStyle.Faint : UiStyle.Ink); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(t);
        var n = UiStyle.Text(g.State == 1 && string.IsNullOrEmpty(g.Count) ? "✓" : g.Count, 15, g.State == 1 ? UiStyle.Good : UiStyle.Ink, UiStyle.BodyBold); n.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(n);
        v.AddChild(row);
        v.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1) });
        return v;
    }

    private Control RewardCard(QuestRewardView r, int k, bool selectable)
    {
        var v = new VBoxContainer { CustomMinimumSize = new Vector2(96, 0) };
        v.AddThemeConstantOverride("separation", 3);
        var main = r.Items.FirstOrDefault(x => x.id != "marken");
        var s = new Slot(84) { CanDrag = false, Selected = selectable && k == _reward };
        if (main.id != null) s.Set(main.id, main.n); else s.Set("marken", r.Items.FirstOrDefault().n);
        s.TooltipText = string.Join("\n", r.Items.Select(x => $"{x.n} × {UiItems.Name(x.id)}"));
        if (selectable) s.Clicked = (_, _, _) => { _reward = k; ShowDesc(); };
        var row = new CenterContainer();
        row.AddChild(s);
        v.AddChild(row);
        var l = UiStyle.Text(r.Label, 13, UiStyle.Ink, UiStyle.BodyBold);
        l.HorizontalAlignment = HorizontalAlignment.Center; l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(96, 0);
        v.AddChild(l);
        int marks = r.Items.Where(x => x.id == "marken").Sum(x => x.n);
        if (marks > 0 && main.id != null) { var m = UiStyle.Text($"+ {marks} Marken", 12, UiStyle.Gold); m.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(m); }
        return v;
    }

    /// <summary>Luftbildausschnitt um Start und Ziel (Suchaufträge: Kreis statt Punkt).</summary>
    private Control MiniMap(QuestView q)
    {
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(400, 300), ClipContents = true };
        frame.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("2a3322"), UiStyle.ButtonBorder, 1, 2, 0));
        if (_aerialTex == null || _h.WorldHalf <= 0)
        {
            var l = UiStyle.Text($"Ziel {Km(q.Meters)} {q.Dir}", 16, UiStyle.Dim);
            l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center;
            frame.AddChild(l);
            return frame;
        }
        var mid = q.Start == Vector2.Zero ? q.Target : (q.Start + q.Target) / 2;
        float span = Math.Max(500f, Math.Max(Math.Abs(q.Target.X - q.Start.X) * 1.5f, Math.Abs(q.Target.Y - q.Start.Y) * 2f) + 200);
        float ppm = _aerialTex.GetWidth() / (_h.WorldHalf * 2);
        var reg = new Rect2((mid.X - span / 2 + _h.WorldHalf) * ppm, (mid.Y - span * 0.375f + _h.WorldHalf) * ppm, span * ppm, span * 0.75f * ppm);
        var atlas = new AtlasTexture { Atlas = _aerialTex, Region = reg };
        var tr = new TextureRect { Texture = atlas, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        frame.AddChild(tr);
        var over = new MapMarks(q, mid, span) { MouseFilter = MouseFilterEnum.Ignore };
        frame.AddChild(over);
        return frame;
    }

    private sealed partial class MapMarks : Control
    {
        private readonly QuestView _q; private readonly Vector2 _mid; private readonly float _span;
        public MapMarks(QuestView q, Vector2 mid, float span) { _q = q; _mid = mid; _span = span; }
        private Vector2 P(Vector2 w) => new((w.X - _mid.X) / _span * 400 + 200, (w.Y - _mid.Y) / (_span * 0.75f) * 300 + 150);
        public override void _Draw()
        {
            var f = UiStyle.Body;
            var t = P(_q.Target);
            if (_q.Vague) { DrawCircle(t, 46, new Color(0.88f, 0.55f, 0.36f, 0.18f)); DrawArc(t, 46, 0, Mathf.Tau, 48, UiStyle.Accent, 2); }
            else { DrawRect(new Rect2(t - new Vector2(14, 11), new Vector2(28, 22)), UiStyle.Accent, false, 2); DrawCircle(t, 3, UiStyle.Accent); }
            DrawString(f, t + new Vector2(18, -12), _q.Vague ? "Suchgebiet" : _q.Place, HorizontalAlignment.Left, 200, 13, new Color("f0a070"));
            if (_q.Start != Vector2.Zero)
            {
                var s = P(_q.Start);
                DrawDashedLine(s, t, new Color(1, 1, 1, 0.5f), 1.5f, 6);
                DrawCircle(s, 6, new Color("e3c56a"));
                DrawString(f, s + new Vector2(10, 18), "Aushang", HorizontalAlignment.Left, 120, 13, UiStyle.Ink);
            }
            DrawString(f, new Vector2(8, 292), $"Luftbild · {Math.Round(_span / 100) * 100:0} m breit", HorizontalAlignment.Left, 300, 12, new Color(1, 1, 1, 0.8f));
        }
    }

    private Control BottomBar(QuestView q)
    {
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 8);
        if (_tab == Tab.Aushang)
        {
            bool full = _h.Mine.Count >= _h.MaxActive;
            var acc = KeyBtn("Annehmen", "↵", true, 170, 42);
            acc.Disabled = q.Locked || full;
            acc.TooltipText = q.Locked ? q.LockText : full ? "Erst den laufenden Auftrag erledigen oder aufgeben" : "";
            acc.Pressed += () => Do(_h.Accept(q.Id), Tab.Meine);
            bar.AddChild(acc);
            if (full) { var l = UiStyle.Text("Du hast schon einen Auftrag.", 14, UiStyle.Gold); l.VerticalAlignment = VerticalAlignment.Center; bar.AddChild(l); }
        }
        else if (_tab == Tab.Meine)
        {
            var turn = KeyBtn("Abgeben", "↵", true, 160, 42);
            turn.Disabled = !q.Ready;
            turn.TooltipText = q.Ready ? "Mit der gewählten Belohnung abgeben" : "Erst alle Ziele erfüllen, dann zurück zum Auftraggeber";
            turn.Pressed += () => Do(_h.TurnIn(q.Id, _reward), Tab.Erledigt);
            bar.AddChild(turn);
            var ab = KeyBtn("Aufgeben", "Entf", false, 150, 42);
            ab.TooltipText = "Gilt als gescheitert";
            ab.Pressed += () => Do(_h.Abandon(q.Id), Tab.Aushang);
            bar.AddChild(ab);
        }
        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var map = KeyBtn("Auf der Karte", "M", false, 170, 42);
        map.Pressed += () => _h.ShowOnMap(q.Target);
        bar.AddChild(map);
        var close = KeyBtn("Schließen", "Esc", false, 140, 42);
        close.Pressed += Close;
        bar.AddChild(close);
        return bar;
    }

    protected override (string key, string art) OpenSound => ("tagebuch_auf", null);
    protected override (string key, string art) CloseSound => ("tagebuch_zu", null);

    private void Do(string err, Tab next)
    {
        if (err != null) { UiSound.Play("fehler"); ShowError(err); return; }
        if (next == Tab.Meine) UiSound.Play("auftrag_annehmen"); else if (next == Tab.Erledigt) UiSound.Play("auftrag_fertig");
        _tab = next; _sel = null;
        Refresh();
    }

    private void ShowError(string err)
    {
        var l = UiStyle.Text(err, 15, UiStyle.Bad, UiStyle.BodyBold);
        _desc.AddChild(l);
    }

    protected override bool OnKey(InputEventKey k)
    {
        if (_sel == null) return false;
        switch (k.Keycode)
        {
            case Key.Enter or Key.KpEnter when GetViewport().GuiGetFocusOwner() is not Button:
                if (_tab == Tab.Aushang && !_sel.Locked && _h.Mine.Count < _h.MaxActive) Do(_h.Accept(_sel.Id), Tab.Meine);
                else if (_tab == Tab.Meine && _sel.Ready) Do(_h.TurnIn(_sel.Id, _reward), Tab.Erledigt);
                return true;
            case Key.Delete when _tab == Tab.Meine: Do(_h.Abandon(_sel.Id), Tab.Aushang); return true;
            case Key.M: _h.ShowOnMap(_sel.Target); return true;
            case Key.Left when _sel.Rewards.Count > 1: _reward = (_reward + _sel.Rewards.Count - 1) % _sel.Rewards.Count; ShowDesc(); return true;
            case Key.Right when _sel.Rewards.Count > 1: _reward = (_reward + 1) % _sel.Rewards.Count; ShowDesc(); return true;
        }
        return false;
    }
}
