using System;
using Godot;

namespace LordSurvival.Actors;

/// <summary>
/// Zeichnet alle Zombies gebündelt über ein MultiMesh (Kapitel 10e "GPU": gleiche Modelle gebündelt,
/// entfernte und unsichtbare Figuren auslassen). Ein Draw-Call für die gesamte Menge.
/// </summary>
public partial class ZombieRenderer : MultiMeshInstance3D
{
    public float DrawDistance = 650f;
    public int VisibleCount { get; private set; }
    private ZombieSim _sim;
    private float[] _buf, _send;
    private static readonly Color[] Clothes =
    {
        new(0.30f, 0.32f, 0.36f), new(0.42f, 0.38f, 0.32f), new(0.25f, 0.28f, 0.22f), new(0.45f, 0.20f, 0.18f),
        new(0.18f, 0.22f, 0.30f), new(0.50f, 0.48f, 0.44f), new(0.33f, 0.25f, 0.18f), new(0.22f, 0.22f, 0.22f),
    };

    public void Init(ZombieSim sim, Mesh mesh)
    {
        _sim = sim;
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = 512,
            VisibleInstanceCount = 0,
        };
        _buf = new float[512 * 16];
        CastShadow = ShadowCastingSetting.On;
        // große Ausdehnung, damit das Bündel nicht als Ganzes weggeschnitten wird
        CustomAabb = new Aabb(new Vector3(-1, -1, -1), new Vector3(2, 2, 2));
    }

    public void Refresh(Camera3D cam)
    {
        if (_sim == null) return;
        var cp = cam.GlobalPosition;
        var cf = -cam.GlobalTransform.Basis.Z;
        float d2max = DrawDistance * DrawDistance;
        int n = 0;
        float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free) continue;
            float dx = _sim.X[i] - cp.X, dz = _sim.Z[i] - cp.Z, dy = _sim.Y[i] - cp.Y;
            float d2 = dx * dx + dz * dz;
            if (d2 > d2max) continue;
            // grobe Sichtkegel-Prüfung mit Rand (Schatten hinter dem Spieler bleiben in der Nähe erhalten)
            if (d2 > 900f && (dx * cf.X + dy * cf.Y + dz * cf.Z) < -0.2f * MathF.Sqrt(d2 + dy * dy)) continue;

            float a = _sim.Anim[i];
            float moving = MathF.Min(1f, _sim.Moving[i]);
            float sway = MathF.Sin(a * 2.2f) * (0.05f + 0.06f * moving);
            float lean = _sim.State[i] == ZState.Chase ? 0.22f : 0.07f;
            float bob = MathF.Abs(MathF.Sin(a * 2.2f)) * 0.05f * moving;
            float s = _sim.Scale[i];
            var basis = new Basis(Vector3.Up, _sim.Heading[i]) * new Basis(Vector3.Right, lean) * new Basis(Vector3.Forward, sway);
            basis = basis.Scaled(new Vector3(s, s, s));
            if (n * 16 >= _buf.Length) Array.Resize(ref _buf, _buf.Length * 2);
            minX = MathF.Min(minX, _sim.X[i]); maxX = MathF.Max(maxX, _sim.X[i]); minZ = MathF.Min(minZ, _sim.Z[i]); maxZ = MathF.Max(maxZ, _sim.Z[i]);
            minY = MathF.Min(minY, _sim.Y[i]); maxY = MathF.Max(maxY, _sim.Y[i]);
            int o = n * 16;
            _buf[o + 0] = basis.X.X; _buf[o + 1] = basis.Y.X; _buf[o + 2] = basis.Z.X; _buf[o + 3] = _sim.X[i];
            _buf[o + 4] = basis.X.Y; _buf[o + 5] = basis.Y.Y; _buf[o + 6] = basis.Z.Y; _buf[o + 7] = _sim.Y[i] + bob;
            _buf[o + 8] = basis.X.Z; _buf[o + 9] = basis.Y.Z; _buf[o + 10] = basis.Z.Z; _buf[o + 11] = _sim.Z[i];
            var col = Clothes[_sim.Tint[i] & 7];
            float v = 0.8f + (_sim.Tint[i] >> 3) / 31f * 0.4f;
            _buf[o + 12] = col.R * v; _buf[o + 13] = col.G * v; _buf[o + 14] = col.B * v; _buf[o + 15] = 1f;
            n++;
        }
        VisibleCount = n;
        // Puffergröße in 512er-Stufen: nur so viel übertragen, wie gebraucht wird
        int cap = Math.Max(512, (n + 511) / 512 * 512);
        if (cap != Multimesh.InstanceCount && (cap > Multimesh.InstanceCount || cap < Multimesh.InstanceCount - 1024))
            Multimesh.InstanceCount = cap;
        cap = Multimesh.InstanceCount;
        if (_send == null || _send.Length != cap * 16) _send = new float[cap * 16];
        Array.Copy(_buf, _send, Math.Min(n * 16, _send.Length));
        RenderingServer.MultimeshSetBuffer(Multimesh.GetRid(), _send);
        Multimesh.VisibleInstanceCount = Math.Min(n, cap);
        // enge Hülle der sichtbaren Figuren, damit Kamera- und Schatten-Culling greifen
        if (n > 0) CustomAabb = new Aabb(new Vector3(minX - 2, minY - 1, minZ - 2), new Vector3(maxX - minX + 4, maxY - minY + 4, maxZ - minZ + 4));
    }
}
