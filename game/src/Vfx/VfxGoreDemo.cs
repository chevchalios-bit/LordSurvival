using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Inhalt für die Spiel-Vorschau des Technical Artist (game/assets/materials/spiel_vorschau.tscn, Lord-Regel 17:57):
///   godot --rendering-driver vulkan --path game res://assets/materials/spiel_vorschau.tscn -- --klasse LordSurvival.Vfx.VfxGoreDemo …
/// Baut drei AAB-Zombies mit Stümpfen (wie VfxVorschau 09c–g) um den Ursprung: Figur 0 ohne Kopf und linken Unterarm (geht),
/// Figur 1 ohne rechten Arm und rechtes Bein (kriecht), Figur 2 unversehrt als Vergleich.
/// Gibt für jeden Stumpf Lage, Achse und fertige --kamera-Angaben aus (nah, gegenlicht, seite, unten), damit jede Ansicht
/// der QS-Pflicht „Durchsicht und Löcher“ genau auf den Stumpf zielt. Aufruf zweistufig: erst ausgeben lassen, dann rendern.
/// </summary>
public partial class VfxGoreDemo : Node3D
{
    private const string Glb = "res://assets/vfx/_test/gore_vat_test.glb";
    private const string ShaderPath = "res://assets/vfx/_test/gore_test.gdshader";

    private readonly List<Node3D> _figs = new();

    public override void _Ready()
    {
        if (!ResourceLoader.Exists(Glb)) { GD.PrintErr("VFXDEMO: " + Glb + " fehlt"); return; }
        var scene = GD.Load<PackedScene>(Glb);
        var shader = GD.Load<Shader>(ShaderPath);
        string[] clips = { "gehen", "kriechen", "gehen" };
        float[] at = { 0.45f, 0.5f, 0.2f };
        int[] masks =
        {
            VfxGore.WithChildren(VfxGore.Head) | (1 << VfxGore.LowerArmL),
            VfxGore.WithChildren(VfxGore.ThighR) | VfxGore.WithChildren(VfxGore.UpperArmR),
            0,
        };
        float[] blood = { 0.7f, 0.85f, 0.3f };
        for (int k = 0; k < 3; k++)
        {
            var n = scene.Instantiate<Node3D>();
            AddChild(n);
            n.Position = new Vector3(-1.2f + k * 1.2f, 0, 0);
            _figs.Add(n);
            ApplyGore(n, shader, VfxGore.Pack(masks[k], blood[k]));
            HideLod1(n);
            if (FindPlayer(n) is { } ap && ap.HasAnimation(clips[k]))
            {
                ap.Play(clips[k]);
                ap.Seek(ap.GetAnimation(clips[k]).Length * at[k], true);
                ap.Pause();
            }
        }
        GetTree().CreateTimer(0.5).Timeout += Report;   // nach EnvController-Aufbau (Sonne steht)
    }

    /// <summary>Stumpflage und Kameras ausgeben (nach dem ersten Posen).</summary>
    private void Report()
    {
        var sun = FindEnv(GetTree().Root)?.Sun ?? FindSun(GetTree().Root);
        var toSun = sun != null ? sun.GlobalBasis.Z.Normalized() : new Vector3(0.3f, 0.8f, 0.5f).Normalized();
        GD.Print($"VFXDEMO SONNE {V(toSun)}");
        (int fig, string bone, string next, float off, string name)[] st =
        {
            (0, "neck_01", "head", 0.035f, "hals"),
            (0, "lowerarm_l", "hand_l", 0.0f, "unterarm"),
            (1, "upperarm_r", "lowerarm_r", 0.07f, "oberarm"),
            (1, "thigh_r", "calf_r", 0.15f, "bein"),
        };
        foreach (var s in st)
        {
            if (FindSkel(_figs[s.fig]) is not { } sk) continue;
            int b = sk.FindBone(s.bone), nb = sk.FindBone(s.next);
            if (b < 0 || nb < 0) continue;
            var h = sk.GlobalTransform * sk.GetBoneGlobalPose(b).Origin;
            var t = sk.GlobalTransform * sk.GetBoneGlobalPose(nb).Origin;
            var ax = (t - h).Normalized();
            var c = h + ax * s.off;                         // Schnittebene wie in kappen_neu.py
            float d = s.name == "unterarm" ? 0.32f : 0.45f;
            // nah: vor der Kappe, leicht von oben; gegenlicht: Sonne hinter dem Stumpf, Kamera schräg von unten;
            // seite: 90° zur Achse (Spalt zwischen Kappe und Haut/Stoff); unten: von unten in die Öffnung von Ärmel/Hosenbein
            var side = ax.Cross(Vector3.Up); if (side.Length() < 0.2f) side = ax.Cross(Vector3.Right); side = side.Normalized();
            var gl = (ax - toSun * 0.9f); gl.Y = Mathf.Min(gl.Y, -0.25f);
            var cams = new (string, Vector3)[]
            {
                ("nah", c + (ax + Vector3.Up * 0.25f).Normalized() * d),
                ("gegenlicht", c + gl.Normalized() * d),
                ("seite", c + (side + Vector3.Up * 0.5f + ax * 0.35f).Normalized() * d),
                ("unten", c + (ax * 0.6f + Vector3.Down).Normalized() * d),
            };
            GD.Print($"VFXDEMO STUMPF {s.name} {V(c)} achse {V(ax)}");
            foreach (var (cn, p0) in cams)
            {
                var p = p0; if (p.Y < 0.05f) p.Y = 0.05f;   // nicht unter den Boden (Figur 1 kriecht)
                GD.Print($"VFXDEMO KAMERA --kamera {s.name}_{cn}:{V(p)}:{V(c)}");
            }
        }
    }

    private static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###},{2:0.###}", v.X, v.Y, v.Z);

    private static LordSurvival.Env.EnvController FindEnv(Node n)
    {
        if (n is LordSurvival.Env.EnvController e) return e;
        foreach (var c in n.GetChildren()) if (FindEnv(c) is { } r) return r;
        return null;
    }

    private static DirectionalLight3D FindSun(Node n)
    {
        if (n is DirectionalLight3D d && d.Visible) return d;
        foreach (var c in n.GetChildren()) if (FindSun(c) is { } r && r.ShadowEnabled) return r;
        foreach (var c in n.GetChildren()) if (FindSun(c) is { } r) return r;
        return null;
    }

    private static Skeleton3D FindSkel(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) if (FindSkel(c) is { } r) return r;
        return null;
    }

    private static AnimationPlayer FindPlayer(Node n)
    {
        if (n is AnimationPlayer ap) return ap;
        foreach (var c in n.GetChildren()) if (FindPlayer(c) is { } r) return r;
        return null;
    }

    private static void HideLod1(Node n)
    {
        if (n is MeshInstance3D mi && (mi.Name.ToString().Contains("LOD1") || (mi.Mesh?.ResourceName ?? "").Contains("LOD1") || mi.Name.ToString().EndsWith("001"))) mi.Visible = false;
        foreach (var c in n.GetChildren()) HideLod1(c);
    }

    private static void ApplyGore(Node n, Shader shader, float packed)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                var src = mi.GetActiveMaterial(s) as BaseMaterial3D;
                var m = new ShaderMaterial { Shader = shader };
                m.SetShaderParameter("tex", src?.AlbedoTexture);
                if (src?.NormalTexture != null) { m.SetShaderParameter("nrm", src.NormalTexture); m.SetShaderParameter("has_nrm", true); }
                var ormTex = (src as OrmMaterial3D)?.OrmTexture ?? src?.RoughnessTexture ?? src?.AOTexture;
                if (ormTex != null) { m.SetShaderParameter("orm", ormTex); m.SetShaderParameter("has_orm", true); }
                m.SetShaderParameter("packed", packed);
                mi.SetSurfaceOverrideMaterial(s, m);
            }
        foreach (var c in n.GetChildren()) ApplyGore(c, shader, packed);
    }
}
