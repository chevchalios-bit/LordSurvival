using System;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Actors;

/// <summary>
/// Großbauten (Polizeiwache, Feuerwache, Schule; POI-Bauer 3, 8.12.): Wege über das Laufraster je Geschoss statt Haus-Rechteck und Trennwänden.
/// Geweckte Figuren folgen dem Abstandsfeld zum Spieler (über Treppen Geschoss für Geschoss) oder zum nächsten Ausgang.
/// Leitern kommen später; bis dahin sind Leiterschächte keine Kanten.
/// </summary>
public sealed partial class ZombieSim
{
    private BlockNav[] _navPlayer = Array.Empty<BlockNav>(), _navExit = Array.Empty<BlockNav>();
    private readonly short[] _link = InitLinks();   // Treppe im Großbau (Index in Gross.Links), -1 = keine
    private static short[] InitLinks() { var a = new short[Capacity]; Array.Fill(a, (short)-1); return a; }
    public int GrossStairUses;                      // Messung/Test: begonnene Treppengänge in Großbauten

    private static bool IsGross(Building b) => b.Gross is { Walk: not null };

    /// <summary>Felder je Großbau einmal anlegen (beim ersten Gebrauch; danach ohne Belegung).</summary>
    private void EnsureNav(int h)
    {
        if (h >= _navPlayer.Length)
        {
            int n = Math.Max(h + 1, _w.Houses.Count);
            Array.Resize(ref _navPlayer, n); Array.Resize(ref _navExit, n);
        }
        if (_navPlayer[h] != null) return;
        var b = _w.Houses[h]; var g = b.Gross;
        int s = g.StoreyY.Length;
        _navPlayer[h] = MakeNav(g, s); _navExit[h] = MakeNav(g, s);
        var ex = _navExit[h];
        ex.Begin();
        foreach (var o in b.Openings) ex.AddSource(ex.Cell(o.Inside.X, o.Inside.Y, 0));
        // Ausgang im Raster: Durchgangszellen in der Außenwand des Erdgeschosses
        foreach (var o in b.Openings) ex.AddSource(ex.Cell(o.Pos.X, o.Pos.Y, 0));
        ex.Flood();
    }

    private static BlockNav MakeNav(GrossbauDaten g, int storeys)
    {
        var nav = new BlockNav(g.X0, g.Z0, g.W, g.D, storeys, g.Walk, Math.Max(4, g.Links.Count));
        for (int k = 0; k < g.Links.Count; k++)
        {
            var l = g.Links[k];
            float len = l.Foot.DistanceTo(l.Exit), rise = l.Lower + 1 < storeys ? g.StoreyY[l.Lower + 1] - g.StoreyY[l.Lower] : 3f;
            nav.AddLink(l.Foot, l.Exit, l.Lower, (int)MathF.Ceiling(MathF.Sqrt(len * len + rise * rise)), l.Ladder, k);
        }
        return nav;
    }

    /// <summary>Geschoss des Spielers im Großbau (Füße auf Fußbodenhöhe, ±1 m).</summary>
    private static int StoreyAt(GrossbauDaten g, float y)
    {
        int s = 0;
        for (int k = 1; k < g.StoreyY.Length; k++) if (y > g.StoreyY[k] - 1f) s = k;
        return s;
    }

    /// <summary>
    /// Weg im Großbau. want = Haus, in das die Figur will (−1 = hinaus). true = die Figur steht auf einer Treppe (Lage und Höhe gesetzt),
    /// sonst ist (gx, gz) das nächste Zwischenziel; speed = 0, wenn sie steht (Ausgang schlagen/klettern).
    /// </summary>
    private bool GrossGoal(int i, int want, PlayerSense p, ref float speed, float dt, ref float gx, ref float gz)
    {
        int h = House[i]; var b = _w.Houses[h]; var g = b.Gross;
        EnsureNav(h);
        if (_link[i] >= 0) return GrossStair(i, g, speed, dt);
        BlockNav nav;
        if (want == h)
        {
            if (!(State[i] == ZState.Chase && p.Valid && p.House == h)) return false;   // drinnen umherziehen: direkt, Raster hält an den Wänden
            nav = _navPlayer[h];
            nav.Build(p.Pos.X, p.Pos.Z, StoreyAt(g, p.Pos.Y));
        }
        else
        {
            nav = _navExit[h];
            // im Erdgeschoss an der Öffnung: der bestehende Weg durch Tür oder Fenster
            if (Storey[i] == 0 && nav.Dist(nav.Cell(X[i], Z[i], 0)) <= 1)
            {
                if (!RouteHouse(i, want, ref gx, ref gz, dt)) speed = 0;
                return false;
            }
        }
        if (!nav.Step(X[i], Z[i], Storey[i], out float sx, out float sz, out int link))
        {
            if (want != h && Storey[i] == 0 && !RouteHouse(i, want, ref gx, ref gz, dt)) speed = 0;   // kein Feld: alter Weg
            else if (want == h) { gx = X[i]; gz = Z[i]; }
            return false;
        }
        if (link >= 0)
        {
            int k = nav.LinkTag(link);
            var l = g.Links[k];
            bool up = Storey[i] == l.Lower;
            var start = up ? l.Foot : l.Exit;
            if (new Vector2(X[i], Z[i]).DistanceTo(start) > 0.3f) { gx = start.X; gz = start.Y; return false; }
            _link[i] = (short)k; _stairT[i] = up ? 0f : 1f; _stairUp[i] = (byte)(up ? 1 : 0); GrossStairUses++;
            return GrossStair(i, g, speed, dt);
        }
        gx = sx; gz = sz;
        return false;
    }

    private readonly byte[] _stairUp = new byte[Capacity];

    /// <summary>Treppengang im Großbau: Antritt → Austritt (oder umgekehrt), Höhe zwischen den Fußböden.</summary>
    private bool GrossStair(int i, GrossbauDaten g, float speed, float dt)
    {
        var l = g.Links[_link[i]];
        int lo = l.Lower, hi = Math.Min(lo + 1, g.StoreyY.Length - 1);
        float len = l.Foot.DistanceTo(l.Exit), rise = g.StoreyY[hi] - g.StoreyY[lo], path = MathF.Max(1f, MathF.Sqrt(len * len + rise * rise));
        float stepT = MathF.Max(speed, 0.6f) * 0.6f * dt / path;
        bool up = _stairUp[i] == 1;
        float t = up ? MathF.Min(1f, _stairT[i] + stepT) : MathF.Max(0f, _stairT[i] - stepT);
        var pos = l.Foot.Lerp(l.Exit, t);
        X[i] = pos.X; Z[i] = pos.Y; Y[i] = g.StoreyY[lo] + rise * t;
        var dir = (l.Exit - l.Foot) * (up ? 1 : -1);
        if (dir.LengthSquared() > 1e-4f) Heading[i] = LerpAngle(Heading[i], MathF.Atan2(dir.X, dir.Y), MathF.Min(1f, dt * 6f));
        _stairT[i] = t;
        Moving[i] = MathF.Max(speed, 0.6f); Anim[i] += dt * (0.5f + Moving[i] * 2.4f);
        if (up && t >= 1f) { Storey[i] = (byte)hi; _link[i] = -1; _stairT[i] = -1; }
        else if (!up && t <= 0f) { Storey[i] = (byte)lo; _link[i] = -1; _stairT[i] = -1; }
        return true;
    }

    /// <summary>Im Haus halten: Großbau über das Laufraster des Geschosses, sonst Haus-Rechteck, Trennwände, Treppe.</summary>
    private void KeepInHouse(int i)
    {
        var hb = _w.Houses[House[i]];
        if (IsGross(hb))
        {
            if (_link[i] >= 0) return;
            EnsureNav(House[i]);
            int s = Math.Min(Storey[i], hb.Gross.StoreyY.Length - 1);
            _navPlayer[House[i]].Clamp(ref X[i], ref Z[i], s);
            Y[i] = hb.Gross.StoreyY[s];
            return;
        }
        ClampInHouse(hb, ref X[i], ref Z[i]);
        if (hb.Stair != null) AvoidStair(hb, Storey[i], ref X[i], ref Z[i]);
        Y[i] = hb.GroundY + Storey[i] * Building.StoreyH;
    }
}
