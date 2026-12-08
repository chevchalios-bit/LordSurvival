using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Audio;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Oberflächenklänge der UI (Ereignisliste ui/klang/UI_KLANGEREIGNISSE.md, Dateien vom Sound-Designer, Einbau nach EINBAU.md).
/// Spielt über <see cref="AudioHub.Ui"/> auf dem Bus „UI“. Bestimmte Ereignisse (Herstellen, Kaufen …) haben Vorrang:
/// der allgemeine Knopfklick fällt im selben Bild weg, wenn schon ein bestimmter Klang lief.
/// Knöpfe aller UI-Fenster werden beim Eintritt in den Baum automatisch angeschlossen (<see cref="Install"/>).
/// </summary>
public static class UiSound
{
    private static readonly Dictionary<string, ulong> _last = new();
    private static ulong _specificFrame = ulong.MaxValue;
    private static SceneTree _tree;
    private static ulong _lastItem;
    /// <summary>Jeden gespielten Schlüssel ausgeben (Prüfung, Umgebungsvariable LS_KLANG_LOG=1).</summary>
    public static bool Log = OS.GetEnvironment("LS_KLANG_LOG") == "1";

    /// <summary>Mindestabstand je Schlüssel in ms (EINBAU.md: hover 60, Schnellverschieben 50).</summary>
    private static int MinGap(string key) => key switch
    {
        "hover" or "menue_hover" => 60,
        "gegenstand_verschieben" => 50,
        "guertel_wechsel" => 40,
        "blaettern" or "seite" => 40,
        _ => 25,   // gegen doppelte Auslösung im selben Moment
    };

    /// <summary>Bestimmter Klang (hat Vorrang vor dem allgemeinen Knopfklick in diesem Bild).</summary>
    public static void Play(string key, string art = null)
    {
        _specificFrame = Engine.GetProcessFrames();
        Raw(key, art);
    }

    /// <summary>Klang mit der Gegenstandsart eines Gegenstands (gegenstand_nehmen_metall …).</summary>
    public static void Item(string key, string id) => Play(key, Art(id));

    private static void Raw(string key, string art = null)
    {
        ulong now = Time.GetTicksMsec();
        string k = art == null ? key : key + "_" + art;
        if (_last.TryGetValue(k, out var t) && now - t < (ulong)MinGap(key)) return;
        _last[k] = now;
        if (key.StartsWith("gegenstand_") || key == "guertel_belegen" || key == "stapel_teilen") _lastItem = now;
        if (Log) GD.Print($"UI-Klang: {k}");
        AudioHub.Ui(key, art);
    }

    /// <summary>Allgemeiner Klick: spielt am Bildende nur, wenn in diesem Bild kein bestimmter Klang lief.</summary>
    public static void Generic(string key, string art = null)
    {
        ulong f = Engine.GetProcessFrames();
        if (key.StartsWith("gegenstand_")) _lastItem = Time.GetTicksMsec();
        Callable.From(() => { if (_specificFrame != f) Raw(key, art); }).CallDeferred();
    }

    /// <summary>Maus über Fach oder Knopf: fast unhörbar, gedrosselt, nicht beim Ziehen eines Gegenstands.</summary>
    public static void Hover(Control c, bool menu = false)
    {
        if (c?.GetViewport()?.GuiIsDragging() == true) return;
        // am Bildende prüfen: nicht direkt nach Ablegen/Nehmen (die Maus betritt dabei das Fach)
        Callable.From(() => { if (Time.GetTicksMsec() - _lastItem >= 150) Raw(menu ? "menue_hover" : "hover"); }).CallDeferred();
    }

    /// <summary>Fehlerklang, wenn ein Hinweistext ein Scheitern meldet („Nicht möglich“, „Fehlt“ …).</summary>
    public static void NoteSound(string note)
    {
        if (string.IsNullOrEmpty(note)) return;
        if (note.StartsWith("Nicht möglich") || note.StartsWith("Fehlt") || note.Contains("passt nicht") || note.StartsWith("Kein ") || note.StartsWith("Nichts ") || note.Contains("voll."))
            Play("fehler");
    }

    /// <summary>Gegenstandsart für die Klangvariante (Arten wie in der Ereignisliste).</summary>
    public static string Art(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (id.StartsWith("bau_") || Craft.Kits.ContainsKey(id)) return "bauteil";
        if (id.Contains("munition") || id.Contains("patrone") || id.Contains("schrot")) return "munition";
        switch (id)
        {
            case "konserve": case "eintopf": return "essen";
            case "wasser": case "brunnenwasser": case "teichwasser": return "trinken";
            case "verband": case "schiene": case "antibiotika": return "medizin";
            case "stoff": case "schlafsack": return "stoff";
            case "holz": case "brett": case "holzkohle": return "holz";
            case "schrott": case "blech": case "naegel": case "sicherung": case "kochtopf": case "marken": return "metall";
            case "stein": case "lehm": case "ziegel": case "zement": case "betonmischung": return "stein";
            case "schatzkarte": case "forschungsakte": return "papier";
            case "leere_flasche": case "auftragsgut": case "laborbesteck": return "behaelter";
        }
        if (Inventory.IsDurable(id)) return UiItems.Group(id) == "Waffe" ? "waffe" : "werkzeug";
        return null;
    }

    /// <summary>Art für anziehen/ausziehen (stoff, leder, metall; kein Grundschlüssel).</summary>
    public static string WearArt(string id) => id == null ? "stoff" : id.Contains("leder") ? "leder" : id.Contains("metall") || id.Contains("helm") || id.Contains("panzer") ? "metall" : "stoff";

    /// <summary>Einmal je Baum: Knöpfe der UI bekommen Klick- und Hover-Klang.</summary>
    public static void Install(Node anyNode)
    {
        var tree = anyNode?.GetTree();
        if (tree == null || tree == _tree) return;
        _tree = tree;
        tree.NodeAdded += Hook;
        Walk(tree.Root);
    }

    private static void Walk(Node n) { Hook(n); foreach (var c in n.GetChildren()) Walk(c); }

    private static void Hook(Node n)
    {
        if (n is not BaseButton b || b.HasMeta("ui_klang")) return;
        bool menu = false, ui = false;
        for (var p = b.GetParent(); p != null; p = p.GetParent())
        {
            if (p is Menu.DesignScreen) { menu = ui = true; break; }
            if (p is UiWindow or CraftWindow or ContextMenu or Map.MapWindow or InventoryPanel or Death.DeathScreen) { ui = true; break; }
        }
        if (!ui) return;
        b.SetMeta("ui_klang", true);
        string key = menu ? (b is Button bb && bb.Text.Trim() is "Zurück" or "‹ Zurück" ? "menue_zurueck" : "menue_klick")
            : b is Button t && t.Text.Trim() is "‹" or "›" ? "blaettern"
            : b.ToggleMode ? "reiter_wechsel" : "klick";
        b.Pressed += () => Generic(key);
        b.MouseEntered += () => { if (!b.Disabled) Hover(b, menu); };
    }
}
