using System;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>Probe (Lord 17.12. „Hände zittern, nicht wirklich am Griff“): misst am Ende jedes Bildes (nach Kamera und Armen)
/// den Abstand beider Fäuste zum gezeichneten Griff. Läuft zuletzt (hohe Verarbeitungspriorität).</summary>
public partial class FahrHandMesser : Node
{
    public RiderArms Arme;
    public Vehicle Fahrzeug;
    public float Max, Summe;
    public int Bilder;

    public override void _Ready() => ProcessPriority = 100000;

    public override void _Process(double delta)
    {
        if (Arme == null || Fahrzeug == null || !IsInstanceValid(Fahrzeug) || Fahrzeug.GripL == null) return;
        var k = Fahrzeug.BildKorrektur;
        float e = MathF.Max(Arme.FaustWelt(true).DistanceTo(k * Fahrzeug.GripR.GlobalPosition), Arme.FaustWelt(false).DistanceTo(k * Fahrzeug.GripL.GlobalPosition));
        Max = MathF.Max(Max, e); Summe += e; Bilder++;
    }
}
