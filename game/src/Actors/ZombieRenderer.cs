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
    // Stufen (Lord 8.12.): volles Modell bis FullDistance (LS_ZOMBIE_LOD0, 15 m), Zwischenstufe LOD0b bis NearDistance
    // (LS_ZOMBIE_LOD1, 45 m), dahinter die Fernstufe. Ohne LOD0b-Modell gilt das volle Modell bis NearDistance.
    public float FullDistance = Meter("LS_ZOMBIE_LOD0", 15f);
    public float NearDistance = Meter("LS_ZOMBIE_LOD1", 45f);
    private static float Meter(string env, float std) => float.TryParse(OS.GetEnvironment(env), System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out var m) && m > 0f ? m : std;
    // Schatten nur für die nächsten N Zombies (Leistungsprüfer 8.12.: Zombie-Schatten = ~3 ms p99 bei 400 Jägern).
    // LS_ZOMBIE_SCHATTEN_N=<n> (Standard 24), LS_AUS=zombieschatten = keiner. Diese N laufen als eigene Nur-Schatten-Instanzen
    // mit dem vollen Modell, alle sichtbaren Stufen werfen selbst keinen Schatten mehr.
    // Grafikoption „Zombie-Schatten“ (aus/12/24/50/alle, Leistungsprüfer 8.12.); die Messschalter gehen vor.
    private static readonly int SchattenEnv = LordSurvival.Env.EnvController.Aus("zombieschatten") ? 0
        : int.TryParse(OS.GetEnvironment("LS_ZOMBIE_SCHATTEN_N"), out var sn) && sn >= 0 ? sn : -1;
    public static int SchattenN => SchattenEnv >= 0 ? SchattenEnv
        : LordSurvival.UI.Menu.GameSettings.ZombieShadowCounts[Math.Clamp(LordSurvival.UI.Menu.GameSettings.Current.ZombieShadows, 0, 4)];
    private float[] _d2s = new float[1024];
    // Messschalter LS_AUS=zombieschatten: Zombies werfen keine Schatten
    private static ShadowCastingSetting ZSchatten => LordSurvival.Env.EnvController.Aus("zombieschatten") ? ShadowCastingSetting.Off : ShadowCastingSetting.On;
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

    // ---- Modelle mit Vertex-Animation (ZombieVat.cs): ein MultiMesh je Variante und Stufe
    private ZombieVatSet _vat;
    private MultiMeshInstance3D[,] _vmm;
    private float[][] _vbuf, _vsend;
    private int[] _vn;
    private float[][] _vbox;
    private sbyte[] _clip;
    /// <summary>Körper je Art (ZombieAussehen.Bodies), Index in _vat.Variants.</summary>
    private int[][] _bodies;
    private float[] _ct;
    private ulong _lastUs;
    public bool UsesModels => _vat != null;
    /// <summary>Gore-Zustand je Figur ohne VfxSystem (Vorschau); null = VfxSystem.</summary>
    public Func<int, float> GoreOf;
    public int Variants => _vat?.Variants.Count ?? 0;

    public void InitModels(ZombieSim sim, ZombieVatSet set)
    {
        GD.Print($"[Zombies] voll bis {FullDistance:0.#} m, Zwischenstufe bis {NearDistance:0.#} m ({(set.Variants.Count > 0 && !ReferenceEquals(set.Variants[0].Lods[2], set.Variants[0].Lods[0]) ? "LOD0b da" : "ohne LOD0b-Modell, voll bis zur Fernstufe")}), Schatten für die nächsten {SchattenN} (LS_ZOMBIE_LOD0, LS_ZOMBIE_LOD1, LS_ZOMBIE_SCHATTEN_N, LS_AUS=zombieschatten)");
        _sim = sim; _vat = set;
        _bodies = ZombieAussehen.Bodies(set);
        int nv = set.Variants.Count;
        _vmm = new MultiMeshInstance3D[nv, 4];
        _vbuf = new float[nv * 4][]; _vsend = new float[nv * 4][]; _vn = new int[nv * 4]; _vbox = new float[nv * 4][];
        for (int v = 0; v < nv; v++)
            for (int l = 0; l < 4; l++)
            {
                // Slot 0 voll, 1 fern, 2 Nur-Schatten der nächsten N (volles Modell), 3 Zwischenstufe LOD0b
                int lm = l == 2 ? 0 : l == 3 ? 2 : l;
                var mm = MakeMulti(set.Variants[v].Lods[lm].Mesh); mm.InstanceCount = l == 2 ? 64 : 256;
                var mi = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = set.Variants[v].Lods[lm].Mat,
                    CastShadow = l == 2 ? ShadowCastingSetting.ShadowsOnly : ShadowCastingSetting.Off, TopLevel = true, Name = $"Z_{set.Variants[v].Name}_{l}", Layers = LordSurvival.Vfx.VfxSystem.LayerFigures, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
                AddChild(mi);
                _vmm[v, l] = mi;
                _vbuf[v * 4 + l] = new float[256 * 16];
                _vbox[v * 4 + l] = new float[6];
            }
        _clip = new sbyte[ZombieSim.Capacity]; _ct = new float[ZombieSim.Capacity];
        Array.Fill(_clip, (sbyte)-1);
        CastShadow = ShadowCastingSetting.Off;
    }

    private static readonly string[] ClipNames = { "idle", "gehen", "schlurfen", "rennen", "angriff", "treffer", "umfallen", "liegen", "kriechen" };

    /// <summary>Slot je Abstand: 0 voll, 3 Zwischenstufe (nur wenn ein eigenes LOD0b-Modell da ist), 1 fern.</summary>
    private int Stufe(ZombieVatSet.Variant vd, float d2)
    {
        if (d2 > NearDistance * NearDistance) return 1;
        if (d2 > FullDistance * FullDistance && !ReferenceEquals(vd.Lods[2], vd.Lods[0])) return 3;
        return 0;
    }

    private void RefreshModels(Camera3D cam)
    {
        float frac = (float)Engine.GetPhysicsInterpolationFraction();
        ulong now = Time.GetTicksUsec();
        float dt = _lastUs == 0 ? 0f : Math.Clamp((now - _lastUs) / 1e6f, 0f, 0.1f);
        _lastUs = now;
        var cp = cam.GlobalPosition;
        var cf = -cam.GlobalTransform.Basis.Z;
        float d2max = DrawDistance * DrawDistance;
        int nv = _vat.Variants.Count;
        Array.Clear(_vn);
        for (int k = 0; k < _vbox.Length; k++) { var b = _vbox[k]; b[0] = b[1] = b[2] = float.MaxValue; b[3] = b[4] = b[5] = float.MinValue; }
        int total = 0, far = 0; CorpsesDrawn = 0;
        // Schwelle für die nächsten N: Abstände aller aktiven Zombies sammeln, N-ten kleinsten Wert nehmen (ohne Zuweisung)
        float schattenD2 = -1f;
        int sN = SchattenN;
        if (sN > 0)
        {
            int m = 0;
            for (int i = 0; i < ZombieSim.Capacity; i++)
            {
                if (_sim.State[i] == ZState.Free) continue;
                _sim.Lerped(i, frac, out float sx, out _, out float sz);
                if (m == _d2s.Length) Array.Resize(ref _d2s, m * 2);
                _d2s[m++] = (sx - cp.X) * (sx - cp.X) + (sz - cp.Z) * (sz - cp.Z);
            }
            if (m > 0) { Array.Sort(_d2s, 0, m); schattenD2 = _d2s[Math.Min(sN, m) - 1]; }
        }
        int schattenZahl = 0;

        void Put(int v, int l, float x, float y, float z, float heading, float scale, int clip, float t, float tint, float gore = 0f, int lean = -1, int species = 0, int variant = 0)
        {
            int slot = v * 4 + l;
            ref float[] tb = ref _vbuf[slot];
            int n = _vn[slot];
            if ((n + 1) * 16 > tb.Length) Array.Resize(ref tb, tb.Length * 2);
            var basis = (lean >= 0 ? _sim.PoseBasis(lean, heading) : new Basis(Vector3.Up, heading)).Scaled(new Vector3(scale, scale, scale));
            int o = n * 16;
            tb[o + 0] = basis.X.X; tb[o + 1] = basis.Y.X; tb[o + 2] = basis.Z.X; tb[o + 3] = x;
            tb[o + 4] = basis.X.Y; tb[o + 5] = basis.Y.Y; tb[o + 6] = basis.Z.Y; tb[o + 7] = y;
            tb[o + 8] = basis.X.Z; tb[o + 9] = basis.Y.Z; tb[o + 10] = basis.Z.Z; tb[o + 11] = z;
            // r = Clip + 32 × Variante, b = Art + Tönung (Platzhalter-Aussehen, ZombieAussehen.Pack*), a = Gore-Zustand (VFX Einhängepunkt 6)
            tb[o + 12] = ZombieAussehen.PackClip(clip, variant); tb[o + 13] = t; tb[o + 14] = ZombieAussehen.PackArt(species, (int)(tint * 255f + 0.5f)); tb[o + 15] = gore;
            _vn[slot] = n + 1;
            var b = _vbox[slot];
            b[0] = MathF.Min(b[0], x); b[1] = MathF.Min(b[1], y); b[2] = MathF.Min(b[2], z);
            b[3] = MathF.Max(b[3], x); b[4] = MathF.Max(b[4], y); b[5] = MathF.Max(b[5], z);
            if (l != 2) { total++; if (l == 1) far++; }
        }

        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free || _sim.Off(i)) { _clip[i] = -1; continue; }   // Hordennacht: abgeschaltet (10g)
            _sim.Lerped(i, frac, out float zx, out float zy, out float zz);
            int tint = _sim.Tint[i];
            int sp = _sim.Species[i], body = ZombieAussehen.BodyOf(_bodies, sp, tint);
            var vd = _vat.Variants[body];
            bool shuffler = (tint * 7 + 3) % 10 < 3;
            float speed = _sim.Moving[i];
            string name = ZombieAnim.Pick(_sim.State[i] == ZState.Chase, _sim.Sleep[i] != 0, speed, _sim.AttackCd[i], shuffler);
            // Trefferreaktion (10f): Clip, Zeit und Blickrichtung (ZombieAnim.React, headless testbar)
            float heading = ZombieAnim.React(_vat, vd, _sim, i, ref name, out float rt);
            int ci = _vat.ClipOf(vd, name);
            if (rt >= 0f) _ct[i] = rt;
            else if (name == "angriff") _ct[i] = 1.25f - _sim.AttackCd[i];
            else
            {
                if (_clip[i] != ci)
                {
                    bool loco = _clip[i] >= 1 && _clip[i] <= 3 && ci >= 1 && ci <= 3;
                    if (!loco) _ct[i] = _clip[i] < 0 ? (float)((i * 0.618) % 1.0) * 2f : 0f;   // versetzte Phasen
                }
                _ct[i] += dt * ZombieAnim.Rate(vd, name, speed, _sim.Scale[i] * vd.Norm);
                if (_ct[i] > 600f) _ct[i] -= 600f;
            }
            _clip[i] = (sbyte)ci;
            float dx = zx - cp.X, dz = zz - cp.Z, dy = zy - cp.Y;
            float d2 = dx * dx + dz * dz;
            if (d2 > d2max) continue;
            if (d2 > 900f && (dx * cf.X + dy * cf.Y + dz * cf.Z) < -0.2f * MathF.Sqrt(d2 + dy * dy)) continue;
            float gz = GoreOf?.Invoke(i) ?? LordSurvival.Vfx.VfxSystem.I?.PackedFor(i) ?? 0f;
            Put(body, Stufe(vd, d2), zx, zy, zz, heading, _sim.Scale[i] * vd.Norm, ci, _ct[i], ((tint * 37) & 255) / 255f, gz, i, sp, _sim.Variant[i]);
            if (d2 <= schattenD2 && schattenZahl < sN)
            {
                schattenZahl++;
                Put(body, 2, zx, zy, zz, heading, _sim.Scale[i] * vd.Norm, ci, _ct[i], ((tint * 37) & 255) / 255f, gz, i, sp, _sim.Variant[i]);
            }
        }
        for (int c = 0; c < _sim.CorpseCount; c++)
        {
            ref var k = ref _sim.Corpses[c];
            if (k.Age > ZombieSim.CorpseLife) continue;
            float dx = k.X - cp.X, dz = k.Z - cp.Z;
            float d2 = dx * dx + dz * dz;
            if (d2 > 200f * 200f) continue;
            int kb = ZombieAussehen.BodyOf(_bodies, k.Species, k.Tint);
            var vd = _vat.Variants[kb];
            // Liegepose je Leiche aus Lage und Farbe gewählt (stabil über Bilder), Lord-Fund 6.12.: nicht alle gleich steif
            string fallClip = "umfallen", lieClip = "liegen"; float fallT = vd.FallTime;
            if (vd.Poses.Count > 0)
            {
                var (pose, ft) = vd.Poses[(int)(((uint)(int)(k.X * 7.31f) ^ (uint)(int)(k.Z * 3.17f) ^ k.Tint) % (uint)vd.Poses.Count)];
                fallClip = ZombieAnim.PF(pose); lieClip = ZombieAnim.PL(pose); fallT = ft;
            }
            bool falling = k.Age < fallT;
            int ci = _vat.ClipOf(vd, falling ? fallClip : lieClip);
            Put(kb, Stufe(vd, d2), k.X, k.Y, k.Z, k.Heading, k.Scale * vd.Norm, ci, falling ? k.Age : (k.Age - fallT) * 0.5f, ((k.Tint * 37) & 255) / 255f, k.Gore, -1, k.Species, k.Variant);
            CorpsesDrawn++;
        }
        VisibleCount = total; FarCount = far;
        for (int v = 0; v < nv; v++)
            for (int l = 0; l < 4; l++)
            {
                int slot = v * 4 + l;
                var mm = _vmm[v, l];
                Upload(mm.Multimesh, _vbuf[slot], ref _vsend[slot], _vn[slot]);
                var b = _vbox[slot];
                if (_vn[slot] > 0) mm.CustomAabb = new Aabb(new Vector3(b[0] - 2.5f, b[1] - 1, b[2] - 2.5f), new Vector3(b[3] - b[0] + 5, b[4] - b[1] + 4, b[5] - b[2] + 5));
            }
    }

    public void Init(ZombieSim sim, Mesh mesh, Mesh farMesh = null)
    {
        GD.Print($"[Zombies] einfache Stufe: LOD0 bis {NearDistance:0.#} m, Schatten {(SchattenN > 0 ? "an" : "aus")} (ohne VAT kein Schatten-N)");
        _sim = sim;
        Multimesh = MakeMulti(mesh);
        _buf = new float[2048 * 16];
        _fbuf = new float[2048 * 16];
        _far = new MultiMeshInstance3D { Multimesh = MakeMulti(farMesh ?? mesh), CastShadow = ZSchatten, TopLevel = true, Layers = LordSurvival.Vfx.VfxSystem.LayerFigures, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(_far);
        CastShadow = ZSchatten;
        // große Ausdehnung, damit das Bündel nicht als Ganzes weggeschnitten wird
        CustomAabb = new Aabb(new Vector3(-1, -1, -1), new Vector3(2, 2, 2));
    }

    public void Refresh(Camera3D cam)
    {
        if (_sim == null) return;
        if (_vat != null) { RefreshModels(cam); return; }
        float frac = (float)Engine.GetPhysicsInterpolationFraction();
        var cp = cam.GlobalPosition;
        var cf = -cam.GlobalTransform.Basis.Z;
        float d2max = DrawDistance * DrawDistance;
        int n = 0, nf = 0; CorpsesDrawn = 0;
        float fminX = float.MaxValue, fminY = float.MaxValue, fminZ = float.MaxValue, fmaxX = float.MinValue, fmaxY = float.MinValue, fmaxZ = float.MinValue;
        float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free || _sim.Off(i)) continue;   // Hordennacht: abgeschaltet (10g)
            _sim.Lerped(i, frac, out float zx, out float zy, out float zz);
            float dx = zx - cp.X, dz = zz - cp.Z, dy = zy - cp.Y;
            float d2 = dx * dx + dz * dz;
            if (d2 > d2max) continue;
            // grobe Sichtkegel-Prüfung mit Rand (Schatten hinter dem Spieler bleiben in der Nähe erhalten)
            if (d2 > 900f && (dx * cf.X + dy * cf.Y + dz * cf.Z) < -0.2f * MathF.Sqrt(d2 + dy * dy)) continue;

            // Haltung und Gang entstehen im Shader (zombie.gdshader); hier nur Richtung, Größe und Zustand
            float s = _sim.Scale[i];
            var rk = _sim.React[i];
            float hd = rk is ReactKind.Down or ReactKind.GetUp ? _sim.FallHeading[i] : _sim.Heading[i];
            var basis = _sim.PoseBasis(i, hd).Scaled(new Vector3(s, s, s));
            bool far = d2 > NearDistance * NearDistance;
            ref float[] tb = ref far ? ref _fbuf : ref _buf;
            int slot = far ? nf : n;
            if (slot * 16 >= tb.Length) Array.Resize(ref tb, tb.Length * 2);
            if (far) { fminX = MathF.Min(fminX, zx); fmaxX = MathF.Max(fmaxX, zx); fminZ = MathF.Min(fminZ, zz); fmaxZ = MathF.Max(fmaxZ, zz); fminY = MathF.Min(fminY, zy); fmaxY = MathF.Max(fmaxY, zy); }
            else {
            minX = MathF.Min(minX, zx); maxX = MathF.Max(maxX, zx); minZ = MathF.Min(minZ, zz); maxZ = MathF.Max(maxZ, zz);
            minY = MathF.Min(minY, zy); maxY = MathF.Max(maxY, zy);
            }
            int o = slot * 16;
            tb[o + 0] = basis.X.X; tb[o + 1] = basis.Y.X; tb[o + 2] = basis.Z.X; tb[o + 3] = zx;
            tb[o + 4] = basis.X.Y; tb[o + 5] = basis.Y.Y; tb[o + 6] = basis.Z.Y; tb[o + 7] = zy;
            tb[o + 8] = basis.X.Z; tb[o + 9] = basis.Y.Z; tb[o + 10] = basis.Z.Z; tb[o + 11] = zz;
            int flags = (_sim.State[i] == ZState.Chase ? 1 : 0) + (_sim.Sleep[i] != 0 ? 2 : 0);
            float atk = Math.Clamp(_sim.AttackCd[i] / 1.25f, 0f, 0.99f);
            tb[o + 12] = _sim.Anim[i] % AnimWrap; tb[o + 13] = MathF.Min(1f, _sim.Moving[i]);
            tb[o + 14] = flags + atk; tb[o + 15] = _sim.Tint[i] / 255f;
            // Fallen/Aufstehen: Zustand 4 mit Fallphase (Aufstehen = Phase rückwärts)
            if (rk == ReactKind.Down) { tb[o + 12] = 0; tb[o + 13] = 0; tb[o + 14] = 4f + Math.Clamp(_sim.ReactT[i] / 0.9f, 0f, 0.99f); }
            else if (rk == ReactKind.GetUp) { tb[o + 12] = 0; tb[o + 13] = 0; tb[o + 14] = 4f + Math.Clamp(1f - _sim.ReactT[i] / ZombieSim.GetUpTime, 0f, 0.99f); }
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
