using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Endgrafik Stufe 6 (Master v19 04a „gealterte Oberflächen“, Nachtrag M Z5/Z6, Gebäude-Prompt Q4 „Alterung nach Ursache“):
/// erkennt, welche Flächen eines Gebäudes außen liegen, damit der Blockshader Wetterspuren (Regenläufer, Spritzwasser am Sockel,
/// Moos) nur außen zeichnet. Der Shader selbst weiß das nicht (Lords PC-Fund 0.40: Läufer innen wie ein Vorhang).
/// Verfahren: belegte 1-m-Zellen aller tragenden Teile; ein Punkt eine halbe Zelle vor der Fläche ist außen, wenn ein Strahl in
/// Flächenrichtung aus der Hülle aller Teile austritt, ohne eine belegte Zelle zu treffen. Ergebnis je (Zelle, Richtung) gepuffert.
/// Nur Optik (CUSTOM0.r), kein Einfluss auf Welt, Kollision oder Hash.
/// </summary>
public sealed class AussenFlaechen
{
    private readonly HashSet<Vector3I> _voll = new();
    private readonly Dictionary<(Vector3I, int), bool> _puffer = new();
    private Vector3I _min = new(int.MaxValue, int.MaxValue, int.MaxValue), _max = new(int.MinValue, int.MinValue, int.MinValue);

    private float _boden = float.MaxValue;   // Geländehöhe am Haus: kleinstes Piece.FloorY (dort landen Trümmer = Boden)
    public int Zellen => _voll.Count;
    public int Strahlen { get; private set; }

    public AussenFlaechen(IReadOnlyList<Piece> pieces)
    {
        foreach (var p in pieces)
        {
            if (!p.Alive || p.Detail || p.Kind == PieceKind.Rubble) continue;
            _boden = MathF.Min(_boden, p.FloorY);
            if (p.Kind == PieceKind.Shaped) { Belege(new Vector3I(Mathf.FloorToInt(p.CellOrigin.X), Mathf.FloorToInt(p.CellOrigin.Y), Mathf.FloorToInt(p.CellOrigin.Z))); continue; }
            if (p.Yaw != 0f || p.Pitch != 0f) continue;   // gedrehte Kästen (Brücken, Leitplanken) gehören zu keiner Hausfläche
            // Kasten: jede Zelle, deren Mitte im Kasten liegt (dünne Wände < 1 m belegen ihre Zellreihe über die Mitte)
            var lo = p.C - p.S * 0.5f; var hi = p.C + p.S * 0.5f;
            int x0 = Mathf.FloorToInt(lo.X + 0.01f), x1 = Mathf.CeilToInt(hi.X - 0.01f) - 1;
            int y0 = Mathf.FloorToInt(lo.Y + 0.01f), y1 = Mathf.CeilToInt(hi.Y - 0.01f) - 1;
            int z0 = Mathf.FloorToInt(lo.Z + 0.01f), z1 = Mathf.CeilToInt(hi.Z - 0.01f) - 1;
            if ((long)(x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 20000) continue;   // Gelände-/Sockelplatten
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) Belege(new Vector3I(x, y, z));
        }
    }

    private void Belege(Vector3I c)
    {
        _voll.Add(c);
        _min = new Vector3I(Math.Min(_min.X, c.X), Math.Min(_min.Y, c.Y), Math.Min(_min.Z, c.Z));
        _max = new Vector3I(Math.Max(_max.X, c.X), Math.Max(_max.Y, c.Y), Math.Max(_max.Z, c.Z));
    }

    /// <summary>Liegt die Fläche am Punkt <paramref name="p"/> mit Normale <paramref name="n"/> außen? Schräge Normalen nehmen die Hauptachse.</summary>
    public bool Aussen(Vector3 p, Vector3 n)
    {
        if (_voll.Count == 0) return true;
        var a = n.Abs();
        int achse = a.X >= a.Y && a.X >= a.Z ? 0 : a.Y >= a.Z ? 1 : 2;
        float s = n[achse] >= 0 ? 1f : -1f;
        int dir = achse * 2 + (s > 0 ? 1 : 0);
        var schritt = Vector3I.Zero; schritt[achse] = (int)s;
        var q = p; q[achse] += s * 0.5f;
        var c = new Vector3I(Mathf.FloorToInt(q.X), Mathf.FloorToInt(q.Y), Mathf.FloorToInt(q.Z));
        if (_puffer.TryGetValue((c, dir), out bool r)) return r;
        Strahlen++;
        r = true;
        for (var z = c; z.X >= _min.X && z.Y >= _min.Y && z.Z >= _min.Z && z.X <= _max.X && z.Y <= _max.Y && z.Z <= _max.Z; z += schritt)
            if (_voll.Contains(z)) { r = false; break; }
        _puffer[(c, dir)] = r;
        return r;
    }

    /// <summary>Schreibt für die Punkte ab <paramref name="from"/>: CUSTOM0.r = 255 außen / 0 innen, CUSTOM0.g = Haus,
    /// CUSTOM0.b = Höhe über dem Gelände (kleinstes FloorY) in 0,1 m (bis 25,5 m), für Spritzwasser nur am Sockel.</summary>
    public void Markiere(MeshBuilder b, int from, byte haus)
    {
        b.C0 ??= new List<byte>(b.Count * 4);
        if (b.C0.Count > from * 4) b.C0.RemoveRange(from * 4, b.C0.Count - from * 4);
        while (b.C0.Count < from * 4) b.C0.Add(0);
        // je Dreieck einheitlich (Flächenmitte), damit eine Fläche nicht halb außen, halb innen ist
        for (int i = from; i < b.Count; i += 3)
        {
            int k = Math.Min(3, b.Count - i);
            var m = Vector3.Zero; var nn = Vector3.Zero;
            for (int j = 0; j < k; j++) { m += b.V[i + j]; nn += b.N[i + j]; }
            m /= k;
            byte r = Aussen(m, nn) ? (byte)255 : (byte)0;
            for (int j = 0; j < k; j++)
            {
                float hy = _voll.Count == 0 ? 0f : b.V[i + j].Y - _boden;
                b.C0.Add(r); b.C0.Add(haus); b.C0.Add((byte)Math.Clamp((int)MathF.Round(hy * 10f), 0, 255)); b.C0.Add(0);
            }
        }
    }
}
