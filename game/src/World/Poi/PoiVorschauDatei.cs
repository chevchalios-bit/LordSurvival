using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Dateimodus der Vorschau (POI-Editor Stufe 2): LS_POI_DATEI=&lt;prefab.lspoi.json&gt; zeigt ein ls-poi-Prefab statt eines Generator-POIs.
/// Optional LS_POI_ZUSTAND=Intakt|Zerstoert|Ruine (Standard: Zustand des Prefabs). Ohne LS_POI_DATEI ändert sich nichts (LS_POI läuft wie bisher).
/// Ablauf: laden, prüfen (Bericht in die Konsole, bei Fehlern kein Bau) → ToPlan (Tür +z, Ursprung an der Grundflächenecke) → Zustand (ApplyState, außer OwnState) →
/// Settle (Statik) → PoiBlocks.BuildPlan wie beim Generator. Es gelten LS_POI_SCHNITT (Zellen über dem Boden), LS_POI_NUR_INFO, LS_POI_OHNE_FIGUR; 1,80-m-Figur neben der Tür.
/// </summary>
public partial class PoiVorschau
{
    /// <summary>true = Dateimodus war aktiv (und hat alles erledigt).</summary>
    bool VorschauDatei()
    {
        string pfad = System.Environment.GetEnvironmentVariable("LS_POI_DATEI");
        if (string.IsNullOrEmpty(pfad)) return false;
        void Ende() { if (System.Environment.GetEnvironmentVariable("LS_POI_NUR_INFO") == "1") GetTree().CreateTimer(0.6).Timeout += () => GetTree().Quit(); }
        var rep = PoiPrefabValidator.PruefenDatei(pfad);
        GD.Print($"PoiVorschau Datei: {pfad}: {(rep.Ok ? "OK" : "FEHLER")}, {rep.Fehler.Count} Fehler, {rep.Warnungen.Count} Warnungen");
        foreach (var e in rep.Fehler.Take(10)) GD.PrintErr("  Fehler: " + e);
        foreach (var e in rep.Warnungen.Take(10)) GD.Print("  Warnung: " + e);
        if (!rep.Ok) { GD.PrintErr("PoiVorschau Datei: Prefab fehlerhaft, nichts gebaut"); Ende(); return true; }

        var pf = PoiPrefab.LoadFromFile(pfad);
        string zs = System.Environment.GetEnvironmentVariable("LS_POI_ZUSTAND");
        if (string.IsNullOrEmpty(zs)) zs = pf.Zustand ?? "Intakt";
        if (!Enum.TryParse<PoiState>(zs, true, out var state) || !Enum.IsDefined(state)) { GD.PrintErr($"PoiVorschau Datei: Zustand '{zs}' unbekannt (Intakt, Zerstoert, Ruine)"); Ende(); return true; }

        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        int yg = (int)MathF.Round(w.Height(0, 0));
        var p = pf.ToPlan(0, yg, 0, 2);
        p.State = state;
        // Stellvertreter-Gebäude: nur Grundfläche (Footprint/Plot) für Sockel, Kisten innen/außen und Deko; keine Öffnungen, nicht begehbar (Türen kommen aus Plan.Leaves)
        var fp = new Rect2(p.X0, p.Z0, p.X1 - p.X0 + 1, p.Z1 - p.Z0 + 1);
        var b = new Building { Kind = BuildingKind.House, Center = fp.GetCenter(), Size = fp.Size, BaseY = yg - 0.1f, DoorSide = 2, State = state, Lot = fp, Enterable = false };
        var rng = new Rng(Rng.Mix(w.SeedHash, 0x9F1E5EEDUL));
        if (state != PoiState.Intakt && !p.OwnState) PoiBlocks.ApplyState(b, p, rng);
        PoiBlocks.Settle(p);
        PoiBlocks.EntferneOhneHalt(p);   // Deko, Requisiten, Kisten, Schläfer ohne Tragzelle entfallen (Live-Test 13.12. Fund 1)

        PoiBlocks.PreviewPlinth = Sockel;
        if (float.TryParse(System.Environment.GetEnvironmentVariable("LS_POI_SCHNITT"), System.Globalization.CultureInfo.InvariantCulture, out float schnitt))
            PoiBlocks.SchnittY = yg + schnitt;
        var st = new Structure(77, "POI", 5);
        PoiBlocks.BuildPlan(p, st, b, null, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, rng);
        var root = st.Instantiate();
        root.AddChild(Figur(new Vector2(p.X0 + fp.Size.X / 2 + 1.2f, p.Z1 + 1.8f), p.Yg - Sockel));   // neben dem Eingang (+z), auf dem Boden vor dem Haus
        root.Position = new Vector3(-fp.GetCenter().X, -p.Yg + Sockel, -fp.GetCenter().Y);
        AddChild(root);
        if (p.Cells.Count > 0)
        {
            var keys = p.Cells.Keys.ToList();
            GD.Print($"PoiVorschau Datei: Zellen x {keys.Max(k => k.x) - keys.Min(k => k.x) + 1} × z {keys.Max(k => k.z) - keys.Min(k => k.z) + 1}, Höhe {keys.Max(k => k.y) - p.Yg + 1} über Boden");
        }
        GD.Print($"PoiVorschau Datei: '{pf.Name}' {state}, {p.Cells.Count} Blöcke, {p.Removed} durch Zustand entfernt, {p.Dropped} ohne Halt, {p.Props.Count} Requisiten, {p.Deko.Count} Deko, {p.ExtraCrates.Count} Kisten");
        Ende();
        return true;
    }
}
