using Godot;
using System.Collections.Generic;
using LordSurvival.Env;

namespace LordSurvival.Render;

/// LP-20 (TA 10.12., Master v18 Kap. 12 Optik/T3): Möbelmodelle erst in Hausnähe laden.
/// Vorher lud PoiBlocks jedes Möbel-glb beim Bau der Stadt; die Texturen lagen damit für alle Häuser im VRAM,
/// obwohl das Innenleben ab 40 m ohnehin unsichtbar ist (VisibilityRangeEnd). Jetzt legt PoiBlocks nur einen Anker
/// je Möbel an (Ort, Drehung, Datei); dieser Nachlader lädt ein Haus, sobald die Kamera näher als LadenAb kommt
/// (Hintergrund-Thread, ResourceLoader.LoadThreadedRequest), und gibt es jenseits von EntladenAb wieder frei.
/// Szenen werden je Datei gezählt: fällt die Zahl auf 0, verliert der Cache die letzte Referenz → Godot gibt
/// Netz und Texturen frei. Abstände mit Spanne, damit an der Grenze nichts flackert; 4 Prüfungen je Sekunde.
/// Schalter: LS_AUS=moebelnachladen → alles sofort laden (Vergleichsmessung Liste P).
public partial class MoebelNachlader : Node
{
    public const float LadenAb = 55f, EntladenAb = 75f;   // Innenleben sichtbar bis 40 m → 15 m Vorlauf für den Ladethread

    sealed class Haus
    {
        public Node3D Wurzel;
        public Vector3 Mitte;
        public readonly List<(string Datei, Transform3D T)> Teile = new();
        public readonly List<Node3D> Knoten = new();
        public bool Geladen, Wartet;
    }

    static MoebelNachlader _ich;
    static readonly Dictionary<Node3D, Haus> _haeuser = new();
    static readonly Dictionary<string, PackedScene> _cache = new();
    static readonly Dictionary<string, int> _zahl = new();
    static readonly HashSet<string> _angefragt = new();
    double _takt;

    static string Pfad(string datei) => $"res://assets/moebel_muster/{datei}.glb";

    /// Von PoiBlocks statt Instantiate aufgerufen. wurzel = Hauswurzel (st.Root), Möbel hängen später darunter.
    public static void Anmelden(Node3D wurzel, string datei, Transform3D t)
    {
        if (EnvController.Aus("moebelnachladen")) { wurzel.AddChild(Erzeuge(datei, t, GD.Load<PackedScene>(Pfad(datei)))); return; }
        if (!_haeuser.TryGetValue(wurzel, out var h))
        {
            h = new Haus { Wurzel = wurzel };
            _haeuser[wurzel] = h;
        }
        h.Teile.Add((datei, t));
        // Mitte = Schwerpunkt der Teile (Hauswurzel liegt bei 0, Positionen sind Weltkoordinaten der Wurzel)
        h.Mitte += (t.Origin - h.Mitte) / h.Teile.Count;
        if (_ich == null && wurzel.IsInsideTree()) Starte(wurzel.GetTree());
        else if (_ich == null) wurzel.TreeEntered += () => { if (_ich == null) Starte(wurzel.GetTree()); };
    }

    static void Starte(SceneTree baum)
    {
        _ich = new MoebelNachlader { Name = "MoebelNachlader" };
        baum.Root.CallDeferred(Node.MethodName.AddChild, _ich);
    }

    static void Abmelden(Node3D wurzel)
    {
        if (!_haeuser.TryGetValue(wurzel, out var h)) return;
        Entlade(h);
        _haeuser.Remove(wurzel);
    }

    static Node3D Erzeuge(string datei, Transform3D t, PackedScene ps)
    {
        var mod = ps.Instantiate<Node3D>();
        mod.Transform = t; mod.Name = datei;
        foreach (var g in mod.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)g).VisibilityRangeEnd = 40f;   // Innenleben ab 40 m aus (Liste P)
        return mod;
    }

    public override void _ExitTree() { if (_ich == this) _ich = null; }

    public override void _Process(double delta)
    {
        _takt += delta;
        if (_takt < 0.25) return;
        _takt = 0;
        var cam = GetViewport()?.GetCamera3D();
        if (cam != null) Takt(cam.GlobalPosition);
    }

    /// Ein Prüfschritt für die Kamera an kamera (Weltkoordinaten). blockierend nur für Tests (wartet auf den Ladethread).
    public static void Takt(Vector3 kamera, bool blockierend = false)
    {
        List<Node3D> weg = null;
        foreach (var (w, h) in _haeuser)
        {
            // Hauswurzel freigegeben (Chunk entladen) → Eintrag weg. Kein TreeExiting: Vorschau/Spiel hängen Wurzeln auch nur um.
            if (!GodotObject.IsInstanceValid(w)) { (weg ??= new()).Add(w); continue; }
            var m = w.IsInsideTree() ? w.ToGlobal(h.Mitte) : w.Transform * h.Mitte;
            float d = (m - kamera).Length();
            if (!h.Geladen && d < LadenAb) Lade(h, blockierend);
            else if (h.Geladen && d > EntladenAb) Entlade(h);
            else if (!h.Geladen && h.Wartet && d > EntladenAb) Verwerfe(h);   // Abbruch mitten im Laden: Cache-Einträge ohne Nutzer nicht stehen lassen
        }
        if (weg != null) foreach (var w in weg) { var h = _haeuser[w]; h.Knoten.Clear(); Entlade(h); _haeuser.Remove(w); }
    }

    static void Lade(Haus h, bool blockierend)
    {
        bool fertig = true;
        foreach (var (datei, _) in h.Teile)
        {
            if (_cache.ContainsKey(datei)) continue;
            string p = Pfad(datei);
            if (_angefragt.Add(datei)) ResourceLoader.LoadThreadedRequest(p);
            var s = blockierend ? ResourceLoader.ThreadLoadStatus.Loaded : ResourceLoader.LoadThreadedGetStatus(p);
            if (s == ResourceLoader.ThreadLoadStatus.Loaded) { _cache[datei] = (PackedScene)ResourceLoader.LoadThreadedGet(p); _angefragt.Remove(datei); }
            else if (s == ResourceLoader.ThreadLoadStatus.InProgress) fertig = false;
            else { _angefragt.Remove(datei); GD.PushWarning($"MoebelNachlader: {p} nicht ladbar ({s})"); }
        }
        h.Wartet = !fertig;
        if (!fertig) return;   // nächster Takt prüft wieder
        foreach (var (datei, t) in h.Teile)
        {
            if (!_cache.TryGetValue(datei, out var ps)) continue;
            var n = Erzeuge(datei, t, ps);
            h.Wurzel.AddChild(n); h.Knoten.Add(n);
            _zahl[datei] = _zahl.GetValueOrDefault(datei) + 1;
        }
        h.Geladen = true; h.Wartet = false;
    }

    /// Haus verlässt die Reichweite, bevor es fertig geladen war: Szenen, die kein geladenes Haus nutzt, aus dem Cache nehmen.
    static void Verwerfe(Haus h)
    {
        foreach (var (datei, _) in h.Teile)
        {
            if (_zahl.GetValueOrDefault(datei) <= 0) { _cache.Remove(datei); _angefragt.Remove(datei); }
        }
        h.Wartet = false;
    }

    static void Entlade(Haus h)
    {
        if (!h.Geladen) return;
        foreach (var n in h.Knoten) if (GodotObject.IsInstanceValid(n)) n.QueueFree();
        h.Knoten.Clear();
        foreach (var (datei, _) in h.Teile)
            if (_zahl.TryGetValue(datei, out int z) && (_zahl[datei] = z - 1) <= 0) { _zahl.Remove(datei); _cache.Remove(datei); }
        h.Geladen = false;
    }

    // Für Tests/Messung
    public static int Angemeldet(Node3D wurzel) => _haeuser.TryGetValue(wurzel, out var h) ? h.Teile.Count : 0;
    public static void Vergessen(Node3D wurzel) => Abmelden(wurzel);
    public static int HaeuserGeladen { get { int n = 0; foreach (var h in _haeuser.Values) if (h.Geladen) n++; return n; } }
    public static int SzenenImCache => _cache.Count;
    public static void TestCacheFuellen(string datei, PackedScene ps) => _cache[datei] = ps;
    public static void TestWartet(Node3D wurzel, bool w) { if (_haeuser.TryGetValue(wurzel, out var h)) h.Wartet = w; }
}
