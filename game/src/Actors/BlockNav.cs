using System;
using Godot;

namespace LordSurvival.Actors;

/// <summary>
/// Wegsuche auf dem 1-m-Blockraster eines Gebäudes über mehrere Geschosse (Plan Gegner-KI Schritt 4, Großbauten 8.12.).
/// Ein Abstandsfeld zum Ziel über alle Geschosse; Treppen und Schächte sind Kanten zwischen Antritt (Geschoss s) und Austritt (s + 1).
/// Figuren folgen dem Feld zur Nachbarzelle mit dem kleinsten Abstand. Ohne Belegung im Takt: Felder entstehen einmal je Gebäude.
/// </summary>
public sealed class BlockNav
{
    public const byte Solid = 0, Floor = 1, Door = 2, Stair = 3, NoFloor = 4;
    public const ushort Far = ushort.MaxValue;

    public readonly int X0, Z0, W, D, S;
    public readonly byte[] Walk;
    private readonly ushort[] _dist;
    private readonly int[] _bucketHead, _next;   // Dial-Warteschlange (Kosten klein und ganzzahlig)
    private readonly int[] _linkFrom, _linkTo, _linkCost, _linkTag; private readonly bool[] _linkLadder;
    private int _links;
    private readonly bool[] _isLinkEnd;   // Zelle ist Antritt/Austritt: nur dort die Kanten prüfen
    public int TargetCell { get; private set; } = -1;
    public int Builds { get; private set; }

    public BlockNav(int x0, int z0, int w, int d, int s, byte[] walk, int maxLinks = 32)
    {
        X0 = x0; Z0 = z0; W = w; D = d; S = s; Walk = walk;
        _dist = new ushort[w * d * s];
        _next = new int[w * d * s];
        _isLinkEnd = new bool[w * d * s];
        _bucketHead = new int[LinkCostMax + 2];
        _linkFrom = new int[maxLinks]; _linkTo = new int[maxLinks]; _linkCost = new int[maxLinks]; _linkLadder = new bool[maxLinks]; _linkTag = new int[maxLinks];
        Array.Fill(_dist, Far);
    }

    private const int LinkCostMax = 16;

    /// <summary>Treppe oder Schacht: Antritt (Geschoss lower) ↔ Austritt (lower + 1), Kosten in Zellen.</summary>
    public bool AddLink(Vector2 foot, Vector2 exit, int lower, int cost, bool ladder, int tag = -1)
    {
        int a = Cell(foot.X, foot.Y, lower), b = Cell(exit.X, exit.Y, lower + 1);
        if (a < 0 || b < 0 || _links >= _linkFrom.Length) return false;
        _linkFrom[_links] = a; _linkTo[_links] = b; _linkCost[_links] = Math.Clamp(cost, 1, LinkCostMax); _linkLadder[_links] = ladder; _linkTag[_links] = tag; _links++;
        _isLinkEnd[a] = _isLinkEnd[b] = true;
        return true;
    }

    public bool LaddersUsable;   // Leitern kommen später (Gegner-KI 8.12.): bis dahin keine Kante

    public int Cell(float x, float z, int s)
    {
        int cx = (int)MathF.Floor(x) - X0, cz = (int)MathF.Floor(z) - Z0;
        if ((uint)cx >= (uint)W || (uint)cz >= (uint)D || (uint)s >= (uint)S) return -1;
        return (s * D + cz) * W + cx;
    }

    public bool Passable(int c) => c >= 0 && Walk[c] is Floor or Door or Stair;

    public ushort Dist(int c) => c < 0 ? Far : _dist[c];

    /// <summary>Abstandsfeld zum Ziel neu aufbauen (nur wenn sich die Zielzelle ändert). Kosten 1 je Zelle, Treppen nach Länge.</summary>
    public void Build(float tx, float tz, int ts)
    {
        int t = Cell(tx, tz, ts);
        if (t == TargetCell) return;
        Begin();
        TargetCell = t;
        AddSource(t);
        Flood();
    }

    /// <summary>Mehrere Ziele (z. B. alle Ausgänge): Begin, AddSource je Ziel, Flood.</summary>
    public void Begin()
    {
        TargetCell = -1;
        Array.Fill(_dist, Far);
        Array.Fill(_bucketHead, -1);
        _pending = 0;
    }

    public void AddSource(int c)
    {
        if (!Passable(c) || _dist[c] == 0) return;
        _dist[c] = 0; Push(c, 0, _bucketHead.Length); _pending++;
    }

    private int _pending;

    public void Flood()
    {
        if (_pending == 0) return;
        Builds++;
        // Dial: Eimer je Kostenrest (Ring), Kanten kosten 1 oder die Treppenlänge
        int ring = _bucketHead.Length;
        int pending = _pending, cur = 0;
        while (pending > 0)
        {
            int slot = cur % ring;
            int c = _bucketHead[slot];
            if (c < 0) { cur++; continue; }
            _bucketHead[slot] = _next[c]; pending--;
            if (_dist[c] != cur) continue;   // veralteter Eintrag
            int s = c / (W * D), rem = c - s * W * D, z = rem / W, x = rem - z * W;
            int nd = cur + 1;
            if (x > 0) Relax(c - 1, nd, ring, ref pending);
            if (x < W - 1) Relax(c + 1, nd, ring, ref pending);
            if (z > 0) Relax(c - W, nd, ring, ref pending);
            if (z < D - 1) Relax(c + W, nd, ring, ref pending);
            if (_isLinkEnd[c]) for (int k = 0; k < _links; k++)
            {
                if (_linkLadder[k] && !LaddersUsable) continue;
                if (_linkFrom[k] == c) Relax(_linkTo[k], cur + _linkCost[k], ring, ref pending);
                else if (_linkTo[k] == c) Relax(_linkFrom[k], cur + _linkCost[k], ring, ref pending);
            }
        }
        _pending = 0;
    }

    private void Relax(int n, int nd, int ring, ref int pending)
    {
        if (!Passable(n) || nd >= _dist[n] || nd >= Far) return;
        _dist[n] = (ushort)nd; Push(n, nd, ring); pending++;
    }

    private void Push(int c, int d, int ring) { int slot = d % ring; _next[c] = _bucketHead[slot]; _bucketHead[slot] = c; }

    /// <summary>
    /// Nächster Schritt für eine Figur bei (x, z) im Geschoss s: Mitte der günstigsten Nachbarzelle (schräg nur, wenn beide Seiten frei).
    /// link ≥ 0: die Figur steht am Antritt/Austritt einer Treppe, deren anderes Ende näher am Ziel liegt.
    /// false: kein Weg (Ziel unerreichbar oder Figur außerhalb des Rasters).
    /// </summary>
    public bool Step(float x, float z, int s, out float gx, out float gz, out int link)
    {
        gx = x; gz = z; link = -1;
        int c = Cell(x, z, s);
        if (c < 0) return false;
        ushort best = _dist[c];
        if (best == Far) return false;
        if (best == 0) { var m = Center(c); gx = m.X; gz = m.Y; return true; }
        int rem = c - s * W * D, cz = rem / W, cx = rem - cz * W, bc = -1;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dz == 0) continue;
                int nx = cx + dx, nz = cz + dz;
                if ((uint)nx >= (uint)W || (uint)nz >= (uint)D) continue;
                int n = c + dz * W + dx;
                if (!Passable(n)) continue;
                if (dx != 0 && dz != 0 && (!Passable(c + dx) || !Passable(c + dz * W))) continue;   // keine Ecke schneiden
                if (_dist[n] < best) { best = _dist[n]; bc = n; }
            }
        if (_isLinkEnd[c]) for (int k = 0; k < _links; k++)
        {
            if (_linkLadder[k] && !LaddersUsable) continue;
            int o = _linkFrom[k] == c ? _linkTo[k] : _linkTo[k] == c ? _linkFrom[k] : -1;
            if (o >= 0 && _dist[o] + _linkCost[k] == _dist[c] && _dist[o] < best) { best = _dist[o]; bc = -1; link = k; }
        }
        if (link >= 0) { var m = Center(c); gx = m.X; gz = m.Y; return true; }
        if (bc < 0) return false;
        var p = Center(bc); gx = p.X; gz = p.Y;
        return true;
    }

    /// <summary>Hält einen Kreis (Radius r) aus festen Zellen des Geschosses heraus (statt Haus-Rechteck und Trennwänden).</summary>
    public void Clamp(ref float x, ref float z, int s, float r = 0.35f)
    {
        int cx = (int)MathF.Floor(x) - X0, cz = (int)MathF.Floor(z) - Z0;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                bool solid = (uint)nx >= (uint)W || (uint)nz >= (uint)D || (uint)s >= (uint)S || !Passable((s * D + nz) * W + nx);
                if (!solid) continue;
                float bx0 = X0 + nx, bz0 = Z0 + nz;
                float px = Math.Clamp(x, bx0, bx0 + 1), pz = Math.Clamp(z, bz0, bz0 + 1);
                float ex = x - px, ez = z - pz, d2 = ex * ex + ez * ez;
                if (d2 >= r * r) continue;
                if (d2 > 1e-6f) { float d = MathF.Sqrt(d2); x += ex / d * (r - d); z += ez / d * (r - d); }
                else { x = X0 + cx + 0.5f; z = Z0 + cz + 0.5f; }   // Mitte steckt in fester Zelle: zurück in die eigene Zelle
            }
    }

    public int LinkCount => _links;
    public (int from, int to) LinkCells(int k) => (_linkFrom[k], _linkTo[k]);
    public bool LinkIsLadder(int k) => _linkLadder[k];
    public int LinkTag(int k) => _linkTag[k];

    public Vector2 Center(int c)
    {
        int rem = c % (W * D), z = rem / W, x = rem - z * W;
        return new Vector2(X0 + x + 0.5f, Z0 + z + 0.5f);
    }

    public int StoreyOf(int c) => c / (W * D);
}
