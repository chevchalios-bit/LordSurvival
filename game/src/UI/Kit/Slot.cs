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
/// Ein Fach wie im Vorbild: Hintergrund nach Qualität, Symbol, Menge unten rechts, Qualität oben links, Zustandsbalken unten.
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
    public bool CaptionTop;      // Beschriftung oben rechts (Rezeptliste: Station), damit die Menge frei bleibt
    public float Progress = -1;  // Fortschrittsbalken oben (Warteschlange)
    public string CountText;     // ersetzt die Menge, z. B. „0/1“
    public Color? CountColor;
    public Color? Background;

    public bool CanDrag = true;
    public Func<SlotDrag, bool> Accepts;
    public Action<SlotDrag> Dropped;
    public Action<Slot, MouseButton, bool> Clicked;   // Taste, Umschalt gedrückt
    public Action<Slot> Hovered;
    private bool _hover;

    public Slot(float size = 70)
    {
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.All;
        MouseEntered += () => { _hover = true; Hovered?.Invoke(this); QueueRedraw(); };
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
        var bg = Background ?? (Missing ? UiStyle.BadBg : Id != null && q > 0 ? UiStyle.QualityBg[q] : UiStyle.SlotBg);
        DrawRect(r, bg);
        bool hot = _hover || HasFocus();
        var border = Selected || hot ? UiStyle.Accent : Locked ? new Color("6a5a38") : Id != null && q > 0 ? UiStyle.QualityFg[q] * new Color(1, 1, 1, 0.6f) : UiStyle.SlotBorder;
        if (Dashed && !hot)
            for (float x = 0; x < Size.X; x += 8) { DrawLine(new Vector2(x, 0.5f), new Vector2(MathF.Min(x + 4, Size.X), 0.5f), border); DrawLine(new Vector2(x, Size.Y - 0.5f), new Vector2(MathF.Min(x + 4, Size.X), Size.Y - 0.5f), border); }
        else DrawRect(r.Grow(-0.5f), border, false, Selected ? 2 : 1);
        if (Id != null)
        {
            var tex = UiStyle.Icon(UiItems.Icon(Id));
            if (tex != null)
            {
                float s = MathF.Min(Size.X, Size.Y) * 0.56f;
                var ir = new Rect2((Size.X - s) / 2, (Size.Y - s) / 2 - Size.Y * 0.05f, s, s);
                DrawTextureRect(tex, ir, false, Colors.White);
            }
            int fs = (int)MathF.Max(11, Size.Y * 0.2f);
            string ct = CountText ?? (Count > 1 ? Count.ToString() : "");
            if (ct.Length > 0)
                DrawString(UiStyle.CondBold, new Vector2(2, Size.Y - 4), ct, HorizontalAlignment.Right, Size.X - 6, fs, CountColor ?? UiStyle.Ink);
            if (q > 0)
            {
                // Qualitätsmarke: kleines Feld in der Qualitätsfarbe mit der Stufe (Farbe trägt die Information, Zahl für Farbenblinde)
                DrawRect(new Rect2(2, 2, 14, 14), UiStyle.QualityFg[q]);
                DrawString(UiStyle.CondBold, new Vector2(2, 14), q.ToString(), HorizontalAlignment.Center, 14, 12, new Color("15130f"));
            }
            if (Condition >= 0)
            {
                var bar = new Rect2(5, Size.Y - 6, (Size.X - 10) * 0.6f, 3);
                DrawRect(bar, new Color(0, 0, 0, 0.5f));
                DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Math.Clamp(Condition, 0, 1), 3)), Condition < 0.25f ? UiStyle.Bad : UiStyle.Good);
            }
        }
        else if (CountText != null)
            DrawString(UiStyle.CondBold, new Vector2(2, Size.Y - 4), CountText, HorizontalAlignment.Right, Size.X - 6, 13, CountColor ?? UiStyle.Ink);
        if (Caption != null && CaptionTop && Id != null)
            DrawString(UiStyle.Cond, new Vector2(2, 12), Caption, HorizontalAlignment.Right, Size.X - 5, 11, CaptionColor);
        else if (Caption != null)
            DrawString(UiStyle.Body, new Vector2(3, Id == null ? Size.Y / 2 + 5 : Size.Y - 3), Caption, Id == null ? HorizontalAlignment.Center : HorizontalAlignment.Left, Id == null ? Size.X - 6 : -1, 11, Id == null ? UiStyle.Faint : CaptionColor);
        if (Progress >= 0)
        {
            DrawRect(new Rect2(2, 2, Size.X - 4, 3), new Color(0, 0, 0, 0.5f));
            DrawRect(new Rect2(2, 2, (Size.X - 4) * Math.Clamp(Progress, 0, 1), 3), UiStyle.Accent);
        }
        if (Dim && !Selected) DrawRect(r, new Color(0.05f, 0.05f, 0.04f, 0.45f));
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
            Clicked?.Invoke(this, mb.ButtonIndex, mb.ShiftPressed || mb.CtrlPressed && mb.ButtonIndex == MouseButton.Right);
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
        return new SlotDrag { Id = Id, Count = half ? Math.Max(1, Count / 2) : Count, From = this };
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
        => data.AsGodotObject() is SlotDrag d && d.From != this && Dropped != null && (Accepts?.Invoke(d) ?? true);

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is SlotDrag d) Dropped?.Invoke(d);
    }
}
