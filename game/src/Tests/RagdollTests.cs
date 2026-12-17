using System;
using Godot;
using LordSurvival.Physics;

namespace LordSurvival.Tests;

/// <summary>Ragdoll-Messfall (Master v19 Kap. 10f, Lord 17.12. „Nur Messfall jetzt“): Standard-Puppe und fester Pool echter Gelenk-Ragdolls.</summary>
public static partial class TestRunner
{
    /// <summary>Knochennamen des Testkörpers zm_mann_mittel (MakeHuman, UE-Mannequin-Schema, 53 Knochen ohne Finger hier gekürzt).</summary>
    private static readonly string[] MhBones =
    {
        "Root", "pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "head", "clavicle_l", "upperarm_l", "lowerarm_l", "hand_l",
        "clavicle_r", "upperarm_r", "lowerarm_r", "hand_r", "thigh_l", "calf_l", "foot_l", "ball_l", "thigh_r", "calf_r", "foot_r", "ball_r",
    };

    private static void RagdollStandardTest()
    {
        int n = RagdollStandard.Parts.Length;
        int[] bone = new int[n], end = new int[n];
        int missing = RagdollStandard.Resolve(s => Array.IndexOf(MhBones, s), bone, end);
        int missingOther = RagdollStandard.Resolve(s => s == "head" ? -1 : Array.IndexOf(MhBones, s), bone, end);
        var f = RagdollStandard.BodyFrame(new Vector3(0, 0.3f, 0.1f), 0.1f, out float len);
        var dir = new Vector3(0, 0.3f, 0.1f).Normalized();
        bool frameOk = f.Basis.Y.Normalized().Dot(dir) > 0.999f && MathF.Abs(len - (0.3162f + 0.1f)) < 1e-3f && f.Origin.IsEqualApprox(dir * len * 0.5f)
                       && MathF.Abs(f.Basis.Determinant() - 1f) < 1e-3f;
        float mass = RagdollStandard.TotalMass(1f), mass09 = RagdollStandard.TotalMass(0.9f);
        int cones = 0, hinges = 0; foreach (var p in RagdollStandard.Parts) { if (p.Joint == RagdollStandard.Joint.Cone) cones++; if (p.Joint == RagdollStandard.Joint.Hinge) hinges++; }
        Check("Ragdoll-Standardpuppe: 12 Teile über UE-Knochennamen, Körperrahmen entlang Knochen, Masse 65–80 kg, 11 Gelenke (10f)",
            n == 12 && missing == 0 && missingOther == 1 && frameOk && mass is > 65f and < 80f && MathF.Abs(mass09 / mass - 0.729f) < 1e-3f && cones + hinges == 11,
            $"Teile {n}, fehlend {missing} (ohne Kopf {missingOther}), Rahmen {frameOk}, Masse {mass:0.0} kg (×0,9: {mass09:0.0}), Kegel {cones}, Scharniere {hinges}");
    }

    private static void RagdollPoolLive()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) { Check("Ragdoll-Pool im Baum", false, "kein SceneTree"); return; }
        Node host = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        var body = GD.Load<PackedScene>("res://assets/zombies/ragdoll_test/zm_mann_mittel_ragdoll.glb");
        if (body == null) { Check("Ragdoll-Pool im Baum", false, "Testkörper fehlt (--import?)"); return; }
        var pool = new RagdollPool { Cap = 3, Body = body, SpawnsPerFrame = 2, MaxLife = 2f };
        host.AddChild(pool);
        bool built = pool.Built == 3 && pool.MissingParts == 0 && pool.BodyCount(0) == 12 && pool.BodyCount(2) == 12;
        var imp = new Vector3(0, 0, 140);
        bool req = pool.Request(new Vector3(0, 0, 0), 0, imp, 2f, 2) & pool.Request(new Vector3(3, 0, 0), 0, imp, 5f)
                   & pool.Request(new Vector3(6, 0, 0), 0, imp, 8f) & pool.Request(new Vector3(9, 0, 0), 0, imp, 1f);
        bool far = !pool.Request(new Vector3(90, 0, 0), 0, imp, 90f);   // über MaxDist → abgelehnt, ohne Warteschlange
        pool.Tick(0.008f, Vector3.Zero);
        bool throttle = pool.Spawned == 2 && pool.Pending == 2 && pool.Active == 2;
        pool.Tick(0.008f, Vector3.Zero);
        // vierter Auftrag (1 m) verdrängt die fernste Puppe (8 m) – Pool bleibt bei 3
        bool full = pool.Spawned == 4 && pool.Pending == 0 && pool.Active == 3;
        bool sim = pool.IsSimulating(0) && pool.IsSimulating(1) && pool.IsSimulating(2);
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 600; k++) pool.Tick(0.008f, Vector3.Zero);   // 4,8 s > MaxLife → alle frei
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        bool freed = pool.Active == 0 && !pool.IsBusy(0) && !pool.IsSimulating(0);
        host.RemoveChild(pool); pool.Free();
        Check("Ragdoll-Pool: Testkörper mit 12 Gelenkteilen je Puppe, Deckel 2 Starts je Schritt, Verdrängung der fernsten, Ferne abgelehnt, Freigabe nach Lebensdauer, 0 B je Schritt (10f)",
            built && req && far && throttle && full && sim && freed && alloc == 0,
            $"gebaut {built} (fehlend {pool.MissingParts}), Deckel {throttle}, voll/Verdrängung {full}, simuliert {sim}, fern abgelehnt {far}, frei {freed}, {alloc} B in 600 Schritten");
    }
}
