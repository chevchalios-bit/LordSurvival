using System;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Vfx;

/// <summary>
/// Gore Stufe V3 (Master v18 10f, Lord 6.12. 10:51): abgetrennte Körperteile fliegen als Jolt-Körper davon,
/// ziehen eine Blutspur und hinterlassen beim Liegenbleiben eine kleine Lache.
/// Feste Anzahl Körper (vfx.json MaxGoreParts, Start 48), alle beim Start angelegt; ältestes Teil wird wiederverwendet.
/// Ohne eigene Modelle (PartMesh) stehen einfache Platzhalter-Formen in Größe und Masse des AAB-Zombies.
/// </summary>
public partial class VfxSystem
{
    /// <summary>Physikebene der Teile (Ebene 10): Welt (Ebene 1) ja, Spieler und andere Teile nein.</summary>
    public const uint LayerGoreParts = 1u << 9;
    /// <summary>Strahlen der Effekte treffen keine fliegenden Teile.</summary>
    public const uint RayMask = 0xFFFFFFFFu & ~LayerGoreParts;

    /// <summary>Eigene Modelle je Bereich (z. B. AAB-Teile aus assets/zombies_aab/gore/teile). Null = Platzhalter.</summary>
    public readonly Mesh[] PartMesh = new Mesh[VfxGore.RegionCount];
    /// <summary>Eigenes Modell für Rumpfbrocken/Innereien. Null = Platzhalter (nur mit PlaceholderParts).</summary>
    public Mesh GibMesh;

    // Länge (m, entlang des Glieds inkl. Kindteile), Radius, Masse (kg); Werte aus teile.json (AAB, ca. 1,8 m)
    private static readonly float[] PartLen = { 0.26f, 0.10f, 0.70f, 0.43f, 0.70f, 0.43f, 0.95f, 0.56f, 0.95f, 0.56f, 0.12f, 0.12f };
    private static readonly float[] PartRad = { 0.10f, 0.05f, 0.05f, 0.045f, 0.05f, 0.045f, 0.085f, 0.06f, 0.085f, 0.06f, 0.06f, 0.06f };
    private static readonly float[] PartKg = { 5f, 0.6f, 3.7f, 1.7f, 3.7f, 1.7f, 11.9f, 4.4f, 11.9f, 4.4f, 0.8f, 0.8f };
    // Gelenk im Modellraum (x > 0 = linke Körperseite), Y = Höhe über den Füßen
    private static readonly Vector3[] PartJoint =
    {
        new(0, 1.58f, 0), new(0, 1.52f, 0.05f), new(0.19f, 1.44f, -0.03f), new(0.35f, 1.21f, -0.02f), new(-0.19f, 1.44f, -0.03f), new(-0.35f, 1.21f, -0.02f),
        new(0.10f, 0.94f, 0.03f), new(0.12f, 0.50f, 0.03f), new(-0.10f, 0.94f, 0.03f), new(-0.12f, 0.50f, 0.03f), new(0, 1.0f, 0.12f), new(0, 1.25f, 0.12f),
    };

    private RigidBody3D[] _parts;
    private MeshInstance3D[] _partMi;
    private CollisionShape3D[] _partCol;
    private float[] _partAge, _partDrip;
    private bool[] _partPooled;
    private SlotRing _partRing;
    private Mesh[] _phMesh;          // Platzhalter je Bereich
    private Mesh _gibMesh;           // Innereien-/Fleischbrocken
    public long PartsSpawned, PartPools;
    public int ActiveParts { get { int n = 0; if (_parts != null) foreach (var p in _parts) if (p.Visible) n++; return n; } }

    private void BuildParts()
    {
        int n = Cfg.MaxGoreParts;
        _partRing = new SlotRing(Math.Max(1, n));
        _parts = new RigidBody3D[n]; _partMi = new MeshInstance3D[n]; _partCol = new CollisionShape3D[n];
        _partAge = new float[n]; _partDrip = new float[n]; _partPooled = new bool[n];
        var skin = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.30f, 0.26f), Roughness = 0.75f };
        var flesh = new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.025f, 0.02f), Roughness = 0.45f };
        _phMesh = new Mesh[VfxGore.RegionCount];
        for (int r = 0; r < _phMesh.Length; r++)
        {
            float rad = PartRad[r], len = MathF.Max(PartLen[r], rad * 2.1f);
            if (r == VfxGore.Head)
            {
                var am = new ArrayMesh();
                var sph = new SphereMesh { Radius = 0.1f, Height = 0.24f, RadialSegments = 12, Rings = 8 };
                AddSurface(am, sph, Transform3D.Identity, skin);
                AddSurface(am, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.055f, Height = 0.03f, RadialSegments = 10 }, new Transform3D(Basis.Identity, new Vector3(0, -0.12f, 0)), flesh);
                _phMesh[r] = am;
            }
            else
            {
                var am = new ArrayMesh();
                AddSurface(am, new CapsuleMesh { Radius = rad, Height = len, RadialSegments = 10, Rings = 4 }, Transform3D.Identity, skin);
                // Schnittfläche am Gelenkende (oben), etwas über die Kapsel hinaus
                AddSurface(am, new CylinderMesh { TopRadius = rad * 0.95f, BottomRadius = rad * 0.95f, Height = 0.02f, RadialSegments = 10 }, new Transform3D(Basis.Identity, new Vector3(0, len * 0.5f - rad * 0.55f, 0)), flesh);
                _phMesh[r] = am;
            }
        }
        _gibMesh = new SphereMesh { Radius = 0.05f, Height = 0.07f, RadialSegments = 8, Rings = 5, Material = flesh };
        for (int i = 0; i < n; i++)
        {
            var b = new RigidBody3D
            {
                Visible = false, Freeze = true, FreezeMode = RigidBody3D.FreezeModeEnum.Static,
                CollisionLayer = LayerGoreParts, CollisionMask = 1, ContinuousCd = false,
                Name = $"GoreTeil{i}", LinearDamp = 0.1f, AngularDamp = 2.5f,   // Fleisch rollt kaum weiter
                PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.9f, Bounce = 0.05f },
            };
            var mi = new MeshInstance3D { Layers = LayerFigures };   // keine Decals auf den Teilen
            var col = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.05f, Height = 0.5f } };
            b.AddChild(mi); b.AddChild(col);
            AddChild(b);
            _parts[i] = b; _partMi[i] = mi; _partCol[i] = col;
        }
    }

    private static void AddSurface(ArrayMesh am, PrimitiveMesh pm, Transform3D xf, Material mat)
    {
        var arr = pm.GetMeshArrays();
        var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex];
        var nr = (Vector3[])arr[(int)Mesh.ArrayType.Normal];
        for (int k = 0; k < v.Length; k++) { v[k] = xf * v[k]; nr[k] = xf.Basis * nr[k]; }
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nr;
        arr[(int)Mesh.ArrayType.Tangent] = default;
        am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat);
    }

    /// <summary>Modellpunkt (x > 0 links) einer Figur in Weltkoordinaten.</summary>
    private static Vector3 BodyPoint(Vector3 feet, float heading, float scale, Vector3 local)
    {
        var right = new Vector3(MathF.Cos(heading), 0, -MathF.Sin(heading));
        var fwd = new Vector3(MathF.Sin(heading), 0, MathF.Cos(heading));
        return feet + (-local.X * right + local.Y * Vector3.Up + local.Z * fwd) * scale;
    }

    /// <summary>
    /// Ein abgetrenntes Glied fliegt davon. region = oberster abgetrennter Bereich (nimmt Kindteile mit).
    /// at/dir/strength steuern Wucht; die Figur bekommt nichts davon mit (Maske setzt der Aufrufer).
    /// </summary>
    public void SpawnPart(int region, Vector3 feet, float heading, float scale, Vector3 dir, float strength)
    {
        if (_parts == null || _parts.Length == 0 || region < 0 || region >= VfxGore.RegionCount) return;
        if (PartMesh[region] == null && !Cfg.PlaceholderParts) return;
        int i = _partRing.Take(_now, Cfg.GorePartLife);
        var b = _parts[i];
        float len = PartLen[region] * scale, rad = PartRad[region] * scale;
        var joint = BodyPoint(feet, heading, scale, PartJoint[region]);
        // Glieder hängen in der Ruhe nach unten; Kopf sitzt über dem Gelenk
        bool head = region is VfxGore.Head or VfxGore.Jaw;
        var center = head ? joint + Vector3.Up * len * 0.45f : joint + Vector3.Down * len * 0.5f;
        var axis = head ? Vector3.Up : Vector3.Up;   // Kapselachse = lokale Y; Schnittfläche oben = am Gelenk
        var basis = Basis.Identity.Rotated(Vector3.Up, heading);
        _partMi[i].Mesh = PartMesh[region] ?? _phMesh[region];
        _partMi[i].Scale = Vector3.One * scale;
        ((CapsuleShape3D)_partCol[i].Shape).Radius = MathF.Max(0.03f, rad);
        ((CapsuleShape3D)_partCol[i].Shape).Height = MathF.Max(rad * 2.1f, head ? 0.24f * scale : len);
        b.Mass = PartKg[region];
        b.Freeze = false;
        b.GlobalTransform = new Transform3D(basis, center);
        b.ResetPhysicsInterpolation();
        float speed = 1.2f + strength * 2.2f;
        var flat = new Vector3(dir.X, 0, dir.Z);
        if (flat.LengthSquared() < 0.01f) flat = Vector3.Forward; else flat = flat.Normalized();
        var jit = new Vector3((float)_rng.Next() - 0.5f, (float)_rng.Next() * 0.5f, (float)_rng.Next() - 0.5f);
        b.LinearVelocity = flat * speed + Vector3.Up * (1.2f + strength * 1.5f) + jit;
        b.AngularVelocity = new Vector3((float)_rng.Next() - 0.5f, (float)_rng.Next() - 0.5f, (float)_rng.Next() - 0.5f) * (6f + strength * 8f);
        b.Visible = true;
        b.Sleeping = false;
        _partAge[i] = 0; _partDrip[i] = 0; _partPooled[i] = false;
        PartsSpawned++;
        _ = axis;
    }

    /// <summary>Bauch/Brust aufgerissen: Fleisch- und Innereienbrocken, die mit dem Blutschwall herausfallen.</summary>
    public void SpawnGibs(Vector3 at, Vector3 dir, int count, float strength)
    {
        if (_parts == null || (GibMesh == null && !Cfg.PlaceholderParts)) return;
        for (int k = 0; k < count; k++)
        {
            int i = _partRing.Take(_now, Cfg.GorePartLife * 0.5f);
            var b = _parts[i];
            float s = 0.7f + (float)_rng.Next() * 0.9f;
            _partMi[i].Mesh = GibMesh ?? _gibMesh;
            _partMi[i].Scale = new Vector3(s, s * (0.6f + (float)_rng.Next() * 0.8f), s * (0.8f + (float)_rng.Next() * 1.2f));
            ((CapsuleShape3D)_partCol[i].Shape).Radius = 0.035f * s;
            ((CapsuleShape3D)_partCol[i].Shape).Height = 0.09f * s;
            b.Mass = 0.15f * s;
            b.Freeze = false;
            b.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3((float)_rng.Next() - 0.5f, (float)_rng.Next() - 0.5f, (float)_rng.Next() - 0.5f) * 0.12f);
            b.ResetPhysicsInterpolation();
            var jit = new Vector3((float)_rng.Next() - 0.5f, (float)_rng.Next() * 0.6f, (float)_rng.Next() - 0.5f) * 1.6f;
            b.LinearVelocity = dir * (0.8f + strength * 2.2f) * (0.5f + (float)_rng.Next()) + jit;
            b.AngularVelocity = jit * 6f;
            b.Visible = true; b.Sleeping = false;
            _partAge[i] = 0; _partDrip[i] = 0.1f * k; _partPooled[i] = true;   // Brocken: nur Spur, keine eigene Lache
            PartsSpawned++;
        }
    }

    /// <summary>Blutspur im Flug, Lache beim Liegenbleiben, Ausblenden nach Ablauf.</summary>
    private void PartStep(float dt)
    {
        if (_parts == null) return;
        for (int i = 0; i < _parts.Length; i++)
        {
            var b = _parts[i];
            if (!b.Visible) continue;
            _partAge[i] += dt;
            if (!_partRing.Busy(i, _now))
            {
                b.Visible = false; b.Freeze = true; continue;
            }
            var p = b.GlobalPosition;
            float v = b.LinearVelocity.Length();
            if (p.Y < -200f) { b.Visible = false; b.Freeze = true; continue; }
            // Spur: kleine Tropfen, solange das Teil fliegt oder rollt
            _partDrip[i] -= dt;
            if (_partAge[i] < 4f && v > 0.6f && _partDrip[i] <= 0f && Cfg.Gore > 0)
            {
                _partDrip[i] = 0.12f + (float)_rng.Next() * 0.12f;
                QueueRay(p, Vector3.Down, 0.06f + (float)_rng.Next() * 0.1f, 0);
            }
            // liegt still: kleine Lache aus dem Stumpf
            if (!_partPooled[i] && _partAge[i] > 1.2f && (v < 0.35f || _partAge[i] > 3f))
            {
                _partPooled[i] = true;
                if (Cfg.Gore > 0 && Cfg.MaxPools > 0) { QueueRay(p + Vector3.Up * 0.3f, Vector3.Down, 0.3f + 0.25f * (float)_rng.Next(), 1); PartPools++; }
            }
        }
    }

    /// <summary>
    /// Abtrennen nach einem Treffer prüfen und ausführen. Gibt den abgetrennten Bereich zurück (-1 = keiner).
    /// Bauch/Brust werden aufgerissen (Brocken, Schwall), aber nicht ausgeblendet, bis eigene Wundmodelle da sind.
    /// </summary>
    private int TrySever(int zi, HitZone zone, WoundType w, float damage, float height, Vector3 at, Vector3 dir, float strength)
    {
        if (Cfg.Gore < 2 || Sim == null) return -1;
        float sc = Sim.Scale[zi];
        bool dead = Sim.State[zi] == ZState.Free;
        float hpFrac = dead ? 0f : Math.Clamp(Sim.Hp[zi] / 100f, 0f, 1f);
        // unterer Teil eines Glieds: Arme unterhalb des Ellbogens (≈1,2 m), Beine unterhalb des Knies (≈0,5 m)
        float lower = zone is HitZone.LegL or HitZone.LegR ? (height < 0.52f * sc ? 1f : 0f) : (height < 1.22f * sc ? 1f : 0f);
        int reg = VfxGore.SeverRegion(zone, w, damage, hpFrac, lower, (float)_rng.Next(), Cfg.Gore);
        if (reg < 0) return -1;
        var feet = new Vector3(Sim.X[zi], Sim.Y[zi], Sim.Z[zi]);
        float hd = Sim.Heading[zi];
        if (reg is VfxGore.Belly or VfxGore.Chest)
        {
            SpawnGibs(at, (dir + Vector3.Down * 0.3f).Normalized(), 3 + (int)(strength * 4f), strength);
            Fire(at, (dir * 0.4f + Vector3.Down * 0.6f).Normalized(), VfxCatalog.Flesh(1f, Cfg.BloodScale));
            Gore.AddBlood(zi, 0.25f);
            QueueRay(at, Vector3.Down, 0.5f + strength * 0.4f, 1);
            return reg;
        }
        int bits = VfxGore.WithChildren(reg);
        int already = Gore.Mask[zi];
        if ((already & (1 << reg)) != 0) return -1;
        // Elternteil schon ab: das Kind ist mit weggeflogen
        if (((already >> ParentOf(reg)) & 1) != 0 && ParentOf(reg) >= 0) return -1;
        Gore.Mask[zi] = (ushort)(already | bits);
        Gore.AddBlood(zi, 0.2f);
        SpawnPart(reg, feet, hd, sc, dir, strength);
        Fire(BodyPoint(feet, hd, sc, PartJoint[reg]), (dir * 0.5f + Vector3.Up * 0.3f).Normalized(), VfxCatalog.Flesh(1f, Cfg.BloodScale));
        // Treffer mit Todesfolge: Leiche wurde schon angelegt, ihren Gore-Wert nachziehen
        if (dead) UpdateCorpse(feet, zi);
        return reg;
    }

    private static int ParentOf(int r) => r switch
    {
        VfxGore.Jaw => VfxGore.Head, VfxGore.LowerArmL => VfxGore.UpperArmL, VfxGore.LowerArmR => VfxGore.UpperArmR,
        VfxGore.ShinL => VfxGore.ThighL, VfxGore.ShinR => VfxGore.ThighR, _ => -1,
    };

    private void UpdateCorpse(Vector3 feet, int zi)
    {
        var cs = Sim.Corpses;
        int best = -1; float bd = 0.05f;
        for (int c = 0; c < cs.Length; c++)
        {
            if (cs[c].Age > 0.5f) continue;
            float d = new Vector3(cs[c].X - feet.X, cs[c].Y - feet.Y, cs[c].Z - feet.Z).Length();
            if (d < bd) { bd = d; best = c; }
        }
        if (best >= 0) cs[best].Gore = Gore.Packed(zi);
    }
}
