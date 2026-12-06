using System.Collections.Generic;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Gemeinsames Aussehen der Fenster nach Master v18, 12a (Aufbau wie Undead Legacy, Aussehen eigen):
/// dunkle warme Tafeln, Rost als Akzent, Barlow / Barlow Condensed (SIL OFL, assets/ui/fonts/OFL.txt).
/// </summary>
public static class UiStyle
{
    public static readonly Color Ink = new("ece6d6");
    public static readonly Color Dim = new("b8b1a1");
    public static readonly Color Faint = new("a39c8c");
    public static readonly Color Panel = new(0.086f, 0.082f, 0.067f, 0.95f);
    public static readonly Color PanelBorder = new("3d382e");
    public static readonly Color SlotBg = new("1d1b16");
    public static readonly Color SlotBorder = new(0.20f, 0.19f, 0.15f, 0.5f);
    public static readonly Color Button = new("24211b");
    public static readonly Color ButtonBorder = new("4a4438");
    public static readonly Color Accent = new("d0693a");
    public static readonly Color AccentDark = new("3a2a1f");
    public static readonly Color AccentButton = new("a9502e");
    public static readonly Color Good = new("8fd08a");
    public static readonly Color GoodBg = new("23301f");
    public static readonly Color Bad = new("f08a70");
    public static readonly Color BadBg = new("3a1f1a");
    public static readonly Color Gold = new("d6c46a");
    public static readonly Color Line = new("2d2a22");

    /// <summary>Qualität 1–6: Hintergrund des Fachs und Randfarbe (Farbcodierung nach 12a, eigene Töne).</summary>
    public static readonly Color[] QualityBg = { new("1d1b16"), new("3a3833"), new("4a3a28"), new("4a4426"), new("2e4630"), new("25404e"), new("3e2c4a") };
    public static readonly Color[] QualityFg = { new("8f8a80"), new("8f8a80"), new("c9a070"), new("d6c46a"), new("8fc98a"), new("7fb6d8"), new("c39be0") };

    private static Font _body, _bodyBold, _cond, _condBold;
    public static Font Body => _body ??= LoadFont("Barlow-Regular.ttf");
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
        p.AddThemeStyleboxOverride("panel", Box(Panel, PanelBorder, 1, 3, pad));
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
        b.AddThemeColorOverride("font_color", primary ? new Color("fff6ea") : Ink);
        b.AddThemeColorOverride("font_hover_color", new Color("fff6ea"));
        b.AddThemeColorOverride("font_disabled_color", Faint.Darkened(0.3f));
        return b;
    }

    /// <summary>Quadratischer Symbolknopf; aktiv = Akzentfarbe.</summary>
    public static Button IconBtn(string icon, string tip, int size = 44, bool active = false)
    {
        var b = new Button { TooltipText = tip, CustomMinimumSize = new Vector2(size, size), Icon = Icon(icon), ExpandIcon = true, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeConstantOverride("icon_max_width", (int)(size * 0.5f));
        b.IconAlignment = HorizontalAlignment.Center;
        SetActive(b, active);
        return b;
    }

    public static void SetActive(Button b, bool active)
    {
        var bg = active ? AccentDark : SlotBg;
        var br = active ? Accent : PanelBorder;
        b.AddThemeStyleboxOverride("normal", Box(bg, br, 1, 2, 4));
        b.AddThemeStyleboxOverride("hover", Box(bg.Lightened(0.1f), Accent, 1, 2, 4));
        b.AddThemeStyleboxOverride("pressed", Box(AccentDark, Accent, 1, 2, 4));
        b.AddThemeStyleboxOverride("focus", Box(new Color(0, 0, 0, 0), Accent, 2, 2, 4));
        b.AddThemeColorOverride("icon_normal_color", active ? new Color("fff6ea") : Dim);
        b.AddThemeColorOverride("icon_hover_color", new Color("fff6ea"));
    }

    public static Control Gap(float w, float h) => new Control { CustomMinimumSize = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };

    public static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    public static string Num(float v, string fmt = "0.00") => v.ToString(fmt, De);
    public static string Kg(float kg) => kg.ToString(kg < 10 ? "0.0#" : "0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " kg";
    public static string Min(float m) => m >= 60 ? $"{(int)(m / 60)} h {(int)(m % 60):00} min" : $"{m:0} min";
}
