using System.Collections.Generic;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Gemeinsames Aussehen der Fenster nach Master v18, 12a (Aufbau wie Undead Legacy, Aussehen eigen):
/// kühle schiefergraue Tafeln wie im Vorbild, Auswahl türkis, Barlow / Barlow Condensed (SIL OFL, assets/ui/fonts/OFL.txt).
/// Gegenstände als gerenderte Bilder (assets/ui/items, Bildstudio UI/Icons/ItemStudio), Strichsymbole nur für Reiter und Knöpfe.
/// </summary>
public static class UiStyle
{
    // Farben nach dem Vorbild (UL-Aufbau, 12a): kühle schiefergraue Tafeln, helle Schrift, Auswahl türkis, Warnung orange.
    public static readonly Color Ink = new("eef2f4");
    public static readonly Color Bright = new("ffffff");
    public static readonly Color Dim = new("b4c1c9");
    public static readonly Color Faint = new("8a9ba6");
    public static readonly Color Panel = new(0.125f, 0.165f, 0.192f, 0.94f);
    public static readonly Color PanelHead = new(0.16f, 0.21f, 0.24f, 0.97f);
    public static readonly Color PanelBorder = new("435866");
    public static readonly Color SlotBg = new("27333b");
    public static readonly Color SlotBorder = new("78909d");   // Bild-QS 17.12.: Slotrand mind. 3:1 zur Fläche
    public static readonly Color Well = new("1b252c");
    public static readonly Color Button = new("2e3c45");
    public static readonly Color ButtonBorder = new("51666f");
    public static readonly Color Accent = new("6cc9dc");
    public static readonly Color AccentDark = new("2b4652");
    public static readonly Color AccentButton = new("2d7486");
    public static readonly Color Warn = new("e07a2e");
    public static readonly Color Good = new("74d37c");
    public static readonly Color GoodBg = new("1e3a2c");
    public static readonly Color Bad = new("ff7d5e");
    public static readonly Color BadBg = new("4a2424");
    public static readonly Color Gold = new("ecc75a");
    public static readonly Color Line = new("364650");

    /// <summary>Qualität 1–6 wie im Vorbild als Flächenfarbe des Fachs mit Balken unten: grau, braun, gelb, grün, blau, lila.</summary>
    public static readonly Color[] QualityFg = { new("8d969c"), new("8d969c"), new("a8703c"), new("d2ad2c"), new("3fbd4c"), new("3083e0"), new("b257dc") };
    public static readonly Color[] QualityBg = { SlotBg, Mix(1), Mix(2), Mix(3), Mix(4), Mix(5), Mix(6) };
    private static Color Mix(int q) => new Color("27333b").Lerp(QualityFg[q], 0.34f);

    private static Font _body, _bodyBold, _cond, _condBold;
    // Barlow Regular: „j“ und „(“ ragen links weit in das Leerzeichen, bei 14–15 px wirkt es dann verschluckt
    // („150(Leistungsgrenze)“, Bild-QS P2 8.12.) → Leerzeichen 1 px breiter.
    public static Font Body => _body ??= new FontVariation { BaseFont = LoadFont("Barlow-Regular.ttf"), SpacingSpace = 1 };
    public static Font BodyBold => _bodyBold ??= LoadFont("Barlow-SemiBold.ttf");
    public static Font Cond => _cond ??= LoadFont("BarlowCondensed-SemiBold.ttf");
    public static Font CondBold => _condBold ??= LoadFont("BarlowCondensed-Bold.ttf");

    private static Font LoadFont(string file)
    {
        string path = "res://assets/ui/fonts/" + file;
        if (ResourceLoader.Exists(path)) { var f = GD.Load<Font>(path); if (f != null) return f; }
        var ff = new FontFile();
        if (FileAccess.FileExists(path) && ff.LoadDynamicFont(path) == Error.Ok) return ff;
        return ThemeDB.FallbackFont;
    }

    private static readonly Dictionary<string, Texture2D> _icons = new();
    /// <summary>Strichsymbol 128 px (assets/ui/icons), weiß auf transparent; Farbe über Modulate.</summary>
    public static Texture2D Icon(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (_icons.TryGetValue(key, out var t)) return t;
        string path = $"res://assets/ui/icons/{key}.png";
        Texture2D tex = null;
        if (ResourceLoader.Exists(path)) tex = GD.Load<Texture2D>(path);
        if (tex == null && FileAccess.FileExists(path))
        {
            var img = Image.LoadFromFile(path);
            if (img != null && !img.IsEmpty()) tex = ImageTexture.CreateFromImage(img);
        }
        _icons[key] = tex;
        return tex;
    }

    private static readonly Dictionary<string, Texture2D> _pics = new();
    /// <summary>Gerendertes Gegenstandsbild (assets/ui/items/&lt;id&gt;.png) oder null, dann gilt das Strichsymbol.</summary>
    public static Texture2D ItemPic(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (_pics.TryGetValue(id, out var t)) return t;
        string path = $"res://assets/ui/items/{id}.png";
        Texture2D tex = null;
        if (ResourceLoader.Exists(path)) tex = GD.Load<Texture2D>(path);
        if (tex == null && FileAccess.FileExists(path))
        {
            var img = Image.LoadFromFile(path);
            if (img != null && !img.IsEmpty()) { img.GenerateMipmaps(); tex = ImageTexture.CreateFromImage(img); }
        }
        _pics[id] = tex;
        return tex;
    }

    /// <summary>Vorschaubild einer Blockform (assets/ui/formen/&lt;Key&gt;.webp, neutral in Beton gerendert) oder null.</summary>
    public static Texture2D FormPic(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        string id = "form:" + key;
        if (_pics.TryGetValue(id, out var t)) return t;
        string path = $"res://assets/ui/formen/{key}.webp";
        Texture2D tex = null;
        if (ResourceLoader.Exists(path)) tex = GD.Load<Texture2D>(path);
        if (tex == null && FileAccess.FileExists(path))
        {
            var img = Image.LoadFromFile(path);
            if (img != null && !img.IsEmpty()) { img.GenerateMipmaps(); tex = ImageTexture.CreateFromImage(img); }
        }
        _pics[id] = tex;
        return tex;
    }

    private static Texture2D _hatch;
    /// <summary>Feine Schrägstreifen der Fächer (wie im Vorbild), 32 px, gekachelt.</summary>
    public static Texture2D Hatch
    {
        get
        {
            if (_hatch != null) return _hatch;
            var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                img.SetPixel(x, y, (x + y) % 8 < 2 ? new Color(1, 1, 1, 0.035f) : new Color(0, 0, 0, 0));
            return _hatch = ImageTexture.CreateFromImage(img);
        }
    }

    private static GradientTexture2D _glow;
    /// <summary>Weicher Lichtfleck (Mitte hell, Rand transparent) für Fächer mit Qualitätsfarbe; wird nur getönt, nie neu gebaut.</summary>
    public static Texture2D Glow => _glow ??= new GradientTexture2D
    {
        Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.55f), FillTo = new Vector2(1f, 0.55f), Width = 64, Height = 64,
        Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0f) }, Offsets = new[] { 0f, 1f } },
    };

    /// <summary>Kopfleiste der Fenster: dunkle Schiefertafel mit türkisem Strich unten.</summary>
    public static StyleBoxFlat HeadBox()
    {
        var sb = Box(PanelHead, PanelBorder, 1, 2, 8);
        sb.BorderWidthBottom = 3; sb.BorderColor = Accent;
        return sb;
    }

    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 1, int radius = 3, int pad = 0)
    {
        var sb = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        sb.SetBorderWidthAll(borderWidth);
        sb.SetCornerRadiusAll(radius);
        sb.SetContentMarginAll(pad);
        return sb;
    }

    public static PanelContainer PanelBox(int pad = 12)
    {
        var p = new PanelContainer();
        var sb = Box(Panel, PanelBorder, 1, 2, pad);
        sb.BorderWidthTop = 2;
        sb.BorderColor = new Color("4f6775");
        p.AddThemeStyleboxOverride("panel", sb);
        return p;
    }

    public static Label Text(string text, int size = 15, Color? color = null, Font font = null)
    {
        var l = new Label { Text = text ?? "" };
        l.AddThemeFontOverride("font", font ?? Body);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color ?? Ink);
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        return l;
    }

    /// <summary>Überschrift in Versalien (Barlow Condensed).</summary>
    public static Label Head(string text, int size = 18, Color? color = null) => Text((text ?? "").ToUpperInvariant(), size, color, Cond);

    public static Button Btn(string text, bool primary = false, int size = 15, bool cond = false)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontOverride("font", cond ? Cond : BodyBold);
        b.AddThemeFontSizeOverride("font_size", size);
        var bg = primary ? AccentButton : Button;
        var br = primary ? Accent : ButtonBorder;
        b.AddThemeStyleboxOverride("normal", Box(bg, br, 1, 2, 6));
        b.AddThemeStyleboxOverride("hover", Box(bg.Lightened(0.12f), Accent, 1, 2, 6));
        b.AddThemeStyleboxOverride("pressed", Box(bg.Darkened(0.2f), Accent, 1, 2, 6));
        b.AddThemeStyleboxOverride("focus", Box(new Color(0, 0, 0, 0), Accent, 2, 2, 6));
        b.AddThemeStyleboxOverride("disabled", Box(Button.Darkened(0.3f), ButtonBorder.Darkened(0.3f), 1, 2, 6));
        b.AddThemeColorOverride("font_color", primary ? Bright : Ink);
        b.AddThemeColorOverride("font_hover_color", Bright);
        b.AddThemeColorOverride("font_disabled_color", Faint.Darkened(0.3f));
        return b;
    }

    /// <summary>Quadratischer Symbolknopf wie die Reiter im Vorbild: weißes Symbol, aktiv heller mit Strich unten.</summary>
    public static Button IconBtn(string icon, string tip, int size = 44, bool active = false)
    {
        var b = new Button { TooltipText = tip, CustomMinimumSize = new Vector2(size, size), Icon = Icon(icon), ExpandIcon = true, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeConstantOverride("icon_max_width", (int)(size * 0.64f));
        b.IconAlignment = HorizontalAlignment.Center;
        SetActive(b, active);
        return b;
    }

    // Knopfzustand je Knopf merken: SetActive legt sonst bei jedem Aufruf 5 neue StyleBoxen an und löst Theme-Neuberechnung aus
    // (Rucksackfenster: 3–5 ms für die Kategorie-Knöpfe beim Öffnen, Leistungsprüfer 8.12.)
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, object> _activeOn = new(), _activeOff = new();
    public static void SetActive(Button b, bool active)
    {
        var mine = active ? _activeOn : _activeOff;
        if (mine.TryGetValue(b, out _)) return;   // schon in diesem Zustand
        (active ? _activeOff : _activeOn).Remove(b);
        mine.AddOrUpdate(b, null);
        SetActiveCore(b, active);
    }
    /// <summary>
    /// Gemerkten Knopfzustand vergessen (Code-QS P3 8.12.): nötig, wenn Code an einem Tab-Knopf eigene StyleBoxen setzt;
    /// der nächste SetActive-Aufruf setzt die Stile dann wieder vollständig.
    /// </summary>
    public static void ResetActive(Button b) { _activeOn.Remove(b); _activeOff.Remove(b); }

    private static void SetActiveCore(Button b, bool active)
    {
        StyleBoxFlat Tab(Color bg, Color line, int lw)
        {
            var sb = Box(bg, line, 0, 2, 4);
            sb.BorderWidthBottom = lw;
            return sb;
        }
        var bg = active ? new Color("4d5f69") : Well;
        b.AddThemeStyleboxOverride("normal", Tab(bg, Bright, active ? 3 : 0));
        b.AddThemeStyleboxOverride("hover", Tab(bg.Lightened(0.1f), Accent, 3));
        b.AddThemeStyleboxOverride("pressed", Tab(new Color("4d5f69"), Bright, 3));
        b.AddThemeStyleboxOverride("focus", Box(new Color(0, 0, 0, 0), Accent, 2, 2, 4));
        b.AddThemeStyleboxOverride("disabled", Tab(Well, Well, 0));
        b.AddThemeColorOverride("icon_normal_color", active ? Bright : new Color("dfe6ea"));
        b.AddThemeColorOverride("icon_hover_color", Bright);
        b.AddThemeColorOverride("icon_pressed_color", Bright);
        b.AddThemeColorOverride("icon_disabled_color", new Color(0.55f, 0.62f, 0.66f, 0.45f));
    }

    public static Control Gap(float w, float h) => new Control { CustomMinimumSize = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };

    public static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    public static string Num(float v, string fmt = "0.00") => v.ToString(fmt, De);
    public static string Kg(float kg) => kg.ToString(kg < 10 ? "0.0#" : "0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " kg";
    public static string Min(float m) => m >= 60 ? $"{(int)(m / 60)} h {(int)(m % 60):00} min" : $"{m:0} min";
}
