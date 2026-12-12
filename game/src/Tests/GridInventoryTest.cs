using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.UI;

namespace LordSurvival.Tests;

/// <summary>Master v19 S19.2 (Lord 11.12.): Rasterinventar-Kern.</summary>
public static class GridInventoryTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>(); var errs = new List<string>();
        var g = new GridInventory(8, 2, 6);
        // Größen: Daten und Rückfall nach Masse
        if (GridInventory.SizeOf("axt") != (2, 3, 1)) errs.Add("Größe Axt");
        if (GridInventory.SizeOf("gibt_es_nicht").b < 1) errs.Add("Rückfallgröße");
        // Platzieren, Überlappung, Rand
        if (g.Place("axt", 1, 0, 0, false) == 0) errs.Add("Axt (2x3) passt in nur 2 Reihen");
        g.SetRows(4);
        if (g.Place("axt", 1, 0, 0, false) != 0 || g.Stacks.Count != 1) errs.Add("Axt platzieren");
        if (g.Place("rohr", 1, 1, 0, false) == 0) errs.Add("Überlappung erlaubt");
        if (g.Place("rohr", 1, 7, 0, false) != 0) errs.Add("Rohr am Rand");
        if (g.Place("rohr", 1, 7, 2, false) == 0) errs.Add("Rohr über den unteren Rand");
        // Drehen: Rohr 1x4 liegend 4x1 passt, wenn frei
        var rohr = g.At(7, 0);
        if (!g.Rotate(rohr) || rohr.W != 4 || rohr.H != 1) { /* rechts nicht frei */ }
        if (!g.Move(rohr, 2, 3, true) || rohr.W != 4 || rohr.H != 1) errs.Add("Drehen/Verschieben");
        // Stapeln mit Grenze
        var k = new GridInventory(8, 2, 6);
        if (k.Add("konserve", 10) != 0 || k.Count("konserve") != 10 || k.Stacks.Count != 3) errs.Add($"Stapel Konserve: {k.Stacks.Count} Stapel");
        if (!k.Remove("konserve", 6) || k.Count("konserve") != 4) errs.Add("Entnehmen");
        if (k.Remove("konserve", 99)) errs.Add("Entnehmen über Bestand");
        // voll: Rest kommt zurück
        var v = new GridInventory(2, 1, 1);
        if (v.Add("axt", 1) != 1) errs.Add("zu großer Gegenstand");
        if (v.Add("verband", 100) <= 0) errs.Add("voll meldet keinen Rest");
        // Reihen: nur verkleinern, wenn unten frei
        var r = new GridInventory(8, 2, 6); r.SetRows(4); r.Place("holz", 1, 0, 2, false);
        if (r.SetRows(2)) errs.Add("Verkleinern trotz Belegung");
        if (r.Rows != 4) errs.Add("Reihen verändert");
        // Automatisch drehen, wenn es nur gedreht passt
        var d = new GridInventory(4, 1, 1);
        if (d.Add("rohr", 1) != 0 || !d.Stacks[0].Rot) errs.Add("Auto-Drehen");
        // Angleich an die Mengen im Inventar (Fenster): Layout folgt Inv, Überlauf wird gemeldet
        var inv = new Inventory(); inv.Add("holz", 12); inv.Add("axt", 1); inv.Add("konserve", 5);
        InventoryPanel.Layout.Stacks.Clear();
        int over = InventoryPanel.SyncLayout(inv);
        if (over != 0 || InventoryPanel.Layout.Count("holz") != 12 || InventoryPanel.Layout.Count("axt") != 1 || InventoryPanel.Layout.Count("konserve") != 5) errs.Add("Angleich ans Inventar");
        inv.Take("holz", 7); inv.Add("verband", 3);
        InventoryPanel.SyncLayout(inv);
        if (InventoryPanel.Layout.Count("holz") != 5 || InventoryPanel.Layout.Count("verband") != 3) errs.Add("Angleich nach Änderung");
        InventoryPanel.Layout.Stacks.Clear(); InventoryPanel.Layout.SetRows(4);
        var vol = new Inventory { Capacity = 16f }; vol.Add("vorschlaghammer", 20);
        if (InventoryPanel.SyncLayout(vol) <= 0) errs.Add("Überlauf nicht gemeldet");
        InventoryPanel.Layout.Stacks.Clear();
        // Tragende Ausrüstung (S19.3)
        var gi = new Inventory(); var gear = new Gear(gi);
        gi.Add("holz", 40); float encVor = gi.Encumbrance;
        gi.Add("rucksack_klein", 1); gi.Add("weste_taktisch", 1);
        if (InventoryPanel.RowsFor(gi) != Gear.BaseRows) errs.Add("Grundreihen");
        Gear.RowsInUse = () => 0;
        if (gear.Wear("rucksack_klein") != null || gi.Count("rucksack_klein") != 0) errs.Add("Anlegen nimmt Teil nicht aus dem Gepäck");
        if (gear.Wear("weste_taktisch") != null) errs.Add("Weste");
        var pc = Gear.Pieces["rucksack_klein"]; var pw = Gear.Pieces["weste_taktisch"];
        if (gi.ExtraRows != pc.Rows + pw.Rows || System.Math.Abs(gi.Limit - (gi.Capacity + pc.Kg + pw.Kg)) > 1e-3f) errs.Add("Reihen/Tragkraft addieren sich nicht");
        if (InventoryPanel.RowsFor(gi) != Gear.BaseRows + pc.Rows + pw.Rows) errs.Add("RowsFor mit Ausrüstung");
        if (gi.Encumbrance >= encVor) errs.Add("Last bremst trotz Tragkraft gleich stark");
        Gear.RowsInUse = () => Gear.BaseRows + 3 + 2;   // unten liegt etwas (mehr als nach dem Ablegen bliebe)
        if (gear.TakeOff("ruecken") == null) errs.Add("Ablegen trotz belegter Reihen");
        Gear.RowsInUse = () => 0;
        gi.Add("rucksack_gross", 1);
        if (gear.Wear("rucksack_gross") != null || gi.Count("rucksack_klein") != 1) errs.Add("Tausch gibt altes Teil nicht zurück");
        var gi2 = new Inventory(); var g2 = new Gear(gi2); g2.Import(gear.Export());
        if (g2.Worn("ruecken") != "rucksack_gross" || gi2.ExtraRows != gi.ExtraRows) errs.Add("Speichern/Laden der Ausrüstung");
        if (gear.Wear("axt") == null) errs.Add("Nicht-Ausrüstung angelegt");
        Gear.RowsInUse = () => 0;
        res.Add(("Rasterinventar: Größen, Platzieren, Drehen, Stapeln, Reihen (S19.2)", errs.Count == 0, errs.Count == 0 ? "Größen aus Daten, Überlappung und Rand abgewiesen, Drehen, Stapelgrenze, Reihen nur frei verkleinerbar, Ausrüstung schaltet Reihen und Tragkraft" : string.Join("; ", errs)));
        return res;
    }
}
