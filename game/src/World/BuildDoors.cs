using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>Bewegung eines Öffnungsblocks.</summary>
public enum DoorMotion : byte { Drehtuer, Doppeltuer, Luke, Fest, Sektionaltor, Fluegeltor, Schiebetor, Stalltuer }

/// <summary>Öffnungsblock (M2-27h, Lord 8.12.: Öffnungen aus ganzen Blöcken wie im Vorbild): belegt W × H ganze Zellen (Luke: liegend W × 1 × 1).</summary>
public sealed record DoorDef(string Key, string Name, int W, int H, DoorMotion Motion, float Thick, int Units, float HandleY);

/// <summary>
/// Baubare Türen, Luken, Glasblöcke und Tore. Das Blatt füllt die Blockfläche (Fuge 0), liegt am Zellrand und dreht innerhalb
/// der eigenen Zellen. Kollision ist immer der Blattquader (zu und offen), nie die ganze Zelle. Lokale Koordinaten:
/// x entlang der Breite (0…W), y nach oben (0…H), z in die Tiefe (0…1); Lage rot 0–3 dreht um die Hochachse.
/// </summary>
public static class BuildDoors
{
    public static readonly DoorDef[] All =
    {
        new("tuer_1x2", "Tür 1 × 2", 1, 2, DoorMotion.Drehtuer, 0.05f, 4, 1.02f),
        new("doppeltuer_2x2", "Doppeltür 2 × 2", 2, 2, DoorMotion.Doppeltuer, 0.05f, 8, 1.02f),
        new("luke_1x1", "Luke 1 × 1 (liegend)", 1, 1, DoorMotion.Luke, 0.05f, 2, 0f),
        new("glas_1x1", "Glasblock 1 × 1", 1, 1, DoorMotion.Fest, 0.015f, 1, 0f),
        new("garagentor_3x3", "Garagentor 3 × 3", 3, 3, DoorMotion.Sektionaltor, 0.08f, 12, 1.02f),
        // ländliche Öffnungen (Lord 8.12. 15:09, Anfrage POI-Bauer Bauernhof): Flügel schlagen nach außen (z < 0) und liegen offen quer vor der Wand,
        // das Schiebetor hängt außen vor der Wand und läuft zur Seite; die Fläche davor muss frei sein (BaseBuilder reserviert sie)
        new("scheunentor_4x3", "Scheunentor 4 × 3", 4, 3, DoorMotion.Fluegeltor, 0.08f, 16, 1.02f),
        new("scheunentor_5x3", "Scheunentor 5 × 3", 5, 3, DoorMotion.Fluegeltor, 0.08f, 20, 1.02f),
        new("schiebetor_4x3", "Schiebetor 4 × 3", 4, 3, DoorMotion.Schiebetor, 0.08f, 16, 1.02f),
        new("hoftor_3x1", "Hoftor 3 × 1", 3, 1, DoorMotion.Fluegeltor, 0.05f, 3, 0f),
        new("hoftor_4x1", "Hoftor 4 × 1", 4, 1, DoorMotion.Fluegeltor, 0.05f, 4, 0f),
        new("stalltuer_1x2", "Stalltür 1 × 2 (geteilt)", 1, 2, DoorMotion.Stalltuer, 0.05f, 4, 1.02f),
    };

    /// <summary>Teilung der Stalltür: Unterteil 0 … 1,1 m, Oberteil darüber (Klinke 1,02 m am Unterteil).</summary>
    public const float StallSplit = 1.1f;
    /// <summary>Blätter dieses Öffnungsblocks dürfen (offen oder geschlossen) vor die eigenen Zellen ragen.</summary>
    public static bool Outside(DoorDef d) => d.Motion is DoorMotion.Fluegeltor or DoorMotion.Schiebetor;
    /// <summary>Zustand als Bitmaske je Blatt: Stalltür Bit 0 Unterteil, Bit 1 Oberteil; sonst 0 = zu, 3 = offen.</summary>
    public static int Mask(DoorDef d, bool open, int halves) => d.Motion == DoorMotion.Stalltuer ? halves & 3 : open ? 3 : 0;

    /// <summary>Ohne Zuteilung (Vorschau je Bild, P2-2): Schleife statt LINQ mit Abschluss.</summary>
    public static DoorDef Find(string key)
    {
        if (key == null) return null;
        foreach (var d in All) if (d.Key == key) return d;
        return null;
    }
    public static bool Opens(DoorDef d) => d.Motion != DoorMotion.Fest;

    /// <summary>Blattquader in lokalen Koordinaten (Ankerzelle = Ursprung).</summary>
    public static List<(Vector3 min, Vector3 max)> Leaves(DoorDef d, bool open) => Leaves(d, open ? 3 : 0);

    public static List<(Vector3 min, Vector3 max)> Leaves(DoorDef d, int mask)
    {
        bool open = mask != 0;
        float t = d.Thick, W = d.W, H = d.H;
        var l = new List<(Vector3, Vector3)>();
        switch (d.Motion)
        {
            case DoorMotion.Drehtuer:
                // Angel links am Zellrand z = 0; offen steht das Blatt quer an der linken Laibung, innerhalb der Zelle
                l.Add(open ? (new Vector3(0, 0, 0), new Vector3(t, H, 1)) : (new Vector3(0, 0, 0), new Vector3(W, H, t)));
                break;
            case DoorMotion.Doppeltuer:
                if (open) { l.Add((new Vector3(0, 0, 0), new Vector3(t, H, 1))); l.Add((new Vector3(W - t, 0, 0), new Vector3(W, H, 1))); }
                else { l.Add((new Vector3(0, 0, 0), new Vector3(W / 2, H, t))); l.Add((new Vector3(W / 2, 0, 0), new Vector3(W, H, t))); }
                break;
            case DoorMotion.Luke:
                // liegt bündig unter der Zellendecke, klappt an der Kante z = 0 hoch
                l.Add(open ? (new Vector3(0, 0, 0), new Vector3(W, 1, t)) : (new Vector3(0, 1 - t, 0), new Vector3(W, 1, 1)));
                break;
            case DoorMotion.Fest:
                l.Add((new Vector3(0, 0, 0.5f - t / 2), new Vector3(W, H, 0.5f + t / 2)));   // Scheibe mittig
                break;
            case DoorMotion.Sektionaltor:
                // fährt unter die Decke: offen liegt das Tor waagrecht in der obersten Zelle
                l.Add(open ? (new Vector3(0, H - t, 0), new Vector3(W, H, 1)) : (new Vector3(0, 0, 0), new Vector3(W, H, t)));
                break;
            case DoorMotion.Fluegeltor:
                // zwei Flügel, Angeln an den Außenkanten, schlagen nach außen auf und stehen offen quer vor der Wand (z −W/2 … 0)
                if (open) { l.Add((new Vector3(0, 0, -W / 2), new Vector3(t, H, 0))); l.Add((new Vector3(W - t, 0, -W / 2), new Vector3(W, H, 0))); }
                else { l.Add((new Vector3(0, 0, 0), new Vector3(W / 2, H, t))); l.Add((new Vector3(W / 2, 0, 0), new Vector3(W, H, t))); }
                break;
            case DoorMotion.Schiebetor:
                // hängt außen vor der Wand (z −t … 0) und läuft zur Seite (+x) neben die Öffnung
                l.Add(open ? (new Vector3(W, 0, -t), new Vector3(2 * W, H, 0)) : (new Vector3(0, 0, -t), new Vector3(W, H, 0)));
                break;
            case DoorMotion.Stalltuer:
                // Unter- und Oberteil schlagen einzeln wie eine Drehtür nach innen
                l.Add((mask & 1) != 0 ? (new Vector3(0, 0, 0), new Vector3(t, StallSplit, 1)) : (new Vector3(0, 0, 0), new Vector3(W, StallSplit, t)));
                l.Add((mask & 2) != 0 ? (new Vector3(0, StallSplit, 0), new Vector3(t, H, 1)) : (new Vector3(0, StallSplit, 0), new Vector3(W, H, t)));
                break;
        }
        return l;
    }

    /// <summary>Griffe (Klinke auf HandleY, MASSSTAB Liste M 1,00–1,05 m) als kleine Quader am Blatt, Zellseite z &gt; t.</summary>
    public static List<(Vector3 min, Vector3 max)> Handles(DoorDef d, bool open) => Handles(d, open ? 3 : 0);

    public static List<(Vector3 min, Vector3 max)> Handles(DoorDef d, int mask)
    {
        bool open = mask != 0;
        var l = new List<(Vector3, Vector3)>();
        float t = d.Thick, y = d.HandleY, W = d.W;
        if (y <= 0) return l;
        (Vector3, Vector3) Q(float x0, float x1, float z0, float z1) => (new Vector3(x0, y - 0.015f, z0), new Vector3(x1, y + 0.015f, z1));
        switch (d.Motion)
        {
            case DoorMotion.Drehtuer: l.Add(open ? Q(t, t + 0.06f, 0.8f, 0.92f) : Q(W - 0.2f, W - 0.08f, t, t + 0.06f)); break;
            case DoorMotion.Doppeltuer:
                if (open) { l.Add(Q(t, t + 0.06f, 0.8f, 0.92f)); l.Add(Q(W - t - 0.06f, W - t, 0.8f, 0.92f)); }
                else { l.Add(Q(W / 2 - 0.2f, W / 2 - 0.08f, t, t + 0.06f)); l.Add(Q(W / 2 + 0.08f, W / 2 + 0.2f, t, t + 0.06f)); }
                break;
            case DoorMotion.Sektionaltor:
                // offen hängt der Griff unter der Vorderkante des hochgefahrenen Tors: gleiche Teilezahl in beiden Lagen (Umformen statt Neuanlegen)
                l.Add(open ? (new Vector3(W / 2 - 0.15f, d.H - t - 0.05f, 0.85f), new Vector3(W / 2 + 0.15f, d.H - t, 0.95f)) : Q(W / 2 - 0.15f, W / 2 + 0.15f, t, t + 0.05f));
                break;
            case DoorMotion.Fluegeltor:
                // Griff innen an jedem Flügel nahe der Mittelfuge; offen an der freien Flügelkante
                if (open) { l.Add(Q(t, t + 0.06f, -W / 2 + 0.08f, -W / 2 + 0.2f)); l.Add(Q(W - t - 0.06f, W - t, -W / 2 + 0.08f, -W / 2 + 0.2f)); }
                else { l.Add(Q(W / 2 - 0.2f, W / 2 - 0.08f, t, t + 0.06f)); l.Add(Q(W / 2 + 0.08f, W / 2 + 0.2f, t, t + 0.06f)); }
                break;
            case DoorMotion.Schiebetor: l.Add(open ? Q(W + 0.1f, W + 0.25f, -t - 0.06f, -t) : Q(0.1f, 0.25f, -t - 0.06f, -t)); break;
            case DoorMotion.Stalltuer: l.Add((mask & 1) != 0 ? Q(t, t + 0.06f, 0.8f, 0.92f) : Q(W - 0.2f, W - 0.08f, t, t + 0.06f)); break;
        }
        return l;
    }

    /// <summary>Lokalen Punkt (x, z) um die Ankerzelle drehen; Zellen bleiben im Raster.</summary>
    public static Vector3 Rot(Vector3 p, int rot) => (rot & 3) switch
    {
        1 => new Vector3(1 - p.Z, p.Y, p.X),
        2 => new Vector3(1 - p.X, p.Y, 1 - p.Z),
        3 => new Vector3(p.Z, p.Y, 1 - p.X),
        _ => p,
    };

    public static (Vector3 min, Vector3 max) RotBox((Vector3 min, Vector3 max) b, int rot)
    {
        var a = Rot(b.min, rot); var c = Rot(b.max, rot);
        return (new Vector3(MathF.Min(a.X, c.X), MathF.Min(a.Y, c.Y), MathF.Min(a.Z, c.Z)), new Vector3(MathF.Max(a.X, c.X), MathF.Max(a.Y, c.Y), MathF.Max(a.Z, c.Z)));
    }

    /// <summary>Belegter Zellbereich ohne Zuteilung (Vorschau je Bild, P2-2): untere Ecke einschließlich, obere ausschließlich.</summary>
    public static ((int x, int y, int z) lo, (int x, int y, int z) hi) Bounds(DoorDef d, (int x, int y, int z) a, int rot)
    {
        var (mn, mx) = RotBox((Vector3.Zero, new Vector3(d.W, d.Motion == DoorMotion.Luke ? 1 : d.H, 1)), rot);
        int R(float v) => (int)MathF.Round(v);
        return ((a.x + R(mn.X), a.y + R(mn.Y), a.z + R(mn.Z)), (a.x + R(mx.X), a.y + R(mx.Y), a.z + R(mx.Z)));
    }

    /// <summary>Zellreihe vor der Wand, die ein geschlossenes Schiebetor braucht (lokal z −1 … 0), ohne Zuteilung (Vorschau je Bild, P2-2).
    /// Leer (lo == hi) für alle anderen Arten: geschlossene Flügeltore liegen in den eigenen Zellen.</summary>
    public static ((int x, int y, int z) lo, (int x, int y, int z) hi) FrontBounds(DoorDef d, (int x, int y, int z) a, int rot)
    {
        if (d.Motion != DoorMotion.Schiebetor) return (a, a);
        var (mn, mx) = RotBox((new Vector3(0, 0, -1), new Vector3(d.W, d.H, 0)), rot);
        int R(float v) => (int)MathF.Round(v);
        return ((a.x + R(mn.X), a.y + R(mn.Y), a.z + R(mn.Z)), (a.x + R(mx.X), a.y + R(mx.Y), a.z + R(mx.Z)));
    }

    public static bool Covers(DoorDef d, (int x, int y, int z) a, int rot, (int x, int y, int z) c)
    {
        var (lo, hi) = Bounds(d, a, rot);
        return c.x >= lo.x && c.x < hi.x && c.y >= lo.y && c.y < hi.y && c.z >= lo.z && c.z < hi.z;
    }

    /// <summary>Alle belegten Zellen (Ankerzelle zuerst).</summary>
    public static IEnumerable<(int x, int y, int z)> Cells(DoorDef d, (int x, int y, int z) a, int rot)
    {
        for (int i = 0; i < d.W; i++)
            for (int j = 0; j < (d.Motion == DoorMotion.Luke ? 1 : d.H); j++)
            {
                var p = Rot(new Vector3(i + 0.5f, j + 0.5f, 0.5f), rot);
                yield return (a.x + (int)MathF.Floor(p.X), a.y + (int)MathF.Floor(p.Y), a.z + (int)MathF.Floor(p.Z));
            }
    }

    /// <summary>Blattquader in Weltkoordinaten.</summary>
    public static IEnumerable<(Vector3 min, Vector3 max)> WorldLeaves(DoorDef d, (int x, int y, int z) a, int rot, bool open) => WorldLeaves(d, a, rot, open ? 3 : 0);
    public static IEnumerable<(Vector3 min, Vector3 max)> WorldLeaves(DoorDef d, (int x, int y, int z) a, int rot, int mask)
    {
        var o = new Vector3(a.x, a.y, a.z) * BaseBuilder.Cell;
        foreach (var b in Leaves(d, mask)) { var r = RotBox(b, rot); yield return (o + r.min, o + r.max); }
    }

    public static IEnumerable<(Vector3 min, Vector3 max)> WorldHandles(DoorDef d, (int x, int y, int z) a, int rot, bool open) => WorldHandles(d, a, rot, open ? 3 : 0);
    public static IEnumerable<(Vector3 min, Vector3 max)> WorldHandles(DoorDef d, (int x, int y, int z) a, int rot, int mask)
    {
        var o = new Vector3(a.x, a.y, a.z) * BaseBuilder.Cell;
        foreach (var b in Handles(d, mask)) { var r = RotBox(b, rot); yield return (o + r.min, o + r.max); }
    }

    /// <summary>Zellen außerhalb der eigenen, in die Blätter im Zustand mask ragen (Flügel- und Schiebetore). Müssen frei sein.</summary>
    public static List<(int x, int y, int z)> SwingCells(DoorDef d, (int x, int y, int z) a, int rot, int mask)
    {
        var l = new List<(int, int, int)>();
        if (!Outside(d)) return l;
        var own = Cells(d, a, rot).ToHashSet();
        foreach (var (mn, mx) in WorldLeaves(d, a, rot, mask))
        {
            const float e = 0.001f;
            for (int x = (int)MathF.Floor(mn.X + e); x <= (int)MathF.Floor(mx.X - e); x++)
                for (int y = (int)MathF.Floor(mn.Y + e); y <= (int)MathF.Floor(mx.Y - e); y++)
                    for (int z = (int)MathF.Floor(mn.Z + e); z <= (int)MathF.Floor(mx.Z - e); z++)
                        if (!own.Contains((x, y, z)) && !l.Contains((x, y, z))) l.Add((x, y, z));
        }
        return l;
    }
}
