using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum Mat : byte { Plaster, Brick, Wood, Roof, Concrete, Facade, Steel, Carpet, Glass }

public enum PieceKind : byte { Box, Gable, Rubble, Shaped }

/// <summary>Zwischenspeicher eines Lochnetzes (unveränderlich, Austausch per Zuweisung).</summary>
internal sealed record LochNetzSpeicher(List<WandBruch.Loch> Loecher, ulong Sig, Color Col, Vector3[] V, Vector3[] N, Color[] C, Vector2[] U2,
    Vector3[] FV, Vector3[] FN, Color[] FC, Vector2[] FU2);

/// <summary>Ein zerstörbares Bauteil (Wandabschnitt, Sturz, Decke, Dach ...). Statik über Träger-Liste.</summary>
public sealed class Piece
{
    public int Id;
    public PieceKind Kind;
    public Mat Mat;
    public Vector3 C, S;            // Mittelpunkt, Größe (Gable: Grundfläche S.X/S.Z, Basis in C)
    public float Yaw;               // Drehung um die Hochachse (nur unzerstörbare Kästen, z. B. Brücken)
    public float Pitch;             // Neigung der Längsachse (Leitplanken, Mittelwand an Steigungen)
    public Basis Rot => Yaw == 0f && Pitch == 0f ? Basis.Identity : new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Back, Pitch);
    public bool RidgeX; public float Rise;
    public float Hp, MaxHp;
    public bool Indestructible;
    public bool Collide = true;
    public int Group = -1;
    /// <summary>Haus-Kennung 1–255 (0 = keines, z. B. eigene Bauten) für den Shader: CUSTOM0.g, z. B. Lackfarbe je Haus (TA). Nur Optik, kein Einfluss auf Welt/Hash.</summary>
    public byte Haus;
    public int[] Supports = Array.Empty<int>();
    public int Need = 1;            // so viele Träger müssen stehen
    public float FloorY;            // hier landen Trümmer
    public bool Alive = true;
    /// <summary>Kollisions-Eigner am StaticBody3D der Struktur (kein eigener Knoten, LP-5 b: weniger Knoten und GC-Handles); NoShape = keiner.</summary>
    public uint ShapeOwner = NoShape;
    public const uint NoShape = uint.MaxValue;
    /// <summary>Geformter Block (Blocks.Shapes): Form und Drehung; C = Zellmitte, S = (1,1,1).</summary>
    public ushort ShapeId;
    /// <summary>Lage nach Blocks.Rotate (0–63).</summary>
    public byte Rot4;
    /// <summary>Baustoff aus dem Blockbaukasten (BMat) oder -1. Bestimmt das Material über Art.BlockMaterial.</summary>
    public sbyte Block = -1;
    /// <summary>Innenausstattung (Möbel): eigenes Netz je Gruppe mit kurzer Sichtweite (Optik T9), sonst wie ein Bauteil.</summary>
    public bool Detail;
    /// <summary>Innenleben (Möbel, Kisten, Streugut im Gebäude): eigenes Netz mit Sichtweite DetailInnenEnd (Leistungsbudget 8.12.: ab 40 m aus).</summary>
    public bool Innen;
    public List<CollisionShape3D> Extra;
    /// <summary>Löcher aus Einschlägen (WandBruch, Weltkoordinaten). Wird nur ersetzt, nie verändert (der Netz-Task liest ohne Sperre).</summary>
    public List<WandBruch.Loch> Loecher;
    /// <summary>Fertiges Lochnetz (Netz-Task), wiederverwendet solange Löcher und Nachbarn gleich bleiben.</summary>
    internal LochNetzSpeicher LochCache;
    /// <summary>Kollisionsdreiecke nach Lochform (aus dem Netz-Task), null = Form des heilen Blocks.</summary>
    public Vector3[] BruchKollision;
    internal volatile bool KollisionNeu;
    /// <summary>Eigener kleiner Körper für die Lochkollision (Leistungsprüfer 18.12.: eine Form am großen Körper ändern baut dessen ganze
    /// Sammelform neu, Physik-Spitze 140 ms je Rakete).</summary>
    internal StaticBody3D LochKoerper;
    public Vector3 CellOrigin => C - new Vector3(0.5f, 0.5f, 0.5f);
}

/// <summary>
/// Gruppe zerstörbarer Bauteile mit gemeinsamem Netz je Material (ein Ort oder ein Bunker).
/// Kapitel 04 (Zerstörung) als Bauteil-Modell: Schaden je Teil, Einsturz ohne Träger, Trümmer bleiben liegen.
/// Netz-Neuaufbau nach Schäden im Hintergrund, Hochladen auf dem Hauptthread.
/// </summary>
public sealed partial class Structure
{
    public static Material[] Mats;
    public static StandardMaterial3D Steel, Carpet, GlassPane;

    public static void InitMaterials()
    {
        Steel = new StandardMaterial3D { AlbedoColor = new Color(0.27f, 0.29f, 0.30f), Metallic = 0.6f, Roughness = 0.55f };
        Carpet = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.14f, 0.11f), Roughness = 1f };
        // Glasblock (M2-27h): durchsichtige Scheibe, leicht grünlich, glatt
        GlassPane = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.72f, 0.70f, 0.28f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.04f, Metallic = 0.1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        // Gebäude nutzen dieselben Fotoscan-Materialien wie die Baublöcke (Lord: Gebäude aus denselben Blöcken, Optik aus einem Guss;
        // QS/Lord 6.12.: Rechenmuster der Fassade zu künstlich). Dach und Hochhausfassade bleiben vorerst beim Gebäudeshader.
        Mats = new Material[] { Art.BlockMaterial(BMat.Putz), Art.BlockMaterial(BMat.Ziegel), Art.BlockMaterial(BMat.Holz), Art.Roof, Art.BlockMaterial(BMat.Beton), Art.Facade, Steel, Carpet, GlassPane };
    }

    /// <summary>Netz-Schlüssel: grobes Material (0..) oder Baukasten-Baustoff (100 + BMat).</summary>
    public static int MatKey(Piece p) => p.Block >= 0 ? 100 + p.Block : (int)p.Mat;
    public static Material MatFor(int key) => key >= 100 ? Art.BlockMaterial((BMat)(key - 100)) : Mats[key];

    /// <summary>Haltbarkeit der Weltbauteile nach Vorbild (materials.xml, Lord 8.12.): Holz 225 (Mwood_regular), Dach 200 (Mwood), Putz 500 (Mstone),
    /// Ziegel 1.200 (Mbrick), Beton 2.500 (Mconcrete), Fassade 1.200 (Mbrick), Stahl 7.000 (Msteel), Teppich 5 (Mcloth), Glas 1 (Mglass).</summary>
    public static float HpFor(Mat m) => m switch
    {
        Mat.Wood => 225, Mat.Roof => 200, Mat.Plaster => 500, Mat.Brick => 1200, Mat.Concrete => 2500, Mat.Facade => 1200, Mat.Steel => 7000, Mat.Carpet => 5, Mat.Glass => 1, _ => 1000,
    };
    /// <summary>Werte bis Spielstand-Format 3 (Umrechnung alter Stände).</summary>
    public static float OldHpFor(Mat m) => m switch
    {
        Mat.Wood => 150, Mat.Roof => 200, Mat.Plaster => 260, Mat.Brick => 340, Mat.Concrete => 600, Mat.Steel => 2500, Mat.Carpet => 20, Mat.Glass => 40, _ => 1000,
    };

    public int Id;
    public string Name;
    public readonly Node3D Root = new();
    private bool _built;
    public StaticBody3D Body;
    public bool CastShadow = true;
    public bool PlayerBuilt;        // eigene Bauten (gespeichert über BaseBuilder, nicht über PieceHp)
    public Action<int> OnKilled;    // je entferntem Teil
    /// <summary>Für alle gebauten Strukturen: Teil zerbrochen (Brocken im Körperpool, Physics.CorpsePhysics, Kap. 04d). null = aus.</summary>
    public static Action<Structure, Piece> Broken;
    public float VisibilityEnd;     // 0 = unbegrenzt
    public readonly List<Piece> Pieces = new();
    private Dictionary<int, List<int>> _dependents;
    private readonly Rng _rubbleRng;

    public Structure(int id, string name, ulong seed) { Id = id; Name = name; _rubbleRng = new Rng(seed); }

    public int Add(Piece p)
    {
        p.Id = Pieces.Count;
        if (p.Group < 0) p.Group = GroupFor(p.C);
        if (p.Haus == 0) p.Haus = HausTag;
        if (p.MaxHp <= 0) p.MaxHp = HpFor(p.Mat);
        p.Hp = p.MaxHp;
        Pieces.Add(p);
        if (p.Supports.Length > 0) _dependents = null;
        return p.Id;
    }

    /// <summary>Haus-Kennung für alle folgenden Teile (PoiBlocks setzt sie je Gebäude, danach 0). Siehe <see cref="HausHash"/>.</summary>
    public byte HausTag;
    /// <summary>Haus-Kennung 1–255 aus der Lage des Gebäudes (fest je Welt, gleich nach Laden).</summary>
    public static byte HausHash(Vector3 pos)
    {
        unchecked
        {
            uint h = (uint)MathF.Round(pos.X * 4f) * 73856093u ^ (uint)MathF.Round(pos.Z * 4f) * 19349663u ^ (uint)MathF.Round(pos.Y * 4f) * 83492791u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return (byte)(1 + h % 255u);
        }
    }

    public int Box(Mat m, Vector3 c, Vector3 size, float floorY, bool collide = true, int[] supports = null, int need = 1, bool indestructible = false)
        => Add(new Piece { Kind = PieceKind.Box, Mat = m, C = c, S = size, FloorY = floorY, Collide = collide, Supports = supports ?? Array.Empty<int>(), Need = need, Indestructible = indestructible });

    /// <summary>Gedrehter, unzerstörbarer Kasten (Brückenteile).</summary>
    public int BoxYaw(Mat m, Vector3 c, Vector3 size, float yaw, float floorY, bool collide = true, float pitch = 0f)
        => Add(new Piece { Kind = PieceKind.Box, Mat = m, C = c, S = size, Yaw = yaw, Pitch = pitch, FloorY = floorY, Collide = collide, Indestructible = true });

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
        // Netz (mit Außenanalyse Stufe 6) im Hintergrund bauen, während der Hauptfaden die Kollision anlegt (Regel R, Code-QS 15.12.):
        // BuildArrays ist rein (läuft auch beim Umbau nach Schaden im Task), Godot-Objekte entstehen erst in Upload.
        var snap = Pieces.ToArray();
        var vorher = NetzWiederverwenden ? _vorher : null;   // erster Bau füllt die Tabelle schon, dann baut die erste Rakete nur Geändertes
        var netz = Task.Run(() => Vorbereitet(BuildArrays(snap, null, vorher)));
        _batch = true;
        foreach (var p in Pieces) if (p.Alive && p.Collide) AttachShape(p);
        _batch = false; FlushChunks();
        Upload(netz.Result, null);
        LochKollision();
        return Root;
    }

    private readonly Dictionary<uint, int> _ownerPiece = new();
    private static readonly Dictionary<(int, int, int), BoxShape3D> _boxes = new();

    /// <summary>Gemeinsame Kastenform je Größe (mm-genau), nur Haupt-Thread.</summary>
    private static BoxShape3D SharedBox(Vector3 size)
    {
        var k = ((int)MathF.Round(size.X * 1000), (int)MathF.Round(size.Y * 1000), (int)MathF.Round(size.Z * 1000));
        if (!_boxes.TryGetValue(k, out var b)) _boxes[k] = b = new BoxShape3D { Size = size };
        return b;
    }

    /// <summary>Anzahl Form-Eigner einzelner Teile (Test LP-5 b).</summary>
    public int PieceShapeCount => _ownerPiece.Count;
    public static int SharedBoxCount => _boxes.Count;

    private void AttachShape(Piece p)
    {
        if (p.Kind == PieceKind.Shaped)
        {
            // Kollision nach Form, je 16-m-Abschnitt zu einem Dreiecksnetz zusammengefasst (Leistung bei vielen Blöcken)
            var key = ChunkKey(p);
            if (!_chunks.TryGetValue(key, out var ch)) _chunks[key] = ch = new ShapeChunk();
            ch.Pieces.Add(p.Id);
            _chunkDirty.Add(key);
            if (!_batch) FlushChunks();
            return;
        }
        // Leistungsprüfer LP-5 (b): früher ein CollisionShape3D-Knoten und eine eigene BoxShape3D je Teil (≈ 38.000 Knoten).
        // Jetzt ein Form-Eigner direkt am Körper, Kastenformen gleicher Größe geteilt.
        Shape3D shape = p.Kind == PieceKind.Gable ? new ConvexPolygonShape3D { Points = GablePoints(p) } : SharedBox(p.S);
        uint o = Body.CreateShapeOwner(Body);
        Body.ShapeOwnerAddShape(o, shape);
        if (p.Kind != PieceKind.Gable) Body.ShapeOwnerSetTransform(o, new Transform3D(p.Rot, p.C));
        _ownerPiece[o] = p.Id;
        p.ShapeOwner = o;
    }

    // ------------------------------------------------------------------ Kollision geformter Blöcke je Abschnitt

    public const float ChunkSize = 16f;
    private sealed class ShapeChunk { public CollisionShape3D Cs; public StaticBody3D Koerper; public readonly HashSet<int> Pieces = new(); public int[] FacePiece = System.Array.Empty<int>(); }
    private readonly Dictionary<(int, int, int), ShapeChunk> _chunks = new();
    private readonly HashSet<(int, int, int)> _chunkDirty = new();
    private bool _batch;
    public int ChunkCount => _chunks.Count(c => c.Value.Cs != null);
    public int ChunkRebuilds { get; private set; }

    /// <summary>Gehört der getroffene Körper zu diesem Bau (großer Körper, Abschnitt oder Lochkörper)?</summary>
    public bool Gehoert(GodotObject o) => o is Node n && n.HasMeta("structure") && n.GetMeta("structure").AsInt32() == Id && Body != null && (n == Body || n.GetParent() == Root);

    /// <summary>Eigener statischer Körper unter dem Bau, gleiche Ebenen und Kennung wie der große Körper.</summary>
    private StaticBody3D TeilKoerper(string name)
    {
        var k = new StaticBody3D { Name = name, CollisionLayer = Body.CollisionLayer, CollisionMask = Body.CollisionMask };
        k.SetMeta("structure", Id);
        Root.AddChild(k);
        return k;
    }

    private static (int, int, int) ChunkKey(Piece p) =>
        ((int)MathF.Floor(p.C.X / ChunkSize), (int)MathF.Floor(p.C.Y / ChunkSize), (int)MathF.Floor(p.C.Z / ChunkSize));

    private void FlushChunks()
    {
        if (Body == null || _chunkDirty.Count == 0) return;
        foreach (var key in _chunkDirty)
        {
            var ch = _chunks[key];
            var mb = new MeshBuilder();
            var faces = new List<int>();
            foreach (int id in ch.Pieces.OrderBy(i => i))
            {
                var p = Pieces[id];
                if (!p.Alive || p.BruchKollision != null) continue;   // eigene Lochkollision (WandBruch)
                int before = mb.Count;
                Blocks.Mesh(mb, p.ShapeId, p.CellOrigin, p.Rot4, Colors.White);
                for (int f = before / 3; f < mb.Count / 3; f++) faces.Add(id);
            }
            ch.FacePiece = faces.ToArray();
            if (faces.Count == 0)
            {
                if (ch.Cs != null) { ch.Cs.Disabled = true; ch.Koerper.QueueFree(); ch.Cs = null; ch.Koerper = null; }
                continue;
            }
            var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
            shape.SetFaces(mb.V.ToArray());
            if (ch.Cs == null)
            {
                // je Abschnitt ein eigener Körper: ein Treffer ändert nur diesen, nicht die Sammelform des ganzen Baus
                ch.Koerper = TeilKoerper("Abschnitt");
                ch.Koerper.SetMeta("chunk", true);
                ch.Cs = new CollisionShape3D { Shape = shape };
                ch.Koerper.AddChild(ch.Cs);
            }
            else ch.Cs.Shape = shape;
            ChunkRebuilds++;
        }
        _chunkDirty.Clear();
    }

    /// <summary>Getroffenes Teil aus einem Strahltreffer (Kollisionsform mit Teil-Kennung oder Dreieck eines Abschnitts), sonst -1.</summary>
    public int PieceFromHit(Godot.Collections.Dictionary r)
    {
        if (Body == null || r.Count == 0) return -1;
        if (r.ContainsKey("collider") && r["collider"].AsGodotObject() is StaticBody3D kb && kb != Body)
        {
            if (kb.HasMeta("piece")) return kb.GetMeta("piece").AsInt32();
            if (!kb.HasMeta("chunk") || !r.ContainsKey("face_index")) return -1;
            int fk = r["face_index"].AsInt32();
            foreach (var ch in _chunks.Values)
                if (ch.Koerper == kb) return fk >= 0 && fk < ch.FacePiece.Length ? ch.FacePiece[fk] : -1;
            return -1;
        }
        uint owner = Body.ShapeFindOwner(r["shape"].AsInt32());
        if (_ownerPiece.TryGetValue(owner, out int pid)) return pid;
        if (Body.ShapeOwnerGetOwner(owner) is not Node sn) return -1;
        if (!sn.HasMeta("chunk") || !r.ContainsKey("face_index")) return -1;
        int fi = r["face_index"].AsInt32();
        foreach (var ch in _chunks.Values)
            if (ch.Cs == sn) return fi >= 0 && fi < ch.FacePiece.Length ? ch.FacePiece[fi] : -1;
        return -1;
    }

    // Netze in 96-m-Gruppen: ein Treffer baut nur die betroffene Gruppe neu (QS-Befund: Ruckler beim Schlagen)
    public const float GroupSize = 96f;
    private readonly Dictionary<(int, int), int> _groupOf = new();
    private readonly Dictionary<(int g, int m), MeshInstance3D> _groupMeshes = new();
    /// <summary>Prüfsumme des hochgeladenen Netzes je Schlüssel: unverändert = kein neuer Upload (Mehrkern A, Lord 17.12.).</summary>
    private readonly Dictionary<(int g, int m), ulong> _groupPruef = new();
    private readonly HashSet<int> _dirty = new();
    private HashSet<int> _building;

    private int GroupFor(Vector3 c)
    {
        var key = ((int)MathF.Floor(c.X / GroupSize), (int)MathF.Floor(c.Z / GroupSize));
        if (!_groupOf.TryGetValue(key, out int g)) _groupOf[key] = g = _groupOf.Count;
        return g;
    }

    /// <summary>Achsparallele Hülle eines Teils (geformte Blöcke: Zelle).</summary>
    public static (Vector3 mn, Vector3 mx) Bounds(Piece p)
    {
        if (p.Kind == PieceKind.Shaped) return (p.C - Vector3.One * 0.5f, p.C + Vector3.One * 0.5f);
        var r = p.Rot;
        var ext = (r.Column0 * p.S.X).Abs() / 2 + (r.Column1 * p.S.Y).Abs() / 2 + (r.Column2 * p.S.Z).Abs() / 2;
        return (p.C - ext, p.C + ext);
    }

    /// <summary>Seiten (Bit 0 −X, 1 +X, 2 −Z, 3 +Z), an denen ein stehendes Nachbarteil anliegt (Bild-QS 0.42: Bruchrest frei stehender
    /// Blöcke schwebte, weil die Außenhaut immer als getragen galt). Nur für beschädigte Teile, daher linear über die Teile.</summary>
    public static byte HeldSides(Piece p, IReadOnlyList<Piece> pieces)
    {
        const float Gap = 0.04f, Ov = 0.05f;
        var (mn, mx) = Bounds(p);
        byte m = 0;
        foreach (var q in pieces)
        {
            if (q == p || !q.Alive || q.Kind == PieceKind.Rubble || q.Kind == PieceKind.Gable || q.Detail) continue;
            var (qn, qx) = Bounds(q);
            if (qn.Y > mx.Y - Ov || qx.Y < mn.Y + Ov) continue;
            bool ovZ = qn.Z < mx.Z - Ov && qx.Z > mn.Z + Ov, ovX = qn.X < mx.X - Ov && qx.X > mn.X + Ov;
            if (ovZ && MathF.Abs(qx.X - mn.X) < Gap) m |= 1;
            if (ovZ && MathF.Abs(qn.X - mx.X) < Gap) m |= 2;
            if (ovX && MathF.Abs(qx.Z - mn.Z) < Gap) m |= 4;
            if (ovX && MathF.Abs(qn.Z - mx.Z) < Gap) m |= 8;
            if (m == 15) break;
        }
        return m;
    }

    internal static Dictionary<(int g, int m), MeshBuilder> BuildArrays(IReadOnlyList<Piece> pieces, HashSet<int> groups) => BuildArrays(pieces, groups, null);

    /// <summary>Netze bauen. Mit <paramref name="vorher"/> (Signatur und Prüfsumme je Schlüssel vom letzten Bau dieses Baus): Schlüssel, deren
    /// Teile sich nicht geändert haben, werden nicht neu gebaut, sondern als Platzhalter mit alter Prüfsumme geliefert (kein Speicher, kein Upload;
    /// Leistungsprüfer 18.12.: ~200 MB Belegung je Rakete → GC-Pausen). Die Tabelle wird für die gebauten Gruppen aktualisiert.</summary>
    internal static Dictionary<(int g, int m), MeshBuilder> BuildArrays(IReadOnlyList<Piece> pieces, HashSet<int> groups, Dictionary<(int g, int m), (ulong sig, ulong pruef, int zahl)> vorher)
    {
        var res = new Dictionary<(int g, int m), MeshBuilder>();
        var white = new Color(1, 1, 1);
        LochNetzeVorrechnen(pieces, groups);
        Dictionary<(int g, int m), ulong> sigs = null; HashSet<(int g, int m)> gleich = null;
        if (vorher != null)
        {
            sigs = Signaturen(pieces, groups);
            gleich = new HashSet<(int g, int m)>();
            foreach (var (k, sg) in sigs) if (k.m != OccluderKey && vorher.TryGetValue(k, out var v) && v.sig == sg) gleich.Add(k);
        }
        // Größe je Schlüssel vorab (Lochnetze aus dem Zwischenspeicher, sonst grob je Teil): große Netze wachsen nicht in Verdopplungen
        var groesse = new Dictionary<(int g, int m), int>();
        {
            var ks = new List<(int g, int m)>(4);
            foreach (var p in pieces)
            {
                if (!p.Alive || (groups != null && !groups.Contains(p.Group))) continue;
                ks.Clear(); SchluesselVon(p, ks);
                var lc = p.LochCache;
                bool cacheGut = lc != null && ReferenceEquals(lc.Loecher, p.Loecher) && p.Loecher != null;
                for (int i = 0; i < ks.Count; i++)
                {
                    int n = cacheGut ? (i == 0 ? lc.V.Length : i == 1 ? lc.FV?.Length ?? lc.V.Length : 36) : 36;
                    groesse.TryGetValue(ks[i], out var a); groesse[ks[i]] = a + n;
                }
            }
        }
        AussenFlaechen aussen = null;   // Stufe 6: außen/innen je Fläche (CUSTOM0.r), erst bei der ersten Hausfläche aufgebaut
        var kk = gleich != null && gleich.Count > 0 ? new List<(int g, int m)>(4) : null;
        foreach (var p in pieces)
        {
            if (!p.Alive || (groups != null && !groups.Contains(p.Group))) continue;
            if (kk != null) { kk.Clear(); SchluesselVon(p, kk); bool alle = true; foreach (var k in kk) if (!gleich.Contains(k)) { alle = false; break; } if (alle) continue; }
            // Lochblöcke (Wandbruch) in eigene Netze je 8-m-Zelle: nah fein, ab LochLod gröber (LOD je Zelle über Sichtweite)
            bool loch = p.Loecher != null && !p.Detail && (p.Kind == PieceKind.Shaped ? Blocks.CraterOk(p.ShapeId) : p.Kind == PieceKind.Box && p.Mat != Mat.Glass);
            var key = loch ? (p.Group, LochKey(p, false)) : (p.Group, MatKey(p) + (p.Detail ? (p.Innen ? DetailInnenKey : DetailKey) : 0));
            if (!res.TryGetValue(key, out var b)) res[key] = b = NeuerBaukasten(key, vorher, groesse);
            MeshBuilder fern = null; int fstart = 0;
            if (loch)
            {
                var fk = (p.Group, LochKey(p, true));
                if (!res.TryGetValue(fk, out fern)) res[fk] = fern = NeuerBaukasten(fk, vorher, groesse);
                fstart = fern.Count;
            }
            int start = b.Count;
            if (p.Kind == PieceKind.Gable) GableMesh(b, p, white);
            else if (p.Kind == PieceKind.Shaped)
            {
                int stg = DamageStage(p);
                int before = b.Count;
                int tf = Blocks.All[p.ShapeId].TrimFrom;
                if (tf > 0 && stg == 0 && p.Block >= 0 && p.Block != (int)Blocks.TrimMat)
                {
                    // Beiteile (Rinne, Fallrohr) im festen Baustoff Blech, der Rest im Blockbaustoff; angeschlagen bricht die Form als Ganzes im Blockbaustoff
                    Blocks.Mesh(b, p.ShapeId, p.CellOrigin, p.Rot4, StageColor(0), 0, tf);
                    var tkey = (p.Group, 100 + (int)Blocks.TrimMat + (p.Detail ? (p.Innen ? DetailInnenKey : DetailKey) : 0));
                    if (!res.TryGetValue(tkey, out var tb)) res[tkey] = tb = new MeshBuilder();
                    int tstart = tb.Count;
                    Blocks.Mesh(tb, p.ShapeId, p.CellOrigin, p.Rot4, StageColor(0), tf);
                    if (fern != null) LochFernFertig(b, start, fern, fstart, p, pieces, ref aussen);
                    if (p.Haus != 0) { if (AussenFlaechen.Aktiv) { aussen ??= new AussenFlaechen(pieces); aussen.Markiere(b, start, p.Haus); aussen.Markiere(tb, tstart, p.Haus); } else { b.Custom0(start, 0, p.Haus, 0, 0); tb.Custom0(tstart, 0, p.Haus, 0, 0); } }
                    continue;
                }
                Blocks.Mesh(b, p.ShapeId, p.CellOrigin, p.Rot4, StageColor(stg));
                if (p.Loecher != null && Blocks.CraterOk(p.ShapeId)) LochNetz(b, before, p, Fracture.ForShape(p.ShapeId, p.CellOrigin, p.Rot4), pieces, StageColor(stg), fern);
                else if (stg > 0) BlockBreak.Damaged(b, before, p.ShapeId, p.CellOrigin, p.Rot4, p.C, stg, p.Id, StageColor(stg), p.Block >= 0 ? Fracture.BreakOf((BMat)p.Block) : Fracture.BreakOf(p.Mat), HeldSides(p, pieces));   // Krater, dünne oder sehr feine Formen brechen stückweise ab (≤ 8.000 Dreiecke)
            }
            else
            {
                // angeschlagene Teile stufenweise dunkler, Stufe in COLOR.a für den Schadens-Shader
                int stg = p.Kind == PieceKind.Rubble || p.Indestructible ? 0 : DamageStage(p);
                var col = p.Kind == PieceKind.Rubble ? new Color(0.8f, 0.78f, 0.74f) : StageColor(stg);
                int before = b.Count;
                b.Box(p.C, p.S, col, p.Rot);
                float minDim = MathF.Min(p.S.X, MathF.Min(p.S.Y, p.S.Z)), maxDim = MathF.Max(p.S.X, MathF.Max(p.S.Y, p.S.Z));
                // Glas (Fensterscheibe) bekommt kein Bruchnetz: kein Betonkrater, die Scheibe ist beim Zerstören weg (Code-QS P2)
                if (p.Loecher != null && p.Kind == PieceKind.Box && p.Mat != Mat.Glass) LochNetz(b, before, p, Fracture.ForBox(p.C, p.S, p.Rot), pieces, col, fern);
                else if (stg > 0 && maxDim <= 3.2f && p.Mat != Mat.Glass)
                {
                    var fb = Fracture.ForBox(p.C, p.S, p.Rot);
                    fb.Held = HeldSides(p, pieces);
                    Fracture.Replace(b, before, fb, p.C, stg, p.Id, col, p.Block >= 0 ? Fracture.BreakOf((BMat)p.Block) : Fracture.BreakOf(p.Mat));
                }
                if (p.Kind == PieceKind.Box && !p.Detail && stg < 3 && IsOccluder(p.S))
                {
                    if (!res.TryGetValue((p.Group, OccluderKey), out var ob)) res[(p.Group, OccluderKey)] = ob = new MeshBuilder();
                    ob.Box(p.C, OccluderSize(p.S), col, p.Rot);
                }
            }
            if (fern != null) LochFernFertig(b, start, fern, fstart, p, pieces, ref aussen);
            if (p.Haus != 0) { if (AussenFlaechen.Aktiv) { aussen ??= new AussenFlaechen(pieces); aussen.Markiere(b, start, p.Haus); } else b.Custom0(start, 0, p.Haus, 0, 0); }
        }
        if (vorher != null)
        {
            // Baukästen, die ein Teil mit teils geänderten Schlüsseln doch für einen unveränderten angelegt hat, gehen zurück in den Vorrat
            // (Runde 5: vorher ~240 je Messlauf verloren, jeder Neubau holte neue große Listen)
            foreach (var k in gleich) { var v = vorher[k]; if (res.TryGetValue(k, out var weg)) weg.Verwerfen(); res[k] = MeshBuilder.Unveraendert(v.pruef, v.zahl); }
            // Tabelle der gebauten Gruppen erneuern (Prüfsumme der neu gebauten Netze; Vorbereiten läuft ohnehin im Hintergrund)
            foreach (var k in vorher.Keys.Where(k => groups == null || groups.Contains(k.g)).ToList()) vorher.Remove(k);
            foreach (var (k, b) in res)
            {
                if (k.m == OccluderKey || b.Count == 0 || !sigs.TryGetValue(k, out var sg)) continue;
                b.Vorbereiten();
                vorher[k] = (sg, b.Pruefsumme, b.Count);
            }
        }
        return res;
    }

    /// <summary>Baukasten mit der Größe vom letzten Bau dieses Schlüssels (+1/8): große Netze wachsen nicht in Verdopplungen.</summary>
    private static MeshBuilder NeuerBaukasten((int g, int m) k, Dictionary<(int g, int m), (ulong sig, ulong pruef, int zahl)> vorher, Dictionary<(int g, int m), int> groesse)
    {
        int n = groesse.TryGetValue(k, out var gs) ? gs : 0;
        if (vorher != null && vorher.TryGetValue(k, out var v)) n = Math.Max(n, v.zahl + v.zahl / 8);
        return MeshBuilder.AusVorrat(n);
    }

    /// <summary>Alle Schlüssel, in die ein Teil schreibt (Hauptnetz, Fern-Netz, Beiteile, Verdecker) – gleiche Regeln wie BuildArrays.</summary>
    private static void SchluesselVon(Piece p, List<(int g, int m)> kk)
    {
        bool loch = p.Loecher != null && !p.Detail && (p.Kind == PieceKind.Shaped ? Blocks.CraterOk(p.ShapeId) : p.Kind == PieceKind.Box && p.Mat != Mat.Glass);
        kk.Add(loch ? (p.Group, LochKey(p, false)) : (p.Group, MatKey(p) + (p.Detail ? (p.Innen ? DetailInnenKey : DetailKey) : 0)));
        if (loch) kk.Add((p.Group, LochKey(p, true)));
        if (p.Kind == PieceKind.Shaped)
        {
            int tf = Blocks.All[p.ShapeId].TrimFrom;
            if (tf > 0 && DamageStage(p) == 0 && p.Block >= 0 && p.Block != (int)Blocks.TrimMat) kk.Add((p.Group, 100 + (int)Blocks.TrimMat + (p.Detail ? (p.Innen ? DetailInnenKey : DetailKey) : 0)));
        }
        else if (p.Kind != PieceKind.Gable)
        {
            int stg = p.Kind == PieceKind.Rubble || p.Indestructible ? 0 : DamageStage(p);
            if (p.Kind == PieceKind.Box && !p.Detail && stg < 3 && IsOccluder(p.S)) kk.Add((p.Group, OccluderKey));
        }
    }

    /// <summary>Signatur je Schlüssel: Zustand aller Teile, die hineinschreiben, plus die Menge stehender Teile des ganzen Baus
    /// (Halt- und Außen/Innen-Erkennung hängen an den Nachbarn). Bezüge (Löcher, Lochnetz-Speicher) zählen mit ihrer Identität.</summary>
    private static Dictionary<(int g, int m), ulong> Signaturen(IReadOnlyList<Piece> pieces, HashSet<int> groups)
    {
        ulong lebend = 1469598103934665603UL;
        foreach (var p in pieces) lebend = (lebend ^ (ulong)(p.Alive ? p.Id * 2 + 1 : p.Id * 2)) * 1099511628211UL;
        lebend ^= AussenFlaechen.Aktiv ? 0x9E3779B97F4A7C15UL : 0;
        var sigs = new Dictionary<(int g, int m), ulong>();
        var kk = new List<(int g, int m)>(4);
        foreach (var p in pieces)
        {
            if (!p.Alive || (groups != null && !groups.Contains(p.Group))) continue;
            ulong h = (ulong)p.Id;
            void M(ulong x) => h = (h ^ x) * 1099511628211UL;
            M((ulong)p.Kind); M((ulong)p.Mat); M((ulong)(byte)p.Block); M(p.ShapeId); M(p.Rot4); M(p.Haus); M((ulong)DamageStage(p));
            M(BitConverter.SingleToUInt32Bits(p.Hp)); M(BitConverter.SingleToUInt32Bits(p.MaxHp));
            M(BitConverter.SingleToUInt32Bits(p.C.X)); M(BitConverter.SingleToUInt32Bits(p.C.Y)); M(BitConverter.SingleToUInt32Bits(p.C.Z));
            M(BitConverter.SingleToUInt32Bits(p.S.X)); M(BitConverter.SingleToUInt32Bits(p.S.Y)); M(BitConverter.SingleToUInt32Bits(p.S.Z));
            M(BitConverter.SingleToUInt32Bits(p.Yaw)); M(BitConverter.SingleToUInt32Bits(p.Pitch)); M(BitConverter.SingleToUInt32Bits(p.Rise));
            M((p.RidgeX ? 1UL : 0) | (p.Detail ? 2UL : 0) | (p.Innen ? 4UL : 0) | (p.Indestructible ? 8UL : 0));
            M((ulong)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p.Loecher) << 1 | (p.Loecher != null ? 1UL : 0));
            M((ulong)(p.Loecher?.Count ?? 0));
            M((ulong)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p.LochCache));
            kk.Clear(); SchluesselVon(p, kk);
            foreach (var k in kk) { sigs.TryGetValue(k, out var a); sigs[k] = (a ^ h) * 1099511628211UL + 0x2545F4914F6CDD1DUL; }
        }
        foreach (var k in sigs.Keys.ToList()) sigs[k] = (sigs[k] ^ lebend) * 1099511628211UL;
        return sigs;
    }

    /// <summary>Mehrkern C (Lord 17.12.): Lochnetze aller Lochblöcke vorab parallel rechnen; jedes landet im Zwischenspeicher seines Teils
    /// (Piece.LochCache), der Hauptdurchlauf unten übernimmt es dann in fester Reihenfolge – Ergebnis bit-gleich zum Einzelkern-Weg.
    /// Je Teil schreibt nur ein Faden; gelesen werden Teile und Löcher (unveränderlich im Schnappschuss).</summary>
    public static bool LochParallel = true;
    [ThreadStatic] private static MeshBuilder _wbNah, _wbFern;
    private static void LochNetzeVorrechnen(IReadOnlyList<Piece> pieces, HashSet<int> groups)
    {
        if (!LochParallel || System.Environment.ProcessorCount < 2) return;
        var liste = new List<Piece>();
        foreach (var p in pieces)
        {
            if (!p.Alive || p.Loecher == null || p.Detail || (groups != null && !groups.Contains(p.Group))) continue;
            if (p.LochCache != null && ReferenceEquals(p.LochCache.Loecher, p.Loecher)) continue;   // Nachbarn können sich geändert haben: dann rechnet der Hauptdurchlauf, selten
            if (p.Kind == PieceKind.Shaped)
            {
                if (!Blocks.CraterOk(p.ShapeId)) continue;
                int tf = Blocks.All[p.ShapeId].TrimFrom;   // Formen mit Beiteilen ohne Schaden: der Hauptdurchlauf baut dort kein Lochnetz
                if (tf > 0 && DamageStage(p) == 0 && p.Block >= 0 && p.Block != (int)Blocks.TrimMat) continue;
                liste.Add(p);
            }
            else if (p.Kind == PieceKind.Box && p.Mat != Mat.Glass) liste.Add(p);
        }
        if (liste.Count < 2) return;
        var opt = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount - 1) };
        System.Threading.Tasks.Parallel.ForEach(liste, opt, p =>
        {
            var b = _wbNah ??= new MeshBuilder(); var fern = _wbFern ??= new MeshBuilder();   // Werkbank je Faden, nur der Zwischenspeicher bleibt
            b.Leeren(); fern.Leeren();
            if (p.Kind == PieceKind.Shaped)
            {
                int stg = DamageStage(p);
                Blocks.Mesh(b, p.ShapeId, p.CellOrigin, p.Rot4, StageColor(stg));
                LochNetz(b, 0, p, Fracture.ForShape(p.ShapeId, p.CellOrigin, p.Rot4), pieces, StageColor(stg), fern);
            }
            else
            {
                int stg = p.Kind == PieceKind.Rubble || p.Indestructible ? 0 : DamageStage(p);
                var col = p.Kind == PieceKind.Rubble ? new Color(0.8f, 0.78f, 0.74f) : StageColor(stg);
                b.Box(p.C, p.S, col, p.Rot);
                LochNetz(b, 0, p, Fracture.ForBox(p.C, p.S, p.Rot), pieces, col, fern);
            }
        });
    }

    /// <summary>Fern-Netz eines Lochblocks abschließen: ohne eigenes (kein Lochnetz entstanden) das nahe übernehmen; Hauskennung wie nah.</summary>
    private static void LochFernFertig(MeshBuilder b, int start, MeshBuilder fern, int fstart, Piece p, IReadOnlyList<Piece> pieces, ref AussenFlaechen aussen)
    {
        if (fern.Count == fstart) Kopiere(b, start, fern);
        if (p.Haus != 0) { if (AussenFlaechen.Aktiv) { aussen ??= new AussenFlaechen(pieces); aussen.Markiere(fern, fstart, p.Haus); } else fern.Custom0(fstart, 0, p.Haus, 0, 0); }
    }

    // ------------------------------------------------------------------ Lochblock-LOD
    /// <summary>Ab dieser Entfernung (Zellmitte) zeigt ein Lochblock sein gröberes Netz.</summary>
    public const float LochLod = 25f;
    /// <summary>Umschaltweite zur Laufzeit (Vorschau/Einstellungen; Standard LochLod).</summary>
    public static float LochLodWeite = LochLod;
    private const int LochKeyNah = 100_000, LochKeyFern = 1_000_000, LochZelle = 8;
    /// <summary>Schlüssel: Basis + Zelle (8 m in der 96-m-Gruppe) · 1000 + Baustoff; MatFor(key % 1000) bleibt der Baustoff.</summary>
    private static int LochKey(Piece p, bool fernNetz)
    {
        int n = (int)(GroupSize / LochZelle);
        int cx = Math.Clamp((int)MathF.Floor((p.C.X - MathF.Floor(p.C.X / GroupSize) * GroupSize) / LochZelle), 0, n - 1);
        int cz = Math.Clamp((int)MathF.Floor((p.C.Z - MathF.Floor(p.C.Z / GroupSize) * GroupSize) / LochZelle), 0, n - 1);
        return (fernNetz ? LochKeyFern : LochKeyNah) + (cx * n + cz) * 1000 + MatKey(p);
    }
    private static bool IstLochKey(int m) => m >= LochKeyNah;
    private static bool IstLochFern(int m) => m >= LochKeyFern;

    // ------------------------------------------------------------------ Verdeckungs-Culling (Optik T9)
    // Große feste Kästen (Wände, Decken, Böden, Bunkerwände) werden je Gruppe zu einem ArrayOccluder3D zusammengefasst.
    // Godot rastert sie auf der CPU und blendet alles aus, was dahinter liegt (Möbel, Zombies, Gras, Bäume, andere Häuser).
    // Leicht eingezogen, damit ein Teil sich nicht selbst verdeckt; Fensteröffnungen bleiben offen, weil sie eigene Teile sind.
    // Stark beschädigte Teile (Stufe 3–4, Abplatzer und Durchblicke) und Trümmer verdecken nicht.
    private const int OccluderKey = -1;
    // Möbel und andere Innenausstattung: eigenes Netz (Schlüssel + 1000) mit Sichtweite DetailEnd; von außen ab da nicht mehr erkennbar.
    private const int DetailKey = 1000;
    public const float DetailEnd = 90f;
    // Innenleben (Leistungsprüfer 8.12.: Großbau nah ≤ 60 Draw Calls, ab 40 m Innenleben aus); Kleinteile werfen keinen Sonnenschatten,
    // außer die Schattenstufe des TA schaltet sie zu (DetailSchatten).
    private const int DetailInnenKey = 2000;
    public const float DetailInnenEnd = 40f;
    public static bool DetailSchatten;
    private static bool IsOccluder(Vector3 s)
    {
        float a = s.X, b = s.Y, c = s.Z;
        if (a < b) (a, b) = (b, a);
        if (b < c) (b, c) = (c, b);
        if (a < b) (a, b) = (b, a);
        return a >= 1.6f && b >= 0.8f;   // größte Seite ≥ 1,6 m, zweitgrößte ≥ 0,8 m (Pfeiler zwischen Fenstern)
    }
    private static Vector3 OccluderSize(Vector3 s)
    {
        static float In(float d) => MathF.Max(d - MathF.Min(0.12f, d * 0.3f), 0.02f);
        return new Vector3(In(s.X), In(s.Y), In(s.Z));
    }
    private readonly Dictionary<int, OccluderInstance3D> _groupOccluders = new();

    private void UploadOccluder(int g, MeshBuilder b)
    {
        if (!_groupOccluders.TryGetValue(g, out var oi))
        {
            oi = new OccluderInstance3D { Occluder = new ArrayOccluder3D() };
            Root.AddChild(oi);
            _groupOccluders[g] = oi;
        }
        var idx = new int[b.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        ((ArrayOccluder3D)oi.Occluder).SetArrays(b.V.ToArray(), idx);
        oi.Visible = true;
    }

    private void Upload(Dictionary<(int g, int m), MeshBuilder> mb, HashSet<int> groups)
    {
        var neu = new Dictionary<(int g, int m), ArrayMesh>();
        foreach (var (key, b) in mb)
        {
            if (b.Count == 0 || key.m == OccluderKey) continue;
            var m = NetzFuer(key, b);
            if (m != null) neu[key] = m;
        }
        Tauschen(mb, groups, neu);
    }

    /// <summary>Neues Netz für einen Schlüssel, oder null, wenn das hochgeladene dieselbe Prüfsumme hat (Mehrkern A).</summary>
    private ArrayMesh NetzFuer((int g, int m) key, MeshBuilder b)
    {
        b.Vorbereiten();
        if (_groupMeshes.TryGetValue(key, out var mi) && mi.Mesh != null && _groupPruef.TryGetValue(key, out var alt) && alt == b.Pruefsumme) { UploadGespart++; return null; }
        if (b.NurSumme)
        {
            // Platzhalter passt nicht zum hochgeladenen Netz (sollte nicht vorkommen): altes Netz behalten, Gruppe voll neu bauen
            GD.PushWarning($"Structure {Name}: Netz {key} unverändert gemeldet, aber nicht hochgeladen – Gruppe wird neu gebaut");
            _vorherUngueltig = true; _dirty.Add(key.g);
            return null;
        }
        UploadNetze++;
        return b.Commit(MatFor(IstLochKey(key.m) ? key.m % 1000 : key.m % DetailKey));
    }

    /// <summary>Fertige Netze einer oder mehrerer Gruppen in einem Bild einsetzen (kein Bild mit halb altem, halb neuem Stand).</summary>
    private void Tauschen(Dictionary<(int g, int m), MeshBuilder> mb, HashSet<int> groups, Dictionary<(int g, int m), ArrayMesh> neu)
    {
        // Gruppen ohne neue Daten ausblenden
        foreach (var (key, mi) in _groupMeshes)
            if ((groups == null || groups.Contains(key.g)) && (!mb.TryGetValue(key, out var bb) || bb.Count == 0)) mi.Visible = false;
        foreach (var (g, oi) in _groupOccluders)
            if ((groups == null || groups.Contains(g)) && !mb.ContainsKey((g, OccluderKey))) oi.Visible = false;
        foreach (var (key, b) in mb)
        {
            if (b.Count == 0) continue;
            if (key.m == OccluderKey) { UploadOccluder(key.g, b); continue; }
            if (!_groupMeshes.TryGetValue(key, out var mi))
            {
                bool detail = key.m >= DetailKey && !IstLochKey(key.m);
                mi = new MeshInstance3D
                {
                    CastShadow = CastShadow && (!detail || DetailSchatten) ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = detail ? MathF.Min(VisibilityEnd > 0 ? VisibilityEnd : float.MaxValue, key.m >= DetailInnenKey ? DetailInnenEnd : DetailEnd) : VisibilityEnd,
                    VisibilityRangeEndMargin = detail ? 6f : 0f,
                };
                if (IstLochKey(key.m))
                {
                    // Lochblock-LOD: nah bis LochLod, fern ab LochLod; 2 m Rand gegen Flackern an der Grenze
                    if (IstLochFern(key.m)) { mi.VisibilityRangeBegin = LochLodWeite; mi.VisibilityRangeBeginMargin = 2f; }
                    else { mi.VisibilityRangeEnd = VisibilityEnd > 0 ? MathF.Min(VisibilityEnd, LochLodWeite) : LochLodWeite; mi.VisibilityRangeEndMargin = 2f; }
                }
                Root.AddChild(mi);
                _groupMeshes[key] = mi;
            }
            if (neu.TryGetValue(key, out var m)) { mi.Mesh = m; _groupPruef[key] = b.Pruefsumme; }
            mi.Visible = true;
        }
    }

    private Task<Dictionary<(int g, int m), MeshBuilder>> _task;
    /// <summary>Zähler für Tests/Messung: hochgeladene und wegen gleicher Prüfsumme übersprungene Netze.</summary>
    internal static int UploadNetze, UploadGespart;
    /// <summary>Upload-Budget je Bild (Mehrkern B): ganze Gruppen, bis die Zeit um ist; mindestens eine Gruppe je Aufruf.</summary>
    public static double UploadBudgetMs = 2.0;
    private Queue<(int g, Dictionary<(int g, int m), MeshBuilder> mb)> _upload;
    // Gruppe im Upload: ihre Netze werden einzeln über mehrere Bilder gebaut und erst zusammen eingesetzt
    private (int g, Dictionary<(int g, int m), MeshBuilder> mb)? _uploadGruppe;
    private List<(int g, int m)> _uploadOffen;
    private Dictionary<(int g, int m), ArrayMesh> _uploadNeu;

    private static Dictionary<(int g, int m), MeshBuilder> Vorbereitet(Dictionary<(int g, int m), MeshBuilder> r)
    {
        foreach (var (k, b) in r) if (b.Count > 0) { b.Vorbereiten(); if (k.m != OccluderKey) b.Abgeben(); }
        return r;
    }

    /// <summary>Jedes Bild aufrufen: übernimmt einen fertigen Neuaufbau Netz für Netz über mehrere Bilder (Budget UploadBudgetMs, mindestens
    /// ein Netz je Aufruf); eine Gruppe wird erst eingesetzt, wenn alle ihre Netze fertig sind. true = es wurde hochgeladen.</summary>
    public bool Poll()
    {
        if (_bruchTask != null) PollBruch();
        // Lochkollisionen über mehrere Bilder (Runde 7, PC 4fe6e2ad: alle Lochformen eines Neuaufbaus in einem Bild = bis 23 ms Cloud)
        bool kollision = _kollisionOffen && _upload == null;
        if (kollision) { _kollisionOffen = LochKollision(KollisionBudgetMs); KollisionSchritte++; }
        if (_upload == null)
        {
            if (_task == null || !_task.IsCompleted) return kollision;   // Kollisionsschritt zählt als Arbeit dieses Bilds
            var res = _task.Result;
            var groups = _building;
            _task = null; _building = null;
            var je = new SortedDictionary<int, Dictionary<(int g, int m), MeshBuilder>>();
            foreach (var g in groups) je[g] = new();
            foreach (var (k, b) in res) { if (!je.TryGetValue(k.g, out var d)) je[k.g] = d = new(); d[k] = b; }
            _upload = new Queue<(int, Dictionary<(int g, int m), MeshBuilder>)>();
            foreach (var (g, d) in je) _upload.Enqueue((g, d));
        }
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        bool erstes = true;
        while (erstes || System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds < UploadBudgetMs)
        {
            if (_uploadGruppe == null)
            {
                if (_upload.Count == 0) break;
                var gr = _upload.Dequeue();
                _uploadGruppe = gr; _uploadNeu = new();
                _uploadOffen = gr.mb.Where(kv => kv.Value.Count > 0 && kv.Key.m != OccluderKey).Select(kv => kv.Key).OrderBy(k => k.m).ToList();
            }
            if (_uploadOffen.Count > 0)
            {
                var key = _uploadOffen[^1]; _uploadOffen.RemoveAt(_uploadOffen.Count - 1);
                var b = _uploadGruppe.Value.mb[key];
                bool gleich = b.Pruefsumme != 0 && _groupMeshes.TryGetValue(key, out var mi) && mi.Mesh != null && _groupPruef.TryGetValue(key, out var alt) && alt == b.Pruefsumme;
                var m = NetzFuer(key, b);
                if (m != null) _uploadNeu[key] = m;
                if (gleich) continue;   // übersprungen kostet nichts, zählt nicht als Arbeit
                erstes = false;
                continue;
            }
            var (g, d) = _uploadGruppe.Value;
            Tauschen(d, new HashSet<int> { g }, _uploadNeu);
            _uploadGruppe = null; _uploadNeu = null; _uploadOffen = null;
            erstes = false;
        }
        if (_upload.Count > 0 || _uploadGruppe != null) return true;
        _upload = null;
        _kollisionOffen = LochKollision(KollisionBudgetMs);
        if (_dirty.Count > 0 && _task == null) StartRebuild();   // ein Neuaufbau darf schon während des Uploads laufen
        return true;
    }

    public bool Busy => _task != null || _upload != null || _uploadGruppe != null || _dirty.Count > 0 || _kollisionOffen || BruchBeschaeftigt;
    /// <summary>Lochkollisionen noch nicht alle gebaut (Rest im nächsten Bild).</summary>
    private bool _kollisionOffen;
    /// <summary>Budget je Bild für neue Lochkollisionen (Jolt baut die Netzform beim Setzen); mindestens ein Teil je Bild.</summary>
    public static double KollisionBudgetMs = 0.5;
    /// <summary>Zähler für Tests: Bilder mit einem nachgeholten Kollisionsschritt.</summary>
    internal int KollisionSchritte;

    public void RequestRebuild(int group = -1)
    {
        if (!_built) return;
        if (group < 0) foreach (var g in _groupOf.Values) _dirty.Add(g); else _dirty.Add(group);
        if (_task == null) StartRebuild();
    }

    private void StartRebuild()
    {
        _building = new HashSet<int>(_dirty);
        _dirty.Clear();
        var snap = Pieces.ToArray();
        var groups = _building;
        if (_vorherUngueltig) { _vorher.Clear(); _vorherUngueltig = false; }   // hier läuft kein Task, die Tabelle ist frei
        var vorher = NetzWiederverwenden ? _vorher : null;   // nur ein Neuaufbau-Task zur Zeit: die Tabelle gehört ihm, bis Poll das Ergebnis übernimmt
        _task = Task.Run(() => Vorbereitet(BuildArrays(snap, groups, vorher)));
    }

    /// <summary>Signatur, Prüfsumme und Größe je Netzschlüssel vom letzten Neuaufbau (Wiederverwendung unveränderter Netze).</summary>
    private readonly Dictionary<(int g, int m), (ulong sig, ulong pruef, int zahl)> _vorher = new();
    private bool _vorherUngueltig;
    /// <summary>Aus für Vergleichsmessung/Test: jeder Neuaufbau baut alle Netze der Gruppe.</summary>
    public static bool NetzWiederverwenden = System.Environment.GetEnvironmentVariable("LS_NETZ_VOLL") != "1";

    /// <summary>Sofort neu aufbauen (Laden eines Spielstands).</summary>
    public void RebuildNow()
    {
        _task?.Wait(); _task = null; _building = null; _dirty.Clear();
        _upload = null; _uploadGruppe = null; _uploadNeu = null; _uploadOffen = null;
        _vorher.Clear();
        if (_built) { Upload(BuildArrays(Pieces, null, NetzWiederverwenden ? _vorher : null), null); LochKollision(); }
    }

    // ------------------------------------------------------------------ Schaden und Statik

    public readonly struct DamageResult
    {
        public readonly bool Hit, Destroyed; public readonly int Collapsed; public readonly int NewStage; public readonly float Fraction; public readonly bool Indestructible;
        public DamageResult(bool hit, bool destroyed, int collapsed, float fraction, bool ind, int newStage = 0) { Hit = hit; Destroyed = destroyed; Collapsed = collapsed; Fraction = fraction; Indestructible = ind; NewStage = newStage; }
    }

    // ------------------------------------------------------------------ Zerstörungsstufen (Lord 6.12. 13:30)

    /// <summary>Sichtbare Schadensstufen: 0 heil, 1 ab 75 %, 2 ab 50 %, 3 ab 25 %, 4 ab 10 % Zustand.</summary>
    public const int Stages = 4;
    public static readonly float[] StageAt = { 0.75f, 0.5f, 0.25f, 0.1f };
    public static int DamageStage(Piece p)
    {
        if (p.MaxHp <= 0 || p.Indestructible) return 0;
        float f = Math.Clamp(p.Hp / p.MaxHp, 0, 1);
        int s = 0;
        foreach (float t in StageAt) if (f <= t) s++;
        return s;
    }
    private static readonly float[] StageShade = { 1f, 0.96f, 0.92f, 0.87f, 0.82f };   // Optik: Schaden zeigt der Shader, hier nur leichte Verschmutzung (QS A31: Stufe 4 war fast schwarz)
    /// <summary>Helligkeit je Stufe in RGB, 1 - Stufe/4 in Alpha (1 = heil; Einhängepunkt für Risse und Abplatzer im Material, Technical Artist).</summary>
    public static Color StageColor(int stage) { float k = StageShade[Math.Clamp(stage, 0, Stages)]; return new Color(k, k, k, 1f - stage / (float)Stages); }

    /// <summary>
    /// Formblock sichtbar ramponieren: Dreiecke zweimal unterteilen, Eckpunkte nach Lage verrauschen und zur Mitte drücken,
    /// Flächennormalen neu. Gleiche Lage ergibt gleiche Verschiebung, das Netz bleibt geschlossen. Kollision bleibt die Form.
    /// </summary>
    public DamageResult Damage(int id, float dmg)
    {
        if (id < 0 || id >= Pieces.Count) return default;
        var p = Pieces[id];
        if (!p.Alive) return default;
        if (p.Indestructible || p.Kind == PieceKind.Rubble) return new DamageResult(true, false, 0, 1, true);
        // kein pauschaler Holz-Aufschlag mehr (früher ×1,3): Werkstoff-Abzüge je Werkzeug kommen aus dem Vorbild (Harvest.VorbildMod), Lord 8.12.
        int st0 = DamageStage(p);
        p.Hp -= dmg;
        if (p.Hp > 0)
        {
            int st1 = DamageStage(p);
            if (st1 != st0) Touch(id);   // nur beim Stufenwechsel neu aufbauen
            return new DamageResult(true, false, 0, p.Hp / p.MaxHp, false, st1 > st0 ? st1 : 0);
        }
        int n = Kill(id);
        return new DamageResult(true, true, n - 1, 0, false);
    }

    /// <summary>Entfernt ein Teil und alle Teile, die danach ohne ausreichende Träger sind. Gibt die Anzahl zurück.</summary>
    /// <summary>Teil zur Laufzeit hinzufügen (eigene Bauten): Kollision sofort, Netz im Hintergrund.</summary>
    public int AddLive(Piece p)
    {
        int id = Add(p);
        if (_built)
        {
            if (p.Collide) AttachShape(p);
            _dirty.Add(p.Group);
            if (_task == null) StartRebuild();
        }
        return id;
    }

    /// <summary>Kastenteil an Ort und Stelle umformen (Türblatt öffnen/schließen, M2-27h): gleiches Teil, gleicher Form-Eigner, keine neuen Einträge.</summary>
    public void Reshape(int id, Vector3 c, Vector3 s)
    {
        var p = Pieces[id];
        if (!p.Alive || p.Kind != PieceKind.Box) return;
        p.C = c; p.S = s;
        if (_built && p.ShapeOwner != Piece.NoShape && Body != null)
        {
            Body.ShapeOwnerClearShapes(p.ShapeOwner);
            Body.ShapeOwnerAddShape(p.ShapeOwner, SharedBox(s));
            Body.ShapeOwnerSetTransform(p.ShapeOwner, new Transform3D(p.Rot, c));
        }
        Touch(id);
    }

    /// <summary>Netz einer Gruppe neu aufbauen (z. B. nach Reparatur, damit die Abdunklung stimmt).</summary>
    public void Touch(int id) { if (_built && id >= 0 && id < Pieces.Count) { _dirty.Add(Pieces[id].Group); if (_task == null) StartRebuild(); } }

    public int Kill(int id) => Kill(id, true);

    public int Kill(int id, bool rubble)
    {
        var p = Pieces[id];
        if (!p.Alive) return 0;
        _dependents ??= BuildDependents();
        int count = 0;
        var hitGroups = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(id);
        while (queue.Count > 0)
        {
            var q = Pieces[queue.Dequeue()];
            if (!q.Alive) continue;
            q.Alive = false; q.Hp = 0; count++;
            hitGroups.Add(q.Group);
            if (q.Kind == PieceKind.Shaped && _built && _chunks.TryGetValue(ChunkKey(q), out var qc) && qc.Pieces.Remove(q.Id)) _chunkDirty.Add(ChunkKey(q));
            if (q.ShapeOwner != Piece.NoShape) { Body?.RemoveShapeOwner(q.ShapeOwner); _ownerPiece.Remove(q.ShapeOwner); q.ShapeOwner = Piece.NoShape; }
            if (q.LochKoerper != null) { q.LochKoerper.QueueFree(); q.LochKoerper = null; }
            if (rubble) AddRubble(q);
            OnKilled?.Invoke(q.Id);
            if (_built) Broken?.Invoke(this, q);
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
        if (_built)
        {
            FlushChunks();
            foreach (var g in hitGroups) _dirty.Add(g);
            if (_task == null) StartRebuild();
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
        float vol = q.Kind == PieceKind.Gable ? q.S.X * q.S.Z * 0.15f : q.Kind == PieceKind.Shaped ? Blocks.Volume(q.ShapeId) : q.S.X * q.S.Y * q.S.Z;
        if (vol < 0.08f) return;
        float fx = q.Kind == PieceKind.Gable ? q.S.X : q.S.X, fz = q.S.Z;
        float h = Math.Clamp(vol / MathF.Max(0.5f, fx * fz * 0.4f) * 0.25f, 0.2f, 0.7f);
        var size = new Vector3(MathF.Max(0.5f, fx * _rubbleRng.Range(0.45f, 0.7f)), h, MathF.Max(0.5f, fz * _rubbleRng.Range(0.45f, 0.7f)));
        var c = new Vector3(q.C.X + _rubbleRng.Range(-0.3f, 0.3f), q.FloorY + h / 2, q.C.Z + _rubbleRng.Range(-0.3f, 0.3f));
        bool wall = q.Kind == PieceKind.Box && q.S.Y > 1.2f && MathF.Min(q.S.X, q.S.Z) < 0.5f;
        if (wall) { h = MathF.Min(h, 0.25f); size.Y = h; c.Y = q.FloorY + h / 2; }
        var r = new Piece { Group = q.Group, Haus = q.Haus, Kind = PieceKind.Rubble, Mat = q.Mat == Mat.Roof ? Mat.Roof : Mat.Concrete, C = c, S = size, FloorY = q.FloorY, Indestructible = true, Collide = !wall && h > 0.3f };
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
