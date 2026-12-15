using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Endgrafik Stufe 6 (Master v19 04a „gealterte Oberflächen“, Nachtrag M Z5/Z6, Gebäude-Prompt Q4 „Alterung nach Ursache“):
/// erkennt, welche Flächen eines Gebäudes außen liegen, damit der Blockshader Wetterspuren (Regenläufer, Spritzwasser am Sockel)
/// nur außen zeichnet. Der Shader selbst weiß das nicht (Lords PC-Fund 0.40: Läufer innen wie ein Vorhang).
/// Verfahren (Regel R, Code-QS 15.12.): belegte 1-m-Zellen als dichtes Feld über die Hülle; je Richtung ein Durchlauf
/// („frei bis zum Rand“) und je Wandsäule die nächste Abtropfkante – alles O(Zellen), danach je Fläche nur Feldzugriffe.
/// Nur Optik (CUSTOM0), kein Einfluss auf Welt, Kollision oder Hash.
/// </summary>
public sealed class AussenFlaechen
{
    /// <summary>Größte Hülle in Zellen; darüber (z. B. weit verstreute Teile) gilt alles als außen, ohne Feld.</summary>
    public const int MaxZellen = 1 << 21;

    private readonly int _nx, _ny, _nz;
    private readonly Vector3I _min;
    private readonly byte[] _f;   // Bit 0 belegt, Bit 1–6 frei bis zum Rand in −X, +X, −Y, +Y, −Z, +Z
    private readonly bool _ohneFeld;
    private readonly float _boden = float.MinValue;   // Geländehöhe am Haus: größtes Piece.FloorY (POI: FloorY = min(Zelle, Gelände) → Keller darunter)
    private sbyte[] _kante;   // je Zelle und Seite (−X, +X, −Z, +Z): Zellen bis zur Abtropfkante über der Wandsäule, −1 = keine (bis 25)

    public int Zellen { get; }

    /// <summary>Aus bei LS_AUS=verwitterung (Messschalter) oder im Test: dann nur Haus-Kennung wie vor Stufe 6.</summary>
    internal static bool AusFuerTest;
    public static bool Aktiv => !AusFuerTest && !LordSurvival.Env.EnvController.Aus("verwitterung");

    public AussenFlaechen(IReadOnlyList<Piece> pieces)
    {
        int x0 = int.MaxValue, y0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue, z1 = int.MinValue;
        // 1. Durchlauf: Hülle
        foreach (var p in pieces)
        {
            if (!Zaehlt(p, out var lo, out var hi)) continue;
            _boden = MathF.Max(_boden, p.FloorY);
            x0 = Math.Min(x0, lo.X); y0 = Math.Min(y0, lo.Y); z0 = Math.Min(z0, lo.Z);
            x1 = Math.Max(x1, hi.X); y1 = Math.Max(y1, hi.Y); z1 = Math.Max(z1, hi.Z);
        }
        if (x0 > x1) { _ohneFeld = true; return; }
        _min = new Vector3I(x0, y0, z0);
        _nx = x1 - x0 + 1; _ny = y1 - y0 + 1; _nz = z1 - z0 + 1;
        if ((long)_nx * _ny * _nz > MaxZellen) { _ohneFeld = true; return; }
        _f = new byte[_nx * _ny * _nz];
        // 2. Durchlauf: belegen
        int n = 0;
        foreach (var p in pieces)
        {
            if (!Zaehlt(p, out var lo, out var hi)) continue;
            for (int x = lo.X; x <= hi.X; x++) for (int y = lo.Y; y <= hi.Y; y++) for (int z = lo.Z; z <= hi.Z; z++)
            {
                int i = Idx(x - x0, y - y0, z - z0);
                if ((_f[i] & 1) == 0) { _f[i] |= 1; n++; }
            }
        }
        Zellen = n;
        // Sichtlinien zum Rand je Richtung (Zelle selbst eingeschlossen: frei = sie und alle dahinter sind leer)
        for (int y = 0; y < _ny; y++) for (int z = 0; z < _nz; z++)
        {
            bool frei = true; for (int x = 0; x < _nx; x++) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 2; }
            frei = true; for (int x = _nx - 1; x >= 0; x--) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 4; }
        }
        for (int x = 0; x < _nx; x++) for (int z = 0; z < _nz; z++)
        {
            bool frei = true; for (int y = 0; y < _ny; y++) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 8; }
            frei = true; for (int y = _ny - 1; y >= 0; y--) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 16; }
        }
        for (int x = 0; x < _nx; x++) for (int y = 0; y < _ny; y++)
        {
            bool frei = true; for (int z = 0; z < _nz; z++) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 32; }
            frei = true; for (int z = _nz - 1; z >= 0; z--) { int i = Idx(x, y, z); frei &= (_f[i] & 1) == 0; if (frei) _f[i] |= 64; }
        }
    }

    private static bool Zaehlt(Piece p, out Vector3I lo, out Vector3I hi)
    {
        lo = hi = default;
        if (!p.Alive || p.Detail || p.Kind == PieceKind.Rubble) return false;
        if (p.Kind == PieceKind.Shaped)
        {
            lo = hi = new Vector3I(Mathf.FloorToInt(p.CellOrigin.X), Mathf.FloorToInt(p.CellOrigin.Y), Mathf.FloorToInt(p.CellOrigin.Z));
            return true;
        }
        if (p.Yaw != 0f || p.Pitch != 0f) return false;   // gedrehte Kästen (Brücken, Leitplanken) gehören zu keiner Hausfläche
        // Kasten: jede Zelle, deren Mitte im Kasten liegt (dünne Wände < 1 m belegen ihre Zellreihe über die Mitte)
        var a = p.C - p.S * 0.5f; var b = p.C + p.S * 0.5f;
        lo = new Vector3I(Mathf.FloorToInt(a.X + 0.01f), Mathf.FloorToInt(a.Y + 0.01f), Mathf.FloorToInt(a.Z + 0.01f));
        hi = new Vector3I(Mathf.CeilToInt(b.X - 0.01f) - 1, Mathf.CeilToInt(b.Y - 0.01f) - 1, Mathf.CeilToInt(b.Z - 0.01f) - 1);
        if (hi.X < lo.X || hi.Y < lo.Y || hi.Z < lo.Z) return false;
        return (long)(hi.X - lo.X + 1) * (hi.Y - lo.Y + 1) * (hi.Z - lo.Z + 1) <= 20000;   // Gelände-/Sockelplatten nicht
    }

    private int Idx(int x, int y, int z) => (y * _nz + z) * _nx + x;

    private bool Innen(Vector3I c) => c.X >= 0 && c.Y >= 0 && c.Z >= 0 && c.X < _nx && c.Y < _ny && c.Z < _nz;

    private bool Voll(Vector3I c) => Innen(c) && (_f[Idx(c.X, c.Y, c.Z)] & 1) != 0;

    /// <summary>Liegt die Fläche am Punkt <paramref name="p"/> mit Normale <paramref name="n"/> außen? Schräge Normalen nehmen die Hauptachse.</summary>
    public bool Aussen(Vector3 p, Vector3 n)
    {
        if (_ohneFeld) return true;
        var a = n.Abs();
        int achse = a.X >= a.Y && a.X >= a.Z ? 0 : a.Y >= a.Z ? 1 : 2;
        bool plus = n[achse] >= 0;
        var q = p; q[achse] += plus ? 0.5f : -0.5f;
        var c = new Vector3I(Mathf.FloorToInt(q.X), Mathf.FloorToInt(q.Y), Mathf.FloorToInt(q.Z)) - _min;
        if (!Innen(c)) return true;   // Zelle vor der Fläche liegt schon außerhalb der Hülle
        int bit = 2 << (achse * 2 + (plus ? 1 : 0));
        return (_f[Idx(c.X, c.Y, c.Z)] & bit) != 0;
    }

    /// <summary>Höhe der nächsten Abtropfkante über einer senkrechten Außenfläche: in der Wandsäule hinter der Fläche nach oben
    /// bis zur ersten Zelle, die leer ist (Fensteröffnung → Fensterbank) oder vor der außen eine Zelle sitzt (Traufe, Gesims,
    /// Vordach). Regen läuft von dort nach unten (Gebäude-Prompt Q4: Laufspuren unter Bänken/Gesimsen). NaN = keine bis 25 m.</summary>
    public float KanteOben(Vector3 p, Vector3 n)
    {
        if (_ohneFeld) return float.NaN;
        var a = n.Abs();
        if (a.Y >= a.X && a.Y >= a.Z) return float.NaN;   // nur Wände
        int achse = a.X >= a.Z ? 0 : 2;
        int s = n[achse] >= 0 ? 1 : -1;
        var q = p; q[achse] -= s * 0.5f;   // Zelle hinter der Fläche
        var c = new Vector3I(Mathf.FloorToInt(q.X), Mathf.FloorToInt(q.Y), Mathf.FloorToInt(q.Z)) - _min;
        if (!Innen(c)) return float.NaN;
        int seite = (achse == 0 ? 0 : 2) + (s > 0 ? 1 : 0);
        _kante ??= BaueKanten();
        int k = _kante[Idx(c.X, c.Y, c.Z) * 4 + seite];
        return k < 0 ? float.NaN : _min.Y + c.Y + k;
    }

    /// <summary>Je Säule von oben nach unten: Abstand bis zur Kante, O(Zellen).</summary>
    private sbyte[] BaueKanten()
    {
        var r = new sbyte[_f.Length * 4];
        var aus = new[] { new Vector3I(-1, 0, 0), new Vector3I(1, 0, 0), new Vector3I(0, 0, -1), new Vector3I(0, 0, 1) };
        for (int seite = 0; seite < 4; seite++)
            for (int x = 0; x < _nx; x++) for (int z = 0; z < _nz; z++)
            {
                int abst = -1;   // Abstand der Zelle zur Kante darüber; −1 = keine (über der Hülle ist frei → Kante = Oberkante Hülle)
                for (int y = _ny - 1; y >= 0; y--)
                {
                    var c = new Vector3I(x, y, z);
                    var ob = c + new Vector3I(0, 1, 0);
                    // Kante direkt über dieser Zelle, wenn die Zelle darüber leer ist oder außen vor ihr etwas sitzt
                    bool kante = !Voll(ob) || Voll(ob + aus[seite]);
                    abst = kante ? 1 : (abst < 0 ? -1 : abst + 1);
                    if (abst > 25) abst = -1;
                    r[Idx(x, y, z) * 4 + seite] = (sbyte)abst;
                }
            }
        return r;
    }

    /// <summary>Schreibt für die Punkte ab <paramref name="from"/>: CUSTOM0.r = 255 außen / 0 innen, CUSTOM0.g = Haus,
    /// CUSTOM0.b = Höhe über dem Gelände (größtes FloorY, Keller darunter = 0) in 0,1 m (bis 25,5 m), für Spritzwasser nur am Sockel,
    /// CUSTOM0.a = Abstand unter der nächsten Abtropfkante in 0,1 m (255 = keine).</summary>
    public void Markiere(MeshBuilder b, int from, byte haus)
    {
        b.C0 ??= new List<byte>(b.Count * 4);
        var c0 = b.C0;
        if (c0.Count > from * 4) c0.RemoveRange(from * 4, c0.Count - from * 4);
        while (c0.Count < from * 4) c0.Add(0);
        c0.EnsureCapacity(b.Count * 4);
        var V = b.V; var N = b.N;
        bool mitBoden = _boden != float.MinValue;
        // je Dreieck einheitlich (Flächenmitte), damit eine Fläche nicht halb außen, halb innen ist
        if (_ohneFeld)
        {
            for (int i = from; i < b.Count; i++)
            {
                int hy0 = mitBoden ? (int)MathF.Round((V[i].Y - _boden) * 10f) : 0;
                c0.Add(255); c0.Add(haus); c0.Add((byte)Math.Clamp(hy0, 0, 255)); c0.Add(255);
            }
            return;
        }
        _kante ??= BaueKanten();
        for (int i = from; i < b.Count; i += 3)
        {
            int k = Math.Min(3, b.Count - i);
            Vector3 m = V[i], nn = N[i];
            if (k == 3) { m = (m + V[i + 1] + V[i + 2]) * (1f / 3f); nn += N[i + 1] + N[i + 2]; }
            // Hauptachse ohne Vektor-Hilfen (Hausbau im Hauptfaden, Regel R)
            float ax = MathF.Abs(nn.X), ay = MathF.Abs(nn.Y), az = MathF.Abs(nn.Z);
            int achse = ax >= ay && ax >= az ? 0 : ay >= az ? 1 : 2;
            float nv = achse == 0 ? nn.X : achse == 1 ? nn.Y : nn.Z;
            int sg = nv >= 0 ? 1 : -1;
            float h = 0.5f * sg;
            int cx = (int)MathF.Floor(m.X + (achse == 0 ? h : 0f)) - _min.X;
            int cy = (int)MathF.Floor(m.Y + (achse == 1 ? h : 0f)) - _min.Y;
            int cz = (int)MathF.Floor(m.Z + (achse == 2 ? h : 0f)) - _min.Z;
            bool au = (uint)cx >= (uint)_nx || (uint)cy >= (uint)_ny || (uint)cz >= (uint)_nz
                      || (_f[(cy * _nz + cz) * _nx + cx] & (2 << (achse * 2 + (sg > 0 ? 1 : 0)))) != 0;
            float kante = float.NaN;
            if (au && achse != 1)
            {
                // Zelle hinter der Fläche = vor der Fläche minus eine Zelle in Normalenrichtung
                int bx = cx - (achse == 0 ? sg : 0), bz = cz - (achse == 2 ? sg : 0);
                if ((uint)bx < (uint)_nx && (uint)cy < (uint)_ny && (uint)bz < (uint)_nz)
                {
                    int kk = _kante[((cy * _nz + bz) * _nx + bx) * 4 + (achse == 0 ? 0 : 2) + (sg > 0 ? 1 : 0)];
                    if (kk >= 0) kante = _min.Y + cy + kk;
                }
            }
            byte r = au ? (byte)255 : (byte)0;
            bool ohneKante = float.IsNaN(kante);
            for (int j = 0; j < k; j++)
            {
                float vy = V[i + j].Y;
                int hy = mitBoden ? (int)MathF.Round((vy - _boden) * 10f) : 0;
                int ka = ohneKante ? 255 : Math.Clamp((int)MathF.Round((kante - vy) * 10f), 0, 254);
                c0.Add(r); c0.Add(haus); c0.Add((byte)Math.Clamp(hy, 0, 255)); c0.Add((byte)ka);
            }
        }
    }
}
