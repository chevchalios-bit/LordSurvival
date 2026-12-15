using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Schutt aus Wandbrüchen (Lord 15.12. 21:59): Stücke fallen kurz als Starrkörper (Jolt), kommen zur Ruhe und werden dann zu liegendem
/// Streugut eingefroren (MultiMesh je Bau und Baustoff, ohne Kollision), das im Spielstand bleibt (Structure.SchuttLiegt).
/// Leistung: höchstens AktivMax gleichzeitig fallende Stücke; was darüber hinausgeht, landet sofort am Boden unter seiner Startlage.
/// </summary>
public partial class WandSchutt : Node3D
{
    public static WandSchutt Instance { get; private set; }
    public const int AktivMax = 64;
    public const float RuheNach = 4f;
    /// <summary>Kollisionsebene der fallenden Stücke (eigene Ebene: Spieler und Zombies stoßen sie nicht, sie liegen auf Welt und Bauten).</summary>
    public const uint Ebene = 1u << 9;

    private sealed class Aktiv { public RigidBody3D Body; public Structure St; public SchuttTeil T; public float Alter; }
    private readonly List<Aktiv> _aktiv = new();
    private readonly Dictionary<(Structure st, int key), (MultiMeshInstance3D mmi, List<Transform3D> xf)> _liegt = new();
    private static readonly Dictionary<int, BoxMesh> _einheit = new();
    public int AktivAnzahl => _aktiv.Count;
    public int LiegtAnzahl { get { int n = 0; foreach (var v in _liegt.Values) n += v.xf.Count; return n; } }

    public override void _EnterTree() { Instance = this; Structure.Eingeschlagen += Neu; }
    public override void _ExitTree() { if (Instance == this) Instance = null; Structure.Eingeschlagen -= Neu; }

    private static int Key(SchuttTeil t) => t.Block >= 0 ? 100 + t.Block : (int)(t.Art switch { Fracture.Break.Holz => Mat.Wood, Fracture.Break.Ziegel => Mat.Brick, Fracture.Break.Metall => Mat.Steel, _ => Mat.Concrete });

    private static BoxMesh Einheit(int key)
    {
        if (_einheit.TryGetValue(key, out var m)) return m;
        m = new BoxMesh { Size = Vector3.One };
        try { m.Material = Structure.MatFor(key); } catch (Exception) { }
        _einheit[key] = m;
        return m;
    }

    /// <summary>Einschlag übernommen: Stücke erzeugen (Hauptfaden).</summary>
    public void Neu(Structure st, BruchErgebnis r)
    {
        foreach (var t in r.Schutt)
        {
            if (_aktiv.Count >= AktivMax) { Ablegen(st, t, Landen(t.Pos, t.Rot, t.Groesse)); continue; }
            var body = new RigidBody3D
            {
                Mass = Math.Clamp(t.Groesse.X * t.Groesse.Y * t.Groesse.Z * WandBruch.WerteFuer(t.Art).SchuttDichte, 0.05f, 40f),
                CollisionLayer = Ebene, CollisionMask = 1u,
                ContinuousCd = t.Geschw.Length() > 6f,
                LinearVelocity = t.Geschw,
                AngularVelocity = new Vector3(t.Geschw.Z, t.Geschw.X, -t.Geschw.Y) * 1.5f,
            };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = t.Groesse } });
            body.AddChild(new MeshInstance3D { Mesh = Einheit(Key(t)), Scale = t.Groesse });
            AddChild(body);
            body.GlobalTransform = new Transform3D(t.Rot, t.Pos);
            _aktiv.Add(new Aktiv { Body = body, St = st, T = t });
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        for (int i = _aktiv.Count - 1; i >= 0; i--)
        {
            var a = _aktiv[i];
            a.Alter += (float)delta;
            if (!IsInstanceValid(a.Body)) { _aktiv.RemoveAt(i); continue; }
            bool ruhig = a.Body.Sleeping || a.Alter > 0.6f && a.Body.LinearVelocity.LengthSquared() < 0.01f && a.Body.AngularVelocity.LengthSquared() < 0.04f;
            if (!ruhig && a.Alter < RuheNach && a.Body.GlobalPosition.Y > -200f) continue;
            var xf = a.Body.GlobalTransform;
            a.Body.QueueFree();
            _aktiv.RemoveAt(i);
            Ablegen(a.St, a.T, xf);
        }
    }

    /// <summary>Startlage senkrecht nach unten auf Welt/Bau legen (über der Obergrenze, oder ohne Physik).</summary>
    private Transform3D Landen(Vector3 pos, Basis rot, Vector3 g)
    {
        float y = pos.Y - 30f;
        var space = GetWorld3D()?.DirectSpaceState;
        if (space != null)
        {
            var q = PhysicsRayQueryParameters3D.Create(pos + Vector3.Up * 0.05f, pos + Vector3.Down * 30f, 1u);
            var hit = space.IntersectRay(q);
            if (hit.Count > 0) y = ((Vector3)hit["position"]).Y;
        }
        // flach hinlegen: größte Fläche nach unten
        var b = g.Y > g.X || g.Y > g.Z ? new Basis(Vector3.Forward, MathF.PI / 2) : Basis.Identity;
        return new Transform3D(b * new Basis(Vector3.Up, rot.GetEuler().Y), new Vector3(pos.X, y + MathF.Min(g.X, MathF.Min(g.Y, g.Z)) * 0.5f, pos.Z));
    }

    private void Ablegen(Structure st, SchuttTeil t, Transform3D xf)
    {
        st?.SchuttLiegt.Add(new SchuttTeil(xf.Origin, t.Groesse, Vector3.Zero, xf.Basis.Orthonormalized(), t.Art, t.Block, t.Vorn));
        Zeigen(st, t.Groesse, Key(t), xf);
    }

    /// <summary>Liegendes Stück anzeigen (auch beim Laden aus dem Spielstand).</summary>
    public void Zeigen(Structure st, Vector3 groesse, int key, Transform3D xf)
    {
        if (!_liegt.TryGetValue((st, key), out var v))
        {
            var mmi = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Einheit(key) } };
            AddChild(mmi);
            _liegt[(st, key)] = v = (mmi, new List<Transform3D>());
        }
        v.xf.Add(new Transform3D(xf.Basis.Orthonormalized().Scaled(Vector3.One) * Basis.FromScale(groesse), xf.Origin));
        var mm = v.mmi.Multimesh;
        mm.InstanceCount = v.xf.Count;
        for (int i = 0; i < v.xf.Count; i++) mm.SetInstanceTransform(i, v.xf[i]);
    }

    /// <summary>Gespeicherten Schutt eines Baus anzeigen.</summary>
    public void Laden(Structure st)
    {
        foreach (var t in st.SchuttLiegt) Zeigen(st, t.Groesse, Key(t), new Transform3D(t.Rot, t.Pos));
    }
}
