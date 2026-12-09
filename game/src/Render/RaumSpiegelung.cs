using System.Collections.Generic;
using Godot;
using LordSurvival.Env;

namespace LordSurvival.Render;

/// <summary>
/// Spiegelung im Innenraum für Metall, Spiegel und Glanz (Armaturen, Wannenfüße, Goldrahmen, Töpfe). Innen schaltet
/// EnvController die Himmelsspiegelung ab (sonst leuchtet Metall im dunklen Raum mit Himmelslicht), ohne Probe wird Metall
/// schwarz. Eine ReflectionProbe je Raum mit Metall: Kasten = Innenmaß + 0,2 m je Seite, Box-Projektion, Aufnahme EINMAL
/// (UpdateMode Once), ohne Schatten. Eine Interior-Probe ersetzt das Ambient im Raum, deshalb Ambient = Spiel-Ambient
/// (zentral aus EnvController.Tick über <see cref="Abgleich"/>, kein _Process je Probe; Code-QS 9.12. P2).
/// Ruckler-Schutz: neue Proben starten unsichtbar und werden gestaffelt eingeschaltet, höchstens eine Aufnahme je Bild
/// (<see cref="Takt"/>). Grafikoption T8: <see cref="Erlaubt"/> bzw. LS_AUS=raumspiegel. Messschalter für den
/// Leistungsprüfer: LS_MESS_RAUMSPIEGEL=N legt alle 5 s N Proben vor die Kamera.
/// </summary>
public partial class RaumSpiegelung : ReflectionProbe
{
    public static bool Erlaubt = !EnvController.Aus("raumspiegel");
    public static readonly int MessN = int.TryParse(System.Environment.GetEnvironmentVariable("LS_MESS_RAUMSPIEGEL"), out var n) ? n : 0;

    private static readonly List<RaumSpiegelung> _alle = new();
    private static readonly Queue<RaumSpiegelung> _warte = new();
    private static double _messT;
    private static readonly List<RaumSpiegelung> _mess = new();

    public bool Eingeschaltet { get; private set; }

    /// <summary>Legt die Probe für einen Raum an (Mitte und lichtes Innenmaß in Metern, im Raum des Elternknotens).</summary>
    public static RaumSpiegelung Setze(Node3D eltern, Vector3 mitte, Vector3 innenmass)
    {
        var p = new RaumSpiegelung { Name = "RaumSpiegelung", Position = mitte, Size = innenmass + new Vector3(0.4f, 0.4f, 0.4f) };
        eltern.AddChild(p);
        return p;
    }

    public RaumSpiegelung()
    {
        Interior = true; BoxProjection = true; UpdateMode = UpdateModeEnum.Once; EnableShadows = false;
        Intensity = 1f; MaxDistance = 0f;
        BlendDistance = 0.05f;   // ein größerer Rand würde Wandspiegel und Hähne an der Wand ausblenden
        AmbientMode = AmbientModeEnum.Color;
        AmbientColor = EnvController.AmbientFarbeJetzt; AmbientColorEnergy = EnvController.AmbientJetzt;
        Visible = false;         // erst Takt() schaltet ein (gestaffelte Aufnahme)
    }

    public override void _EnterTree()
    {
        _alle.Add(this);
        if (Erlaubt && !Eingeschaltet) _warte.Enqueue(this);
    }

    public override void _ExitTree() => _alle.Remove(this);

    /// <summary>Je Bild aus EnvController.Tick: höchstens eine wartende Probe einschalten (= eine Aufnahme je Bild).</summary>
    public static void Takt(double dt, Vector3 kamera, Node wurzel)
    {
        while (_warte.Count > 0)
        {
            var p = _warte.Dequeue();
            if (!GodotObject.IsInstanceValid(p) || !p.IsInsideTree() || p.Eingeschaltet) continue;
            p.Eingeschaltet = true; p.Visible = Erlaubt;
            break;
        }
        if (MessN > 0 && wurzel != null) Messlauf(dt, kamera, wurzel);
    }

    /// <summary>Ambient aller Proben zentral nachführen (EnvController, nach der Ambient-Berechnung).</summary>
    public static void Abgleich(Color farbe, float energie)
    {
        foreach (var p in _alle) { p.AmbientColor = farbe; p.AmbientColorEnergy = energie; }
    }

    /// <summary>Grafikoption umschalten (T8).</summary>
    public static void SetzeErlaubt(bool an)
    {
        Erlaubt = an;
        foreach (var p in _alle) p.Visible = an && p.Eingeschaltet;
    }

    private static void Messlauf(double dt, Vector3 kamera, Node wurzel)
    {
        _messT -= dt;
        if (_messT > 0) return;
        _messT = 5.0;
        foreach (var p in _mess) if (GodotObject.IsInstanceValid(p)) p.QueueFree();
        _mess.Clear();
        if (wurzel is not Node3D w3) return;
        for (int i = 0; i < MessN; i++)
            _mess.Add(Setze(w3, kamera + new Vector3((i % 4 - 1.5f) * 5f, 0f, -6f - i / 4 * 5f), new Vector3(4f, 2.6f, 4f)));
    }
}
