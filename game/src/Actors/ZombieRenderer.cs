using System;
using Godot;

namespace LordSurvival.Actors;

/// <summary>
/// Zeichnet alle Zombies gebündelt über ein MultiMesh (Kapitel 10e "GPU": gleiche Modelle gebündelt,
/// entfernte und unsichtbare Figuren auslassen). Zwei Draw-Calls für die gesamte Menge: volles Modell bis 45 m, einfache Stufe dahinter.
/// </summary>
public partial class ZombieRenderer : MultiMeshInstance3D
{
    public float DrawDistance = 650f;
    public float NearDistance = 45f;          // bis hier volles Modell, dahinter die einfache Stufe
    public int FarCount { get; private set; }
    public int CorpsesDrawn { get; private set; }
    private MultiMeshInstance3D _far;
    private float[] _fbuf, _fsend;
    public int VisibleCount { get; private set; }
    private ZombieSim _sim;
    private float[] _buf, _send;
    // Gang-Phase begrenzt (Genauigkeit im Shader), Vielfaches der Schrittperiode 2π/2,2
    private const float AnimWrap = MathF.Tau / 2.2f * 40f;
    private static readonly Color[] Clothes =
    {
        new(0.30f, 0.32f, 0.36f), new(0.42f, 0.38f, 0.32f), new(0.25f, 0.28f, 0.22f), new(0.45f, 0.20f, 0.18f),
        new(0.18f, 0.22f, 0.30f), new(0.50f, 0.48f, 0.44f), new(0.33f, 0.25f, 0.18f), new(0.22f, 0.22f, 0.22f),
    };

    private static MultiMesh MakeMulti(Mesh mesh) => new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseCustomData = true,
        Mesh = mesh,
        InstanceCount = 2048,
        VisibleInstanceCount = 0,
    };

    public void Init(ZombieSim sim, Mesh mesh, Mesh farMesh = null)
    {
        _sim = sim;
        Multimesh = MakeMulti(mesh);
        _buf = new float[2048 * 16];
        _fbuf = new float[2048 * 16];
        _far = new MultiMeshInstance3D { Multimesh = MakeMulti(farMesh ?? mesh), CastShadow = ShadowCastingSetting.On, TopLevel = true };
        AddChild(_far);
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
        int n = 0, nf = 0; CorpsesDrawn = 0;
        float fminX = float.MaxValue, fminY = float.MaxValue, fminZ = float.MaxValue, fmaxX = float.MinValue, fmaxY = float.MinValue, fmaxZ = float.MinValue;
        float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free) continue;
            float dx = _sim.X[i] - cp.X, dz = _sim.Z[i] - cp.Z, dy = _sim.Y[i] - cp.Y;
            float d2 = dx * dx + dz * dz;
            if (d2 > d2max) continue;
            // grobe Sichtkegel-Prüfung mit Rand (Schatten hinter dem Spieler bleiben in der Nähe erhalten)
            if (d2 > 900f && (dx * cf.X + dy * cf.Y + dz * cf.Z) < -0.2f * MathF.Sqrt(d2 + dy * dy)) continue;

            // Haltung und Gang entstehen im Shader (zombie.gdshader); hier nur Richtung, Größe und Zustand
            float s = _sim.Scale[i];
            var basis = new Basis(Vector3.Up, _sim.Heading[i]).Scaled(new Vector3(s, s, s));
            bool far = d2 > NearDistance * NearDistance;
            ref float[] tb = ref far ? ref _fbuf : ref _buf;
            int slot = far ? nf : n;
            if (slot * 16 >= tb.Length) Array.Resize(ref tb, tb.Length * 2);
            if (far) { fminX = MathF.Min(fminX, _sim.X[i]); fmaxX = MathF.Max(fmaxX, _sim.X[i]); fminZ = MathF.Min(fminZ, _sim.Z[i]); fmaxZ = MathF.Max(fmaxZ, _sim.Z[i]); fminY = MathF.Min(fminY, _sim.Y[i]); fmaxY = MathF.Max(fmaxY, _sim.Y[i]); }
            else {
            minX = MathF.Min(minX, _sim.X[i]); maxX = MathF.Max(maxX, _sim.X[i]); minZ = MathF.Min(minZ, _sim.Z[i]); maxZ = MathF.Max(maxZ, _sim.Z[i]);
            minY = MathF.Min(minY, _sim.Y[i]); maxY = MathF.Max(maxY, _sim.Y[i]);
            }
            int o = slot * 16;
            tb[o + 0] = basis.X.X; tb[o + 1] = basis.Y.X; tb[o + 2] = basis.Z.X; tb[o + 3] = _sim.X[i];
            tb[o + 4] = basis.X.Y; tb[o + 5] = basis.Y.Y; tb[o + 6] = basis.Z.Y; tb[o + 7] = _sim.Y[i];
            tb[o + 8] = basis.X.Z; tb[o + 9] = basis.Y.Z; tb[o + 10] = basis.Z.Z; tb[o + 11] = _sim.Z[i];
            int flags = (_sim.State[i] == ZState.Chase ? 1 : 0) + (_sim.Sleep[i] != 0 ? 2 : 0);
            float atk = Math.Clamp(_sim.AttackCd[i] / 1.25f, 0f, 0.99f);
            tb[o + 12] = _sim.Anim[i] % AnimWrap; tb[o + 13] = MathF.Min(1f, _sim.Moving[i]);
            tb[o + 14] = flags + atk; tb[o + 15] = _sim.Tint[i] / 255f;
            if (far) nf++; else n++;
        }
        // Gefallene: liegen am Boden, Umfallen im Shader (Zustand 4, Bruchteil = Fallphase)
        for (int c = 0; c < _sim.CorpseCount; c++)
        {
            ref var k = ref _sim.Corpses[c];
            if (k.Age > ZombieSim.CorpseLife) continue;
            float dx = k.X - cp.X, dz = k.Z - cp.Z;
            float d2 = dx * dx + dz * dz;
            if (d2 > 200f * 200f) continue;
            bool far = d2 > NearDistance * NearDistance;
            ref float[] tb = ref far ? ref _fbuf : ref _buf;
            int slot = far ? nf : n;
            if (slot * 16 >= tb.Length) Array.Resize(ref tb, tb.Length * 2);
            var basis = new Basis(Vector3.Up, k.Heading).Scaled(new Vector3(k.Scale, k.Scale, k.Scale));
            int o = slot * 16;
            tb[o + 0] = basis.X.X; tb[o + 1] = basis.Y.X; tb[o + 2] = basis.Z.X; tb[o + 3] = k.X;
            tb[o + 4] = basis.X.Y; tb[o + 5] = basis.Y.Y; tb[o + 6] = basis.Z.Y; tb[o + 7] = k.Y;
            tb[o + 8] = basis.X.Z; tb[o + 9] = basis.Y.Z; tb[o + 10] = basis.Z.Z; tb[o + 11] = k.Z;
            tb[o + 12] = 0; tb[o + 13] = 0; tb[o + 14] = 4f + Math.Clamp(k.Age / 0.9f, 0f, 0.99f); tb[o + 15] = k.Tint / 255f;
            if (far) { nf++; fminX = MathF.Min(fminX, k.X); fmaxX = MathF.Max(fmaxX, k.X); fminZ = MathF.Min(fminZ, k.Z); fmaxZ = MathF.Max(fmaxZ, k.Z); fminY = MathF.Min(fminY, k.Y); fmaxY = MathF.Max(fmaxY, k.Y); }
            else { n++; minX = MathF.Min(minX, k.X); maxX = MathF.Max(maxX, k.X); minZ = MathF.Min(minZ, k.Z); maxZ = MathF.Max(maxZ, k.Z); minY = MathF.Min(minY, k.Y); maxY = MathF.Max(maxY, k.Y); }
            CorpsesDrawn++;
        }
        VisibleCount = n + nf;
        FarCount = nf;
        Upload(_far.Multimesh, _fbuf, ref _fsend, nf);
        if (nf > 0) _far.CustomAabb = new Aabb(new Vector3(fminX - 2, fminY - 1, fminZ - 2), new Vector3(fmaxX - fminX + 4, fmaxY - fminY + 4, fmaxZ - fminZ + 4));
        Upload(Multimesh, _buf, ref _send, n);
        // enge Hülle der sichtbaren Figuren, damit Kamera- und Schatten-Culling greifen
        if (n > 0) CustomAabb = new Aabb(new Vector3(minX - 2, minY - 1, minZ - 2), new Vector3(maxX - minX + 4, maxY - minY + 4, maxZ - minZ + 4));
    }

    private static void Upload(MultiMesh mm, float[] buf, ref float[] send, int n)
    {
        // Puffer wächst nur (nie schrumpfen): ein Umbau des GPU-Puffers kostete im Pflichttest bis zu 40 ms
        if (n > mm.InstanceCount) mm.InstanceCount = (n + 1023) / 1024 * 1024;
        int cap = mm.InstanceCount;
        if (send == null || send.Length != cap * 16) send = new float[cap * 16];
        Array.Copy(buf, send, Math.Min(n * 16, send.Length));
        RenderingServer.MultimeshSetBuffer(mm.GetRid(), send);
        mm.VisibleInstanceCount = Math.Min(n, cap);
    }
}
