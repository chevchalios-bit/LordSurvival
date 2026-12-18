using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI;
using LordSurvival.UI.Character;

namespace LordSurvival;

/// <summary>
/// Ausrüstungsprobe (Bild-QS 17.12., Liste W): startet die Testwelt, legt Beispielgegenstände ins Gepäck, öffnet das Ausrüstungsfenster
/// über die echte Taste P, prüft Inhalt (Pistole, Nahkampf, Werkzeug, Gürtel, Magazine, Werte), speichert ein Spielbild und schließt wieder mit P.
/// Aufruf: Godot --path game -- --ausruestungsprobe. Ausgabe tests/results/ausruestung/.
/// </summary>
public partial class Main
{
    private readonly StringBuilder _ap = new();
    private int _apFails;

    private void ApLine(string s)
    {
        GD.Print("AUSRUESTUNGSPROBE " + LordSurvival.Tests.AusruestungTest.Ascii(s));   // stdout ist unter Windows nicht UTF-8: nur ASCII ausgeben, sonst gehen Umlaute verloren (PC 18.12.)
        _ap.AppendLine(s);
        if (s.Contains("FEHLER", StringComparison.Ordinal)) _apFails++;
    }

    private async Task PressKey(Key k)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false });
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async void RunAusruestungsprobe()
    {
        try { await AusruestungsprobeInner(); }
        catch (Exception e) { ApLine("FEHLER Ausnahme: " + e.GetType().Name + ": " + e.Message); }
        GetTree().Quit(_apFails == 0 ? 0 : 1);
    }

    private async Task AusruestungsprobeInner()
    {
        string dir = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "ausruestung"));
        Directory.CreateDirectory(dir);
        StartWorld("LORD-16", null, false);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ApLine("Welt bereit");

        var ohne = new List<string>();
        foreach (var id in Inventory.Defs.Keys) if (!id.StartsWith("bau_") && UI.Kit.UiStyle.ItemPic(id) == null && UI.Kit.UiItems.Icon(id) == "paket") ohne.Add(id);
        ohne.Sort();
        ApLine(ohne.Count == 0 ? "Gegenstandsbilder: jeder Gegenstand hat Bild oder eigenes Symbol: ok" : "FEHLER Gegenstandsbilder fehlen (Würfel-Platzhalter): " + string.Join(", ", ohne));
        var inv = _player.Inv;
        inv.Add("makarov_pm", 1, 4); inv.Add("munition_9x18", 20); inv.Add("machete", 1, 3); inv.Add("spitzhacke", 1, 2);
        inv.Add("konserve", 3); inv.Add("wasser", 2); inv.Add("verband", 5);
        _player.Rounds["makarov_pm"] = 5;
        _player.Quick[5] = "wasser"; _player.Quick[6] = "konserve"; _player.Quick[8] = "verband";

        for (int i = 0; i < 12; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await PressKey(Key.P);
        ApLine(_window is CharacterWindow && _dialogOpen ? "Öffnen mit Taste P: ok" : "FEHLER Öffnen mit Taste P: Fenster fehlt");

        var h = new CharHost(this);
        ApLine(h.Weapons[2].ItemId == "makarov_pm" ? "Pistole belegt: ok" : "FEHLER Pistole nicht belegt");
        ApLine(h.Weapons[3].ItemId is "machete" or "rohr" or "keule" or "axt" ? "Nahkampf belegt: ok" : "FEHLER Nahkampf nicht belegt");
        ApLine(h.Weapons[4].ItemId == "spitzhacke" ? "Werkzeug belegt: ok" : "FEHLER Werkzeug nicht belegt");
        ApLine(h.Quick[0].ItemId == "wasser" && h.Quick[1].ItemId == "konserve" && h.Quick[3].ItemId == "verband" ? "Schnellzugriff 6–0 aus dem Gürtel: ok" : "FEHLER Schnellzugriff passt nicht zum Gürtel");
        var m = h.Mags;
        ApLine(m.Count == 4 && m[0].Cur == 5 && m[0].Max == 8 && m[1].Cur == 8 ? $"Magazine: ok ({m[0].Cur}/{m[0].Max}, Reserve {m[1].Cur}/{m[1].Max})" : "FEHLER Magazine passen nicht");
        ApLine(CharacterWindow.Validate(h) == null ? "Plätze vollständig: ok" : "FEHLER Plätze: " + CharacterWindow.Validate(h));
        ApLine(h.Vitals[0].Frac > 0 && h.Vitals[4].Value.Contains("kg") ? "Werte aus dem Spiel: ok" : "FEHLER Werte");
        string err = h.Wear(new InvEntry("konserve", 3, null), 24);
        ApLine(err == null && _player.Quick[9] == "konserve" ? "Anlegen auf Schnellzugriff 0: ok" : "FEHLER Anlegen: " + err);

        bool headless = DisplayServer.GetName() == "headless";
        if (!headless)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, "ausruestung_spiel.png"));
            ApLine("Spielbild gespeichert");
        }

        await PressKey(Key.P);
        ApLine(!_dialogOpen ? "Schließen mit Taste P: ok" : "FEHLER Schließen mit Taste P");
        // rote Gegenprobe: eine nicht belegte Taste darf kein Fenster öffnen, sonst sagt die Probe nichts aus
        await PressKey(Key.Z);
        ApLine(!_dialogOpen && _window is not CharacterWindow ? "Gegenprobe (ungebundene Taste öffnet nichts): ok" : "FEHLER Gegenprobe: Taste Z öffnet ein Fenster");
        File.WriteAllText(Path.Combine(dir, "AUSRUESTUNGSPROBE.md"), _ap.ToString());
    }
}
