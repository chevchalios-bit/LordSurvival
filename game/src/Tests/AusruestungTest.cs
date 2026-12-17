using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI;
using LordSurvival.UI.Character;

namespace LordSurvival.Tests;

/// <summary>Ausrüstungsfenster im Muster vom 17.12.: Plätze und Werte des Hosts (Master 12a UI, Lord 17.12.).</summary>
public static class AusruestungTest
{
    private sealed class H : ICharacterHost
    {
        public int Weap = 5, Cloth = 6;
        public string Name => "T"; public int Level => 0; public float XpFrac => 0; public string XpText => "";
        public IReadOnlyList<EquipSlotView> Clothes => Make(Cloth);
        public IReadOnlyList<EquipSlotView> Weapons => Make(Weap);
        public IReadOnlyList<EquipSlotView> Quick => Make(5);
        public IReadOnlyList<MagView> Mags { get; set; } = new[] { new MagView("munition_9x18", 8, 8) };
        public IReadOnlyList<EquipSlotView> Bags => Make(5);
        public IReadOnlyList<BarView> Protection => Bars(5);
        public IReadOnlyList<BarView> Vitals => Bars(5);
        public IReadOnlyList<(string text, Color color)> Effects => new List<(string, Color)>();
        public string Wear(InvEntry e, int slot) => null;
        public string Unequip(int slot) => null;
        private static List<EquipSlotView> Make(int n) { var l = new List<EquipSlotView>(); for (int i = 0; i < n; i++) l.Add(new("x", "stern")); return l; }
        private static List<BarView> Bars(int n) { var l = new List<BarView>(); for (int i = 0; i < n; i++) l.Add(new("x", "0", 0, Colors.White)); return l; }
    }

    public static IEnumerable<(string, bool, string)> Run()
    {
        var ok = new H();
        yield return ("Ausrüstung: Muster vollständig", CharacterWindow.Validate(ok) == null, CharacterWindow.Validate(ok) ?? "6 Kleidung, 5 Waffen, 5 Gürtel, 5 Taschen");
        yield return ("Ausrüstung: fehlender Waffenplatz wird erkannt", CharacterWindow.Validate(new H { Weap = 4 }) != null, "");
        yield return ("Ausrüstung: Magazin über Größe wird erkannt", CharacterWindow.Validate(new H { Mags = new[] { new MagView("munition_9x18", 9, 8) } }) != null, "");
    }
}
