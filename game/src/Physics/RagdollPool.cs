using System;
using System.Diagnostics;
using Godot;

namespace LordSurvival.Physics;

/// <summary>
/// Standard-Puppe für Zombie-Ragdolls (Master v19 Kap. 10f, Plan 17.12.): 12 Körper, 11 Gelenke, gefunden über die
/// UE-Mannequin-Knochennamen (MakeHuman-Testkörper, AAB, MetaHuman). Unabhängig vom Modell: Längen kommen aus der
/// Ruhelage des Skeletts, Dicken skaliert mit der Körpergröße. Reine Daten und Rechnung, ohne Engine testbar.
/// Gelenkrichtungen und -grenzen sind Startwerte für den Messfall; Feinschliff mit den End-Zombies (Stufe B).
/// </summary>
public static class RagdollStandard
{
    public enum Form : byte { Box, Capsule, Sphere }
    public enum Joint : byte { Root, Cone, Hinge }

    /// <summary>Ein Körperteil: Knochen, Endknochen (Länge), Verlängerung über das Ende hinaus (Hand/Fuß), Form, Dicke/Breite/Tiefe bei 1,75 m,
    /// Masse in kg bei 70 kg, Gelenk zum Elternteil mit Grenzen in Grad (Kegel: Schwenk/Verdrehung; Scharnier: unten/oben).</summary>
    public readonly record struct Part(string Name, string Bone, string End, float Extend, Form Form, float R, float W, float D, float Mass, Joint Joint, float A, float B);

    public static readonly Part[] Parts =
    {
        new("becken",          "pelvis",      "spine_02",   0f,    Form.Box,     0f,    0.34f, 0.22f, 11f,  Joint.Root,  0,   0),
        new("bauch",           "spine_02",    "spine_03",   0f,    Form.Box,     0f,    0.30f, 0.20f, 8f,   Joint.Cone,  20,  15),
        new("brust",           "spine_03",    "neck_01",    0f,    Form.Box,     0f,    0.36f, 0.22f, 14f,  Joint.Cone,  20,  15),
        new("kopf",            "head",        "",           0f,    Form.Sphere,  0.11f, 0f,    0f,    5f,   Joint.Cone,  40,  40),
        new("oberarm_l",       "upperarm_l",  "lowerarm_l", 0f,    Form.Capsule, 0.055f,0f,    0f,    2.5f, Joint.Cone,  80,  40),
        new("unterarm_l",      "lowerarm_l",  "hand_l",     0.10f, Form.Capsule, 0.045f,0f,    0f,    2f,   Joint.Hinge, -5,  145),
        new("oberarm_r",       "upperarm_r",  "lowerarm_r", 0f,    Form.Capsule, 0.055f,0f,    0f,    2.5f, Joint.Cone,  80,  40),
        new("unterarm_r",      "lowerarm_r",  "hand_r",     0.10f, Form.Capsule, 0.045f,0f,    0f,    2f,   Joint.Hinge, -5,  145),
        new("oberschenkel_l",  "thigh_l",     "calf_l",     0f,    Form.Capsule, 0.08f, 0f,    0f,    8f,   Joint.Cone,  60,  20),
        new("unterschenkel_l", "calf_l",      "foot_l",     0.08f, Form.Capsule, 0.055f,0f,    0f,    4.5f, Joint.Hinge, -140, 5),
        new("oberschenkel_r",  "thigh_r",     "calf_r",     0f,    Form.Capsule, 0.08f, 0f,    0f,    8f,   Joint.Cone,  60,  20),
        new("unterschenkel_r", "calf_r",      "foot_r",     0.08f, Form.Capsule, 0.055f,0f,    0f,    4.5f, Joint.Hinge, -140, 5),
    };

    /// <summary>Knochenindex je Teil (-1 = fehlt). Gibt die Zahl der fehlenden Teile zurück; Endknochen fehlt → Teil fehlt nicht (Kugel/Mindestlänge).</summary>
    public static int Resolve(Func<string, int> find, int[] bone, int[] end)
    {
        int missing = 0;
        for (int i = 0; i < Parts.Length; i++)
        {
            bone[i] = find(Parts[i].Bone);
            end[i] = Parts[i].End.Length > 0 ? find(Parts[i].End) : -1;
            if (bone[i] < 0) missing++;
        }
        return missing;
    }

    /// <summary>Lage des Körpers im Knochenraum: Mitte zwischen Knochen und Ende (plus Verlängerung), Y-Achse entlang des Knochens.
    /// toEnd = Ende im Knochenraum (Ruhelage). Ohne Ende (Kopf): 0,1 m entlang Knochen-Y.</summary>
    public static Transform3D BodyFrame(Vector3 toEnd, float extend, out float length)
    {
        if (toEnd.LengthSquared() < 1e-6f) toEnd = new Vector3(0, 0.2f, 0);
        var y = toEnd.Normalized();
        var full = toEnd + y * extend;
        length = full.Length();
        var helper = MathF.Abs(y.Dot(Vector3.Forward)) > 0.9f ? Vector3.Right : Vector3.Forward;
        var x = helper.Cross(y).Normalized();
        var z = x.Cross(y).Normalized();
        return new Transform3D(new Basis(x, y, z), full * 0.5f);
    }

    /// <summary>Gesamtmasse der Puppe (kg) bei Skalierung s der Körpergröße (Masse ∝ s³).</summary>
    public static float TotalMass(float s) { float m = 0; foreach (var p in Parts) m += p.Mass; return m * s * s * s; }
}

/// <summary>Auftrag für eine neue Puppe (feste Warteschlange, keine Belegung je Bild).</summary>
public struct RagdollRequest { public Vector3 At; public float Yaw; public Vector3 Impulse; public int Part; public float Dist; }

/// <summary>
/// Fester Pool echter Gelenk-Ragdolls (Jolt, PhysicalBoneSimulator3D) für den Messfall (Lord 17.12. „Nur Messfall jetzt“).
/// Alle Puppen entstehen einmal beim Aufbau; Start/Ende tauschen nur Lage und Simulation. Höchstens SpawnsPerFrame neue Puppen
/// je Physikschritt (Explosion ohne Spitze), Rest wartet in der Schlange. Platzwahl wie BodyPool (PoolPolicy: frei, schlafend, fernste).
/// Ruht eine Puppe RestSec lang, zählt sie als schlafend (Jolt schläft, kostet ~0) und darf verdrängt werden; nach MaxLife frei.
/// Standbild und Wechsel zur VAT-Liegepose sind Stufe A (Plan), hier nicht gebaut.
/// </summary>
public partial class RagdollPool : Node3D
{
    public int Cap = 30;
    public PackedScene Body;
    public float MaxDist = 40f, MaxLife = 8f, RestSec = 1.0f;
    public int SpawnsPerFrame = 4;
    public uint Layer = 1u << 10, Mask = 1u | (1u << 10);
    /// <summary>Spielerlage für Abstand/Verdrängung; gesetzt → der Pool tickt selbst im Physikschritt.</summary>
    public Node3D Player;

    private const int P = 12;
    private Node3D[] _root;
    private Skeleton3D[] _skel;
    private PhysicalBoneSimulator3D[] _sim;
    private PhysicalBone3D[] _bones;   // Platz × P
    private bool[] _busy, _sleep;
    private float[] _dist, _age, _still;
    private readonly RagdollRequest[] _queue = new RagdollRequest[64];
    private int _qHead, _qCount;
    private Godot.Collections.Array<StringName> _names;

    public int Active { get; private set; }
    public int Awake { get; private set; }
    public int Built { get; private set; }
    public int MissingParts { get; private set; }
    public long Spawned, Denied, Slept, Queued;
    /// <summary>Eigene Skriptzeit dieses Pools (ms, aufsummiert seit letztem Abholen) für den Messkopf.</summary>
    public double ScriptMs;

    public override void _Ready()
    {
        if (Body == null || Cap <= 0) return;
        _root = new Node3D[Cap]; _skel = new Skeleton3D[Cap]; _sim = new PhysicalBoneSimulator3D[Cap]; _bones = new PhysicalBone3D[Cap * P];
        _busy = new bool[Cap]; _sleep = new bool[Cap]; _dist = new float[Cap]; _age = new float[Cap]; _still = new float[Cap];
        _names = new Godot.Collections.Array<StringName>();
        for (int i = 0; i < Cap; i++) Build(i);
    }

    private void Build(int i)
    {
        var root = Body.Instantiate<Node3D>();
        root.Name = $"Puppe{i}"; root.Visible = false;
        AddChild(root);
        var skel = FindSkeleton(root);
        if (skel == null) { root.QueueFree(); return; }
        var sim = new PhysicalBoneSimulator3D { Name = "Simulation", Active = false };
        skel.AddChild(sim);
        int[] bone = new int[P], end = new int[P];
        MissingParts = RagdollStandard.Resolve(n => skel.FindBone(n), bone, end);
        // Körpergröße aus der Ruhelage (Kopf über Becken), Standard 1,75 m
        float scale = 1f;
        int head = skel.FindBone("head");
        if (head >= 0) { float h = skel.GetBoneGlobalRest(head).Origin.Y + 0.12f; if (h > 0.5f) scale = h / 1.75f; }
        for (int k = 0; k < P; k++)
        {
            var part = RagdollStandard.Parts[k];
            if (bone[k] < 0) continue;
            var toEnd = end[k] >= 0 ? skel.GetBoneGlobalRest(bone[k]).AffineInverse() * skel.GetBoneGlobalRest(end[k]).Origin : Vector3.Zero;
            var frame = RagdollStandard.BodyFrame(toEnd, part.Extend * scale, out float len);
            var pb = new PhysicalBone3D
            {
                Name = part.Name, Mass = part.Mass * scale * scale * scale,
                Friction = 0.8f, Bounce = 0.02f, LinearDamp = 0.1f, AngularDamp = 0.8f, CanSleep = true,
                CollisionLayer = Layer, CollisionMask = Mask,
                BodyOffset = new Transform3D(Basis.Identity, frame.Origin),
            };
            Shape3D shape = part.Form switch
            {
                RagdollStandard.Form.Box => new BoxShape3D { Size = new Vector3(part.W * scale, MathF.Max(0.08f, len), part.D * scale) },
                RagdollStandard.Form.Sphere => new SphereShape3D { Radius = part.R * scale },
                _ => new CapsuleShape3D { Radius = part.R * scale, Height = MathF.Max(len, part.R * scale * 2.05f) },
            };
            pb.AddChild(new CollisionShape3D { Shape = shape, Transform = new Transform3D(frame.Basis, Vector3.Zero) });
            // Gelenk am Knochenursprung (relativ zum Körper), Scharnierachse = Knochen-X (Z des Gelenkrahmens → X)
            var jb = part.Joint == RagdollStandard.Joint.Hinge ? new Basis(Vector3.Up, MathF.PI * 0.5f) : Basis.Identity;
            pb.JointOffset = new Transform3D(jb, -frame.Origin);
            switch (part.Joint)
            {
                case RagdollStandard.Joint.Cone:
                    pb.JointType = PhysicalBone3D.JointTypeEnum.Cone;
                    pb.Set("joint_constraints/swing_span", part.A);
                    pb.Set("joint_constraints/twist_span", part.B);
                    break;
                case RagdollStandard.Joint.Hinge:
                    pb.JointType = PhysicalBone3D.JointTypeEnum.Hinge;
                    pb.Set("joint_constraints/angular_limit_enabled", true);
                    pb.Set("joint_constraints/angular_limit_lower", part.A);
                    pb.Set("joint_constraints/angular_limit_upper", part.B);
                    break;
                default: pb.JointType = PhysicalBone3D.JointTypeEnum.None; break;
            }
            pb.Set("bone_name", part.Bone);
            sim.AddChild(pb);
            _bones[i * P + k] = pb;
        }
        // Teile derselben Puppe stoßen sich nicht (stabil, billiger); andere Puppen und die Welt schon
        for (int a = 0; a < P; a++)
            for (int b = a + 1; b < P; b++)
                if (_bones[i * P + a] != null && _bones[i * P + b] != null) _bones[i * P + a].AddCollisionExceptionWith(_bones[i * P + b]);
        _root[i] = root; _skel[i] = skel; _sim[i] = sim;
        Built++;
    }

    private static Skeleton3D FindSkeleton(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) { var r = FindSkeleton(c); if (r != null) return r; }
        return null;
    }

    /// <summary>Neue Puppe anfordern (Warteschlange, Start im nächsten Physikschritt). part = Index in RagdollStandard.Parts für den Stoß (-1 = Becken).</summary>
    public bool Request(Vector3 at, float yaw, Vector3 impulse, float dist, int part = -1)
    {
        if (_root == null || dist > MaxDist || _qCount == _queue.Length) { Denied++; return false; }
        _queue[(_qHead + _qCount) % _queue.Length] = new RagdollRequest { At = at, Yaw = yaw, Impulse = impulse, Part = part, Dist = dist };
        _qCount++; Queued++;
        return true;
    }

    public int Pending => _qCount;

    private bool Start(in RagdollRequest r)
    {
        int i = PoolPolicy.Pick(_busy, _dist, _sleep, r.Dist);
        if (i < 0 || _skel[i] == null) { Denied++; return false; }
        if (_busy[i]) Stop(i);
        var root = _root[i];
        root.GlobalTransform = new Transform3D(new Basis(Vector3.Up, r.Yaw), r.At);
        _skel[i].ResetBonePoses();
        root.Visible = true;
        _sim[i].Active = true;
        _sim[i].PhysicalBonesStartSimulation(_names);
        int k = r.Part >= 0 && r.Part < P && _bones[i * P + r.Part] != null ? r.Part : 0;
        // Stoß auf das getroffene Teil, ein Drittel auf das Becken (der Körper geht mit)
        _bones[i * P + k]?.ApplyCentralImpulse(r.Impulse * 0.67f);
        _bones[i * P]?.ApplyCentralImpulse(r.Impulse * 0.33f);
        _busy[i] = true; _sleep[i] = false; _dist[i] = r.Dist; _age[i] = 0; _still[i] = 0;
        Spawned++;
        return true;
    }

    private void Stop(int i)
    {
        _sim[i].PhysicalBonesStopSimulation();
        _sim[i].Active = false;
        _root[i].Visible = false;
        _busy[i] = false; _sleep[i] = false;
    }

    public void Release(int i) { if (_root != null && (uint)i < (uint)Cap && _busy[i]) Stop(i); }

    /// <summary>Je Physikschritt: Warteschlange abarbeiten (gedeckelt), Ruhe/Alter prüfen. player = Spielerlage für Abstand.</summary>
    public void Tick(float dt, Vector3 player)
    {
        if (_root == null) return;
        long t0 = Stopwatch.GetTimestamp();
        for (int n = 0; n < SpawnsPerFrame && _qCount > 0; n++)
        {
            Start(_queue[_qHead]);
            _qHead = (_qHead + 1) % _queue.Length; _qCount--;
        }
        int act = 0, awake = 0;
        for (int i = 0; i < Cap; i++)
        {
            if (!_busy[i]) continue;
            _age[i] += dt;
            var pelvis = _bones[i * P];
            if (pelvis != null) _dist[i] = pelvis.GlobalPosition.DistanceTo(player);
            if (!_sleep[i])
            {
                bool still = true;
                for (int k = 0; k < P && still; k++)
                {
                    var b = _bones[i * P + k];
                    if (b != null && b.LinearVelocity.LengthSquared() > 0.02f) still = false;
                }
                _still[i] = still ? _still[i] + dt : 0f;
                if (_still[i] >= RestSec) { _sleep[i] = true; Slept++; }
            }
            if (_age[i] > MaxLife || _dist[i] > MaxDist * 1.5f) { Stop(i); continue; }
            act++; if (!_sleep[i]) awake++;
        }
        Active = act; Awake = awake;
        ScriptMs += (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
    }

    public override void _PhysicsProcess(double delta) { if (Player != null) Tick((float)delta, Player.GlobalPosition); }

    /// <summary>Lage des Beckens einer belegten Puppe (Test/Messkopf).</summary>
    public Vector3 PelvisPos(int i) => _bones[i * P]?.GlobalPosition ?? Vector3.Zero;
    public bool IsBusy(int i) => _busy != null && (uint)i < (uint)Cap && _busy[i];
    public bool IsSimulating(int i) => _sim != null && _sim[i] != null && _sim[i].IsSimulatingPhysics();
    public int BodyCount(int i) { int n = 0; for (int k = 0; k < P; k++) if (_bones[i * P + k] != null) n++; return n; }
}
