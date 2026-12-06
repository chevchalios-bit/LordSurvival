using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

public enum BShape : byte { Block, Platte, Wand }
public enum BMat : byte { Holz, Blech }

/// <summary>Eigenes Bauteil (gespeichert): Rasterzelle 1 m, Form, Material, Drehung, Zustand.</summary>
public sealed class BuildRec
{
    public int X, Y, Z;
    public BShape Shape;
    public BMat Mat;
    public int Rot;              // Wand: 0 quer zu Z (verläuft in X), 1 quer zu X
    public float Hp;
    public bool Grounded;        // steht auf Gelände oder einem Gebäude der Welt
    public bool Alive = true;
}

/// <summary>
/// Bauen (Kapitel 04): Blöcke, Böden und Wände im 1-m-Raster aus Holz oder Blech. Statik: Teile auf dem Boden tragen,
/// Last geht senkrecht nach oben ohne Verlust weiter, seitlich kostet jede Zelle eine Spannweite (Holz 3, Blech 5).
/// Nach jeder Änderung wird neu bewertet; was zu weit von einer Stütze entfernt ist, stürzt ein (Trümmer bleiben).
/// Rückbau gibt die Hälfte zurück, Reparatur kostet ein Brett oder ein Blech.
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
    private bool _dirty;
    public int LastCollapse;

    public BaseBuilder(WorldGen w, int structId)
    {
        _w = w;
        St = new Structure(structId, "Eigene Bauten", 0xBA5E) { PlayerBuilt = true, VisibilityEnd = 400f };
        St.OnKilled = OnPieceKilled;
    }

    public static string ShapeName(BShape s) => s switch { BShape.Block => "Block", BShape.Platte => "Boden/Decke", _ => "Wand" };
    public static string MatName(BMat m) => m == BMat.Holz ? "Holz" : "Blech";
    public static int Span(BMat m) => m == BMat.Holz ? 3 : 5;
    public static float MaxHp(BShape s, BMat m) => (m == BMat.Holz ? 1f : 3f) * (s == BShape.Block ? 300f : 200f);

    public static (string id, int n)[] Cost(BShape s, BMat m) => (s, m) switch
    {
        (BShape.Block, BMat.Holz) => new[] { ("brett", 4), ("naegel", 4) },
        (_, BMat.Holz) => new[] { ("brett", 2), ("naegel", 2) },
        (BShape.Block, BMat.Blech) => new[] { ("blech", 2), ("brett", 2), ("naegel", 4) },
        _ => new[] { ("blech", 1), ("brett", 1), ("naegel", 2) },
    };

    public static (Vector3 c, Vector3 s) Geometry(BuildRec r)
    {
        var c = new Vector3((r.X + 0.5f) * Cell, r.Y * Cell, (r.Z + 0.5f) * Cell);
        return r.Shape switch
        {
            BShape.Block => (c + new Vector3(0, 0.5f, 0), new Vector3(1, 1, 1)),
            BShape.Platte => (c + new Vector3(0, 0.1f, 0), new Vector3(1, 0.2f, 1)),
            _ => (c + new Vector3(0, 0.5f, 0), r.Rot == 0 ? new Vector3(1, 1, 0.2f) : new Vector3(0.2f, 1, 1)),
        };
    }

    public static (int x, int y, int z) CellOf(Vector3 p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Y / Cell), (int)MathF.Floor(p.Z / Cell));
    public bool Occupied((int, int, int) c) => _cell.ContainsKey(c);
    public int RecOfPiece(int pieceId) => _rec.TryGetValue(pieceId, out int r) ? r : -1;
    public int PieceOfRec(int rec) => _piece.TryGetValue(rec, out int p) ? p : -1;
    public int Alive => Recs.Count(r => r.Alive);

    /// <summary>Spannweite je lebendem Teil (0 = steht auf dem Boden), int.MaxValue = ohne Halt.</summary>
    public Dictionary<int, int> Spans()
    {
        var dist = new Dictionary<int, int>();
        var pq = new PriorityQueue<int, int>();
        for (int i = 0; i < Recs.Count; i++) if (Recs[i].Alive && Recs[i].Grounded) { dist[i] = 0; pq.Enqueue(i, 0); }
        while (pq.TryDequeue(out int i, out int d))
        {
            if (dist[i] != d) continue;
            var r = Recs[i];
            void Relax((int, int, int) c, int nd)
            {
                if (!_cell.TryGetValue(c, out int j) || !Recs[j].Alive) return;
                if (nd > Span(Recs[j].Mat)) return;
                if (dist.TryGetValue(j, out int old) && old <= nd) return;
                dist[j] = nd; pq.Enqueue(j, nd);
            }
            Relax((r.X, r.Y + 1, r.Z), d);          // nach oben ohne Verlust
            Relax((r.X + 1, r.Y, r.Z), d + 1);
            Relax((r.X - 1, r.Y, r.Z), d + 1);
            Relax((r.X, r.Y, r.Z + 1), d + 1);
            Relax((r.X, r.Y, r.Z - 1), d + 1);
        }
        return dist;
    }

    /// <summary>Würde ein neues Teil an dieser Zelle halten? Gibt die Spannweite oder -1 zurück.</summary>
    public int SpanIfPlaced((int x, int y, int z) c, BMat m, bool grounded)
    {
        if (grounded) return 0;
        var sp = Spans();
        int best = int.MaxValue;
        void N((int, int, int) n, int add) { if (_cell.TryGetValue(n, out int j) && sp.TryGetValue(j, out int d)) best = Math.Min(best, d + add); }
        N((c.x, c.y - 1, c.z), 0);
        N((c.x + 1, c.y, c.z), 1); N((c.x - 1, c.y, c.z), 1); N((c.x, c.y, c.z + 1), 1); N((c.x, c.y, c.z - 1), 1);
        return best <= Span(m) ? best : -1;
    }

    public string Missing(BShape s, BMat m, Inventory inv)
    {
        var miss = Cost(s, m).Where(x => inv.Count(x.id) < x.n).Select(x => $"{x.n - inv.Count(x.id)} × {Inventory.Defs[x.id].Name}").ToList();
        return miss.Count == 0 ? null : "fehlt: " + string.Join(", ", miss);
    }

    /// <summary>Setzen. Prüft Platz, Material und Halt; bucht das Material.</summary>
    public string TryPlace((int x, int y, int z) c, BShape s, BMat m, int rot, bool grounded, Inventory inv)
    {
        if (_cell.ContainsKey(c)) return "hier steht schon etwas";
        var miss = Missing(s, m, inv);
        if (miss != null) return miss;
        if (SpanIfPlaced(c, m, grounded) < 0) return $"kein Halt (höchstens {Span(m)} Felder frei auskragend, {MatName(m)})";
        foreach (var (id, n) in Cost(s, m)) inv.Take(id, n);
        Add(new BuildRec { X = c.x, Y = c.y, Z = c.z, Shape = s, Mat = m, Rot = rot, Grounded = grounded, Hp = MaxHp(s, m) });
        return null;
    }

    /// <summary>Teil anlegen (auch beim Laden).</summary>
    public int Add(BuildRec r)
    {
        int idx = Recs.Count;
        Recs.Add(r);
        if (!r.Alive) return idx;
        var (c, s) = Geometry(r);
        int pid = St.AddLive(new Piece { Kind = PieceKind.Box, Mat = r.Mat == BMat.Holz ? Mat.Wood : Mat.Steel, C = c, S = s, FloorY = r.Y * Cell, MaxHp = MaxHp(r.Shape, r.Mat) });
        St.Pieces[pid].Hp = Math.Clamp(r.Hp, 1, MaxHp(r.Shape, r.Mat));
        _piece[idx] = pid; _rec[pid] = idx;
        _cell[(r.X, r.Y, r.Z)] = idx;
        if (r.Shape != BShape.Platte || true)
            _box[idx] = _w.Obstacles.Add(new Rect2(new Vector2(c.X - s.X / 2, c.Z - s.Z / 2), new Vector2(s.X, s.Z)), c.Y - s.Y / 2, c.Y + s.Y / 2);
        return idx;
    }

    private void OnPieceKilled(int pid)
    {
        if (!_rec.TryGetValue(pid, out int idx)) return;
        var r = Recs[idx];
        if (!r.Alive) return;
        r.Alive = false; r.Hp = 0;
        _cell.Remove((r.X, r.Y, r.Z));
        if (_box.Remove(idx, out int b)) _w.Obstacles.SetOn(b, false);
        _dirty = true;
    }

    /// <summary>Statik neu bewerten: alles ohne ausreichenden Halt stürzt ein. Gibt die Zahl eingestürzter Teile zurück.</summary>
    public int Settle()
    {
        if (!_dirty) return 0;
        _dirty = false;
        int n = 0;
        var sp = Spans();
        for (int i = 0; i < Recs.Count; i++)
            if (Recs[i].Alive && !sp.ContainsKey(i)) { St.Kill(_piece[i], true); n++; }
        LastCollapse = n;
        return n;
    }

    /// <summary>Rückbau: Teil entfernen ohne Trümmer, Hälfte des Materials zurück (aufgerundet).</summary>
    public void Dismantle(int idx, Inventory inv)
    {
        var r = Recs[idx];
        if (!r.Alive) return;
        foreach (var (id, n) in Cost(r.Shape, r.Mat)) inv.Add(id, (n + 1) / 2);
        St.Kill(_piece[idx], false);
    }

    /// <summary>Reparieren: +50 % Zustand für ein Brett (Holz) bzw. ein Blech.</summary>
    public string Repair(int idx, Inventory inv)
    {
        var r = Recs[idx];
        var pc = St.Pieces[_piece[idx]];
        if (!r.Alive) return "nicht mehr da";
        if (pc.Hp >= pc.MaxHp) return "unbeschädigt";
        string mat = r.Mat == BMat.Holz ? "brett" : "blech";
        if (!inv.Take(mat, 1)) return $"fehlt: 1 × {Inventory.Defs[mat].Name}";
        pc.Hp = MathF.Min(pc.MaxHp, pc.Hp + pc.MaxHp * 0.5f);
        St.Touch(pc.Id);
        return null;
    }

    /// <summary>Zustand für den Spielstand übernehmen.</summary>
    public List<BuildRec> Export()
    {
        foreach (var (idx, pid) in _piece) if (Recs[idx].Alive) Recs[idx].Hp = St.Pieces[pid].Hp;
        return Recs.Where(r => r.Alive).ToList();
    }
}
