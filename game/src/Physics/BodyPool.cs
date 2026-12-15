using System;
using Godot;

namespace LordSurvival.Physics;

/// <summary>Auswahl des Platzes im Körperpool (reine Rechnung, ohne Engine testbar): frei, sonst weiter entfernte als der neue, sonst keiner.</summary>
public static class PoolPolicy
{
    /// <summary>Gibt den Platz zurück, den der neue Körper (Abstand newDist zum Spieler) belegen darf, sonst -1.
    /// busy[i] = Platz belegt, dist[i] = Abstand des Belegers, sleeping[i] = schläft schon (wird zuerst verdrängt).</summary>
    public static int Pick(ReadOnlySpan<bool> busy, ReadOnlySpan<float> dist, ReadOnlySpan<bool> sleeping, float newDist)
    {
        int far = -1; float fd = newDist;
        for (int i = 0; i < busy.Length; i++)
        {
            if (!busy[i]) return i;
            if (sleeping[i]) { far = i; fd = float.MaxValue; continue; }
            if (fd != float.MaxValue && dist[i] > fd) { far = i; fd = dist[i]; }
        }
        return far;
    }
}

/// <summary>
/// Fester Pool von Jolt-Starrkörpern für Ragdoll-Puppen (nur die nächsten Toten, feste Obergrenze, Master v19 Kap. 10f)
/// und Trümmer (Kap. 04d) mit Schlafmodus: ruhender Körper wird eingefroren und nach Ruhezeit freigegeben (0 Rechenlast).
/// Zombies selbst bleiben ohne Physikkörper (VAT); die Puppe trägt nur Lage und Neigung der Leiche, bis sie schläft.
/// Alle Körper entstehen einmal beim Aufbau, im Betrieb wird nichts angelegt.
/// </summary>
public partial class BodyPool : Node3D, IPoolView
{
    public int Cap = 8;
    /// <summary>Sichtbares Netz je Körper (Trümmerbrocken); null = unsichtbar, die Darstellung liest nur die Lage (Leichen über ZombieRenderer).</summary>
    public Mesh Look;
    /// <summary>Kippen sperren (nur Verschieben und Drehen um die Hochachse): die VAT-Leiche liegt schon flach, die Puppe trägt Lage und Blickrichtung.</summary>
    public bool LockTilt;
    public float RestSec = 1.5f, MaxLife = 12f, MaxDist = 40f;
    public Shape3D Shape;
    public float Mass = 70f;
    public uint Layer = 1u << 9;

    private RigidBody3D[] _b;
    private MeshInstance3D[] _m;
    private bool[] _busy, _sleep;
    private int[] _owner;
    private float[] _dist, _age, _still;
    public int Active { get; private set; }
    public long Spawned, Denied, Slept;

    public override void _Ready()
    {
        _b = new RigidBody3D[Cap]; _busy = new bool[Cap]; _sleep = new bool[Cap];
        _dist = new float[Cap]; _age = new float[Cap]; _still = new float[Cap]; _owner = new int[Cap]; _m = new MeshInstance3D[Cap];
        for (int i = 0; i < Cap; i++)
        {
            var b = new RigidBody3D
            {
                Freeze = true, FreezeMode = RigidBody3D.FreezeModeEnum.Static, Visible = false, Mass = Mass,
                CollisionLayer = Layer, CollisionMask = 1, CanSleep = true, LinearDamp = 0.2f, AngularDamp = 1.5f,
                AxisLockAngularX = LockTilt, AxisLockAngularZ = LockTilt,
                Name = $"Koerper{i}", PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.9f, Bounce = 0.05f },
            };
            b.AddChild(new CollisionShape3D { Shape = Shape ?? new CapsuleShape3D { Radius = 0.25f, Height = 1.6f } });
            if (Look != null) { _m[i] = new MeshInstance3D { Mesh = Look, CastShadow = GeometryInstance3D.ShadowCastingSetting.On }; b.AddChild(_m[i]); }
            AddChild(b); _b[i] = b; _owner[i] = -1;
        }
    }

    /// <summary>Körper starten. dist = Abstand zum Spieler; zu weit weg oder Pool voll mit näheren → -1 (Leiche bleibt die VAT-Animation).</summary>
    public int Spawn(Vector3 at, Basis basis, Vector3 impulse, float dist, int owner = -1, Material look = null)
    {
        if (_b == null || dist > MaxDist) { Denied++; return -1; }
        int i = PoolPolicy.Pick(_busy, _dist, _sleep, dist);
        if (i < 0) { Denied++; return -1; }
        var b = _b[i];
        b.Freeze = false; b.Visible = true;
        b.GlobalTransform = new Transform3D(basis, at);
        b.LinearVelocity = Vector3.Zero; b.AngularVelocity = Vector3.Zero;
        b.ApplyCentralImpulse(impulse);
        if (_m[i] != null) _m[i].MaterialOverride = look;
        _owner[i] = owner;
        _busy[i] = true; _sleep[i] = false; _dist[i] = dist; _age[i] = 0; _still[i] = 0;
        Spawned++; Recount();
        return i;
    }

    public Transform3D PoseOf(int i) => _b[i].GlobalTransform;
    public bool IsBusy(int i) => _b != null && (uint)i < (uint)Cap && _busy[i];
    public int Owner(int i) => _owner[i];
    public Vector3 Pos(int i) => _b[i].GlobalPosition;
    /// <summary>Blickrichtung wie ZombieSim.Heading (Basis(Up, h) dreht +Z nach (sin h, 0, cos h)).</summary>
    public float Yaw(int i) { var z = _b[i].GlobalTransform.Basis.Z; return MathF.Atan2(z.X, z.Z); }

    /// <summary>Je Takt aufrufen. Ruht ein Körper RestSec lang (Jolt-Schlaf oder kaum Geschwindigkeit), friert er ein; nach MaxLife wird er frei.</summary>
    public void Tick(float dt, Vector3 player)
    {
        if (_b == null) return;
        for (int i = 0; i < Cap; i++)
        {
            if (!_busy[i]) continue;
            var b = _b[i];
            _age[i] += dt;
            _dist[i] = b.GlobalPosition.DistanceTo(player);
            if (!_sleep[i])
            {
                bool still = b.Sleeping || (b.LinearVelocity.LengthSquared() < 0.01f && b.AngularVelocity.LengthSquared() < 0.04f);
                _still[i] = still ? _still[i] + dt : 0f;
                if (_still[i] >= RestSec) { b.Freeze = true; _sleep[i] = true; Slept++; }
            }
            if (_age[i] > MaxLife) Release(i);
        }
        Recount();
    }

    public void Release(int i) { if (_b == null || (uint)i >= (uint)Cap || !_busy[i]) return; _b[i].Freeze = true; _b[i].Visible = false; _busy[i] = false; _sleep[i] = false; _owner[i] = -1; Recount(); }

    private void Recount() { int n = 0; for (int k = 0; k < Cap; k++) if (_busy[k]) n++; Active = n; }
}
