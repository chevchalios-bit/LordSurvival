using System;

namespace LordSurvival.Core;

/// <summary>
/// Gemeinsames Flussfeld der Horde (Master v19 Kap. 10 „Wahrnehmung: Wege nach Geländeänderungen neu bewerten“,
/// 10c „gestaffelte Wegsuche“, 10d Leistung). Ein Feld für alle Zombies: Kosten-Abstand zum Ziel auf dem 1-m-Blockraster,
/// jeder Zombie liest nur seine 8 Nachbarzellen (O(1), keine Wegsuche je Figur).
/// Zerstörbare Blöcke (eigene Bauten) sind begehbar mit Zuschlag: der Zombie schlägt sie ein, wenn der Umweg teurer ist.
/// Feste Hindernisse sind gesperrt. Das Feld wird über mehrere Takte in einen Hinterpuffer gerechnet (Zeitscheibe)
/// und dann getauscht; alle Puffer liegen vorab, im laufenden Betrieb entstehen 0 B Speicherbelegung.
/// Reine Rechenklasse ohne Godot-Typen (Test ohne Engine möglich).
/// </summary>
public sealed class FlowField
{
    public const byte Free = 1, Soft = 2, Blocked = 255;
    public const int CostFree = 10, CostDiag = 14, CostSoft = 70, Inf = int.MaxValue;

    /// <summary>Kantenlänge des Fensters in Zellen (1 Zelle = 1 m). Das Ziel liegt in der Mitte.</summary>
    public readonly int Size;
    /// <summary>Liefert je Zelle (Weltzelle x, z) Free, Soft (zerstörbar) oder Blocked.</summary>
    public Func<int, int, byte> Sampler;

    private int[] _front, _back;
    private readonly byte[] _cost;
    private readonly long[] _heap;
    private int _heapN;
    private int _ox, _oz;            // Weltzelle der Fensterecke (vorne gültig)
    private int _bx, _bz;            // Fensterecke des Hinterpuffers
    private bool _building, _hasFront, _dirty;
    private int _tx, _tz;            // Zielzelle des laufenden Aufbaus
    private int _frontTx, _frontTz;
    private float _age;
    public int Rebuilds { get; private set; }
    public int LastExpanded { get; private set; }
    /// <summary>Takte lang nach dem Tausch: Fenster neu zentrieren, wenn das Ziel weiter als dies von der Mitte liegt.</summary>
    public int Recenter = 24;
    /// <summary>Höchstalter (s) bis zum Neuaufbau, damit zerstörte Blöcke ohne MarkDirty auch auftauchen.</summary>
    public float MaxAge = 2f;
    /// <summary>Höchstens so viele Zellabfragen (Sampler, Welt-Hindernisse/Wasser) je Aufruf: die teure Hälfte des Aufbaus (Code-QS-Fund 15.12.: 3000 Abfragen je Takt = p99 3 ms; 300 ≈ +0,4 ms).</summary>
    public int SampleBudget = 300;
    /// <summary>Zellen-Zwischenspeicher bleibt über Neuaufbauten erhalten, solange Fenster und Hindernisse gleich sind; spätestens nach so vielen Sekunden frisch.</summary>
    public float CacheMaxAge = 8f;
    private float _cacheAge;
    private bool _cellsDirty = true;
    private int _cacheOx = int.MinValue, _cacheOz = int.MinValue;
    private int _samples;

    public FlowField(int size = 192)
    {
        Size = size;
        _front = new int[size * size]; _back = new int[size * size];
        _cost = new byte[size * size];
        _heap = new long[size * size * 6];
    }

    /// <summary>Block zerstört/gebaut: Feld bei nächster Gelegenheit neu rechnen.</summary>
    public void MarkDirty() { _dirty = true; _cellsDirty = true; }

    public bool Valid => _hasFront;

    /// <summary>
    /// Je Takt aufrufen: Ziel setzen, Zeitscheibe rechnen. budget = Zellen je Aufruf.
    /// </summary>
    public void Update(float tx, float tz, float dt, int budget = 3000)
    {
        _age += dt; _cacheAge += dt;
        int cx = (int)MathF.Floor(tx), cz = (int)MathF.Floor(tz);
        if (!_building)
        {
            bool moved = !_hasFront || Math.Abs(cx - _frontTx) > 3 || Math.Abs(cz - _frontTz) > 3;
            if (moved || _dirty || _age > MaxAge) Begin(cx, cz);
        }
        if (_building) Run(budget);
    }

    private void Begin(int cx, int cz)
    {
        // Fenster nur neu setzen, wenn das Ziel nah am Rand wäre; sonst Ecke behalten (stabile Ränder)
        int half = Size / 2;
        if (_hasFront && Math.Abs(cx - (_ox + half)) < Recenter && Math.Abs(cz - (_oz + half)) < Recenter) { _bx = _ox; _bz = _oz; }
        else { _bx = cx - half; _bz = cz - half; }
        _tx = cx; _tz = cz;
        Array.Fill(_back, Inf);
        // Zellen nur neu abfragen, wenn sich Fenster oder Hindernisse geändert haben (Zielzelle ist in Cost gesondert frei)
        if (_cellsDirty || _bx != _cacheOx || _bz != _cacheOz || _cacheAge > CacheMaxAge)
        {
            Array.Clear(_cost);
            _cacheOx = _bx; _cacheOz = _bz; _cacheAge = 0; _cellsDirty = false;
        }
        _heapN = 0;
        int ti = (cz - _bz) * Size + (cx - _bx);
        _back[ti] = 0;
        Push(0, ti);
        _building = true; _dirty = false; _age = 0;
    }

    private void Run(int budget)
    {
        int n = Size, done = 0;
        _samples = 0;
        while (_heapN > 0 && done < budget && _samples < SampleBudget)
        {
            long top = Pop();
            int d = (int)(top >> 24), idx = (int)(top & 0xFFFFFF);
            if (d != _back[idx]) continue;   // veralteter Eintrag
            done++;
            int x = idx % n, z = idx / n;
            for (int k = 0; k < 8; k++)
            {
                int dx = Dx[k], dz = Dz[k];
                int nx = x + dx, nz = z + dz;
                if ((uint)nx >= (uint)n || (uint)nz >= (uint)n) continue;
                int ni = nz * n + nx;
                byte c = Cost(nx, nz, ni);
                if (c == Blocked) continue;
                int step = CostFree;
                if (dx != 0 && dz != 0)
                {
                    // nicht um Ecken schneiden
                    if (Cost(x + dx, z, z * n + x + dx) == Blocked || Cost(x, z + dz, (z + dz) * n + x) == Blocked) continue;
                    step = CostDiag;
                }
                if (c == Soft) step += CostSoft;
                int nd = d + step;
                if (nd < _back[ni]) { _back[ni] = nd; Push(nd, ni); }
            }
        }
        LastExpanded += done;
        if (_heapN == 0)
        {
            (_front, _back) = (_back, _front);
            _ox = _bx; _oz = _bz; _frontTx = _tx; _frontTz = _tz;
            _hasFront = true; _building = false; Rebuilds++; LastExpanded = 0;
        }
    }

    private byte Cost(int lx, int lz, int idx)
    {
        byte c = _cost[idx];
        if (c == 0)
        {
            _samples++;
            c = Sampler == null ? Free : Sampler(_bx + lx, _bz + lz);
            _cost[idx] = c;
        }
        if (idx == (_tz - _bz) * Size + (_tx - _bx)) return Free;   // Zielzelle immer erreichbar (nicht zwischenspeichern: Ziel wandert)
        return c;
    }

    private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
    private static readonly int[] Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

    /// <summary>
    /// Richtung (normiert) von der Weltposition zum Ziel entlang des Feldes. false = außerhalb des Fensters,
    /// Zelle ohne Verbindung oder schon im Ziel; dann bleibt die Aufrufstelle bei der Luftlinie.
    /// </summary>
    public bool TryDir(float x, float z, out float dirX, out float dirZ)
    {
        dirX = dirZ = 0f;
        if (!_hasFront) return false;
        int n = Size;
        int lx = (int)MathF.Floor(x) - _ox, lz = (int)MathF.Floor(z) - _oz;
        if (lx < 1 || lz < 1 || lx >= n - 1 || lz >= n - 1) return false;
        int cur = _front[lz * n + lx];
        if (cur == 0) return false;
        int best = cur, bk = -1;
        if (cur == Inf)
        {
            // steht in einer gesperrten Zelle: nächste erreichbare Nachbarzelle
            best = Inf;
        }
        for (int k = 0; k < 8; k++)
        {
            int ni = (lz + Dz[k]) * n + lx + Dx[k];
            int v = _front[ni];
            if (v < best) { best = v; bk = k; }
        }
        if (bk < 0) return false;
        // Richtung zum Mittelpunkt der besten Nachbarzelle (weicher Verlauf innerhalb der Zelle)
        float tx = lx + Dx[bk] + 0.5f + _ox, tz = lz + Dz[bk] + 0.5f + _oz;
        float ddx = tx - x, ddz = tz - z;
        float len = MathF.Sqrt(ddx * ddx + ddz * ddz);
        if (len < 1e-4f) return false;
        dirX = ddx / len; dirZ = ddz / len;
        return true;
    }

    /// <summary>Abstand (Kosten/10 ≈ Meter) der Zelle zum Ziel, -1 = unbekannt/gesperrt. Für Tests und Messung.</summary>
    public float DistanceAt(float x, float z)
    {
        if (!_hasFront) return -1f;
        int lx = (int)MathF.Floor(x) - _ox, lz = (int)MathF.Floor(z) - _oz;
        if ((uint)lx >= (uint)Size || (uint)lz >= (uint)Size) return -1f;
        int v = _front[lz * Size + lx];
        return v == Inf ? -1f : v / 10f;
    }

    // ---- Min-Heap auf long (Kosten << 24 | Zelle), vorab angelegt ----
    private void Push(int d, int idx)
    {
        if (_heapN >= _heap.Length) return;   // Notbremse: nie wachsen
        long v = ((long)d << 24) | (uint)idx;
        int i = _heapN++;
        while (i > 0)
        {
            int p = (i - 1) >> 1;
            if (_heap[p] <= v) break;
            _heap[i] = _heap[p]; i = p;
        }
        _heap[i] = v;
    }

    private long Pop()
    {
        long top = _heap[0];
        long v = _heap[--_heapN];
        int i = 0, n = _heapN;
        while (true)
        {
            int c = 2 * i + 1;
            if (c >= n) break;
            if (c + 1 < n && _heap[c + 1] < _heap[c]) c++;
            if (_heap[c] >= v) break;
            _heap[i] = _heap[c]; i = c;
        }
        if (n > 0) _heap[i] = v;
        return top;
    }
}
