using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.UI.Loading;

namespace LordSurvival.Tests;

/// <summary>Ladebildschirm-Daten (Lord 18.12.): Mindestmengen, Kategorien, Textlängen, Auswahl ohne Wiederholung, Fortschritt.</summary>
public static class LadeTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("LadeTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Laden: Datei hat mindestens 36 Tipps, 15 Lore, 7 Schritte, 12 Motive", () =>
        {
            var d = LadeDaten.Laden();
            return (d.Tipps.Count >= 36 && d.Lore.Count >= 15 && d.Schritte.Count >= 7 && d.Motive.Count >= 12,
                $"{d.Tipps.Count} Tipps · {d.Lore.Count} Lore · {d.Schritte.Count} Schritte · {d.Motive.Count} Motive");
        });
        Try("Laden: alle sechs Tipp-Kategorien belegt (je mindestens 4)", () =>
        {
            var d = LadeDaten.Laden();
            var need = new[] { "Überleben", "Crafting", "Zombies", "Steuerung", "Strom", "Bau" };
            var low = need.Where(k => d.Tipps.Count(t => t.Kategorie == k) < 4).ToList();
            return (low.Count == 0, low.Count == 0 ? "alle belegt" : "zu wenig: " + string.Join(", ", low));
        });
        Try("Laden: keine leeren, doppelten oder überlangen Texte, Ids eindeutig", () =>
        {
            var d = LadeDaten.Laden();
            bool leer = d.Tipps.Any(t => string.IsNullOrWhiteSpace(t.Text)) || d.Lore.Any(l => string.IsNullOrWhiteSpace(l.Text) || string.IsNullOrWhiteSpace(l.Quelle));
            bool lang = d.Tipps.Any(t => t.Text.Length > 140) || d.Lore.Any(l => l.Text.Length > 170);
            bool dop = d.Tipps.Select(t => t.Text).Distinct().Count() != d.Tipps.Count || d.Lore.Select(l => l.Text).Distinct().Count() != d.Lore.Count
                       || d.Tipps.Select(t => t.Id).Distinct().Count() != d.Tipps.Count || d.Lore.Select(l => l.Id).Distinct().Count() != d.Lore.Count;
            return (!leer && !lang && !dop, $"leer {leer} · überlang {lang} · doppelt {dop}");
        });
        Try("Laden: Karte hat Route und Orte innerhalb 1920 × 1080", () =>
        {
            var k = LadeDaten.Laden().KarteDaten;
            bool im = k.Route.All(p => p[0] >= 0 && p[0] <= 1920 && p[1] >= 0 && p[1] <= 1080) && k.Orte.All(o => o.X is >= 0 and <= 1920 && o.Y is >= 0 and <= 1080);
            return (k.Route.Count >= 20 && k.Orte.Count >= 5 && im, $"Route {k.Route.Count} Punkte · Orte {k.Orte.Count}");
        });
        Try("Laden: nächster Tipp wiederholt nie den letzten", () =>
        {
            var rng = new Random(16);
            int last = -1; bool ok = true;
            for (int i = 0; i < 2000; i++) { int n = LadeDaten.Naechster(36, last, rng); ok &= n >= 0 && n < 36 && n != last; last = n; }
            return (ok, "2000 Züge");
        });
        Try("Laden: Schritttext folgt dem Fortschritt, Randwerte gültig", () =>
        {
            var d = LadeDaten.Laden();
            return (d.SchrittText(0) == d.Schritte[0] && d.SchrittText(1) == d.Schritte[^1] && d.SchrittText(0.5f).Length > 0, $"0 % „{d.SchrittText(0)}“ · 100 % „{d.SchrittText(1)}“");
        });
        return res;
    }
}
