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
    /// <summary>Gegenstand in der Hand (Waffe/Werkzeug), null = Fäuste. Rechtsklick-Menü „Ausrüsten“ (Lord 6.12.).</summary>
    string Equipped => null;
    /// <summary>Lässt sich der Gegenstand in die Hand nehmen? Standard: nein (Menüpunkt fehlt dann).</summary>
    bool CanEquip(string id) => false;
    /// <summary>In die Hand nehmen; null = Hand leeren.</summary>
    void Equip(string id) { }
    /// <summary>Lässt sich der Gegenstand zerlegen (Rohstoffe zurück)? Standard: nein.</summary>
    bool CanScrap(string id) => false;
    /// <summary>n Stück zerlegen; Rückgabe ist die Meldung für den Spieler.</summary>
    string Scrap(string id, int n) => null;
    /// <summary>Mod-Slots der Waffen (Master v19 S19.5); null = Fenster zeigt keine Slots.</summary>
    LordSurvival.Weapons.WeaponMods Mods => null;
    /// <summary>Schusswaffe in der Hand für die Slot-Anzeige, null = keine.</summary>
    string WeaponInHand => null;
    /// <summary>Tragende Ausrüstung (Master v19 S19.3); null = keine Plätze im Fenster.</summary>
    Gear Gear => null;
}
