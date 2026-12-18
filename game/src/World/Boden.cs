using System;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Bodenarten (Plan Graben/Bodenphysik 18.12., Paket G1; Master v20 Kap. 04/04a, Wetter „Nasser Boden“): Humus, Lehm, Sand, Fels.
/// Tabelle Tragkraft/Haftung je Nässe (Daten, kalibrierbar), Schichtprofil nur BERECHNET aus der fertigen Welt (nie gespeichert,
/// ändert kein Gelände, alte Seeds bleiben bit-gleich). Noch nicht in Fahrzeug oder Graben eingehängt (G2/G3).
/// </summary>
public enum BodenArt : byte { Humus = 0, Lehm = 1, Sand = 2, Fels = 3 }

public static class Boden
{
    /// <summary>Tragkraft 0–1 (1 = trägt alles) und Haftung 0–1 je Art, trocken und nass; Graben-Härte (1 = leicht), Einsturzneigung (Stufe 3).</summary>
    public readonly record struct Werte(float TragTrocken, float TragNass, float GripTrocken, float GripNass, float Haerte, float Einsturz);

    // Plan Teil 2 A: Humus mittel→sehr niedrig, Lehm hoch→niedrig (schmierig), Sand mittel→mittel (trocken lose), Fels unabhängig.
    private static readonly Werte[] Tabelle =
    {
        new(0.55f, 0.15f, 0.90f, 0.50f, 1.00f, 0.5f),   // Humus
        new(0.80f, 0.25f, 0.75f, 0.30f, 0.70f, 0.2f),   // Lehm
        new(0.50f, 0.50f, 0.80f, 0.80f, 1.00f, 0.9f),   // Sand
        new(1.00f, 1.00f, 1.00f, 0.95f, 0.15f, 0.0f),   // Fels
    };

    // Ressource je Bodenart (Lord 18.12.: Bodenarten als Spielressourcen für Graben, Rezepte, Aufschütten). Item-IDs; „stein“ und „lehm“ gibt es
    // schon (Inventory.Defs), „erde“, „sand“ und „kies“ legt G2 an. Menge: Items je 1 m³ abgetragenem Volumen (Aufschütten verbraucht gleich viel, wie in 7 Days).
    private static readonly string[] ItemIds = { "erde", "lehm", "sand", "stein" };
    private static readonly float[] ItemJeKubikmeter = { 4f, 4f, 4f, 2f };
    public static string ItemId(BodenArt a) => ItemIds[(int)a];
    public static float ItemMenge(BodenArt a, float kubikmeter) => ItemJeKubikmeter[(int)a] * MathF.Max(0f, kubikmeter);
    /// <summary>Umkehr für Aufschütten: Bodenart des Items, sonst null (z. B. „kies“ später als eigene Art).</summary>
    public static BodenArt? ArtVonItem(string id) { for (int i = 0; i < ItemIds.Length; i++) if (ItemIds[i] == id) return (BodenArt)i; return null; }

    public static Werte Von(BodenArt a) => Tabelle[(int)a];
    public static float Tragkraft(BodenArt a, float naesse) { var w = Tabelle[(int)a]; return Mathf.Lerp(w.TragTrocken, w.TragNass, Math.Clamp(naesse, 0f, 1f)); }
    public static float Haftung(BodenArt a, float naesse) { var w = Tabelle[(int)a]; return Mathf.Lerp(w.GripTrocken, w.GripNass, Math.Clamp(naesse, 0f, 1f)); }

    /// <summary>
    /// Oberste Bodenart an einem Ort, rein aus Gelände (Hang) und Waldanteil: Steilhang Fels, mittlerer Hang Lehm, flacher Waldboden Humus,
    /// offenes Flachland Sand. Platzhalterregel v0, Kalibrierung gegen Biome/Wasser in G1b. Deterministisch, ohne Zufall.
    /// </summary>
    public static BodenArt An(WorldGen w, float x, float z)
    {
        float s = w.Slope(x, z);
        if (s > 0.60f) return BodenArt.Fels;
        if (s > 0.28f) return BodenArt.Lehm;
        return w.Forest(x, z) > 0.35f ? BodenArt.Humus : BodenArt.Sand;
    }
}
