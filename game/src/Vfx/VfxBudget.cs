using System;

namespace LordSurvival.Vfx;

/// <summary>
/// Feste Platzverwaltung ohne Speicherzuteilung im Spiel: vergibt Plätze eines Pools, nimmt bei vollem Pool
/// den ältesten (Ringpuffer) und zählt Verdrängungen für die Leistungsanzeige.
/// </summary>
public sealed class SlotRing
{
    private readonly double[] _until;
    private int _next;
    public int Capacity => _until.Length;
    public long Taken { get; private set; }
    public long Evicted { get; private set; }

    public SlotRing(int capacity) { _until = new double[Math.Max(1, capacity)]; for (int i = 0; i < _until.Length; i++) _until[i] = double.NegativeInfinity; }

    /// <summary>Freien Platz suchen (höchstens eine Runde ab dem Zeiger), sonst den nächsten im Ring überschreiben.</summary>
    public int Take(double now, double life)
    {
        int n = _until.Length, idx = -1;
        for (int k = 0; k < n; k++)
        {
            int j = (_next + k) % n;
            if (_until[j] <= now) { idx = j; break; }
        }
        if (idx < 0) { idx = _next; Evicted++; }
        _next = (idx + 1) % n;
        _until[idx] = now + life;
        Taken++;
        return idx;
    }

    public bool Busy(int i, double now) => _until[i] > now;
    public void Free(int i) => _until[i] = double.NegativeInfinity;

    public int ActiveCount(double now)
    {
        int c = 0;
        for (int i = 0; i < _until.Length; i++) if (_until[i] > now) c++;
        return c;
    }
}
