using System;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>Gezogener Inhalt eines Fachs.</summary>
public partial class SlotDrag : RefCounted
{
    public string Id;
    public int Count;
    public Slot From;
}

/// <summary>
/// Ein Fach wie im Vorbild: Fläche und Balken unten in der Qualitätsfarbe, gerendertes Gegenstandsbild, große Menge unten rechts, Zustandsbalken.
/// Gezeichnet in _Draw (ein Knoten je Fach, keine Kinder), damit volle Raster billig bleiben.
/// </summary>
public partial class Slot : Control
{
    public string Id;
    public int Count;
    public int Quality;          // 0 = keine
    public float Condition = -1; // -1 = kein Zustand
    public string Tag;           // freie Kennung des Besitzers (z. B. „fuel“, „out“)
    public int Index;
    public bool Selected, Locked, Missing, Dim, Dashed;
    public string Caption;       // kleine Beschriftung unten links („Topf“, „4:12“)
    public Color CaptionColor = UiStyle.Gold;
    public bool CaptionTop;      // Beschriftung oben rechts (Gürteltaste, Stern), damit die Menge frei bleibt
    public string Badge;         // kleines Zeichen oben links wie im Vorbild (Station des Rezepts, Strom, Formen)
    public float Progress = -1;  // Fortschrittsbalken oben (Warteschlange)
    public string CountText;     // ersetzt die Menge, z. B. „0/1“
    public Color? CountColor;
    public Color? Background;
    public Texture2D Ghost;      // Schattenbild für leere Plätze (Kopf, Maske, Schuhe …)
    public float GhostScale = 0.5f;
    public Color GhostColor = new(0.66f, 0.76f, 0.82f, 0.78f);   // Bild-QS 17.12.: Schattenbild mind. 3:1

    public bool CanDrag = true;
    public Func<SlotDrag, bool> Accepts;
    public Action<SlotDrag> Dropped;
    public Action<Slot, MouseButton, bool> Clicked;   // Taste, Umschalt gedrückt
    public Action<Slot> Hovered;
    private bool _hover;
    private static readonly StyleBoxFlat _box = MakeBox();
    private static StyleBoxFlat MakeBox() { var b = new StyleBoxFlat(); b.SetCornerRadiusAll(4); b.AntiAliasing = true; return b; }

    public Slot(float size = 70)
    {
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.All;
        MouseEntered += () => { _hover = true; Hovered?.Invoke(this); QueueRedraw(); if (Clicked != null || CanDrag && Id != null) UiSound.Hover(this); };
        MouseExited += () => { _hover = false; QueueRedraw(); };
        FocusEntered += () => { Hovered?.Invoke(this); QueueRedraw(); };
        FocusExited += QueueRedraw;
    }

    public void Set(string id, int count, int quality = 0, float condition = -1)
    {
        Id = id; Count = count; Quality = quality; Condition = condition;
        TooltipText = id == null ? "" : UiItems.Name(id) + (count > 1 ? $" × {count}" : "");
        QueueRedraw();
    }

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        int q = Math.Clamp(Quality, 0, 6);
        bool hasQ = Id != null && q > 0;
        // Fach wie im Vorbild: Schieferfläche mit feinen Schrägstreifen; Qualität färbt die ganze Fläche und einen Balken unten.
        var bg = Background ?? (Missing ? UiStyle.BadBg : hasQ ? UiStyle.QualityBg[q] : UiStyle.SlotBg);
        _box.BgColor = bg;
        _box.SetBorderWidthAll(0);
        DrawStyleBox(_box, r);
        DrawTextureRect(UiStyle.Hatch, r.Grow(-2), true);
        // Lichtfleck in Qualitätsfarbe hinter dem Gegenstand, Schattenkante unten, Eckmarke oben rechts (Feinschliff 17.12.)
        if (Id != null) DrawTextureRect(UiStyle.Glow, r.Grow(-1), false, hasQ ? UiStyle.QualityFg[q] * new Color(1, 1, 1, 0.8f) : new Color(0.55f, 0.65f, 0.7f, 0.35f));
        DrawRect(new Rect2(1, Size.Y * 0.62f, Size.X - 2, Size.Y * 0.38f - 1), new Color(0, 0, 0, 0.14f));
        bool hot = _hover || HasFocus();
        var border = Selected || hot ? UiStyle.Accent : Locked ? new Color("8a7a4a") : hasQ ? UiStyle.QualityFg[q] * new Color(1, 1, 1, 0.75f) : UiStyle.SlotBorder;
        if (Dashed && !hot)
            for (float x = 0; x < Size.X; x += 8) { DrawLine(new Vector2(x, 0.5f), new Vector2(MathF.Min(x + 4, Size.X), 0.5f), border); DrawLine(new Vector2(x, Size.Y - 0.5f), new Vector2(MathF.Min(x + 4, Size.X), Size.Y - 0.5f), border); }
        else
        {
            _box.BgColor = Colors.Transparent; _box.BorderColor = border; _box.SetBorderWidthAll(Selected || hot ? 2 : 1);
            DrawStyleBox(_box, r);
        }
        if (hasQ) DrawRect(new Rect2(3, Size.Y - 6, Size.X - 6, 4), UiStyle.QualityFg[q]);
        if (Size.X >= 44) { var cc = new Color(UiStyle.Accent, 0.6f); DrawLine(new Vector2(Size.X - 8, 2.5f), new Vector2(Size.X - 2.5f, 2.5f), cc); DrawLine(new Vector2(Size.X - 2.5f, 2.5f), new Vector2(Size.X - 2.5f, 8), cc); }
        if (Id != null)
        {
            var pic = UiStyle.ItemPic(Id);
            if (pic != null)
            {
                float s = MathF.Min(Size.X, Size.Y) * 0.9f;
                DrawTextureRect(pic, new Rect2((Size.X - s) / 2, (Size.Y - s) / 2 - Size.Y * 0.02f, s, s), false);
            }
            else if (UiStyle.Icon(UiItems.Icon(Id)) is { } tex)
            {
                float s = MathF.Min(Size.X, Size.Y) * 0.56f;
                DrawTextureRect(tex, new Rect2((Size.X - s) / 2, (Size.Y - s) / 2 - Size.Y * 0.05f, s, s), false, Colors.White);
            }
            // Menge groß und fett unten rechts mit Schatten (wie im Vorbild)
            int fs = (int)MathF.Max(14, Size.Y * 0.31f);
            string ct = CountText ?? (Count > 1 ? Count.ToString() : "");
            if (ct.Length > 0)
            {
                var at = new Vector2(2, Size.Y - (hasQ ? 7 : 4));
                DrawStringOutline(UiStyle.CondBold, at, ct, HorizontalAlignment.Right, Size.X - 6, fs, (int)MathF.Max(3, fs * 0.16f), new Color(0, 0, 0, 0.85f));
                DrawString(UiStyle.CondBold, at, ct, HorizontalAlignment.Right, Size.X - 6, fs, CountColor ?? UiStyle.Bright);
            }
            if (Condition >= 0)
            {
                // Zustand: schmaler Balken über dem Qualitätsbalken, nur wenn abgenutzt
                if (Condition < 0.995f)
                {
                    var bar = new Rect2(5, Size.Y - (hasQ ? 10 : 7), (Size.X - 10) * 0.55f, 3);
                    DrawRect(bar, new Color(0, 0, 0, 0.55f));
                    DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Math.Clamp(Condition, 0, 1), 3)), Condition < 0.25f ? UiStyle.Bad : UiStyle.Good);
                }
            }
        }
        else
        {
            if (Ghost != null)
            {
                float gs = MathF.Min(Size.X, Size.Y) * GhostScale;
                DrawTextureRect(Ghost, new Rect2((Size.X - gs) / 2, (Size.Y - gs) / 2 - 4, gs, gs), false, GhostColor);
            }
            if (CountText != null)
            {
                DrawStringOutline(UiStyle.CondBold, new Vector2(2, Size.Y - 4), CountText, HorizontalAlignment.Right, Size.X - 6, 15, 3, new Color(0, 0, 0, 0.85f));
                DrawString(UiStyle.CondBold, new Vector2(2, Size.Y - 4), CountText, HorizontalAlignment.Right, Size.X - 6, 15, CountColor ?? UiStyle.Ink);
            }
        }
        if (Badge != null && Id != null && UiStyle.Icon(Badge) is { } bt)
        {
            // wie im Vorbild: helles Zeichen ohne Kasten, mit dunklem Schatten
            float b = MathF.Max(15, Size.X * 0.24f);
            DrawTextureRect(bt, new Rect2(5, 5, b, b), false, new Color(0, 0, 0, 0.8f));
            DrawTextureRect(bt, new Rect2(4, 4, b, b), false, new Color("dfe5e8"));
        }
        if (Caption != null && CaptionTop && Id != null)
        {
            DrawString(UiStyle.CondBold, new Vector2(3, 14), Caption, HorizontalAlignment.Right, Size.X - 5, 12, new Color(0, 0, 0, 0.8f));
            DrawString(UiStyle.CondBold, new Vector2(2, 13), Caption, HorizontalAlignment.Right, Size.X - 5, 12, CaptionColor);
        }
        else if (Caption != null)
            DrawString(UiStyle.Body, new Vector2(3, Id == null ? (Ghost != null ? Size.Y - 6 : Size.Y / 2 + 5) : Size.Y - 3), Caption, Id == null ? HorizontalAlignment.Center : HorizontalAlignment.Left, Id == null ? Size.X - 6 : -1, 12, Id == null ? UiStyle.Dim : CaptionColor);
        if (Progress >= 0)
        {
            DrawRect(new Rect2(2, 2, Size.X - 4, 3), new Color(0, 0, 0, 0.5f));
            DrawRect(new Rect2(2, 2, (Size.X - 4) * Math.Clamp(Progress, 0, 1), 3), UiStyle.Accent);
        }
        if (Dim && !Selected) DrawRect(r, new Color(0.06f, 0.08f, 0.09f, 0.45f));
        if (Locked && Id != null && UiStyle.Icon("schloss") is { } lockTex)
            DrawTextureRect(lockTex, new Rect2(Size.X - 20, Size.Y - 20, 16, 16), false, new Color("d8bf7a"));
        if (Locked && Id == null)
            DrawString(UiStyle.Body, new Vector2(0, Size.Y / 2 + 4), "gesperrt", HorizontalAlignment.Center, Size.X, 10, new Color("8a7a52"));
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex is MouseButton.Left or MouseButton.Right && !(mb.ButtonIndex == MouseButton.Left && mb.DoubleClick))
        {
            GrabFocus();
            bool shift = mb.ShiftPressed || mb.CtrlPressed && mb.ButtonIndex == MouseButton.Right;
            // belegte, ziehbare Fächer: kein klick, der Klang kommt mit „nehmen“ (Sound-Designer 6.12.)
            if (mb.ButtonIndex == MouseButton.Left && Clicked != null && (shift || !(CanDrag && Id != null))) UiSound.Generic(shift && Id != null ? "gegenstand_verschieben" : "klick", shift ? UiSound.Art(Id) : null);
            Clicked?.Invoke(this, mb.ButtonIndex, shift);
            if (mb.ButtonIndex == MouseButton.Right) AcceptEvent();
        }
        else if (e.IsActionPressed("ui_accept")) { Clicked?.Invoke(this, MouseButton.Left, false); AcceptEvent(); }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (!CanDrag || Id == null || Count <= 0) return default;
        bool half = Input.IsMouseButtonPressed(MouseButton.Right);
        var preview = new Slot(Size.X) { Modulate = new Color(1, 1, 1, 0.85f), CanDrag = false };
        preview.Set(Id, half ? Math.Max(1, Count / 2) : Count, Quality, Condition);
        var holder = new Control();
        holder.AddChild(preview);
        preview.Position = -Size / 2;
        SetDragPreview(holder);
        UiSound.Item(half ? "stapel_teilen" : "gegenstand_nehmen", Id);
        return new SlotDrag { Id = Id, Count = half ? Math.Max(1, Count / 2) : Count, From = this };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
        => data.AsGodotObject() is SlotDrag d && d.From != this && Dropped != null && (Accepts?.Invoke(d) ?? true);

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is SlotDrag d) { UiSound.Generic("gegenstand_ablegen", UiSound.Art(d.Id)); Dropped?.Invoke(d); }
    }
}
