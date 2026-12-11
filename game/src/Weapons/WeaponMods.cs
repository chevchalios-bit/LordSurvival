using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;

namespace LordSurvival.Weapons;

/// <summary>
/// Mod-Slots der Waffen wie in 7 Days (Master v19 S19.1/S19.4): Ein Anbauteil (Zielfernrohr, Rotpunkt …) wirkt erst, wenn es in einem passenden Slot der Waffe steckt.
/// Einbauen nimmt das Teil aus dem Gepäck, Ausbauen legt es zurück. Der Zustand gehört zur Waffe (Id) und wird gespeichert.
/// </summary>
public sealed class WeaponMods
{
    private readonly Dictionary<string, string[]> _slots = new();
    private readonly Inventory _inv;
    public WeaponMods(Inventory inv) { _inv = inv; }

    /// <summary>Slot-Typ eines Anbauteils, null = kein Anbauteil.</summary>
    public static string TypeOf(string itemId) => ScopeDefs.Get(itemId) != null ? ScopeDefs.SlotTyp : null;

    public int SlotCount(string weaponId) => WeaponDefs.Has(weaponId) ? WeaponDefs.Get(weaponId).ModSlots.Length : 0;
    public string SlotType(string weaponId, int slot) => slot >= 0 && slot < SlotCount(weaponId) ? WeaponDefs.Get(weaponId).ModSlots[slot] : null;
    public string Get(string weaponId, int slot) => _slots.TryGetValue(weaponId, out var a) && slot >= 0 && slot < a.Length ? a[slot] : null;
    /// <summary>Erstes eingebautes Anbauteil dieses Typs (z. B. "visier"), sonst null.</summary>
    public string Installed(string weaponId, string type)
    {
        if (!WeaponDefs.Has(weaponId)) return null;
        var t = WeaponDefs.Get(weaponId).ModSlots;
        for (int i = 0; i < t.Length; i++) if (t[i] == type && Get(weaponId, i) is { } m) return m;
        return null;
    }

    /// <summary>Anbauteil in einen Slot stecken. Ein altes Teil geht zurück ins Gepäck. Liefert null bei Erfolg, sonst den Grund.</summary>
    public string Install(string weaponId, int slot, string itemId)
    {
        if (SlotType(weaponId, slot) is not { } st) return "Die Waffe hat diesen Slot nicht.";
        if (TypeOf(itemId) != st) return "Passt nicht in diesen Slot.";
        if (_inv.Count(itemId) <= 0) return "Nicht im Gepäck.";
        if (Get(weaponId, slot) is { } old) _inv.Add(old, 1);
        _inv.Take(itemId, 1);
        if (!_slots.TryGetValue(weaponId, out var a) || a.Length != SlotCount(weaponId)) { var n = new string[SlotCount(weaponId)]; a?.CopyTo(n, 0); _slots[weaponId] = a = n; }
        a[slot] = itemId;
        return null;
    }

    /// <summary>Anbauteil ausbauen, zurück ins Gepäck.</summary>
    public string Remove(string weaponId, int slot)
    {
        if (Get(weaponId, slot) is not { } m) return "Slot ist leer.";
        _slots[weaponId][slot] = null; _inv.Add(m, 1);
        return null;
    }

    public Dictionary<string, string[]> Export() => _slots.Where(k => k.Value.Any(x => x != null)).ToDictionary(k => k.Key, k => (string[])k.Value.Clone());
    public void Import(Dictionary<string, string[]> d)
    {
        _slots.Clear();
        if (d == null) return;
        foreach (var (w, a) in d) if (WeaponDefs.Has(w)) { var n = new string[SlotCount(w)]; for (int i = 0; i < n.Length && i < a.Length; i++) n[i] = a[i] != null && TypeOf(a[i]) == SlotType(w, i) ? a[i] : null; _slots[w] = n; }
    }
}
