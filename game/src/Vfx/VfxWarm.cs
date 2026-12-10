using System.Collections.Generic;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Vorwärmen im Ladebild (Leistungsprüfer 10.12., LP-17-Rest, Prüfregel R): Der erste erledigte Zombie kostete am PC
/// 24,4 ms Hauptfaden (VFX 0,005 → 0,68 ms, +15 Draw Calls, warmer Shader-Cache). Das erste Auftauchen der Treffer-, Blut-
/// und Todeseffekte legt Pipelines und Abziehbild-Atlas erst dann an. Darum:
/// 1. Jede Bluttextur (Spritzer, Lachen, Zungen, Läufe, Tropfen, angetrocknete Glanzkarten) hängt dauerhaft an einem
///    unsichtbaren Abziehbild. So steht sie von Anfang an im Abziehbild-Atlas, und der Atlas wird beim ersten Treffer nicht neu gepackt.
/// 2. Je eine Fleisch-, Bruch- und Einschlag-Wolke wird einmal vor der Kamera gezündet (Teilchen-Pipelines).
/// </summary>
public partial class VfxSystem
{
    private readonly List<Decal> _atlasAnchors = new();
    /// <summary>Anzahl der Texturen, die über Anker im Atlas gehalten werden (Rauchtest/Test).</summary>
    public int AtlasAnchored { get; private set; }

    /// <summary>Im Ladebild einmal aufrufen. at = Punkt einige Meter vor der Kamera, dir = Blickrichtung.</summary>
    public void WarmUp(Vector3 at, Vector3 dir)
    {
        Build();
        AnchorAtlas();
        if (Cfg.Gore > 0) Fire(at, -dir, VfxCatalog.Flesh(1f, Cfg.BloodScale));
        Fire(at + Vector3.Right * 0.5f, Vector3.Up, VfxCatalog.Break(Surface.Concrete));
        Fire(at + Vector3.Left * 0.5f, -dir, VfxCatalog.Impact(Surface.Wood, 1f));
    }

    /// <summary>Nach dem Vorwärmen (einige Ladebild-Bilder später): die Probewolken sofort löschen, damit im Spiel nichts zu sehen ist.</summary>
    public void WarmClear()
    {
        if (_bursts == null) return;
        foreach (var b in _bursts)
            foreach (var ch in b.GetChildren())
                if (ch is GpuParticles3D gp && gp.Emitting) { gp.Restart(); gp.Emitting = false; }
    }

    /// <summary>Alle Bluttexturen dauerhaft an unsichtbare Abziehbilder hängen (je Anker drei Texturen).</summary>
    public int AnchorAtlas()
    {
        if (_atlasAnchors.Count > 0) return AtlasAnchored;
        VfxTextures.Init();
        var all = new List<Texture2D>();
        void Add(Texture2D t) { if (t != null && !all.Contains(t)) all.Add(t); }
        void AddAll(Texture2D[] a) { if (a != null) foreach (var t in a) Add(t); }
        AddAll(VfxTextures.BloodSplat); AddAll(VfxTextures.BloodSplatNormal); AddAll(VfxTextures.BloodSplatOrm);
        AddAll(VfxTextures.BloodDrip); AddAll(VfxTextures.BloodDripNormal); AddAll(VfxTextures.BloodDripOrm);
        AddAll(VfxTextures.BloodRun); AddAll(VfxTextures.BloodRunNormal); AddAll(VfxTextures.BloodRunOrm);
        Add(VfxTextures.BloodPool); Add(VfxTextures.BloodPoolNormal); Add(VfxTextures.BloodPoolOrm);
        Add(VfxTextures.BloodTongue); Add(VfxTextures.BloodTongueNormal); Add(VfxTextures.BloodTongueOrm);
        foreach (var t in VfxTextures.DryOrm.Values) Add(t);
        for (int i = 0; i < all.Count; i += 3)
        {
            var d = new Decal { Visible = false, Size = new Vector3(0.01f, 0.01f, 0.01f), CullMask = 0, TopLevel = true, Name = "AtlasAnker" + (i / 3) };
            d.TextureAlbedo = all[i];
            if (i + 1 < all.Count) d.TextureNormal = all[i + 1];
            if (i + 2 < all.Count) d.TextureOrm = all[i + 2];
            AddChild(d);
            _atlasAnchors.Add(d);
        }
        return AtlasAnchored = all.Count;
    }
}
