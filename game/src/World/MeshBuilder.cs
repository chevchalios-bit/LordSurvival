using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Baut Dreiecksnetze in verwalteten Listen auf (ohne SurfaceTool). Kann in Hintergrund-Threads laufen;
/// erst <see cref="Commit"/> erzeugt die Ressource und gehört auf den Hauptthread.
/// </summary>
public sealed class MeshBuilder
{
    public List<Vector3> V = new(), N = new();
    public List<Color> C = new();
    /// <summary>Optional UV2 (x = 1: frische Bruchfläche für den Blockshader, Lord 6.12. 15:48). Gilt für die ersten U2.Count Punkte, Rest 0.</summary>
    public List<Vector2> U2;
    /// <summary>Optional CUSTOM0 (RGBA8 unorm, 4 Byte je Punkt): r Anstrich-ID, g Haus-Kennung, b Unterkante, a Alter (Block-Designer/TA 9.12.). Null = kein Kanal.</summary>
    public List<byte> C0;
    public int Count => _nurSumme || _abgegeben ? _zahl : V.Count;
    /// <summary>Platzhalter für ein unverändertes Netz (Wiederverwendung, Leistungsprüfer 18.12.): nur Prüfsumme und Punktzahl, keine Daten.
    /// Der Upload erkennt die gleiche Prüfsumme und lädt nichts; Daten werden nie gelesen.</summary>
    public static MeshBuilder Unveraendert(ulong pruef, int zahl) => new() { _nurSumme = true, _zahl = zahl, Pruefsumme = pruef };
    public bool NurSumme => _nurSumme;
    /// <summary>Für Werkbank-Baukästen (nur Hintergrund, nie hochgeladen): Inhalt leeren, Listengröße behalten.</summary>
    internal void Leeren() { V.Clear(); N.Clear(); C.Clear(); U2?.Clear(); C0?.Clear(); _fertig = null; }
    /// <summary>Platz für weitere n Punkte vorab (eine Vergrößerung statt vieler Verdopplungen).</summary>
    internal void Reserviere(int n) { V.EnsureCapacity(V.Count + n); N.EnsureCapacity(N.Count + n); C.EnsureCapacity(C.Count + n); U2?.EnsureCapacity(V.Count + n); }
    private bool _nurSumme, _abgegeben; private int _zahl;

    // Listen-Vorrat (Leistungsprüfer 18.12.: große Netzlisten liegen im Large Object Heap; jede neue löst früher eine volle
    // Speicherbereinigung aus, 40–57-ms-Bilder bei Raketen). Nach Vorbereiten stecken die Daten in Godot-Feldern, die Listen gehen zurück.
    // Runde 5 (dotnet-trace 18.12.): auch UV2 und CUSTOM0 gehen in den Vorrat (wuchsen vorher je Rakete in Verdopplungen neu, ~10 MB),
    // und Größen werden auf Stufen (×1,25) gerundet, damit eine Liste auch für einen anderen, etwas größeren Schlüssel passt.
    private static readonly List<(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<byte> c0)> _vorrat = new();
    private static long _vorratBytes;
    /// <summary>Obergrenze des Vorrats (Kapazität aller Listen in Byte).</summary>
    public static long VorratMax = 256L << 20;
    private static long Groesse(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u2, List<byte> c0)
        => (long)v.Capacity * 12 + (long)n.Capacity * 12 + (long)c.Capacity * 16 + (long)(u2?.Capacity ?? 0) * 8 + (c0?.Capacity ?? 0);
    internal static int VorratTreffer, VorratFehl, VorratZahl;
    /// <summary>Listen aus dem Vorrat für UV2/CUSTOM0, erst bei Bedarf als Kanal angelegt (null = Kanal fehlt, das ändert das Netzformat).</summary>
    private List<Vector2> _u2Rueck; private List<byte> _c0Rueck;

    /// <summary>UV2-Kanal anlegen (aus dem Vorrat oder mit Platz für alle reservierten Punkte), sonst den vorhandenen liefern.</summary>
    public List<Vector2> U2Holen()
    {
        if (U2 != null) return U2;
        U2 = _u2Rueck ?? new List<Vector2>(Math.Max(16, V.Capacity)); _u2Rueck = null;
        U2.EnsureCapacity(V.Capacity);
        return U2;
    }

    /// <summary>CUSTOM0-Kanal anlegen (4 Byte je Punkt), wie <see cref="U2Holen"/>.</summary>
    public List<byte> C0Holen()
    {
        if (C0 != null) return C0;
        C0 = _c0Rueck ?? new List<byte>(Math.Max(64, V.Capacity * 4)); _c0Rueck = null;
        C0.EnsureCapacity(V.Capacity * 4);
        return C0;
    }

    /// <summary>Größenstufe ≥ n (×1,25-Schritte ab 2048).</summary>
    private static int Stufe(int n)
    {
        double s = 2048; while (s < n) s *= 1.25; return (int)Math.Min(int.MaxValue / 16, Math.Ceiling(s));
    }

    /// <summary>Baukasten mit Listen aus dem Vorrat (kleinste, die n Punkte fasst), sonst neu mit Platz für n.</summary>
    internal static MeshBuilder AusVorrat(int n)
    {
        var b = new MeshBuilder();
        if (n < 2048) { if (n > 0) b.Reserviere(n); return b; }
        n = Stufe(n);
        lock (_vorrat)
        {
            int best = -1;
            for (int i = 0; i < _vorrat.Count; i++)
                if (_vorrat[i].v.Capacity >= n && (best < 0 || _vorrat[i].v.Capacity < _vorrat[best].v.Capacity)) best = i;
            if (best >= 0)
            {
                var (v, nn, c, u2, c0) = _vorrat[best]; _vorrat.RemoveAt(best); _vorratBytes -= Groesse(v, nn, c, u2, c0);
                b.V = v; b.N = nn; b.C = c; b._u2Rueck = u2; b._c0Rueck = c0; VorratTreffer++;
            }
            else VorratFehl++;
        }
        b.Reserviere(n);
        return b;
    }

    /// <summary>Nach Vorbereiten: Listen in den Vorrat geben; Count und hochladbare Felder bleiben. Danach keine Daten mehr lesen.</summary>
    internal void Abgeben()
    {
        if (_nurSumme || _abgegeben || _fertig == null) return;
        _zahl = V.Count; _abgegeben = true;
        InVorrat();
    }

    /// <summary>Nicht gebrauchter Baukasten (Schlüssel doch unverändert, Platzhalter statt Netz): Listen ohne Hochladen in den Vorrat.
    /// Danach ist der Baukasten leer und wird nicht mehr benutzt.</summary>
    internal void Verwerfen()
    {
        if (_nurSumme || _abgegeben) return;
        _abgegeben = true; _zahl = 0; _fertig = null;
        InVorrat();
    }

    private void InVorrat()
    {
        var (v, n, c, u2, c0) = (V, N, C, U2 ?? _u2Rueck, C0 ?? _c0Rueck);
        V = new(); N = new(); C = new(); U2 = null; C0 = null; _u2Rueck = null; _c0Rueck = null;
        if (v.Capacity < 2048) return;
        v.Clear(); n.Clear(); c.Clear(); u2?.Clear(); c0?.Clear();
        long g = Groesse(v, n, c, u2, c0);
        lock (_vorrat)
        {
            // voll: kleinere Einträge weichen (passen ohnehin selten), sonst bliebe der Vorrat mit zu kleinen Listen verstopft
            while (_vorratBytes + g > VorratMax && _vorrat.Count > 0)
            {
                int k = 0; for (int i = 1; i < _vorrat.Count; i++) if (_vorrat[i].v.Capacity < _vorrat[k].v.Capacity) k = i;
                if (_vorrat[k].v.Capacity >= v.Capacity) break;
                var e = _vorrat[k]; _vorrat.RemoveAt(k); _vorratBytes -= Groesse(e.v, e.n, e.c, e.u2, e.c0);
            }
            if (_vorratBytes + g > VorratMax) return;
            _vorrat.Add((v, n, c, u2, c0)); _vorratBytes += g; VorratZahl = _vorrat.Count;
        }
    }

    private static readonly Vector3[] Normals = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };

    public void Box(Vector3 c, Vector3 size, Color col, float yaw = 0f) => Box(c, size, col, yaw == 0f ? Basis.Identity : new Basis(Vector3.Up, yaw));

    public void Box(Vector3 c, Vector3 size, Color col, Basis basis)
    {
        var h = size * 0.5f;
        foreach (var n0 in Normals)
        {
            Vector3 a = MathF.Abs(n0.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            Vector3 b = n0.Cross(a);
            a = b.Cross(n0);
            Vector3 center = n0 * h;
            Vector3 ea = a * h, eb = b * h;
            Vector3 p0 = center - ea - eb, p1 = center + ea - eb, p2 = center + ea + eb, p3 = center - ea + eb;
            var nn = basis * n0;
            p0 = c + basis * p0; p1 = c + basis * p1; p2 = c + basis * p2; p3 = c + basis * p3;
            Add(p0, nn, col); Add(p2, nn, col); Add(p1, nn, col);
            Add(p0, nn, col); Add(p3, nn, col); Add(p2, nn, col);
        }
    }

    /// <summary>Dreieck; doppelseitig für Dachflächen, die auch von innen sichtbar sind.</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, bool twoSided)
    {
        var n = (c - a).Cross(b - a).Normalized();
        Add(a, n, col); Add(b, n, col); Add(c, n, col);
        if (twoSided) { Add(a, -n, col); Add(c, -n, col); Add(b, -n, col); }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, bool twoSided)
    {
        Tri(a, b, c, col, twoSided); Tri(a, c, d, col, twoSided);
    }

    /// <summary>CUSTOM0 für die Punkte ab <paramref name="from"/> bis zum Ende setzen (davor fehlende mit 0 auffüllen).</summary>
    public void Custom0(int from, byte r, byte g, byte b, byte a)
    {
        C0Holen();
        if (C0.Count > from * 4) C0.RemoveRange(from * 4, C0.Count - from * 4);
        while (C0.Count < from * 4) C0.Add(0);
        for (int i = from; i < V.Count; i++) { C0.Add(r); C0.Add(g); C0.Add(b); C0.Add(a); }
    }

    private void Add(Vector3 p, Vector3 n, Color c) { V.Add(p); N.Add(n); C.Add(c); }

    /// <summary>Prüfsumme über alle Kanäle (nach <see cref="Vorbereiten"/>): gleiches Netz = gleiche Summe, dann braucht es keinen neuen Upload.</summary>
    public ulong Pruefsumme { get; private set; }
    private Godot.Collections.Array _fertig;
    private Mesh.ArrayFormat _format;

    /// <summary>Darf im Hintergrund laufen (Mehrkern, Lord 17.12.): Kanäle auffüllen, Prüfsumme bilden und die Godot-Arrays bauen
    /// (Liste → Array → Packed-Array ist die große Kopie; im Hauptfaden bleibt nur AddSurfaceFromArrays).</summary>
    public void Vorbereiten()
    {
        if (_fertig != null || _nurSumme) return;
        if (U2 != null) { while (U2.Count < V.Count) U2.Add(Vector2.Zero); if (U2.Count > V.Count) U2.RemoveRange(V.Count, U2.Count - V.Count); }
        if (C0 != null) { while (C0.Count < V.Count * 4) C0.Add(0); if (C0.Count > V.Count * 4) C0.RemoveRange(V.Count * 4, C0.Count - V.Count * 4); }
        ulong h = 1469598103934665603UL;
        h = Summe(h, System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(V)));
        h = Summe(h, System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(N)));
        h = Summe(h, System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(C)));
        if (U2 != null) h = Summe(h ^ 0x55, System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(U2)));
        if (C0 != null) h = Summe(h ^ 0xAA, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(C0));
        Pruefsumme = h;
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        // direkt aus den Listen in Godot-Felder (ohne verwaltete Zwischenkopie je Kanal, Leistungsprüfer 18.12.)
        arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(V));
        arrays[(int)Mesh.ArrayType.Normal] = Variant.CreateFrom(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(N));
        arrays[(int)Mesh.ArrayType.Color] = Variant.CreateFrom(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(C));
        if (U2 != null) arrays[(int)Mesh.ArrayType.TexUV2] = Variant.CreateFrom(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(U2));
        if (C0 != null) arrays[(int)Mesh.ArrayType.Custom0] = Variant.CreateFrom(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(C0));
        _format = C0 != null ? (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift) : 0;
        _fertig = arrays;
    }

    private static ulong Summe(ulong h, ReadOnlySpan<byte> b)
    {
        var w = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ulong>(b);
        foreach (ulong x in w) h = (h ^ x) * 1099511628211UL;
        for (int i = w.Length * 8; i < b.Length; i++) h = (h ^ b[i]) * 1099511628211UL;
        return (h ^ (ulong)b.Length) * 1099511628211UL;
    }

    /// <summary>Nur auf dem Hauptthread aufrufen. Ohne vorheriges <see cref="Vorbereiten"/> geschieht das hier.</summary>
    public ArrayMesh Commit(Material m)
    {
        if (_nurSumme) throw new InvalidOperationException("Platzhalter ohne Daten kann nicht hochgeladen werden");
        Vorbereiten();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, _fertig, null, null, _format);
        mesh.SurfaceSetMaterial(0, m);
        return mesh;
    }
}
