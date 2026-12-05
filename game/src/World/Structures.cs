using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum Mat : byte { Plaster, Brick, Wood, Roof, Concrete, Facade, Steel, Carpet }

public enum PieceKind : byte { Box, Gable, Rubble }

/// <summary>Ein zerstörbares Bauteil (Wandabschnitt, Sturz, Decke, Dach ...). Statik über Träger-Liste.</summary>
public sealed class Piece
{
    public int Id;
    public PieceKind Kind;
    public Mat Mat;
    public Vector3 C, S;            // Mittelpunkt, Größe (Gable: Grundfläche S.X/S.Z, Basis in C)
    public bool RidgeX; public float Rise;
    public float Hp, MaxHp;
    public bool Indestructible;
    public bool Collide = true;
    public int[] Supports = Array.Empty<int>();
    public int Need = 1;            // so viele Träger müssen stehen
    public float FloorY;            // hier landen Trümmer
    public bool Alive = true;
    public CollisionShape3D Shape;
}

/// <summary>
/// Gruppe zerstörbarer Bauteile mit gemeinsamem Netz je Material (ein Ort oder ein Bunker).
/// Kapitel 04 (Zerstörung) als Bauteil-Modell: Schaden je Teil, Einsturz ohne Träger, Trümmer bleiben liegen.
/// Netz-Neuaufbau nach Schäden im Hintergrund, Hochladen auf dem Hauptthread.
/// </summary>
public sealed class Structure
{
    public static Material[] Mats;
    public static StandardMaterial3D Steel, Carpet;

    public static void InitMaterials()
    {
        Steel = new StandardMaterial3D { AlbedoColor = new Color(0.27f, 0.29f, 0.30f), Metallic = 0.6f, Roughness = 0.55f };
        Carpet = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.14f, 0.11f), Roughness = 1f };
        Mats = new Material[] { Art.Plaster, Art.Brick, Art.Wood, Art.Roof, Art.Concrete, Art.Facade, Steel, Carpet };
    }

    public static float HpFor(Mat m) => m switch
    {
        Mat.Wood => 150, Mat.Roof => 200, Mat.Plaster => 260, Mat.Brick => 340, Mat.Concrete => 600, Mat.Steel => 2500, Mat.Carpet => 20, _ => 1000,
    };

    public int Id;
    public string Name;
    public readonly Node3D Root = new();
    private bool _built;
    public StaticBody3D Body;
    public bool CastShadow = true;
    public float VisibilityEnd;     // 0 = unbegrenzt
    public readonly List<Piece> Pieces = new();
    private Dictionary<int, List<int>> _dependents;
    private readonly MeshInstance3D[] _meshes = new MeshInstance3D[8];
    private Task<MeshBuilder[]> _rebuild;
    private bool _rebuildAgain;
    private readonly Rng _rubbleRng;

    public Structure(int id, string name, ulong seed) { Id = id; Name = name; _rubbleRng = new Rng(seed); }

    public int Add(Piece p)
    {
        p.Id = Pieces.Count;
        if (p.MaxHp <= 0) p.MaxHp = HpFor(p.Mat);
        p.Hp = p.MaxHp;
        Pieces.Add(p);
        if (p.Supports.Length > 0) _dependents = null;
        return p.Id;
    }

    public int Box(Mat m, Vector3 c, Vector3 size, float floorY, bool collide = true, int[] supports = null, int need = 1, bool indestructible = false)
        => Add(new Piece { Kind = PieceKind.Box, Mat = m, C = c, S = size, FloorY = floorY, Collide = collide, Supports = supports ?? Array.Empty<int>(), Need = need, Indestructible = indestructible });

    /// <summary>Platte mit rechteckiger Aussparung (Luke, Schacht) als bis zu vier Teile.</summary>
    public List<int> SlabWithHole(Mat m, Rect2 slab, float y0, float y1, Rect2? hole, float floorY, int[] supports = null, int need = 1, bool indestructible = false)
    {
        var ids = new List<int>();
        void B(float x0, float z0, float x1, float z1)
        {
            if (x1 - x0 < 0.05f || z1 - z0 < 0.05f) return;
            ids.Add(Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), floorY, true, supports, need, indestructible));
        }
        float sx0 = slab.Position.X, sz0 = slab.Position.Y, sx1 = slab.End.X, sz1 = slab.End.Y;
        if (hole == null) { B(sx0, sz0, sx1, sz1); return ids; }
        var h = hole.Value;
        float hx0 = Math.Clamp(h.Position.X, sx0, sx1), hx1 = Math.Clamp(h.End.X, sx0, sx1);
        float hz0 = Math.Clamp(h.Position.Y, sz0, sz1), hz1 = Math.Clamp(h.End.Y, sz0, sz1);
        B(sx0, sz0, sx1, hz0);           // Nordstreifen
        B(sx0, hz1, sx1, sz1);           // Südstreifen
        B(sx0, hz0, hx0, hz1);           // West
        B(hx1, hz0, sx1, hz1);           // Ost
        return ids;
    }

    public int Gable(Vector3 baseC, float sx, float sz, bool ridgeX, float rise, float floorY, int[] supports)
        => Add(new Piece { Kind = PieceKind.Gable, Mat = Mat.Roof, C = baseC, S = new Vector3(sx, 0, sz), RidgeX = ridgeX, Rise = rise, FloorY = floorY, Supports = supports ?? Array.Empty<int>() });

    // ------------------------------------------------------------------ Aufbau

    public Node3D Instantiate()
    {
        Root.Name = Name;
        _built = true;
        Body = new StaticBody3D { Name = "Kollision" };
        Body.SetMeta("structure", Id);
        Root.AddChild(Body);
        foreach (var p in Pieces) if (p.Alive && p.Collide) AttachShape(p);
        Upload(BuildArrays());
        return Root;
    }

    private void AttachShape(Piece p)
    {
        CollisionShape3D cs;
        if (p.Kind == PieceKind.Gable) cs = new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = GablePoints(p) } };
        else cs = new CollisionShape3D { Shape = new BoxShape3D { Size = p.S }, Position = p.C };
        cs.SetMeta("piece", p.Id);
        Body.AddChild(cs);
        p.Shape = cs;
    }

    private MeshBuilder[] BuildArrays() => BuildArrays(Pieces);

    private static MeshBuilder[] BuildArrays(IReadOnlyList<Piece> pieces)
    {
        var mb = new MeshBuilder[Mats.Length];
        var white = new Color(1, 1, 1);
        foreach (var p in pieces)
        {
            if (!p.Alive) continue;
            var b = mb[(int)p.Mat] ??= new MeshBuilder();
            if (p.Kind == PieceKind.Gable) GableMesh(b, p, white);
            else
            {
                // angeschlagene Teile dunkler
                float k = p.Indestructible || p.MaxHp <= 0 ? 1f : 0.55f + 0.45f * Math.Clamp(p.Hp / p.MaxHp, 0, 1);
                b.Box(p.C, p.S, p.Kind == PieceKind.Rubble ? new Color(0.8f, 0.78f, 0.74f) : new Color(k, k, k));
            }
        }
        return mb;
    }

    private void Upload(MeshBuilder[] mb)
    {
        for (int m = 0; m < mb.Length; m++)
        {
            if (mb[m] == null || mb[m].Count == 0)
            {
                if (_meshes[m] != null) _meshes[m].Visible = false;
                continue;
            }
            if (_meshes[m] == null)
            {
                _meshes[m] = new MeshInstance3D
                {
                    CastShadow = CastShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = VisibilityEnd,
                };
                Root.AddChild(_meshes[m]);
            }
            _meshes[m].Mesh = mb[m].Commit(Mats[m]);
            _meshes[m].Visible = true;
        }
    }

    /// <summary>Jedes Bild aufrufen: übernimmt einen fertigen Neuaufbau.</summary>
    public void Poll()
    {
        if (_rebuild == null || !_rebuild.IsCompleted) return;
        var res = _rebuild.Result;
        _rebuild = null;
        Upload(res);
        if (_rebuildAgain) { _rebuildAgain = false; RequestRebuild(); }
    }

    public bool Busy => _rebuild != null;

    public void RequestRebuild()
    {
        if (!_built) return;
        if (_rebuild != null) { _rebuildAgain = true; return; }
        var snap = Pieces.ToArray();
        _rebuild = Task.Run(() => BuildArrays(snap));
    }

    /// <summary>Sofort neu aufbauen (Laden eines Spielstands).</summary>
    public void RebuildNow() { _rebuild?.Wait(); _rebuild = null; if (_built) Upload(BuildArrays()); }

    // ------------------------------------------------------------------ Schaden und Statik

    public readonly struct DamageResult
    {
        public readonly bool Hit, Destroyed; public readonly int Collapsed; public readonly float Fraction; public readonly bool Indestructible;
        public DamageResult(bool hit, bool destroyed, int collapsed, float fraction, bool ind) { Hit = hit; Destroyed = destroyed; Collapsed = collapsed; Fraction = fraction; Indestructible = ind; }
    }

    public DamageResult Damage(int id, float dmg)
    {
        if (id < 0 || id >= Pieces.Count) return default;
        var p = Pieces[id];
        if (!p.Alive) return default;
        if (p.Indestructible || p.Kind == PieceKind.Rubble) return new DamageResult(true, false, 0, 1, true);
        if (p.Mat == Mat.Wood) dmg *= 1.3f;
        p.Hp -= dmg;
        if (p.Hp > 0) { RequestRebuild(); return new DamageResult(true, false, 0, p.Hp / p.MaxHp, false); }
        int n = Kill(id);
        RequestRebuild();
        return new DamageResult(true, true, n - 1, 0, false);
    }

    /// <summary>Entfernt ein Teil und alle Teile, die danach ohne ausreichende Träger sind. Gibt die Anzahl zurück.</summary>
    public int Kill(int id)
    {
        var p = Pieces[id];
        if (!p.Alive) return 0;
        _dependents ??= BuildDependents();
        int count = 0;
        var queue = new Queue<int>();
        queue.Enqueue(id);
        while (queue.Count > 0)
        {
            var q = Pieces[queue.Dequeue()];
            if (!q.Alive) continue;
            q.Alive = false; q.Hp = 0; count++;
            if (q.Shape != null) { q.Shape.Disabled = true; q.Shape.QueueFree(); q.Shape = null; }
            AddRubble(q);
            if (!_dependents.TryGetValue(q.Id, out var deps)) continue;
            foreach (int d in deps)
            {
                var dp = Pieces[d];
                if (!dp.Alive || dp.Indestructible) continue;
                int alive = 0;
                foreach (int s in dp.Supports) if (Pieces[s].Alive) alive++;
                if (alive < dp.Need) queue.Enqueue(d);
            }
        }
        return count;
    }

    private Dictionary<int, List<int>> BuildDependents()
    {
        var map = new Dictionary<int, List<int>>();
        foreach (var p in Pieces)
            foreach (int s in p.Supports)
            {
                if (!map.TryGetValue(s, out var l)) map[s] = l = new List<int>();
                l.Add(p.Id);
            }
        return map;
    }

    private void AddRubble(Piece q)
    {
        if (q.Kind == PieceKind.Rubble || q.Mat == Mat.Carpet) return;
        float vol = q.Kind == PieceKind.Gable ? q.S.X * q.S.Z * 0.15f : q.S.X * q.S.Y * q.S.Z;
        if (vol < 0.08f) return;
        float fx = q.Kind == PieceKind.Gable ? q.S.X : q.S.X, fz = q.S.Z;
        float h = Math.Clamp(vol / MathF.Max(0.5f, fx * fz * 0.4f) * 0.25f, 0.2f, 0.7f);
        var size = new Vector3(MathF.Max(0.5f, fx * _rubbleRng.Range(0.45f, 0.7f)), h, MathF.Max(0.5f, fz * _rubbleRng.Range(0.45f, 0.7f)));
        var c = new Vector3(q.C.X + _rubbleRng.Range(-0.3f, 0.3f), q.FloorY + h / 2, q.C.Z + _rubbleRng.Range(-0.3f, 0.3f));
        var r = new Piece { Kind = PieceKind.Rubble, Mat = q.Mat == Mat.Roof ? Mat.Roof : Mat.Concrete, C = c, S = size, FloorY = q.FloorY, Indestructible = true, Collide = h > 0.3f };
        Add(r);
        if (Body != null && r.Collide) AttachShape(r);
    }

    // ------------------------------------------------------------------ Satteldach

    private static Vector3[] GableCorners(Piece p, out Vector3 r0, out Vector3 r1)
    {
        float hx = p.S.X / 2, hz = p.S.Z / 2;
        var bc = p.C;
        Vector3 P(float x, float y, float z) => bc + new Vector3(x, y, z);
        if (p.RidgeX) { r0 = P(-hx, p.Rise, 0); r1 = P(hx, p.Rise, 0); }
        else { r0 = P(0, p.Rise, -hz); r1 = P(0, p.Rise, hz); }
        return new[] { P(-hx, 0, -hz), P(hx, 0, -hz), P(hx, 0, hz), P(-hx, 0, hz) };
    }

    private static Vector3[] GablePoints(Piece p)
    {
        var c = GableCorners(p, out var r0, out var r1);
        return new[] { c[0], c[1], c[2], c[3], r0, r1 };
    }

    private static void GableMesh(MeshBuilder b, Piece p, Color col)
    {
        var c = GableCorners(p, out var r0, out var r1);
        var a = c[0]; var bb = c[1]; var cc = c[2]; var d = c[3];
        if (p.RidgeX)
        {
            b.Quad(a, r0, r1, bb, col, true);
            b.Quad(d, cc, r1, r0, col, true);
            b.Tri(a, d, r0, col, true); b.Tri(bb, r1, cc, col, true);
        }
        else
        {
            b.Quad(a, d, r1, r0, col, true);
            b.Quad(bb, r0, r1, cc, col, true);
            b.Tri(a, r0, bb, col, true); b.Tri(d, cc, r1, col, true);
        }
    }
}
