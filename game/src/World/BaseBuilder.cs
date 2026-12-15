using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>Blockform: 0–13 feste Namen, alle weiteren Werte sind Kennungen aus dem Blockkatalog (World.Blocks, BlockFamilies).</summary>
public enum BShape : ushort { Block, Platte, Wand, Halbblock, Treppe, Schraege, Fenster, Balken, Saeule, Gelaender, Tuerrahmen, Dachfirst, Kaminoeffnung, Schornstein }
public enum BMat : byte { Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton, Tapete, Vertaefelung, HolzGestrichen, Schindel }   // Tapete/Vertäfelung: Innenwände, HolzGestrichen (Stülpschalung)/Schindel (Bitumen): Außen (Musterhaus 8.12.), hinten angehängt (Spielstände)

/// <summary>Eigenes Bauteil (gespeichert): Rasterzelle 1 m, Form, Material, Drehung, Zustand.</summary>
public sealed class BuildRec
{
    public int X, Y, Z;
    public BShape Shape;
    public BMat Mat;
    public int Rot;              // Lage (Blocks.Rotate): Bit 0–1 Drehung, 2–4 Oberseite, 5 gespiegelt. Wand: 0 quer zu Z, 1 quer zu X
    /// <summary>Formschlüssel im Spielstand (Blocks.Keys): findet Katalogformen auch, wenn sich Kennungen verschieben.</summary>
    public string Key;
    /// <summary>Mit Formbausätzen gesetzt (Rückbau gibt Sätze zurück).</summary>
    public bool Kit;
    public float Hp;
    public bool Grounded;        // steht auf Gelände oder einem Gebäude der Welt
    public bool Alive = true;
    /// <summary>Öffnungsblock (BuildDoors-Schlüssel, M2-27h) oder null. X/Y/Z ist dann die Ankerzelle, belegt sind W × H Zellen.</summary>
    public string Door;
    public bool Open;
    /// <summary>Stalltür: offene Hälften als Bitmaske (Bit 0 Unterteil, Bit 1 Oberteil); Open = Halves != 0.</summary>
    public int Halves;
    /// <summary>Falle oder Geschützturm (strom.json-Kennung) in dieser Zelle, sonst null. Der Block trägt die Haltbarkeit des Geräts
    /// (Lord 15.12. 13:47: Fallen wie Blöcke, keine extra Behandlung; Master 10g): Zombies greifen ihn über den normalen Blockschaden an.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string Device;
}

/// <summary>
/// Bauen (Kapitel 04): Blöcke, Böden und Wände im 1-m-Raster aus Holz, Blech oder Beton. Statik: Teile auf dem Boden tragen,
/// Last geht senkrecht nach oben ohne Verlust weiter, seitlich kostet jede Zelle eine Spannweite (Holz 3, Blech 5, Beton 4).
/// Nach jeder Änderung wird neu bewertet; was zu weit von einer Stütze entfernt ist, stürzt ein (Trümmer bleiben).
/// Bauteile werden vorher an Stationen hergestellt (Kapitel 08). Rückbau gibt das Bauteil zurück (ab halbem Zustand),
/// Reparatur kostet ein Brett, ein Blech oder eine Betonmischung.
/// </summary>
public sealed class BaseBuilder
{
    public const float Cell = 1f;
    public readonly Structure St;
    private readonly WorldGen _w;
    public readonly List<BuildRec> Recs = new();
    private readonly Dictionary<(int, int, int), int> _cell = new();
    private readonly Dictionary<int, int> _piece = new();     // Rec → Piece
    private readonly Dictionary<int, int> _rec = new();       // Piece → Rec
    private readonly Dictionary<int, int> _box = new();       // Rec → Hindernis
    private readonly Dictionary<int, List<int>> _doorPieces = new();   // Öffnungsblock: alle Teile (Blätter, Griffe)
    private readonly Dictionary<int, List<int>> _doorBoxes = new();    // Öffnungsblock: Hindernisse je Blatt
    private readonly Dictionary<(int, int, int), int> _swing = new();   // Zellen vor der Wand, in die Flügel-/Schiebetore ragen (frei halten)
    private bool _dirty;
    public int LastCollapse;
    public int LastOverload = -1;

    public BaseBuilder(WorldGen w, int structId)
    {
        _w = w;
        St = new Structure(structId, "Eigene Bauten", 0xBA5E) { PlayerBuilt = true, VisibilityEnd = 400f };
        St.OnKilled = OnPieceKilled;
    }

    public static string ShapeName(BShape s) => Blocks.Names[(int)s];
    /// <summary>Baustoffe, die der Spieler wählen und herstellen kann. Tapete/Vertäfelung/HolzGestrichen/Schindel nutzt vorerst nur der Generator
    /// (Musterhaus), bis der Game Designer Rezepte nach Undead Legacy festlegt (Ober-QS 9.12.).</summary>
    public static readonly BMat[] PlayerMats = System.Enum.GetValues<BMat>().Where(m => m < BMat.Tapete).ToArray();
    public static bool PlayerMat(BMat m) => m < BMat.Tapete;
    public static string MatName(BMat m) => m switch { BMat.Holz => "Holz", BMat.Blech => "Blech", BMat.Ziegel => "Ziegel", BMat.Putz => "Putzmauerwerk", BMat.Tapete => "Tapezierte Wand", BMat.Vertaefelung => "Holzvertäfelung", BMat.HolzGestrichen => "Stülpschalung gestrichen", BMat.Schindel => "Bitumenschindeln", BMat.Stahl => "Stahl", BMat.Stahlbeton => "Stahlbeton", _ => "Beton" };
    public static int Span(BMat m) => m switch { BMat.Holz => 3, BMat.Blech => 5, BMat.Ziegel => 2, BMat.Putz or BMat.Tapete => 2, BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => 3, BMat.Stahl => 6, BMat.Stahlbeton => 5, _ => 4 };
    /// <summary>Haltbarkeit (Trefferpunkte) je Baustoff, abgeleitet aus dem Vorbild (Lord 8.12.: materials.xml *_shapes): Holz 500 (Mwood_shapes),
    /// Blech 1.000 (Mmetal_shapes), Ziegel 1.200 (Mbrick_shapes), Putz 500 (Mstone_shapes), Beton 5.000 (Mconcrete_shapes),
    /// Stahlbeton 5.000 (MrConcrete_shapes), Stahl 10.000 (Msteel_shapes). Musterhaus 8.12.: Tapete = Putz (Mstone), Vertäfelung/Stülpschalung/Schindel = Holz (Mwood).
    /// Wie im Vorbild gilt der Wert für jede Form des Baustoffs.</summary>
    public static float MatHp(BMat m) => m switch { BMat.Holz => 500f, BMat.Blech => 1000f, BMat.Ziegel => 1200f, BMat.Putz or BMat.Tapete => 500f, BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => 500f, BMat.Beton => 5000f, BMat.Stahlbeton => StahlbetonHp, BMat.Stahl => 10000f, _ => 500f };
    /// <summary>Stahlbeton härter als Beton (Lord 15.12. 22:19/22:30 „auch für Zombies“): Vorbild hat für beide 5.000 HP; die Bewehrung zählt ×1,5,
    /// zwischen Beton 5.000 und Stahl 10.000. Gilt für Abbauen, Zombieschläge und Wandbruch (WandBruch.Widerstand = MatHp / 1.200).</summary>
    public const float StahlbetonHp = 7500f;
    public static float MaxHp(BShape s, BMat m) => MatHp(m);
    /// <summary>Höchst-HP eines Teils: Fallen/Geschütze haben wie im Vorbild ihre eigene Block-Haltbarkeit (MaxDamage je Block, wie Türen),
    /// alle anderen die ihres Baustoffs. Der Schaden läuft für alle gleich über <see cref="Structure.Damage"/>.</summary>
    public static float RecMaxHp(BuildRec r) => r.Device != null ? LordSurvival.Power.PowerData.DeviceHp(r.Device) : MaxHp(r.Shape, r.Mat);
    /// <summary>Werte bis Spielstand-Format 3 (nur für die Umrechnung alter Stände).</summary>
    public static float OldMaxHp(BShape s, BMat m) => (m switch { BMat.Holz => 1f, BMat.Blech => 3f, BMat.Ziegel => 3.5f, BMat.Putz => 3.2f, BMat.Stahl => 8f, BMat.Stahlbeton => 7f, _ => 5f }) * ((int)s >= Blocks.Count ? 300f : s == BShape.Block ? 300f : Blocks.Share[(int)s] >= 0.75f ? 300f : 200f) * ((int)s < Blocks.Count && Blocks.Share[(int)s] <= 0.25f ? 0.6f : 1f);
    public static Mat PieceMat(BMat m) => m switch { BMat.Holz or BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => Mat.Wood, BMat.Blech or BMat.Stahl => Mat.Steel, BMat.Ziegel => Mat.Brick, BMat.Putz or BMat.Tapete => Mat.Plaster, _ => Mat.Concrete };
    public static string StationName(BMat m) => m switch { BMat.Holz or BMat.Ziegel or BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => "Werkbank", BMat.Blech or BMat.Stahl => "Schmiede", _ => "Betonmischer" };

    /// <summary>Bauteile werden vorher an Stationen hergestellt (Kapitel 08): Holz an der Werkbank, Blech an der Schmiede, Beton am Betonmischer.</summary>
    public static string ItemOf(BShape s, BMat m) => (int)s < Blocks.LegacyCount ? $"bau_{m.ToString().ToLowerInvariant()}_{Blocks.Keys[(int)s]}" : KitOf(m);
    /// <summary>Formbausatz je Material (M2-27b, wie im Vorbild): ein Satz = ¼ Würfel; die Form wird erst beim Setzen gewählt.</summary>
    // einmal gebildet: KitOf läuft in der Bauvorschau je Bild (P2-2, ohne Zuteilung)
    private static readonly string[] _kitIds = Enum.GetValues<BMat>().Select(m => $"bau_{m.ToString().ToLowerInvariant()}_satz").ToArray();
    public static string KitOf(BMat m) => (uint)m < (uint)_kitIds.Length ? _kitIds[(int)m] : $"bau_{m.ToString().ToLowerInvariant()}_satz";
    public static int KitUnits(BShape s) => Blocks.All[(int)s].Units;
    public static (string id, int n)[] Cost(BShape s, BMat m) => (int)s < Blocks.LegacyCount ? new[] { (ItemOf(s, m), 1) } : new[] { (KitOf(m), KitUnits(s)) };
    /// <summary>Kosten mit Bestand: alte Formen nehmen ihr eigenes Bauteil, sonst Formbausätze.</summary>
    public static (string id, int n)[] Cost(BShape s, BMat m, Inventory inv) => (int)s < Blocks.LegacyCount && inv.Count(ItemOf(s, m)) > 0 ? new[] { (ItemOf(s, m), 1) } : new[] { (KitOf(m), KitUnits(s)) };
    public static string RepairItem(BMat m) => m switch { BMat.Holz or BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => "brett", BMat.Blech or BMat.Stahl => "blech", BMat.Ziegel => "ziegel", BMat.Putz or BMat.Tapete => "lehm", _ => "betonmischung" };
    /// <summary>Geformte Blöcke (ab Halbblock) nutzen den Blockkatalog mit Kollision nach Form; Block, Boden, Wand bleiben Kästen.</summary>
    public static bool IsShaped(BShape s) => (int)s >= (int)BShape.Halbblock;
    /// <summary>Gekippte oder gespiegelte Platten und Wände laufen ebenfalls über den Katalog.</summary>
    public static bool IsShaped(BShape s, int rot) => IsShaped(s) || (rot & ~3) != 0;

    public static (Vector3 c, Vector3 s) Geometry(BuildRec r)
    {
        var c = new Vector3((r.X + 0.5f) * Cell, r.Y * Cell, (r.Z + 0.5f) * Cell);
        if ((r.Rot & ~3) != 0) return GeoShaped(r);
        return r.Shape switch
        {
            BShape.Block => (c + new Vector3(0, 0.5f, 0), new Vector3(1, 1, 1)),
            BShape.Platte => (c + new Vector3(0, 0.1f, 0), new Vector3(1, 0.2f, 1)),
            BShape.Wand => (c + new Vector3(0, 0.5f, 0), (r.Rot & 1) == 0 ? new Vector3(1, 1, 0.2f) : new Vector3(0.2f, 1, 1)),
            _ => GeoShaped(r),
        };
    }

    private static (Vector3 c, Vector3 s) GeoShaped(BuildRec r)
    {
        var (mn, mx) = Blocks.Bounds((int)r.Shape, new Vector3(r.X * Cell, r.Y * Cell, r.Z * Cell), r.Rot);
        return ((mn + mx) / 2, mx - mn);
    }

    public static (int x, int y, int z) CellOf(Vector3 p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell), (int)MathF.Floor(p.Z / Cell));
    public bool Occupied((int, int, int) c) => _cell.ContainsKey(c);
    /// <summary>Zelle wird von einem Tor gebraucht, das vor die Wand ragt (Flügel offen, Schiebetor).</summary>
    public bool Swing((int, int, int) c) => _swing.ContainsKey(c);
    public int RecOfPiece(int pieceId) => _rec.TryGetValue(pieceId, out int r) ? r : -1;
    public int PieceOfRec(int rec) => _piece.TryGetValue(rec, out int p) ? p : -1;
    private readonly Dictionary<int, int> _boxRec = new();    // Hindernis → Rec
    public int RecOfBox(int box) => _boxRec.TryGetValue(box, out int r) && Recs[r].Alive ? r : -1;
    public int Alive => Recs.Count(r => r.Alive);

    /// <summary>Spannweite je lebendem Teil (0 = steht auf dem Boden), int.MaxValue = ohne Halt.</summary>
    public Dictionary<int, int> Spans() => Solve(out _, out _);

    /// <summary>Trägt wie ein Sparren (schräg ohne Spannweitenverlust): alle Formen der Kategorie Dach.</summary>
    public static bool IsRafter(BuildRec r) => r.Shape is BShape.Schraege or BShape.Dachfirst || ((int)r.Shape < Blocks.Count && Blocks.All[(int)r.Shape].Cat == "Dach");

    /// <summary>Halt suchen (kürzester Weg zur Stütze); liefert auch den tragenden Nachbarn und die Reihenfolge (Stütze zuerst).</summary>
    private Dictionary<int, int> Solve(out Dictionary<int, int> parent, out List<int> order)
    {
        var dist = new Dictionary<int, int>();
        var par = new Dictionary<int, int>();
        var ord = new List<int>();
        var pq = new PriorityQueue<int, (int, int)>();
        for (int i = 0; i < Recs.Count; i++) if (Recs[i].Alive && Recs[i].Grounded) { dist[i] = 0; pq.Enqueue(i, (0, Recs[i].Y)); }
        while (pq.TryDequeue(out int i, out var pr))
        {
            if (dist[i] != pr.Item1 || ord.Contains(i)) continue;
            ord.Add(i);
            int d = pr.Item1;
            var r = Recs[i];
            if (r.Door != null) continue;   // Türen und Tore tragen nichts
            void Relax((int, int, int) c, int nd)
            {
                if (!_cell.TryGetValue(c, out int j) || !Recs[j].Alive) return;
                if (nd > Span(Recs[j].Mat)) return;
                if (dist.TryGetValue(j, out int old) && old <= nd) return;
                dist[j] = nd; par[j] = i; pq.Enqueue(j, (nd, Recs[j].Y));
            }
            Relax((r.X, r.Y + 1, r.Z), d);          // nach oben ohne Verlust
            // Sparren-Regel: Dachformen (Schrägen, First, Dachplatten, Giebelwände) tragen schräg von der Zelle darunter ohne Verlust
            foreach (var c in new[] { (r.X + 1, r.Y + 1, r.Z), (r.X - 1, r.Y + 1, r.Z), (r.X, r.Y + 1, r.Z + 1), (r.X, r.Y + 1, r.Z - 1) })
                if (_cell.TryGetValue(c, out int rj) && IsRafter(Recs[rj])) Relax(c, d);
            Relax((r.X + 1, r.Y, r.Z), d + 1);
            Relax((r.X - 1, r.Y, r.Z), d + 1);
            Relax((r.X, r.Y, r.Z + 1), d + 1);
            Relax((r.X, r.Y, r.Z - 1), d + 1);
        }
        parent = par; order = ord;
        return dist;
    }

    /// <summary>Gewicht eines Teils in Lasteinheiten (Kapitel 04: Masse und Last).</summary>
    public static float Mass(BShape s, BMat m) => (m switch { BMat.Holz => 1f, BMat.Blech => 1.5f, BMat.Ziegel => 2.4f, BMat.Putz or BMat.Tapete => 2.2f, BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => 1f, BMat.Stahl => 4f, BMat.Stahlbeton => 3.2f, _ => 3f }) * (s == BShape.Block ? 1f : s is BShape.Platte or BShape.Wand ? 0.4f : Blocks.Share[(int)s]);
    /// <summary>Was ein Teil zusätzlich zu sich selbst tragen kann, bevor es bricht.</summary>
    public static float Capacity(BMat m) => m switch { BMat.Holz => 12f, BMat.Blech => 24f, BMat.Ziegel => 40f, BMat.Putz or BMat.Tapete => 36f, BMat.Vertaefelung or BMat.HolzGestrichen or BMat.Schindel => 12f, BMat.Stahl => 80f, BMat.Stahlbeton => 90f, _ => 60f };

    /// <summary>Last je Teil: alles, was über den Tragweg auf ihm ruht (ohne Eigengewicht).</summary>
    public Dictionary<int, float> Loads()
    {
        Solve(out var par, out var ord);
        var load = new Dictionary<int, float>();
        foreach (int i in ord) load[i] = 0f;
        for (int k = ord.Count - 1; k >= 0; k--)
        {
            int i = ord[k];
            if (par.TryGetValue(i, out int p)) load[p] += load[i] + (Recs[i].Door != null ? 0.3f * Mass(BShape.Block, Recs[i].Mat) : Mass(Recs[i].Shape, Recs[i].Mat));
        }
        return load;
    }

    /// <summary>Halt nach Graben oder Zerstörung der Umgebung neu prüfen lassen.</summary>
    public void MarkDirty(Vector3 near) { _dirty = true; _probe.Add(near); }
    private readonly List<Vector3> _probe = new();
    /// <summary>Prüft, ob eine Zelle auf Gelände oder einem Gebäude der Welt steht (von Main gesetzt).</summary>
    public Func<(int x, int y, int z), bool> GroundProbe;
    /// <summary>Felder, die eine aufgestellte Station belegt (B41-7): dort wird kein Block gesetzt.</summary>
    public Func<(int x, int y, int z), bool> Reserved;

    /// <summary>Würde ein neues Teil an dieser Zelle halten? Gibt die Spannweite oder -1 zurück.</summary>
    public int SpanIfPlaced((int x, int y, int z) c, BMat m, bool grounded, BShape s = BShape.Block)
    {
        if (grounded) return 0;
        var sp = Spans();
        int best = int.MaxValue;
        void N((int, int, int) n, int add) { if (_cell.TryGetValue(n, out int j) && sp.TryGetValue(j, out int d)) best = Math.Min(best, d + add); }
        N((c.x, c.y - 1, c.z), 0);
        N((c.x + 1, c.y, c.z), 1); N((c.x - 1, c.y, c.z), 1); N((c.x, c.y, c.z + 1), 1); N((c.x, c.y, c.z - 1), 1);
        if (IsRafter(new BuildRec { Shape = s }))
        { N((c.x + 1, c.y - 1, c.z), 0); N((c.x - 1, c.y - 1, c.z), 0); N((c.x, c.y - 1, c.z + 1), 0); N((c.x, c.y - 1, c.z - 1), 0); }
        return best <= Span(m) ? best : -1;
    }

    public string Missing(BShape s, BMat m, Inventory inv)
    {
        string id = ItemOf(s, m);
        if ((int)s < Blocks.LegacyCount && inv.Count(id) > 0) return null;
        string kit = KitOf(m); int need = KitUnits(s);
        if (inv.Count(kit) >= need) return null;
        if ((int)s < Blocks.LegacyCount) return $"kein {Inventory.Defs[id].Name} und keine {need} × {Inventory.Defs[kit].Name} im Rucksack (herstellen an der {StationName(m)})";
        return $"{need} × {Inventory.Defs[kit].Name} nötig, {inv.Count(kit)} dabei (herstellen an der {StationName(m)})";
    }

    /// <summary>Setzen. Prüft Platz, Material und Halt; bucht das Material.</summary>
    public string TryPlace((int x, int y, int z) c, BShape s, BMat m, int rot, bool grounded, Inventory inv)
    {
        if (_cell.ContainsKey(c) || Reserved?.Invoke(c) == true) return "hier steht schon etwas";
        if (_swing.ContainsKey(c)) return "hier schlägt ein Tor auf";
        if ((c.y + 1) * Cell > _w.BuildMaxY) return $"zu hoch zum Bauen (Baugrenze {_w.BuildMaxY:0} m)";
        if (c.y * Cell < _w.BedrockY) return "Grundgestein";
        var miss = Missing(s, m, inv);
        if (miss != null) return miss;
        if (SpanIfPlaced(c, m, grounded, s) < 0) return $"kein Halt (höchstens {Span(m)} Felder frei auskragend, {MatName(m)})";
        var paid = Cost(s, m, inv);
        foreach (var (id, n) in paid) inv.Take(id, n);
        Add(new BuildRec { X = c.x, Y = c.y, Z = c.z, Shape = s, Mat = m, Rot = rot, Grounded = grounded, Hp = MaxHp(s, m), Key = Blocks.Keys[(int)s], Kit = paid[0].id == KitOf(m) });
        _dirty = true;   // Traglast neu rechnen
        return null;
    }

    /// <summary>Falle oder Geschützturm als Block setzen (Kapitel 04/10g): belegt eine Zelle, ist Hindernis und Ziel für Zombies wie jeder Block.
    /// Gibt den Bauteil-Index zurück (= Block-Id für <see cref="LordSurvival.Power.BuildBlockHp"/>), -1 wenn die Zelle belegt ist.</summary>
    public int AddDevice((int x, int y, int z) c, string device, BMat m, bool grounded)
    {
        if (_cell.ContainsKey(c)) return -1;
        var r = new BuildRec { X = c.x, Y = c.y, Z = c.z, Shape = BShape.Block, Mat = m, Grounded = grounded, Device = device, Key = Blocks.Keys[(int)BShape.Block] };
        r.Hp = RecMaxHp(r);
        _dirty = true;
        return Add(r);
    }

    /// <summary>Teil anlegen (auch beim Laden).</summary>
    public int Add(BuildRec r)
    {
        int idx = Recs.Count;
        if (r.Door != null) return AddDoor(r, idx);
        // Spielstand: Katalogformen über den Schlüssel finden (Kennungen können sich mit neuen Familien verschieben)
        if (r.Key != null)
        {
            int k = Blocks.Find(r.Key);
            if (k >= 0) r.Shape = (BShape)k;
            else { GD.PushWarning($"Bauen: unbekannter Formschlüssel „{r.Key}“ bei {r.X},{r.Y},{r.Z} – als Block geladen (Beta P2-9)"); r.Shape = BShape.Block; r.Key = Blocks.Keys[0]; }
        }
        if ((int)r.Shape >= Blocks.Count) r.Shape = BShape.Block;
        r.Key ??= Blocks.Keys[(int)r.Shape];
        Recs.Add(r);
        if (!r.Alive) return idx;
        var (c, s) = Geometry(r);
        var piece = IsShaped(r.Shape, r.Rot)
            ? new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)r.Shape, Rot4 = (byte)(r.Rot & 63), Mat = PieceMat(r.Mat), Block = (sbyte)r.Mat, C = new Vector3((r.X + 0.5f) * Cell, (r.Y + 0.5f) * Cell, (r.Z + 0.5f) * Cell), S = Vector3.One, FloorY = r.Y * Cell, MaxHp = RecMaxHp(r) }
            : new Piece { Kind = PieceKind.Box, Mat = PieceMat(r.Mat), Block = (sbyte)r.Mat, C = c, S = s, FloorY = r.Y * Cell, MaxHp = RecMaxHp(r) };
        int pid = St.AddLive(piece);
        St.Pieces[pid].Hp = Math.Clamp(r.Hp, 1, RecMaxHp(r));
        _piece[idx] = pid; _rec[pid] = idx;
        _cell[(r.X, r.Y, r.Z)] = idx;
        if (r.Shape != BShape.Platte || true)
        {
            _box[idx] = _w.Obstacles.Add(new Rect2(new Vector2(c.X - s.X / 2, c.Z - s.Z / 2), new Vector2(s.X, s.Z)), c.Y - s.Y / 2, c.Y + s.Y / 2);
            _boxRec[_box[idx]] = idx;
        }
        return idx;
    }

    private void OnPieceKilled(int pid)
    {
        if (!_rec.TryGetValue(pid, out int idx)) return;
        var r = Recs[idx];
        if (!r.Alive) return;
        r.Alive = false; r.Hp = 0;
        if (BuildDoors.Find(r.Door) is { } dd)
        {
            foreach (var c in BuildDoors.Cells(dd, (r.X, r.Y, r.Z), r.Rot)) _cell.Remove(c);
            SetSwing(idx, null);
            RemoveDoorParts(idx, pid);
        }
        else _cell.Remove((r.X, r.Y, r.Z));
        if (_box.Remove(idx, out int b)) _w.Obstacles.SetOn(b, false);
        _dirty = true;
    }

    // ------------------------------------------------------------------ Öffnungsblöcke (M2-27h)

    /// <summary>Haltbarkeit der Öffnungsblöcke nach Vorbild (blocks.xml, Lord 8.12.): Holztür/-doppeltür 1.000 (oldWoodDoor), Holzluke 750 (woodHatch),
    /// Holz-Garagentor 3×3 2.000; Blech = Eisen: Tür/Doppeltür 5.000 (ironDoor), Luke 3.000 (ironHatch), Garagentor 10.000 (ironGarageDoor);
    /// Stahl: Tür/Doppeltür 15.000 (vaultDoor01), Luke 21.000 (vaultHatch01), Garagentor 30.000 (steelGarageDoor3x3); Glas 1 (Mglass, bricht beim ersten Treffer).</summary>
    public static float DoorHp(DoorDef d, BMat m) => d.Motion switch
    {
        DoorMotion.Fest => 1f,
        DoorMotion.Luke => m switch { BMat.Blech => 3000f, BMat.Stahl => 21000f, _ => 750f },
        DoorMotion.Sektionaltor or DoorMotion.Schiebetor => m switch { BMat.Blech => 10000f, BMat.Stahl => 30000f, _ => 2000f },
        // Flügeltore: Scheunentor wie Garagentor; Hoftor im Zaun wie Zauntor (Holz 225 Mwood_regular, Blech 500 chainlinkFenceDoor, Stahl 1.000 Mmetal_medium)
        DoorMotion.Fluegeltor when d.H >= 2 => m switch { BMat.Blech => 10000f, BMat.Stahl => 30000f, _ => 2000f },
        DoorMotion.Fluegeltor => m switch { BMat.Blech => 500f, BMat.Stahl => 1000f, _ => 225f },
        _ => m switch { BMat.Blech => 5000f, BMat.Stahl => 15000f, _ => 1000f },
    };
    public static float OldDoorHp(DoorDef d, BMat m) => d.Motion == DoorMotion.Fest ? 60f : (m switch { BMat.Holz => 1f, BMat.Blech => 2.5f, BMat.Stahl => 6f, _ => 3f }) * 250f * MathF.Sqrt(d.W * d.H / 2f);
    public static bool DoorMatOk(DoorDef d, BMat m) => d.Motion == DoorMotion.Fest ? m == BMat.Holz : m is BMat.Holz or BMat.Blech or BMat.Stahl;

    private int AddDoor(BuildRec r, int idx)
    {
        var d = BuildDoors.Find(r.Door);
        if (d == null) { GD.PushWarning($"Bauen: unbekannter Öffnungsblock „{r.Door}“ bei {r.X},{r.Y},{r.Z} – übersprungen"); r.Alive = false; Recs.Add(r); return idx; }
        r.Shape = BShape.Block; r.Key = null;
        Recs.Add(r);
        if (!r.Alive) return idx;
        foreach (var c in BuildDoors.Cells(d, (r.X, r.Y, r.Z), r.Rot)) _cell[c] = idx;
        if (d.Motion != DoorMotion.Stalltuer) r.Halves = 0; else r.Open = r.Halves != 0;
        SetSwing(idx, BuildDoors.SwingCells(d, (r.X, r.Y, r.Z), r.Rot, BuildDoors.Mask(d, r.Open, r.Halves)));
        BuildDoorParts(idx, r, d, Math.Clamp(r.Hp <= 0 ? DoorHp(d, r.Mat) : r.Hp, 1, DoorHp(d, r.Mat)));
        return idx;
    }

    /// <summary>Teile und Hindernisse für den aktuellen Zustand (zu/offen) anlegen. Kollision = Blattquader, nie die ganze Zelle.</summary>
    private void BuildDoorParts(int idx, BuildRec r, DoorDef d, float hp)
    {
        var parts = new List<int>(); var boxes = new List<int>();
        var a = (r.X, r.Y, r.Z);
        bool glass = d.Motion == DoorMotion.Fest;
        int mask = BuildDoors.Mask(d, r.Open, r.Halves);
        foreach (var (mn, mx) in BuildDoors.WorldLeaves(d, a, r.Rot, mask))
        {
            var c = (mn + mx) / 2; var sz = mx - mn;
            int pid = St.AddLive(new Piece { Kind = PieceKind.Box, Mat = glass ? Mat.Glass : PieceMat(r.Mat), Block = glass ? (sbyte)-1 : (sbyte)r.Mat, C = c, S = sz, FloorY = r.Y * Cell, MaxHp = DoorHp(d, r.Mat) });
            St.Pieces[pid].Hp = hp;
            parts.Add(pid); _rec[pid] = idx;
            int bx = _w.Obstacles.Add(new Rect2(new Vector2(mn.X, mn.Z), new Vector2(sz.X, sz.Z)), mn.Y, mx.Y);
            boxes.Add(bx); _boxRec[bx] = idx;
        }
        foreach (var (mn, mx) in BuildDoors.WorldHandles(d, a, r.Rot, mask))
        {
            int pid = St.AddLive(new Piece { Kind = PieceKind.Box, Mat = Mat.Steel, Block = -1, C = (mn + mx) / 2, S = mx - mn, FloorY = r.Y * Cell, MaxHp = DoorHp(d, r.Mat) });
            St.Pieces[pid].Hp = hp;
            parts.Add(pid); _rec[pid] = idx;
        }
        _piece[idx] = parts[0];
        _doorPieces[idx] = parts; _doorBoxes[idx] = boxes;
    }

    private void RemoveDoorParts(int idx, int killed)
    {
        if (_doorBoxes.Remove(idx, out var boxes)) foreach (int b in boxes) _w.Obstacles.SetOn(b, false);
        if (_doorPieces.Remove(idx, out var parts))
            foreach (int pid in parts) { _rec.Remove(pid); if (pid != killed && St.Pieces[pid].Hp > 0) St.Kill(pid, false); }
    }

    /// <summary>Teile eines Öffnungsblocks (Blätter, Griffe), für Tests und Vorschau.</summary>
    public IReadOnlyList<int> DoorParts(int idx) => _doorPieces.TryGetValue(idx, out var l) ? l : Array.Empty<int>();

    /// <summary>Öffnungsblock setzen: alle Zellen frei, Halt an einer der Zellen, Formbausätze des Materials.</summary>
    public string TryPlaceDoor((int x, int y, int z) a, string key, BMat m, int rot, bool grounded, Inventory inv)
    {
        var why = CanPlaceDoor(a, key, m, rot, grounded, inv);
        if (why != null) return why;
        var d = BuildDoors.Find(key);
        inv.Take(KitOf(m), d.Units);
        Add(new BuildRec { X = a.x, Y = a.y, Z = a.z, Door = key, Mat = m, Rot = rot & 3, Grounded = grounded, Hp = DoorHp(d, m), Kit = true });
        _dirty = true;
        return null;
    }

    /// <summary>Prüfen ohne zu buchen (Vorschau beim Bauen).</summary>
    public string CanPlaceDoor((int x, int y, int z) a, string key, BMat m, int rot, bool grounded, Inventory inv)
    {
        var d = BuildDoors.Find(key);
        if (d == null) return "unbekannter Öffnungsblock";
        if (!DoorMatOk(d, m)) return d.Motion == DoorMotion.Fest ? "Glasblock nur mit Holzrahmen-Bausatz" : $"{d.Name} gibt es aus Holz, Blech oder Stahl";
        // ohne Zuteilung (wird in der Vorschau je Bild gerufen, Ober-QS P2-2)
        var (lo, hi) = BuildDoors.Bounds(d, a, rot);
        for (int x = lo.x; x < hi.x; x++) for (int y = lo.y; y < hi.y; y++) for (int z = lo.z; z < hi.z; z++)
            if (_cell.ContainsKey((x, y, z)) || _swing.ContainsKey((x, y, z)) || Reserved?.Invoke((x, y, z)) == true) return "hier steht schon etwas";
        var (flo, fhi) = BuildDoors.FrontBounds(d, a, rot);   // Schiebetor: Reihe vor der Wand frei (ohne Zuteilung)
        for (int x = flo.x; x < fhi.x; x++) for (int y = flo.y; y < fhi.y; y++) for (int z = flo.z; z < fhi.z; z++)
            if (_cell.ContainsKey((x, y, z)) || _swing.ContainsKey((x, y, z)) || Reserved?.Invoke((x, y, z)) == true) return "vor der Wand ist kein Platz für das Tor";
        if (hi.y * Cell > _w.BuildMaxY) return $"zu hoch zum Bauen (Baugrenze {_w.BuildMaxY:0} m)";
        if (lo.y * Cell < _w.BedrockY) return "Grundgestein";
        string kit = KitOf(m);
        if (inv.Count(kit) < d.Units) return $"{d.Units} × {Inventory.Defs[kit].Name} nötig, {inv.Count(kit)} dabei (herstellen an der {StationName(m)})";
        if (!grounded)
        {
            bool held = false;
            for (int x = lo.x; x < hi.x && !held; x++) for (int y = lo.y; y < hi.y && !held; y++) for (int z = lo.z; z < hi.z && !held; z++)
                held = SpanIfPlaced((x, y, z), m, false) >= 0;
            if (!held) return $"kein Halt (höchstens {Span(m)} Felder frei auskragend, {MatName(m)})";
        }
        return null;
    }

    /// <summary>Öffnen/Schließen: nur bei Interaktion. Formt die vorhandenen Teile und Hindernisse um (Ober-QS P1-1: keine neuen Einträge, Liste bleibt konstant).
    /// hitPiece: getroffenes Teil – bei der Stalltür schaltet nur die getroffene Hälfte (Griff gehört zum Unterteil). Flügel-/Schiebetore brauchen freie Zellen vor der Wand.</summary>
    public string ToggleDoor(int idx, int hitPiece = -1)
    {
        var r = Recs[idx];
        if (!r.Alive || BuildDoors.Find(r.Door) is not { } d) return "kein Öffnungsblock";
        if (!BuildDoors.Opens(d)) return $"{d.Name} lässt sich nicht öffnen";
        if (!_doorPieces.TryGetValue(idx, out var parts) || !_doorBoxes.TryGetValue(idx, out var boxes)) return "kein Öffnungsblock";
        var a = (r.X, r.Y, r.Z);
        bool open = r.Open; int halves = r.Halves;
        if (d.Motion == DoorMotion.Stalltuer)
        {
            int leaf = hitPiece >= 0 && parts.IndexOf(hitPiece) == 1 ? 1 : 0;
            halves ^= 1 << leaf; open = halves != 0;
        }
        else open = !open;
        int mask = BuildDoors.Mask(d, open, halves);
        var swing = BuildDoors.SwingCells(d, a, r.Rot, mask);
        foreach (var c in swing)
            if (_cell.ContainsKey(c) || Reserved?.Invoke(c) == true || (_swing.TryGetValue(c, out int o) && o != idx)) return $"{d.Name} stößt an – vor der Wand muss Platz sein";
        SyncDoorHp(idx);
        r.Open = open; r.Halves = halves;
        SetSwing(idx, swing);
        int i = 0, bi = 0;
        foreach (var (mn, mx) in BuildDoors.WorldLeaves(d, a, r.Rot, mask))
        {
            if (i < parts.Count) St.Reshape(parts[i], (mn + mx) / 2, mx - mn);
            if (bi < boxes.Count) _w.Obstacles.Move(boxes[bi], new Rect2(new Vector2(mn.X, mn.Z), new Vector2(mx.X - mn.X, mx.Z - mn.Z)), mn.Y, mx.Y);
            i++; bi++;
        }
        foreach (var (mn, mx) in BuildDoors.WorldHandles(d, a, r.Rot, mask))
        {
            if (i < parts.Count) St.Reshape(parts[i], (mn + mx) / 2, mx - mn);
            i++;
        }
        return null;
    }

    /// <summary>Reservierte Zellen vor der Wand für einen Öffnungsblock setzen (null = freigeben).</summary>
    private void SetSwing(int idx, List<(int x, int y, int z)> cells)
    {
        List<(int, int, int)> drop = null;
        foreach (var (c, o) in _swing) if (o == idx) (drop ??= new()).Add(c);
        if (drop != null) foreach (var c in drop) _swing.Remove(c);
        if (cells != null) foreach (var c in cells) _swing[c] = idx;
    }

    /// <summary>Gemeinsame Haltbarkeit aller Teile eines Öffnungsblocks (Ober-QS P2-1): der schwächste Teil zählt für alle.</summary>
    public float DoorHpOf(int idx)
    {
        if (!_doorPieces.TryGetValue(idx, out var parts)) return _piece.TryGetValue(idx, out int p) ? St.Pieces[p].Hp : 0;
        float hp = float.MaxValue;
        foreach (int pid in parts) if (St.Pieces[pid].Alive) hp = MathF.Min(hp, St.Pieces[pid].Hp);
        return hp == float.MaxValue ? 0 : hp;
    }

    private void SyncDoorHp(int idx)
    {
        if (!_doorPieces.TryGetValue(idx, out var parts)) return;
        float hp = DoorHpOf(idx);
        foreach (int pid in parts) if (St.Pieces[pid].Alive) St.Pieces[pid].Hp = hp;
    }

    /// <summary>Statik neu bewerten: Bodenkontakt neu prüfen, alles ohne Halt stürzt ein, überlastete Stützen brechen.
    /// Gibt die Zahl eingestürzter Teile zurück.</summary>
    public int Settle()
    {
        if (!_dirty) return 0;
        _dirty = false;
        // nur in der Nähe der Änderung neu prüfen (dort sind die Kollisionen der Welt geladen)
        if (GroundProbe != null)
            foreach (var r in Recs)
                if (r.Alive && _probe.Any(p => MathF.Abs(p.X - r.X * Cell) < 24f && MathF.Abs(p.Z - r.Z * Cell) < 24f))
                    r.Grounded = GroundProbe((r.X, r.Y, r.Z));
        _probe.Clear();
        int n = 0;
        for (int round = 0; round < 64; round++)
        {
            var sp = Spans();
            int lost = 0;
            for (int i = 0; i < Recs.Count; i++)
                if (Recs[i].Alive && !sp.ContainsKey(i)) { St.Kill(_piece[i], true); lost++; }
            n += lost;
            if (lost > 0) continue;
            // Traglast: das tiefste überlastete Teil bricht zuerst, danach neu rechnen
            var load = Loads();
            int worst = -1;
            foreach (var (i, l) in load)
                if (l > Capacity(Recs[i].Mat) && (worst < 0 || Recs[i].Y < Recs[worst].Y)) worst = i;
            if (worst < 0) break;
            LastOverload = worst;
            St.Kill(_piece[worst], true); n++;
        }
        _dirty = false;
        LastCollapse = n;
        return n;
    }

    /// <summary>Rückbau: Teil entfernen ohne Trümmer. Ab halbem Zustand kommt das Bauteil zurück, sonst nur Bruch (1 Reparaturstoff).</summary>
    public bool Dismantle(int idx, Inventory inv)
    {
        var r = Recs[idx];
        if (!r.Alive) return false;
        SyncDoorHp(idx);
        var pc = St.Pieces[_piece[idx]];
        bool whole = pc.Hp >= pc.MaxHp * 0.5f;
        if (BuildDoors.Find(r.Door) is { } dd)
        {
            inv.Add(whole ? KitOf(r.Mat) : RepairItem(r.Mat), whole ? dd.Units : 1);
            St.Kill(_piece[idx], false);
            return whole;
        }
        if (whole && r.Kit) inv.Add(KitOf(r.Mat), KitUnits(r.Shape));
        else if (whole) inv.Add(ItemOf(r.Shape, r.Mat), (int)r.Shape < Blocks.LegacyCount ? 1 : KitUnits(r.Shape));
        else inv.Add(RepairItem(r.Mat), 1);
        St.Kill(_piece[idx], false);
        return whole;
    }

    /// <summary>Aufwerten (Materialstufe): Holz → Blech (2 Blech), Blech → Beton (2 Betonmischung). Ort, Form und Zustandsanteil bleiben.</summary>
    public static (string id, int n)? UpgradeCost(BMat m) => m switch { BMat.Holz => ("blech", 2), BMat.Blech => ("betonmischung", 2), _ => null };   // Ziegel: eigene Linie, kein Aufwerten

    public string Upgrade(int idx, Inventory inv)
    {
        var r = Recs[idx];
        if (!r.Alive) return "nicht mehr da";
        if (r.Door != null) return "Türen und Tore lassen sich nicht aufwerten";
        if (UpgradeCost(r.Mat) is not { } cost) return r.Mat == BMat.Beton ? "Beton ist die höchste Stufe" : $"{MatName(r.Mat)} lässt sich nicht aufwerten";
        if (inv.Count(cost.id) < cost.n) return $"fehlt: {cost.n} × {Inventory.Defs[cost.id].Name} ({inv.Count(cost.id)} dabei)";
        inv.Take(cost.id, cost.n);
        var pc = St.Pieces[_piece[idx]];
        float frac = pc.Hp / pc.MaxHp;
        var nm = (BMat)((int)r.Mat + 1);
        St.Kill(_piece[idx], false);
        Add(new BuildRec { X = r.X, Y = r.Y, Z = r.Z, Shape = r.Shape, Key = r.Key, Kit = r.Kit, Mat = nm, Rot = r.Rot, Grounded = r.Grounded, Hp = MaxHp(r.Shape, nm) * MathF.Max(frac, 0.5f) });
        _dirty = true;
        return null;
    }

    /// <summary>Reparieren: +50 % Zustand für ein Brett (Holz), ein Blech oder eine Betonmischung.</summary>
    public string Repair(int idx, Inventory inv)
    {
        var r = Recs[idx];
        if (!r.Alive) return "nicht mehr da";
        SyncDoorHp(idx);
        var pc = St.Pieces[_piece[idx]];
        if (pc.Hp >= pc.MaxHp) return "unbeschädigt";
        string mat = RepairItem(r.Mat);
        if (!inv.Take(mat, 1)) return $"fehlt: 1 × {Inventory.Defs[mat].Name}";
        pc.Hp = MathF.Min(pc.MaxHp, pc.Hp + pc.MaxHp * 0.5f);
        St.Touch(pc.Id);
        foreach (int pid in DoorParts(idx)) if (pid != pc.Id && St.Pieces[pid].Hp > 0) { St.Pieces[pid].Hp = pc.Hp; St.Touch(pid); }
        return null;
    }

    /// <summary>Zustand für den Spielstand übernehmen.</summary>
    public List<BuildRec> Export()
    {
        foreach (var (idx, pid) in _piece) if (Recs[idx].Alive) Recs[idx].Hp = _doorPieces.ContainsKey(idx) ? DoorHpOf(idx) : St.Pieces[pid].Hp;
        return Recs.Where(r => r.Alive).ToList();
    }
}
