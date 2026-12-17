using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Loot;
using LordSurvival.UI.Trade;
using LordSurvival.World;
using LordSurvival.UI.Kit;
using LordSurvival.UI.Quests;
using LordSurvival.UI.Journal;
using LordSurvival.UI.Death;
using LordSurvival.UI.Build;
using LordSurvival.UI.Character;

namespace LordSurvival.UI.Preview;

/// <summary>Beispieldaten der Fenster aus den Tafeln 6 und 7 (Händler, Kiste, Aushang, Tagebuch, Tod, Formenmenü, Charakter, Fertigkeiten).</summary>
public partial class UiPreview
{
    private const double PreviewMinutes = 13 * 1440 + 10.5 * 60;   // Tag 14, 10:30

    private List<(string name, System.Func<Control> make)> Extra() => ExtraBase().Concat(FormShots()).ToList();

    private List<(string name, System.Func<Control> make)> ExtraBase() => new()
    {
        ("haendler", () => { var (t, st) = FakeTrader(); return new TradeWindow(_host, t, st, PreviewMinutes, () => GD.Print("Aufträge"), 3); }),
        ("haendler_verkauf", () => { var (t, st) = FakeTrader(); var w = new TradeWindow(_host, t, st, PreviewMinutes, null); w.Ready += () => w.SelectOwn("axt"); return w; }),
        ("kiste", () => new ContainerWindow(_host, FakeBox(false))),
        ("lagerkiste", () => new ContainerWindow(_host, FakeBox(true))),
        ("aushang", () => new QuestWindow(FakeQuests(false))),
        ("aushang_meine", () => { var w = new QuestWindow(FakeQuests(true)); w.Ready += () => w.ShowTab(1); return w; }),
        ("tagebuch", () => new JournalWindow(new FakeJournal { Owner = this })),
        ("tod", () => FakeDeath()),
        ("formen", () => new ShapeMenu(new FakeShapes { Owner = this })),
        ("charakter", () => new CharacterWindow(_host, new FakeChar())),
        ("charakter_voll", () => new CharacterWindow(_host, new FakeChar { Full = true })),   // Platzhalter-Gegenstände auf allen Plätzen (Kleidung gibt es erst mit Kapitel 06)
        ("fertigkeiten", () => new SkillsWindow(FakeSkills(true))),
        ("fertigkeiten_heute", () => new SkillsWindow(FakeSkills(false))),
    };

    /// <summary>Formenmenü: je Material „Alle“ und je Kategorie ein Bild (Bau-QS 6.12.).</summary>
    private IEnumerable<(string name, Func<Control> make)> FormShots()
    {
        GD.Print($"Formenmenü: {Blocks.Count} Formen, nicht eindeutige Feldbeschriftungen je Kategorie: {ShapeMenu.AmbiguousLabels()}, Notnummern V1..: {ShapeMenu.FallbackLabels()}");
        foreach (var m in Enum.GetValues<BMat>())
        {
            var mm = m;
            yield return ($"formen_alle_{m.ToString().ToLowerInvariant()}", () => { var w = new ShapeMenu(new FakeShapes { Owner = this }); w.Ready += () => w.ShowCategory(null, null, mm); return w; });
        }
        yield return ("formen_tueren", () => { var w = new ShapeMenu(new FakeShapes { Owner = this }); w.Ready += () => w.ShowCategory(ShapeMenu.DoorCat, ShapeMenu.DoorGroup, BMat.Holz); return w; });
        yield return ("formen_tueren_glas", () => { var w = new ShapeMenu(new FakeShapes { Owner = this }); w.Ready += () => { w.ShowCategory(ShapeMenu.DoorCat, ShapeMenu.DoorGroup, BMat.Holz); w.PickDoor("glas_1x1"); }; return w; });
        yield return ("formen_gruppe_traufen", () => { var w = new ShapeMenu(new FakeShapes { Owner = this }); w.Ready += () => w.ShowCategory("Dach", "Traufen und Ortgänge", BMat.Beton); return w; });
        int k = 0;
        foreach (var c in Blocks.Categories)
        {
            var cc = c; var mat = (BMat)(k++ % 4);
            yield return ($"formen_kat_{k:00}", () => { var w = new ShapeMenu(new FakeShapes { Owner = this }); w.Ready += () => w.ShowCategory(cc, null, mat); return w; });
        }
    }

    private sealed class FakeChar : ICharacterHost
    {
        public bool Full;
        public string Name => "Lord";
        public int Level => 0;
        public float XpFrac => 0;
        public string XpText => "";
        public IReadOnlyList<EquipSlotView> Clothes => Full ? FullClothes : EmptyClothes;
        private static readonly EquipSlotView[] FullClothes =
        {
            new("Kopf", "hut", "blech", 3, 0.9f), new("Maske", "brille", "stoff", 2, 0.8f), new("Brust", "weste", "stoff", 4, 0.88f), new("Gürtel", "sack", "seil", 2, 0.7f), new("Hose", "hose", "stoff", 3, 0.95f), new("Schuhe", "schuh", "brett", 2, 0.5f),
        };
        private static readonly EquipSlotView[] EmptyClothes = 
        {
            new("Kopf", "hut", Hint: "Kleidung kommt mit Kapitel 06"), new("Maske", "brille"), new("Brust", "weste"), new("Gürtel", "sack"), new("Hose", "hose"), new("Schuhe", "schuh"),
        };
        public IReadOnlyList<EquipSlotView> Weapons => Full ? FullWeapons : EmptyWeapons;
        private static readonly EquipSlotView[] FullWeapons =
        {
            new("Hauptwaffe", "sturmgewehr", "vorschlaghammer", 4, 0.7f), new("Zweitwaffe", "flinte", "rohr", 3, 0.8f), new("Pistole", "pistole", "makarov_pm", 4, 0.8f), new("Nahkampf", "messer", "machete", 3, 0.9f), new("Werkzeug", "hammer", "spitzhacke", 2, 0.6f),
        };
        private static readonly EquipSlotView[] EmptyWeapons = 
        {
            new("Hauptwaffe", "sturmgewehr"), new("Zweitwaffe", "flinte"), new("Pistole", "pistole", "makarov_pm", 4, 0.8f), new("Nahkampf", "messer", "machete", 3, 0.9f), new("Werkzeug", "hammer", "spitzhacke", 2, 0.6f),
        };
        public IReadOnlyList<EquipSlotView> Quick { get; } = new EquipSlotView[]
        {
            new("Platz 6", "stern"), new("Platz 7", "tropfen", "wasser", 0, -1), new("Platz 8", "dose", "konserve"), new("Platz 9", "verband", "verband"), new("Platz 0", "stern"),
        };
        public IReadOnlyList<MagView> Mags { get; } = new MagView[] { new("munition_9x18", 8, 8), new("munition_9x18", 5, 8), new("munition_9x18", 0, 8), new(null, 0, 8) };
        public IReadOnlyList<EquipSlotView> Bags => Full ? FullBags : EmptyBags;
        private static readonly EquipSlotView[] FullBags =
        {
            new("Rucksack", "rucksack", "schlafsack", 2, 0.9f), new("Weste", "weste", "stoff", 3, 0.88f), new("Gürteltasche", "sack", "seil", 3, 0.9f), new("Schulter", "sack"), new("Medizin", "verband", "verband", 2, 1f),
        };
        private static readonly EquipSlotView[] EmptyBags = 
        {
            new("Rucksack", "rucksack"), new("Weste", "weste"), new("Gürteltasche", "sack"), new("Schulter", "sack"), new("Medizin", "verband"),
        };
        public IReadOnlyList<BarView> Protection { get; } = new BarView[]
        {
            new("Rüstungsschutz", "61 %", 0.61f, UiStyle.Gold), new("Kälteschutz", "–", 0, UiStyle.Accent), new("Hitzeschutz", "–", 0, UiStyle.Warn), new("Körpertemperatur", "–", 0.5f, UiStyle.Good), new("Außentemperatur", "–", 0.35f, UiStyle.Faint),
        };
        public IReadOnlyList<BarView> Vitals { get; } = new BarView[]
        {
            new("Gesundheit", "58 / 85", 0.68f, new Color("d06a5a")), new("Ausdauer", "72 / 100", 0.72f, new Color("6aa0d0")), new("Sättigung", "46 %", 0.46f, UiStyle.Gold), new("Wasser", "18 %", 0.18f, new Color("6aa0d0")), new("Traglast", "30,8 / 32 kg", 0.96f, UiStyle.Gold),
        };
        public IReadOnlyList<(string text, Color color)> Effects { get; } = new[] { ("Blutung · bis Verband", new Color("d06a5a")), ("Infektion 23 %", new Color("c9d06a")) };
        public string Wear(InvEntry e, int slot) => "Kleidung kommt später.";
        public string Unequip(int slot) => "Der Rucksack bleibt.";
    }

    private sealed class FakeSkillsHost : ISkillsHost
    {
        public UiPreview Owner;
        public int Points { get; set; }
        public List<AttrView> A = new();
        public IReadOnlyList<AttrView> Attributes => A;
        public IReadOnlyList<ActionSkillView> Actions { get; set; } = new List<ActionSkillView>();
        public IReadOnlyList<KnowledgeView> Knowledge { get; set; } = new List<KnowledgeView>();
        public IReadOnlyList<BookSeriesView> Books { get; set; } = new List<BookSeriesView>();
        public IReadOnlyList<ChallengeView> Challenges { get; set; } = new List<ChallengeView>();
        public string Learn(PerkView p) { if (Points < p.Cost) return "Keine Punkte frei."; Points -= p.Cost; p.Level++; return null; }
        public void Close() => Owner.CloseWindow();
    }

    private FakeSkillsHost FakeSkills(bool future)
    {
        var h = new FakeSkillsHost { Owner = this };
        h.Knowledge = new List<KnowledgeView> { new("Schmieden", "gelernt · Forschungsakte", 0), new("Arznei", "gelernt", 0), new("Elektrik", "gesperrt · Forschungsakte fehlt", 2) };
        h.Challenges = new List<ChallengeView> { new("Hundert Befallene", 64, 100, false, "150 Marken"), new("Unter die Erde", 2, 5, false, "200 Marken"), new("Erster Auftrag", 1, 1, true, "50 Marken") };
        if (!future) return h;
        h.Points = 3;
        PerkView P(string n, string i, int l, int m, params string[] steps) => new() { Name = n, Icon = i, Level = l, Max = m, Steps = steps.ToList(), Desc = "Wer weiß, wo er hinschlägt, holt mehr aus dem Fels." };
        var abbau = P("Abbau", "stein", 3, 5, "+10 % Stein", "+20 % Stein", "+30 % Stein", "+45 % Erz", "Werkzeug −20 % Verschleiß"); abbau.Req = "Kraft 4"; abbau.ReqMet = true;
        h.A.Add(new AttrView { Name = "Kraft", Icon = "muskel", Level = 6, Perks = { P("Schwere Waffen", "axt", 2, 5, "+10 %", "+20 %", "+30 %", "+40 %", "+50 %"), abbau, P("Lastenträger", "rucksack", 1, 5, "+2 kg", "+4 kg", "+6 kg", "+8 kg", "+10 kg"), P("Zähigkeit", "herz", 0, 5, "+5", "+10", "+15", "+20", "+25"), P("Bauen", "hammer", 2, 5, "", "", "", "", ""), P("Zerlegen", "schrott", 1, 3, "", "", "") } });
        h.A.Add(new AttrView { Name = "Wahrnehmung", Icon = "auge", Level = 4 });
        h.A.Add(new AttrView { Name = "Ausdauer", Icon = "herz", Level = 5 });
        h.A.Add(new AttrView { Name = "Geschick", Icon = "handschuh", Level = 3 });
        h.A.Add(new AttrView { Name = "Verstand", Icon = "buch", Level = 2 });
        h.A.Add(new AttrView { Name = "Handwerk", Icon = "hammer", Level = 4 });
        h.Actions = new List<ActionSkillView> { new("Holzarbeit", 4, 0.62f), new("Kochen", 2, 0.35f), new("Schusswaffen", 1, 0.18f), new("Erste Hilfe", 3, 0.48f) };
        h.Books = new List<BookSeriesView> { new("Reihe Bergbau", 3, 7, "Bohrer herstellbar") };
        return h;
    }

    private Control FakeDeath()
    {
        var d = new DeathInfo { When = "Tag 14 · 22:41 Uhr", Cause = "Gebissen und zu Boden gerissen. Horde der Größe 80 bei der Kirche Brandau.", Delay = 0 };
        d.Facts.Add(("Überlebt", "13 Tage 22 h", null));
        d.Facts.Add(("Besiegt", "64 Befallene", null));
        d.Facts.Add(("Erfahrungsmalus", "keiner (kommt mit 07)", UiStyle.Faint));
        d.Facts.Add(("Nahrung und Wasser", "bleiben", null));
        d.Facts.Add(("Rucksack", "liegt am Todesort", UiStyle.Gold));
        d.Facts.Add(("Auftragsgut", "im Rucksack, zurückholbar", UiStyle.Gold));
        var o = new List<RespawnOption>
        {
            new("Am Schlafsack", "Scheune Feldweg · 0,8 km vom Rucksack", () => GD.Print("Schlafsack")),
            new("Am Startpunkt", "Ortsrand Brandau · 1,6 km vom Rucksack", () => GD.Print("Start")),
            new("Zufälliger Ort", "irgendwo in der Region", null, false, "kommt später"),
            new("Bei einem Mitspieler", "nur in Koop-Spielen", null, false, "kommt mit Koop"),
        };
        return new DeathScreen(d, o, () => GD.Print("Hauptmenü"));
    }

    private sealed class FakeShapes : IShapeHost
    {
        public UiPreview Owner;
        public BShape Shape { get; private set; } = BShape.Treppe;
        public BMat Mat { get; private set; } = BMat.Holz;
        public int Have(BShape s, BMat m) => m == BMat.Holz ? (int)s * 3 % 7 + (s == BShape.Treppe ? 4 : 0) : m == BMat.Blech && s < BShape.Treppe ? 2 : 0;
        public bool Known(BShape s, BMat m) => true;   // im Spiel ist jede Form mit jedem Material herstellbar (Formbausatz je Material)
        // wie BuildDoors.All (PR #33), nur für die Vorschau
        public IReadOnlyList<ShapeDoor> Doors { get; } = new[]
        {
            new ShapeDoor("tuer_1x2", "Tür 1 × 2", 1, 2, 4, true), new ShapeDoor("doppeltuer_2x2", "Doppeltür 2 × 2", 2, 2, 8, true),
            new ShapeDoor("luke_1x1", "Luke 1 × 1 (liegend)", 1, 1, 2, true), new ShapeDoor("glas_1x1", "Glasblock 1 × 1", 1, 1, 1, false),
            new ShapeDoor("garagentor_3x3", "Garagentor 3 × 3", 3, 3, 12, true),
        };
        public bool DoorMatOk(string key, BMat m) => key == "glas_1x1" ? m == BMat.Holz : m is BMat.Holz or BMat.Blech or BMat.Stahl;
        public int DoorHave(string key, BMat m) => key == "tuer_1x2" && m == BMat.Holz ? 2 : 0;
        public void ChooseDoor(string key, BMat m) => Owner.CloseWindow();
        public HashSet<string> Favorites { get; } = new() { Blocks.Keys[(int)BShape.Wand], Blocks.Keys[(int)BShape.Treppe] };
        public void Choose(BShape s, BMat m) { Shape = s; Mat = m; GD.Print($"Form {s} {m}"); }
        public void Close() => Owner.CloseWindow();
    }

    private sealed class FakeQuestHost : IQuestHost
    {
        public UiPreview Owner;
        public string BoardTitle => "Aushang · Brandau";
        public string Reputation => "geschätzt";
        public List<QuestView> O = new(), M = new(), F = new();
        public IReadOnlyList<QuestView> Offers => O;
        public IReadOnlyList<QuestView> Mine => M;
        public IReadOnlyList<QuestView> Finished => F;
        public int MaxActive => 1;
        public Image Aerial { get; set; }
        public float WorldHalf { get; set; }
        public string Accept(int id) { var q = O.Find(x => x.Id == id); O.Remove(q); M.Add(q); return null; }
        public string Abandon(int id) { M.RemoveAll(x => x.Id == id); return null; }
        public string TurnIn(int id, int reward) { var q = M.Find(x => x.Id == id); M.Remove(q); F.Add(q); return null; }
        public void ShowOnMap(Vector2 pos) => GD.Print($"Karte auf {pos}");
        public void Close() => Owner.CloseWindow();
    }

    private FakeQuestHost FakeQuests(bool active)
    {
        var w = _map?.World;
        var start = _map != null ? _map.PlayerPos + new Vector2(-60, -140) : Vector2.Zero;
        var h = new FakeQuestHost { Owner = this, Aerial = _aerial, WorldHalf = w?.Half ?? 0 };
        QuestView Q(int id, int tier, string kind, string title, string giver, string place, Vector2 off, string text, bool vague = false, string enemies = "wenige", string lockText = null)
        {
            var q = new QuestView
            {
                Id = id, Tier = tier, TierName = LordSurvival.World.QuestGen.TierNames[tier], Kind = kind, Title = title, Giver = giver, Place = place, Text = text,
                Start = start, Target = start + off, Meters = off.Length(), Dir = Compass.Name(Mathf.Atan2(off.X, -off.Y)), Vague = vague, Enemies = enemies,
                Locked = lockText != null, LockText = lockText ?? "",
                Rewards = new()
                {
                    new("Marken", new[] { ("marken", 40 + 30 * tier) }),
                    new("Arznei", new[] { ("antibiotika", 2), ("verband", 3), ("marken", 10 + 15 * tier) }),
                    new("Werkzeug", new[] { ("spitzhacke", 1), ("marken", 10 + 15 * tier) }),
                },
            };
            return q;
        }
        var a = Q(1, 2, "Lieferung", "Medizin für die Mühle", "Marta Lenz, Müllerin", "Wohnhaus Am Bach", new Vector2(420, -380),
            "„Mein Bruder hat Fieber, seit drei Tagen. Im alten Haus am Bach hat der Doktor gewohnt. Wenn da noch Tabletten sind, bring sie mir. Und sei leise, da drüben sind welche.“");
        a.Goals = new() { new("Zum Wohnhaus Am Bach gehen", "", 1), new("Antibiotika finden", "0 / 2"), new("Verbandszeug finden", "0 / 4"), new("Zurück zum Aushang und abgeben", "", 2) };
        h.O.Add(a);
        var b = Q(2, 1, "Gegenstand bergen", "Der verschwundene Hund", "Jonas Berger", "Scheune Feldweg", new Vector2(-260, 210), "Halsband und Leine aus der Scheune holen. Der Hund ist weg, aber das Halsband war von seinem Vater.");
        b.Goals = new() { new("Scheune durchsuchen", "0 / 1"), new("Zurück zum Aushang", "", 2) }; h.O.Add(b);
        var c = Q(3, 3, "Gebäude räumen", "Lärm in der Kirche", "Pfarrer Albrecht", "Kirche Brandau", new Vector2(150, 520), "Nachts hört man es klopfen. Räum die Kirche, damit wir die Glocke wieder läuten können.", enemies: "8 Befallene");
        c.Goals = new() { new("Befallene in der Kirche besiegen", "0 / 8"), new("Zurück zum Aushang", "", 2) }; h.O.Add(c);
        var d = Q(4, 4, "Strom wiederherstellen", "Licht im Stollen", "Ingrid Maas", "Bunker S2 am Steinbruch", new Vector2(-1400, -1500), "Die Notbeleuchtung im Stollen ist aus. Eine neue Sicherung reicht wohl.", enemies: "unbekannt");
        d.Goals = new() { new("Sicherungskasten finden", "0 / 1"), new("Sicherung einsetzen", "", 2) }; d.TimeLimit = "noch 6 h"; h.O.Add(d);
        var e = Q(5, 5, "Bunker suchen", "Funkstille", "Funker Weiß", "ungefähres Gebiet Nordwald", new Vector2(2600, -2200), "Seit Tagen kein Signal aus dem Nordwald. Irgendwo dort ist ein Zugang.", true, "viele");
        e.Goals = new() { new("Zugang finden", "0 / 1") }; e.Locked = true; e.LockText = "Erst ab Ruf „vertraut“."; h.O.Add(e);
        if (active)
        {
            var m = Q(9, 2, "Gegenstand bergen", "Werkzeug für Haller", "Karl Haller, Schlosser", "Werkstatt Kanalstraße", new Vector2(300, 260),
                "„Meine Zange, die große. Liegt in der Werkstatt unten am Kanal. Ich trau mich da nicht mehr rein.“");
            m.Goals = new() { new("Werkstatt erreichen", "", 1), new("Rohrzange finden", "1 / 1", 1), new("Zurück zum Aushang und abgeben", "", 1) };
            m.Ready = true; h.M.Add(m);
            var f = Q(8, 1, "Lieferung", "Holz für den Ofen", "Oma Kranz", "Brandau", new Vector2(20, 10), "Zehn Scheite Holz."); f.Goals = new() { new("10 Holz abgeben", "10 / 10", 1) }; h.F.Add(f);
        }
        return h;
    }

    private sealed class FakeJournal : IJournalHost
    {
        public UiPreview Owner;
        public List<JournalEntry> E = new()
        {
            new() { Group = "Erste Schritte", Title = "Überleben in der ersten Nacht", Unread = true,
                Text = "Die Dunkelheit macht sie wach. Was tagsüber schlurft, rennt nachts. Such dir vor Sonnenuntergang ein Haus mit fester Tür, verbarrikadiere die Fenster und bleib leise.\n\nEin Lagerfeuer hält dich warm und kocht dein Wasser ab, aber es ist weithin zu sehen und zu riechen. Brennt es nachts, kommen sie.\n\nLeg einen Schlafsack hin. Stirbst du, wachst du dort wieder auf, und dein Rucksack bleibt am Ort deines Todes liegen.",
                Picture = GD.Load<Texture2D>("res://assets/ui/menu/hintergrund.jpg"), Keys = new() { ("Tab", "Rucksack"), ("B", "Bauen"), ("E", "Benutzen"), ("Strg", "Schleichen"), ("M", "Karte"), ("J", "Tagebuch") } },
            new() { Group = "Erste Schritte", Title = "Herstellen im Rucksack", Text = "Verbände, Fackeln und einfache Werkzeuge stellst du im Rucksack her (Tab, Reiter Herstellen). Für alles Größere brauchst du Stationen." },
            new() { Group = "Erste Schritte", Title = "Stationen und Brennstoff", Text = "Lagerfeuer, Werkbank, Schmiede: jede Station kann nur, wofür sie gebaut ist. Feuer brauchen Brennstoff." },
            new() { Group = "Wissen", Title = "Wasser abkochen", Text = "Teichwasser macht krank. Im Kochtopf am Lagerfeuer abkochen." },
            new() { Group = "Wissen", Title = "Infektion und Antibiotika", Text = "Bisse entzünden sich. Antibiotika halten die Infektion auf." },
            new() { Group = "Funde", Title = "Notizen eines Funkers", Unread = true, Text = "„Tag 9. Die Antenne auf dem Wasserturm ist hin. Ab morgen versuche ich es vom Steinbruch aus.“" },
            new() { Group = "Schatzkarten", Title = "Kiste unter der Eiche", Tag = "offen", Text = "Eine Eiche am Waldrand nördlich von Brandau, zwanzig Schritte vom Bach.", MapPos = new Vector2(400, -900) },
            new() { Group = "Herausforderungen", Title = "Hundert Befallene", Have = 64, Need = 100, Text = "Besiege 100 Befallene. Belohnung: 150 Marken." },
            new() { Group = "Herausforderungen", Title = "Unter die Erde", Have = 2, Need = 5, Text = "Betritt 5 Bunker. Belohnung: 200 Marken." },
            new() { Group = "Herausforderungen", Title = "Erster Auftrag", Have = 1, Need = 1, Done = true, Text = "Erledige einen Auftrag. Belohnung: 50 Marken." },
        };
        public IReadOnlyList<JournalEntry> Entries => E;
        public void MarkRead(JournalEntry e) { }
        public void ShowOnMap(Vector2 pos) => GD.Print($"Karte {pos}");
        public void Close() => Owner.CloseWindow();
    }

    private static (Trader, TraderState) FakeTrader()
    {
        var t = new Trader { Id = 0, Name = "Kessler", Place = "Raststätte Brandau", Tier = 2, PriceFactor = 1.1f };
        var st = new TraderState { Rep = 9, BoughtToday = 60 };
        LordSurvival.World.Trade.Refresh(t, st, PreviewMinutes, 1234567);
        return (t, st);
    }

    private static ContainerData FakeBox(bool own)
    {
        var c = new ContainerData { Title = own ? "Vorräte Keller" : "Werkzeugschrank", Own = own, Slots = own ? 30 : 12 };
        var b = c.Box;
        if (own) { b.Add("konserve", 14); b.Add("wasser", 9); b.Add("holz", 60); b.Add("naegel", 220); b.Add("stoff", 18); b.Add("brett", 24); b.Add("schrott", 31); b.Add("verband", 6); b.Add("schaufel", 1, 3); }
        else { b.Add("schrott", 4); b.Add("naegel", 35); b.Add("sicherung", 1); b.Add("schaufel", 1, 2); b.Add("stoff", 2); b.Inst["schaufel"][0].Cond = 0.42f; }
        c.Facts.Add(("Ort", own ? "Hof Mühlfeld, Keller" : "Werkstatt Am Mühlbach", null));
        c.Facts.Add(own ? ("Gehört", "dir", UiStyle.Good) : ("Durchsucht", "eben, von dir", null));
        c.Facts.Add(("Schloss", "keins", UiStyle.Faint));
        if (!own) c.Facts.Add(("Neu gefüllt", "nie (Beute bleibt weg)", UiStyle.Faint));
        if (own) { c.PickUp = () => GD.Print("Aufheben"); c.Rename = s => GD.Print("Name " + s); }
        return c;
    }
}
