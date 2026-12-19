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
    public int WaveSpawned;       // in der laufenden Welle erzeugt
    public double WaveStart;      // Beginn der laufenden Welle (Spielminuten)
    public float PauseLeft;       // Pause vor der laufenden Welle (Sekunden)
    public int Players = 1;       // Spieler beim Beginn (gleichzeitig = Welle × Spieler)
    public int Rested;            // beim Beginn stillgelegte reguläre Zombies
    public int Replaced;          // Ersatzspawns (zu weit abgehängte Gegner neu gesetzt)
    public bool Warned;           // Warnung für NextDay ausgegeben
}

public enum BloodMoonPhase : byte { None, Warning, Night }

/// <summary>
/// Blutmond (Kapitel 10, eigener Zeitplan unabhängig von den Wanderhorden 10b): Intervall mit Zufallsfenster, Warnung,
/// Beginn und Ende aus der Weltuhr, Gruppenstufe, Wellenbudget, Höchstzahl gleichzeitiger Gegner, Ersatzspawns.
/// Reine Logik ohne Szene, damit die Nacht ohne Grafik geprüft werden kann. Alle Zahlen sind Startwerte für die Balance.
/// </summary>
/// <summary>Hordengruppe (10g): nur diese Figuren kommen zur Blutmond-Horde (wie die Hordengruppen im Vorbild), nie reguläre Ortszombies.</summary>
public sealed class HordeGroup
{
    public string Name = "horde_schlurfer";
    public float SpeedMul = 1f, HpMul = 1f;
    public float SprintShare;           // Anteil Sprinter (laufen 1,35× schneller)
}

/// <summary>Eine Welle einer Stufe: Gruppe, Gesamtzahl (999 = bis zum Morgen), gleichzeitig je Spieler, Dauer in Spielstunden, Pause danach in Sekunden.</summary>
public sealed class HordeWave
{
    public string Group = "horde_schlurfer";
    public int Num = 12, MaxAlive = 8;
    public float Hours = 2f, PauseSec = 20f;
    public bool Endless => Num >= BloodMoon.EndlessNum;
}

/// <summary>Sprosse der Stufenleiter: gilt ab dieser Gruppenstufe bis zur nächsten Sprosse.</summary>
public sealed class HordeStage
{
    public int Stage = 1;
    public HordeWave[] Waves = Array.Empty<HordeWave>();
}

/// <summary>Einstellbare Werte des Blutmonds (10c/10g: Startwerte für die Balance). Datei data/blutmond.json, überschreibbar im Benutzerordner.</summary>
public sealed class BloodMoonSettings
{
    public int Interval = 7;            // Tage zwischen zwei Nächten
    public int Window = 1;              // Zufallsfenster ± Tage
    public int WarnHour = 18, StartHour = 22, EndHour = 4;
    public float ReplaceDistance = 140f;   // weiter weg = abgehängt → Ersatzspawn näher am Spieler
    public int AliveMax = 150;          // Obergrenze gleichzeitiger Hordenzombies in der Welt (alle Spieler zusammen); Wert nach Messung L8
    public float WaveNextFraction = 0.25f;  // nächste Welle, wenn die laufende ganz erzeugt und auf diesen Anteil geschrumpft ist
    public int KillsPerLevel = 40, QuestsPerLevel = 2;
    public float PartyFalloff = 0.5f;   // Gruppenstufe im Koop: höchster Spieler ×1, zweiter ×0,5, dritter ×0,25 …
    public float ToughnessMaxBonus = 1f; public int ToughnessFullLevel = 40;
    public float SpawnMinDistance = 38f, SpawnMaxDistance = 60f;
    public bool RestRegulars = true;    // reguläre Zombies sind in der Nacht abgeschaltet, ohne Ausnahme (Lord 7./8.12., Master 10g Nachtrag I)
    public HordeGroup[] Groups = BloodMoon.DefaultGroups();
    public HordeStage[] Stages = BloodMoon.DefaultStages();
}

public static class BloodMoon
{
    public const int EndlessNum = 999;
    private static readonly int[] GroupFrom = { 0, 15, 40, 80 };   // vor S: S baut die Leiter daraus
    public static BloodMoonSettings S = new();
    /// <summary>Einstellung „Blutmond“ an/aus (7DtD BloodMoonFrequency 0). Aus: keine Warnung und keine neue Nacht; eine laufende Nacht endet normal.</summary>
    public static bool Enabled => GameRules.BloodMoonOn;
    /// <summary>Spieleinstellung „Hordenzombies je Spieler“ (wie Blood Moon Enemy Count im Vorbild, Lord 8.12.): höchstens so viele gleichzeitig je Spieler,
    /// zusätzlich zur Stufenleiter und zur Weltobergrenze AliveMax. Standard 64, höchstens 150 (Lord 8.12. 09:09, Nachtrag L).</summary>
    public static int EnemyCount = 64;
    public static readonly int[] EnemyCountSteps = { 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 150 };
    private static int PerPlayer(int waveAlive) => Math.Min(waveAlive, Math.Max(1, EnemyCount));
    public static int Interval => S.Interval;
    public static int Window => S.Window;
    public static int WarnHour => S.WarnHour;
    public static int StartHour => S.StartHour;
    public static int EndHour => S.EndHour;
    public static float ReplaceDistance => S.ReplaceDistance;

    /// <summary>Hordengruppen (10g), Reihenfolge = Härte. Eigene Figuren nur für den Blutmond, getrennt von den Ortszombies.</summary>
    public static HordeGroup[] DefaultGroups() => new[]
    {
        new HordeGroup { Name = "horde_schlurfer", SpeedMul = 1.00f, HpMul = 1.00f, SprintShare = 0.00f },
        new HordeGroup { Name = "horde_laeufer",   SpeedMul = 1.10f, HpMul = 1.10f, SprintShare = 0.15f },
        new HordeGroup { Name = "horde_wild",      SpeedMul = 1.20f, HpMul = 1.25f, SprintShare = 0.40f },
        new HordeGroup { Name = "horde_verseucht", SpeedMul = 1.25f, HpMul = 1.60f, SprintShare = 0.50f },
    };
    private static string GroupAt(int gs) { int g = 0; for (int k = 0; k < GroupFrom.Length; k++) if (gs >= GroupFrom[k]) g = k; return DefaultGroups()[g].Name; }

    /// <summary>
    /// Stufenleiter wie im Vorbild (Sprossen, Wellen mit Gesamtzahl, gleichzeitig je Spieler, Dauer, Pause; frühe Wellen greifen auf die
    /// Gruppe einer tieferen Sprosse zurück, ab Stufe 60 läuft die letzte Welle bis zum Morgen). Gleichzeitig: 8 bei Stufe 1, +0,95 je Stufe, höchstens 150.
    /// </summary>
    public static HordeStage[] DefaultStages()
    {
        int[] rungs = { 1, 5, 10, 15, 20, 25, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200 };
        var st = new HordeStage[rungs.Length];
        for (int r = 0; r < rungs.Length; r++)
        {
            int gs = rungs[r];
            int alive = Math.Min(150, (int)MathF.Round(8 + (gs - 1) * 0.95f));
            int n = gs < 10 ? 2 : gs < 40 ? 3 : 4;
            var w = new HordeWave[n];
            for (int k = 0; k < n; k++)
            {
                bool last = k == n - 1;
                w[k] = new HordeWave
                {
                    Group = GroupAt(gs - (n - 1 - k) * 10),
                    MaxAlive = alive,
                    Num = last && gs >= 60 ? EndlessNum : (int)MathF.Round(alive * (1.5f + 0.5f * k)),
                    Hours = last ? 6f : 2f,
                    PauseSec = k == 0 ? 30f : 20f,
                };
            }
            st[r] = new HordeStage { Stage = gs, Waves = w };
        }
        return st;
    }

    /// <summary>Werte aus JSON laden (fehlende Felder behalten den Startwert). Gibt eine Meldung bei Fehlern zurück.</summary>
    public static string Load(string json)
    {
        try
        {
            var s = System.Text.Json.JsonSerializer.Deserialize<BloodMoonSettings>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true, ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (s == null) return "leer";
            if (s.Interval < 1 || s.Window < 0 || s.Window >= s.Interval || s.AliveMax < 1) return "ungültige Werte";
            if (s.Stages == null || s.Stages.Length == 0 || s.Groups == null || s.Groups.Length == 0) return "keine Stufen oder Gruppen";
            for (int k = 0; k < s.Stages.Length; k++)
            {
                var st = s.Stages[k];
                if (st?.Waves == null || st.Waves.Length == 0 || (k > 0 && st.Stage <= s.Stages[k - 1].Stage)) return $"Stufe {k} ungültig (aufsteigend, mit Wellen)";
                foreach (var w in st.Waves)
                    if (w == null || w.Num < 1 || w.MaxAlive < 1 || w.Hours <= 0 || Array.FindIndex(s.Groups, g => g.Name == w.Group) < 0) return $"Welle in Stufe {st.Stage} ungültig";
            }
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

    /// <summary>Gruppenstufe eines Spielers aus überlebten Tagen, Kills und erledigten Aufträgen.</summary>
    public static int GroupLevel(int day, int kills, int questsDone) => 1 + day + kills / Math.Max(1, S.KillsPerLevel) + questsDone / Math.Max(1, S.QuestsPerLevel);

    /// <summary>Gruppenstufe einer Gruppe (wie im Vorbild): absteigend sortiert, höchster ×1, jeder weitere halb so stark gewichtet. Sortiert das Feld.</summary>
    public static int PartyLevel(int[] levels)
    {
        if (levels == null || levels.Length == 0) return 1;
        Array.Sort(levels); float sum = 0, wgt = 1f;
        for (int k = levels.Length - 1; k >= 0; k--) { sum += levels[k] * wgt; wgt *= S.PartyFalloff; }
        return Math.Max(1, (int)sum);
    }

    /// <summary>Höchste Sprosse ≤ Gruppenstufe.</summary>
    public static HordeStage StageFor(int gl)
    {
        var st = S.Stages; var best = st[0];
        for (int k = 0; k < st.Length; k++) if (st[k].Stage <= gl) best = st[k];
        return best;
    }

    public static HordeGroup Group(string name)
    {
        foreach (var g in S.Groups) if (g.Name == name) return g;
        return S.Groups[0];
    }

    /// <summary>Gegner der ganzen Nacht (endlose Welle zählt mit ihrer Gleichzeitig-Zahl, ist aber nicht begrenzt).</summary>
    public static int Budget(int gl, int players = 1)
    {
        int b = 0;
        foreach (var w in StageFor(gl).Waves) b += w.Endless ? w.MaxAlive * Math.Max(1, players) : w.Num * Math.Max(1, players);
        return b;
    }
    /// <summary>Höchstens gleichzeitig aktive Hordenzombies (10c/10g: Blutmond getrennt budgetiert, Weltobergrenze AliveMax).</summary>
    public static int MaxAlive(int gl, int players = 1)
    {
        int m = 0;
        foreach (var w in StageFor(gl).Waves) m = Math.Max(m, w.MaxAlive);
        return Math.Min(S.AliveMax, PerPlayer(m) * Math.Max(1, players));
    }
    public static int WaveSize(int gl) => MaxAlive(gl);
    /// <summary>Zähigkeit nach Gruppenstufe.</summary>
    public static float Toughness(int gl) => 1f + S.ToughnessMaxBonus * MathF.Min(1f, gl / (float)Math.Max(1, S.ToughnessFullLevel));

    /// <summary>Gruppe der laufenden Welle (für neue Hordenzombies).</summary>
    public static HordeGroup CurrentGroup(BloodMoonState s)
    {
        var w = StageFor(s.GroupLevel).Waves;
        return Group(w[Math.Clamp(s.Wave - 1, 0, w.Length - 1)].Group);
    }

    public static int DayOf(double gameMinutes) => (int)Math.Floor(gameMinutes / 1440.0);
    public static double HourOf(double gameMinutes) => (gameMinutes % 1440.0) / 60.0;

    /// <summary>Zeitfenster der Nacht eines Tages in Spielminuten.</summary>
    public static (double start, double end) NightOf(int day) => (day * 1440.0 + StartHour * 60.0, (day + 1) * 1440.0 + EndHour * 60.0);

    public static BloodMoonPhase Phase(BloodMoonState s, double gameMinutes)
    {
        if (s.ActiveDay >= 0) return BloodMoonPhase.Night;
        if (!Enabled) return BloodMoonPhase.None;
        int d = DayOf(gameMinutes);
        if (d == s.NextDay && HourOf(gameMinutes) >= WarnHour) return BloodMoonPhase.Warning;
        return BloodMoonPhase.None;
    }

    public static bool Active(BloodMoonState s) => s != null && s.ActiveDay >= 0;

    public enum Event : byte { None, Warn, Start, End }

    /// <summary>
    /// Takt des Blutmonds. Liefert ein Ereignis und die Zahl neu zu erzeugender Hordenzombies.
    /// Wellen wie im Vorbild: jede Welle hat Gesamtzahl, gleichzeitig je Spieler und Dauer; sie endet, wenn alles erzeugt und auf
    /// ein Viertel geschrumpft ist oder die Dauer abläuft, danach Pause. Ist die letzte Welle erledigt, kommt bis zum Morgen nichts mehr.
    /// Tod und Laden ändern den Zustand nicht; eine beendete Nacht startet nie erneut (DoneDay). alive zählt nur Hordenzombies.
    /// </summary>
    public static Event Tick(BloodMoonState s, ulong seed, double gameMinutes, int alive, int day, int kills, int questsDone, out int spawn, float dtSec = 0.5f, int players = 1)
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
            if (Enabled && gameMinutes >= st && gameMinutes < en && s.DoneDay != s.NextDay)
            {
                s.ActiveDay = s.NextDay;
                s.GroupLevel = GroupLevel(day, kills, questsDone);
                s.Players = Math.Max(1, players);
                s.Budget = Budget(s.GroupLevel, s.Players);
                s.Spawned = 0; s.Killed = 0; s.Wave = 1; s.Replaced = 0; s.WaveSpawned = 0; s.WaveStart = gameMinutes; s.PauseLeft = 0;
                spawn = WaveRoom(s, alive);
                s.Spawned += spawn; s.WaveSpawned += spawn;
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
        var waves = StageFor(s.GroupLevel).Waves;
        if (s.Wave > waves.Length) return Event.None;            // alle Wellen erledigt: Ruhe bis zum Morgen
        if (s.PauseLeft > 0) { s.PauseLeft -= dtSec; if (s.PauseLeft > 0) return Event.None; s.WaveStart = gameMinutes; }
        var w = waves[s.Wave - 1];
        int cap = Math.Min(S.AliveMax, PerPlayer(w.MaxAlive) * s.Players);
        bool allOut = !w.Endless && s.WaveSpawned >= w.Num * s.Players;
        bool timeUp = gameMinutes - s.WaveStart >= w.Hours * 60.0;
        if ((allOut && alive <= (int)(cap * S.WaveNextFraction)) || timeUp)
        {
            s.PauseLeft = w.PauseSec;
            s.Wave++; s.WaveSpawned = 0; s.WaveStart = gameMinutes;
            return Event.None;
        }
        spawn = WaveRoom(s, alive);
        s.Spawned += spawn; s.WaveSpawned += spawn;
        return Event.None;
    }

    private static int WaveRoom(BloodMoonState s, int alive)
    {
        var waves = StageFor(s.GroupLevel).Waves;
        if (s.Wave < 1 || s.Wave > waves.Length || s.PauseLeft > 0) return 0;
        var w = waves[s.Wave - 1];
        int cap = Math.Min(S.AliveMax, PerPlayer(w.MaxAlive) * s.Players);
        int left = w.Endless ? int.MaxValue : w.Num * s.Players - s.WaveSpawned;
        return Math.Max(0, Math.Min(cap - alive, left));
    }

    /// <summary>Ein abgehängter Gegner wird entfernt und als Ersatz neu gesetzt: zählt nicht gegen Welle und Budget.</summary>
    public static void Replace(BloodMoonState s) { s.Spawned = Math.Max(0, s.Spawned - 1); s.WaveSpawned = Math.Max(0, s.WaveSpawned - 1); s.Replaced++; }
}
