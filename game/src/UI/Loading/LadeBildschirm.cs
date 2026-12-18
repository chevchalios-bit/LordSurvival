using System;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Loading;

/// <summary>
/// Ladebildschirm im Entwurfsmaß 1920 × 1080 (Lord 18.12.): Kreiskarte Rabenmark als Hintergrund, Titel, Aktenstempel,
/// Lore-Kasten, Tippkasten, Schritttext und Ladebalken mit Prozentzahl. Der Fortschritt läuft als Marker auf der B47.
/// Das Spiel setzt nur SetzeFortschritt(0..1); die Verdrahtung macht der Spiel-Thread (Main.cs).
/// Aufbau einmalig, danach keine Zuweisungen je Bild (nur Marker, Balken, Texte bei Änderung).
/// </summary>
public partial class LadeBildschirm : Control
{
    private const float W = 1920, H = 1080, Rand = 96;
    private readonly LadeDaten _d;
    private readonly Random _rng;
    private readonly Control _root = new() { Size = new Vector2(W, H), MouseFilter = MouseFilterEnum.Ignore };
    private Label _schritt, _prozent, _tipp, _tippKopf, _zaehler, _lore, _quelle;
    private ColorRect _fuellung;
    private Control _balken, _route;
    private float _ziel, _anzeige;
    private int _tippIdx = -1, _loreIdx = -1;
    private double _tippZeit;
    private string _letzterSchritt = "", _letztesProzent = "";

    public LadeBildschirm() : this(LadeDaten.Current, new Random()) { }

    public LadeBildschirm(LadeDaten daten, Random rng)
    {
        _d = daten; _rng = rng;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(new ColorRect { Color = new Color("141c21"), AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(_root);
        Resized += Fit;
    }

    public override void _Ready()
    {
        Build();
        NaechsterTipp();
        NaechsteLore();
        Fit();
    }

    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / W, vp.Y / H);
        _root.Scale = new Vector2(s, s);
        _root.Position = (vp - new Vector2(W, H) * s) / 2;
    }

    /// <summary>Fortschritt 0..1 setzen; die Anzeige gleitet weich hinterher und geht nie zurück.</summary>
    public void SetzeFortschritt(float f) => _ziel = Math.Max(_ziel, Mathf.Clamp(f, 0f, 1f));

    public float Anzeige => _anzeige;

    private void Build()
    {
        var k = _d.KarteDaten;
        if (!string.IsNullOrEmpty(k.Bild) && ResourceLoader.Exists(k.Bild))
            _root.AddChild(new TextureRect { Texture = GD.Load<Texture2D>(k.Bild), Size = new Vector2(W, H), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore });

        _route = new Control { Size = new Vector2(W, H), MouseFilter = MouseFilterEnum.Ignore };
        _route.Draw += ZeichneRoute;
        _root.AddChild(_route);

        foreach (var o in k.Orte)
        {
            var l = UiStyle.Text(o.Name.ToUpperInvariant(), 26, o.Gross ? UiStyle.Bright : UiStyle.Dim, UiStyle.CondBold);
            l.Position = new Vector2(o.X + 18, o.Y - 24);
            _root.AddChild(l);
            if (o.Gross)
            {
                var s = UiStyle.Text("KREISSTADT", 18, UiStyle.Accent, UiStyle.Cond);
                s.Position = new Vector2(o.X + 18, o.Y + 4);
                _root.AddChild(s);
            }
        }
        foreach (var s in k.Strassen)
        {
            var p = new PanelContainer { Position = new Vector2(s.X, s.Y), RotationDegrees = s.Grad, MouseFilter = MouseFilterEnum.Ignore };
            var sb = UiStyle.Box(UiStyle.Faint, UiStyle.Faint, 0, 2, 0);
            sb.ContentMarginLeft = 8; sb.ContentMarginRight = 8;
            p.AddThemeStyleboxOverride("panel", sb);
            p.AddChild(UiStyle.Text(s.Name, 20, new Color("141c21"), UiStyle.CondBold));
            _root.AddChild(p);
        }

        var t = UiStyle.Text("LORDSURVIVAL", 72, UiStyle.Bright, UiStyle.CondBold);
        t.Position = new Vector2(Rand, 64);
        _root.AddChild(t);
        var u = UiStyle.Text("LANDKREIS RABENMARK", 28, UiStyle.Accent, UiStyle.Cond);
        u.Position = new Vector2(Rand, 148);
        _root.AddChild(u);
        if (!string.IsNullOrEmpty(_d.Stempel))
        {
            var st = new PanelContainer { Position = new Vector2(Rand, 200), RotationDegrees = -3, MouseFilter = MouseFilterEnum.Ignore };
            var sb = UiStyle.Box(new Color(0.08f, 0.11f, 0.13f, 0.6f), UiStyle.Warn, 3, 2, 0);
            sb.ContentMarginLeft = 14; sb.ContentMarginRight = 14; sb.ContentMarginTop = 4; sb.ContentMarginBottom = 4;
            st.AddThemeStyleboxOverride("panel", sb);
            st.AddChild(UiStyle.Text(_d.Stempel.ToUpperInvariant(), 22, UiStyle.Warn, UiStyle.CondBold));
            _root.AddChild(st);
        }

        // Lore-Kasten rechts oben (480 breit)
        var lore = UiStyle.PanelBox(24);
        lore.Position = new Vector2(W - Rand - 480, 80); lore.Size = new Vector2(480, 0);
        var lv = new VBoxContainer();
        lv.AddThemeConstantOverride("separation", 12);
        lore.AddChild(lv);
        lv.AddChild(UiStyle.Head("Aus den Akten", 20, UiStyle.Accent));
        _lore = UiStyle.Text("", 26, UiStyle.Ink);
        _lore.AutowrapMode = TextServer.AutowrapMode.WordSmart; _lore.CustomMinimumSize = new Vector2(430, 0);
        lv.AddChild(_lore);
        _quelle = UiStyle.Text("", 20, UiStyle.Faint, UiStyle.Cond);
        lv.AddChild(_quelle);
        _root.AddChild(lore);

        // Tippkasten unten
        var tip = UiStyle.PanelBox(24);
        tip.Position = new Vector2(Rand, H - 200 - 130); tip.Size = new Vector2(W - 2 * Rand, 130);
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", 8);
        tip.AddChild(tv);
        _tippKopf = UiStyle.Head("Überlebenstipp", 20, UiStyle.Accent);
        tv.AddChild(_tippKopf);
        _tipp = UiStyle.Text("", 32, UiStyle.Ink);
        _tipp.AutowrapMode = TextServer.AutowrapMode.WordSmart; _tipp.CustomMinimumSize = new Vector2(1500, 0);
        tv.AddChild(_tipp);
        _root.AddChild(tip);
        _zaehler = UiStyle.Text("", 20, UiStyle.Faint, UiStyle.Cond);
        _zaehler.Position = new Vector2(W - Rand - 120, H - 200 - 56);
        _root.AddChild(_zaehler);

        _schritt = UiStyle.Text("", 26, UiStyle.Dim, UiStyle.Cond);
        _schritt.Position = new Vector2(Rand, H - 128 - 36);
        _root.AddChild(_schritt);
        var hinweis = UiStyle.Text("LEERTASTE  ·  NÄCHSTER TIPP", 20, UiStyle.Faint, UiStyle.Cond);
        hinweis.Position = new Vector2(W - Rand - 300, H - 128 - 30);
        _root.AddChild(hinweis);

        // Balken 32 hoch, Prozentzahl mittig
        _balken = new Control { Position = new Vector2(Rand, H - 80 - 32), Size = new Vector2(W - 2 * Rand, 32), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        var rahmen = new Panel { Size = _balken.Size, MouseFilter = MouseFilterEnum.Ignore };
        rahmen.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.PanelBorder, 1, 2, 0));
        _balken.AddChild(rahmen);
        _fuellung = new ColorRect { Color = UiStyle.AccentButton, Size = new Vector2(0, 32), MouseFilter = MouseFilterEnum.Ignore };
        _balken.AddChild(_fuellung);
        _prozent = UiStyle.Text("0 %", 22, UiStyle.Bright, UiStyle.CondBold);
        _prozent.HorizontalAlignment = HorizontalAlignment.Center; _prozent.VerticalAlignment = VerticalAlignment.Center;
        _prozent.Size = _balken.Size;
        _balken.AddChild(_prozent);
        _root.AddChild(_balken);
    }

    public override void _Process(double delta)
    {
        // weich nachziehen, nie zurück
        _anzeige = Mathf.MoveToward(_anzeige, _ziel, (float)delta * Math.Max(0.25f, (_ziel - _anzeige) * 4f));
        _fuellung.Size = new Vector2(_balken.Size.X * _anzeige, 32);
        string p = $"{(int)Math.Round(_anzeige * 100)} %";
        if (p != _letztesProzent) { _letztesProzent = p; _prozent.Text = p; _route.QueueRedraw(); }
        string s = _d.SchrittText(_anzeige);
        if (s != _letzterSchritt) { _letzterSchritt = s; _schritt.Text = s; }

        _tippZeit += delta;
        if (_tippZeit >= _d.TippSekunden) NaechsterTipp();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }) { NaechsterTipp(); AcceptEvent(); }
    }

    public void NaechsterTipp()
    {
        if (_d.Tipps.Count == 0) return;
        _tippIdx = LadeDaten.Naechster(_d.Tipps.Count, _tippIdx, _rng);
        var t = _d.Tipps[_tippIdx];
        _tipp.Text = t.Text;
        _tippKopf.Text = (t.Kategorie == "Überleben" ? "Überlebenstipp" : "Tipp: " + t.Kategorie).ToUpperInvariant();
        _zaehler.Text = $"{_tippIdx + 1} / {_d.Tipps.Count}";
        _tippZeit = 0;
    }

    public void NaechsteLore()
    {
        if (_d.Lore.Count == 0) return;
        _loreIdx = LadeDaten.Naechster(_d.Lore.Count, _loreIdx, _rng);
        var l = _d.Lore[_loreIdx];
        _lore.Text = "„" + l.Text + "“";
        _quelle.Text = l.Quelle;
    }

    private void ZeichneRoute()
    {
        var r = _d.KarteDaten.Route;
        if (r.Count < 2) return;
        float ziel = _anzeige * (r.Count - 1);
        int n = (int)ziel;
        var pts = new System.Collections.Generic.List<Vector2>(n + 2);
        for (int i = 0; i <= n && i < r.Count; i++) pts.Add(new Vector2(r[i][0], r[i][1]));
        if (n + 1 < r.Count)
            pts.Add(new Vector2(r[n][0], r[n][1]).Lerp(new Vector2(r[n + 1][0], r[n + 1][1]), ziel - n));
        if (pts.Count < 2) return;
        var arr = pts.ToArray();
        _route.DrawPolyline(arr, UiStyle.AccentButton, 5f, true);
        _route.DrawPolyline(arr, UiStyle.Accent, 1.6f, true);
        var m = arr[^1];
        _route.DrawCircle(m, 20, new Color(UiStyle.Accent, 0.18f));
        _route.DrawCircle(m, 11, new Color("141c21"));
        _route.DrawCircle(m, 8, UiStyle.Accent);
    }
}
