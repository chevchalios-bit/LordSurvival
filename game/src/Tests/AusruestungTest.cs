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
        yield return Verdrahtung();
        // Hauptmenü zeigt die echte Version: das Änderungsprotokoll hat für sie einen Abschnitt, und die Menüzeile trägt sie (Ober-QS 17.12. P1)
        string vz = LordSurvival.UI.Menu.MainMenu.VersionText(Main.Version);
        yield return ("Ausrüstung: Hauptmenü zeigt die laufende Version mit Protokollabschnitt", vz.Contains(Main.Version) && Main.Aenderungen(Main.Version) != null, vz);
        yield return ("Ausrüstung: Magazin über Größe wird erkannt", CharacterWindow.Validate(new H { Mags = new[] { new MagView("munition_9x18", 9, 8) } }) != null, "");
    }

    /// <summary>Umlaute, ß und Gedankenstrich in ASCII (ä→ae …), für Ausgaben, die eine Windows-Konsole unverändert durchreichen muss.</summary>
    internal static string Ascii(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length + 8);
        foreach (var c in s)
            switch (c)
            {
                case 'ä': sb.Append("ae"); break; case 'ö': sb.Append("oe"); break; case 'ü': sb.Append("ue"); break;
                case 'Ä': sb.Append("Ae"); break; case 'Ö': sb.Append("Oe"); break; case 'Ü': sb.Append("Ue"); break;
                case 'ß': sb.Append("ss"); break; case '–' or '—': sb.Append('-'); break;
                default: sb.Append(c < 128 ? c : '?'); break;
            }
        return sb.ToString();
    }

    /// <summary>Verdrahtung im echten Spiel (Bild-QS 17.12.): Taste P öffnet und schließt das Fenster, Inhalt kommt aus Gepäck und Gürtel.</summary>
    private static (string, bool, string) Verdrahtung()
    {
        var exe = OS.GetExecutablePath();
        var res = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
        string oldXdg = OS.GetEnvironment("XDG_DATA_HOME");
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_ausruestungsprobe");
        if (OS.GetName() == "Linux") OS.SetEnvironment("XDG_DATA_HOME", tmp);
        var outp = new Godot.Collections.Array();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int code = OS.Execute(exe, new[] { "--headless", "--path", res, "--", "--ausruestungsprobe" }, outp, true);
        if (OS.GetName() == "Linux") { if (string.IsNullOrEmpty(oldXdg)) OS.UnsetEnvironment("XDG_DATA_HOME"); else OS.SetEnvironment("XDG_DATA_HOME", oldXdg); }
        var text = string.Join("\n", System.Linq.Enumerable.Select(outp, x => x.AsString()));
        var lines = new List<string>();
        foreach (var l in text.Split('\n')) { int i = l.IndexOf("AUSRUESTUNGSPROBE "); if (i >= 0) lines.Add(l[(i + 18)..].Trim()); }
        var fehler = lines.FindAll(l => l.Contains("FEHLER"));
        string[] pflicht = { "Gegenstandsbilder: jeder Gegenstand hat Bild oder eigenes Symbol: ok", "Öffnen mit Taste P: ok", "Pistole belegt: ok", "Nahkampf belegt: ok", "Werkzeug belegt: ok", "Schnellzugriff 6–0", "Magazine: ok", "Werte aus dem Spiel: ok", "Anlegen auf Schnellzugriff 0: ok", "Schließen mit Taste P: ok", "Gegenprobe (ungebundene Taste öffnet nichts): ok" };
        var fehlt = new List<string>();
        foreach (var p in pflicht) if (!lines.Exists(l => l.StartsWith(Ascii(p)))) fehlt.Add(p);
        return ("Ausrüstung: Verdrahtung im echten Spiel (Taste P, Gepäck, Gürtel, Magazine, Schließen)", code == 0 && fehler.Count == 0 && fehlt.Count == 0,
            $"Ausrüstungsprobe Exit {code} in {sw.Elapsed.TotalSeconds:0} s, {lines.Count} Zeilen" + (fehler.Count > 0 ? "; " + string.Join("; ", fehler).Replace("|", "/") : "") + (fehlt.Count > 0 ? "; fehlt: " + string.Join(", ", fehlt) : ""));
    }
}
