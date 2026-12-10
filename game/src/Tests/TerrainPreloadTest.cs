using System.Diagnostics;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// LP-17 (Leistungsprüfer 9.12., Prüfregel R, Kapitel 10d/10e): Das Ladebild baut die ganze Sichtweite fertig auf.
/// Nach PreloadStep == true fehlt kein Abschnitt mehr, und die nächste Abtastung im Spiel lädt nichts mehr hoch.
/// </summary>
public static partial class TestRunner
{
    private static void TerrainPreload()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var farm = w.StartSettlement();
        var p = new Vector3(farm.Pos.X, w.Height(farm.Pos.X, farm.Pos.Y), farm.Pos.Y);
        var tm = new TerrainManager(); tm.Init(w, null, null, null);
        bool ok = true; string why = "";
        if (tm.UploadBudgetUs != 1000) { ok = false; why += $"Upload-Budget im Spiel {tm.UploadBudgetUs} µs statt 1000; "; }
        tm.MaxUploadsPerFrame = 16; tm.UploadBudgetUs = 12000;
        var sw = Stopwatch.StartNew();
        int steps = 0, calm = 0;
        while (sw.ElapsedMilliseconds < 60000 && calm < 3)
        {
            calm = tm.PreloadStep(p) ? calm + 1 : 0;
            steps++;
            System.Threading.Thread.Sleep(2);
        }
        if (calm < 3) { ok = false; why += $"nach {sw.ElapsedMilliseconds} ms nicht fertig (fehlend {tm.LastWanted}, Warteschlange {tm.PendingJobs}); "; }
        int chunks = tm.LoadedChunks;
        tm.MaxUploadsPerFrame = 3; tm.UploadBudgetUs = 1000;
        tm.PreloadStep(p);   // erste Abtastung im Spiel an derselben Stelle
        if (tm.LastWanted != 0 || tm.LastUploads != 0) { ok = false; why += $"im Spiel noch {tm.LastWanted} fehlende Abschnitte, {tm.LastUploads} Uploads; "; }
        if (chunks < 100) { ok = false; why += $"nur {chunks} Abschnitte; "; }
        tm.Free();
        Check("Gelände im Ladebild vorladen (LP-17, Regel R): Sichtweite fertig, danach keine Uploads im ersten Spielbild", ok,
            ok ? $"{chunks} Abschnitte in {sw.ElapsedMilliseconds} ms ({steps} Abtastungen), danach 0 fehlend, 0 Uploads" : why);
    }
}

public static partial class TestRunner
{
    private static void PhysicsCapRestore()
    {
        int a = Main.PhysicsStepsToRestore(8), b = Main.PhysicsStepsToRestore(1), c = Main.PhysicsStepsToRestore(1);
        bool ok = a == b && b == c && a >= 1;
        Check("Physik-Kappe nach dem Laden (LP-17, Code-QS P2): Doppelstart stellt den Ausgangswert wieder her, nicht 1", ok, $"1. Start {a}, Doppelstart {b}, dritter {c}");
    }
}

public static partial class TestRunner
{
    /// <summary>LP-17-Rest (Leistungsprüfer 10.12.): Bluttexturen hängen nach dem Vorwärmen fest im Abziehbild-Atlas.</summary>
    private static void VfxAtlasWarm()
    {
        var vfx = new LordSurvival.Vfx.VfxSystem(null, new LordSurvival.Vfx.VfxSettings());
        vfx.Build();
        int n0 = vfx.GetChildCount();
        int a = vfx.AnchorAtlas();
        int n1 = vfx.GetChildCount();
        int b = vfx.AnchorAtlas();   // zweiter Aufruf legt nichts mehr an
        int n2 = vfx.GetChildCount();
        var T = LordSurvival.Vfx.VfxTextures.BloodSplat.Length * 3 + LordSurvival.Vfx.VfxTextures.BloodDrip.Length * 3 + LordSurvival.Vfx.VfxTextures.BloodRun.Length * 3 + 6;
        int anchors = n1 - n0;
        bool ok = a >= T && a == b && n2 == n1 && anchors == (a + 2) / 3;
        vfx.Free();
        Check("Effekte im Ladebild vorwärmen (LP-17-Rest, Regel R): alle Bluttexturen dauerhaft im Abziehbild-Atlas", ok,
            $"{a} Texturen an {anchors} unsichtbaren Ankern (mindestens {T}), zweiter Aufruf +{n2 - n1} Knoten");
    }
}
