using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.UI;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Befehle für einen Gegenstand im Rucksack, gemeinsam für Rechtsklick-Menü und Infotafel (Lord 6.12., wie 7 Days / UL):
/// Benutzen (Essen/Trinken/Anlegen), Ausrüsten, Aufstellen, Lesen, Gürtel, Zerlegen, Ablegen. Was das Spiel nicht kann, fehlt.
/// null in der Liste = Trennlinie.
/// </summary>
public static class ItemMenu
{
    public static string UseVerb(string id) => id switch
    {
        "eintopf" or "konserve" => "Essen",
        "wasser" or "brunnenwasser" or "teichwasser" => "Trinken",
        "verband" or "schiene" => "Anlegen",
        "antibiotika" => "Einnehmen",
        _ => "Benutzen",
    };

    /// <summary>Klang beim Benutzen (Ereignisliste: benutzen_essen/trinken/medizin).</summary>
    public static string UseSound(string id) => UseVerb(id) switch { "Essen" => "benutzen_essen", "Trinken" => "benutzen_trinken", "Anlegen" or "Einnehmen" => "benutzen_medizin", _ => "klick" };

    private static string DropSound(string id) { UiSound.Item("gegenstand_wegwerfen", id); return null; }

    /// <param name="changed">nach jeder Änderung (Meldung oder null)</param>
    /// <param name="inspect">„Untersuchen“: Gegenstand in der Infotafel zeigen (null = kein Eintrag)</param>
    /// <param name="extra">fensterbezogene Befehle (Station, Händler, Kiste), stehen oben</param>
    public static List<InfoAction> For(IUiHost host, InvEntry e, Action<string> changed, Action inspect = null, IEnumerable<InfoAction> extra = null)
    {
        var acts = new List<InfoAction>();
        if (e == null || !Inventory.Defs.TryGetValue(e.Id, out var def)) return acts;
        string id = e.Id;
        if (extra != null) acts.AddRange(extra);
        if (Player.Usable.Contains(id)) acts.Add(new(UseVerb(id), "E", () => { UiSound.Play(UseSound(id)); host.Use(id); changed(null); }, true));
        if (host.CanEquip(id))
        {
            bool inHand = host.Equipped == id;
            acts.Add(inHand ? new("Aus der Hand nehmen", "", () => { UiSound.Item("ausruesten", id); host.Equip(null); changed($"{def.Name} weggesteckt."); })
                            : new("Ausrüsten", "E", () => { UiSound.Item("ausruesten", id); host.Equip(id); changed($"{def.Name} in der Hand."); }, acts.Count == 0));
        }
        if (Gear.IsGear(id) && host.Gear != null) acts.Add(new("Anlegen", "E", () => { var err = host.Gear.Wear(id); changed(err ?? $"{def.Name} angelegt."); }, acts.Count == 0));
        if (Craft.Kits.ContainsKey(id)) acts.Add(new("Aufstellen", "E", () => host.Place(id), true));
        if (id == "forschungsakte") acts.Add(new("Lesen", "E", () => { UiSound.Play("wissen_gelernt"); host.Read(id); changed(null); }, true));
        int slot = Array.IndexOf(host.Quick, id);
        if (slot >= 0) acts.Add(new("Aus dem Gürtel nehmen", "Platz " + UiItems.BeltKey(slot), () => { UiSound.Play("guertel_belegen"); host.Quick[slot] = null; changed($"{def.Name} aus dem Gürtel genommen."); }));
        else acts.Add(new("In den Gürtel", "", () =>
        {
            int k = Array.IndexOf(host.Quick, null);
            if (k < 0) { UiSound.Play("fehler"); changed("Gürtel ist voll. Einen Platz mit Rechtsklick leeren."); return; }
            UiSound.Play("guertel_belegen");
            host.Quick[k] = id; changed($"{def.Name} auf Platz {UiItems.BeltKey(k)}.");
        }));
        if (inspect != null) acts.Add(new("Untersuchen", "", inspect));
        if (host.CanScrap(id))
        {
            acts.Add(null);
            acts.Add(new("Zerlegen", "", () => changed(host.Scrap(id, 1))));
            if (e.Count > 1) acts.Add(new($"Alle zerlegen ({e.Count})", "", () => changed(host.Scrap(id, e.Count))));
        }
        acts.Add(null);
        if (e.Count > 1) acts.Add(new("1 ablegen", "", () => changed(DropSound(id) ?? host.Drop(id, 1) ?? $"1 × {def.Name} abgelegt.")));
        acts.Add(new(e.Count > 1 ? $"Alle ablegen ({e.Count})" : "Ablegen", "Entf", () => changed(DropSound(id) ?? host.Drop(id, e.Count) ?? $"{e.Count} × {def.Name} abgelegt.")));
        // keine Trennlinie am Anfang oder doppelt
        for (int i = acts.Count - 1; i >= 0; i--)
            if (acts[i] == null && (i == 0 || acts[i - 1] == null || i == acts.Count - 1)) acts.RemoveAt(i);
        return acts;
    }
}
