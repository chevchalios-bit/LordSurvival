using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>
/// Torprobe (Ober-QS/Code-QS 19.12., Liste W): startet die echte Welt, setzt ein echtes Block-Bauer-Rolltor über denselben Weg wie der POI-Bau
/// (PoiBlocks.PlaceDm), schaut es an, drückt E (Eingabeaktion „interagieren“), prüft Clip und Stellung, die Handkurbel über Main.Tick und das Laden.
/// Aufruf: Godot --path game -- --torprobe. Master v20 Z.1889 / Z.2302 (S21/S22).
/// </summary>
public partial class Main
{
    private int _tpFails;
    private void TpLine(string s)
    {
        GD.Print("TORPROBE " + LordSurvival.Tests.AusruestungTest.Ascii(s));
        if (s.Contains("FEHLER", StringComparison.Ordinal)) _tpFails++;
    }

    private async void RunTorprobe()
    {
        try { await TorprobeInner(); }
        catch (Exception e) { TpLine("FEHLER Ausnahme: " + e.GetType().Name + ": " + e.Message); }
        GetTree().Quit(_tpFails == 0 ? 0 : 1);
    }

    private async Task TpFrames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task WarteBis(Func<bool> f, double sek)
    {
        ulong t0 = Time.GetTicksMsec();
        while (!f() && (Time.GetTicksMsec() - t0) < sek * 1000) await TpFrames(1);
    }

    private async Task TorprobeInner()
    {
        StartWorld("LORD-16", null, false);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await TpFrames(20);
        TpLine("Welt bereit");

        const string id = "rolltor_alu_3x3_mitte";
        DekoModelle.RegisterTest(id, "res://assets/test_tore/rolltor_alu_3x3_mitte.glb", new Vector3(3f, 3f, 0.3f));
        var root = new Node3D { Name = "TorProbe" }; AddChild(root);
        int vorher = _iw.All.Count;
        var foot = _player.GlobalPosition + new Vector3(0, 0, -2.2f);
        var node = PoiBlocks.PlaceDm(root, _iw, id, foot, 0f);   // derselbe Weg wie der POI-Bau
        var it = _iw.All.Count > vorher ? _iw.All[^1] : null;
        TpLine(node != null && it != null && it.Anim != null ? "POI-Weg legt das Tor als bedienbares Objekt an: ok" : "FEHLER POI-Weg legt kein bedienbares Tor an");
        if (it == null || node == null) return;
        var blatt = (Node3D)node.FindChild("blatt", true, false);
        float zu = blatt.Position.Y;

        _player.SetLook(0f, 0f);
        await TpFrames(5);
        int look = LookContainer(out _);
        TpLine(look == -3 && _lookInteract == it ? "Anblicken findet das Tor (Strahl, interact): ok" : "FEHLER Anblicken findet das Tor nicht (" + look + ")");
        // 1) Ohne Strom (Modell sagt braucht_strom + handkurbel): Handkurbel; Fortschritt kommt nur über die Bildtakt-Schleife in Main
        var pr = Prompt(it);
        TpLine(pr != null && pr.Contains("Handkurbel") ? "Anzeige ohne Strom: " + pr + ": ok" : "FEHLER Anzeige ohne Strom: " + pr);
        var pr2 = Prompt(it);
        TpLine(ReferenceEquals(pr, pr2) ? "Anzeige ohne neuen Text je Bild: ok" : "FEHLER Anzeige baut Text je Bild neu");
        await PressKey(Key.E);
        TpLine(it.Cranking ? "E startet die Handkurbel: ok" : "FEHLER E startet die Handkurbel nicht");
        float c0 = it.Crank;
        await TpFrames(60);
        TpLine(it.Crank > c0 + 0.001f ? $"Kurbel schreitet im Spiel fort ({c0:0.000} -> {it.Crank:0.000}): ok" : $"FEHLER Kurbel steht ({c0:0.000} -> {it.Crank:0.000})");
        await PressKey(Key.E);
        TpLine(!it.Cranking ? "E haelt die Kurbel an: ok" : "FEHLER Kurbel laeuft weiter");

        // 2) Mit Strom: Motor, Clip open
        var g = _power.World.Grid; var gp = foot + new Vector3(1f, 1f, 0f);
        int gen = g.AddSource("generator_benzin_1", gp.X + 1f, gp.Y, gp.Z); g.AddFuel(gen, 10); g.On[gen] = true;
        int drv = g.AddConsumer("tuer_strom", gp.X, gp.Y, gp.Z); g.Connect(gen, drv, out _);
        pr = Prompt(it);
        TpLine(pr != null && pr.Contains("Handkurbel") ? "Angeschlossen, Netz noch nicht getaktet: weiter Kurbel: ok" : "FEHLER Strom ohne Netztakt: " + pr);
        await WarteBis(() => g.Powered[drv], 5);
        TpLine(g.Powered[drv] ? "Netz versorgt den Torantrieb: ok" : "FEHLER Netz versorgt den Torantrieb nicht");
        pr = Prompt(it);
        TpLine(pr == "E: Rolltor öffnen" ? "Anzeige mit Strom: " + pr + ": ok" : "FEHLER Anzeige mit Strom: " + pr);
        await PressKey(Key.E);
        TpLine(it.State == 1 && it.Anim.IsPlaying() ? "E startet den Clip open: ok" : "FEHLER E startet den Clip nicht (Zustand " + it.State + ")");
        await WarteBis(() => !it.Anim.IsPlaying(), 8);
        float auf = blatt.Position.Y;
        TpLine(!it.Anim.IsPlaying() && auf > zu + 1.5f ? $"Tor offen ({auf:0.00} m): ok" : $"FEHLER Tor nicht offen ({auf:0.00} m, zu {zu:0.00} m)");
        g.Remove(drv); g.Remove(gen);

        // Laden: gespeicherter Zustand 1 setzt das Tor offen, ohne den Clip zu spielen
        _iw.SetState(it, 0);
        await WarteBis(() => !it.Anim.IsPlaying(), 8);
        ApplyInteractStates(new Dictionary<int, int> { [it.Id] = 1 });
        await TpFrames(2);
        TpLine(it.State == 1 && !it.Anim.IsPlaying() && blatt.Position.Y > zu + 1.5f ? "Laden: Tor steht offen, ohne Clip: ok" : "FEHLER Laden: Tor nicht offen oder Clip läuft");
        ApplyInteractStates(new Dictionary<int, int> { [it.Id] = 0 });
        TpLine(it.State == 0 && !it.Anim.IsPlaying() && MathF.Abs(blatt.Position.Y - zu) < 0.02f ? "Laden: Tor steht zu: ok" : "FEHLER Laden: Tor nicht zu");

        // Gegenprobe: eine Taste ohne Belegung darf nichts am Tor ändern
        await PressKey(Key.Z);
        TpLine(it.State == 0 && !it.Cranking ? "Gegenprobe (ungebundene Taste): ok" : "FEHLER Gegenprobe: Taste Z bewegt das Tor");
    }
}
