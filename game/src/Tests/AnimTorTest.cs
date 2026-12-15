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
        yield return ("Animierte Tore: Clip open/close, Blatt-Kollision bewegt sich mit, Laden springt in Stellung, Modell ohne Clip bleibt unberührt", r.Item1, r.Item2);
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
}
