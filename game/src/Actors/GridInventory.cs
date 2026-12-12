using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Actors;

/// <summary>
/// Rasterinventar (Master v19 S19.2, Lord 11.12.): Jeder Stapel belegt B×H Felder, Drehen mit R, Platzieren und Stapeln.
/// Reine Logik ohne Grafik. Größen aus data/rastergroessen.json, sonst nach Masse. Die freigeschalteten Reihen kommen aus der Ausrüstung (S19.3).
/// </summary>
public sealed class GridInventory
{
    public sealed class Placed
    {
        public string Id; public int N, X, Y; public bool Rot;
        public int W, H;   // belegte Felder inkl. Drehung
    }

    public readonly int Width;
    public int MaxRows;
    /// <summary>Freigeschaltete Reihen (Taschen = Grundwert, Rucksack/Weste/Taschen erweitern, S19.3).</summary>
    public int Rows { get; private set; }
    public readonly List<Placed> Stacks = new();

    private static readonly Dictionary<string, (int b, int h, int stapel)> Sizes = new();
    static GridInventory()
    {
        var asm = typeof(GridInventory).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("rastergroessen.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        using var doc = JsonDocument.Parse(s);
        foreach (var p in doc.RootElement.GetProperty("groessen").EnumerateObject())
            Sizes[p.Name] = (p.Value.GetProperty("b").GetInt32(), p.Value.GetProperty("h").GetInt32(), p.Value.GetProperty("stapel").GetInt32());
    }

    public GridInventory(int width = 8, int baseRows = 2, int maxRows = 12) { Width = width; Rows = baseRows; MaxRows = maxRows; }

    /// <summary>Größe in Feldern (b, h) und Stapelgrenze; ohne Eintrag nach Masse: bis 0,5 kg 1×1, bis 1,5 kg 1×2, sonst 2×2; Stapelgrenze wie die Fächeransicht.</summary>
    public static (int b, int h, int stapel) SizeOf(string id)
    {
        if (Sizes.TryGetValue(id, out var s)) return Inventory.IsDurable(id) ? (s.b, s.h, 1) : s;
        float m = Inventory.Defs.TryGetValue(id, out var d) ? d.Mass : 1f;
        bool dur = Inventory.IsDurable(id);
        int stapel = dur ? 1 : id is "naegel" ? 500 : id.StartsWith("bau_") ? 25 : m >= 4f ? 5 : m >= 1f ? 50 : 100;   // wie die bisherige Fächeransicht (UiItems.Stack)
        return m <= 0.5f ? (1, 1, stapel) : m <= 1.5f ? (1, 2, stapel) : (2, 2, stapel);
    }

    public int Count(string id) => Stacks.Where(p => p.Id == id).Sum(p => p.N);
    public Placed At(int x, int y) => Stacks.FirstOrDefault(p => x >= p.X && x < p.X + p.W && y >= p.Y && y < p.Y + p.H);

    public bool Fits(int w, int h, int x, int y, Placed ignore = null)
    {
        if (x < 0 || y < 0 || x + w > Width || y + h > Rows) return false;
        foreach (var p in Stacks) if (p != ignore && x < p.X + p.W && x + w > p.X && y < p.Y + p.H && y + h > p.Y) return false;
        return true;
    }

    /// <summary>Reihen setzen (Ausrüstung ändert sich). Verkleinern geht nur, wenn unten nichts liegt; liefert false und lässt alles, wie es ist.</summary>
    public bool SetRows(int rows)
    {
        rows = Math.Clamp(rows, 1, MaxRows);
        if (Stacks.Any(p => p.Y + p.H > rows)) return false;
        Rows = rows; return true;
    }

    /// <summary>An bestimmter Stelle ablegen (Ziehen mit der Maus). Auf gleichen Gegenstand gelegt wird gestapelt, Rest bleibt zurück (Rückgabe = nicht untergebrachte Menge).</summary>
    public int Place(string id, int n, int x, int y, bool rot)
    {
        var (b, h, max) = SizeOf(id); int w = rot ? h : b, hh = rot ? b : h;
        var hit = At(x, y);
        if (hit != null && hit.Id == id) { int add = Math.Min(n, max - hit.N); hit.N += add; return n - add; }
        if (!Fits(w, hh, x, y)) return n;
        int put = Math.Min(n, max);
        Stacks.Add(new Placed { Id = id, N = put, X = x, Y = y, Rot = rot, W = w, H = hh });
        return n - put;
    }

    /// <summary>Automatisch ablegen: erst auf vorhandene Stapel, dann auf den ersten freien Platz, beide Drehungen. Rückgabe = nicht untergebrachte Menge.</summary>
    public int Add(string id, int n)
    {
        var (b, h, max) = SizeOf(id);
        foreach (var p in Stacks.Where(p => p.Id == id && p.N < max)) { int add = Math.Min(n, max - p.N); p.N += add; n -= add; if (n == 0) return 0; }
        while (n > 0)
        {
            bool done = false;
            for (int y = 0; y < Rows && !done; y++)
                for (int x = 0; x < Width && !done; x++)
                    foreach (bool rot in b == h ? new[] { false } : new[] { false, true })
                    {
                        int w = rot ? h : b, hh = rot ? b : h;
                        if (!Fits(w, hh, x, y)) continue;
                        int put = Math.Min(n, max);
                        Stacks.Add(new Placed { Id = id, N = put, X = x, Y = y, Rot = rot, W = w, H = hh });
                        n -= put; done = true; break;
                    }
            if (!done) return n;
        }
        return 0;
    }

    public bool Remove(string id, int n)
    {
        if (Count(id) < n) return false;
        foreach (var p in Stacks.Where(p => p.Id == id).OrderBy(p => p.N).ToList())
        {
            int t = Math.Min(n, p.N); p.N -= t; n -= t;
            if (p.N == 0) Stacks.Remove(p);
            if (n == 0) break;
        }
        return true;
    }

    /// <summary>Stapel verschieben und/oder drehen (R). Auf einen gleichen Stapel gezogen wird zusammengeführt. Gibt false zurück, wenn es nicht passt (dann bleibt alles).</summary>
    public bool Move(Placed p, int x, int y, bool rot)
    {
        var (b, h, max) = SizeOf(p.Id); int w = rot ? h : b, hh = rot ? b : h;
        var hit = At(x, y);
        if (hit != null && hit != p && hit.Id == p.Id)
        {
            int add = Math.Min(p.N, max - hit.N); if (add <= 0) return false;
            hit.N += add; p.N -= add; if (p.N == 0) Stacks.Remove(p); return true;
        }
        if (!Fits(w, hh, x, y, p)) return false;
        p.X = x; p.Y = y; p.Rot = rot; p.W = w; p.H = hh; return true;
    }

    public bool Rotate(Placed p) => Move(p, p.X, p.Y, !p.Rot);
}
