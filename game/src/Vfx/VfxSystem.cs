using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.Vfx;

/// <summary>
/// Effektsystem (Plan VFX, Stufe V1): gepoolte Partikel-Ausstöße und Decals mit festen Obergrenzen.
/// Alle Knoten entstehen beim Start; im Spiel werden sie nur neu gezündet (kein Speicher, keine Ruckler).
/// Das Spiel ruft nur die öffentlichen Befehle auf: Impact, ZombieHit, ZombieDeath, Harvest, Break.
/// </summary>
public partial class VfxSystem : Node3D
{
    // Eine Strahl-Abfrage für alle VFX-Strahlen (Code-QS P2): kein neues Query-Objekt je Treffer/Tropfen.
    // Nur im Hauptthread benutzt (IntersectRay läuft synchron), daher teilbar.
    private static readonly PhysicsRayQueryParameters3D _ray = new() { CollideWithAreas = false };
    internal static PhysicsRayQueryParameters3D Ray(Vector3 from, Vector3 to, uint mask)
    {
        _ray.From = from; _ray.To = to; _ray.CollisionMask = mask; return _ray;
    }

    public static VfxSystem I { get; private set; }

    /// <summary>Renderebenen: Figuren auf Ebene 2, Gras/Laub/Halme auf Ebene 3 bekommen keine Decals.</summary>
    public const uint LayerFigures = 1u << 1, LayerNoDecal = 1u << 2;
    public const uint DecalMask = 0xFFFFFu & ~(LayerFigures | LayerNoDecal);

    public VfxSettings Cfg { get; private set; }
    public ZombieSim Sim { get; set; }
    public GoreState Gore { get; private set; }

    // Zähler für Leistungsanzeige und Tests
    public long BurstsFired, BurstsCulled, DecalsPlaced, RaysCast;

    private Burst[] _bursts;
    private SlotRing _burstRing, _decalRing, _poolRing;
    private Decal[] _decals, _pools;
    // Eine Lache = 3 Decals: Hauptlache + 2 Ausläufer, die verzögert und langsam ausfließen (dickes Blut)
    private const int PoolParts = 3;
    private float[] _poolAge, _poolTarget, _poolDelay, _poolTau;
    private Vector3[] _poolDir;
    private double _now;
    private readonly Rng _rng = new(0xB100D);
    private GpuParticlesCollisionHeightField3D _hf;

    private struct RayJob { public Vector3 From, Dir; public float Size; public byte Kind; }   // Kind 0 Spritzer, 1 Lache
    private readonly RayJob[] _jobs = new RayJob[256];
    private int _jobHead, _jobCount;

    public VfxSystem(ZombieSim sim = null, VfxSettings cfg = null)
    {
        Sim = sim;
        Cfg = cfg ?? new VfxSettings();
        Cfg.Clamp();
        Name = "VfxSystem";
    }

    public override void _EnterTree() { I = this; }
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        Build();
        if (Sim != null) Sim.OnDied += OnZombieDied;
    }

    /// <summary>Legt alle Pools an. Auch ohne Szenenbaum aufrufbar (Tests).</summary>
    public void Build()
    {
        if (_bursts != null) return;
        VfxTextures.Init();
        Gore = new GoreState(ZombieSim.Capacity);
        BurstLayers.Init();
        _burstRing = new SlotRing(Cfg.MaxBursts);
        _bursts = new Burst[Cfg.MaxBursts];
        for (int i = 0; i < _bursts.Length; i++) { _bursts[i] = new Burst(); AddChild(_bursts[i]); }
        _decalRing = new SlotRing(Cfg.MaxDecals);
        _decals = new Decal[Cfg.MaxDecals];
        for (int i = 0; i < _decals.Length; i++) _decals[i] = MakeDecal();
        _poolRing = new SlotRing(Math.Max(1, Cfg.MaxPools));
        int np = Math.Max(1, Cfg.MaxPools) * PoolParts;
        _pools = new Decal[np];
        _poolAge = new float[np]; _poolTarget = new float[np]; _poolDelay = new float[np]; _poolTau = new float[np]; _poolDir = new Vector3[np];
        for (int i = 0; i < np; i++)
        {
            _pools[i] = MakeDecal();
            bool main = i % PoolParts == 0;
            _pools[i].TextureAlbedo = main ? VfxTextures.BloodPool : VfxTextures.BloodTongue;
            _pools[i].TextureNormal = main ? VfxTextures.BloodPoolNormal : VfxTextures.BloodTongueNormal;
            _pools[i].TextureOrm = main ? VfxTextures.BloodPoolOrm : VfxTextures.BloodTongueOrm;
        }
        BuildParts();
        BuildDrying();
        if (Cfg.ParticleCollision)
        {
            // eine Höhenfeld-Kollision, die der Kamera folgt: Splitter und Tropfen bleiben auf dem Boden liegen
            _hf = new GpuParticlesCollisionHeightField3D { Size = new Vector3(48, 24, 48), Resolution = GpuParticlesCollisionHeightField3D.ResolutionEnum.Resolution256, UpdateMode = GpuParticlesCollisionHeightField3D.UpdateModeEnum.WhenMoved, FollowCameraEnabled = true, Name = "VfxBoden" };
            AddChild(_hf);
        }
    }

    private Decal MakeDecal()
    {
        var d = new Decal
        {
            Visible = false,
            Size = new Vector3(0.6f, 0.4f, 0.6f),
            TextureAlbedo = VfxTextures.BloodSplat[0],
            TextureNormal = VfxTextures.BloodSplatNormal[0],
            NormalFade = 0.6f,
            UpperFade = 0.05f, LowerFade = 0.05f,
            DistanceFadeEnabled = true, DistanceFadeBegin = Cfg.DecalFadeBegin, DistanceFadeLength = 10f,
            // nicht auf Figuren (Ebene 2) und Gras/Laub (Ebene 3) projizieren (Befund PC 6.12.: schwarze Halme in der Lache)
            CullMask = DecalMask,
            TopLevel = true,
        };
        AddChild(d);
        return d;
    }

    // ------------------------------------------------------------ Befehle

    /// <summary>Schlag, Abbau oder später Einschuss auf eine Oberfläche. dir zeigt in Schlagrichtung, normal aus der Fläche.</summary>
    public void Impact(Vector3 at, Vector3 normal, Vector3 dir, Surface s, float strength)
    {
        var spec = s == Surface.Flesh ? VfxCatalog.Flesh(strength, Cfg.BloodScale) : VfxCatalog.Impact(s, strength);
        // Teilchen fliegen aus der Fläche, etwas in Schlagrichtung gespiegelt
        var outDir = (normal.LengthSquared() > 0.01f ? normal : -dir).Normalized();
        var refl = (dir - 2f * dir.Dot(outDir) * outDir).Normalized();
        Fire(at + outDir * 0.12f, (outDir * 0.7f + refl * 0.3f).Normalized(), spec);
    }

    public void Harvest(Vector3 at, Vector3 normal, Vector3 dir, Surface s, float strength) => Impact(at, normal, dir, s, strength);

    /// <summary>Ein Bauteil bricht: Staubwolke und Brocken.</summary>
    public void Break(Vector3 center, Surface s, float size = 1f)
    {
        var spec = VfxCatalog.Break(s);
        spec.Size *= Mathf.Clamp(size, 0.5f, 3f);
        Fire(center, Vector3.Up, spec);
    }

    /// <summary>
    /// Treffer an einem Zombie (Nahkampf jetzt, Fernkampf später). from = Ausgangspunkt des Schlags/Schusses.
    /// Gibt die Trefferzone zurück; Blut wächst am Körper, Spritzer landen an Boden und Wänden dahinter.
    /// </summary>
    /// <summary>Blutmenge je Waffe: Wucht (0,3 Faust … 1,0 Vorschlaghammer) und Wundart (Klinge blutet mehr als Stumpf). Nur Nahkampf (ZombieHit mit wucht ≥ 0); Schüsse rufen ohne wucht auf und bleiben bei Faktor 1. Grenzen halten das Budget.</summary>
    public static float BloodFactor(WoundType w, float wucht)
    {
        float art = w == WoundType.Blade ? 1.35f : w == WoundType.Bullet ? 1.1f : 1f;
        return Math.Clamp((0.55f + 0.9f * wucht) * art, 0.6f, 2f);
    }

    public HitZone ZombieHit(int zi, Vector3 from, Vector3 dir, float damage, WoundType w = WoundType.Blunt, float wucht = -1f)
    {
        if (Sim == null || zi < 0) return HitZone.Chest;
        float sc = Sim.Scale[zi];
        var feet = new Vector3(Sim.X[zi], Sim.Y[zi], Sim.Z[zi]);
        // Treffhöhe aus der Blickrichtung am Abstand der Figur; Seitenversatz relativ zur Blickrichtung der Figur
        float dist = new Vector2(feet.X - from.X, feet.Z - from.Z).Length();
        float flat = MathF.Max(0.2f, new Vector2(dir.X, dir.Z).Length());
        float hitY = from.Y + dir.Y / flat * dist;
        float height = Math.Clamp(hitY - feet.Y, 0.3f, 1.85f * sc);
        float hd = Sim.Heading[zi];
        var right = new Vector3(MathF.Cos(hd), 0, -MathF.Sin(hd));
        var at = new Vector3(feet.X, feet.Y + height, feet.Z) - new Vector3(dir.X, 0, dir.Z).Normalized() * 0.18f * sc;
        float side = (at - new Vector3(feet.X, at.Y, feet.Z)).Dot(right) + (float)(_rng.Next() - 0.5) * 0.3f;
        var zone = VfxGore.ZoneFromHit(height, side, sc);
        float strength = Math.Clamp(damage / 45f, 0.15f, 1f);
        float bf = wucht < 0f ? 1f : BloodFactor(w, wucht);
        Gore.AddBlood(zi, (0.08f + strength * 0.12f * Cfg.BloodScale) * bf);
        if (Cfg.Gore > 0)
        {
            var spec = VfxCatalog.Flesh(Math.Min(1f, strength * (zone == HitZone.Head ? 1.2f : 1f) * (0.7f + 0.3f * bf)), Cfg.BloodScale * bf);
            Fire(at, (dir * 0.8f + Vector3.Up * 0.25f).Normalized(), spec);
            // Spritzer dahinter und darunter suchen
            // dickes Blut: ein Hauptspritzer in Flugrichtung, dazu Tropfen am Boden rund um die Figur
            int rays = Math.Clamp((int)MathF.Round(Cfg.RaysPerHit * (0.4f + 0.6f * strength) * bf), 1, 8);
            for (int k = 0; k < rays; k++)
            {
                var jitter = new Vector3((float)_rng.Next() - 0.5f, (float)_rng.Next() - 0.7f, (float)_rng.Next() - 0.5f) * 0.7f;
                if (k == 0) QueueRay(at, dir, 0.4f + strength * 0.7f, 0);
                else if (k == 1) QueueRay(at, (dir * 0.5f + Vector3.Down * 0.8f + jitter).Normalized(), 0.3f + strength * 0.45f, 0);
                else QueueRay(at, (dir * 0.35f + Vector3.Down + jitter * 1.4f).Normalized(), 0.1f + (float)_rng.Next() * 0.18f, 0);
            }
            TrySever(zi, zone, w, damage, height, at, dir, strength);   // V3: Glied ab oder Rumpf aufgerissen
        }
        return zone;
    }

    /// <summary>Tod: Blutlache unter der Leiche, die langsam wächst.</summary>
    public void ZombieDeath(Vector3 feet, float scale = 1f)
    {
        if (Cfg.Gore == 0 || Cfg.MaxPools == 0) return;
        QueueRay(feet + Vector3.Up * 0.8f, Vector3.Down, (1.1f + (float)_rng.Next() * 0.6f) * scale * Cfg.BloodScale, 1);
    }

    private void OnZombieDied(int zi)
    {
        if (Sim == null) return;
        ZombieDeath(new Vector3(Sim.X[zi], Sim.Y[zi], Sim.Z[zi]), Sim.Scale[zi]);
        Gore?.Reset(zi);
    }

    /// <summary>Zombie-Platz neu belegt: Gore-Zustand zurücksetzen (Einhängepunkt im Spiel-Thread).</summary>
    public void ZombieSpawned(int zi) => Gore?.Reset(zi);

    /// <summary>Wert für INSTANCE_CUSTOM.a im VAT-Shader.</summary>
    public float PackedFor(int zi) => Gore?.Packed(zi) ?? 0f;

    // ------------------------------------------------------------ intern

    private Vector3 CamPos()
    {
        var c = IsInsideTree() ? GetViewport()?.GetCamera3D() : null;
        return c?.GlobalPosition ?? Vector3.Zero;
    }

    private void Fire(Vector3 at, Vector3 dir, in BurstSpec spec)
    {
        if (IsInsideTree() && GetViewport()?.GetCamera3D() is { } cam && cam.GlobalPosition.DistanceTo(at) > Cfg.BurstDistance) { BurstsCulled++; return; }
        int i = _burstRing.Take(_now, Burst.Life);
        _bursts[i].Emit(at, dir, spec, Cfg.AmountScale);
        BurstsFired++;
    }

    private void QueueRay(Vector3 from, Vector3 dir, float size, byte kind)
    {
        if (_jobCount >= _jobs.Length) { _jobHead = (_jobHead + 1) % _jobs.Length; _jobCount--; }   // ältesten Auftrag verwerfen
        _jobs[(_jobHead + _jobCount) % _jobs.Length] = new RayJob { From = from, Dir = dir, Size = size, Kind = kind };
        _jobCount++;
    }

    /// <summary>Blutstrahl von außen anstoßen (z. B. Vorschau, später Fernkampf): Spritzer an der ersten getroffenen Fläche.</summary>
    public void Splash(Vector3 from, Vector3 dir, float size) => QueueRay(from, dir, size, 0);

    public override void _PhysicsProcess(double delta) { long sysT0 = LordSurvival.Core.SysTime.Start(); PhysicsProcessGemessen(delta); LordSurvival.Core.SysTime.Vfx(sysT0); }

    private void PhysicsProcessGemessen(double delta)
    {
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return;
        int budget = Cfg.RaysPerStep;
        FlowStep(space, (float)delta, ref budget);
        PartStep((float)delta);
        while (_jobCount > 0 && budget-- > 0)
        {
            var j = _jobs[_jobHead]; _jobHead = (_jobHead + 1) % _jobs.Length; _jobCount--;
            float len = j.Kind == 1 ? 3f : 3.2f;
            var q = Ray(j.From, j.From + j.Dir * len, RayMask);
            var r = space.IntersectRay(q);
            RaysCast++;
            if (r.Count == 0) continue;
            var p = (Vector3)r["position"]; var n = (Vector3)r["normal"];
            var surf = SurfaceOf(r);
            if (j.Kind == 1) PlacePool(p, n, j.Size, surf); else PlaceSplat(p, n, j.Dir, j.Size, surf);
        }
    }

    /// <summary>Blutspritzer als Decal: Lage nach Flächennormale, Ausläufer in Flugrichtung.</summary>
    public void PlaceSplat(Vector3 p, Vector3 n, Vector3 flight, float size, Surface surf = Surface.Concrete)
    {
        int i = _decalRing.Take(_now, Cfg.DecalLife);
        var d = _decals[i];
        // an steilen Flächen rinnt dickes Blut kurz nach unten (Lauf-Textur, X zeigt hangabwärts)
        bool wall = MathF.Abs(n.Y) < 0.6f && size > 0.3f;
        if (wall)
        {
            int v = _rng.Int(0, VfxTextures.BloodDrip.Length);
            d.TextureAlbedo = VfxTextures.BloodDrip[v]; d.TextureNormal = VfxTextures.BloodDripNormal[v]; d.TextureOrm = VfxTextures.BloodDripOrm[v];
            d.Transform = AlignTo(p + Vector3.Down * size * 0.35f, n, Vector3.Down);
            float s = size * (0.9f + (float)_rng.Next() * 0.4f);
            d.Size = new Vector3(s * 1.5f, 0.25f, s);
        }
        else
        {
            int v = _rng.Int(0, VfxTextures.BloodSplat.Length);
            d.TextureAlbedo = VfxTextures.BloodSplat[v]; d.TextureNormal = VfxTextures.BloodSplatNormal[v]; d.TextureOrm = VfxTextures.BloodSplatOrm[v];
            d.Transform = AlignTo(p, n, flight);
            float s = size * (0.8f + (float)_rng.Next() * 0.5f);
            d.Size = new Vector3(s * 1.4f, 0.25f, s);
        }
        d.Modulate = Colors.White;
        d.Visible = true;
        ApplySurfaceLook(d, surf);
        // dickes Blut auf steilen Flächen beginnt zu laufen (Blut-Physik, VfxBloodFlow)
        if (size > 0.22f && n.Y < 0.75f) StartRivulet(p, n, size * 0.6f, surf);
        DecalsPlaced++;
    }

    /// <summary>Lache unter einem Toten: Hauptlache fließt langsam aus (Zeitkonstante 14 s), zwei Ausläufer folgen verzögert.</summary>
    public void PlacePool(Vector3 p, Vector3 n, float size, Surface surf = Surface.Concrete, bool tongues = true)
    {
        if (n.Y < 0.5f) return;   // Lachen nur auf annähernd ebenem Boden
        int slot = _poolRing.Take(_now, 420);
        // Gefälle: Ausläufer fließen bevorzugt bergab, sonst in zufällige Richtungen
        var down = new Vector3(n.X, 0, n.Z);
        for (int k = 0; k < PoolParts; k++)
        {
            int i = slot * PoolParts + k;
            var d = _pools[i];
            float ang = (float)_rng.Next() * MathF.Tau;
            var dir = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang));
            if (down.LengthSquared() > 0.01f) dir = (dir * 0.4f + down.Normalized() * 0.6f).Normalized();
            _poolDir[i] = dir;
            float soak = Absorb(surf);
            d.TextureOrm = k == 0 ? VfxTextures.BloodPoolOrm : VfxTextures.BloodTongueOrm;   // Platz kann vorher auf saugendem Boden ohne Glanzkarte gelegen haben
            ApplySurfaceLook(d, surf);
            if (k == 0) { _poolDelay[i] = 0f; _poolTau[i] = 14f; _poolTarget[i] = size * (1f - 0.45f * soak); d.Transform = AlignTo(p, n, dir); }
            else if (!tongues || soak > 0.6f) { _poolTarget[i] = 0f; d.Visible = false; continue; }   // saugender Boden: keine Ausläufer
            else
            {
                _poolDelay[i] = 2.5f + (float)_rng.Next() * 6f; _poolTau[i] = 22f; _poolTarget[i] = size * (0.5f + (float)_rng.Next() * 0.35f);
                d.Transform = AlignTo(p + dir * size * 0.22f, n, dir);
            }
            _poolAge[i] = 0f;
            d.Size = new Vector3(0.05f, 0.12f, 0.05f);
            d.Visible = false;   // Modulate kommt aus ApplySurfaceLook (vorher hier mit Weiß überschrieben → Lachen rosa)
        }
        DecalsPlaced++;
        if (tongues) CheckPoolEdge(p, n, size, surf, slot);
    }

    private static Transform3D AlignTo(Vector3 p, Vector3 n, Vector3 along)
    {
        var y = n.Normalized();
        var x = along - y * along.Dot(y);
        if (x.LengthSquared() < 1e-4f) x = MathF.Abs(y.X) < 0.9f ? Vector3.Right : Vector3.Forward;
        x = x.Normalized();
        var z = x.Cross(y).Normalized();
        return new Transform3D(new Basis(x, y, z), p);
    }

    public override void _Process(double delta) { long sysT0 = LordSurvival.Core.SysTime.Start(); ProcessGemessen(delta); LordSurvival.Core.SysTime.Vfx(sysT0); }

    private void ProcessGemessen(double delta)
    {
        _now += delta;
        float dt = (float)delta;
        // Lachen fließen langsam aus (dickflüssig: schnell am Anfang, dann immer langsamer) und verschwinden nach 7 min
        for (int i = 0; i < _pools.Length; i++)
        {
            var d = _pools[i];
            if (_poolTarget[i] <= 0f) continue;
            if (!_poolRing.Busy(i / PoolParts, _now)) { d.Visible = false; _poolTarget[i] = 0f; continue; }
            _poolAge[i] += dt;
            float t = _poolAge[i] - _poolDelay[i];
            if (t <= 0f) continue;
            float g = 1f - MathF.Exp(-t / _poolTau[i]);
            float sz = MathF.Max(0.05f, _poolTarget[i] * g);
            bool main = i % PoolParts == 0;
            d.Size = main ? new Vector3(sz, 0.12f, sz) : new Vector3(sz, 0.12f, sz * 0.5f);
            if (!main)
            {
                // Zunge wächst vom Rand der Lache nach außen: Mitte wandert mit der halben Länge mit
                var basis = d.Transform.Basis; var origin = d.Transform.Origin;
                int m = i - i % PoolParts;
                var c = _pools[m].Transform.Origin;
                d.Transform = new Transform3D(basis, c + _poolDir[i] * (_poolTarget[m] * 0.3f + sz * 0.45f) + (origin - c).Dot(basis.Y) * basis.Y);
            }
            d.Visible = true;
        }
        DryStep(48);
        // Spritzer nach Ablauf ausblenden
        if (Cfg.DecalLife > 0)
            for (int i = 0; i < _decals.Length; i++)
                if (_decals[i].Visible && !_decalRing.Busy(i, _now)) _decals[i].Visible = false;
    }

    /// <summary>Für Tests und Anzeige: Zeit vorspulen ohne Szenenbaum.</summary>
    public void Advance(double dt) => _Process(dt);

    public int ActiveBursts => _burstRing?.ActiveCount(_now) ?? 0;
    public int ActiveDecals => _decalRing?.ActiveCount(_now) ?? 0;
    public int ActivePools => _poolRing?.ActiveCount(_now) ?? 0;
    public int PoolDecals => _pools?.Length ?? 0;
    public void DebugDump(Vector3 near, float r)
    {
        foreach (var d in _decals) if (d.Visible && d.Transform.Origin.DistanceTo(near) < r) GD.Print($"DECAL {d.Transform.Origin} size {d.Size} tex {(d.TextureAlbedo as ImageTexture)?.GetWidth()} run {Array.IndexOf(VfxTextures.BloodRun, d.TextureAlbedo)} drip {Array.IndexOf(VfxTextures.BloodDrip, d.TextureAlbedo)} splat {Array.IndexOf(VfxTextures.BloodSplat, d.TextureAlbedo)} mod {d.Modulate} basisY {d.Transform.Basis.Y}");
    }
    public int NodeCount => GetChildCount();
    public long Evicted => (_burstRing?.Evicted ?? 0) + (_decalRing?.Evicted ?? 0) + (_poolRing?.Evicted ?? 0);
    public int PendingRays => _jobCount;
}
