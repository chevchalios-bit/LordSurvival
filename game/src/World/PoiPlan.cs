using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Zustand einer POI nach Master v18 01d: gut erhalten (fluchtartig verlassen), zerstört, völlig zerstört.</summary>
public enum PoiState : byte { Intakt, Zerstoert, Ruine }

/// <summary>
/// POIs aus Blöcken (Master v18 01d, 04d; docs/POI.md), Teil Generator: Gebäude ins 1-m-Raster legen, Öffnungen und Trennwände auf Zellen,
/// Tankstellen setzen, Zustand je Gebäude aus Seed und Ort. Nur ab ls-gen-3.0; ältere Welten bleiben unverändert.
/// Raster: Außenwände liegen als Wandblock auf Zellmitten, die Grundriss-Ecken also auf x,5. Der Boden ist die Oberkante
/// des Fundaments (ganzzahlige Höhe), ein Geschoss hat drei Zellen.
/// </summary>
public sealed partial class WorldGen
{
    /// <summary>Häuser der Welt aus denselben Blöcken wie Spielerbauten (ab ls-gen-3.0).</summary>
    public bool BlockHouses => Cfg.AtLeast("ls-gen-3.0");

    private void PlanBlockPois()
    {
        // Tankstellen (eigener Zufallsstrom, damit der übrige Ort gleich bleibt): an jeder Raststätte und in Kleinstädten
        foreach (var s in Settlements)
        {
            var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x6A5_57A7));
            if (s.Type == SettlementType.RestStop) ScatterHouses(s, r, 1, 14, 26, new[] { BuildingKind.GasStation });
            else if (s.Type == SettlementType.Town && TownPlan31) { if (r.Chance(0.85) && !GasStationOnThroughRoad(s, r)) ScatterHouses(s, r, 1, s.Radius * 0.55f, s.Radius * 0.95f, new[] { BuildingKind.GasStation }); }   // Stadtbild: an der Durchgangsstraße
            else if (s.Type == SettlementType.Town && r.Chance(0.8)) ScatterHouses(s, r, 1, s.Radius * 0.55f, s.Radius * 0.95f, new[] { BuildingKind.GasStation });
            else if (s.Type == SettlementType.Village && r.Chance(0.25)) ScatterHouses(s, r, 1, s.Radius * 0.6f, s.Radius * 1.0f, new[] { BuildingKind.GasStation });
        }
        foreach (var s in Settlements)
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                if (b.Kind == BuildingKind.CityBlock) continue;
                if (b.Kind == BuildingKind.GasStation) ShapeGasStation(b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x6A55)));
                SnapToGrid(b);
                if (!PoiBlocks.Handles(this, b.Kind)) continue;
                PoiBlocks.KindPlan plan = null;
                if (!PoiBlocks.Handles(b.Kind) && PoiBlocks.PlanKinds.TryGetValue(b.Kind, out plan)) plan(this, s, b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0xA27C)));
                else Articulate(b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0xA27C)), TownPlan31);
                b.State = RollState(s, b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x5747E)));
                b.Ruined = b.State == PoiState.Ruine;
                if (b.Kind is BuildingKind.House or BuildingKind.Hut or BuildingKind.GasStation) b.Height = PoiBlocks.StoreyCells;   // erste Version: ein Geschoss
            }
    }

    /// <summary>Gegliederter Baukörper nach Art des Vorbilds (Lord 7.12.: „keine viereckigen Schuhkartons“, docs/POI.md):
    /// Veranda (2 Zellen) vor der Haustür, Garage (4 Zellen) oder Anbau mit Pultdach (3 Zellen) an einer Seite ohne Haustür. Beides wird vom Bauplatz abgezogen,
    /// das Hauptgebäude rückt also nach innen; Abstände zu Nachbarn und Straßen bleiben wie geplant.</summary>
    private static void Articulate(Building b, Rng r, bool planned = false)
    {
        if (b.Kind is not (BuildingKind.House or BuildingKind.Hut)) return;
        static void Cut(Building b, int side, int n)
        {
            var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            bool z = side is 0 or 2;
            b.Size -= z ? new Vector2(0, n) : new Vector2(n, 0);
            b.Center -= o * (n / 2f);
        }
        bool doorZ = b.DoorSide is 0 or 2;
        int depth = (int)MathF.Round(doorZ ? b.Size.Y : b.Size.X);
        if (b.Kind == BuildingKind.Hut) { if (depth >= 6 && r.Chance(0.6)) { b.Porch = 1; Cut(b, b.DoorSide, 1); } return; }
        if (depth >= 8 && r.Chance(0.75)) { b.Porch = 2; Cut(b, b.DoorSide, 2); }
        // Garage (nicht an jedem Haus, Lord 7.12.) oder Anbau an einer Seite ohne Haustür; Hauptbau bleibt mindestens 6 × 6 m (Möbel)
        int Wall(int sd) => (int)MathF.Round(sd is 0 or 2 ? b.Size.X : b.Size.Y);
        int Depth(int sd) => (int)MathF.Round(sd is 0 or 2 ? b.Size.Y : b.Size.X);
        bool garage = r.Chance(0.4);
        if (planned) garage = b.GarageSide >= 0;   // ab ls-gen-3.1 vergibt der Stadtplaner die Garage je Grundstück
        if (garage && b.GarageSide >= 0)
        {
            int gs = b.GarageSide; b.GarageSide = -1;
            if (gs != b.DoorSide && gs != (b.DoorSide + 2) % 4 && Wall(gs) >= 7 && Depth(gs) - 4 >= 7) { b.GarageSide = gs; Cut(b, gs, 4); }
            return;
        }
        int need = garage ? 4 : 3;
        // Garage nur quer zur Türseite: Tor zur Front, 6 m Fahrlänge (Maßstab M-36)
        var sides = new[] { 0, 1, 2, 3 }.Where(sd => sd != b.DoorSide && (!garage || sd != (b.DoorSide + 2) % 4) && Depth(sd) - need >= 6 && Wall(sd) >= 6).ToArray();
        if (sides.Length == 0 || (!garage && !r.Chance(0.6))) return;
        int side = sides[r.Int(0, sides.Length)];
        if (garage) b.GarageSide = side; else b.AnnexSide = side;
        Cut(b, side, need);
    }

    /// <summary>Tankstelle: das Grundstück wird zu Verkaufsraum (hinten) und Vordach mit Zapfsäulen (zur Tür hin).</summary>
    private static void ShapeGasStation(Building b, Rng r)
    {
        // ScatterHouses legt das Grundstück fest (Größe je Art); der Verkaufsraum steht an der Rückseite
        bool alongX = b.DoorSide is 0 or 2;
        var lot = b.Size;
        b.Lot = new Rect2(b.Center - lot / 2, lot);
        // Varianten (Ober-/Bild-QS R4 P1-2, Master 01d): Verkaufsraum 8, 9 oder 10 m breit, mit Werkstatt (Garage 6 × 4 m, Tor zur Front) seitlich
        int kw = new[] { 8, 9, 10 }[r.Int(0, 3)];
        var kiosk = alongX ? new Vector2(kw, 6) : new Vector2(6, kw);
        float widthLot = alongX ? lot.X : lot.Y;
        if (r.Chance(0.5) && widthLot >= kw + 5)
        {
            int sd = r.Chance(0.5) ? (b.DoorSide + 1) % 4 : (b.DoorSide + 3) % 4;
            b.GarageSide = sd;
            var so = sd switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            b.Center -= so * MathF.Max(0f, 4.5f - (widthLot - kw) / 2);   // Verkaufsraum zur Gegenseite, Werkstatt passt aufs Grundstück
        }
        else if (widthLot >= kw + 4)
        {
            // sonst Lager mit Pultdach und Außentür seitlich (Ober-QS R4 P1-5: kein ungegliederter Kasten)
            int sd = r.Chance(0.5) ? (b.DoorSide + 1) % 4 : (b.DoorSide + 3) % 4;
            b.AnnexSide = sd;
            var so = sd switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            b.Center -= so * MathF.Max(0f, 3.5f - (widthLot - kw) / 2);
        }
        var o = b.DoorSide switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
        float depthLot = alongX ? lot.Y : lot.X, depthK = alongX ? kiosk.Y : kiosk.X;
        b.Center -= o * (depthLot / 2 - depthK / 2 - 0.5f);
        b.Size = kiosk;
    }

    /// <summary>Grundriss ins Raster: ganzzahlige Kanten, Ecken auf Zellmitten; Boden auf ganzzahliger Höhe (GroundY).</summary>
    private void SnapToGrid(Building b)
    {
        var size = new Vector2(MathF.Max(4, MathF.Round(b.Size.X)), MathF.Max(4, MathF.Round(b.Size.Y)));
        float x0 = MathF.Round(b.Center.X - size.X / 2 - 0.5f) + 0.5f, z0 = MathF.Round(b.Center.Y - size.Y / 2 - 0.5f) + 0.5f;
        b.Size = size;
        b.Center = new Vector2(x0 + size.X / 2, z0 + size.Y / 2);
        // Boden über dem höchsten Geländepunkt des Grundrisses (kein Gras im Haus), am Hang trägt das Fundament
        float hmax = float.MinValue;
        for (float fx = 0; fx <= 1.001f; fx += 0.25f)
            for (float fz = 0; fz <= 1.001f; fz += 0.25f) hmax = MathF.Max(hmax, Height(x0 + size.X * fx, z0 + size.Y * fz));
        int yg = (int)MathF.Ceiling(hmax + 0.05f);
        b.BaseY = yg - 0.1f;   // GroundY = BaseY + 0.1 = Oberkante Fundament
        if (b.Lot.Size != Vector2.Zero)
        {
            var lx = MathF.Round(b.Lot.Position.X - 0.5f) + 0.5f; var lz = MathF.Round(b.Lot.Position.Y - 0.5f) + 0.5f;
            b.Lot = new Rect2(lx, lz, MathF.Round(b.Lot.Size.X), MathF.Round(b.Lot.Size.Y));
        }
    }

    /// <summary>Zustand aus Seed und Ort: Stadtkern und Großstadt öfter zerstört, abgelegene Höfe und Hütten öfter gut erhalten (v18 01d).
    /// Startwerte; die Anteile je Biom und Hordenroute legt der Welt-Designer fest.</summary>
    private static PoiState RollState(Settlement s, Building b, Rng r)
    {
        (float ruin, float broken) = s.Type switch
        {
            SettlementType.City => (0.3f, 0.5f),
            SettlementType.Town => (0.15f, 0.35f),
            SettlementType.Village or SettlementType.Hamlet => (0.1f, 0.25f),
            SettlementType.RestStop => (0.1f, 0.3f),
            _ => (0.08f, 0.17f),
        };
        if (s.Type == SettlementType.City && s.CoreRadius > 0 && b.Center.DistanceTo(s.Pos) < s.CoreRadius) { ruin += 0.15f; broken += 0.1f; }
        float x = (float)r.Next();
        return x < ruin ? PoiState.Ruine : x < ruin + broken ? PoiState.Zerstoert : PoiState.Intakt;
    }

    /// <summary>Tür und Fenster auf Zellen der Außenwand (nie an den Ecken): Tür eine Zelle breit, Fenster eine Zelle mit Fensterbank.</summary>
    private static void PlanOpeningsGrid(Building b, Rng r)
    {
        var c = b.Center; float sx = b.Size.X, sz = b.Size.Y;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side == 0 || side == 2;
            int len = (int)MathF.Round(alongX ? sx : sz);   // Zellen 1 .. len-1 liegen zwischen den Ecken
            var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            var axis = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
            var mid = c + o * ((alongX ? sz : sx) / 2);
            Vector2 At(int k) => mid + axis * (k - len / 2f);    // Zellmitte k entlang der Wand (k = 0 ist die Ecke)
            if (side == b.DoorSide)
            {
                int k = Math.Clamp(len / 2 + r.Int(-1, 2), 2, len - 2);
                if (b.Kind == BuildingKind.Hut) k = Math.Clamp(len / 2, 1, len - 1);
                b.DoorOffset = k - len / 2f;
                if (b.Enterable) b.Openings.Add(new Opening(At(k), o, true));
                if (b.Enterable && b.Kind != BuildingKind.Hut)
                {
                    // Fenster auch neben der Haustür (Wohnhaus alle 3 Zellen, Tankstelle als Schaufenster alle 2 Zellen), nie direkt neben der Tür
                    int step = b.Kind == BuildingKind.GasStation ? 2 : 3, n = 0;
                    for (int kk = 1; kk <= len - 1; kk++)
                        if (Math.Abs(kk - k) >= 2 && (kk - k) % step == 0) { b.Openings.Add(new Opening(At(kk), o, false)); n++; }
                    b.Windows[side] = n;
                }
                continue;
            }
            int windows = Math.Max(1, (int)(len / 4.2f));
            if (b.Kind == BuildingKind.Hut) windows = r.Chance(0.6) ? 1 : 0;
            if (b.Kind == BuildingKind.GasStation) windows = side == (b.DoorSide + 2) % 4 ? 1 : Math.Max(1, len / 3);   // Rückseite: ein Fenster (Büro), nicht blind
            b.Windows[side] = windows;
            if (!b.Enterable) continue;
            for (int w = 0; w < windows; w++)
            {
                int k = Math.Clamp((int)MathF.Round((w + 0.5f) * len / windows), 1, len - 1);
                b.Openings.Add(new Opening(At(k), o, false));
            }
        }
    }

    /// <summary>Trennwände und Durchgänge auf Zellmitten legen (eine Wandzelle, Durchgang eine Zelle breit).</summary>
    private static void SnapPartitions(Building b)
    {
        if (b.Cuts.Length == 0) return;
        var fp = b.Footprint;
        float lo = b.CutX ? fp.Position.X : fp.Position.Y, hi = b.CutX ? fp.End.X : fp.End.Y;
        float wlo = b.CutX ? fp.Position.Y : fp.Position.X, whi = b.CutX ? fp.End.Y : fp.End.X;
        var cuts = new List<float>(); var doors = new List<float>();
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            float cut = MathF.Round(b.Cuts[k] - 0.5f) + 0.5f;
            if (cut - lo < 2f || hi - cut < 2f || (cuts.Count > 0 && cut - cuts[^1] < 2f)) continue;
            float d = MathF.Round(b.InnerDoor[k] - 0.5f) + 0.5f;
            d = Math.Clamp(d, wlo + 1, whi - 1);
            cuts.Add(cut); doors.Add(d);
        }
        b.Cuts = cuts.ToArray(); b.InnerDoor = doors.ToArray();
    }
}
