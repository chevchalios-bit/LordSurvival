using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>Ergebnis der Prefab-Prüfung (JSON-fähig: ok, fehler, warnungen, statistik). Bots lesen "fehler" und bessern nach.</summary>
public sealed class ValidationReport
{
    [JsonPropertyName("ok")] public bool Ok => Fehler.Count == 0;
    [JsonPropertyName("datei")] public string Datei { get; set; }
    [JsonPropertyName("fehler")] public List<string> Fehler { get; set; } = new();
    [JsonPropertyName("warnungen")] public List<string> Warnungen { get; set; } = new();
    [JsonPropertyName("statistik")] public Dictionary<string, long> Statistik { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(this, PoiPrefab.JsonOptions);
    public override string ToString() => Ok ? $"OK ({Warnungen.Count} Warnungen)" : $"{Fehler.Count} Fehler: " + string.Join("; ", Fehler.Take(5));
}

/// <summary>
/// Prüft ein POI-Prefab (docs/POI_PREFAB_FORMAT.md) ohne Szene und ohne Welt: Format/Version, Größe gegen die 7-Days-Grenze (PoiPrefab.MaxWidth/MaxDepth/MaxHeight),
/// Palette (Katalogschlüssel über Blocks.Find, rot 0..63, BMat, Part), Zellen in der Größe, Schuttformen, Beutetabellen gegen game/data/beute.json und die Statik
/// wie im Spiel (PoiBlocks.Settle: im intakten Zustand darf keine Zelle ohne Halt entfallen).
/// </summary>
public static class PoiPrefabValidator
{
    /// <summary>Bekannte Deko-Arten (Vorsilben). "m:" Möbelmodell und "dm:" Deko-Einzelteil nehmen jedes neue Modell/Teil automatisch an; unbekannte Arten sind nur eine Warnung.</summary>
    public static readonly string[] DekoPrefixes = { "m:", "dm:", "glb:", "farbe:", "busch", "unkraut", "erde", "handlauf", "efeu_wand", "baum_laub", "wrack_pkw", "moos_dach" };

    public static ValidationReport PruefenDatei(string path)
    {
        try
        {
            var r = PruefenJson(File.ReadAllText(path));
            r.Datei = path; return r;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            var r = new ValidationReport { Datei = path };
            r.Fehler.Add("Datei nicht lesbar: " + e.Message); return r;
        }
    }

    public static ValidationReport PruefenJson(string json)
    {
        PoiPrefab pf;
        try { pf = PoiPrefab.FromJson(json); }
        catch (JsonException e)
        {
            var r = new ValidationReport();
            r.Fehler.Add("JSON nicht lesbar: " + e.Message); return r;
        }
        return Pruefen(pf);
    }

    /// <summary>Größte Werbetafel-Nummer (S19: bb_01 … bb_85).</summary>
    public const int MaxWerbetafel = 85;

    /// <summary>Planverknüpfung und S19-Angaben (planDatei, werbetafeln, tags): nur Warnungen, nie Fehler.</summary>
    static void Metadaten(PoiPrefab pf, List<string> warn)
    {
        if (pf.PlanDatei != null)
        {
            string pd = pf.PlanDatei.Trim();
            var teile = pd.Replace('\\', '/').Split('/');
            if (pd.Length == 0) warn.Add("planDatei ist leer");
            else if (teile.Contains("..")) warn.Add($"planDatei '{pf.PlanDatei}' enthält '..' (nur Pfade unterhalb der Projektwurzel)");
            else if (System.IO.Path.IsPathRooted(pd) || pd.StartsWith("/") || (pd.Length > 1 && pd[1] == ':')) warn.Add($"planDatei '{pf.PlanDatei}' ist absolut (relativ zur Projektwurzel angeben, z. B. docs/poi_plaene/02_birkenhof.md)");
            else
            {
                if (!pd.Replace('\\', '/').StartsWith("docs/poi_plaene/", StringComparison.Ordinal)) warn.Add($"planDatei '{pf.PlanDatei}' liegt nicht unter docs/poi_plaene/");
                if (!pd.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) warn.Add($"planDatei '{pf.PlanDatei}' ist keine .md-Datei");
            }
        }
        if (pf.Werbetafeln != null)
        {
            var seen = new HashSet<string>();
            foreach (var t in pf.Werbetafeln)
            {
                var m = t == null ? null : System.Text.RegularExpressions.Regex.Match(t, @"^bb_(\d{2})$");
                if (m == null || !m.Success) warn.Add($"werbetafeln: '{t}' passt nicht zu bb_XX (zwei Ziffern, z. B. bb_12)");
                else if (int.Parse(m.Groups[1].Value) is < 1 or > MaxWerbetafel) warn.Add($"werbetafeln: '{t}' außerhalb bb_01 … bb_{MaxWerbetafel}");
                else if (!seen.Add(t)) warn.Add($"werbetafeln: '{t}' doppelt");
            }
        }
        if (pf.Tags != null)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in pf.Tags)
            {
                if (string.IsNullOrWhiteSpace(t)) warn.Add("tags: leerer Eintrag");
                else if (t.Length > 40) warn.Add($"tags: '{t[..20]}…' ist länger als 40 Zeichen");
                else if (!seen.Add(t.Trim())) warn.Add($"tags: '{t}' doppelt");
            }
        }
    }

    public static ValidationReport Pruefen(PoiPrefab pf)
    {
        var rep = new ValidationReport();
        var err = rep.Fehler; var warn = rep.Warnungen; var stat = rep.Statistik;
        if (pf.Format != PoiPrefab.FormatName) err.Add($"format muss '{PoiPrefab.FormatName}' sein, ist '{pf.Format}'");
        if (pf.Version != PoiPrefab.FormatVersion) err.Add($"version {pf.Version} unbekannt (unterstützt: {PoiPrefab.FormatVersion})");
        if (string.IsNullOrWhiteSpace(pf.Name)) warn.Add("name fehlt");
        Metadaten(pf, warn);

        var g = pf.Groesse;
        if (g == null) { err.Add("groesse fehlt"); return rep; }
        if (g.Breite < 1 || g.Breite > PoiPrefab.MaxWidth) err.Add($"groesse.breite {g.Breite} außerhalb 1..{PoiPrefab.MaxWidth} (größtes 7-Days-POI 150 × 161)");
        if (g.Tiefe < 1 || g.Tiefe > PoiPrefab.MaxDepth) err.Add($"groesse.tiefe {g.Tiefe} außerhalb 1..{PoiPrefab.MaxDepth}");
        if (g.Hoehe < 1 || g.Hoehe > PoiPrefab.MaxHeight) err.Add($"groesse.hoehe {g.Hoehe} außerhalb 1..{PoiPrefab.MaxHeight} (höchstes 7-Days-POI 108)");
        if (g.Unter < 0 || g.Unter > PoiPrefab.MaxBelow) err.Add($"groesse.unter {g.Unter} außerhalb 0..{PoiPrefab.MaxBelow}");
        if (pf.Grundflaeche is { } gf && (gf.X0 < 0 || gf.Z0 < 0 || gf.X1 < gf.X0 || gf.Z1 < gf.Z0 || gf.X1 >= g.Breite || gf.Z1 >= g.Tiefe))
            err.Add($"grundflaeche {gf.X0},{gf.Z0}..{gf.X1},{gf.Z1} liegt nicht in {g.Breite}×{g.Tiefe}");
        if (!PoiPrefab.TryParseEnum<PoiState>(pf.Zustand ?? "Intakt", out _)) err.Add($"zustand '{pf.Zustand}' unbekannt (Intakt, Zerstoert, Ruine)");
        foreach (var z in pf.Zustaende ?? new List<string>()) if (!PoiPrefab.TryParseEnum<PoiState>(z, out _)) err.Add($"zustaende: '{z}' unbekannt (Intakt, Zerstoert, Ruine)");
        // Ebenen-Zeilen müssen in die Größe passen
        foreach (var lay in pf.Ebenen ?? new List<PoiPrefab.Layer>())
        {
            if ((lay.Zeilen?.Count ?? 0) > g.Tiefe) err.Add($"ebenen y={lay.Y}: {lay.Zeilen.Count} Zeilen, Tiefe ist {g.Tiefe}");
            foreach (var row in lay.Zeilen ?? new List<string>()) if ((row?.Length ?? 0) > g.Breite) { err.Add($"ebenen y={lay.Y}: Zeile länger als Breite {g.Breite}"); break; }
        }
        // Beutetabellen (Kisten) gegen beute.json
        int k = 0;
        foreach (var c in pf.Kisten ?? new List<PoiPrefab.CrateEntry>())
        {
            if (string.IsNullOrEmpty(c.Tabelle) || !LootData.D.Tables.ContainsKey(c.Tabelle)) err.Add($"kisten[{k}]: Beutetabelle '{c.Tabelle}' fehlt in beute.json");
            Pos($"kisten[{k}]", c.X, c.Y, c.Z); k++;
        }
        k = 0; foreach (var c in pf.Schlaefer ?? new List<PoiPrefab.SleeperEntry>()) Pos($"schlaefer[{k++}]", c.X, c.Y, c.Z);
        k = 0; foreach (var c in pf.Tueren ?? new List<PoiPrefab.LeafEntry>()) { Pos($"tueren[{k}]", c.X, c.Y, c.Z); if (c.Nx == 0 && c.Nz == 0) err.Add($"tueren[{k}]: Normale (nx,nz) ist 0"); k++; }
        k = 0; foreach (var c in pf.Props ?? new List<PoiPrefab.BodyEntry>()) { Pos($"props[{k}]", c.X, c.Y, c.Z); if (string.IsNullOrEmpty(c.Name)) warn.Add($"props[{k}]: name fehlt"); k++; }
        k = 0; foreach (var c in pf.Kleinkram ?? new List<PoiPrefab.BodyEntry>()) Pos($"kleinkram[{k++}]", c.X, c.Y, c.Z);
        k = 0;
        foreach (var d in pf.Deko ?? new List<PoiPrefab.DecoEntry>())
        {
            Pos($"deko[{k}]", d.X, d.Y, d.Z);
            if (string.IsNullOrEmpty(d.Set)) err.Add($"deko[{k}]: set fehlt");
            else if (d.Set.StartsWith(PoiGlb.Vorsilbe, StringComparison.Ordinal))
            {
                if (!PoiGlb.TryParse(d.Set, out var ge, out var glbFehler)) err.Add($"deko[{k}]: {glbFehler}");
                else if (PoiGlb.Find(ge.Name) == null) err.Add($"deko[{k}]: GLB-Block '{ge.Name}' nicht gefunden (gesucht in {string.Join(", ", PoiGlb.Dirs)})");
            }
            else if (!DekoPrefixes.Any(pre => d.Set.StartsWith(pre, StringComparison.Ordinal))) warn.Add($"deko[{k}]: set '{d.Set}' ist keine bekannte Deko-Art ({string.Join(", ", DekoPrefixes)})");
            k++;
        }
        void Pos(string what, float x, float y, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) { err.Add($"{what}: Position ist keine Zahl"); return; }
            if (x < -1 || x > g.Breite + 1 || z < -1 || z > g.Tiefe + 1 || y < -g.Unter - 1 || y > g.Hoehe + 1) warn.Add($"{what}: Position {x:0.##},{y:0.##},{z:0.##} liegt außerhalb der Größe");
        }

        // Palette, Zellen, Schutt, Stoffe: gleiche Leselogik wie das Spiel (TryToPlan)
        var plan = pf.TryToPlan(err);
        stat["breite"] = g.Breite; stat["tiefe"] = g.Tiefe; stat["hoehe"] = g.Hoehe; stat["unter"] = g.Unter;
        stat["palette"] = pf.Palette?.Count ?? 0;
        stat["werbetafeln"] = pf.Werbetafeln?.Count ?? 0; stat["tags"] = pf.Tags?.Count ?? 0;
        stat["zellen"] = plan.Cells.Count; stat["extra"] = plan.Extra.Count; stat["boden"] = plan.Ground.Count;
        stat["schutt"] = plan.Rubble.Count; stat["tueren"] = plan.Leaves.Count; stat["kisten"] = plan.ExtraCrates.Count;
        stat["schlaefer"] = plan.Sleepers.Count; stat["props"] = plan.Props.Count; stat["kleinkram"] = plan.Litter.Count;
        stat["deko"] = plan.Deko.Count; stat["fassaden"] = plan.Fassaden.Count;
        if (plan.Cells.Count == 0) err.Add("keine Zellen (ebenen/zellen leer)");
        // Zeichen/Zellen doppelt belegt: Ebenen und Einzelzellen sollen sich nicht überdecken
        if (pf.Ebenen != null && pf.Zellen != null)
        {
            var inLayer = new HashSet<(int, int, int)>();
            var chars = (pf.Palette ?? new()).Where(e => !string.IsNullOrEmpty(e.Z) && e.Z.Length == 1).Select(e => e.Z[0]).ToHashSet();
            foreach (var lay in pf.Ebenen) for (int z = 0; z < (lay.Zeilen?.Count ?? 0); z++) for (int x = 0; x < (lay.Zeilen[z]?.Length ?? 0); x++) if (chars.Contains(lay.Zeilen[z][x])) inLayer.Add((x, lay.Y, z));
            int dup = 0;
            foreach (var t in pf.Zellen) if (PoiPrefab.ParseTok(t, 4, out var v) && inLayer.Contains((v[0], v[1], v[2]))) dup++;
            if (dup > 0) warn.Add($"{dup} Einzelzellen überschreiben Zellen aus ebenen");
        }
        // Statik wie im Spiel: im intakten Zustand entfällt keine Zelle
        if (err.Count == 0 || plan.Cells.Count > 0)
        {
            int before = plan.Cells.Count;
            PoiBlocks.Settle(plan);
            stat["statik_entfallen"] = plan.Dropped;
            if (plan.Dropped > 0)
            {
                var first = plan.DroppedCells.Take(5).Select(d => $"{d.c.x},{d.c.y - plan.Yg},{d.c.z - plan.Z0}/{d.part}");
                err.Add($"Statik: {plan.Dropped} von {before} Zellen ohne Halt (erste: {string.Join(" ", first)}); Boden prüfen ('boden') oder Stützen/Fundament ergänzen");
            }
        }
        return rep;
    }
}
