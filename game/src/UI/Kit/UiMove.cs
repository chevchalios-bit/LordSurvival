using System.Linq;
using LordSurvival.Actors;

namespace LordSurvival.UI.Kit;

/// <summary>Gegenstände zwischen zwei Beständen (Rucksack, Kiste) verschieben. Einzelstücke behalten Qualität und Zustand.</summary>
public static class UiMove
{
    /// <summary>Verschiebt n Stück. Bei einem Einzelstück (d) genau dieses. Gibt die verschobene Anzahl zurück.</summary>
    public static int Transfer(Inventory from, Inventory to, string id, int n, Durable d = null, int maxStacks = int.MaxValue)
    {
        n = System.Math.Min(n, from.Count(id));
        if (n <= 0) return 0;
        if (maxStacks < int.MaxValue)
        {
            int free = maxStacks - InventoryPanel.Entries(to).Count;
            int st = UiItems.Stack(id);
            int room = Inventory.IsDurable(id) ? free : free * st + (st - to.Count(id) % st) % st;
            n = System.Math.Min(n, System.Math.Max(0, room));
            if (n <= 0) return 0;
        }
        if (Inventory.IsDurable(id) && from.Inst.TryGetValue(id, out var list) && list.Count > 0)
        {
            var pick = d != null && list.Contains(d) ? new[] { d }.Concat(list.Where(x => x != d)).Take(n).ToList() : list.Take(n).ToList();
            foreach (var x in pick)
            {
                list.Remove(x);
                from.Items[id] -= 1;
                to.Items[id] = to.Count(id) + 1;
                if (!to.Inst.TryGetValue(id, out var tl)) to.Inst[id] = tl = new();
                tl.Add(x);
            }
            if (list.Count == 0) from.Inst.Remove(id);
            if (from.Items[id] <= 0) from.Items.Remove(id);
            int rest = n - pick.Count;   // Stücke ohne Einzeldaten (alte Stände)
            if (rest > 0 && from.Take(id, rest)) to.Add(id, rest);
            return n;
        }
        if (!from.Take(id, n)) return 0;
        to.Add(id, n);
        return n;
    }

    /// <summary>Alles aus „from“ nach „to“, solange Platz ist.</summary>
    public static int TransferAll(Inventory from, Inventory to, int maxStacks = int.MaxValue)
    {
        int moved = 0;
        foreach (var id in from.Items.Keys.ToList()) moved += Transfer(from, to, id, from.Count(id), null, maxStacks);
        return moved;
    }
}
