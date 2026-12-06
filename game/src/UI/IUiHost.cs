using System.Collections.Generic;
using LordSurvival.Actors;

namespace LordSurvival.UI;

/// <summary>
/// Schmale Schnittstelle zwischen den Fenstern (game/src/UI, UI-Designer) und dem Spiel (Main, Spielcode-Thread).
/// Die Fenster lesen Inventar und Stationen direkt und ändern sie nur über Craft.* (Kapitel 08) oder über diese Methoden.
/// </summary>
public interface IUiHost
{
    Inventory Inv { get; }
    HashSet<string> Known { get; }
    /// <summary>Schnellleiste des Spielers (Plätze 1 …).</summary>
    string[] Quick { get; }
    /// <summary>-1 = Hände (Rucksack), sonst Index der aufgestellten Station.</summary>
    StationState StationOf(int idx);
    /// <summary>Zahl der Lagerkisten in Reichweite (UL „Lager in der Nähe“), 0 solange es keine gibt.</summary>
    int NearbyStorage(int idx);
    /// <summary>Essen, Trinken, Verbinden … (Player.Usable).</summary>
    void Use(string id);
    /// <summary>Bausatz aus dem Rucksack aufstellen.</summary>
    void Place(string kit);
    /// <summary>Forschungsunterlagen lesen (Wissen nach Kapitel 07).</summary>
    void Read(string id);
    /// <summary>Gegenstände fallen lassen (als Beutel in der Welt). Darf ablehnen und eine Meldung zurückgeben.</summary>
    string Drop(string id, int n);
    /// <summary>Station abbauen (Bausatz zurück ins Gepäck).</summary>
    void RemoveStation(int idx);
    /// <summary>Herstellung an Station idx wurde geändert (z. B. Licht am Lagerfeuer aktualisieren).</summary>
    void StationChanged(int idx);
    void Message(string text);
    /// <summary>Fenster schließen, Maus wieder fangen, Spieler freigeben.</summary>
    void Close();
    /// <summary>Reiter im Rucksackkopf: anderes Fenster öffnen („Charakter“, „Fertigkeiten“, „Bücher“, „Forschung“,
    /// „Karte“, „Aufträge“, „Herausforderungen“, „Tagebuch“, „Gruppe“). Das Spiel schließt den Rucksack und öffnet das Fenster.</summary>
    void OpenTab(string tab) { }
    /// <summary>Gibt es dieses Fenster schon im Spiel? Sonst bleibt der Reiter gesperrt („kommt später“).</summary>
    bool HasTab(string tab) => false;
}
