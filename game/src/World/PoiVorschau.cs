using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Vorschau einer POI aus Blöcken für die Spiel-Vorschau-Szene des Technical Artist (docs/VORSCHAU.md, Schalter --klasse LordSurvival.World.PoiVorschau).
/// Auswahl über die Umgebungsvariable LS_POI = Art:Zustand[:Seed], z. B. "House:Zerstoert:LORD-16". Nimmt das erste passende Gebäude
/// der echten Welt (Einzellagen und Dörfer zuerst), baut es mit PoiBlocks.Build und setzt den Boden auf den Ursprung.
/// </summary>
public partial class PoiVorschau : Node3D
{
    public override void _Ready()
    {
        var spec = (System.Environment.GetEnvironmentVariable("LS_POI") ?? "House:Intakt").Split(':');
        var kind = Enum.Parse<BuildingKind>(spec[0]);
        var state = spec.Length > 1 ? Enum.Parse<PoiState>(spec[1]) : PoiState.Intakt;
        string seed = spec.Length > 2 ? spec[2] : "LORD-16";
        WorldGen w = null; (Settlement s, Building b, int i) pick = default;
        foreach (var sd in new[] { seed, "LORD-16", "E5", "F6", "G7", "H8", "K9" }.Distinct())
        {
            w = new WorldGen(new WorldConfig { Seed = sd });
            var ww = w;
            pick = w.Settlements.OrderBy(s => s.Type == SettlementType.City ? 1 : 0).ThenBy(s => s.Id)
                .SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                .FirstOrDefault(x => x.b.Kind == kind && x.b.State == state && !ww.Bunkers.Any(bk => bk.Settlement == ww.Settlements.IndexOf(x.s) && bk.Building == x.i));
            if (pick.b != null) { seed = sd; break; }
        }
        if (pick.b == null) { GD.PrintErr($"PoiVorschau: kein {kind} {state}"); return; }
        var st = new Structure(77, "POI", 5);
        var p = PoiBlocks.Build(st, pick.b, pick.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null,
            new Rng(Rng.Mix(w.SeedHash, (ulong)(pick.s.Id * 1000 + pick.i) + 0xB10C)));
        var root = st.Instantiate();
        AddChild(root);
        var lot = pick.b.Lot.Size != Vector2.Zero ? pick.b.Lot : pick.b.Footprint;
        root.Position = new Vector3(-lot.GetCenter().X, -p.Yg + 0.04f, -lot.GetCenter().Y);   // Boden knapp über der Vorschau-Ebene
        GD.Print($"PoiVorschau: {kind} {state} in {pick.s.Name} ({seed}), {p.Cells.Count} Blöcke, {p.Removed} durch Zustand entfernt, {p.Dropped} ohne Halt");
    }
}
