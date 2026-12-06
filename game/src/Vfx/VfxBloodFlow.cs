using System;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Blut-Physik (Lords Vorgabe 6.12. 15:18): Blut bleibt auf Flächen liegen, läuft an steilen Flächen langsam herab,
/// tropft an Kanten ab und bildet unten eine neue Lache. Der Untergrund entscheidet mit: Erde, Laub und Holz saugen
/// auf (kurze, matte Läufe), Beton, Fliesen, Metall und Glas lassen es weit und glänzend laufen.
/// Leichtgewichtig für 600 Zombies: höchstens 64 Rinnsale, je Schritt ein Strahl aus dem gemeinsamen Strahlenbudget,
/// eine Spur = ein mitwachsendes Decal.
/// </summary>
public partial class VfxSystem
{
    /// <summary>Spiel-Thread kann hier die echte Oberfläche eines Treffers liefern (Bauteil-Material, Gelände, Möbel).</summary>
    public static Func<Godot.Collections.Dictionary, Surface?> SurfaceResolver;

    private enum RivState : byte { Free, Flow, Fall }
    private struct Rivulet
    {
        public RivState State;
        public Vector3 Pos, Normal, RunStart, RunDir, Vel;
        public float Volume, Absorb, Step, Age, Width;
        public int Decal;          // aktuelles Spur-Decal (Index im Spritzer-Ring) oder -1
        public Surface Surf;
    }

    private const int MaxRivulets = 64;
    private readonly Rivulet[] _riv = new Rivulet[MaxRivulets];
    private int _rivNext;
    public int ActiveRivulets { get { int c = 0; foreach (var r in _riv) if (r.State != RivState.Free) c++; return c; } }
    public long Drips, DripPools;

    /// <summary>Saugfähigkeit 0–1: wie schnell eine Fläche Blut aufnimmt.</summary>
    public static float Absorb(Surface s) => s switch
    {
        Surface.Earth => 0.85f, Surface.Foliage => 0.9f, Surface.Bark => 0.6f, Surface.Wood => 0.4f,
        Surface.Brick => 0.35f, Surface.Plaster => 0.3f, Surface.Concrete => 0.18f, Surface.Stone => 0.1f,
        Surface.Flesh => 0.2f, Surface.Metal => 0f, Surface.Glass => 0f, Surface.Water => 1f, _ => 0.2f,
    };

    /// <summary>Wie schnell Blut auf einer Fläche läuft (glatt schneller als rau), Faktor zur Hangabtriebskraft.</summary>
    private static float Slide(Surface s) => s switch
    {
        Surface.Metal or Surface.Glass => 1.3f, Surface.Concrete or Surface.Stone or Surface.Plaster => 0.85f,
        Surface.Brick or Surface.Wood => 0.6f, _ => 0.35f,
    };

    private Surface SurfaceOf(Godot.Collections.Dictionary hit)
    {
        if (SurfaceResolver?.Invoke(hit) is { } s) return s;
        if (hit["collider"].AsGodotObject() is Node n && n.HasMeta("vfx_surface")) return (Surface)n.GetMeta("vfx_surface").AsInt32();
        var nrm = (Vector3)hit["normal"];
        return nrm.Y > 0.85f ? Surface.Earth : Surface.Concrete;
    }

    /// <summary>Saugender Untergrund: Blut wirkt dunkler und matt (ohne Glanzkarte); glatter Untergrund glänzt nass.</summary>
    private void ApplySurfaceLook(Decal d, Surface s)
    {
        if (_dryIndex != null && _dryIndex.TryGetValue(d, out int di)) { _dryBorn[di] = _now; _dryDone[di] = false; _dryBase[di] = Colors.White; }
        float a = Absorb(s);
        // glatte Flächen: Glanzlicht macht dunkles Rot sonst rosa → Grundton etwas tiefer
        float g = a < 0.3f ? 0.8f : 1f;
        d.Modulate = new Color(g * (1f - a * 0.35f), g * 0.92f * (1f - a * 0.4f), g * 0.92f * (1f - a * 0.4f), 1f);
        if (a > 0.5f) d.TextureOrm = null;
        if (_dryIndex != null && _dryIndex.TryGetValue(d, out int dj)) _dryBase[dj] = d.Modulate;
    }

    // ------------------------------------------------------------ Antrocknen (QS P2)
    // Blut wird mit der Zeit dunkler, bräunlicher und matt; dünne Ränder trocknen über die Glanzkarte zuerst.
    private const float DryTau = 75f;   // s bis ~63 % angetrocknet
    private System.Collections.Generic.Dictionary<Decal, int> _dryIndex;
    private Decal[] _dryAll;
    private double[] _dryBorn;
    private Color[] _dryBase;
    private bool[] _dryDone;
    private int _dryNext;

    private void BuildDrying()
    {
        int n = _decals.Length + _pools.Length;
        _dryAll = new Decal[n]; _dryBorn = new double[n]; _dryBase = new Color[n]; _dryDone = new bool[n];
        _dryIndex = new System.Collections.Generic.Dictionary<Decal, int>(n);
        for (int i = 0; i < _decals.Length; i++) { _dryAll[i] = _decals[i]; _dryIndex[_decals[i]] = i; }
        for (int i = 0; i < _pools.Length; i++) { _dryAll[_decals.Length + i] = _pools[i]; _dryIndex[_pools[i]] = _decals.Length + i; }
        for (int i = 0; i < n; i++) _dryBase[i] = Colors.White;
    }

    /// <summary>Je Bild nur ein Teil der Decals (Ring), damit die CPU-Last fest bleibt.</summary>
    private void DryStep(int count)
    {
        if (_dryAll == null) return;
        for (int k = 0; k < count; k++)
        {
            int i = _dryNext; _dryNext = (_dryNext + 1) % _dryAll.Length;
            var d = _dryAll[i];
            if (!d.Visible || _dryDone[i]) continue;
            float dry = 1f - MathF.Exp(-(float)(_now - _dryBorn[i]) / DryTau);
            var b = _dryBase[i];
            d.Modulate = new Color(b.R * (1f - 0.4f * dry), b.G * (1f - 0.3f * dry), b.B * (1f - 0.4f * dry), b.A);   // dunkler, leicht ins Braune
            if (dry > 0.45f && d.TextureOrm != null && VfxTextures.DryOrm.TryGetValue(d.TextureOrm, out var dt)) d.TextureOrm = dt;
            if (dry > 0.98f) _dryDone[i] = true;
        }
    }

    public long RivuletsStarted, RivuletSteps;
    private void StartRivulet(Vector3 p, Vector3 n, float volume, Surface surf)
    {
        RivuletsStarted++;
        float soak = Absorb(surf);
        volume *= 1f - soak * 0.7f;
        if (volume < 0.06f) return;
        int i = _rivNext; _rivNext = (_rivNext + 1) % MaxRivulets;
        _riv[i] = new Rivulet
        {
            State = RivState.Flow, Pos = p, Normal = n.Normalized(), RunStart = p, Volume = volume, Absorb = soak,
            Step = 0.6f + (float)_rng.Next() * 0.8f,   // dickes Blut setzt sich erst nach kurzer Zeit in Bewegung
            Width = 0.025f + volume * 0.05f, Decal = -1, Surf = surf,
        };
    }

    /// <summary>Lache nahe einer Kante: Prüfstrahlen am Rand; wo der Boden fehlt, läuft Blut über die Kante und tropft ab.</summary>
    private void CheckPoolEdge(Vector3 p, Vector3 n, float size, Surface surf, int slot)
    {
        if (Absorb(surf) > 0.6f) return;
        var space = IsInsideTree() ? GetWorld3D()?.DirectSpaceState : null;
        if (space == null) return;
        float r = size * 0.45f;
        for (int k = 0; k < 4; k++)
        {
            float ang = k * MathF.PI * 0.5f + (float)_rng.Next() * 0.6f;
            var dir = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang));
            var probe = p + dir * r + n * 0.1f;
            var q = PhysicsRayQueryParameters3D.Create(probe, probe - n * 0.25f); q.CollisionMask = RayMask;
            RaysCast++;
            if (space.IntersectRay(q).Count > 0) continue;
            // Kante: Blut erreicht sie nach einigen Sekunden und tropft dort ab
            int i = _rivNext; _rivNext = (_rivNext + 1) % MaxRivulets;
            _riv[i] = new Rivulet { State = RivState.Fall, Pos = p + dir * (r * 0.85f), Normal = n, Volume = size * 0.35f, Step = 6f + (float)_rng.Next() * 4f, Decal = -1, Surf = surf, Width = 0.03f };
            return;
        }
    }

    /// <summary>Ein Physikschritt aller Rinnsale; verbraucht Strahlen aus dem gemeinsamen Budget.</summary>
    private void FlowStep(PhysicsDirectSpaceState3D space, float dt, ref int budget)
    {
        for (int i = 0; i < MaxRivulets; i++)
        {
            ref var r = ref _riv[i];
            if (r.State == RivState.Free) continue;
            r.Age += dt;
            r.Step -= dt;
            if (r.Step > 0f) continue;
            if (budget <= 0) return;

            if (r.State == RivState.Fall)
            {
                // Abtropfen an der Kante: Tropfen fallen, unten wächst eine neue Lache, solange Blut nachkommt
                budget--; RaysCast++;
                var q = PhysicsRayQueryParameters3D.Create(r.Pos + Vector3.Down * 0.02f, r.Pos + Vector3.Down * 6f); q.CollisionMask = RayMask;
                var hit = space.IntersectRay(q);
                FireDrip(r.Pos, r.Volume);
                if (hit.Count > 0)
                {
                    var lp = (Vector3)hit["position"]; var ln = (Vector3)hit["normal"];
                    var ls = SurfaceOf(hit);
                    float fall = r.Pos.Y - lp.Y;
                    if (ln.Y > 0.5f) GrowDripPool(lp, ln, r.Volume, ls);
                    else PlaceSplat(lp, ln, Vector3.Down, 0.15f + r.Volume * 0.3f, ls);
                    _ = fall;
                }
                r.Volume -= 0.12f;
                r.Step = 0.9f + (float)_rng.Next() * 0.8f;   // nächster Tropfen
                if (r.Volume <= 0.02f) r.State = RivState.Free;
                continue;
            }

            // Fließen: Hangabtrieb in der Flächenebene, zähes Blut, saugende Flächen bremsen und verbrauchen
            var g = Vector3.Down - r.Normal * Vector3.Down.Dot(r.Normal);
            float slope = g.Length();
            if (slope < 0.25f)
            {
                // fast eben: Rest bildet eine kleine Lache und bleibt liegen
                if (r.Volume > 0.08f) GrowDripPool(r.Pos, r.Normal, r.Volume * 0.7f, r.Surf);
                r.State = RivState.Free; continue;
            }
            var dir = g / slope;
            RivuletSteps++;
            const float tick = 0.12f;
            float speed = 0.05f + 0.22f * slope * Slide(r.Surf) * MathF.Min(1f, r.Volume * 2.5f);   // m/s, dickflüssig
            var next = r.Pos + dir * speed * tick;
            budget--; RaysCast++;
            var probe = PhysicsRayQueryParameters3D.Create(next + r.Normal * 0.05f, next - r.Normal * 0.12f); probe.CollisionMask = RayMask;
            var h = space.IntersectRay(probe);
            if (h.Count == 0)
            {
                // Fläche endet: Blut hängt an der Kante und tropft ab
                r.State = RivState.Fall; r.Pos = r.Pos + dir * 0.01f; r.Step = 0.4f; continue;
            }
            var np = (Vector3)h["position"]; var nn = ((Vector3)h["normal"]).Normalized();
            var ns = SurfaceOf(h);
            r.Volume -= speed * tick * (0.25f + r.Absorb * 2.2f) + tick * 0.01f;   // Spur verbraucht Blut, Saugen mehr
            if (nn.Y > 0.85f && r.Normal.Y < 0.75f)
            {
                // unten angekommen: neue Lache am Fuß der Wand
                GrowDripPool(np, nn, r.Volume + 0.1f, ns);
                r.State = RivState.Free; continue;
            }
            bool turn = r.Decal < 0 || r.RunDir.Dot(dir) < 0.9f || nn.Dot(r.Normal) < 0.95f;
            r.Pos = np; r.Normal = nn; r.Surf = ns; r.Absorb = Absorb(ns);
            if (turn) { r.RunStart = np; r.RunDir = dir; r.Decal = TakeRunDecal(); }
            UpdateRun(ref r);
            r.Step = tick;
            if (r.Volume <= 0.015f || r.Age > 60f) r.State = RivState.Free;   // eingetrocknet: Spur bleibt, Kopf endet als Tropfen
        }
    }

    private int TakeRunDecal()
    {
        int i = _decalRing.Take(_now, Cfg.DecalLife);
        var d = _decals[i];
        int v = _rng.Int(0, VfxTextures.BloodRun.Length);
        d.TextureAlbedo = VfxTextures.BloodRun[v]; d.TextureNormal = VfxTextures.BloodRunNormal[v]; d.TextureOrm = VfxTextures.BloodRunOrm[v];
        DecalsPlaced++;
        return i;
    }

    /// <summary>Spur-Decal von Laufbeginn bis zum Kopf strecken (Textur: Spur nach +X, dicker Tropfen vorn).</summary>
    private void UpdateRun(ref Rivulet r)
    {
        var d = _decals[r.Decal];
        var len = MathF.Max(0.04f, (r.Pos - r.RunStart).Length() + r.Width * 2f);
        var mid = (r.RunStart + r.Pos) * 0.5f + r.RunDir * r.Width;
        d.Transform = AlignTo(mid, r.Normal, r.RunDir);
        d.Size = new Vector3(len, 0.3f, r.Width * (1.6f + r.Volume));
        ApplySurfaceLook(d, r.Surf);
        d.Visible = true;
    }

    private void FireDrip(Vector3 at, float volume)
    {
        Drips++;
        var spec = new BurstSpec { Trickle = MathF.Min(0.5f, 0.15f + volume), DropColor = VfxCatalog.BloodDark, Size = 1.1f };
        Fire(at, Vector3.Down, spec);
    }

    /// <summary>Lache unter einer Tropfstelle: wächst mit jedem Tropfen (nahe Lache wird größer statt einer neuen).</summary>
    private void GrowDripPool(Vector3 p, Vector3 n, float volume, Surface s)
    {
        float add = 0.18f + volume * 0.5f;
        for (int k = 0; k < _pools.Length; k += PoolParts)
        {
            if (_poolTarget[k] <= 0f) continue;
            var c = _pools[k].Transform.Origin;
            if (c.DistanceSquaredTo(p) < 0.25f * 0.25f) { _poolTarget[k] = MathF.Min(1.6f, MathF.Sqrt(_poolTarget[k] * _poolTarget[k] + add * add * 0.5f)); return; }
        }
        DripPools++;
        PlacePool(p, n, add, s, false);
    }
}
