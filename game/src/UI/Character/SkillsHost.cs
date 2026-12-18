using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;

namespace LordSurvival.UI.Character;

/// <summary>
/// Anbindung des Fertigkeiten-Fensters (Taste K) an die Aktivitäts-Skills (Lernen durch Tun, UL).
/// UL ersetzt den klassischen Perkbaum durch Tätigkeits-Skills; sie zeigen sich je Attribut als Vorteile (nur durch Benutzen steigerbar)
/// und in der linken Liste „Tätigkeiten“. Wissen, Bücher und Herausforderungen folgen mit Kapitel 07 (hier leer).
/// </summary>
public sealed class SkillsHost : ISkillsHost
{
    private readonly ActionSkills _s; private readonly Action _close; private readonly BookShelf _lib;
    public SkillsHost(ActionSkills s, Action close, BookShelf lib = null) { _s = s; _close = close; _lib = lib ?? new BookShelf(); Rebuild(); }

    public int Points => 0;
    public IReadOnlyList<AttrView> Attributes { get; private set; } = new List<AttrView>();
    public IReadOnlyList<ActionSkillView> Actions { get; private set; } = new List<ActionSkillView>();
    public IReadOnlyList<KnowledgeView> Knowledge { get; } = new List<KnowledgeView>();
    public IReadOnlyList<BookSeriesView> Books { get; private set; } = new List<BookSeriesView>();
    public IReadOnlyList<ChallengeView> Challenges { get; } = new List<ChallengeView>();

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["EntityDamage"] = "Schaden", ["HeadDamage"] = "Kopfschaden", ["Dismember"] = "Abtrennen", ["Reload"] = "Nachladen", ["Spread"] = "Streuung", ["Recoil"] = "Rückstoß",
        ["StaminaLoss"] = "Ausdauerkosten", ["BlockDamage"] = "Blockschaden", ["HarvestCount"] = "Ausbeute", ["StaminaMax"] = "Ausdauer", ["RunRegen"] = "Laufausdauer",
        ["CrouchSpeed"] = "Schleichtempo", ["Light"] = "Sichtbarkeit", ["Noise"] = "Lärm", ["DamageResist"] = "Schadensminderung", ["ResistCold"] = "Kälteschutz °C",
        ["ResistHeat"] = "Hitzeschutz °C", ["CarryCapacity"] = "Traglast", ["LootStage"] = "Beutestufe", ["ScavengingTime"] = "Suchzeit", ["BarterSelling"] = "Verkaufspreis",
        ["CycleStamina"] = "Ausdauer beim Radfahren", ["CycleLoad"] = "Tempo bei Beladung", ["QuestReward"] = "Auftragsbelohnung", ["LockPickDurability"] = "Dietrich-Haltbarkeit",
    };

    private void Rebuild()
    {
        var attrs = new Dictionary<string, AttrView>(); var acts = new List<ActionSkillView>();
        foreach (var (id, d) in ActionSkills.D.Skills)
        {
            int lv = _s.LevelOf(id);
            var steps = d.Effects.Select(e => $"{Labels.GetValueOrDefault(e.Key, e.Key)} {Fmt(e.Value[1], e.Key)} (Stufe 100)").ToList();
            var p = new PerkView { Id = id, Name = d.Name, Level = lv, Max = ActionSkills.D.MaxLevel, Cost = 0, Steps = steps, Req = "nur durch Benutzen", ReqMet = false,
                Desc = $"Steigt durch Benutzen: {d.Name}. Jetzt: " + (lv == 0 ? "keine Wirkung" : string.Join(", ", d.Effects.Select(e => $"{Labels.GetValueOrDefault(e.Key, e.Key)} {Fmt(_s.Effect(id, e.Key), e.Key)}"))) };
            if (!attrs.TryGetValue(d.Attribute, out var a)) attrs[d.Attribute] = a = new AttrView { Name = d.Attribute, Max = 100 };
            a.Perks.Add(p); a.Level = (int)Math.Round(a.Perks.Average(x => x.Level));
            acts.Add(new ActionSkillView(d.Name, lv, lv >= ActionSkills.D.MaxLevel ? 1f : _s.Xp.GetValueOrDefault(id) / _s.XpToNext(id)));
        }
        Attributes = attrs.Values.ToList(); Actions = acts;
        Books = BookShelf.D.Series.Select(kv => new BookSeriesView(kv.Value.Name, _lib.Have(kv.Key), kv.Value.Parts, _lib.SeriesDone(kv.Key) ? (_lib.Read.Contains(kv.Value.Books.First(b => b.Complete).Id) ? "Abschluss gelesen" : "Abschluss lesbar") : "Abschluss nach allen Bänden")).ToList();
    }

    private static string Fmt(float v, string key) => key is "ResistCold" or "ResistHeat" or "CarryCapacity" ? $"+{v:0.#}" : $"{v * 100:+0.##;-0.##} %";

    public string Learn(PerkView p) => "Diese Fertigkeit steigt nur durch Benutzen.";
    public void Close() => _close();
}
