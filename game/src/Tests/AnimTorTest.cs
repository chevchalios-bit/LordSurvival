using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Animierte Tore/Türen (Spiel-Thread 15.12., Prüfliste W): echtes Modell mit Clips open/close wird über InteractWorld.CreateAnimated bedienbar,
/// der Clip bewegt Blatt und Blatt-Kollision, Zustand wird gesetzt, beim Laden springt es ohne Clip in die Stellung.</summary>
public static class AnimTorTest
{
    public static IEnumerable<(string, bool, string)> Run()
    {
        (bool, string) r;
        try { r = Tor(); } catch (Exception e) { r = (false, "Ausnahme " + e.Message); }
        (bool, string) echt;
        try { echt = EchtesTor(); } catch (Exception ex) { echt = (false, "Ausnahme " + ex.Message); }
        yield return ("Animierte Tore: echtes Rolltor-GLB (Block-Bauer): Clip, Kollision im Blatt bewegt sich, Spielstand-Stellung", echt.Item1, echt.Item2);
        (bool, string) kb;
        try { kb = StromUndKurbel(); } catch (Exception ex) { kb = (false, "Ausnahme " + ex.Message); }
        yield return ("Animierte Tore: Stromregel (S22) – ohne Strom Handkurbel, nur-Strom gesperrt, mit Strom Motor", kb.Item1, kb.Item2);
        yield return Verdrahtung();
        yield return ("Animierte Tore: Clip open/close, Blatt-Kollision bewegt sich mit, Laden springt in Stellung, Modell ohne Clip bleibt unberührt", r.Item1, r.Item2);
    }

    /// <summary>Verdrahtung im echten Spiel (Ober-QS 19.12., Liste W): Torprobe mit POI-Weg, Anblicken, Taste E, Kurbel im Bildtakt, Laden.</summary>
    static (string, bool, string) Verdrahtung()
    {
        var exe = OS.GetExecutablePath();
        var res = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
        string oldXdg = OS.GetEnvironment("XDG_DATA_HOME");
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_torprobe");
        if (OS.GetName() == "Linux") OS.SetEnvironment("XDG_DATA_HOME", tmp);
        var outp = new Godot.Collections.Array();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int code = OS.Execute(exe, new[] { "--headless", "--path", res, "--", "--torprobe" }, outp, true);
        if (OS.GetName() == "Linux") { if (string.IsNullOrEmpty(oldXdg)) OS.UnsetEnvironment("XDG_DATA_HOME"); else OS.SetEnvironment("XDG_DATA_HOME", oldXdg); }
        var text = string.Join("\n", System.Linq.Enumerable.Select(outp, x => x.AsString()));
        var lines = new List<string>();
        foreach (var l in text.Split('\n')) { int i = l.IndexOf("TORPROBE "); if (i >= 0) lines.Add(l[(i + 9)..].Trim()); }
        var fehler = lines.FindAll(l => l.Contains("FEHLER"));
        string[] pflicht = { "POI-Weg legt das Tor", "Anblicken findet das Tor", "Anzeige ohne Strom: ", "Anzeige ohne neuen Text", "E startet die Handkurbel: ok", "Kurbel schreitet im Spiel fort", "E haelt die Kurbel an: ok", "Netz versorgt den Torantrieb: ok", "Anzeige mit Strom: ", "E startet den Clip open: ok", "Tor offen", "Laden: Tor steht offen, ohne Clip: ok", "Laden: Tor steht zu: ok", "Gegenprobe (ungebundene Taste): ok" };
        var fehlt = new List<string>();
        foreach (var p in pflicht) if (!lines.Exists(l => l.StartsWith(p))) fehlt.Add(p);
        return ("Animierte Tore: Verdrahtung im echten Spiel (POI-Weg, Anblicken, Taste E, Kurbel im Bildtakt, Laden)", code == 0 && fehler.Count == 0 && fehlt.Count == 0,
            $"Torprobe Exit {code} in {sw.Elapsed.TotalSeconds:0} s, {lines.Count} Zeilen" + (fehler.Count > 0 ? "; " + string.Join("; ", fehler).Replace("|", "/") : "") + (fehlt.Count > 0 ? "; fehlt: " + string.Join(", ", fehlt) : ""));
    }

    /// <summary>Rolltor wie vom Block-Bauer: Rahmen mit „-col“, Blatt mit „blatt-col“, Clips open/close (1,8 s, +2,9 m).</summary>
    static Node3D Modell(bool mitClips)
    {
        var m = new Node3D { Name = "Rolltor" };
        var rahmen = new StaticBody3D { Name = "rolltor_4x3-col" }; rahmen.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.2f, 3f, 0.2f) }, Position = new Vector3(-2f, 1.5f, 0) }); m.AddChild(rahmen);
        var blatt = new MeshInstance3D { Name = "blatt", Mesh = new BoxMesh { Size = new Vector3(4f, 3f, 0.1f) }, Position = new Vector3(0, 1.5f, 0) };
        var bc = new StaticBody3D { Name = "blatt-col" }; bc.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 3f, 0.1f) } }); blatt.AddChild(bc);
        m.AddChild(blatt);
        if (mitClips)
        {
            var lib = new AnimationLibrary();
            foreach (var (n, von, nach) in new[] { ("open", 1.5f, 4.4f), ("close", 4.4f, 1.5f) })
            {
                var a = new Animation { Length = 1.8f }; int t = a.AddTrack(Animation.TrackType.Value); a.TrackSetPath(t, "blatt:position:y");
                a.TrackInsertKey(t, 0f, von); a.TrackInsertKey(t, 1.8f, nach); lib.AddAnimation(n, a);
            }
            var ap = new AnimationPlayer { Name = "AnimationPlayer" }; ap.AddAnimationLibrary("", lib); m.AddChild(ap);
        }
        return m;
    }

    static (bool, string) Tor()
    {
        var tree = Engine.GetMainLoop() as SceneTree; var host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var iw = new InteractWorld(); var m = Modell(true); var ohne = Modell(false); host.AddChild(m); host.AddChild(ohne);
        try
        {
            var it = iw.CreateAnimated(m, "Rolltor");
            bool keinClip = iw.CreateAnimated(ohne) == null && iw.All.Count == 1;
            var blatt = (Node3D)m.GetNode("blatt"); var col = (StaticBody3D)m.GetNode("blatt/blatt-col"); var rahmen = (StaticBody3D)m.GetNode("rolltor_4x3-col");
            bool meta = it != null && col.HasMeta("interact") && rahmen.HasMeta("interact") && (int)col.GetMeta("interact") == it.Id && it.Kind == IKind.Door && it.AnimSize.X > 3.9f;
            float zu = blatt.Position.Y; bool startZu = MathF.Abs(zu - 1.5f) < 0.01f && it.State == 0 && !it.Anim.IsPlaying();
            iw.SetState(it, 1); bool laeuft = it.Anim.IsPlaying();
            it.Anim.Advance(2.0); float auf = blatt.Position.Y; float colY = m.ToLocal(col.GlobalPosition).Y;
            bool offen = MathF.Abs(auf - 4.4f) < 0.01f && colY > 4.2f && !it.Anim.IsPlaying();   // Kollisionskörper wandert mit dem Blatt nach oben
            iw.SetState(it, 0); it.Anim.Advance(2.0); bool wiederZu = MathF.Abs(blatt.Position.Y - 1.5f) < 0.01f && m.ToLocal(col.GlobalPosition).Y < 1.6f;
            iw.Snap = true; iw.SetState(it, 1); bool sprung = !it.Anim.IsPlaying() && MathF.Abs(blatt.Position.Y - 4.4f) < 0.01f; iw.SetState(it, 0); bool sprungZu = MathF.Abs(blatt.Position.Y - 1.5f) < 0.01f; iw.Snap = false;
            return (keinClip && meta && startZu && laeuft && offen && wiederZu && sprung && sprungZu,
                $"Modell ohne Clip null {keinClip}; Meta {meta}; zu {zu:0.00} m; läuft {laeuft}; offen {auf:0.00} m, Kollision {colY:0.00} m; wieder zu {wiederZu}; Laden: offen {sprung}, zu {sprungZu}");
        }
        finally { host.RemoveChild(m); m.Free(); host.RemoveChild(ohne); ohne.Free(); }
    }

    /// <summary>Echtes Block-Bauer-Modell (assets/test_tore, Alu-Rolltor 3x3): kommt als PackedScene mit AnimationPlayer (open/close) und Blatt-Kollision.</summary>
    static (bool, string) EchtesTor()
    {
        var tree = Engine.GetMainLoop() as SceneTree; var host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var ps = GD.Load<PackedScene>("res://assets/test_tore/rolltor_alu_3x3_mitte.glb"); if (ps == null) return (false, "GLB fehlt");
        var m = ps.Instantiate<Node3D>(); host.AddChild(m);
        try
        {
            var iw = new InteractWorld(); var it = iw.CreateAnimated(m, "Rolltor");
            if (it == null) return (false, "kein Clip open erkannt");
            var blatt = m.FindChild("blatt", true, false) as Node3D; var kol = blatt?.FindChildren("*", "StaticBody3D", true, false);
            bool meta = kol != null && kol.Count > 0; if (meta) foreach (var k in kol) meta &= k.HasMeta("interact");
            float y0 = ((Node3D)kol[0]).GlobalPosition.Y; bool zu = it.State == 0 && !it.Anim.IsPlaying();
            iw.SetState(it, 1); bool laeuft = it.Anim.IsPlaying(); it.Anim.Advance(3.0);
            float y1 = ((Node3D)kol[0]).GlobalPosition.Y; bool hoch = y1 > y0 + 1.0f;
            iw.SetState(it, 0); it.Anim.Advance(3.0); float y2 = ((Node3D)kol[0]).GlobalPosition.Y; bool runter = MathF.Abs(y2 - y0) < 0.05f;
            iw.Snap = true; iw.SetState(it, 1); float y3 = ((Node3D)kol[0]).GlobalPosition.Y; bool sprung = !it.Anim.IsPlaying() && MathF.Abs(y3 - y1) < 0.05f; iw.Snap = false;
            return (meta && zu && laeuft && hoch && runter && sprung, $"Blatt-Kollision Meta {meta}; zu Y {y0:0.00}; läuft {laeuft}; offen Y {y1:0.00}; wieder zu {y2:0.00}; Laden offen Y {y3:0.00}");
        }
        finally { host.RemoveChild(m); m.Free(); }
    }

    /// <summary>Stromregel aus den Extras des echten Block-Bauer-Rolltors (braucht_strom, strom_fallback handkurbel, 15 Umdrehungen à 1,2 s) und eines Nur-Strom-Tors.</summary>
    static (bool, string) StromUndKurbel()
    {
        var tree = Engine.GetMainLoop() as SceneTree; var host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var m = GD.Load<PackedScene>("res://assets/test_tore/rolltor_alu_3x3_mitte.glb").Instantiate<Node3D>(); host.AddChild(m);
        var nur = Modell(true); host.AddChild(nur);
        nur.SetMeta("extras", new Godot.Collections.Dictionary { ["braucht_strom"] = true, ["strom_fallback"] = "nein" });
        try
        {
            var iw = new InteractWorld(); var it = iw.CreateAnimated(m, "Rolltor"); var it2 = iw.CreateAnimated(nur, "Stahltor");
            bool modus = it.Mode == Power.DoorPower.Mode.StromOderKurbel && MathF.Abs(it.Turns - 15f) < 0.01f && MathF.Abs(it.SecPerTurn - 1.2f) < 0.01f && it2.Mode == Power.DoorPower.Mode.NurStrom;
            var blatt = (Node3D)m.FindChild("blatt", true, false); var kol = (Node3D)blatt.FindChildren("*", "StaticBody3D", true, false)[0];
            float y0 = kol.GlobalPosition.Y;
            // ohne Strom: Nur-Strom-Tor gesperrt, Kurbeltor kurbelt
            string hint = iw.Bedienen(it2); bool gesperrt = hint != null && it2.State == 0 && !it2.Anim.IsPlaying() && !it2.Cranking;
            string h1 = iw.Bedienen(it); bool kurbelt = h1 == null && it.Cranking && it.State == 0;
            for (int i = 0; i < 100; i++) iw.Tick(0.1f);   // 10 s = 8,3 Umdrehungen von 15
            bool halb = it.Cranking && it.State == 0 && MathF.Abs(it.Crank - 10f / 1.2f / 15f) < 0.01f; float yHalb = kol.GlobalPosition.Y;
            bool mitte = yHalb > y0 + 0.5f && yHalb < y0 + 2.4f;
            for (int i = 0; i < 100; i++) iw.Tick(0.1f);   // weitere 10 s → ganz offen
            bool offen = !it.Cranking && it.State == 1 && it.Crank >= 1f && kol.GlobalPosition.Y > y0 + 2.4f;
            iw.Bedienen(it); for (int i = 0; i < 250; i++) iw.Tick(0.1f); bool zu = it.State == 0 && it.Crank <= 0f && MathF.Abs(kol.GlobalPosition.Y - y0) < 0.05f;
            // mit Strom: Motor, beide Tore fahren per Clip
            iw.HasPower = _ => true; string h2 = iw.Bedienen(it2); bool motor = h2 == null && it2.State == 1 && it2.Anim.IsPlaying();
            return (modus && gesperrt && kurbelt && halb && mitte && offen && zu && motor,
                $"Modus aus Extras {modus}; Nur-Strom ohne Strom gesperrt {gesperrt}; Kurbel startet {kurbelt}; nach 10 s Fortschritt {it.Crank:0.00}→Blatt halb {mitte}; nach 20 s offen {offen}; zurückgekurbelt zu {zu}; mit Strom fährt Motor {motor}");
        }
        finally { host.RemoveChild(m); m.Free(); host.RemoveChild(nur); nur.Free(); }
    }
}
