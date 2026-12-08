using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Auftragsarten nach Kapitel 09: Suche, Räumung, Bergung, Versorgung (Strom), Lieferung. Kombination und Grabung folgen.</summary>
public enum QuestType : byte { Suche, Raeumen, Bergen, Strom, Liefern, Verteidigen, Erkunden, Reparieren }

public sealed record Reward(string Label, (string id, int n)[] Items);

/// <summary>Ein Auftrag am Aushang einer Siedlung. Wird aus dem Seed erzeugt, ist also in jeder Welt gleich.</summary>
public sealed class QuestDef
{
    public int Id;
    public QuestType Type;
    public int Settlement;              // Aushang
    public int Bunker = -1;             // Ziel Anlage …
    public int TargetSettlement = -1, TargetBuilding = -1;   // … oder Gebäude
    public Vector2 TargetPos;
    public int Tier;                    // Schwierigkeit 1–6
    public int CargoRoom = -1;          // Bergen im Bunker
    public int Count;                   // Gebäude: Befallene am Ziel; Liefern: Stückzahl
    public string Item;                 // Liefern: Gegenstand
    public string Giver, Title, Text, DoneText, Cargo, Place;
    public Reward[] Rewards;
    public double TimeLimit;            // Eilauftrag: Spielstunden ab Annahme (0 = ohne)
    public float Hold;                  // Verteidigen: Sekunden am Ziel
    public int[] Waypoints;             // Erkunden: Siedlungen
    public (string id, int n)[] Needs;  // Reparieren: Teile
    public string Device;               // Reparieren: Gerät
    public Vector3 DevicePos;
    public float DeviceYaw;
    public bool Combo;                  // Kombination: Strom + Bergung hinter der Sicherheitstür
    public int Trader = -1;             // Händlervermittlung: Auftrag vom Handelsposten, Abgabe dort
    public int MinRepLevel;             // nötige Rufstufe beim Händler
    public bool AtBuilding => TargetBuilding >= 0;
}

/// <summary>Aushang (Holztafel mit Zetteln) in Dörfern, Weilern und Kleinstädten.</summary>
public sealed class QuestBoard
{
    public int Settlement;
    public Vector3 Pos;
    public float Yaw;
}

/// <summary>Eigene Auftraggeber, Texte und Belohnungen. Die Aushänge stammen von Überlebenden, die sich in der Gegend versteckt halten.</summary>
public static class QuestGen
{
    public const int MaxTier = 6;
    public static readonly string[] TierNames = { "", "leicht", "mäßig", "fordernd", "gefährlich", "sehr gefährlich", "tödlich" };
    /// <summary>Befallene je Stufe an einem Gebäude (Räumen).</summary>
    public static readonly int[] ClearCount = { 0, 3, 5, 8, 12, 18, 26 };
    /// <summary>Zähigkeit der Befallenen je Stufe (Faktor auf 100 Lebenspunkte).</summary>
    public static readonly float[] Toughness = { 1, 1f, 1f, 1.2f, 1.4f, 1.7f, 2.0f };

    private static readonly string[] First = { "Hilde", "Aurel", "Benno", "Marit", "Ottilie", "Jorin", "Fenja", "Wendelin", "Ruth", "Kasimir", "Lene", "Theodor", "Ida", "Konrad", "Swantje", "Edvard", "Greta", "Anselm" };
    private static readonly string[] Last = { "Brack", "Lindholm", "Ostermann", "Kral", "Weidinger", "Hafner", "Struve", "Möllinger", "Tenbrink", "Zapf", "Achterberg", "Rieger", "Pfannstiel", "Odenwald" };
    private static readonly string[] From = { "aus der Mühle", "vom Gemeindeladen", "von der Feuerwache", "aus dem Pfarrhaus", "vom Sägewerk", "aus der alten Schule", "vom Wasserwerk", "aus der Molkerei" };
    private static readonly string[] Cargos =
    {
        "eine Blechkassette mit Familienpapieren", "einen Kurzwellenempfänger in Wachstuch", "eine Kühlbox mit Impfampullen",
        "das Tagebuch meiner Tochter", "die Werkzeugrolle meines Vaters", "die Grundbuchakten der Gemeinde", "eine Kiste Saatgut, sauber beschriftet",
        "den Ordner mit den Brunnenplänen", "eine Dose mit Uhrmacherteilen", "das Fotoalbum meiner Eltern",
    };
    private static readonly (string id, int n, string why)[] Deliveries =
    {
        ("holz", 8, "Wir müssen die Fenster vernageln, bevor die nächste Horde durchzieht."),
        ("stoff", 5, "Für Verbände und warme Decken fehlt uns jeder Fetzen."),
        ("schrott", 6, "Aus Blech bauen wir Lärmfallen rund um unser Versteck."),
        ("verband", 3, "Einer von uns hat eine offene Wunde, die nicht heilen will."),
        ("konserve", 4, "Die Kinder haben seit zwei Tagen nichts Richtiges gegessen."),
        ("wasser", 4, "Unser Brunnen ist verdorben. Wir brauchen sauberes Wasser."),
    };

    /// <summary>Belohnungen je Stufe 1–6: Spieler wählt eine davon (Kapitel 09: Belohnungswahl). Die drei Angebote einer Stufe sind nach
    /// Händler-Grundwert gleichwertig (±15 %), der Wert steigt je Stufe um etwa die Hälfte (Game Designer 7.12., docs/SPIELREGELN.md R-B1).</summary>
    /// <summary>Jede Belohnung enthält zusätzlich Tauschmarken (Kapitel 09: später Währung), steigend mit der Stufe.</summary>
    public static Reward[] RewardsFor(int tier) => RewardsBase(tier).Select(rw => new Reward(rw.Label, rw.Items.Append(("marken", 10 + 15 * Math.Clamp(tier, 1, MaxTier))).ToArray())).ToArray();

    private static Reward[] RewardsBase(int tier) => Math.Clamp(tier, 1, MaxTier) switch
    {
        1 => new[]
        {
            new Reward("Vorräte", new[] { ("konserve", 3), ("wasser", 3) }),
            new Reward("Verbandszeug", new[] { ("verband", 3), ("schiene", 1) }),
            new Reward("Schaufel", new[] { ("schaufel", 1), ("holz", 3) }),
        },
        2 => new[]
        {
            new Reward("Vorräte", new[] { ("konserve", 6), ("wasser", 6), ("verband", 1) }),
            new Reward("Arznei", new[] { ("verband", 4), ("antibiotika", 1), ("schiene", 1) }),
            new Reward("Grabwerkzeug", new[] { ("spitzhacke", 1), ("schaufel", 1) }),
        },
        3 => new[]
        {
            new Reward("Vorräte", new[] { ("konserve", 8), ("wasser", 8), ("verband", 2) }),
            new Reward("Arznei", new[] { ("antibiotika", 2), ("verband", 4), ("schiene", 1) }),
            new Reward("Vorschlaghammer", new[] { ("vorschlaghammer", 1), ("schrott", 8), ("naegel", 20) }),
        },
        4 => new[]
        {
            new Reward("Großer Vorrat", new[] { ("konserve", 12), ("wasser", 12), ("verband", 4) }),
            new Reward("Arzneikoffer", new[] { ("antibiotika", 3), ("verband", 5), ("schiene", 2) }),
            new Reward("Schweres Werkzeug", new[] { ("vorschlaghammer", 1), ("spitzhacke", 1), ("axt", 1) }),
        },
        5 => new[]
        {
            new Reward("Wintervorrat", new[] { ("konserve", 18), ("wasser", 18), ("verband", 6) }),
            new Reward("Lazarettkiste", new[] { ("antibiotika", 4), ("verband", 8), ("schiene", 3) }),
            new Reward("Werkzeugsatz", new[] { ("vorschlaghammer", 1), ("spitzhacke", 1), ("schaufel", 1), ("axt", 1), ("schrott", 6), ("blech", 6) }),
        },
        _ => new[]
        {
            new Reward("Notlager", new[] { ("konserve", 24), ("wasser", 24), ("verband", 6), ("antibiotika", 1) }),
            new Reward("Feldlazarett", new[] { ("antibiotika", 6), ("verband", 10), ("schiene", 4) }),
            new Reward("Bautrupp", new[] { ("vorschlaghammer", 2), ("spitzhacke", 1), ("schaufel", 1), ("axt", 1), ("holz", 12), ("schrott", 10), ("naegel", 30), ("brett", 10) }),
        },
    };

    /// <summary>Stufe eines Gebäudes: Bauart, Ortsgröße und Lage (Stadtkern am gefährlichsten).</summary>
    public static int BuildingTier(WorldGen w, Settlement s, Building b)
    {
        int t = b.Kind switch
        {
            BuildingKind.Hut or BuildingKind.Shed or BuildingKind.House or BuildingKind.RestStop => 1,
            BuildingKind.Farmhouse or BuildingKind.Barn => 2,
            _ => 3,   // Laden, Werkstatt, Kirche, Feuerwache, Häuserblock
        };
        if (s.Type == SettlementType.Town) t += 1;
        if (s.Type == SettlementType.City)
            t = w.ZoneAt(b.Center.X, b.Center.Y) == ZoneType.CityCore ? 6 : 4;
        if (b.Ruined) t += 1;
        return Math.Clamp(t, 1, MaxTier);
    }

    public static int BunkerTier(Bunker b) => b.Tier switch { 1 => 2, 2 => 3, 3 => 5, _ => 6 };

    public static string KindName(BuildingKind k) => k switch
    {
        BuildingKind.House => "das Wohnhaus", BuildingKind.Farmhouse => "das Bauernhaus", BuildingKind.Barn => "die Scheune", BuildingKind.Shed => "den Schuppen",
        BuildingKind.Church => "die Kirche", BuildingKind.Shop => "den Laden", BuildingKind.Workshop => "die Werkstatt", BuildingKind.FireStation => "die Feuerwache",
        BuildingKind.CityBlock => "den Häuserblock", BuildingKind.Warehouse => "die Lagerhalle", BuildingKind.Hut => "die Hütte", BuildingKind.RestStop => "die Raststätte",
        BuildingKind.Supermarket => "den Supermarkt", BuildingKind.Police => "die Polizeiwache", BuildingKind.School => "die Schule", BuildingKind.Hospital => "das Krankenhaus", _ => "das Gebäude",
    };

    private static string Noun(BuildingKind k) { var s = KindName(k); return s[(s.IndexOf(' ') + 1)..]; }

    /// <summary>
    /// Händlervermittlung (Kapitel 09 Handel): jeder Handelsposten vermittelt drei eigene Aufträge in der Umgebung,
    /// schwerer als am Aushang (Stufe 1: 2–4, Stufe 2: 4–6). Ab Stufe 5 erst mit Ruf beim Händler.
    /// Wird nach den Aushängen und Händlern erzeugt und nur angehängt (bestehende Auftragsnummern bleiben).
    /// </summary>
    public static void GenerateTraderQuests(WorldGen w, Rng r)
    {
        var used = new HashSet<(int, int)>(w.Quests.Where(q => q.AtBuilding).Select(q => (q.TargetSettlement, q.TargetBuilding)));
        foreach (var t in w.Traders)
        {
            var board = new QuestBoard { Settlement = t.Settlement, Pos = t.Pos, Yaw = t.Yaw };
            var cands = new List<(int si, int bi, int tier, float d)>();
            for (int ti = 0; ti < w.Settlements.Count; ti++)
            {
                var ts = w.Settlements[ti];
                if (ts.Pos.DistanceTo(t.P2) > 2000f) continue;
                for (int bi = 0; bi < ts.Buildings.Count; bi++)
                {
                    if (used.Contains((ti, bi))) continue;
                    if (w.Bunkers.Any(bk => bk.Tier > 0 && bk.Settlement == ti && bk.Building == bi)) continue;
                    var bd = ts.Buildings[bi];
                    cands.Add((ti, bi, BuildingTier(w, ts, bd), bd.Center.DistanceTo(t.P2)));
                }
            }
            int[] wanted = t.Tier >= 2 ? new[] { 4, 5, 6 } : new[] { 2, 3, 4 };
            for (int k = 0; k < wanted.Length && cands.Count > 0; k++)
            {
                int want = wanted[k];
                int best = cands.Min(c => Math.Abs(c.tier - want));
                var pool = cands.Where(c => Math.Abs(c.tier - want) == best).OrderBy(c => c.d).Take(4).ToList();
                var pick = pool[r.Int(0, pool.Count)];
                cands.RemoveAll(c => c.si == pick.si && c.bi == pick.bi);
                used.Add((pick.si, pick.bi));
                var bd = w.Settlements[pick.si].Buildings[pick.bi];
                QuestDef q;
                if (k == 1 && r.Chance(0.5)) q = r.Chance(0.5) ? MakeDefend(w, board, pick.si, pick.bi, pick.tier, w.Quests.Count, r) : MakeRepair(w, board, pick.si, pick.bi, pick.tier, w.Quests.Count, r);
                else q = MakeBuilding(w, board, pick.si, pick.bi, pick.tier, bd.Enterable && bd.Kind != BuildingKind.CityBlock && r.Chance(0.5) ? QuestType.Bergen : QuestType.Raeumen, w.Quests.Count, r);
                q.Trader = t.Id;
                q.Settlement = -1;
                q.MinRepLevel = q.Tier >= 5 ? 1 : 0;
                // Händler zahlen besser in Marken
                q.Rewards = q.Rewards.Select(rw => new Reward(rw.Label, rw.Items.Select(x => x.id == Trade.Currency ? (x.id, x.n * 2) : x).ToArray())).ToArray();
                w.Quests.Add(q);
            }
        }
    }

    public static void Generate(WorldGen w, Rng r)
    {
        w.Quests.Clear(); w.Boards.Clear();
        var cargoUsed = new HashSet<int>();
        var buildingUsed = new HashSet<(int, int)>();
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            if (s.Type is not (SettlementType.Town or SettlementType.Village or SettlementType.Hamlet)) continue;
            if (!PlaceBoard(w, s, si, r, out var board)) continue;
            int start = w.Quests.Count;

            // a) Anlagen in der Umgebung (bis zu 2, eine große Anlage auch weiter weg)
            var near = w.Bunkers.Where(b => b.Tier > 0 && b.Entrance != BunkerEntrance.Inner && b.Shaft.DistanceTo(s.Pos) < 1800f).OrderBy(b => b.Shaft.DistanceTo(s.Pos)).Take(2).ToList();
            var big = w.Bunkers.Where(b => b.Tier >= 3 && b.Level == 0 && b.Shaft.DistanceTo(s.Pos) < 3200f).OrderBy(b => b.Shaft.DistanceTo(s.Pos)).FirstOrDefault();
            if (big != null && !near.Contains(big)) { if (near.Count >= 2) near[1] = big; else near.Add(big); }
            var usedHere = new HashSet<QuestType>();
            foreach (var b in near)
            {
                var types = b.Tier switch
                {
                    1 => new List<QuestType> { QuestType.Suche, QuestType.Bergen },
                    2 => new List<QuestType> { QuestType.Raeumen, QuestType.Bergen, QuestType.Suche },
                    3 => new List<QuestType> { QuestType.Strom, QuestType.Raeumen, QuestType.Bergen },
                    _ => new List<QuestType> { QuestType.Raeumen, QuestType.Bergen },
                };
                if (cargoUsed.Contains(b.Id)) types.Remove(QuestType.Bergen);
                var fresh = types.Where(x => !usedHere.Contains(x)).ToList();
                if (fresh.Count > 0) types = fresh;
                var t = types[r.Int(0, types.Count)];
                int cargoRoom = t == QuestType.Bergen ? CargoRoomOf(b) : -1;
                if (t == QuestType.Bergen && cargoRoom < 0) t = b.Tier == 1 ? QuestType.Suche : QuestType.Raeumen;
                var q = MakeBunker(w, board, b, t, w.Quests.Count, r);
                if (t == QuestType.Bergen) { q.CargoRoom = cargoRoom; cargoUsed.Add(b.Id); }
                usedHere.Add(t);
                w.Quests.Add(q);
            }

            // b) Gebäude in der Umgebung, möglichst verschiedene Stufen 1–6
            var cands = new List<(int si, int bi, int tier, float d)>();
            for (int ti = 0; ti < w.Settlements.Count; ti++)
            {
                var ts = w.Settlements[ti];
                if (ts.Pos.DistanceTo(s.Pos) > (ts.Type == SettlementType.City ? 2600f : 1500f)) continue;
                for (int bi = 0; bi < ts.Buildings.Count; bi++)
                {
                    if (buildingUsed.Contains((ti, bi))) continue;
                    if (w.Bunkers.Any(bk => bk.Tier > 0 && bk.Settlement == ti && bk.Building == bi)) continue;   // Bunkerhäuser bleiben den Anlagen vorbehalten
                    var bd = ts.Buildings[bi];
                    cands.Add((ti, bi, BuildingTier(w, ts, bd), bd.Center.DistanceTo(s.Pos)));
                }
            }
            // Wunschstufen je Ortsgröße: Weiler eher leicht, Kleinstadt eher schwer (Stufe 1–6)
            float[] wt = s.Type switch
            {
                SettlementType.Hamlet => new[] { 0f, 4, 4, 3, 2, 1, 1 },
                SettlementType.Village => new[] { 0f, 3, 4, 4, 3, 2, 1 },
                _ => new[] { 0f, 1, 3, 4, 4, 3, 2 },
            };
            var wanted = new List<int>();
            while (wanted.Count < 3)
            {
                float x = r.Range(0, wt.Sum()), acc = 0;
                for (int t = 1; t <= MaxTier; t++) { acc += wt[t]; if (x < acc) { wanted.Add(t); wt[t] = 0; break; } }
            }
            foreach (int want in wanted.OrderBy(t => t))
            {
                if (cands.Count == 0) break;
                int best = cands.Min(c => Math.Abs(c.tier - want));
                var pool = cands.Where(c => Math.Abs(c.tier - want) == best).OrderBy(c => c.d).Take(4).ToList();
                var pick = pool[r.Int(0, pool.Count)];
                cands.RemoveAll(c => c.si == pick.si && c.bi == pick.bi);
                var bd = w.Settlements[pick.si].Buildings[pick.bi];
                var t = bd.Enterable && bd.Kind != BuildingKind.CityBlock && r.Chance(0.45) ? QuestType.Bergen : QuestType.Raeumen;
                buildingUsed.Add((pick.si, pick.bi));
                w.Quests.Add(MakeBuilding(w, board, pick.si, pick.bi, pick.tier, t, w.Quests.Count, r));
            }

            // c) Lieferung (Stufe 1–2), manchmal als Eilauftrag
            var dq = MakeDelivery(board, Deliveries[r.Int(0, Deliveries.Length)], w.Quests.Count, r);
            if (r.Chance(0.35)) MakeUrgent(dq, r);
            w.Quests.Add(dq);

            // d) zwei Sonderaufträge: Verteidigen, Erkunden, Reparieren, Kombination
            var specials = new List<QuestType> { QuestType.Verteidigen, QuestType.Erkunden, QuestType.Reparieren };
            var combo = w.Bunkers.Where(b => b.Tier == 3 && b.LockedRoom >= 0 && !cargoUsed.Contains(b.Id) && b.Shaft.DistanceTo(s.Pos) < 3200f).OrderBy(b => b.Shaft.DistanceTo(s.Pos)).FirstOrDefault();
            if (combo != null) specials.Add(QuestType.Strom);   // steht hier für die Kombination
            for (int k = 0; k < 2 && specials.Count > 0; k++)
            {
                var t = specials[r.Int(0, specials.Count)];
                specials.Remove(t);
                QuestDef q = null;
                if (t == QuestType.Strom) { q = MakeCombo(w, board, combo, w.Quests.Count, r); cargoUsed.Add(combo.Id); }
                else if (t == QuestType.Erkunden) q = MakeScout(w, board, w.Quests.Count, r);
                else if (cands.Count > 0)
                {
                    var pool = cands.OrderBy(c => c.d).Take(12).ToList();
                    var pick = pool[r.Int(0, pool.Count)];
                    cands.RemoveAll(c => c.si == pick.si && c.bi == pick.bi);
                    buildingUsed.Add((pick.si, pick.bi));
                    q = t == QuestType.Verteidigen ? MakeDefend(w, board, pick.si, pick.bi, pick.tier, w.Quests.Count, r) : MakeRepair(w, board, pick.si, pick.bi, pick.tier, w.Quests.Count, r);
                }
                if (q != null) w.Quests.Add(q);
            }
            w.Boards.Add(board);
        }
    }

    /// <summary>Hinterster erreichbarer Raum ohne Technik (dort steht der Generator).</summary>
    public static int CargoRoomOf(Bunker b)
    {
        int best = -1; float bd = -1;
        for (int k = 0; k < b.Rooms.Count; k++)
        {
            var rm = b.Rooms[k];
            if (rm.Corridor || k == b.TechRoom || (k == 0 && b.Rooms.Count > 1)) continue;
            float d = b.WorldRect(rm).GetCenter().DistanceTo(b.Shaft) + (b.BehindLock(k) ? -1000f : 0f);
            if (d > bd) { bd = d; best = k; }
        }
        return best;
    }

    /// <summary>Lage des Auftragsguts im Gebäude: Ecke gegenüber der Tür, auf dem Boden.</summary>
    public static Vector3 CargoInBuilding(Building b)
    {
        var half = b.Size * 0.5f - new Vector2(1.3f, 1.3f);
        var off = b.DoorSide switch { 0 => new Vector2(half.X, half.Y), 1 => new Vector2(-half.X, half.Y), 2 => new Vector2(-half.X, -half.Y), _ => new Vector2(half.X, -half.Y) };
        return new Vector3(b.Center.X + off.X, b.BaseY + 0.26f, b.Center.Y + off.Y);
    }

    private static bool PlaceBoard(WorldGen w, Settlement s, int si, Rng r, out QuestBoard board)
    {
        board = null;
        float a0 = r.Range(0, MathF.Tau);
        for (float rad = 6f; rad <= 40f; rad += 4f)
            for (int k = 0; k < 12; k++)
            {
                float a = a0 + k * MathF.Tau / 12f;
                float x = s.Pos.X + MathF.Cos(a) * rad, z = s.Pos.Y + MathF.Sin(a) * rad;
                if (w.Obstacles.Inside(x, z, 2.5f) || w.Slope(x, z) > 0.3f || w.RoadMask(x, z) > 0.25f) continue;
                var (vi, vj) = w.VertexOf(x, z);
                if (w.IsHole(vi, vj) || w.IsHole(vi - 1, vj - 1) || w.IsHole(vi - 1, vj) || w.IsHole(vi, vj - 1)) continue;
                if (w.Bunkers.Any(b => b.Bounds.Grow(2f).HasPoint(new Vector3(x, b.Bounds.GetCenter().Y, z)))) continue;
                // Tafel zur Ortsmitte drehen
                float yaw = MathF.Atan2(s.Pos.X - x, s.Pos.Y - z);
                board = new QuestBoard { Settlement = si, Pos = new Vector3(x, w.Height(x, z), z), Yaw = yaw };
                return true;
            }
        return false;
    }

    public static string Where(WorldGen w, Bunker b, bool vague)
    {
        string place = b.Settlement >= 0 ? w.Settlements[b.Settlement].Name : null;
        if (vague) return place != null ? $"irgendwo in {place}" : "draußen im Gelände";
        string hint = b.Entrance switch
        {
            BunkerEntrance.Well => "beim alten Brunnen",
            BunkerEntrance.Portal => "im Stollen am Hang",
            BunkerEntrance.Boards => "unter dem Schuppenboden",
            BunkerEntrance.Shelf => "hinter einem Kellerregal",
            _ => "unter einem Wohnzimmer",
        };
        return place != null ? $"in {place}, {hint}" : $"draußen im Gelände, {hint}";
    }

    public static string Direction(Vector2 from, Vector2 to, out float dist)
    {
        var d = to - from;
        dist = d.Length();
        return Actors.Compass.Name(MathF.Atan2(d.X, -d.Y));
    }

    private static string GiverName(Rng r) => $"{First[r.Int(0, First.Length)]} {Last[r.Int(0, Last.Length)]} ({From[r.Int(0, From.Length)]})";

    private static QuestDef MakeBunker(WorldGen w, QuestBoard board, Bunker b, QuestType t, int id, Rng r)
    {
        string dir = Direction(new Vector2(board.Pos.X, board.Pos.Z), b.Shaft, out float dist);
        float d50 = MathF.Max(50, MathF.Round(dist / 50f) * 50f);
        string where = Where(w, b, t == QuestType.Suche);
        var q = new QuestDef { Id = id, Type = t, Settlement = board.Settlement, Bunker = b.Id, TargetPos = b.Shaft, Tier = BunkerTier(b), Giver = GiverName(r), Place = "Anlage " + where };
        switch (t)
        {
            case QuestType.Suche:
                q.Title = "Schutzraum aufspüren";
                q.Text = $"„Vor dem Ausbruch haben sie heimlich einen Schutzraum gebaut, {where}, ungefähr {d50:0} m Richtung {dir}. Finde den Zugang. Dann wissen wir, wohin wir fliehen können.“";
                q.DoneText = "„Es gibt ihn wirklich! Das spricht sich schnell herum. Nimm dir etwas aus der Ablagekiste.“";
                break;
            case QuestType.Raeumen:
                q.Title = "Anlage räumen";
                q.Text = $"„In der Anlage {where} ({d50:0} m Richtung {dir}) haben sich Befallene eingenistet. Mach sie leer, dann ziehen wir im Winter dort ein.“";
                q.DoneText = "„Leer? Wirklich alle? Dann packen wir. Die Ablagekiste gehört dir, such dir etwas aus.“";
                break;
            case QuestType.Bergen:
                q.Cargo = Cargos[r.Int(0, Cargos.Length)];
                q.Title = "Zurückgelassenes bergen";
                q.Text = $"„Ich musste {q.Cargo} in der Anlage {where} zurücklassen, {d50:0} m Richtung {dir}, ganz hinten in den Räumen. Bring es mir hierher zum Aushang.“";
                q.DoneText = "„Du hast es tatsächlich! Ich hatte es schon aufgegeben. Nimm, was du brauchst.“";
                break;
            case QuestType.Strom:
                q.Title = "Licht in der Tiefe";
                q.Text = $"„In der großen Anlage {where} ({d50:0} m Richtung {dir}) steht ein Generator. Bring ihn zum Laufen. Wenn dort Licht brennt, können wir Arznei kühlen. Im Verteiler fehlt sicher eine Sicherung.“";
                q.DoneText = "„Man sieht den Schein bis hier am Lüftungsrohr. Danke. Such dir etwas aus.“";
                break;
        }
        q.Rewards = RewardsFor(q.Tier);
        return q;
    }

    private static QuestDef MakeBuilding(WorldGen w, QuestBoard board, int si, int bi, int tier, QuestType t, int id, Rng r)
    {
        var ts = w.Settlements[si];
        var bd = ts.Buildings[bi];
        string dir = Direction(new Vector2(board.Pos.X, board.Pos.Z), bd.Center, out float dist);
        float d50 = MathF.Max(50, MathF.Round(dist / 50f) * 50f);
        string what = KindName(bd.Kind);
        string where = si == board.Settlement ? "hier im Ort" : $"in {ts.Name}";
        string loc = dist < 60 ? "gleich hier um die Ecke" : $"{d50:0} m Richtung {dir}";
        var q = new QuestDef
        {
            Id = id, Type = t, Settlement = board.Settlement, TargetSettlement = si, TargetBuilding = bi, TargetPos = bd.Center, Tier = tier,
            Giver = GiverName(r), Place = $"{Noun(bd.Kind)} {where}",
        };
        string danger = tier switch
        {
            1 => "Nur ein paar Streuner.",
            2 => "Eine kleine Gruppe, nichts Großes.",
            3 => "Es sind einige. Nimm Verbände mit.",
            4 => "Ein ganzes Rudel, manche davon zäh.",
            5 => "Dort wimmelt es. Geh nicht allein, wenn du kannst.",
            _ => "Der Stadtkern. Wer da reingeht, kommt selten zurück.",
        };
        if (t == QuestType.Raeumen)
        {
            q.Count = ClearCount[tier];
            q.Title = $"{Noun(bd.Kind)} säubern";
            q.Text = $"„Rund um {what} {where} ({loc}) treiben sich Befallene herum. Wir brauchen das Gebäude als Lager. {danger}“";
            q.DoneText = "„Ruhig da drüben? Dann holen wir heute Nacht die ersten Sachen rüber. Such dir etwas aus.“";
        }
        else
        {
            q.Cargo = Cargos[r.Int(0, Cargos.Length)];
            q.Count = ClearCount[tier];                          // Wächter je Stufe nach 09a (3, 5, 8, 12, 18, 26)
            q.Title = "Aus dem Haus holen";
            q.Text = $"„In {what} {where} ({loc}) liegt noch {q.Cargo}, in der hinteren Ecke auf dem Boden. Bring es mir. {danger}“";
            q.DoneText = "„Danke. Mehr als das ist uns von früher nicht geblieben. Nimm dir etwas.“";
        }
        q.Rewards = RewardsFor(tier);
        if (t == QuestType.Bergen && r.Chance(0.3)) MakeUrgent(q, r);
        return q;
    }

    private static void MakeUrgent(QuestDef q, Rng r)
    {
        q.TimeLimit = 12 + r.Int(0, 3) * 6;                 // Eile ist ein Zeitlimit, die Stufe bleibt nach 09a
        q.Title = "Eilig: " + q.Title;
        q.Text += $" Es eilt: Du hast {q.TimeLimit:0} Stunden.";
    }

    private static string Dist(QuestBoard board, Vector2 to)
    {
        string dir = Direction(new Vector2(board.Pos.X, board.Pos.Z), to, out float dist);
        return dist < 60 ? "gleich hier um die Ecke" : $"{MathF.Max(50, MathF.Round(dist / 50f) * 50f):0} m Richtung {dir}";
    }

    private static QuestDef MakeDefend(WorldGen w, QuestBoard board, int si, int bi, int tier, int id, Rng r)
    {
        var ts = w.Settlements[si]; var bd = ts.Buildings[bi];
        string where = si == board.Settlement ? "hier im Ort" : $"in {ts.Name}";
        var q = new QuestDef
        {
            Id = id, Type = QuestType.Verteidigen, Settlement = board.Settlement, TargetSettlement = si, TargetBuilding = bi, TargetPos = bd.Center, Tier = tier,
            Giver = GiverName(r), Place = $"{Noun(bd.Kind)} {where}", Hold = 60 + 20 * tier,
        };
        q.Title = $"{Noun(bd.Kind)} halten";
        q.Text = $"„Wir verstecken Vorräte in {KindName(bd.Kind)} {where} ({Dist(board, bd.Center)}). Die Befallenen wittern das. Halte die Stellung {q.Hold:0} Sekunden lang, bis wir alles umgeräumt haben. Sie kommen in Wellen.“";
        q.DoneText = "„Alles drüben, nichts verloren. Ohne dich hätten wir es nicht geschafft. Such dir etwas aus.“";
        q.Rewards = RewardsFor(tier);
        return q;
    }

    private static QuestDef MakeScout(WorldGen w, QuestBoard board, int id, Rng r)
    {
        var pts = Enumerable.Range(0, w.Settlements.Count)
            .Where(i => i != board.Settlement && w.Settlements[i].Type is SettlementType.Farm or SettlementType.Hut or SettlementType.ForestHouse or SettlementType.RestStop or SettlementType.Hamlet)
            .Where(i => w.Settlements[i].Pos.DistanceTo(new Vector2(board.Pos.X, board.Pos.Z)) < 2200f)
            .OrderBy(_ => r.Next()).Take(3).ToArray();
        if (pts.Length < 2) return null;
        float far = pts.Max(i => w.Settlements[i].Pos.DistanceTo(new Vector2(board.Pos.X, board.Pos.Z)));
        var q = new QuestDef
        {
            Id = id, Type = QuestType.Erkunden, Settlement = board.Settlement, Waypoints = pts, TargetPos = w.Settlements[pts[0]].Pos,
            Tier = far > 1400 ? 3 : far > 800 ? 2 : 1, Giver = GiverName(r), Place = "Umgebung",
        };
        string names = string.Join(", ", pts.Select(i => w.Settlements[i].Name));
        q.Title = "Gegend auskundschaften";
        q.Text = $"„Wir wissen nicht, was da draußen noch steht. Geh nach {names} und sieh nach, ob dort jemand lebt oder etwas zu holen ist. Unterwegs nichts anfassen, was summt.“";
        q.DoneText = "„Jetzt haben wir endlich eine Karte im Kopf. Danke dir. Nimm etwas aus der Kiste.“";
        q.Rewards = RewardsFor(q.Tier);
        return q;
    }

    private static QuestDef MakeRepair(WorldGen w, QuestBoard board, int si, int bi, int tier, int id, Rng r)
    {
        var ts = w.Settlements[si]; var bd = ts.Buildings[bi];
        string where = si == board.Settlement ? "hier im Ort" : $"in {ts.Name}";
        (string dev, (string, int)[] needs, string why)[] devs =
        {
            ("die Wasserpumpe", new[] { ("schrott", 3), ("holz", 2) }, "Ohne Pumpe holen wir das Wasser aus dem Bach, und das macht krank."),
            ("das Notstromaggregat", new[] { ("schrott", 4), ("stoff", 2) }, "Mit Strom können wir nachts Licht machen, ohne Feuer."),
            ("den Funkkasten", new[] { ("sicherung", 1), ("schrott", 2) }, "Vielleicht hört uns jemand. Vielleicht gibt es irgendwo noch Hilfe."),
        };
        var d = devs[tier >= 3 ? r.Int(0, 3) : r.Int(0, 2)];
        // Gerät außen an der Wand gegenüber der Tür
        var off = bd.DoorSide switch { 0 => new Vector2(0, bd.Size.Y / 2 + 0.7f), 1 => new Vector2(-bd.Size.X / 2 - 0.7f, 0), 2 => new Vector2(0, -bd.Size.Y / 2 - 0.7f), _ => new Vector2(bd.Size.X / 2 + 0.7f, 0) };
        var p = bd.Center + off;
        var q = new QuestDef
        {
            Id = id, Type = QuestType.Reparieren, Settlement = board.Settlement, TargetSettlement = si, TargetBuilding = bi, TargetPos = p, Tier = tier,
            Giver = GiverName(r), Place = $"{Noun(bd.Kind)} {where}", Device = d.dev[(d.dev.IndexOf(' ') + 1)..], Needs = d.needs,
            DevicePos = new Vector3(p.X, w.Height(p.X, p.Y) + 0.5f, p.Y), DeviceYaw = bd.DoorSide % 2 == 0 ? 0 : MathF.PI / 2,
            Count = tier >= 3 ? ClearCount[tier - 2] : 0,
        };
        string parts = string.Join(" und ", d.needs.Select(n => $"{n.Item2} × {Actors.Inventory.Defs[n.Item1].Name}"));
        q.Title = $"{Cap(q.Device)} reparieren";
        q.Text = $"„An {KindName(bd.Kind)} {where} ({Dist(board, p)}) steht {d.dev}. {d.why} Du brauchst {parts}.“";
        q.DoneText = "„Sie läuft wieder! Das ändert hier alles. Nimm dir, was du brauchst.“";
        q.Rewards = RewardsFor(tier);
        return q;
    }

    private static QuestDef MakeCombo(WorldGen w, QuestBoard board, Bunker b, int id, Rng r)
    {
        var q = new QuestDef
        {
            Id = id, Type = QuestType.Bergen, Combo = true, Settlement = board.Settlement, Bunker = b.Id, TargetPos = b.Shaft, Tier = MaxTier,
            CargoRoom = b.LockedRoom, Cargo = "die Kühlbox mit dem Impfstoff", Giver = GiverName(r), Place = "Anlage " + Where(w, b, false),
        };
        q.Title = "Hinter der Sicherheitstür";
        q.Text = $"„In der großen Anlage {Where(w, b, false)} ({Dist(board, b.Shaft)}) liegt {q.Cargo} hinter einer Sicherheitstür. Die geht nur mit Strom auf. Also: Sicherung finden, Generator starten, Tür öffnen, Kühlbox holen. Und die Bewohner dort unten sind nicht freundlich.“";
        q.DoneText = "„Das ist mehr wert als alles andere hier. Nimm, was du willst.“";
        q.Rewards = RewardsFor(MaxTier);
        return q;
    }

    private static string Cap(string t) => string.IsNullOrEmpty(t) ? t : char.ToUpper(t[0]) + t[1..];

    private static QuestDef MakeDelivery(QuestBoard board, (string id, int n, string why) dv, int id, Rng r)
    {
        string name = Actors.Inventory.Defs[dv.id].Name;
        var q = new QuestDef
        {
            Id = id, Type = QuestType.Liefern, Settlement = board.Settlement, TargetPos = new Vector2(board.Pos.X, board.Pos.Z),
            Tier = dv.id is "verband" or "konserve" or "wasser" ? 2 : 1, Item = dv.id, Count = dv.n, Giver = GiverName(r), Place = "am Aushang",
        };
        q.Title = $"{dv.n} × {name} liefern";
        q.Text = $"„{dv.why} Leg {dv.n} × {name} in die Ablagekiste unter dem Aushang.“";
        q.DoneText = "„Das hilft uns über die nächsten Tage. Hier, nimm dafür etwas.“";
        q.Rewards = RewardsFor(q.Tier);
        return q;
    }
}

/// <summary>Was die Welt über den Stand eines Auftrags weiß (für die Auswertung ohne Szene prüfbar).</summary>
public struct QuestFacts
{
    public bool Found, Populated, Powered, Carrying, HasItems, Repaired;
    public int Alive;
}

/// <summary>Fortschritt der Aufträge: ein aktiver Auftrag, erledigte und gescheiterte (Kapitel 09: Teilziele, Fehlschlag, Rückkehr, Belohnungswahl).</summary>
public sealed class QuestLog
{
    public const int Running = 0, Carried = 1, Ready = 2;
    public int Active = -1;
    public int Stage;
    public double AcceptedHours;
    public bool Spawned;                 // Befallene am Zielgebäude erzeugt
    public float Progress;               // Verteidigen: Sekunden am Ziel
    public int Visited;                  // Erkunden: besuchte Wegpunkte (Bitmaske)
    public readonly HashSet<int> Done = new(), Failed = new();
    public readonly Dictionary<int, string> Chosen = new();

    public bool IsOpen(QuestDef q) => !Done.Contains(q.Id) && !Failed.Contains(q.Id) && Active != q.Id;

    public void Accept(QuestDef q, double hours) { Active = q.Id; Stage = Running; AcceptedHours = hours; Spawned = false; Progress = 0; Visited = 0; }

    /// <summary>Eilauftrag abgelaufen (Fehlschlag nach Kapitel 09).</summary>
    public bool Expired(QuestDef q, double hours) => q != null && Active == q.Id && q.TimeLimit > 0 && Stage != Ready && hours > AcceptedHours + q.TimeLimit;

    /// <summary>Bewertet den Stand; true, wenn der Auftrag gerade erfüllt wurde.</summary>
    public bool Evaluate(QuestDef q, QuestFacts f)
    {
        if (q == null || Active != q.Id) return false;
        int before = Stage;
        switch (q.Type)
        {
            case QuestType.Suche: if (f.Found) Stage = Ready; break;
            case QuestType.Raeumen: if (f.Populated && f.Alive == 0) Stage = Ready; break;
            case QuestType.Strom: if (f.Powered) Stage = Ready; break;
            case QuestType.Liefern: Stage = f.HasItems ? Ready : Running; break;
            case QuestType.Verteidigen: if (Progress >= q.Hold) Stage = Ready; break;
            case QuestType.Erkunden: if (q.Waypoints != null && Visited == (1 << q.Waypoints.Length) - 1) Stage = Ready; break;
            case QuestType.Reparieren: if (f.Repaired) Stage = Ready; break;
            case QuestType.Bergen: Stage = f.Carrying ? Ready : Stage == Ready ? Carried : Stage; break;   // verloren (Tod): zurück zum Rucksack
        }
        return Stage == Ready && before != Ready && q.Type != QuestType.Liefern;
    }

    public void Complete(QuestDef q, Reward r) { Done.Add(q.Id); Chosen[q.Id] = r.Label; Active = -1; Stage = Running; Spawned = false; }
    public void Abandon(QuestDef q) { Failed.Add(q.Id); Active = -1; Stage = Running; Spawned = false; }
}
