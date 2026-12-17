using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI;
using LordSurvival.UI.Character;
using LordSurvival.UI.Kit;

namespace LordSurvival;

/// <summary>
/// Anbindung des Ausrüstungsfensters (Lord 17.12., Master 12a UI): Taste P oder Reiter „Charakter“ im Rucksack.
/// Kleidung, Rucksack, Taschen und Gewehre gibt es im Spiel noch nicht (Master 06, Schusswaffen R-W): diese Plätze bleiben leer.
/// </summary>
public partial class Main
{
    private CharacterWindow _charWin;
    private void OpenCharacterWindow()
    {
        _charWin ??= new CharacterWindow(this, new CharHost(this));   // sonst im Ladeablauf vorgewärmt
        OpenWindow(_charWin);
    }

    bool IUiHost.HasTab(string tab) => tab == "Charakter";
    void IUiHost.OpenTab(string tab) { if (tab == "Charakter") { CloseDialog(); OpenCharacterWindow(); } }

    internal sealed class CharHost : ICharacterHost
    {
        private readonly Main _m;
        public CharHost(Main m) { _m = m; }
        private Player P => _m._player;
        private static readonly string[] MeleeIds = { "machete", "rohr", "keule", "axt" };
        private static readonly string[] ToolIds = { "spitzhacke", "schaufel", "vorschlaghammer", "axt" };

        public string Name => "Überlebender";
        public int Level => 0;
        public float XpFrac => 0;
        public string XpText => "";

        private EquipSlotView View(string name, string icon, string id, string hint = "")
        {
            if (id == null || P.Inv.Count(id) <= 0) return new EquipSlotView(name, icon, Hint: hint);
            var d = P.Inv.Best(id);
            return new EquipSlotView(name, icon, id, d?.Q ?? 0, d?.Cond ?? -1);
        }
        private string First(string[] ids, string skip = null) => ids.FirstOrDefault(i => i != skip && P.Inv.Count(i) > 0);

        public IReadOnlyList<EquipSlotView> Clothes { get; } = new EquipSlotView[]
        {
            new("Kopf", "hut", Hint: "Kleidung kommt mit Kapitel 06"), new("Maske", "brille", Hint: "Kleidung kommt mit Kapitel 06"), new("Brust", "weste", Hint: "Kleidung kommt mit Kapitel 06"),
            new("Gürtel", "sack", Hint: "Kleidung kommt mit Kapitel 06"), new("Hose", "hose", Hint: "Kleidung kommt mit Kapitel 06"), new("Schuhe", "schuh", Hint: "Kleidung kommt mit Kapitel 06"),
        };

        public IReadOnlyList<EquipSlotView> Weapons
        {
            get
            {
                string held = P.Held;
                string melee = held != null && MeleeIds.Contains(held) ? held : First(MeleeIds);
                string tool = held != null && ToolIds.Contains(held) && held != melee ? held : First(ToolIds, melee);
                return new[]
                {
                    View("Hauptwaffe", "sturmgewehr", null, "Gewehre kommen mit den Schusswaffen"), View("Zweitwaffe", "flinte", null, "Gewehre kommen mit den Schusswaffen"),
                    View("Pistole", "pistole", "makarov_pm"), View("Nahkampf", "messer", melee), View("Werkzeug", "hammer", tool),
                };
            }
        }

        public IReadOnlyList<EquipSlotView> Quick
        {
            get
            {
                var l = new List<EquipSlotView>();
                for (int k = 5; k < 10; k++)
                {
                    string id = k < P.Quick.Length ? P.Quick[k] : null;
                    var d = id != null ? P.Inv.Best(id) : null;
                    l.Add(id != null && P.Inv.Count(id) > 0 ? new EquipSlotView($"Platz {(k + 1) % 10}", "stern", id, d?.Q ?? 0, d?.Cond ?? -1) : new EquipSlotView($"Platz {(k + 1) % 10}", "stern"));
                }
                return l;
            }
        }

        public IReadOnlyList<MagView> Mags
        {
            get
            {
                var l = new List<MagView>();
                string gun = P.Held != null && Weapons_IsRanged(P.Held) ? P.Held : (P.Inv.Count("makarov_pm") > 0 ? "makarov_pm" : null);
                if (gun != null)
                {
                    var def = LordSurvival.Weapons.WeaponDefs.Get(gun);
                    if (def.Magazin > 0)
                    {
                        l.Add(new MagView(def.Munition, P.RoundsOf(gun), def.Magazin));
                        int reserve = P.Inv.Count(def.Munition);
                        while (l.Count < 4 && reserve > 0) { int n = Math.Min(def.Magazin, reserve); l.Add(new MagView(def.Munition, n, def.Magazin)); reserve -= n; }
                    }
                }
                while (l.Count < 4) l.Add(new MagView(null, 0, 1));
                return l;
            }
        }
        private static bool Weapons_IsRanged(string id) => LordSurvival.Weapons.WeaponDefs.Has(id) && LordSurvival.Weapons.WeaponDefs.Get(id).Fern;

        public IReadOnlyList<EquipSlotView> Bags { get; } = new EquipSlotView[]
        {
            new("Rucksack", "rucksack", Hint: "Tragausrüstung kommt später"), new("Weste", "weste", Hint: "Tragausrüstung kommt später"), new("Gürteltasche", "sack", Hint: "Tragausrüstung kommt später"),
            new("Schulter", "sack", Hint: "Tragausrüstung kommt später"), new("Medizin", "verband", Hint: "Tragausrüstung kommt später"),
        };

        public IReadOnlyList<BarView> Protection { get; } = new BarView[]
        {
            new("Rüstungsschutz", "–", 0, UiStyle.Gold), new("Kälteschutz", "–", 0, UiStyle.Accent), new("Hitzeschutz", "–", 0, UiStyle.Warn),
            new("Körpertemperatur", "–", 0.5f, UiStyle.Good), new("Außentemperatur", "–", 0.35f, UiStyle.Faint),
        };

        public IReadOnlyList<BarView> Vitals
        {
            get
            {
                var s = P.Surv;
                float cap = Math.Max(1f, P.Inv.Capacity);
                return new[]
                {
                    new BarView("Gesundheit", $"{Math.Round(s.Health)} / {Math.Round(s.HealthMax)}", s.Health / Math.Max(1, s.HealthMax), new Color("d06a5a")),
                    new BarView("Ausdauer", $"{Math.Round(s.Stamina)} / {Math.Round(s.StaminaMax)}", s.Stamina / 100f, new Color("6aa0d0")),
                    new BarView("Sättigung", $"{Math.Round(s.Food)} %", s.Food / 100f, UiStyle.Gold),
                    new BarView("Wasser", $"{Math.Round(s.Water)} %", s.Water / 100f, new Color("6aa0d0")),
                    new BarView("Traglast", $"{UiStyle.Num(P.Inv.Mass, "0.0")} / {Math.Round(cap)} kg", P.Inv.Mass / cap, P.Inv.Mass > cap ? UiStyle.Bad : UiStyle.Gold),
                };
            }
        }

        public IReadOnlyList<(string text, Color color)> Effects => new List<(string, Color)>();

        public string Wear(InvEntry e, int slot)
        {
            if (e == null) return null;
            if (slot >= 20 && slot <= 24 || slot == -1 && !Craft.IsWeapon(e.Id) && !IsTool(e.Id))
            {
                int k = slot >= 20 ? 5 + slot - 20 : Array.FindIndex(P.Quick, 5, q => q == null);
                if (k < 5 || k >= P.Quick.Length) return "Kein freier Schnellzugriffsplatz.";
                P.Quick[k] = e.Id;
                return null;
            }
            if (slot >= 10 && slot <= 14 || slot == -1)
            {
                if (slot == 10 || slot == 11) return "Gewehre kommen mit den Schusswaffen.";
                if (!Craft.IsWeapon(e.Id) && !IsTool(e.Id)) return "Das lässt sich nicht in die Hand nehmen.";
                P.Equip(e.Id);
                return null;
            }
            return "Kleidung und Tragausrüstung kommen später (Kapitel 06).";
        }

        private static bool IsTool(string id) => ToolIds.Contains(id);

        public string Unequip(int slot)
        {
            if (slot >= 20 && slot <= 24) { int k = 5 + slot - 20; if (k < P.Quick.Length) P.Quick[k] = null; return null; }
            if (slot >= 10 && slot <= 14) { P.Equip(null); return null; }
            return null;
        }
    }
}
