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
    private static readonly Dictionary<int, Mesh> _einheit = new();
    public int AktivAnzahl => _aktiv.Count;
    public int LiegtAnzahl { get { int n = 0; foreach (var v in _liegt.Values) n += v.xf.Count; return n; } }

    public override void _EnterTree() { Instance = this; Structure.Eingeschlagen += Neu; }
    public override void _ExitTree() { if (Instance == this) Instance = null; Structure.Eingeschlagen -= Neu; }

    private static int Key(SchuttTeil t) => t.Block >= 0 ? 100 + t.Block : (int)(t.Art switch { Fracture.Break.Holz => Mat.Wood, Fracture.Break.Ziegel => Mat.Brick, Fracture.Break.Metall => Mat.Steel, _ => Mat.Concrete });

    /// <summary>Einheitswürfel je Baustoff. Ziegel: eigenes Netz, jede Fläche zeigt genau einen Stein der Wandtextur (der Block-Shader legt
    /// sein Fugenraster nach Weltlage und zöge Fugen quer über das Stück). Andere: UV2 = Bruchfläche des Baustoffs.</summary>
    private static Mesh Einheit(int key)
    {
        if (_einheit.TryGetValue(key, out var m)) return m;
        bool ziegel = key == 100 + (int)BMat.Ziegel || key == (int)Mat.Brick;
        var arr = new BoxMesh { Size = Vector3.One }.GetMeshArrays();
        var vs = (Vector3[])arr[(int)Mesh.ArrayType.Vertex];
        var ns = (Vector3[])arr[(int)Mesh.ArrayType.Normal];
        int n = vs.Length;
        var am = new ArrayMesh();
        if (ziegel)
        {
            var (u0, u1, v0, v1) = SteinRechteck();
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var p = vs[i] + Vector3.One * 0.5f; var q = ns[i];
                // Flächenkoordinaten: Länge = x (bei ±x-Flächen z), Höhe = y (bei ±y-Flächen z)
                float a = MathF.Abs(q.X) > 0.5f ? p.Z * 0.48f : p.X;
                float b = MathF.Abs(q.Y) > 0.5f ? p.Z : p.Y;
                uv[i] = new Vector2(u0 + (u1 - u0) * a, v0 + (v1 - v0) * (1f - b));
            }
            arr[(int)Mesh.ArrayType.TexUV] = uv;
            am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            am.SurfaceSetMaterial(0, SteinMaterial());
        }
        else if (key == 100 + (int)BMat.Beton || key == 100 + (int)BMat.Stahlbeton || key == (int)Mat.Concrete)
        {
            // Beton: kantiger Brocken statt Würfel (verzerrtes Ikosaeder, flach schattiert, Bruchfläche)
            am = BetonBrocken();
            try { am.SurfaceSetMaterial(0, Structure.MatFor(key)); } catch (Exception) { }
        }
        else
        {
            var uv2 = new Vector2[n];
            for (int i = 0; i < n; i++) uv2[i] = new Vector2(1f, 0.15f);
            arr[(int)Mesh.ArrayType.TexUV2] = uv2;
            am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            try { am.SurfaceSetMaterial(0, Structure.MatFor(key)); } catch (Exception) { }
        }
        _einheit[key] = am;
        return am;
    }

    private static readonly Dictionary<Fracture.Break, StandardMaterial3D> _kern = new();
    /// <summary>Kern des Haufens: feiner Schutt/Staub mit Körnung aus der Beton-Albedo und -Normalenkarte (Weltprojektion). Deren warmes
    /// Mittel (0,40/0,36/0,29) wird je Baustoff auf die Staubfarbe ausgeglichen (vorher wirkte Beton braun, Holz weiß).</summary>
    private static StandardMaterial3D KernMaterial(Fracture.Break art)
    {
        if (_kern.TryGetValue(art, out var m)) return m;
        const string d = "res://assets/materials/blocks/beton/";
        var ziel = art switch
        {
            Fracture.Break.Ziegel => new Color(0.4f, 0.29f, 0.24f), Fracture.Break.Holz => new Color(0.42f, 0.34f, 0.25f),   // Ziegel: Ziegelmehl mit grauem Mörtelstaub
            Fracture.Break.Metall => new Color(0.45f, 0.42f, 0.39f), _ => new Color(0.52f, 0.53f, 0.54f),
        };
        m = new StandardMaterial3D { AlbedoColor = ziel, Roughness = 1f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One * 1.6f };
        if (ResourceLoader.Exists(d + "albedo.jpg"))
        {
            m.AlbedoTexture = GD.Load<Texture2D>(d + "albedo.jpg");
            m.AlbedoColor = new Color(ziel.R / 0.40f, ziel.G / 0.36f, ziel.B / 0.29f);
        }
        if (ResourceLoader.Exists(d + "normal_gl.jpg")) { m.NormalEnabled = true; m.NormalScale = 1.8f; m.NormalTexture = GD.Load<Texture2D>(d + "normal_gl.jpg"); }
        _kern[art] = m;
        return m;
    }

    /// <summary>Unregelmäßiger Betonbrocken in der Einheitsbox (−0,5..0,5): Ikosaeder, Ecken radial 0,7–1,1 verschoben, eine Seite abgeflacht.</summary>
    private static ArrayMesh BetonBrocken()
    {
        float t = (1f + MathF.Sqrt(5f)) / 2f;
        var p = new[]
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        uint h = 0x9E3779B9u;
        float R() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xFFFF) / 65535f; }
        for (int i = 0; i < p.Length; i++)
        {
            var v = p[i].Normalized() * (0.7f + 0.4f * R());
            if (v.Y < -0.45f) v.Y = -0.45f - 0.05f * R();   // Bruchkante unten flach (liegt auf)
            p[i] = v * 0.5f;
        }
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < f.Length; i += 3)
        {
            var a = p[f[i]]; var b = p[f[i + 1]]; var c = p[f[i + 2]];
            var n = (c - a).Cross(b - a).Normalized();
            if (n.Dot(a + b + c) < 0) { (b, c) = (c, b); n = -n; }
            foreach (var v in new[] { a, b, c }) { st.SetNormal(n); st.SetUV2(new Vector2(1f, 0.12f)); st.SetColor(Colors.White); st.AddVertex(v); }
        }
        return st.Commit();
    }

    private static StandardMaterial3D _stein;
    /// <summary>Einzelstein-Material aus den Karten der Ziegelwand (gleiche Albedo/Normal/ORM wie die Wand, Farbe je Stück über Instanzfarbe).</summary>
    private static StandardMaterial3D SteinMaterial()
    {
        if (_stein != null) return _stein;
        const string d = "res://assets/materials/blocks/ziegel/";
        _stein = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f, AlbedoColor = new Color(0.82f, 0.8f, 0.8f) };
        if (ResourceLoader.Exists(d + "albedo.jpg")) _stein.AlbedoTexture = GD.Load<Texture2D>(d + "albedo.jpg");
        if (ResourceLoader.Exists(d + "normal_gl.jpg")) { _stein.NormalEnabled = true; _stein.NormalTexture = GD.Load<Texture2D>(d + "normal_gl.jpg"); }
        if (ResourceLoader.Exists(d + "orm.jpg"))
        {
            var orm = GD.Load<Texture2D>(d + "orm.jpg");
            _stein.AOEnabled = true; _stein.AOTexture = orm; _stein.AOTextureChannel = BaseMaterial3D.TextureChannel.Red;
            _stein.RoughnessTexture = orm; _stein.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
        }
        return _stein;
    }

    /// <summary>Ein ganzer Stein der Kachel (Reihe 5, zweiter Stein) aus der Fugenkarte, 4 % Rand gegen Fugenreste.</summary>
    private static (float u0, float u1, float v0, float v1) SteinRechteck()
    {
        var st = WandBruch.Steine.SteinInKachel(5, 1);
        float du = (st.u1 - st.u0) * 0.09f;
        float v0 = 5f / WandBruch.Steine.Reihen, v1 = 6f / WandBruch.Steine.Reihen, dv = (v1 - v0) * 0.2f;
        return (st.u0 + du, st.u1 - du, v0 + dv, v1 - dv);
    }

    /// <summary>Einschlag übernommen: Stücke erzeugen (Hauptfaden).</summary>
    public void Neu(Structure st, BruchErgebnis r)
    {
        if (r.Haufen.Count > 0) HaufenZeigen(st);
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
            var mmi = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Einheit(key) } };
            AddChild(mmi);
            _liegt[(st, key)] = v = (mmi, new List<Transform3D>());
        }
        v.xf.Add(new Transform3D(xf.Basis.Orthonormalized().Scaled(Vector3.One) * Basis.FromScale(groesse), xf.Origin));
        var mm = v.mmi.Multimesh;
        mm.InstanceCount = v.xf.Count;
        for (int i = 0; i < v.xf.Count; i++) { mm.SetInstanceTransform(i, v.xf[i]); mm.SetInstanceColor(i, Ton(v.xf[i].Origin)); }
    }

    private readonly Dictionary<Structure, List<(SchuttHaufen h, Node3D n)>> _haufen = new();
    /// <summary>Zähler für Tests: neu vernetzte Haufen.</summary>
    internal int HaufenNeuGebaut;

    /// <summary>Haufen eines Baus zeigen (nach Einschlag/Laden). Unveränderte Haufen behalten ihr Netz; nur neue oder gewachsene werden
    /// vernetzt (Leistungsprüfer 18.12.: alle Haufen je Rakete neu vernetzt = ~17 MB Belegung je Rakete im Hauptfaden). Neue Haufen
    /// entstehen über mehrere Bilder (Runde 7: ~4 neue Haufen je Rakete à ~2 ms Cloud in einem Bild), siehe <see cref="HaufenAbarbeiten"/>.
    /// Kollision: Spieler/Zombies laufen darüber, Stücke bleiben darauf liegen.</summary>
    public void HaufenZeigen(Structure st)
    {
        _haufen.TryGetValue(st, out var alt);
        var neu = new List<(SchuttHaufen h, Node3D n)>(st.Haufen.Count);
        var genommen = alt != null ? new bool[alt.Count] : null;
        foreach (var h in st.Haufen)
        {
            int ai = -1;
            if (alt != null)
                for (int i = 0; i < alt.Count; i++)
                    if (!genommen[i] && (alt[i].n == null || IsInstanceValid(alt[i].n)) && alt[i].h.Identisch(h)) { ai = i; break; }
            if (ai >= 0) { neu.Add(alt[ai]); genommen[ai] = true; if (alt[ai].n == null) _haufenOffen = true; continue; }
            neu.Add((h, null));   // wird in HaufenAbarbeiten vernetzt
            _haufenOffen = true;
        }
        if (alt != null) for (int i = 0; i < alt.Count; i++) if (!genommen[i] && alt[i].n != null && IsInstanceValid(alt[i].n)) alt[i].n.QueueFree();
        _haufen[st] = neu;
    }

    private bool _haufenOffen;
    /// <summary>Budget je Bild für neue Haufen (mindestens einer je Bild).</summary>
    public static double HaufenBudgetMs = 1.5;

    /// <summary>Offene Haufen vernetzen, bis das Budget um ist (≤ 0 = alle). true = es bleiben welche.</summary>
    public bool HaufenAbarbeiten(double budgetMs)
    {
        if (!_haufenOffen) return false;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        bool eins = false;
        foreach (var liste in _haufen.Values)
            for (int i = 0; i < liste.Count; i++)
            {
                if (liste[i].n != null) continue;
                if (eins && budgetMs > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds >= budgetMs) return true;
                liste[i] = (liste[i].h, HaufenKnoten(liste[i].h));
                HaufenNeuGebaut++; eins = true;
            }
        _haufenOffen = false;
        return false;
    }

    public override void _Process(double delta) => HaufenAbarbeiten(HaufenBudgetMs);

    private Node3D HaufenKnoten(in SchuttHaufen h)
    {
        int key = h.Block >= 0 ? 100 + h.Block : (int)(h.Art switch { Fracture.Break.Holz => Mat.Wood, Fracture.Break.Ziegel => Mat.Brick, Fracture.Break.Metall => Mat.Steel, _ => Mat.Concrete });
        Material mat = null;
        try { mat = Structure.MatFor(key); } catch (Exception) { }
        // Kern: feiner Bruch/Staub (Beton-Bruchfläche, eingefärbt nach Baustoff), darüber Brocken als MultiMesh
        var mesh = h.Netz(KernMaterial(h.Art), out var tris);
        var body = new StaticBody3D { CollisionLayer = 1u, CollisionMask = 0 };
        var shape = new ConcavePolygonShape3D(); shape.SetFaces(tris);
        body.AddChild(new CollisionShape3D { Shape = shape });
        body.AddChild(new MeshInstance3D { Mesh = mesh });
        var brocken = h.Brocken(out int anzahl);
        if (anzahl > 0)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Einheit(key), InstanceCount = anzahl };
            mm.Buffer = MmPuffer(brocken, anzahl, h.Fuss);   // ein Aufruf statt zwei je Stück (Runde 7)
            body.AddChild(new MultiMeshInstance3D { Multimesh = mm });
        }
        AddChild(body);
        body.GlobalPosition = h.Fuss;
        return body;
    }

    /// <summary>MultiMesh-Puffer (je Stück 12 Werte Transform zeilenweise + 4 Farbe), Farbe wie <see cref="Ton"/> mit Staub 0,25.</summary>
    private static float[] MmPuffer(Transform3D[] xf, int n, Vector3 fuss)
    {
        var f = new float[n * 16];
        for (int i = 0; i < n; i++)
        {
            var b = xf[i].Basis; var o = xf[i].Origin; int k = i * 16;
            f[k] = b.Row0.X; f[k + 1] = b.Row0.Y; f[k + 2] = b.Row0.Z; f[k + 3] = o.X;
            f[k + 4] = b.Row1.X; f[k + 5] = b.Row1.Y; f[k + 6] = b.Row1.Z; f[k + 7] = o.Y;
            f[k + 8] = b.Row2.X; f[k + 9] = b.Row2.Y; f[k + 10] = b.Row2.Z; f[k + 11] = o.Z;
            var c = Ton(o + fuss, 0.25f); f[k + 12] = c.R; f[k + 13] = c.G; f[k + 14] = c.B; f[k + 15] = c.A;
        }
        return f;
    }

    /// <summary>Helligkeit je Stück (gebrannte Steine streuen), deterministisch aus der Lage.</summary>
    /// <param name="mehrStaub">Haufen: Stücke liegen im Mörtel-/Bruchstaub (heller, grauer) und verschatten sich gegenseitig.</param>
    private static Color Ton(Vector3 p, float mehrStaub = 0f)
    {
        uint h = (uint)((int)(p.X * 997f) * 73856093 ^ (int)(p.Y * 991f) * 19349663 ^ (int)(p.Z * 983f) * 83492791);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        // Brennfarbe streut, dazu Staub (grau-beige) und Ruß je Stück: keine fabrikneuen Steine
        float t = 0.62f + 0.4f * ((h & 0xFFFF) / 65535f);
        float r = 0.96f + 0.08f * (((h >> 16) & 0xFF) / 255f);
        float staub = 0.15f + mehrStaub + 0.35f * (((h >> 24) & 0xFF) / 255f);
        t += mehrStaub * 0.4f;
        var c = new Color(t * r, t, t / r);
        return c.Lerp(new Color(0.78f, 0.74f, 0.68f) * t, staub);
    }

    /// <summary>Höhe der Haufen eines Baus an p (für die Ablage ohne Physik, Vorschau); −1 = kein Haufen.</summary>
    public static float HaufenHoehe(Structure st, Vector3 p)
    {
        float y = -1;
        foreach (var h in st.Haufen) { float v = h.HoeheBei(p); if (v >= 0) y = MathF.Max(y, h.Fuss.Y + v); }
        return y;
    }

    /// <summary>Gespeicherten Schutt eines Baus anzeigen.</summary>
    public void Laden(Structure st)
    {
        if (st.Haufen.Count > 0) { HaufenZeigen(st); HaufenAbarbeiten(0); }
        foreach (var t in st.SchuttLiegt) Zeigen(st, t.Groesse, Key(t), new Transform3D(t.Rot, t.Pos));
    }
}
