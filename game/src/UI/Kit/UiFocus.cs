using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>Fokus-Hilfe: Nach dem Schließen eines Fensters darf kein Steuerelement den Tastaturfokus behalten.</summary>
public static class UiFocus
{
    /// <summary>Gibt den Fokus ab, damit Tab, I, M und J wieder im Spiel ankommen (sonst frisst Godots Fokuswechsel die Taste).</summary>
    public static bool Release(Viewport vp)
    {
        if (vp == null || vp.GuiGetFocusOwner() == null) return false;
        vp.GuiReleaseFocus();
        return true;
    }
}
