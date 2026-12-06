using System;
using LordSurvival.Core;

namespace LordSurvival.Actors;

/// <summary>Zustand des Blutmonds (gespeichert). Tage sind 0-basiert (Weltuhr-Tag 1 = 0).</summary>
public sealed class BloodMoonState
{
    public int NextDay = -1;      // nächste Blutmondnacht (beginnt an diesem Tag um 22 Uhr)
    public int ActiveDay = -1;    // laufende Nacht, -1 = keine
    public int DoneDay = -1;      // zuletzt beendete Nacht: verhindert einen Doppelstart
    public int GroupLevel;        // beim Beginn festgelegt
    public int Budget;            // Gegner für die ganze Nacht
    public int Spawned;           // davon erzeugt (Ersatzspawns zählen nicht doppelt)
    public int Killed;
    public int Wave;              // laufende Welle (ab 1)
    public int Replaced;          // Ersatzspawns (zu weit abgehängte Gegner neu gesetzt)
    public bool Warned;           // Warnung für NextDay ausgegeben
}

public enum BloodMoonPhase : byte { None, Warning, Night }

/// <summary>
/// Blutmond (Kapitel 10, eigener Zeitplan unabhängig von den Wanderhorden 10b): Intervall mit Zufallsfenster, Warnung,
/// Beginn und Ende aus der Weltuhr, Gruppenstufe, Wellenbudget, Höchstzahl gleichzeitiger Gegner, Ersatzspawns.
/// Reine Logik ohne Szene, damit die Nacht ohne Grafik geprüft werden kann. Alle Zahlen sind Startwerte für die Balance.
/// </summary>
/// <summary>Einstellbare Werte des Blutmonds (10c: Startwerte für die Balance). Datei data/blutmond.json, überschreibbar im Benutzerordner.</summary>
public sealed class BloodMoonSettings
{
    public int Interval = 7;            // Tage zwischen zwei Nächten
    public int Window = 1;              // Zufallsfenster ± Tage
    public int WarnHour = 18, StartHour = 22, EndHour = 4;
    public float ReplaceDistance = 140f;   // weiter weg = abgehängt → Ersatzspawn näher am Spieler
    public int BudgetBase = 12, BudgetPerLevel = 3, BudgetMax = 400;
    public int AliveBase = 8, AliveLevelDivisor = 2, AliveMax = 64;
    public float WaveNextFraction = 0.25f;  // nächste Welle, wenn die laufende auf diesen Anteil geschrumpft ist
    public int KillsPerLevel = 40, QuestsPerLevel = 2;
    public float ToughnessMaxBonus = 1f; public int ToughnessFullLevel = 40;
    public float SpawnMinDistance = 38f, SpawnMaxDistance = 60f;
}

public static class BloodMoon
{
    public static BloodMoonSettings S = new();
    public static int Interval => S.Interval;
    public static int Window => S.Window;
    public static int WarnHour => S.WarnHour;
    public static int StartHour => S.StartHour;
    public static int EndHour => S.EndHour;
    public static float ReplaceDistance => S.ReplaceDistance;

    /// <summary>Werte aus JSON laden (fehlende Felder behalten den Startwert). Gibt eine Meldung bei Fehlern zurück.</summary>
    public static string Load(string json)
    {
        try
        {
            var s = System.Text.Json.JsonSerializer.Deserialize<BloodMoonSettings>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (s == null) return "leer";
            if (s.Interval < 1 || s.Window < 0 || s.Window >= s.Interval || s.AliveMax < 1 || s.BudgetMax < 1 || s.AliveLevelDivisor < 1) return "ungültige Werte";
            S = s;
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    /// <summary>Nächste Nacht nach einem Tag: Intervall plus Zufallsfenster, deterministisch aus Seed und Tag.</summary>
    public static int ScheduleAfter(ulong seed, int afterDay)
    {
        var r = new Rng(Rng.Mix(seed ^ 0xB100D, (ulong)(afterDay + 1000)));
        return afterDay + Interval + r.Int(-Window, Window + 1);
    }

    /// <summary>Erste Nacht der Welt: Tag 7 ± 1 (Weltuhr-Tag), also Index 6 ± 1.</summary>
    public static int First(ulong seed) => ScheduleAfter(seed, -1);

    /// <summary>Gruppenstufe aus überlebten Tagen, Kills und erledigten Aufträgen (Solo; im Koop später Mittel der Gruppe).</summary>
    public static int GroupLevel(int day, int kills, int questsDone) => 1 + day + kills / Math.Max(1, S.KillsPerLevel) + questsDone / Math.Max(1, S.QuestsPerLevel);

    /// <summary>Gegner der ganzen Nacht.</summary>
    public static int Budget(int gl) => Math.Min(S.BudgetMax, S.BudgetBase + gl * S.BudgetPerLevel);
    /// <summary>Höchstens gleichzeitig aktive Gegner (10c: Blutmond getrennt budgetiert).</summary>
    public static int MaxAlive(int gl) => Math.Min(S.AliveMax, S.AliveBase + gl / S.AliveLevelDivisor);
    /// <summary>Wellengröße; die nächste Welle beginnt, wenn die laufende auf ein Viertel geschrumpft ist.</summary>
    public static int WaveSize(int gl) => MaxAlive(gl);
    /// <summary>Zähigkeit nach Gruppenstufe.</summary>
    public static float Toughness(int gl) => 1f + S.ToughnessMaxBonus * MathF.Min(1f, gl / (float)Math.Max(1, S.ToughnessFullLevel));

    public static int DayOf(double gameMinutes) => (int)Math.Floor(gameMinutes / 1440.0);
    public static double HourOf(double gameMinutes) => (gameMinutes % 1440.0) / 60.0;

    /// <summary>Zeitfenster der Nacht eines Tages in Spielminuten.</summary>
    public static (double start, double end) NightOf(int day) => (day * 1440.0 + StartHour * 60.0, (day + 1) * 1440.0 + EndHour * 60.0);

    public static BloodMoonPhase Phase(BloodMoonState s, double gameMinutes)
    {
        if (s.ActiveDay >= 0) return BloodMoonPhase.Night;
        int d = DayOf(gameMinutes);
        if (d == s.NextDay && HourOf(gameMinutes) >= WarnHour) return BloodMoonPhase.Warning;
        return BloodMoonPhase.None;
    }

    public enum Event : byte { None, Warn, Start, End }

    /// <summary>
    /// Takt des Blutmonds. Liefert ein Ereignis und die Zahl neu zu erzeugender Gegner (Welle, Budget und Höchstzahl beachtet).
    /// Tod und Laden ändern den Zustand nicht; eine beendete Nacht startet nie erneut (DoneDay).
    /// </summary>
    public static Event Tick(BloodMoonState s, ulong seed, double gameMinutes, int alive, int day, int kills, int questsDone, out int spawn)
    {
        spawn = 0;
        if (s.NextDay < 0) s.NextDay = First(seed);
        // verpasste Nacht (z. B. Zeitsprung beim Laden über das Ende hinaus): als erledigt buchen, nicht nachholen
        if (s.ActiveDay < 0 && gameMinutes >= NightOf(s.NextDay).end)
        {
            s.DoneDay = s.NextDay; s.NextDay = ScheduleAfter(seed, s.DoneDay); s.Warned = false;
        }
        if (s.ActiveDay < 0)
        {
            var (st, en) = NightOf(s.NextDay);
            if (gameMinutes >= st && gameMinutes < en && s.DoneDay != s.NextDay)
            {
                s.ActiveDay = s.NextDay;
                s.GroupLevel = GroupLevel(day, kills, questsDone);
                s.Budget = Budget(s.GroupLevel);
                s.Spawned = 0; s.Killed = 0; s.Wave = 1; s.Replaced = 0;
                spawn = Math.Min(WaveSize(s.GroupLevel), s.Budget);
                s.Spawned += spawn;
                return Event.Start;
            }
            if (!s.Warned && Phase(s, gameMinutes) == BloodMoonPhase.Warning) { s.Warned = true; return Event.Warn; }
            return Event.None;
        }
        // laufende Nacht
        if (gameMinutes >= NightOf(s.ActiveDay).end)
        {
            s.DoneDay = s.ActiveDay; s.ActiveDay = -1;
            s.NextDay = ScheduleAfter(seed, s.DoneDay); s.Warned = false;
            return Event.End;
        }
        int ws = WaveSize(s.GroupLevel);
        int waveCap = Math.Min(s.Budget, s.Wave * ws);
        if (s.Spawned >= waveCap && s.Spawned < s.Budget && alive <= (int)(ws * S.WaveNextFraction))
        {
            s.Wave++;
            waveCap = Math.Min(s.Budget, s.Wave * ws);
        }
        int room = MaxAlive(s.GroupLevel) - alive;
        spawn = Math.Max(0, Math.Min(room, waveCap - s.Spawned));
        s.Spawned += spawn;
        return Event.None;
    }

    /// <summary>Ein abgehängter Gegner wird entfernt und als Ersatz neu gesetzt: zählt nicht gegen das Budget.</summary>
    public static void Replace(BloodMoonState s) { s.Spawned = Math.Max(0, s.Spawned - 1); s.Replaced++; }
}
