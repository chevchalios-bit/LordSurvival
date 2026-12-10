using Godot;
using System.Collections.Generic;
using LordSurvival.Actors;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Vorwärmen im Ladeablauf (Leistungsprüfer 8.12., PC-Release-Lauf: erstes Kistenöffnen 15–17 ms, weil Symbole und Glyphen
/// erst beim ersten Zeichnen geladen werden). Lädt alle Gegenstandsbilder und -symbole und zeichnet sie samt aller
/// Schriften in den gängigen Größen zwei Bilder lang mit 1 % Deckkraft. Danach gibt sich der Knoten selbst frei.
/// </summary>
public partial class UiWarm : Control
{
    public const string Chars = "0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÜabcdefghijklmnopqrstuvwxyzäöüß.,:;!?%+-−×·/()[]„“\"'#&*<>=_…–→↑↓←ø°€$";
    private readonly List<Texture2D> _tex = new();
    private int _frames;
    public static int Textures { get; private set; }

    public UiWarm()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = new Color(1, 1, 1, 0.01f);   // < 0,007 zeichnet Godot gar nicht
        SetAnchorsPreset(LayoutPreset.FullRect);
        var seen = new HashSet<string>();
        foreach (var id in Inventory.Defs.Keys)
        {
            Add(UiStyle.ItemPic(id));
            string ic = UiItems.Icon(id);
            if (ic != null && seen.Add(ic)) Add(UiStyle.Icon(ic));
        }
        foreach (var k in new[] { "alle", "schloss", "paket", "block" }) Add(UiStyle.Icon(k));
        Textures = _tex.Count;
    }

    private void Add(Texture2D t) { if (t != null) _tex.Add(t); }

    public override void _Draw()
    {
        int i = 0;
        foreach (var t in _tex) { DrawTextureRect(t, new Rect2(i % 40 * 8, i / 40 * 8, 8, 8), false); i++; }
        float y = 200;
        foreach (var f in new[] { UiStyle.Body, UiStyle.BodyBold, UiStyle.Cond, UiStyle.CondBold })
            for (int s = 10; s <= 32; s++) { DrawString(f, new Vector2(0, y), Chars, HorizontalAlignment.Left, -1, s); y += 2; }
    }

    public override void _Process(double delta)
    {
        if (++_frames >= 3) QueueFree();
    }
}
