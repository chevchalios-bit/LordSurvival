using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum VendKind { Getraenke, Vorrat, Notfall }

/// <summary>
/// Verkaufsautomat (Kapitel 09 Handel, M5-03): an Hauswänden in Orten und an der Raststätte.
/// Tag und Nacht bedienbar (Notstrom aus eigener Batterie), nimmt Tauschmarken, teurer als Händler, kauft nichts an,
/// wird nie aufgefüllt. Mit schwerem Werkzeug aufbrechbar: der Rest fällt heraus, aber es ist laut.
/// </summary>
public sealed class VendingMachine
{
    public int Id, Settlement;
    public VendKind Kind;
    public Vector3 Pos;     // Mitte der Grundfläche
    public float Yaw;       // Front zeigt nach (sin Yaw, cos Yaw)
    public Dictionary<string, int> Initial = new();
    public Vector2 P2 => new(Pos.X, Pos.Z);
}

/// <summary>Zustand eines Automaten (gespeichert).</summary>
public sealed class VendState
{
    public Dictionary<string, int> Stock = new();
    public bool Broken;
}

public static class Vending
{
    public const float PriceFactor = 1.4f;
    public const float BreakNoise = 45f;
    public static readonly string[] Tools = { "vorschlaghammer", "spitzhacke", "rohr" };
    public static string KindName(VendKind k) => k switch { VendKind.Getraenke => "Getränkeautomat", VendKind.Vorrat => "Vorratsautomat", _ => "Notfallautomat" };
    public static int Price(string id) => Math.Max(1, (int)MathF.Round(Trade.Value[id] * PriceFactor));

    public static VendState NewState(VendingMachine m) => new() { Stock = new Dictionary<string, int>(m.Initial) };

    public static string Buy(VendState st, Inventory inv, string id)
    {
        if (st.Broken) return "aufgebrochen und leer";
        if (!st.Stock.TryGetValue(id, out int left) || left <= 0) return "Fach leer";
        int price = Price(id);
        if (inv.Count(Trade.Currency) < price) return $"zu wenig Marken ({inv.Count(Trade.Currency)} von {price})";
        inv.Take(Trade.Currency, price); inv.Add(id, 1);
        st.Stock[id] = left - 1;
        return null;
    }

    /// <summary>Aufbrechen: braucht schweres Werkzeug; gibt den ganzen Rest heraus. Rückgabe: Anzahl Teile oder -1 ohne Werkzeug.</summary>
    public static int Break(VendState st, Inventory inv)
    {
        if (st.Broken) return 0;
        if (!Tools.Any(t => inv.Count(t) > 0)) return -1;
        int n = 0;
        foreach (var (id, k) in st.Stock) if (k > 0) { inv.Add(id, k); n += k; }
        st.Stock.Clear();
        st.Broken = true;
        return n;
    }

    private static Dictionary<string, int> Roll(VendKind k, Rng r)
    {
        var s = new Dictionary<string, int>();
        void Add(string id, int min, int max, double ch = 1) { if (r.Chance(ch)) s[id] = r.Int(min, max + 1); }
        switch (k)
        {
            case VendKind.Getraenke: Add("wasser", 3, 9); break;
            case VendKind.Vorrat: Add("konserve", 2, 7); Add("wasser", 1, 3, 0.5); break;
            default: Add("verband", 2, 5); Add("antibiotika", 1, 2, 0.4); Add("schiene", 1, 1, 0.3); break;
        }
        return s;
    }

    /// <summary>Automaten an Hauswänden neben der Tür: Kleinstadt 2, Ruinenstadt 3, Dorf mit Laden 1, Raststätte 2.</summary>
    public static void Place(WorldGen w, Rng r)
    {
        w.Vending.Clear();
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            int want = s.Type switch
            {
                SettlementType.Town => 2, SettlementType.City => 3, SettlementType.RestStop => 2,
                SettlementType.Village => s.Buildings.Any(b => b.Kind == BuildingKind.Shop) ? 1 : 0, _ => 0,
            };
            if (want == 0) continue;
            var cands = s.Buildings.Where(b => !b.Ruined && b.Kind is BuildingKind.Shop or BuildingKind.RestStop or BuildingKind.FireStation or BuildingKind.House or BuildingKind.Workshop or BuildingKind.CityBlock)
                .OrderBy(b => (b.Kind is BuildingKind.Shop or BuildingKind.RestStop ? 0 : 1) * 1000 + b.Center.DistanceTo(s.Pos)).Take(want * 4).ToList();
            int placed = 0;
            foreach (var b in cands)
            {
                if (placed >= want) break;
                var dd = b.DoorSide switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
                var side = new Vector2(-dd.Y, dd.X);
                float half = MathF.Abs(dd.X) * b.Size.X / 2 + MathF.Abs(dd.Y) * b.Size.Y / 2;
                float along = MathF.Abs(dd.X) * b.Size.Y / 2 + MathF.Abs(dd.Y) * b.Size.X / 2;
                foreach (float t in new[] { 2.2f, -2.2f, 3.4f, -3.4f })
                {
                    if (MathF.Abs(t - b.DoorOffset) < 1.6f || MathF.Abs(t + b.DoorOffset) < 1.6f || MathF.Abs(t) > along - 0.7f) continue;
                    var p = b.Center + dd * (half + 0.45f) + side * t;
                    if (w.Obstacles.Inside(p.X + dd.X * 0.4f, p.Y + dd.Y * 0.4f, 0.1f) || w.RoadMask(p.X, p.Y) > 0.6f || w.Slope(p.X, p.Y) > 0.3f) continue;
                    if (w.Traders.Any(x => x.P2.DistanceTo(p) < 5f) || w.Boards.Any(x => new Vector2(x.Pos.X, x.Pos.Z).DistanceTo(p) < 3f) || w.Vending.Any(x => x.P2.DistanceTo(p) < 6f)) continue;
                    var (vi, vj) = w.VertexOf(p.X, p.Y);
                    if (w.IsHole(vi, vj)) continue;
                    var kind = s.Type == SettlementType.RestStop ? (placed == 0 ? VendKind.Getraenke : VendKind.Vorrat)
                             : placed == 0 ? VendKind.Getraenke : placed == 1 ? VendKind.Vorrat : VendKind.Notfall;
                    if (s.Type == SettlementType.Village) kind = r.Chance(0.5) ? VendKind.Getraenke : VendKind.Vorrat;
                    var m = new VendingMachine
                    {
                        Id = w.Vending.Count, Settlement = si, Kind = kind,
                        Pos = new Vector3(p.X, w.TownPlan31 && b.BaseY - w.Height(p.X, p.Y) > 0.5f ? w.Height(p.X, p.Y) : MathF.Max(w.Height(p.X, p.Y), b.BaseY), p.Y),   // ab 3.1 am Hang: steht vor dem Sockel auf dem Gelände Yaw = MathF.Atan2(dd.X, dd.Y),
                    };
                    m.Initial = Roll(kind, r);
                    w.Vending.Add(m);
                    w.Obstacles.Add(new Rect2(p - new Vector2(0.5f, 0.5f), new Vector2(1f, 1f)), m.Pos.Y - 0.2f, m.Pos.Y + 1.9f);
                    placed++;
                    break;
                }
            }
        }
    }
}
