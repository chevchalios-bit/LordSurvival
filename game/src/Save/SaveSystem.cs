using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Save;

public sealed class ZombieRec
{
    public float X, Z, H, Hp, Sp, S, Lat, HX, HZ, Sc;
    public int St, Hid, Tint;
    public int B;          // Bunker + 1 (0 = Oberfläche)
    public int Q;          // 1 = Auftragsgegner
    public int Ho;         // Haus + 1 (0 = draußen)
    public int Fl;         // Geschoss im Haus (M2-20b)
    public int Sl;         // 1 = schläft
    public int Bm;         // 1 = Blutmondgegner
    public int Mm;         // Gliedverlust (10f): Bit 0 kriecht, Bit 1 einhändig
    public int Rs;         // Ruhemodus Blutmond (10g): 1 ruht, 2 in dieser Nacht wach
    public int Sv;         // Zombie-Variante (Index in zombie_arten.json, 0 = keine)
    public int Sa;         // Zombie-Art (Index in zombie_arten.json, 0 = Schlurfer)
    public int Gm;         // Gore-Maske (abgetrennte Bereiche, VfxGore-Bits)
    public long Tile;
}

public sealed class HordeRec
{
    public int Id, Cls, Size, Alive, Losses;
    public float Speed, Width;
    public double Spawned;
    public float[] RouteX, RouteZ;
}

public sealed class BackpackRec { public float X, Y, Z; public Dictionary<string, int> Items = new(); public Dictionary<string, List<float[]>> Durables; }

/// <summary>Eigener Kartenwegpunkt (Master v18 12a Karte).</summary>
public sealed class WaypointRec { public string Name; public float X, Z; }

public sealed class TileRec { public long Key; public int Target, Alive, Killed, Repop; public double Last; }

public sealed class SaveData
{
    public int FormatVersion = SaveSystem.FormatVersion;
    public string Seed;
    public int WorldSize;
    public string Generator;
    public string Profile = SaveSystem.DefaultProfile;   // Spielprofil, beim Anlegen der Welt festgelegt (Vorspann: verbindliche Spielprofile)
    public double GameMinutes;
    public double RealPlaySeconds;
    public string Weather;
    public float Wetness;
    public double NextWeatherHours;
    public float PX, PY, PZ, Yaw, Pitch;
    public float Health, Stamina, Food, Water;
    /// <summary>Kerntemperatur und Körpernässe (0 = alter Spielstand, gilt als Normal).</summary>
    public float BodyTemp, BodyWet;
    /// <summary>Aktivitäts-Skills (Lernen durch Tun): Stufe und XP je Skill.</summary>
    public Dictionary<string, int> SkillLevels = new();
    public Dictionary<string, float> SkillXp = new();
    /// <summary>Gelesene Bücher (Ids aus buchserien.json).</summary>
    public List<string> BooksRead = new();
    public List<(int type, float rem, int stacks, string src, float level)> Effects = new();   // level: Infektionsfortschritt (Code-QS 8.12. P1-2), alte Stände ohne Feld = 0
    public Dictionary<string, int> Inventory = new();
    public Dictionary<string, List<float[]>> Durables;   // Werkzeuge/Waffen: je Stück [Qualität, Zustand]
    public Dictionary<string, int> Rounds;   // Patronen im Magazin je Schusswaffe (W1 Makarov, Player.Rounds)
    public List<int> LootedContainers = new();
    public List<ContainerRec> Containers;   // Inhalt geöffneter Kisten und Lagerkisten (Board V9)
    public List<ZombieRec> Zombies = new();
    public List<HordeRec> Hordes = new();
    public int NextHordeId;
    public double NextHordeHours;
    public List<TileRec> Tiles = new();
    public int Kills;
    public PlayerXp Xp;              // R-X1 Erfahrung/Stufe (fehlt in alten Ständen → aus Kills nachgerechnet)
    public BloodMoonState BloodMoon;
    public LordSurvival.Power.PowerWorld.State Power;   // Strom, Fallen, Geschütze (Kap. 11 Netz, 10g; fehlt in alten Ständen = leeres Netz)
    public List<BackpackRec> Backpacks = new();
    public string WeatherTarget;
    public string WarningText;
    public float SpawnX, SpawnZ;
    public string CreatedUtc;
    // M2: Zerstörung, Graben, Bunkerzustand
    public List<int[]> PieceHp = new();
    /// <summary>Zustände (PieceHp, InteractHp) stammen aus Format ≤ 3 und werden beim Laden anteilig auf die neuen Höchstwerte umgerechnet.</summary>
    public bool HpLegacy;
    public Dictionary<int, int> InteractStates = new();
    public Dictionary<int, float> InteractHp = new();
    public Dictionary<int, float> TerrainEdits = new();
    public List<int> DugHoles = new();
    public List<long> FelledTrees = new();   // gefällte Bäume (Kapitel 05), Schlüssel aus Harvest.TreeKey
    public List<int> BunkersFound = new();
    public List<int> Powered = new();
    public List<int> BunkersPopulated = new();
    // M2: Aufträge (Kapitel 09)
    public int QuestActive = -1;
    // M5: Händler (Bestand, Ankauf je Tag)
    public List<TraderState> Traders = new();
    public List<VendState> Vending = new();
    public List<TreasureMap> Maps = new();
    public StationState Hand;
    public List<BuildRec> Builds = new();
    public List<StationState> Stations = new();
    /// <summary>Fahrzeuge in der Welt (Master v19 Kap. 11, ab Fahrrad 15.12.); fehlt in alten Ständen = keine.</summary>
    public List<VehicleState> Vehicles = new();
    public List<string> Known = new();
    public int CraftedTools;
    public string[] Quick;
    public string Equipped;   // 0.41: Waffe/Werkzeug in der Hand (Rechtsklick „Ausrüsten“)
    public int Bed = -1;   // Station (Schlafplatz) für den Wiedereinstieg, -1 = am Hof
    public int MapSerial;
    /// <summary>Ab 0.43.1 bleibt die gelesene Schatzkarte als Gegenstand im Rucksack; ältere Stände füllen sie beim Laden auf.</summary>
    public bool MapItems;
    public List<string> ChallengesDone = new();
    public List<int> Discovered = new();
    public List<WaypointRec> Waypoints = new();
    // M2-25: Straßenzustand je Abschnitt (Base64, 0..255)
    public string RoadWear;
    public int QuestStage;
    public double QuestAccepted;
    public bool QuestSpawned;
    public float QuestProgress;
    public int QuestVisited;
    public double QuestWave;
    public List<int> QuestsDone = new();
    public List<int> QuestsFailed = new();
    public Dictionary<int, string> QuestRewards = new();
}

/// <summary>
/// Automatische Spielstände (Kapitel 13b): atomar schreiben, prüfen, erst dann gültig.
/// Zehn Generationen je Welt, manuelle Sicherungen getrennt, defekte Kopien bleiben zur Diagnose erhalten.
/// </summary>
public sealed class SaveSystem
{
    /// <summary>2 = M2-0.27: Profil „UL“, Stationen mit Bestand, Bauteile aus Stationen, Schnellleiste.</summary>
    public const int FormatVersion = 4;   // 4: Haltbarkeit nach Vorbild (Lord 8.12.), Zustände anteilig umgerechnet
    /// <summary>Spielprofile: UL (Regeln nach Undead-Legacy-Vorbild, Standard) und Vanilla (Grundspiel, noch nicht spielbar).</summary>
    public const string DefaultProfile = "UL";
    public static readonly string[] Profiles = { "UL", "Vanilla" };
    public static readonly string[] PlayableProfiles = { "UL" };

    /// <summary>Zustand aus Format ≤ 3 anteilig auf den neuen Höchstwert umrechnen (Haltbarkeit nach Vorbild). Ohne alten Höchstwert oder ohne HpLegacy unverändert.</summary>
    public static float LegacyHp(float hp, float oldMax, float newMax, bool legacy) => !legacy || oldMax <= 0f || newMax <= 0f ? hp : MathF.Min(newMax, hp / oldMax * newMax);
    /// <summary>Weltbauteil (PieceHp): alter Höchstwert nach Werkstoff.</summary>
    public static float LegacyPieceHp(float hp, Mat m, float maxHp, bool legacy) => LegacyHp(hp, Structure.OldHpFor(m), maxHp, legacy);
    /// <summary>Objekt (InteractHp): alter Höchstwert nach Art; Bunkertür hatte 1.200.</summary>
    public static float LegacyInteractHp(float hp, IKind k, bool bunkerDoor, float maxHp, bool legacy)
        => LegacyHp(hp, bunkerDoor ? BunkerFactory.OldBunkerDoorHp : InteractWorld.OldHpFor(k), maxHp, legacy);

    /// <summary>Geprüfte Migration älterer Stände auf das aktuelle Format. Gibt eine Liste der Änderungen zurück, null bei Fehler.</summary>
    public static List<string> Migrate(SaveData d, out string error)
    {
        error = null;
        var notes = new List<string>();
        if (d.FormatVersion < 2)
        {
            // v1 → v2: Profil benennen, Bestände anlegen, nicht mehr gültige Aufträge an Stationen erstatten, unbekannte Gegenstände entfernen
            if (d.Profile == null || d.Profile == "LordSurvival") { d.Profile = "UL"; notes.Add("Profil auf UL gesetzt"); }
            foreach (var st in d.Stations.Append(d.Hand).Where(x => x != null))
            {
                st.Stock ??= new(); st.Output ??= new(); st.Queue ??= new();
                for (int k = st.Queue.Count - 1; k >= 0; k--)
                {
                    var job = st.Queue[k];
                    var r = Craft.All.FirstOrDefault(x => x.Id == job.Recipe && x.Station == st.Kind);
                    if (r != null) continue;
                    var old = Craft.All.FirstOrDefault(x => x.Id == job.Recipe);
                    if (old != null)
                        foreach (var (id, n) in old.In) st.Output[id] = st.Output.GetValueOrDefault(id) + n * job.Count;
                    st.Queue.RemoveAt(k);
                    notes.Add($"Auftrag {job.Recipe} an {st.Kind} erstattet (Rezept jetzt an anderer Station)");
                }
            }
            foreach (var id in d.Inventory.Keys.Where(k => !Inventory.Defs.ContainsKey(k)).ToList()) { d.Inventory.Remove(id); notes.Add($"unbekannter Gegenstand {id} entfernt"); }
            d.FormatVersion = 2;
        }
        // bei jedem Laden: Aufträge, deren Rezept es an dieser Station nicht mehr gibt (z. B. Ziegel brennen am Lagerfeuer bis 7.12.,
        // Ziegelbauteile am Betonmischer), abbrechen und das wirklich Bezahlte in die Ausgabe der Station legen
        foreach (var st in d.Stations.Append(d.Hand).Where(x => x != null))
        {
            st.Stock ??= new(); st.Output ??= new(); st.Queue ??= new();
            for (int k = st.Queue.Count - 1; k >= 0; k--)
            {
                var job = st.Queue[k];
                if (Craft.All.Any(x => x.Id == job.Recipe && x.Station == st.Kind)) continue;
                foreach (var (id, n) in PaidPerPiece(job)) st.Output[id] = st.Output.GetValueOrDefault(id) + n * job.Count;
                st.Queue.RemoveAt(k);
                notes.Add($"Auftrag {job.Recipe} an {st.Kind} abgebrochen und erstattet (Rezept jetzt an anderer Station)");
            }
        }
        if (d.FormatVersion < 3) d.FormatVersion = 3;
        if (d.FormatVersion < 4)
        {
            // v3 → v4: Haltbarkeit nach Vorbild. Eigene Bauten behalten ihren Zustandsanteil (z. B. 60 % bleibt 60 %).
            int n = 0;
            foreach (var r in d.Builds ?? new())
            {
                float oldMax, newMax;
                if (BuildDoors.Find(r.Door) is { } dd) { oldMax = BaseBuilder.OldDoorHp(dd, r.Mat); newMax = BaseBuilder.DoorHp(dd, r.Mat); }
                else { oldMax = BaseBuilder.OldMaxHp(r.Shape, r.Mat); newMax = BaseBuilder.MaxHp(r.Shape, r.Mat); }
                if (r.Hp > 0 && oldMax > 0) { r.Hp = Math.Clamp(r.Hp / oldMax, 0f, 1f) * newMax; n++; }
            }
            d.HpLegacy = true;   // Weltbauteile und Objekte: Umrechnung beim Anwenden (Baustoff erst dann bekannt)
            notes.Add($"Haltbarkeit nach Vorbild: {n} eigene Bauteile anteilig umgerechnet");
            d.FormatVersion = 4;
        }
        if (!Profiles.Contains(d.Profile)) { error = $"unbekanntes Spielprofil {d.Profile}"; return null; }
        if (!PlayableProfiles.Contains(d.Profile)) { error = $"Spielprofil {d.Profile} ist in dieser Version noch nicht spielbar"; return null; }
        return notes;
    }
    /// <summary>Zutaten je Stück, die für einen gespeicherten Auftrag bezahlt wurden. Aufträge vor Format 3 tragen das nicht mit,
    /// dann gilt das Rezept, das zu ihrer Zeit galt (Ziegelkette 7.12.), sonst das heutige.</summary>
    public static IEnumerable<(string id, int n)> PaidPerPiece(CraftJob job)
    {
        if (job.Paid != null) return job.Paid.Select(kv => (kv.Key, kv.Value));
        if (job.Recipe == "ziegel_brennen") return new[] { ("lehm", 3) };
        if (job.Recipe == "bau_ziegel_satz") return new[] { ("ziegel", 6), ("betonmischung", 1) };
        if (job.Recipe != null && job.Recipe.StartsWith("bau_ziegel_") && LordSurvival.World.Blocks.Find(job.Recipe["bau_ziegel_".Length..]) is int sh && sh >= 0)
        {
            float share = LordSurvival.World.Blocks.Share[sh];
            return new[] { ("ziegel", Math.Max(1, (int)MathF.Ceiling(6 * share))), ("betonmischung", Math.Max(1, (int)MathF.Ceiling(1 * share))) };
        }
        var r = Craft.All.FirstOrDefault(x => x.Id == job.Recipe);
        return r != null ? r.In : Array.Empty<(string, int)>();
    }

    public int KeepGenerations = 10;
    public readonly string Dir;

    private static readonly JsonSerializerOptions Opts = new() { IncludeFields = true, WriteIndented = false };

    private static readonly object WriteLock = new();

    /// <param name="worldFolder">eindeutiger Weltordner (siehe <see cref="NewWorldFolder"/>)</param>
    public SaveSystem(string root, string worldFolder)
    {
        Dir = Path.Combine(root, "saves", Sanitize(worldFolder));
        Directory.CreateDirectory(Dir);
    }

    /// <summary>Eindeutiger Ordnername je neu angelegter Welt: lesbarer Seed + Hash des exakten Seeds + Erstellzeit.
    /// So überschreibt eine neue Welt mit gleichem Seed nie einen alten Stand, auch nicht bei Groß/Klein unter Windows.</summary>
    public static string NewWorldFolder(string seed) => Sanitize(seed) + "_" + (Core.Rng.Hash(seed) & 0xFFFFFF).ToString("X6") + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

    public static string Sanitize(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
        return sb.Length == 0 ? "welt" : sb.ToString();
    }

    public static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    private sealed class Envelope { public int V; public string Created; public string Sha256; public long Seq; public string Payload; }

    /// <summary>Schreibt einen Stand. Gibt den Dateinamen zurück oder wirft bei Fehlern (z. B. Platzmangel).</summary>
    public string Write(SaveData data, bool manual, Func<long> freeSpace = null)
    {
        lock (WriteLock) return WriteLocked(data, manual, freeSpace);
    }

    // LP-11 (Prüfregel R, Master v18 10e): Sicherung ohne Megabyte-Strings. Nutzdaten als UTF-8 in einen wiederverwendeten Puffer,
    // Prüfsumme über diese Bytes (gleich SHA-256 des alten Payload-Strings), Umschlag direkt in die Datei. Das Dateiformat bleibt gleich.
    private static readonly System.Buffers.ArrayBufferWriter<byte> PayloadBuf = new(1 << 20);
    private static byte[] _readBuf = Array.Empty<byte>(), _checkBuf = Array.Empty<byte>();
    private static readonly byte[] HashBytes = new byte[32];
    private static readonly char[] HashHex = new char[64];
    private static readonly System.Buffers.ArrayBufferWriter<byte> EnvBuf = new(1 << 20);
    private static Utf8JsonWriter _payloadWriter, _envWriter;
    private static readonly System.Text.Encodings.Web.JavaScriptEncoder EnvEncoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

    private string WriteLocked(SaveData data, bool manual, Func<long> freeSpace)
    {
        data.CreatedUtc = DateTime.UtcNow.ToString("o");
        PayloadBuf.Clear();
        if (_payloadWriter == null) _payloadWriter = new Utf8JsonWriter(PayloadBuf, new JsonWriterOptions { Encoder = Opts.Encoder, Indented = false });
        else _payloadWriter.Reset(PayloadBuf);
        JsonSerializer.Serialize(_payloadWriter, data, Opts);
        _payloadWriter.Flush();
        var payload = PayloadBuf.WrittenSpan;
        SHA256.HashData(payload, HashBytes);
        for (int i = 0; i < 32; i++) { int b = HashBytes[i]; HashHex[2 * i] = "0123456789ABCDEF"[b >> 4]; HashHex[2 * i + 1] = "0123456789ABCDEF"[b & 15]; }
        long seq = NextSeq();

        long need = payload.Length * 4L + 1024 * 1024;   // Umschlag maskiert Anführungszeichen; vorher Textlänge × 2
        long free = freeSpace?.Invoke() ?? FreeBytes();
        if (free >= 0 && free < need) throw new IOException($"Zu wenig Speicherplatz: {free / 1024} KB frei, {need / 1024} KB nötig. Letzter gültiger Stand bleibt erhalten.");

        string name = (manual ? "manuell_" : "auto_") + seq.ToString("D6") + ".json";
        string tmp = Path.Combine(Dir, name + ".tmp");
        string final = Path.Combine(Dir, name);
        EnvBuf.Clear();
        if (_envWriter == null) _envWriter = new Utf8JsonWriter(EnvBuf, new JsonWriterOptions { Encoder = EnvEncoder, Indented = false });
        else _envWriter.Reset(EnvBuf);
        {
            var w = _envWriter;
            w.WriteStartObject();
            w.WriteNumber("V", FormatVersion);
            w.WriteString("Created", data.CreatedUtc);
            w.WriteString("Sha256", HashHex);
            w.WriteNumber("Seq", seq);
            w.WriteString("Payload", payload);   // UTF-8 direkt, ohne String dazwischen
            w.WriteEndObject();
            w.Flush();
        }
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16)) fs.Write(EnvBuf.WrittenSpan);
        // erst nach erfolgreicher Prüfung gültig machen: Datei zurücklesen, Nutzdaten byte-genau und Prüfsumme vergleichen
        if (!VerifyWritten(tmp, payload, out string err)) { File.Delete(tmp); throw new IOException("Prüfung des neuen Stands fehlgeschlagen: " + err); }
        // Virenscanner unter Windows können die Datei kurz sperren: wenige Wiederholungen
        for (int attempt = 0; ; attempt++)
        {
            try { File.Move(tmp, final, true); break; }
            catch (IOException) when (attempt < 5) { System.Threading.Thread.Sleep(50); }
        }
        if (!manual) Prune();
        return final;
    }

    /// <summary>Prüft einen frisch geschriebenen Stand ohne neue Objekte: Umschlag lesen, Nutzdaten entpacken, mit dem Geschriebenen
    /// und der Prüfsumme vergleichen. Dass die Nutzdaten lesbar sind, folgt aus der Byte-Gleichheit mit der Serialisierung.</summary>
    private static bool VerifyWritten(string file, ReadOnlySpan<byte> expect, out string error)
    {
        error = null;
        int len;
        using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
        {
            if (fs.Length > int.MaxValue) { error = "zu groß"; return false; }
            len = (int)fs.Length;
            if (_readBuf.Length < len) _readBuf = new byte[Math.Max(len, _readBuf.Length * 3 / 2)];
            int got = 0; while (got < len) { int n = fs.Read(_readBuf, got, len - got); if (n <= 0) break; got += n; }
            if (got != len) { error = "unvollständig gelesen"; return false; }
        }
        var r = new Utf8JsonReader(new ReadOnlySpan<byte>(_readBuf, 0, len));
        bool payloadOk = false, hashOk = false;
        while (r.Read())
        {
            if (r.TokenType != JsonTokenType.PropertyName || r.CurrentDepth != 1) continue;
            if (r.ValueTextEquals("Payload"u8))
            {
                r.Read();
                int max = r.HasValueSequence ? (int)r.ValueSequence.Length : r.ValueSpan.Length;
                if (_checkBuf.Length < max) _checkBuf = new byte[Math.Max(max, _checkBuf.Length * 3 / 2)];
                int n = r.CopyString(_checkBuf);
                payloadOk = new ReadOnlySpan<byte>(_checkBuf, 0, n).SequenceEqual(expect);
            }
            else if (r.ValueTextEquals("Sha256"u8)) { r.Read(); hashOk = r.ValueTextEquals(HashHex); }
        }
        if (!payloadOk) error = "Nutzdaten weichen ab";
        else if (!hashOk) error = "Prüfsumme stimmt nicht";
        return payloadOk && hashOk;
    }

    private long NextSeq()
    {
        long max = 0;
        foreach (var f in Directory.GetFiles(Dir, "*.json"))
        {
            var n = Path.GetFileNameWithoutExtension(f);
            int u = n.LastIndexOf('_');
            if (u >= 0 && long.TryParse(n[(u + 1)..], out long s)) max = Math.Max(max, s);
        }
        return max + 1;
    }

    private long FreeBytes()
    {
        try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dir))!).AvailableFreeSpace; }
        catch { return -1; }
    }

    private void Prune()
    {
        var autos = Directory.GetFiles(Dir, "auto_*.json").OrderByDescending(f => f).ToList();
        int valid = 0;
        foreach (var f in autos)
        {
            if (valid < KeepGenerations) { valid++; continue; }
            File.Delete(f);
        }
        // abgebrochene Schreibvorgänge aufräumen (nie gültig gewesen)
        foreach (var t in Directory.GetFiles(Dir, "*.tmp"))
            if (File.GetLastWriteTimeUtc(t) < DateTime.UtcNow.AddMinutes(-2)) File.Delete(t);
    }

    public bool Verify(string file, out SaveData data, out string error)
    {
        data = null; error = null;
        try
        {
            var env = JsonSerializer.Deserialize<Envelope>(File.ReadAllText(file), Opts);
            if (env == null || env.Payload == null) { error = "leer oder unvollständig"; return false; }
            if (env.V > FormatVersion) { error = $"Formatversion {env.V} ist neuer als dieses Spiel ({FormatVersion})"; return false; }
            if (Hash(env.Payload) != env.Sha256) { error = "Prüfsumme stimmt nicht"; return false; }
            data = JsonSerializer.Deserialize<SaveData>(env.Payload, Opts);
            if (data == null || string.IsNullOrEmpty(data.Seed)) { error = "Pflichtfelder fehlen"; return false; }
            if (Migrate(data, out error) == null) { data = null; return false; }
            if (!CheckContent(data, out error)) { data = null; return false; }
            return true;
        }
        catch (Exception e) { error = e.Message; return false; }
    }

    /// <summary>Code-QS 0.42 P1 (Betatest): Ein Stand aus einer neueren Version mit Bauformen, die dieses Spiel nicht kennt,
    /// wird mit Meldung abgewiesen und bleibt unverändert, statt beim Aufbau abzustürzen oder Formen zu verfälschen.</summary>
    public static bool CheckContent(SaveData d, out string error)
    {
        error = null;
        int unknown = 0; string first = null;
        foreach (var r in d.Builds)
        {
            bool bad = r.Key != null ? LordSurvival.World.Blocks.Find(r.Key) < 0 : (int)r.Shape < 0 || (int)r.Shape >= LordSurvival.World.Blocks.Count;
            if (bad) { unknown++; first ??= r.Key ?? ((int)r.Shape).ToString(); }
        }
        if (unknown > 0) error = $"Neuere Bauformen im Spielstand ({unknown}, z. B. „{first}“): bitte mit der neueren Spielversion laden";
        return unknown == 0;
    }

    public sealed class LoadResult
    {
        public SaveData Data;
        public string File;
        public bool UsedFallback;
        public List<string> Defective = new();
    }

    /// <summary>Lädt den jüngsten gültigen Stand; defekte Kopien werden umbenannt, nicht gelöscht.</summary>
    public LoadResult LoadNewest()
    {
        var files = Directory.GetFiles(Dir, "*.json")
            .OrderByDescending(f => SeqOf(f)).ToList();
        var res = new LoadResult();
        foreach (var f in files)
        {
            if (Verify(f, out var d, out var err))
            {
                res.Data = d; res.File = f; res.UsedFallback = res.Defective.Count > 0;
                return res;
            }
            // nicht kaputt, nur unpassend (neueres Format, anderes Profil): Datei unverändert lassen
            bool incompatible = err != null && (err.StartsWith("Formatversion") || err.Contains("Spielprofil") || err.StartsWith("Neuere Bauformen"));
            if (!incompatible) { try { File.Move(f, f + ".defekt", true); } catch { } }
            res.Defective.Add($"{Path.GetFileName(f)}: {err}" + (incompatible ? " (unverändert gelassen)" : ""));
        }
        return res;
    }

    private static long SeqOf(string f)
    {
        var n = Path.GetFileNameWithoutExtension(f);
        int u = n.LastIndexOf('_');
        return u >= 0 && long.TryParse(n[(u + 1)..], out long s) ? s : 0;
    }

    public int CountAuto() => Directory.GetFiles(Dir, "auto_*.json").Length;
}
