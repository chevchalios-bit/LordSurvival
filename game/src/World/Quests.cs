using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Auftragsarten nach Kapitel 09 (Suche, Räumung, Bergung, Versorgung). Kombination und Grabung folgen.</summary>
public enum QuestType : byte { Suche, Raeumen, Bergen, Strom }

public sealed record Reward(string Label, (string id, int n)[] Items);

/// <summary>Ein Auftrag am Aushang einer Siedlung. Wird aus dem Seed erzeugt, ist also in jeder Welt gleich.</summary>
public sealed class QuestDef
{
    public int Id;
    public QuestType Type;
    public int Settlement;      // Aushang
    public int Bunker;          // Zielanlage
    public int Tier;
    public int CargoRoom = -1;  // nur Bergen
    public string Giver, Title, Text, DoneText, Cargo;
    public Reward[] Rewards;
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
    private static readonly string[] First = { "Hilde", "Aurel", "Benno", "Marit", "Ottilie", "Jorin", "Fenja", "Wendelin", "Ruth", "Kasimir", "Lene", "Theodor", "Ida", "Konrad", "Swantje", "Edvard", "Greta", "Anselm" };
    private static readonly string[] Last = { "Brack", "Lindholm", "Ostermann", "Kral", "Weidinger", "Hafner", "Struve", "Möllinger", "Tenbrink", "Zapf", "Achterberg", "Rieger", "Pfannstiel", "Odenwald" };
    private static readonly string[] From = { "aus der Mühle", "vom Gemeindeladen", "von der Feuerwache", "aus dem Pfarrhaus", "vom Sägewerk", "aus der alten Schule", "vom Wasserwerk", "aus der Molkerei" };
    private static readonly string[] Cargos =
    {
        "eine Blechkassette mit Familienpapieren", "einen Kurzwellenempfänger in Wachstuch", "eine Kühlbox mit Impfampullen",
        "das Tagebuch meiner Tochter", "die Werkzeugrolle meines Vaters", "die Grundbuchakten der Gemeinde", "eine Kiste Saatgut, sauber beschriftet",
    };

    /// <summary>Belohnungen je Stufe: Spieler wählt eine davon (Kapitel 09: Belohnungswahl).</summary>
    public static Reward[] RewardsFor(int tier) => tier switch
    {
        1 => new[]
        {
            new Reward("Vorräte", new[] { ("konserve", 3), ("wasser", 3) }),
            new Reward("Verbandszeug", new[] { ("verband", 3), ("schiene", 1) }),
            new Reward("Werkstoff", new[] { ("holz", 6), ("schrott", 3) }),
        },
        2 => new[]
        {
            new Reward("Vorräte", new[] { ("konserve", 5), ("wasser", 5) }),
            new Reward("Arznei", new[] { ("verband", 4), ("antibiotika", 1), ("schiene", 1) }),
            new Reward("Grabwerkzeug", new[] { ("spitzhacke", 1), ("schaufel", 1) }),
        },
        _ => new[]
        {
            new Reward("Großer Vorrat", new[] { ("konserve", 8), ("wasser", 8) }),
            new Reward("Arzneikoffer", new[] { ("antibiotika", 3), ("verband", 5), ("schiene", 2) }),
            new Reward("Schweres Werkzeug", new[] { ("vorschlaghammer", 1), ("spitzhacke", 1) }),
        },
    };

    public static void Generate(WorldGen w, Rng r)
    {
        w.Quests.Clear(); w.Boards.Clear();
        var cargoUsed = new HashSet<int>();
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            if (s.Type is not (SettlementType.Town or SettlementType.Village or SettlementType.Hamlet)) continue;
            var near = w.Bunkers.Where(b => b.Shaft.DistanceTo(s.Pos) < 1800f).OrderBy(b => b.Shaft.DistanceTo(s.Pos)).ToList();
            // große Anlage (Stufe 3) darf weiter weg liegen: ersetzt den letzten Platz
            var big = w.Bunkers.Where(b => b.Tier == 3 && b.Shaft.DistanceTo(s.Pos) < 3200f).OrderBy(b => b.Shaft.DistanceTo(s.Pos)).FirstOrDefault();
            if (big != null && !near.Take(3).Contains(big)) { if (near.Count >= 3) near.Insert(2, big); else near.Add(big); }
            if (near.Count == 0) continue;
            if (!PlaceBoard(w, s, si, r, out var board)) continue;
            w.Boards.Add(board);
            int want = Math.Min(3, near.Count);
            var usedHere = new HashSet<QuestType>();
            for (int k = 0; k < want; k++)
            {
                var b = near[k];
                var types = b.Tier switch
                {
                    1 => new List<QuestType> { QuestType.Suche, QuestType.Bergen },
                    2 => new List<QuestType> { QuestType.Raeumen, QuestType.Bergen, QuestType.Suche },
                    _ => new List<QuestType> { QuestType.Strom, QuestType.Raeumen, QuestType.Bergen },
                };
                if (cargoUsed.Contains(b.Id)) types.Remove(QuestType.Bergen);
                // Abwechslung am selben Aushang: bereits vergebene Arten nur, wenn nichts anderes bleibt
                var fresh = types.Where(x => !usedHere.Contains(x)).ToList();
                if (fresh.Count > 0) types = fresh;
                var t = types[r.Int(0, types.Count)];
                var q = Make(w, s, board, b, t, w.Quests.Count, r);
                if (t == QuestType.Bergen)
                {
                    q.CargoRoom = CargoRoomOf(b);
                    if (q.CargoRoom < 0) { t = b.Tier == 1 ? QuestType.Suche : QuestType.Raeumen; q = Make(w, s, board, b, t, w.Quests.Count, r); }
                    else cargoUsed.Add(b.Id);
                }
                usedHere.Add(q.Type);
                w.Quests.Add(q);
            }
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

    private static QuestDef Make(WorldGen w, Settlement s, QuestBoard board, Bunker b, QuestType t, int id, Rng r)
    {
        string giver = $"{First[r.Int(0, First.Length)]} {Last[r.Int(0, Last.Length)]}";
        string from = From[r.Int(0, From.Length)];
        string dir = Direction(new Vector2(board.Pos.X, board.Pos.Z), b.Shaft, out float dist);
        float d50 = MathF.Max(50, MathF.Round(dist / 50f) * 50f);
        string where = Where(w, b, t == QuestType.Suche);
        var q = new QuestDef { Id = id, Type = t, Settlement = board.Settlement, Bunker = b.Id, Tier = b.Tier, Giver = $"{giver} ({from})" };
        switch (t)
        {
            case QuestType.Suche:
                q.Title = "Schutzraum aufspüren";
                q.Text = $"„Vor dem Ausbruch haben sie heimlich einen Schutzraum gebaut, {where}, ungefähr {d50:0} m Richtung {dir}. Finde den Zugang. Dann wissen wir, wohin wir fliehen können.“";
                q.DoneText = "„Es gibt ihn wirklich! Das spricht sich schnell herum. Nimm dir etwas aus der Ablagekiste.“";
                q.Tier = Math.Max(1, b.Tier - 1);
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
}

/// <summary>Was die Welt über den Stand eines Auftrags weiß (für die Auswertung ohne Szene prüfbar).</summary>
public struct QuestFacts
{
    public bool Found, Populated, Powered, Carrying;
    public int Alive;
}

/// <summary>Fortschritt der Aufträge: ein aktiver Auftrag, erledigte und gescheiterte (Kapitel 09: Teilziele, Fehlschlag, Rückkehr, Belohnungswahl).</summary>
public sealed class QuestLog
{
    public const int Running = 0, Carried = 1, Ready = 2;
    public int Active = -1;
    public int Stage;
    public double AcceptedHours;
    public readonly HashSet<int> Done = new(), Failed = new();
    public readonly Dictionary<int, string> Chosen = new();

    public bool IsOpen(QuestDef q) => !Done.Contains(q.Id) && !Failed.Contains(q.Id) && Active != q.Id;

    public void Accept(QuestDef q, double hours) { Active = q.Id; Stage = Running; AcceptedHours = hours; }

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
            case QuestType.Bergen: Stage = f.Carrying ? Ready : Stage == Ready ? Carried : Stage; break;   // verloren (Tod): zurück zum Rucksack
        }
        return Stage == Ready && before != Ready;
    }

    public void Complete(QuestDef q, Reward r) { Done.Add(q.Id); Chosen[q.Id] = r.Label; Active = -1; Stage = Running; }
    public void Abandon(QuestDef q) { Failed.Add(q.Id); Active = -1; Stage = Running; }
}
