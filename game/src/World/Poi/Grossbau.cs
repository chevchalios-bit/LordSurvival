using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Baukasten für Großbauten aus Katalogblöcken (POI-Bauer 3, Lord 8.12.: alles deutlich größer als ein normales Haus; Master v18 01d, 04d, 04f, 09).
/// Eine Art beschreibt ihr Gebäude in lokalen Zellen (<see cref="Bau"/>): i entlang der Front, j von der Front nach hinten, Geschoss s.
/// Flügel sind Rechtecke mit eigener Geschosszahl (gegliederter Baukörper, Rücksprünge), dazu Innenwände, Öffnungen aus ganzen Blöcken
/// (MASSSTAB 3.2), Treppenhäuser, Räume mit Einrichtung und Kisten. <see cref="Realize"/> setzt daraus die Blöcke: Fundament, Sockel bündig,
/// Außen- und Innenwände mit Ecken, T-Stößen und Kreuzungen nach Nachbarschaft, Geschossdecken, Flachdach mit Attika, Treppen, Fenster mit Glas,
/// Zustände über alle Geschosse und zum Schluss die Statik wie bei Spielerbauten (<see cref="PoiBlocks.Settle"/>).
/// Raster wie docs/POI.md: Wände auf Zellmitten, Geschoss 3 Zellen, Geschossdecke als Platte oben in der dritten Zelle (Fußboden darüber bündig auf Geschosshöhe).
/// </summary>
public static class Grossbau
{
    /// <summary>Geschosshöhe in Blöcken (BAUANLEITUNG §11, Lord 9.12. S13): 3 Blöcke lichte Höhe + 1 Block Decke, wie das Musterhaus.</summary>
    public const int G = 4;

    /// <summary>Anmeldung (Poi/Arten.cs): je Art ein Entwurf über diesen Baukasten, Planung im Generator (Höhe) und Öffnungen (Haupteingang).</summary>
    /// <summary>Zufallsstrom des Entwurfs allein aus dem Bauplatz: Planung im Generator (Daten für die Gegner-KI) und Bau sehen denselben Grundriss.</summary>
    public static Rng EntwurfRng(Building b, ulong art) => new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), art));

    internal static void Police(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Polizeiwache.Entwurf(b, p, EntwurfRng(b, 0x9011)), r);
    internal static void PolicePlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Polizeiwache.Grundform(b).geschosse;
        b.Gross = Daten(b, Polizeiwache.Entwurf(b, NewPlan(b), EntwurfRng(b, 0x9011)));
    }
    internal static void PoliceOpenings(Building b, Rng r) => Polizeiwache.Oeffnungen(b);
    internal static void FireStation(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Feuerwache.Entwurf(b, p, EntwurfRng(b, 0xF1E)), r);
    internal static void FireStationPlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Feuerwache.Hoehe;
        b.Gross = Daten(b, Feuerwache.Entwurf(b, NewPlan(b), EntwurfRng(b, 0xF1E)));
    }
    internal static void FireStationOpenings(Building b, Rng r) => Feuerwache.Oeffnungen(b);
    internal static void School(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Schule.Entwurf(b, p, EntwurfRng(b, 0x5C4)), r);
    internal static void SchoolPlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Schule.Grundform(b).geschosse;
        b.Gross = Daten(b, Schule.Entwurf(b, NewPlan(b), EntwurfRng(b, 0x5C4)));
    }

    /// <summary>Daten für Schläfer und Wege (Gegner-KI 8.12.): Fußbodenhöhe je Geschoss, Räume (begehbares Innenmaß), Treppenläufe und Leiterschächte.</summary>
    public static GrossbauDaten Daten(Building b, Bau bau)
    {
        b.ZombieArt = bau.ZombieArt;
        var p = NewPlan(b);
        var L = new Lage(p, b.DoorSide);
        var d = new GrossbauDaten { StoreyY = Enumerable.Range(0, bau.Geschosse).Select(s => (float)(p.Yg + G * s)).ToArray() };
        foreach (var raum in bau.Raeume)
        {
            if (raum.Art is "Treppe" or "Turm") continue;
            var a = L.Zelle(raum.I0, raum.J0); var e = L.Zelle(raum.I1, raum.J1);
            int x0 = Math.Min(a.x, e.x), x1 = Math.Max(a.x, e.x), z0 = Math.Min(a.z, e.z), z1 = Math.Max(a.z, e.z);
            d.Rooms.Add(new SleepRoom { Rect = new Rect2(x0 - 0.375f, z0 - 0.375f, x1 - x0 + 1.75f, z1 - z0 + 1.75f), Storey = (byte)raum.S, Art = Kind(raum.Art), Name = raum.Art, Endraum = raum.End });
        }
        foreach (var t in bau.Treppen)
        {
            var dv = L.Richtung(t.Di, t.Dj); var de = L.Richtung(t.Ei, t.Ej);
            var a0 = L.Zelle(t.I, t.J);
            Vector2 At(int col, int v) => new(a0.x + de.x * col + dv.x * v + 0.5f, a0.z + de.z * col + dv.z * v + 0.5f);
            for (int s = t.S0; s < t.S1; s++)
            {
                int k = s - t.S0, col = k % 2 == 0 ? 0 : 2;
                var c0 = At(0, 0); var c1 = At(2, 4);
                var rect = new Rect2(MathF.Min(c0.X, c1.X) - 0.5f, MathF.Min(c0.Y, c1.Y) - 0.5f, MathF.Abs(c1.X - c0.X) + 1, MathF.Abs(c1.Y - c0.Y) + 1);
                d.Links.Add(new StoreyLink { Foot = At(col, k % 2 == 0 ? 0 : 4), Exit = At(col, k % 2 == 0 ? 4 : 0), Rect = rect, Lower = (byte)s, Ladder = false });
            }
        }
        foreach (var (i, j, s0, s1) in bau.Schaechte)
        {
            var q = L.Zelle(i, j);
            for (int s = s0; s < s1; s++)
                d.Links.Add(new StoreyLink { Foot = new Vector2(q.x + 0.5f, q.z + 0.5f), Exit = new Vector2(q.x + 0.5f, q.z + 0.5f), Rect = new Rect2(q.x, q.z, 1, 1), Lower = (byte)s, Ladder = true });
        }
        Laufraster(d, new Ctx { B = b, P = p, Bau = bau, L = L, S = bau.Geschosse });
        return d;
    }

    /// <summary>Laufraster je Geschoss (Gegner-KI 8.12.): Zellen des Grundrisses als Byte, ohne Welt aus dem Entwurf (Grundfläche, Wände,
    /// Öffnungen, Luftraum, Treppen, Schächte). Gilt für den Bauplan (gut erhalten); Löcher der Zustände zeigt die Statik der Blöcke selbst.</summary>
    private static void Laufraster(GrossbauDaten d, Ctx c)
    {
        Grundflaeche(c);
        var all = c.Fp.SelectMany(f => f).ToList();
        if (all.Count == 0) return;
        d.X0 = all.Min(k => k.x); d.Z0 = all.Min(k => k.z);
        d.W = all.Max(k => k.x) - d.X0 + 1; d.D = all.Max(k => k.z) - d.Z0 + 1;
        d.Walk = new byte[c.S * d.W * d.D];
        int Ix(int x, int z, int s) => s * d.W * d.D + (z - d.Z0) * d.W + (x - d.X0);
        for (int s = 0; s < c.S; s++)
            foreach (var (x, z) in c.Fp[s])
            {
                bool wand = c.Aussen[s].Contains((x, z)) || c.Innen[s].Contains((x, z));
                byte v = 1;
                if (wand)
                {
                    bool offen = c.Ops.TryGetValue((x, z, s), out var o) && o is Op.Tuer or Op.Doppeltuer or Op.Durchgang or Op.Gittertuer or Op.Tor;
                    v = offen ? GrossbauDaten.Durchgang : GrossbauDaten.Fest;
                    if (offen && o is not Op.Durchgang) d.Doors.Add((x, z, s));
                }
                else if (c.Luft.Contains((x, z, s))) v = GrossbauDaten.KeinBoden;
                else if (s == 0 && c.Bau.Bodenloch.Contains(LokalVon(c, x, z))) v = GrossbauDaten.KeinBoden;
                d.Walk[Ix(x, z, s)] = v;
            }
        void Set(int x, int z, int s, byte v, bool ueberWand)
        {
            if (s < 0 || s >= c.S || !c.Fp[s].Contains((x, z))) return;
            if (!ueberWand && d.Walk[Ix(x, z, s)] is GrossbauDaten.Fest or GrossbauDaten.Durchgang) return;
            d.Walk[Ix(x, z, s)] = v;
        }
        foreach (var t in c.Bau.Treppen)
        {
            var dv = c.L.Richtung(t.Di, t.Dj); var de = c.L.Richtung(t.Ei, t.Ej);
            var a0 = c.L.Zelle(t.I, t.J);
            (int x, int z) At(int col, int v) => (a0.x + de.x * col + dv.x * v, a0.z + de.z * col + dv.z * v);
            for (int s = t.S0; s < t.S1; s++)
            {
                int k = s - t.S0, col = k % 2 == 0 ? 0 : 2;
                foreach (int v in new[] { 0, 4 }) foreach (int cc in new[] { 0, 1, 2 }) { var q = At(cc, v); Set(q.x, q.z, s, GrossbauDaten.Treppe, false); Set(q.x, q.z, s + 1, GrossbauDaten.Treppe, false); }
            }
            for (int s = t.S0; s < t.S1; s++)
            {
                int k = s - t.S0, col = k % 2 == 0 ? 0 : 2;
                for (int v = 1; v <= 3; v++) { var q = At(col, v); Set(q.x, q.z, s, GrossbauDaten.Treppe, true); }
                // über dem Lauf fehlt im Geschoss darüber der Boden (Treppenloch), außer dort läuft schon der nächste Lauf
                for (int v = 1; v <= 3; v++) { var q = At(col, v); if (s + 1 < c.S && d.Walk[Ix(q.x, q.z, s + 1)] != GrossbauDaten.Treppe) Set(q.x, q.z, s + 1, GrossbauDaten.KeinBoden, true); }
            }
        }
        foreach (var (i, j, s0, s1) in c.Bau.Schaechte)
        {
            var q = c.L.Zelle(i, j);
            for (int s = s0; s <= s1; s++) Set(q.x, q.z, s, GrossbauDaten.Treppe, true);
        }
    }

    private static (int i, int j) LokalVon(Ctx c, int x, int z)
    {
        foreach (var k in c.Bau.Bodenloch) if (c.L.Zelle(k.i, k.j) == (x, z)) return k;
        return (-999, -999);
    }

    private static RoomKind Kind(string art) => art switch
    {
        "Kueche" => RoomKind.Kueche,
        "Schlafsaal" or "Zelle" or "Krankenzimmer" => RoomKind.Schlafen,
        "Lager" or "Archiv" or "Waffen" => RoomKind.Lager,
        "Haftflur" or "Galerie" => RoomKind.Halle,
        "Geraete" or "Labor" => RoomKind.Werkstatt,
        "Halle" or "Turnhalle" or "Aula" => RoomKind.Halle,
        _ => RoomKind.Wohnen,
    };
    internal static void SchoolOpenings(Building b, Rng r) => Schule.Oeffnungen(b);
    internal static void Hospital(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Krankenhaus.Entwurf(b, p, EntwurfRng(b, 0x4B4)), r);
    internal static void HospitalPlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Krankenhaus.Grundform(b).geschosse;
        b.Gross = Daten(b, Krankenhaus.Entwurf(b, NewPlan(b), EntwurfRng(b, 0x4B4)));
    }
    internal static void HospitalOpenings(Building b, Rng r) => Krankenhaus.Oeffnungen(b);
    internal static void Prison(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Gefaengnis.Entwurf(b, p, EntwurfRng(b, 0x6EF)), r);
    internal static void PrisonPlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Gefaengnis.Grundform(b).geschosse;
        b.Gross = Daten(b, Gefaengnis.Entwurf(b, NewPlan(b), EntwurfRng(b, 0x6EF)));
    }
    internal static void PrisonOpenings(Building b, Rng r) => Gefaengnis.Oeffnungen(b);
    internal static void MilitaryBase(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Militaer.Entwurf(b, p, EntwurfRng(b, 0x31A)), r);
    internal static void MilitaryBasePlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Militaer.Grundform(b).geschosse;
        b.Gross = Daten(b, Militaer.Entwurf(b, NewPlan(b), EntwurfRng(b, 0x31A)));
    }
    internal static void MilitaryBaseOpenings(Building b, Rng r) => Militaer.Oeffnungen(b);
    private static Bunker BunkerVon(WorldGen w, Building b) => w != null && b.Bunker >= 0 && b.Bunker < w.Bunkers.Count ? w.Bunkers[b.Bunker] : null;
    internal static void BunkerTop(WorldGen w, Building b, PoiBlocks.Plan p, Rng r) => Realize(w, b, p, Bunkeroberbau.Entwurf(b, p, EntwurfRng(b, 0xB0B), BunkerVon(w, b)), r);
    internal static void BunkerTopPlan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = G * Bunkeroberbau.Grundform(b).geschosse;
        b.Gross = Daten(b, Bunkeroberbau.Entwurf(b, NewPlan(b), EntwurfRng(b, 0xB0B), BunkerVon(w, b)));
    }
    internal static void BunkerTopOpenings(Building b, Rng r) => Bunkeroberbau.Oeffnungen(b);

    /// <summary>Prüfdaten des letzten Entwurfs (Test, Vorschau): Grundfläche, Außen-/Innenwände je Geschoss, Öffnungen, Treppenpodeste, Räume.</summary>
    public sealed class Info
    {
        public int Geschosse;
        public List<HashSet<(int x, int z)>> Fp, Aussen, Innen;
        public Dictionary<(int x, int z, int s), Op> Ops;
        /// <summary>Verbindungen über die Treppe: Podest unten (Geschoss s) und oben (Geschoss s + 1).</summary>
        public List<((int x, int z, int s) unten, (int x, int z, int s) oben)> Laeufe = new();
        public List<(Rect2 rect, int s, Raum raum)> Raeume;
        public HashSet<(int x, int z, int s)> Frei;
        /// <summary>Bauform (Variante) und Beutetabelle des Endraums.</summary>
        public int Form; public string EndTabelle;
    }
    [ThreadStatic] public static Info Letzte;

    /// <summary>Probebauplatz für Test und Vorschau (die Arten stehen noch nicht in der Welt): Größe je Nummer, Front reihum, Boden im Raster
    /// über dem Gelände an einem Ort der Welt.</summary>
    public static Building Probebau(WorldGen w, BuildingKind kind, PoiState state, int nr)
    {
        var sizes = kind switch
        {
            BuildingKind.Police => new[] { new Vector2(24, 22), new Vector2(29, 15), new Vector2(26, 22), new Vector2(22, 14), new Vector2(30, 24), new Vector2(16, 13), new Vector2(20, 16) },
            BuildingKind.BunkerTop => new[] { new Vector2(10, 10), new Vector2(14, 12), new Vector2(12, 9), new Vector2(16, 14), new Vector2(9, 8) },
            BuildingKind.MilitaryBase => new[] { new Vector2(54, 44), new Vector2(64, 50), new Vector2(50, 40), new Vector2(70, 56), new Vector2(58, 46) },
            BuildingKind.Prison => new[] { new Vector2(40, 36), new Vector2(48, 40), new Vector2(56, 44), new Vector2(36, 34), new Vector2(60, 50) },
            BuildingKind.Hospital => new[] { new Vector2(32, 24), new Vector2(40, 22), new Vector2(45, 30), new Vector2(30, 18), new Vector2(36, 28) },
            BuildingKind.School => new[] { new Vector2(30, 15), new Vector2(36, 18), new Vector2(26, 16), new Vector2(40, 20), new Vector2(32, 19) },
            BuildingKind.FireStation => new[] { new Vector2(16, 14), new Vector2(20, 18), new Vector2(18, 16), new Vector2(20, 14), new Vector2(17, 17) },
            _ => new[] { new Vector2(20, 16) },
        };
        var size = sizes[nr % sizes.Length];
        int side = nr % 4;
        if (side is 1 or 3) size = new Vector2(size.Y, size.X);
        var s0 = w.Settlements.OrderBy(s => s.Type == SettlementType.Town ? 0 : 1).ThenBy(s => s.Id).First();
        var c = new Vector2(MathF.Round(s0.Pos.X) + 0.5f + (nr % 5) * 64, MathF.Round(s0.Pos.Y) + 0.5f + 96 + (nr / 5) * 41);
        var b = new Building { Kind = kind, Center = c, Size = size, DoorSide = side, Enterable = true, State = state, HouseId = 900000 + nr };
        float hmax = float.MinValue;
        for (float fx = 0; fx <= 1.001f; fx += 0.25f)
            for (float fz = 0; fz <= 1.001f; fz += 0.25f) hmax = MathF.Max(hmax, w.Height(c.X - size.X / 2 + size.X * fx, c.Y - size.Y / 2 + size.Y * fz));
        b.BaseY = MathF.Ceiling(hmax + 0.05f) - 0.1f;
        b.Lot = new Rect2(c - size / 2 - new Vector2(3, 3), size + new Vector2(6, 6));
        return b;
    }

    public static PoiBlocks.Plan NewPlan(Building b)
    {
        var p = new PoiBlocks.Plan { State = b.State, Door = false };
        var fp = b.Footprint;
        p.X0 = (int)MathF.Round(fp.Position.X - 0.5f); p.Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        p.X1 = p.X0 + (int)MathF.Round(b.Size.X); p.Z1 = p.Z0 + (int)MathF.Round(b.Size.Y);
        p.Yg = (int)MathF.Round(b.GroundY);
        return p;
    }

    // ------------------------------------------------------------------ Beschreibung

    /// <summary>Öffnung in einer Wandzelle (ganze Blöcke, MASSSTAB 3.2).</summary>
    /// <summary>Öffnungen je Wandzelle und Geschoss. Tor = über die ganze Geschosshöhe offen (3 m), TorOben = im Geschoss darüber die unterste Zelle offen
    /// (Tor 4 m hoch, Sturz aus Stahlbeton darüber, Feuerwache).</summary>
    public enum Op : byte { Tuer, Doppeltuer, Fenster, Tor, Durchgang, Gitter, Gittertuer, KeinFenster, Schaufenster, TorOben }

    public sealed class Raum
    {
        public int I0, J0, I1, J1, S;      // Innenzellen (ohne Wände), Geschoss
        public string Art;                 // Wache, Buero, Zelle, Flur, Halle, Waffen, Umkleide, Archiv, Technik, Treppe
        public bool End;                   // Endraum (beste Beute, Kapitel 09)
        public Raum(int i0, int j0, int i1, int j1, int s, string art, bool end = false) { I0 = Math.Min(i0, i1); J0 = Math.Min(j0, j1); I1 = Math.Max(i0, i1); J1 = Math.Max(j0, j1); S = s; Art = art; End = end; }
    }

    public sealed class Treppe
    {
        /// <summary>Startpodest (Spalte A, v = 0), Laufrichtung v (lokal), Seite zu Spalte B (lokal), Geschosse s0 bis s1 − 1 haben je einen Lauf.</summary>
        public int I, J, Di, Dj, Ei, Ej, S0, S1;
    }

    public sealed class Bau
    {
        public int W, D;
        /// <summary>Flügel: Zellen i0..i1, j0..j1 einschließlich der Wände, Geschosse s0 bis s1 − 1.</summary>
        public readonly List<(int i0, int j0, int i1, int j1, int s0, int s1)> Fluegel = new();
        public readonly HashSet<(int i, int j, int s)> Innen = new();
        public readonly Dictionary<(int i, int j, int s), Op> Ops = new();
        public readonly List<Treppe> Treppen = new();
        public readonly List<Raum> Raeume = new();
        /// <summary>Vordach vor dem Eingang: Zellen außerhalb (j &lt; 0) als Platte auf Traufhöhe des Erdgeschosses mit Stützen.</summary>
        public readonly List<(int i0, int i1, int depth)> Vordaecher = new();
        /// <summary>Außenleiter vom Gelände aufs Dach (alternativer Weg, Kapitel 09) und Dachluke in den obersten Flur.</summary>
        public readonly List<(int i, int j, int di, int dj)> Leitern = new();
        public readonly List<(int i, int j)> Dachluken = new();
        /// <summary>Aufbauten auf dem Dach (Lüftung, Treppenhauskopf): lokale Zellen, Höhe in Zellen.</summary>
        public readonly List<(int i, int j, int h)> Aufbauten = new();
        /// <summary>Innenwand am Flur, Treppenhaus und an Hallen (Liste S15: zweiter Wandbelag, Sichtmauerwerk im Flur).</summary>
        public BMat FlurWand = BMat.Ziegel;
        public BMat Wand = BMat.Ziegel, InnenWand = BMat.Putz, Decke = BMat.Stahlbeton, Dach = BMat.Beton, Fund = BMat.Beton, Boden = BMat.Beton, Attika = BMat.Beton;
        /// <summary>Fensterraster je Geschoss (jede n-te Zelle), Versatz.</summary>
        public int FensterJe = 2, FensterVersatz = 1;
        public int Geschosse => Fluegel.Count == 0 ? 1 : Fluegel.Max(f => f.s1);
        /// <summary>Leiterschacht im Gebäude: Holzleiter durch die Decken der Geschosse s0 bis s1 − 1 (Turm, Hochbehälter), oberstes Geschoss über Dachluken.</summary>
        public readonly List<(int i, int j, int s0, int s1)> Schaechte = new();
        /// <summary>Umfassungsmauer (Gefängnis, Militär): Rand des Rechtecks i0..i1, j0..j1, Höhe in Zellen, oben Gitter; Lücken (Tor) und Zellen im Gebäude frei.</summary>
        public (int i0, int j0, int i1, int j1, int h)? Mauer;
        /// <summary>Statt Betonmauer ein Gitterzaun (Militärgelände).</summary>
        public bool Zaun;
        public readonly HashSet<(int i, int j)> MauerTor = new();
        /// <summary>Zombie-Art des Gebäudes (Roadmap R28, Building.ZombieArt), Räume können abweichen (Schlaefer).</summary>
        public string ZombieArt = "";
        /// <summary>Bodenlöcher im Erdgeschoss (lokale Zellen): Bunkerschacht unter dem Oberbau, kein Fundament, kein Boden.</summary>
        public readonly HashSet<(int i, int j)> Bodenloch = new();
        /// <summary>Luftraum (Turnhalle, Halle mit doppelter Höhe): Zellen i0..i1, j0..j1 im Geschoss s haben keinen Boden (keine Decke darunter).</summary>
        public readonly List<(int i0, int j0, int i1, int j1, int s)> Luftraum = new();
        /// <summary>Bauform (Variante) für Vorschau/Test und Beutetabelle des Endraums (Kapitel 09).</summary>
        public int Form; public string EndTabelle = "waffenschrank", BueroTabelle = "polizei";

        public void Fluegelrect(int i0, int j0, int i1, int j1, int s0, int s1) => Fluegel.Add((Math.Min(i0, i1), Math.Min(j0, j1), Math.Max(i0, i1), Math.Max(j0, j1), s0, s1));
        public bool In(int i, int j, int s) => Fluegel.Any(f => s >= f.s0 && s < f.s1 && i >= f.i0 && i <= f.i1 && j >= f.j0 && j <= f.j1);
        /// <summary>Innenwand entlang i (j fest) von i0 bis i1 im Geschoss s.</summary>
        public void WandI(int j, int i0, int i1, int s) { for (int i = Math.Min(i0, i1); i <= Math.Max(i0, i1); i++) Innen.Add((i, j, s)); }
        public void WandJ(int i, int j0, int j1, int s) { for (int j = Math.Min(j0, j1); j <= Math.Max(j0, j1); j++) Innen.Add((i, j, s)); }
        public void Oeffnung(int i, int j, int s, Op op) => Ops[(i, j, s)] = op;
        /// <summary>Gegenläufiges Treppenhaus ab Podest (i, j) in Richtung (di, dj), Spalte B liegt bei (ei, ej) × 2: Läufe von Geschoss s0 bis s1 − 1,
        /// Mittelwand (v = 1..3) bis ins oberste erreichte Geschoss. Seitenwände und Zugänge an den Podesten legt die Art an.</summary>
        public void Treppenhaus(int i, int j, int di, int dj, int ei, int ej, int s0, int s1)
        {
            Treppen.Add(new Treppe { I = i, J = j, Di = di, Dj = dj, Ei = ei, Ej = ej, S0 = s0, S1 = s1 });
            for (int s = s0; s <= s1; s++)
                for (int v = 1; v <= 3; v++) Innen.Add((i + ei + di * v, j + ej + dj * v, s));
        }
    }

    // ------------------------------------------------------------------ Lage

    /// <summary>Lokale Zelle → Weltzelle (Front nach DoorSide, j zeigt ins Gebäude).</summary>
    public readonly struct Lage
    {
        public readonly int X0, Z0, X1, Z1, Side;
        public Lage(PoiBlocks.Plan p, int side) { X0 = p.X0; Z0 = p.Z0; X1 = p.X1; Z1 = p.Z1; Side = side; }
        /// <summary>Lage aus dem Bauplatz (wie PoiBlocks.Design: Ecken auf Zellmitten).</summary>
        public Lage(Building b)
        {
            var fp = b.Footprint;
            X0 = (int)MathF.Round(fp.Position.X - 0.5f); Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
            X1 = X0 + (int)MathF.Round(b.Size.X); Z1 = Z0 + (int)MathF.Round(b.Size.Y); Side = b.DoorSide;
        }
        /// <summary>Mitte einer Zelle in Weltkoordinaten (x, z).</summary>
        public Vector2 Mitte(int i, int j) { var c = Zelle(i, j); return new Vector2(c.x + 0.5f, c.z + 0.5f); }
        public Vector2 Aussen { get { var d = Richtung(0, -1); return new Vector2(d.x, d.z); } }
        public int W => Side is 0 or 2 ? X1 - X0 : Z1 - Z0;
        public int D => Side is 0 or 2 ? Z1 - Z0 : X1 - X0;
        public (int x, int z) Zelle(int i, int j) => Side switch
        {
            0 => (X0 + i, Z0 + j),
            2 => (X1 - i, Z1 - j),
            1 => (X1 - j, Z0 + i),
            _ => (X0 + j, Z1 - i),
        };
        public (int x, int z) Richtung(int di, int dj) { var a = Zelle(0, 0); var c = Zelle(di, dj); return (c.x - a.x, c.z - a.z); }
    }

    // ------------------------------------------------------------------ Umsetzen

    private sealed class Ctx
    {
        public WorldGen W; public Building B; public PoiBlocks.Plan P; public Bau Bau; public Lage L; public Rng R;
        public int S;   // Geschosse
        public readonly List<HashSet<(int x, int z)>> Fp = new();           // Grundfläche je Geschoss (mit Wänden)
        public readonly List<HashSet<(int x, int z)>> Aussen = new();       // Außenwandzellen je Geschoss
        public readonly List<HashSet<(int x, int z)>> Innen = new();        // Innenwandzellen je Geschoss
        public readonly Dictionary<(int x, int z, int s), Op> Ops = new();
        public readonly HashSet<(int x, int y, int z)> Treppe = new();      // Laufzellen und Treppenlöcher (keine Decke, kein Kram)
        public readonly HashSet<(int x, int z, int s)> Frei = new();
        public readonly HashSet<(int x, int z, int s)> Luft = new();         // Luftraum: kein Boden in diesem Geschoss         // Tür-Innenpunkte, Podeste: frei halten
        public readonly List<(Rect2 rect, int s, Raum raum)> Raeume = new();
        public readonly List<(int x, int y, int z, BMat m)> Schutt = new();
        public readonly List<((int x, int z, int s), (int x, int z, int s))> Laeufe = new();
        public int Y(int s) => P.Yg + G * s;
    }

    public static void Realize(WorldGen w, Building b, PoiBlocks.Plan p, Bau bau, Rng r)
    {
        b.Gross ??= Daten(b, bau);
        b.ZombieArt = bau.ZombieArt;
        p.Door = false;           // Türen über Plan.Leaves
        p.OwnState = true;        // Zustände über alle Geschosse hier, keine Generator-Möbel im Rechteckgrundriss
        var c = new Ctx { W = w, B = b, P = p, Bau = bau, L = new Lage(p, b.DoorSide), R = r, S = bau.Geschosse };
        Grundflaeche(c);
        Fundament(c);
        Waende(c);
        Treppen(c);
        Decken(c);
        Dach(c);
        Vordaecher(c);
        Mauern(c);
        Eingaenge(c);
        Leitern(c);
        PoiBlocks.TrimPlinth(p);
        Zustand(c);
        LoseTeile(c);
        PoiBlocks.Settle(p);
        Schutt(c);
        Einrichtung(c);
        Schlaefer(c);
        PoiBlocks.Settle(p);
        for (int seite = 0; seite < 4; seite++)
            p.Fassaden.Add(new PoiBlocks.Fassade { Seite = seite, Mat = bau.Wand, Achse = bau.FensterJe, Versatz = bau.FensterVersatz, Bruestung = 1f, Sturz = 2f, GeschossHoehe = G, Geschosse = c.S });
        Letzte = new Info { Form = bau.Form, EndTabelle = bau.EndTabelle, Geschosse = c.S, Fp = c.Fp, Aussen = c.Aussen, Innen = c.Innen, Ops = c.Ops, Raeume = c.Raeume, Frei = c.Frei, Laeufe = c.Laeufe };
    }

    private static void Put(PoiBlocks.Plan p, int x, int y, int z, BShape s, BMat m, int rot, PoiBlocks.Part part) => p.Cells[(x, y, z)] = new PoiBlocks.Cell(s, m, rot, part);
    private static BShape Key(string k) { int i = Blocks.Find(k); return i >= 0 ? (BShape)i : BShape.Block; }

    private static void Grundflaeche(Ctx c)
    {
        for (int s = 0; s < c.S; s++)
        {
            var fp = new HashSet<(int, int)>();
            foreach (var f in c.Bau.Fluegel.Where(f => s >= f.s0 && s < f.s1))
                for (int i = f.i0; i <= f.i1; i++)
                    for (int j = f.j0; j <= f.j1; j++) fp.Add(c.L.Zelle(i, j));
            c.Fp.Add(fp);
            var ex = new HashSet<(int, int)>();
            foreach (var (x, z) in fp)
            {
                bool edge = false;
                for (int dx = -1; dx <= 1 && !edge; dx++)
                    for (int dz = -1; dz <= 1 && !edge; dz++) if (!fp.Contains((x + dx, z + dz))) edge = true;
                if (edge) ex.Add((x, z));
            }
            c.Aussen.Add(ex);
            var inn = new HashSet<(int, int)>();
            foreach (var (i, j, ss) in c.Bau.Innen.Where(k => k.s == s)) { var k = c.L.Zelle(i, j); if (fp.Contains(k) && !ex.Contains(k)) inn.Add(k); }
            c.Innen.Add(inn);
        }
        foreach (var (k, op) in c.Bau.Ops) { var z = c.L.Zelle(k.i, k.j); c.Ops[(z.x, z.z, k.s)] = op; }
        foreach (var (i0, j0, i1, j1, s) in c.Bau.Luftraum)
            for (int i = Math.Min(i0, i1); i <= Math.Max(i0, i1); i++)
                for (int j = Math.Min(j0, j1); j <= Math.Max(j0, j1); j++) { var z = c.L.Zelle(i, j); c.Luft.Add((z.x, z.z, s)); }
        // Treppenloch: liegt sein geschlossenes Ende in einer Wandlinie (Podest in der Flurwand), bleibt dort im Geschoss darüber die Wand stehen
        foreach (var t in c.Bau.Treppen)
            for (int s = t.S0; s < t.S1; s++)
            {
                int k = s - t.S0, col = k % 2 == 0 ? 0 : 2, v = k % 2 == 0 ? 0 : 4;
                var g = c.L.Zelle(t.I + t.Ei * col + t.Di * v, t.J + t.Ej * col + t.Dj * v);
                if (s + 1 < c.S && (c.Innen[s + 1].Contains(g) || c.Aussen[s + 1].Contains(g))) c.Ops.Remove((g.x, g.z, s + 1));
            }
        foreach (var raum in c.Bau.Raeume)
        {
            var a = c.L.Zelle(raum.I0, raum.J0); var e = c.L.Zelle(raum.I1, raum.J1);
            int x0 = Math.Min(a.x, e.x), x1 = Math.Max(a.x, e.x), z0 = Math.Min(a.z, e.z), z1 = Math.Max(a.z, e.z);
            // Raumfläche: von Wandfläche zu Wandfläche (Wände ¼ m auf den Nachbarzellmitten)
            c.Raeume.Add((new Rect2(x0 - 0.375f, z0 - 0.375f, x1 - x0 + 1.75f, z1 - z0 + 1.75f), raum.S, raum));
        }
    }

    private static float Gelaende(Ctx c, int x, int z)
    {
        var w = c.W;
        return MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
    }

    /// <summary>Fundament unter der Grundfläche des Erdgeschosses (Oberkante = Boden), am Hang bis ins Gelände; innen oberste Lage = Bodenbelag.</summary>
    private static void Fundament(Ctx c)
    {
        var p = c.P;
        var loch = c.Bau.Bodenloch.Select(k => c.L.Zelle(k.i, k.j)).ToHashSet();
        foreach (var (x, z) in c.Fp[0].OrderBy(k => k))
        {
            if (loch.Contains((x, z)) && !c.Aussen[0].Contains((x, z))) { c.Frei.Add((x, z, 0)); continue; }   // Bunkerschacht
            int bottom = Math.Clamp((int)MathF.Floor(Gelaende(c, x, z)) - 1, p.Yg - 7, p.Yg - 1);
            bool inside = !c.Aussen[0].Contains((x, z));
            for (int y = bottom; y <= p.Yg - 1; y++) Put(p, x, y, z, BShape.Block, inside && y == p.Yg - 1 ? c.Bau.Boden : c.Bau.Fund, 0, PoiBlocks.Part.Fundament);
            p.Ground.Add((x, bottom, z));
        }
    }

    private static void Column(Ctx c, int x, int y, int z, BMat m)
    {
        int bottom = Math.Clamp((int)MathF.Floor(Gelaende(c, x, z)) - 1, y - 7, y);
        for (int yy = bottom; yy < y; yy++) Put(c.P, x, yy, z, BShape.Block, m, 0, PoiBlocks.Part.Fundament);
        c.P.Ground.Add((x, bottom, z));
    }

    /// <summary>Form einer Wandzelle aus den Nachbarn mit Wand in derselben Höhe: gerade, Ecke (wv_em_4), T-Stoß (wv_t_4), Kreuzung (wv_x_4).</summary>
    private static (BShape s, int rot) WallShape(bool n, bool e, bool so, bool wv)
    {
        int k = (n ? 1 : 0) + (e ? 1 : 0) + (so ? 1 : 0) + (wv ? 1 : 0);
        if (k == 4) return (Key("wv_x_4"), 0);
        if (k == 3) return (PoiBlocks.WallT, !n ? 0 : !e ? 1 : !so ? 2 : 3);   // Steg zeigt weg von der fehlenden Seite
        if (k == 2 && !(n && so) && !(e && wv)) return (PoiBlocks.WallCorner, e && so ? 0 : so && wv ? 1 : wv && n ? 2 : 3);
        return (PoiBlocks.WallMid, (n || so) && !(e || wv) ? 1 : 0);
    }

    /// <summary>Außen- und Innenwände je Geschoss: Öffnungen aus ganzen Blöcken, Fenster im Raster (Brüstung 1,0 m, Sturz 2,0 m, Sprossenfenster mit Glas),
    /// Formen nach Nachbarschaft, damit Ecken und Anschlüsse ohne Fuge sitzen.</summary>
    private static void Waende(Ctx c)
    {
        var p = c.P;
        // automatische Fenster: gerade Außenwandzellen, deren Nachbarn entlang der Wand auch Außenwand sind, kein Innenwandanschluss
        for (int s = 0; s < c.S; s++)
        {
            var ex = c.Aussen[s];
            foreach (var (x, z) in ex.OrderBy(k => k))
            {
                if (c.Ops.ContainsKey((x, z, s))) continue;
                bool alongX = ex.Contains((x - 1, z)) && ex.Contains((x + 1, z)) && !ex.Contains((x, z - 1)) && !ex.Contains((x, z + 1));
                bool alongZ = ex.Contains((x, z - 1)) && ex.Contains((x, z + 1)) && !ex.Contains((x - 1, z)) && !ex.Contains((x + 1, z));
                if (!alongX && !alongZ) continue;
                // keine Innenwand stößt an, keine Öffnung direkt daneben
                var nb = alongX ? new[] { (x, z - 1), (x, z + 1) } : new[] { (x - 1, z), (x + 1, z) };
                if (nb.Any(k => c.Innen[s].Contains(k))) continue;
                var side = alongX ? new[] { (x - 1, z), (x + 1, z) } : new[] { (x, z - 1), (x, z + 1) };
                if (side.Any(k => c.Ops.TryGetValue((k.Item1, k.Item2, s), out var o) && o != Op.KeinFenster && o != Op.Fenster)) continue;
                int u = alongX ? x : z;
                if (((u % c.Bau.FensterJe) + c.Bau.FensterJe) % c.Bau.FensterJe != c.Bau.FensterVersatz % c.Bau.FensterJe) continue;
                if (UeberTor(c, x, z, s)) continue;   // über dem Torsturz geschlossene Wand
                c.Ops[(x, z, s)] = Op.Fenster;
            }
        }
        for (int s = 0; s < c.S; s++)
        {
            var ex = c.Aussen[s]; var inn = c.Innen[s];
            // Belegung je Höhe (dy 0..2): welche Wandzellen dort einen Wandkörper haben
            for (int dy = 0; dy < G; dy++)
            {
                int y = c.Y(s) + dy;
                var solid = new HashSet<(int, int)>();
                foreach (var k in ex.Concat(inn))
                {
                    var op = c.Ops.TryGetValue((k.Item1, k.Item2, s), out var o) ? o : Op.KeinFenster;
                    bool open = op switch
                    {
                        Op.Tuer or Op.Doppeltuer or Op.Durchgang or Op.Gittertuer => dy < 2,
                        Op.Tor => dy < 3 || (c.Ops.TryGetValue((k.Item1, k.Item2, s + 1), out var ob) && ob == Op.TorOben),   // 4-m-Tor reicht durch die Deckenlage
                        Op.TorOben => false,
                        _ => false,
                    };
                    if (!open) solid.Add(k);
                }
                foreach (var (x, z) in solid.OrderBy(k => k))
                {
                    bool outer = ex.Contains((x, z));
                    var op = c.Ops.TryGetValue((x, z, s), out var o) ? o : Op.KeinFenster;
                    var m = op == Op.TorOben || (op == Op.Tor && dy == 3) || (outer && UeberTor(c, x, z, s)) ? BMat.Stahlbeton : outer ? c.Bau.Wand : FlurSeite(c, x, z, s) ? c.Bau.FlurWand : c.Bau.InnenWand;   // Torsturz und Wand darüber tragen bis 5 Zellen
                    bool alongX = solid.Contains((x - 1, z)) || solid.Contains((x + 1, z)) || ex.Contains((x - 1, z)) || inn.Contains((x - 1, z)) || inn.Contains((x + 1, z)) || ex.Contains((x + 1, z));
                    int rotStraight = alongX ? 0 : 1;
                    if (op is Op.Fenster or Op.Schaufenster && outer)
                    {
                        if (dy == 1 || (op == Op.Schaufenster && dy == 0)) { Put(p, x, y, z, PoiBlocks.WindowFrame, BMat.Holz, rotStraight, PoiBlocks.Part.Fenster); continue; }
                        Put(p, x, y, z, PoiBlocks.WallMid, m, rotStraight, dy == 0 ? PoiBlocks.Part.Fensterbank : PoiBlocks.Part.Wand);
                        continue;
                    }
                    if (op is Op.Gitter or Op.Gittertuer)
                    {
                        if (op == Op.Gittertuer && dy < 2) continue;
                        Put(p, x, y, z, Key("gi_8_m"), BMat.Stahl, rotStraight, PoiBlocks.Part.Gelaender);
                        continue;
                    }
                    var (shape, rot) = WallShape(solid.Contains((x, z - 1)), solid.Contains((x + 1, z)), solid.Contains((x, z + 1)), solid.Contains((x - 1, z)));
                    Put(p, x, y, z, shape, m, rot, outer ? (shape == PoiBlocks.WallMid ? PoiBlocks.Part.Wand : PoiBlocks.Part.Ecke) : PoiBlocks.Part.Innenwand);
                }
            }
        }
    }

    /// <summary>Wandsäule über einem 4-m-Tor (TorOben in einem Geschoss darunter).</summary>
    private static bool UeberTor(Ctx c, int x, int z, int s)
    {
        for (int ss = 0; ss < s; ss++) if (c.Ops.TryGetValue((x, z, ss), out var o) && o == Op.TorOben) return true;
        return false;
    }

    /// <summary>Gegenläufiges Treppenhaus mit Mittelwand: Spalte A, Mittelwand M, Spalte B; Lauf je Geschoss 3 Zellen (Treppe 3 Stufen je Block, Maßstab 3),
    /// Podeste an beiden Enden. Gerade Geschosse laufen in A nach +v, ungerade in B zurück. Über jedem Lauf fehlt die Decke (Kopfhöhe),
    /// am offenen Ende des Treppenlochs ein Geländer.</summary>
    private static void Treppen(Ctx c)
    {
        var p = c.P;
        var tr3 = BShape.Treppe;   // Grundform Treppe: 3 Stufen je Block (tr_3 ist Dublette)
        foreach (var t in c.Bau.Treppen)
        {
            var dv = c.L.Richtung(t.Di, t.Dj); var de = c.L.Richtung(t.Ei, t.Ej);
            var a0 = c.L.Zelle(t.I, t.J);
            (int x, int z) At(int col, int v) => (a0.x + de.x * col + dv.x * v, a0.z + de.z * col + dv.z * v);
            // Gegenläufig wie bisher, je Geschoss 4 Steigungen (G = 4, Musterhaus): 3 Stufenblöcke in Spalte A bzw. B, Podest am Laufende auf 2 m,
            // ein Stufenblock quer in der Mittelspalte, Austritt in der Gegenspalte am selben Ende (dort beginnt der nächste Lauf).
            for (int s = t.S0; s < t.S1; s++)
            {
                int k = s - t.S0, y = c.Y(s);
                int col = k % 2 == 0 ? 0 : 2, oc = 2 - col, vEnd = k % 2 == 0 ? 4 : 0;
                int rise = k % 2 == 0 ? Rise(dv.x, dv.z) : Rise(-dv.x, -dv.z);
                for (int st = 0; st < 3; st++)
                {
                    int v = k % 2 == 0 ? 1 + st : 3 - st;
                    var q = At(col, v);
                    Put(p, q.x, y + st, q.z, tr3, BMat.Beton, rise, PoiBlocks.Part.Fundament);
                    for (int yy = y + st; yy <= y + 3; yy++) c.Treppe.Add((q.x, yy, q.z));
                    c.Frei.Add((q.x, q.z, s + 1));
                }
                var pod = At(col, vEnd); var stp = At(1, vEnd); var aus = At(oc, vEnd);
                Put(p, pod.x, y + 2, pod.z, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament);   // Podest (Oberkante 3 m)
                c.Treppe.Add((pod.x, y + 3, pod.z));
                var quer = (aus.x - pod.x, aus.z - pod.z);
                Put(p, stp.x, y + 3, stp.z, tr3, BMat.Beton, Rise(Math.Sign(quer.Item1), Math.Sign(quer.Item2)), PoiBlocks.Part.Fundament);
                c.Treppe.Add((stp.x, y + 3, stp.z));
                var lo = At(col, k % 2 == 0 ? 0 : 4);
                c.Laeufe.Add(((lo.x, lo.z, s), (aus.x, aus.z, s + 1)));
                foreach (int v in new[] { 0, 4 }) foreach (int cc in new[] { 0, 1, 2 }) { var q = At(cc, v); c.Frei.Add((q.x, q.z, s)); c.Frei.Add((q.x, q.z, s + 1)); }
                // Geländer am geschlossenen Ende des Lochs im Geschoss darüber (wie bisher)
                var g = At(col, k % 2 == 0 ? 0 : 4);
                if (s + 1 < c.S && c.Fp[s + 1].Contains(g) && !c.Aussen[s + 1].Contains(g) && !c.Innen[s + 1].Contains(g))
                    Put(p, g.x, c.Y(s + 1), g.z, PoiBlocks.Railing, BMat.Stahl, dv.x != 0 ? 1 : 0, PoiBlocks.Part.Gelaender);
            }
            // Treppenhausraum (keine Möbel, keine Kisten)
            for (int s = t.S0; s <= Math.Min(t.S1, c.S - 1); s++)
                for (int cc = 0; cc < 3; cc++) for (int v = 0; v <= 4; v++) { var q = At(cc, v); c.Frei.Add((q.x, q.z, s)); }
        }
        // Leiterschächte: Leiter über die ganze Geschosshöhe, Deckenloch darüber
        foreach (var (i, j, s0, s1) in c.Bau.Schaechte)
        {
            var q = c.L.Zelle(i, j);
            for (int s = s0; s < s1; s++)
            {
                for (int y = c.Y(s); y <= c.Y(s) + G - 1; y++) { Put(p, q.x, y, q.z, Key("lt_hm"), BMat.Holz, 0, PoiBlocks.Part.Gelaender); c.Treppe.Add((q.x, y, q.z)); }
                c.Laeufe.Add(((q.x, q.z, s), (q.x, q.z, s + 1)));
                c.Frei.Add((q.x, q.z, s)); c.Frei.Add((q.x, q.z, s + 1));
            }
        }
        foreach (var (i, j) in c.Bau.Dachluken)
        {
            var q = c.L.Zelle(i, j);
            c.Laeufe.Add(((q.x, q.z, c.S - 1), (q.x, q.z, c.S)));
        }
    }

    /// <summary>Drehung für Schräge, Dachplatte, Treppe: steigt bei 0 nach +z, 1 nach −x, 2 nach −z, 3 nach +x (wie PoiBlocks).</summary>
    public static int Rise(int dx, int dz) => dz > 0 ? 0 : dx < 0 ? 1 : dz < 0 ? 2 : 3;

    /// <summary>Platte oben in der Zelle (kopfüber): Oberkante bündig mit dem Fußboden darüber.</summary>
    private const int SlabRot = 1 << 2;

    /// <summary>Geschossdecken: Platte oben in der dritten Zelle jedes Geschosses über allen Innenzellen, außer über Treppenläufen.</summary>
    private static void Decken(Ctx c)
    {
        var p = c.P;
        for (int s = 0; s < c.S; s++)
        {
            int y = c.Y(s) + G - 1;
            foreach (var (x, z) in c.Fp[s].OrderBy(k => k))
            {
                if (c.Treppe.Contains((x, y, z)) || c.Luft.Contains((x, z, s + 1))) continue;
                if (p.Cells.TryGetValue((x, y, z), out var wall))
                {
                    // Wandzelle in der Deckenlage: Platte als Zusatzteil schließt die Fuge zwischen Wand und Decke; außen läuft sie als Geschossgesims um
                    if (wall.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand)
                        p.Extra.Add(((x, y, z), new PoiBlocks.Cell(BShape.Platte, c.Aussen[s].Contains((x, z)) ? c.Bau.Attika : c.Bau.Decke, SlabRot, PoiBlocks.Part.Decke)));
                    continue;
                }
                if (c.Aussen[s].Contains((x, z))) continue;   // Toröffnung
                Put(p, x, y, z, BShape.Block, c.Bau.Decke, 0, PoiBlocks.Part.Decke);   // 1-Block-Decke (S13, Musterhaus)
            }
        }
    }

    /// <summary>Flachdach mit Attika (1 m, ¼-m-Wand mittig wie die Fassade, Ecken und Anschlüsse nach Nachbarschaft) über jedem Geschoss, das oben frei liegt;
    /// Dachaufbauten (Treppenhauskopf, Lüftung) und Dachluken.</summary>
    private static void Dach(Ctx c)
    {
        var p = c.P;
        for (int s = 0; s < c.S; s++)
        {
            var top = s + 1 < c.S ? c.Fp[s + 1] : new HashSet<(int, int)>();
            int y = c.Y(s + 1);
            // Attika: Außenwandzellen dieses Geschosses, über denen nichts steht
            var att = c.Aussen[s].Where(k => !top.Contains(k)).ToHashSet();
            // Anschluss an die aufgehende Wand des nächsten Geschosses
            var wallAbove = s + 1 < c.S ? c.Aussen[s + 1] : new HashSet<(int, int)>();
            foreach (var (x, z) in att.OrderBy(k => k))
            {
                bool N(int dx, int dz) => att.Contains((x + dx, z + dz)) || wallAbove.Contains((x + dx, z + dz));
                var (shape, rot) = WallShape(N(0, -1), N(1, 0), N(0, 1), N(-1, 0));
                bool ueberTor = UeberTor(c, x, z, s + 1);
                Put(p, x, y, z, shape, ueberTor ? BMat.Stahlbeton : c.Bau.Attika, rot, PoiBlocks.Part.Dach);
            }
        }
        int yTop = c.Y(c.S);
        foreach (var (i, j, h) in c.Bau.Aufbauten)
        {
            var q = c.L.Zelle(i, j);
            int sTop = Enumerable.Range(0, c.S).Where(s => c.Fp[s].Contains(q)).DefaultIfEmpty(c.S - 1).Max();
            int y0 = c.Y(sTop + 1);
            for (int k = 0; k < h; k++) Put(p, q.x, y0 + k, q.z, k == h - 1 ? BShape.Halbblock : BShape.Block, k == h - 1 ? BMat.Blech : c.Bau.Attika, 0, PoiBlocks.Part.Dach);
        }
        // Treppenhausköpfe (Ober-QS R1 P2 Gliederung): über jedem Treppenhaus, das unter dem Dach endet, ein Kopf 5 × 7 Zellen, 3 m hoch,
        // mit Flachdach und Tür zur Dachfläche (Wände auf den Treppenhauswänden darunter)
        foreach (var t in c.Bau.Treppen)
        {
            var dv = c.L.Richtung(t.Di, t.Dj); var de = c.L.Richtung(t.Ei, t.Ej);
            var a0 = c.L.Zelle(t.I, t.J);
            (int x, int z) At(int col, int v) => (a0.x + de.x * col + dv.x * v, a0.z + de.z * col + dv.z * v);
            var mid = At(1, 2);
            int sTop = Enumerable.Range(0, c.S).Where(s => c.Fp[s].Contains(mid)).DefaultIfEmpty(-1).Max();
            if (sTop < 0 || sTop != t.S1) continue;
            var dachS = c.Fp[sTop];
            int yR = c.Y(sTop + 1);
            var ring = new HashSet<(int, int)>();
            var innen = new List<(int x, int z)>();
            bool ok = true;
            for (int col = -1; col <= 3; col++)
                for (int v = -1; v <= 5; v++)
                {
                    var q = At(col, v);
                    if (!dachS.Contains(q)) { ok = false; continue; }
                    if (col is -1 or 3 || v is -1 or 5) ring.Add(q); else innen.Add(q);
                }
            if (!ok) continue;
            // Tür auf der Seite, vor der Dachfläche liegt (nicht Außenwand)
            (int x, int z)? tuer = null;
            foreach (int v in new[] { 5, -1 })
            {
                var q = At(1, v); var vor = At(1, v == 5 ? 6 : -2);
                if (dachS.Contains(vor) && !c.Aussen[sTop].Contains(vor) && !c.Aussen[sTop].Contains(q)) { tuer = q; break; }
            }
            foreach (var (x, z) in ring.OrderBy(k => k))
            {
                var (shape, rot) = WallShape(ring.Contains((x, z - 1)), ring.Contains((x + 1, z)), ring.Contains((x, z + 1)), ring.Contains((x - 1, z)));
                for (int dy = 0; dy < 3; dy++)
                {
                    if (tuer == (x, z) && dy < 2) continue;
                    Put(p, x, yR + dy, z, shape, BMat.Beton, rot, PoiBlocks.Part.Dach);   // Beton: steht auch auf der Dachplatte
                }
                Put(p, x, yR + 3, z, BShape.Halbblock, BMat.Blech, 0, PoiBlocks.Part.Dach);   // Blechabdeckung
            }
            foreach (var (x, z) in innen.OrderBy(k => k)) Put(p, x, yR + 2, z, BShape.Platte, BMat.Stahlbeton, SlabRot, PoiBlocks.Part.Dach);
        }
        foreach (var (i, j) in c.Bau.Dachluken)
        {
            // Deckenluke (Öffnung 0,75 m, Platte oben bündig) mit Holzleiter darunter im obersten Geschoss
            var q = c.L.Zelle(i, j);
            int y = yTop - 1;
            Put(p, q.x, y, q.z, Key("lk_1_6"), c.Bau.Decke, SlabRot, PoiBlocks.Part.Decke);   // Bodenluke ¾ gekippt = Deckenluke (lko und lk_2_* sind Dubletten)
            for (int yy = c.Y(c.S - 1); yy < y; yy++) Put(p, q.x, yy, q.z, Key("lt_hm"), BMat.Holz, 0, PoiBlocks.Part.Gelaender);
            p.Extra.Add(((q.x, y, q.z), new PoiBlocks.Cell(Key("lt_hm"), BMat.Holz, 0, PoiBlocks.Part.Gelaender)));   // Leiter reicht durch die Luke
            c.Treppe.Add((q.x, y, q.z));
            c.Frei.Add((q.x, q.z, c.S - 1));
        }
    }

    /// <summary>Vordach über dem Eingang: Betonplatte auf Traufhöhe des Erdgeschosses (lichte Höhe 2,8 m, Maßstab ≥ 2,20 m), zwei Stahlstützen, Podest darunter.</summary>
    private static void Vordaecher(Ctx c)
    {
        var p = c.P;
        foreach (var (i0, i1, depth) in c.Bau.Vordaecher)
            for (int i = i0; i <= i1; i++)
                for (int j = -depth; j <= -1; j++)
                {
                    var q = c.L.Zelle(i, j);
                    Put(p, q.x, p.Yg - 1, q.z, BShape.Block, PoiBlocks.PlinthMat, 0, PoiBlocks.Part.Fundament);   // Podest gemauert (FreeSlabEdges)
                    Column(c, q.x, p.Yg - 1, q.z, PoiBlocks.PlinthMat);
                    Put(p, q.x, p.Yg + 2, q.z, BShape.Platte, BMat.Stahlbeton, SlabRot, PoiBlocks.Part.Vordach);
                    if (j == -depth && (i == i0 || i == i1))
                        { for (int y = p.Yg; y < p.Yg + 2; y++) Put(p, q.x, y, q.z, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
                          p.Extra.Add(((q.x, p.Yg + 2, q.z), new PoiBlocks.Cell(BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze))); }   // bis unter die Vordachplatte (Bau/Welt R53 P1)
                }
    }

    /// <summary>Umfassungsmauer aus Beton (Wand ¼ m mittig, Ecken nach Nachbarschaft), auf gemauertem Sockel bis ins Gelände, oben ein Stahlgitter (Übersteigschutz).</summary>
    private static void Mauern(Ctx c)
    {
        if (c.Bau.Mauer is not { } m) return;
        var p = c.P;
        var ring = new HashSet<(int, int)>();
        for (int i = m.i0; i <= m.i1; i++)
            for (int j = m.j0; j <= m.j1; j++)
            {
                if (i != m.i0 && i != m.i1 && j != m.j0 && j != m.j1) continue;
                if (c.Bau.MauerTor.Contains((i, j))) continue;
                var q = c.L.Zelle(i, j);
                if (c.Fp[0].Contains(q)) continue;
                ring.Add(q);
            }
        // Anschluss an Gebäudewände (Turm in der Mauerecke) zählt als Nachbar
        bool N(int x, int z) => ring.Contains((x, z)) || c.Aussen[0].Contains((x, z));
        foreach (var (x, z) in ring.OrderBy(k => k))
        {
            Put(p, x, p.Yg - 1, z, BShape.Block, PoiBlocks.PlinthMat, 0, PoiBlocks.Part.Fundament);
            Column(c, x, p.Yg - 1, z, PoiBlocks.PlinthMat);
            var (shape, rot) = WallShape(N(x, z - 1), N(x + 1, z), N(x, z + 1), N(x - 1, z));
            bool alongX = N(x - 1, z) || N(x + 1, z);
            if (c.Bau.Zaun)
            {
                // Gitterzaun: Stahlgitter je Zelle, an Ecken ein Pfosten
                bool ecke = (N(x - 1, z) || N(x + 1, z)) && (N(x, z - 1) || N(x, z + 1));
                for (int y = p.Yg; y < p.Yg + m.h; y++) Put(p, x, y, z, ecke ? BShape.Saeule : Key("gi_8_m"), BMat.Stahl, alongX ? 0 : 1, PoiBlocks.Part.Gelaender);
                continue;
            }
            for (int y = p.Yg; y < p.Yg + m.h; y++) Put(p, x, y, z, shape, BMat.Beton, rot, PoiBlocks.Part.Wand);
            Put(p, x, p.Yg + m.h, z, Key("gi_8_m"), BMat.Stahl, alongX ? 0 : 1, PoiBlocks.Part.Gelaender);
        }
    }

    /// <summary>Stufen vor jeder Außentür und jedem Tor bis zum Gelände (wie PoiBlocks.DoorSteps: flache Treppe, 0,25 m Stufe); vor Toren eine flache Rampe.</summary>
    private static void Eingaenge(Ctx c)
    {
        var p = c.P;
        foreach (var ((x, z, s), op) in c.Ops.OrderBy(k => k.Key))
        {
            if (s != 0 || !c.Aussen[0].Contains((x, z)) || op is not (Op.Tuer or Op.Doppeltuer or Op.Tor or Op.Durchgang)) continue;
            // Außenrichtung: Nachbar außerhalb der Grundfläche
            var o = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) }.FirstOrDefault(d => !c.Fp[0].Contains((x + d.Item1, z + d.Item2)));
            if (o == default) continue;
            int skip = 0;
            while (p.Cells.ContainsKey((x + o.Item1 * (skip + 1), p.Yg - 1, z + o.Item2 * (skip + 1))) && skip < 4) skip++;   // Podest unter dem Vordach
            c.Frei.Add((x - o.Item1, z - o.Item2, 0));
            if (op == Op.Tor) { Rampe(c, x + o.Item1 * (skip + 1), z + o.Item2 * (skip + 1), o); continue; }
            Stufen(c, (x + o.Item1 * skip, z + o.Item2 * skip), o);
        }
    }

    private static float Boden(Ctx c, int x, int z) => PoiBlocks.PreviewPlinth is float pp ? c.P.Yg - pp : Gelaende(c, x, z);

    private static void Stufen(Ctx c, (int x, int z) d, (int x, int z) o)
    {
        var p = c.P;
        int rot = Rise(-o.x, -o.z);
        for (int k = 0; k < 4; k++)
        {
            int x = d.x + o.x * (k + 1), z = d.z + o.z * (k + 1);
            float top = p.Yg - 0.5f * k;
            if (top - Boden(c, x, z) < 0.15f) break;
            int y = p.Yg - 1 - k / 2;
            if (p.Cells.ContainsKey((x, y, z))) break;
            Put(p, x, y, z, k % 2 == 0 ? PoiBlocks.StepHigh : PoiBlocks.StepLow, PoiBlocks.PlinthMat, rot, PoiBlocks.Part.Fundament);
            Column(c, x, y, z, PoiBlocks.PlinthMat);
        }
    }

    private static void Rampe(Ctx c, int x, int z, (int x, int z) o)
    {
        var p = c.P;
        if (p.Yg - Boden(c, x, z) < 0.15f || p.Cells.ContainsKey((x, p.Yg - 1, z))) return;
        Put(p, x, p.Yg - 1, z, PoiBlocks.Plate(4, 8), PoiBlocks.PlinthMat, Rise(-o.x, -o.z), PoiBlocks.Part.Fundament);   // Rampe auf gemauertem Sockel
        Column(c, x, p.Yg - 1, z, PoiBlocks.PlinthMat);
    }

    /// <summary>Außenleiter (Steigeisen) an der Fassade vom Gelände bis über die Attika: alternativer Weg aufs Dach (Kapitel 09).</summary>
    private static void Leitern(Ctx c)
    {
        var p = c.P;
        var lt = Key("lt_s");
        foreach (var (i, j, di, dj) in c.Bau.Leitern)
        {
            var q = c.L.Zelle(i, j); var o = c.L.Richtung(di, dj);
            int x = q.x + o.x, z = q.z + o.z;
            // Steigeisen liegen bei Drehung 0 an +z (Wand bei +z): zur Wand hin drehen
            int rot = o.z < 0 ? 0 : o.x > 0 ? 1 : o.z > 0 ? 2 : 3;
            int sTop = Enumerable.Range(0, c.S).Where(s => c.Fp[s].Contains(q)).DefaultIfEmpty(c.S - 1).Max();
            int top = c.Y(sTop + 1) + 1;
            int bottom = (int)MathF.Floor(Boden(c, x, z) + 0.2f);
            for (int y = Math.Min(bottom, p.Yg); y < top; y++) Put(p, x, y, z, lt, BMat.Stahl, rot, PoiBlocks.Part.Gelaender);
            Column(c, x, Math.Min(bottom, p.Yg), z, c.Bau.Fund);
        }
    }

    // ------------------------------------------------------------------ Zustände (Master v18 01d, über alle Geschosse)

    private static bool Above(PoiBlocks.Part part) => part is not PoiBlocks.Part.Fundament;

    private static void Zustand(Ctx c)
    {
        var p = c.P;
        var r = new Rng(Rng.Mix(c.R.NextU(), 0x6B05));
        switch (p.State)
        {
            case PoiState.Zerstoert:
            {
                // Löcher in den Fassaden (auch oben), eingebrochene Decken- und Dachfelder mit Schutt darunter, ein Teil der Möbel fehlt (Einrichtung)
                var walls = p.Cells.Where(kv => kv.Value.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Fenster or PoiBlocks.Part.Fensterbank && kv.Key.y >= p.Yg).Select(kv => kv.Key).OrderBy(k => k).ToList();
                int holes = r.Int(3, 4 + c.S * 2);
                for (int h = 0; h < holes && walls.Count > 0; h++)
                {
                    var q = walls[r.Int(0, walls.Count)];
                    int rad = r.Int(1, 3);
                    foreach (var k in walls.Where(k => p.Cells.ContainsKey(k) && Math.Abs(k.x - q.x) + Math.Abs(k.z - q.z) + Math.Abs(k.y - q.y) <= rad).ToList()) Remove(c, k, r, 0.4f);
                }
                var slabs = p.Cells.Where(kv => kv.Value.Part is PoiBlocks.Part.Decke or PoiBlocks.Part.Dach && kv.Value.Shape == BShape.Platte).Select(kv => kv.Key).OrderBy(k => k).ToList();
                int falls = r.Int(1, 2 + c.S);
                for (int f = 0; f < falls && slabs.Count > 0; f++)
                {
                    var q = slabs[r.Int(0, slabs.Count)];
                    int rad = r.Int(1, 3);
                    foreach (var k in slabs.Where(k => k.y == q.y && Math.Abs(k.x - q.x) <= rad && Math.Abs(k.z - q.z) <= rad - (r.Chance(0.3) ? 1 : 0)).ToList()) Remove(c, k, r, 0.7f);
                }
                // Teileinsturz: eine obere Gebäudeecke ist eingebrochen (Dach, Decke und Wände treppig abgebrochen, von weitem sichtbar)
                var top = c.Fp[c.S - 1];
                int tx0 = top.Min(k => k.x), tx1 = top.Max(k => k.x), tz0 = top.Min(k => k.z), tz1 = top.Max(k => k.z);
                var ecken = new[] { (tx0, tz0), (tx1, tz0), (tx0, tz1), (tx1, tz1) }.Where(top.Contains).ToList();
                ecken = ecken.OrderBy(_ => r.Next()).Take(r.Chance(0.6) ? 2 : 1).ToList();
                foreach (var (ex, ez) in ecken)
                {
                    int rr = r.Int(4, 8), yb = c.Y(c.S - 1);
                    foreach (var k in p.Cells.Keys.Where(k => k.y >= yb && Above(p.Cells[k].Part)).OrderBy(k => k).ToList())
                    {
                        int d = Math.Max(Math.Abs(k.x - ex), Math.Abs(k.z - ez));
                        if (d > rr) continue;
                        int hmax = d * 3 / rr + ((k.x * 7 + k.z * 13) % 3 == 0 ? 1 : 0);
                        if (k.y - yb >= hmax) Remove(c, k, r, 0.5f);
                    }
                }
                // Fassadenlöcher auch an der Front (Straßenseite), damit der Zustand von vorn erkennbar ist
                var front = walls.Where(k => p.Cells.ContainsKey(k)).Where(k => { var a = c.L.Zelle(0, 0); var o = c.L.Richtung(0, 1); return (k.x - a.x) * o.x + (k.z - a.z) * o.z <= 2; }).ToList();
                for (int h = 0; h < 2 + c.S && front.Count > 0; h++)
                {
                    var q = front[r.Int(0, front.Count)];
                    foreach (var k in front.Where(k => p.Cells.ContainsKey(k) && Math.Abs(k.x - q.x) + Math.Abs(k.z - q.z) + Math.Abs(k.y - q.y) <= 1).ToList()) Remove(c, k, r, 0.5f);
                }
                // Attika mit Lücken
                var att = p.Cells.Where(kv => kv.Value.Part == PoiBlocks.Part.Dach && kv.Value.Shape != BShape.Platte).Select(kv => kv.Key).OrderBy(k => k).ToList();
                for (int g = 0; g < 3 + c.S && att.Count > 0; g++)
                {
                    var q = att[r.Int(0, att.Count)];
                    foreach (var k in att.Where(k => k.y == q.y && Math.Abs(k.x - q.x) + Math.Abs(k.z - q.z) <= r.Int(1, 3)).ToList()) Remove(c, k, r, 0.6f);
                }
                // eine Innenwand ist teilweise eingestürzt
                var inner = p.Cells.Where(kv => kv.Value.Part == PoiBlocks.Part.Innenwand).Select(kv => kv.Key).OrderBy(k => k).ToList();
                if (inner.Count > 0)
                {
                    var q = inner[r.Int(0, inner.Count)];
                    foreach (var k in inner.Where(k => Math.Abs(k.x - q.x) + Math.Abs(k.z - q.z) <= 1 && k.y >= q.y - 1 && k.y <= q.y + 1).ToList()) Remove(c, k, r, 0.5f);
                }
                break;
            }
            case PoiState.Ruine:
            {
                // Grundmauern: Höhe je Wandsäule 0–4 Zellen (an Ecken bis ins Obergeschoss), alles darüber, alle Decken und das Dach fehlen
                foreach (var k in p.Cells.Where(kv => kv.Value.Part is PoiBlocks.Part.Dach or PoiBlocks.Part.Decke or PoiBlocks.Part.Vordach && kv.Key.y >= p.Yg).Select(kv => kv.Key).OrderBy(k => k).ToList())
                    if (!(p.Cells[k].Part == PoiBlocks.Part.Decke && k.y == p.Yg + 2 && r.Chance(0.12))) Remove(c, k, r, 0.2f);
                var cols = p.Cells.Where(kv => kv.Key.y >= p.Yg && Above(kv.Value.Part)).Select(kv => (kv.Key.x, kv.Key.z)).Distinct().OrderBy(k => k).ToList();
                int h = r.Int(1, 4);
                foreach (var (x, z) in cols)
                {
                    bool corner = p.Cells.TryGetValue((x, p.Yg, z), out var cc) && cc.Part == PoiBlocks.Part.Ecke;
                    h = Math.Clamp(h + r.Int(-1, 2), 0, corner ? 5 : 3);
                    for (int y = p.Yg + h; y < c.Y(c.S) + 3; y++)
                        if (p.Cells.TryGetValue((x, y, z), out var cell) && Above(cell.Part)) Remove(c, (x, y, z), r, 0.3f);
                }
                break;
            }
        }
    }

    /// <summary>Bild-QS 8.12.: Fenster, Türstürze und Wandreste fallen mit ihrer Wandzelle weg. Ein Fensterrahmen braucht Brüstung und Sturz,
    /// eine Wand-, Attika- oder Aufbauzelle ohne Zelle darunter bleibt nur als Sturz zwischen zwei Wandnachbarn in einer Flucht
    /// (Tor- und Türstürze); alles andere, was seitlich frei auskragt, stürzt ab (wiederholt, bis nichts mehr hängt). Die Statik ließe
    /// solche Stücke über die Spannweite stehen, im Bild schweben sie.</summary>
    private static void LoseTeile(Ctx c)
    {
        var p = c.P;
        if (p.State == PoiState.Intakt) return;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 7, 0x105E));
        static bool Wandartig(PoiBlocks.Part q) => q is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Fensterbank or PoiBlocks.Part.Fenster or PoiBlocks.Part.Dach;
        for (int pass = 0; pass < 64; pass++)
        {
            var weg = new List<(int x, int y, int z)>();
            foreach (var (k, cell) in p.Cells.OrderBy(kv => kv.Key))
            {
                if (k.y <= p.Yg) continue;
                var part = cell.Part;
                bool plattig = cell.Shape == BShape.Platte;
                if (!(part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Fensterbank or PoiBlocks.Part.Fenster) && !(part == PoiBlocks.Part.Dach && !plattig)) continue;
                bool unten = p.Cells.ContainsKey((k.x, k.y - 1, k.z));
                if (part == PoiBlocks.Part.Fenster)
                {
                    if (!unten || !p.Cells.ContainsKey((k.x, k.y + 1, k.z))) weg.Add(k);
                    continue;
                }
                if (unten) continue;
                bool W(int dx, int dz) => p.Cells.TryGetValue((k.x + dx, k.y, k.z + dz), out var n) && Wandartig(n.Part) && n.Shape != BShape.Platte;
                if ((W(-1, 0) && W(1, 0)) || (W(0, -1) && W(0, 1))) continue;
                weg.Add(k);
            }
            if (weg.Count == 0) break;
            foreach (var k in weg) Remove(c, k, r, 0.5f);
        }
    }

    private static void Remove(Ctx c, (int x, int y, int z) k, Rng r, float rubble)
    {
        if (!c.P.Cells.TryGetValue(k, out var cell)) return;
        c.P.Cells.Remove(k);
        c.P.Removed++;
        if (r.Chance(rubble)) c.Schutt.Add((k.x, k.y, k.z, cell.Part is PoiBlocks.Part.Decke or PoiBlocks.Part.Dach ? BMat.Beton : cell.Mat));
    }

    /// <summary>Schutt aus Katalogformen (ru_s_*, ru_b_*) auf dem nächsten tragenden Boden unter der entfernten Zelle; nie auf Tür-, Treppen- und Podestzellen.</summary>
    private static void Schutt(Ctx c)
    {
        var p = c.P;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 3, 0x5C407));
        int extra = p.State switch { PoiState.Ruine => r.Int(8, 16), PoiState.Zerstoert => r.Int(4, 10), _ => 0 };
        var floorCells = c.Fp[0].Where(k => !c.Aussen[0].Contains(k)).OrderBy(k => k).ToList();
        for (int i = 0; i < extra && floorCells.Count > 0; i++) { var q = floorCells[r.Int(0, floorCells.Count)]; c.Schutt.Add((q.x, p.Yg + 1, q.z, c.Bau.Wand)); }
        foreach (var (x, y0, z, m) in c.Schutt.OrderBy(k => (k.x, k.y, k.z)))
        {
            // fällt bis auf den nächsten Boden
            int y = y0;
            while (y > p.Yg && !p.Cells.ContainsKey((x, y - 1, z))) y--;
            if (p.Cells.ContainsKey((x, y, z)) || !p.Cells.ContainsKey((x, y - 1, z))) continue;
            var under = p.Cells[(x, y - 1, z)];
            if (under.Shape != BShape.Block && under.Shape != BShape.Platte) continue;
            int s = Math.Clamp((y - p.Yg) / G, 0, c.S - 1);
            if (c.Frei.Contains((x, z, s)) || c.Treppe.Contains((x, y, z)) || DoorCell(c, x, z, s)) continue;
            var key = r.Chance(0.7) ? $"ru_s_{r.Int(1, 13)}" : $"ru_b_{r.Int(1, 7)}";
            int id = Blocks.Find(key);
            if (id < 0) continue;
            Put(p, x, y, z, (BShape)id, m, r.Int(0, 4), PoiBlocks.Part.Fundament);
        }
    }

    private static bool DoorCell(Ctx c, int x, int z, int s)
    {
        foreach (var d in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
            if (c.Ops.TryGetValue((x + d.Item1, z + d.Item2, s), out var o) && o is Op.Tuer or Op.Doppeltuer or Op.Durchgang or Op.Gittertuer or Op.Tor) return true;
        return false;
    }

    // ------------------------------------------------------------------ Einrichtung

    private static bool FloorOk(Ctx c, int x, int z, int s)
    {
        var p = c.P;
        int y = c.Y(s);
        if (p.Cells.ContainsKey((x, y, z)) || p.Cells.ContainsKey((x, y + 1, z))) return false;
        if (!p.Cells.TryGetValue((x, y - 1, z), out var under)) return false;
        if (under.Shape != BShape.Block && under.Shape != BShape.Platte) return false;
        return !c.Frei.Contains((x, z, s)) && !DoorCell(c, x, z, s) && !c.Treppe.Contains((x, y, z));
    }

    /// <summary>Möbel, Kisten, Fluchtspuren je Raum und Zustand. Möbel stehen an Wänden auf freien, tragenden Bodenzellen.</summary>
    private static void Einrichtung(Ctx c)
    {
        var p = c.P;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 11, 0xE1A1C));
        var used = new HashSet<(int, int, int)>();
        float keep = p.State switch { PoiState.Ruine => 0.3f, PoiState.Zerstoert => 0.7f, _ => 1f };
        foreach (var (rect, s, raum) in c.Raeume)
        {
            var a = c.L.Zelle(raum.I0, raum.J0); var e = c.L.Zelle(raum.I1, raum.J1);
            int x0 = Math.Min(a.x, e.x), x1 = Math.Max(a.x, e.x), z0 = Math.Min(a.z, e.z), z1 = Math.Max(a.z, e.z);
            float fy = c.Y(s);
            bool Ok(int x, int z) => x >= x0 && x <= x1 && z >= z0 && z <= z1 && FloorOk(c, x, z, s) && !used.Contains((x, z, s));
            // S16 Bodenbelag je Raumart (dünne Lage auf der Platte, je Zeilenlauf mit Boden), S17 Deckenlampe (zerstört/Ruine teils heruntergefallen)
            var (belag, bm) = raum.Art switch
            {
                "Kueche" or "OP" or "Behandlung" or "Apotheke" or "Notaufnahme" or "Umkleide" or "Bad" or "Dusche" or "Labor" => ("Fliesen", Mat.Plaster),
                "Buero" or "Archiv" or "Klasse" or "Aula" or "Lehrer" or "Turnhalle" or "Schlafen" or "Schlafsaal" or "Aufenthalt" or "Stube" => (r.Chance(0.5) ? "Dielen" : "Teppichboden", r.Chance(0.5) ? Mat.Wood : Mat.Carpet),
                "Krankenzimmer" or "Station" => ("Linoleum", Mat.Carpet),
                _ => (null, Mat.Wood),
            };
            if (belag != null && (p.State != PoiState.Ruine || r.Chance(0.5)))
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        bool Boden(int xx) => xx <= x1 && p.Cells.TryGetValue((xx, (int)fy - 1, z), out var u) && (u.Shape == BShape.Block || u.Shape == BShape.Platte) && !c.Treppe.Contains((xx, (int)fy, z)) && !c.Luft.Contains((xx, z, s));
                        if (!Boden(x)) continue;
                        int xe = x; while (Boden(xe + 1)) xe++;
                        p.Props.Add((new Vector3((x + xe + 1) / 2f, fy + 0.008f, z + 0.5f), new Vector3(xe - x + 1, 0.016f, 1f), belag, bm));
                        x = xe;
                    }
            if (raum.Art is not ("Treppe" or "Halle"))
            {
                int lx = (x0 + x1) / 2, lz = (z0 + z1) / 2;
                bool decke = p.Cells.ContainsKey((lx, (int)fy + G - 1, lz));
                if (decke && (p.State == PoiState.Intakt || r.Chance(0.5)))
                    p.Deko.Add((new Vector3(lx + 0.5f, fy + G - 1, lz + 0.5f), new Vector2(0, 1), "m:haengeleuchte"));   // Musterhaus-Leuchte am Deckenpunkt (S17)
                else if (p.State != PoiState.Intakt && FloorOk(c, lx, lz, s))
                    p.Props.Add((new Vector3(lx + 0.5f, fy + 0.04f, lz + 0.5f), new Vector3(0.5f, 0.08f, 0.5f), "Lampe", Mat.Steel));
            }
            // Wandzellen des Raums (Rand), mit Richtung zur Wand
            var rim = new List<(int x, int z, int bx, int bz)>();
            for (int x = x0; x <= x1; x++) { rim.Add((x, z0, 0, -1)); rim.Add((x, z1, 0, 1)); }
            for (int z = z0 + 1; z < z1; z++) { rim.Add((x0, z, -1, 0)); rim.Add((x1, z, 1, 0)); }
            rim = rim.OrderBy(_ => r.Next()).ToList();
            // Möbel im 7-Days-Blockraster (BAUANLEITUNG §9, docs/MOEBEL_RASTER.md): nb Zellen entlang der Wand, nt Zellen tief, Zellen ab der
            // Wandfläche (Raumrand x0 − 0,375), Rückseite 2 cm vor der Wand (S-Stellung), Mitte entlang der Wand auf Zellmitte/-grenze.
            // Modell aus assets/moebel_muster (nur Teile ohne P1 laut Raster-Prüfung), sonst Platzhalter aus PoiFurniture in Rastermaß.
            // Hohe Teile (h > 1) nie vor Fenstern; nie vor Türen (Frei/DoorCell); Breite der Reihenmöbel genau nb,00 m.
            const float Fuge = 0.02f;
            bool FensterVor(int x, int z, int bx, int bz) => c.Ops.TryGetValue((x + bx, z + bz, s), out var wo) && wo is Op.Fenster or Op.Schaufenster or Op.Tuer or Op.Doppeltuer or Op.Durchgang or Op.Gittertuer;
            bool Modell(string m) => m != null && ResourceLoader.Exists($"res://assets/moebel_muster/{m}.glb");
            (Vector2 mitte, Vector2 front)? Stelle(string modell, string box, int nb, int nt, float tiefe, float breite, float h, Mat mat = Mat.Wood)
            {
                foreach (var (x, z, bx, bz) in rim)
                {
                    int ax = bz != 0 ? 1 : 0, az = bx != 0 ? 1 : 0;   // Richtung entlang der Wand
                    var zellen = new List<(int, int)>();
                    bool ok = true;
                    for (int k = 0; k < nb && ok; k++)
                        for (int d = 0; d < nt && ok; d++)
                        {
                            int cx = x + ax * k - bx * d, cz = z + az * k - bz * d;
                            if (!Ok(cx, cz) || (d == 0 && h > 1f && FensterVor(cx, cz, bx, bz)) || (d == 0 && FensterVor(cx, cz, bx, bz) && c.Ops[(cx + bx, cz + bz, s)] is not (Op.Fenster or Op.Schaufenster))) ok = false;
                            else zellen.Add((cx, cz));
                        }
                    if (!ok) continue;
                    if (!r.Chance(keep)) { foreach (var q in zellen) used.Add((q.Item1, q.Item2, s)); return null; }
                    foreach (var q in zellen) used.Add((q.Item1, q.Item2, s));
                    var wandN = new Vector2(bx, bz); var front = -wandN; var along = new Vector2(ax, az);
                    // Wandfläche: Zellmitte + 0,5 + 0,375 Richtung Wand (Wand ¼ m auf der Nachbarzellmitte)
                    var face = new Vector2(x + 0.5f, z + 0.5f) + wandN * 0.875f;
                    var mitte = face - wandN * (Fuge + tiefe / 2) + along * ((nb - 1) / 2f);
                    if (Modell(modell)) p.Deko.Add((new Vector3(mitte.X, fy, mitte.Y), front, "m:" + modell));
                    else
                    {
                        var size = bx != 0 ? new Vector2(tiefe, breite) : new Vector2(breite, tiefe);
                        foreach (var (pc, sz, m) in PoiFurniture.Parts(new Furniture(new Rect2(mitte - size / 2, size), h, box), rect, fy, p.State == PoiState.Intakt)) p.Props.Add((pc, sz, box, m));
                    }
                    return (mitte, front);
                }
                return null;
            }
            void Moebel(string modell, string box, int nb, int nt, float tiefe, float breite, float h, int n, bool stuhl = false)
            {
                for (int i = 0; i < n; i++)
                {
                    var st = Stelle(modell, box, nb, nt, tiefe, breite, h);
                    if (st is not { } q || !stuhl) continue;
                    // Stuhl 1 × 1 in der nächsten Zelle vor dem Tisch, Blick zum Tisch
                    var at = q.mitte + q.front * (tiefe / 2 + 0.3f);
                    int cx = (int)MathF.Floor(at.X), cz = (int)MathF.Floor(at.Y);
                    if (!Ok(cx, cz)) continue;
                    used.Add((cx, cz, s));
                    if (p.State == PoiState.Intakt || r.Chance(0.6))
                        p.Deko.Add((new Vector3(at.X, fy, at.Y), -q.front, r.Chance(0.3) && p.State != PoiState.Intakt ? "m:stuhl_holz_alt:90:0" : r.Chance(0.5) ? "m:stuhl_holz_alt" : "m:stuhl_holz_weiss"));
                }
            }
            // Reihen frei im Raum (Klassen, Aula): Tisch 1 × 1 mit Stuhl dahinter bzw. nur Stühle, Blick zur Stirnwand (z0-Seite), Gang an den Wänden
            void Reihen(bool tische)
            {
                for (int z = z0 + 1; z <= z1 - 1; z += 2)
                    for (int x = x0 + 1; x <= x1 - 1; x++)
                    {
                        if (!Ok(x, z) || !Ok(x, z + 1) || (x - x0) % 3 == 0) continue;
                        if (!r.Chance(keep)) continue;
                        used.Add((x, z, s)); used.Add((x, z + 1, s));
                        if (tische) p.Deko.Add((new Vector3(x + 0.5f, fy, z + 0.5f), new Vector2(0, 1), "m:tisch_2"));
                        p.Deko.Add((new Vector3(x + 0.5f, fy, z + (tische ? 1.5f : 0.5f)), new Vector2(0, -1), p.State != PoiState.Intakt && r.Chance(0.25) ? "m:stuhl_holz_alt:90:0" : "m:stuhl_holz_weiss"));
                    }
            }
            void Kiste(string table)
            {
                // fab_kisten: ebener Boden, 1,5 × 1,5 m frei → mittlere Zelle mit freien Nachbarn
                foreach (var (x, z, bx, bz) in rim)
                {
                    int ix = x - bx, iz = z - bz;
                    if (!Ok(x, z) || !Ok(ix, iz)) continue;
                    used.Add((x, z, s)); used.Add((ix, iz, s));
                    p.ExtraCrates.Add((new Vector3(x + 0.5f, fy, z + 0.5f), table));
                    return;
                }
            }
            // Möblierung je Raumart (S13/S14), Maße nach MOEBEL_RASTER: Theke/Unterschrank/Spind/Regal 1,00 breit (Reihe), Schrank/Spind hoch 1 × 1 (2 Zellen hoch),
            // Büroregal 2 × 1, Werkbank 2 × 1, Bett/Krankenbett/Etagenbett 1 × 2, Schreibtisch/Esstisch 2 × 1, Stuhl/Nachttisch/Sessel 1 × 1, Sofa 3 × 1
            switch (raum.Art)
            {
                case "Wache":
                    Moebel(null, "Theke", 1, 1, 0.6f, 1f, 1.05f, 3); Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1, true); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 1); Kiste("polizei"); break;
                case "Buero":
                    Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1 + r.Int(0, 2), true); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 2); Moebel(null, "Regal", 1, 1, 0.4f, 1f, 1.8f, 1);
                    Moebel("kommode_1", null, 1, 1, 0.45f, 0.86f, 1.03f, 1); if (r.Chance(0.5)) Kiste(c.Bau.BueroTabelle); break;
                case "Zelle":
                    Moebel(null, "Bett", 1, 2, 0.95f, 1f, 0.45f, 1); Moebel("wc", null, 1, 1, 0.7f, 0.5f, 0.8f, 1); break;
                case "Waffen":
                    Moebel(null, "Waffenschrank", 1, 1, 0.6f, 1f, 1.95f, 2); Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 1); Kiste("waffenschrank"); if (raum.End) Kiste("polizei"); break;
                case "Umkleide":
                    Moebel(null, "Spinde", 1, 1, 0.5f, 1f, 1.95f, 4); Moebel("bank_holz", null, 1, 1, 0.29f, 1.02f, 0.46f, 1); break;
                case "Archiv":
                    Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 3); Kiste("polizei"); break;
                case "Halle":
                    Moebel(null, "Werkbank", 2, 1, 0.8f, 2f, 0.9f, 2); Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 2); Kiste("werkstatt"); break;
                case "Klasse":
                    Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1, true); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 1); Reihen(true); if (r.Chance(0.5)) Kiste("schule"); break;
                case "Labor":
                    Moebel(null, "Werkbank", 2, 1, 0.8f, 2f, 0.9f, 3); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 2); Moebel("waschtisch", null, 1, 1, 0.55f, 0.6f, 0.8f, 1); if (!raum.End) Kiste("schule_labor"); break;
                case "Turnhalle":
                    Moebel("bank_holz", null, 1, 1, 0.29f, 1.02f, 0.46f, 6); Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 2); Kiste("lager"); break;
                case "Aula":
                    Moebel("esstisch", null, 2, 1, 0.9f, 1.6f, 0.75f, 1); Reihen(false); break;
                case "Schlafsaal" or "Stube":
                    Moebel(null, "Etagenbett", 1, 2, 0.95f, 1f, 1.75f, 6); Moebel(null, "Spinde", 1, 1, 0.5f, 1f, 1.95f, 3); if (c.Bau.EndTabelle == "feuerwehr") Kiste("feuerwehr"); break;
                case "Aufenthalt":
                    Moebel("esstisch", null, 2, 1, 0.9f, 1.6f, 0.75f, 2, true); Moebel("sofa_stoff", null, 3, 1, 1.01f, 2.53f, 1.1f, 1); Moebel("sessel_alt", null, 1, 1, 0.68f, 0.75f, 1.03f, 1);
                    Moebel("kuehlschrank_alt", null, 1, 1, 0.74f, 0.65f, 1.75f, 1); break;
                case "Geraete":
                    Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 4); Moebel(null, "Werkbank", 2, 1, 0.8f, 2f, 0.9f, 1); Kiste("werkstatt"); break;
                case "Lager":
                    Moebel(null, "Regal", 2, 1, 0.5f, 2f, 1.9f, 3); Kiste("lager"); break;
                case "Krankenzimmer":
                    for (int k = 0, nb2 = 2 + r.Int(0, 2); k < nb2; k++) { Moebel(null, "Krankenbett", 1, 2, 0.95f, 1f, 0.6f, 1); Moebel("nachttisch_3s", null, 1, 1, 0.45f, 0.5f, 0.6f, 1); }
                    Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 1); Moebel("waschtisch", null, 1, 1, 0.55f, 0.6f, 0.8f, 1); break;
                case "Station":
                    Moebel(null, "Theke", 1, 1, 0.6f, 1f, 1.05f, 2); Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1, true); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 2);
                    if (r.Chance(0.5)) Kiste("krankenhaus_apotheke"); break;
                case "Apotheke":
                    Moebel(null, "Regal", 1, 1, 0.4f, 1f, 1.9f, 5); Moebel(null, "Theke", 1, 1, 0.6f, 1f, 1.05f, 2); Kiste("krankenhaus_apotheke"); break;
                case "OP":
                    Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 3); Moebel(null, "Werkbank", 1, 1, 0.6f, 1f, 0.9f, 1); Moebel("waschtisch", null, 1, 1, 0.55f, 0.6f, 0.8f, 1);
                    { int ox = (x0 + x1) / 2, oz = (z0 + z1) / 2; if (Ok(ox, oz) && Ok(ox, oz + 1)) { used.Add((ox, oz, s)); used.Add((ox, oz + 1, s)); foreach (var (pc, sz, m) in PoiFurniture.Parts(new Furniture(new Rect2(ox + 0.05f, oz + 0.05f, 0.9f, 1.9f), 0.9f, "OP-Tisch"), rect, fy, true)) p.Props.Add((pc, sz, "OP-Tisch", m)); } }
                    break;
                case "Behandlung":
                    Moebel(null, "Krankenbett", 1, 2, 0.95f, 1f, 0.7f, 1); Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 2); Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1, true);
                    if (r.Chance(0.4)) Kiste("krankenhaus"); break;
                case "Notaufnahme":
                    Moebel("bank_holz", null, 1, 1, 0.29f, 1.02f, 0.46f, 4); Moebel(null, "Theke", 1, 1, 0.6f, 1f, 1.05f, 2); Moebel(null, "Krankenbett", 1, 2, 0.95f, 1f, 0.7f, 2); break;
                case "Kueche":
                    Moebel("kuehlschrank_alt", null, 1, 1, 0.74f, 0.65f, 1.75f, 1); Moebel(null, "Unterschrank", 1, 1, 0.6f, 1f, 0.9f, 3); Moebel("ofen_alt_1", null, 1, 1, 0.47f, 0.43f, 0.83f, 1);
                    Moebel("esstisch", null, 2, 1, 0.9f, 1.6f, 0.75f, 1, true); Kiste("kueche"); break;
                case "Eingang":   // Empfang mit Theke, Wartebänke, Automat
                    Moebel(null, "Theke", 1, 1, 0.6f, 1f, 1.05f, 3); Moebel("bank_holz", null, 1, 1, 0.29f, 1.02f, 0.46f, 3); Moebel(null, "Automat", 1, 1, 0.8f, 1f, 1.8f, 1); break;
                case "Flur":
                    Moebel("bank_holz", null, 1, 1, 0.29f, 1.02f, 0.46f, 1);
                    if (c.B.Kind == BuildingKind.School) Moebel(null, "Spinde", 1, 1, 0.5f, 1f, 1.95f, 4);
                    break;
                case "Funk":
                    if (raum.End) Kiste(c.Bau.EndTabelle);   // Endraum zuerst: der kleine Funkraum ist sonst voll
                    Moebel("schreibtisch_2", null, 2, 1, 0.7f, 1.35f, 0.81f, 1, true); Moebel(null, "Regal", 1, 1, 0.4f, 1f, 1.9f, 1); break;
                case "Schachthalle" or "Windfang" or "Turm":
                    Moebel(null, "Regal", 1, 1, 0.4f, 1f, 1.9f, 2); Moebel(null, "Etagenbett", 1, 2, 0.95f, 1f, 1.75f, 1); break;
            }
            // S14: kein Raum nur mit Kiste – ab 12 m² ein hoher Schrank und eine Kommode bzw. ein Sessel zusätzlich
            if ((x1 - x0 + 1) * (z1 - z0 + 1) >= 12 && !raum.End && raum.Art is not ("Treppe" or "Halle" or "Flur" or "Zelle" or "Haftflur" or "Galerie"))
            {
                Moebel(null, "Schrank", 1, 1, 0.6f, 1f, 1.95f, 1);
                if (r.Chance(0.5)) Moebel("kommode_1", null, 1, 1, 0.45f, 0.86f, 1.03f, 1); else Moebel("sessel_alt", null, 1, 1, 0.68f, 0.75f, 1.03f, 1);
            }
            if (raum.End && raum.Art is not ("Waffen" or "Funk")) Kiste(c.Bau.EndTabelle);
            if (p.State == PoiState.Intakt && raum.Art != "Treppe") Flucht(c, r, x0, z0, x1, z1, s, used);
        }
        Streugut(c, used);
        Tueren(c);
        UmfeldGross(c);
    }

    /// <summary>Gegen „steril“ (POI-Designer GEGEN_STERIL.md, Lord 8.12. 18:27, Vorbild 7 Days): vernagelte Erdgeschossfenster (S6), Sandsackwall und
    /// Barrikade am Haupteingang bei Polizei/Krankenhaus/Militär/Bunker, Paletten, Fässer und Holzstapel an den Wänden bis zur Mindestzahl S1
    /// (intakt 8, zerstört 12, Ruine 15), Gitterzaun mit Lücken an Seiten und Rückseite des Lots (S2), Krankenhaus: Liegen und Sauerstoffflaschen im Flur.</summary>
    private static void UmfeldGross(Ctx c)
    {
        var p = c.P;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 31, 0x5A4D5));
        var dirs = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) };
        (int, int)? Aus(int x, int z, int s) { foreach (var d in dirs) if (!c.Fp[s].Contains((x + d.Item1, z + d.Item2))) return d; return null; }
        var frei = new HashSet<(int, int)>();
        foreach (var ((x, z, s), op) in c.Ops)
            if (s == 0 && op is Op.Tuer or Op.Doppeltuer or Op.Tor or Op.TorOben or Op.Durchgang or Op.Gittertuer)
                for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) frei.Add((x + dx, z + dz));
        bool Platz(Vector2 at) => !frei.Contains(((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)))
            && !c.Fp[0].Contains(((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y)))
            && !p.Cells.ContainsKey(((int)MathF.Floor(at.X), p.Yg - 1, (int)MathF.Floor(at.Y))) && !p.Cells.ContainsKey(((int)MathF.Floor(at.X), p.Yg, (int)MathF.Floor(at.Y)))
            && (c.B.Lot.Size == Vector2.Zero || c.B.Lot.Grow(-0.6f).HasPoint(at));
        float G(Vector2 at) => Boden(c, (int)MathF.Floor(at.X), (int)MathF.Floor(at.Y));
        int teile = 0;
        void Prop(Vector2 at, float y, Vector3 sz, string name, Mat m) { p.Props.Add((new Vector3(at.X, y + sz.Y / 2, at.Y), sz, name, m)); }

        // S6: Erdgeschossfenster mit Brettern vernagelt (außen, drei Bretter quer), intakt jedes vierte, zerstört jedes zweite; Ruine: leere Rahmen
        if (p.State != PoiState.Ruine)
            foreach (var ((x, z, s), op) in c.Ops.OrderBy(k => k.Key))
            {
                if (s != 0 || op != Op.Fenster || !c.Aussen[0].Contains((x, z)) || !p.Cells.ContainsKey((x, c.Y(0) + 1, z))) continue;
                if (!r.Chance(p.State == PoiState.Intakt ? 0.25 : 0.5)) continue;
                if (Aus(x, z, 0) is not { } o) continue;
                bool alongX = o.Item1 == 0;
                var mid = new Vector2(x + 0.5f + o.Item1 * 0.56f, z + 0.5f + o.Item2 * 0.56f);
                int nb = r.Int(2, 4);
                for (int k = 0; k < nb; k++)
                {
                    float h = c.Y(0) + 1.12f + k * (0.76f / nb) + r.Range(-0.04f, 0.04f);
                    float len = r.Range(1.05f, 1.25f);
                    var at = mid + (alongX ? new Vector2(r.Range(-0.08f, 0.08f), 0) : new Vector2(0, r.Range(-0.08f, 0.08f)));
                    p.Props.Add((new Vector3(at.X, h, at.Y), alongX ? new Vector3(len, 0.16f, 0.025f) : new Vector3(0.025f, 0.16f, len), "Brett", Mat.Wood));
                }
            }

        // Haupteingang: erste Doppeltür (sonst Tür) im Erdgeschoss auf der Straßenseite
        var haupt = c.Ops.Where(kv => kv.Key.s == 0 && kv.Value is Op.Doppeltuer or Op.Tuer && c.Aussen[0].Contains((kv.Key.x, kv.Key.z)))
            .OrderBy(kv => kv.Value == Op.Doppeltuer ? 0 : 1).ThenBy(kv => kv.Key).Select(kv => ((int, int)?)(kv.Key.x, kv.Key.z)).FirstOrDefault();
        bool wall = c.B.Kind is BuildingKind.Police or BuildingKind.Hospital or BuildingKind.MilitaryBase or BuildingKind.BunkerTop or BuildingKind.Prison;
        if (haupt is { } hd && Aus(hd.Item1, hd.Item2, 0) is { } ho && wall && p.State != PoiState.Ruine)
        {
            // Sandsackwall links und rechts vom Zugang, 3 m vor der Wand, 2–3 Lagen; der Weg zur Tür bleibt 2 m frei
            var n = new Vector2(ho.Item1, ho.Item2); var t = new Vector2(-ho.Item2, ho.Item1);
            var basis = new Vector2(hd.Item1 + 0.5f, hd.Item2 + 0.5f) + n * 2.7f;
            foreach (int seite in new[] { -1, 1 })
            {
                int lagen = p.State == PoiState.Intakt ? 3 : r.Int(1, 3);
                for (int k = 0; k < 4; k++)
                {
                    var at = basis + t * seite * (1.6f + k * 0.75f);
                    if (!Platz(at) && c.B.Lot.Size != Vector2.Zero && !c.B.Lot.HasPoint(at)) continue;
                    float y = G(at);
                    for (int l = 0; l < lagen - (k == 3 ? 1 : 0); l++)
                    {
                        var sz = ho.Item1 == 0 ? new Vector3(0.72f, 0.2f, 0.42f) : new Vector3(0.42f, 0.2f, 0.72f);
                        var off = t * seite * (l % 2 == 1 ? 0.36f : 0f);
                        p.Props.Add((new Vector3(at.X + off.X, y + 0.1f + l * 0.2f, at.Y + off.Y), sz, "Sandsack", Mat.Carpet));
                    }
                    teile++;
                }
            }
            // umgestürzte Absperrung (Holzbock) quer vor dem Wall
            var bk = basis + n * 1.2f + t * r.Range(-1.5f, 1.5f);
            if (Platz(bk)) { Prop(bk, G(bk), ho.Item1 == 0 ? new Vector3(1.8f, 0.12f, 0.6f) : new Vector3(0.6f, 0.12f, 1.8f), "Absperrung", Mat.Wood); teile++; }
        }

        // Panzersperren (drei gekreuzte Stahlträger) und Spanische Reiter aus Holz im Lot: Vorbild 7 Days/Zielbilder (Straßensperren um Polizei,
        // Krankenhaus, Militär, Gefängnis, Bunker); nie vor Türen und Toren
        if (wall || r.Chance(0.4))
        {
            int nSp = (wall ? r.Int(4, 9) : r.Int(2, 4)) + (p.State == PoiState.Intakt ? 0 : 2);
            var aussen = c.Aussen[0].OrderBy(k => k).ToList();
            for (int v = 0; v < nSp * 8 && nSp > 0 && aussen.Count > 0; v++)
            {
                var (x, z) = aussen[r.Int(0, aussen.Count)];
                if (Aus(x, z, 0) is not { } o) continue;
                var at = new Vector2(x + 0.5f + o.Item1 * r.Range(3.2f, 6f), z + 0.5f + o.Item2 * r.Range(3.2f, 6f)) + new Vector2(r.Range(-1f, 1f), r.Range(-1f, 1f));
                if (!Platz(at)) continue;
                float y = G(at);
                if (r.Chance(0.6))
                {
                    float l = 1.5f, d = 0.14f;   // Igel: Träger in drei Achsen, unten eingesunken
                    p.Props.Add((new Vector3(at.X, y + 0.55f, at.Y), new Vector3(l, d, d), "Panzersperre", Mat.Steel));
                    p.Props.Add((new Vector3(at.X, y + 0.55f, at.Y), new Vector3(d, l * 0.75f, d), "Panzersperre", Mat.Steel));
                    p.Props.Add((new Vector3(at.X, y + 0.55f, at.Y), new Vector3(d, d, l), "Panzersperre", Mat.Steel));
                }
                else
                {
                    bool ax = o.Item1 == 0;   // Spanischer Reiter: Längsbalken, Querhölzer
                    p.Props.Add((new Vector3(at.X, y + 0.55f, at.Y), ax ? new Vector3(2.6f, 0.16f, 0.16f) : new Vector3(0.16f, 0.16f, 2.6f), "Reiter", Mat.Wood));
                    for (int q = -1; q <= 1; q++)
                    {
                        var qa = at + (ax ? new Vector2(q * 1.0f, 0) : new Vector2(0, q * 1.0f));
                        p.Props.Add((new Vector3(qa.X, y + 0.55f, qa.Y), ax ? new Vector3(0.1f, 1.1f, 0.1f) : new Vector3(0.1f, 1.1f, 0.1f), "Reiter", Mat.Wood));
                        p.Props.Add((new Vector3(qa.X, y + 0.55f, qa.Y), ax ? new Vector3(0.1f, 0.1f, 1.2f) : new Vector3(1.2f, 0.1f, 0.1f), "Reiter", Mat.Wood));
                    }
                }
                teile++; nSp--;
            }
        }

        // S1: Paletten, Fässer, Holzstapel und Schutthaufen an den Außenwänden bis zur Mindestzahl
        int soll = p.State switch { PoiState.Ruine => 15, PoiState.Zerstoert => 12, _ => 8 } + c.Fp[0].Count / 120;
        var wand = c.Aussen[0].Where(k => !c.Ops.ContainsKey((k.x, k.z, 0)) || c.Ops[(k.x, k.z, 0)] is Op.Fenster or Op.KeinFenster).OrderBy(k => k).ToList();
        for (int v = 0; v < soll * 6 && teile < soll && wand.Count > 0; v++)
        {
            var (x, z) = wand[r.Int(0, wand.Count)];
            if (Aus(x, z, 0) is not { } o) continue;
            var at = new Vector2(x + 0.5f + o.Item1 * r.Range(1.0f, 1.6f), z + 0.5f + o.Item2 * r.Range(1.0f, 1.6f));
            if (!Platz(at)) continue;
            float y = G(at);
            bool ax = o.Item1 == 0;
            switch (r.Int(0, 5))
            {
                case 0:   // Palette, manchmal gestapelt oder hochkant an die Wand gelehnt
                    if (r.Chance(0.4)) Prop(at - new Vector2(o.Item1, o.Item2) * 0.35f, y, ax ? new Vector3(1.2f, 0.8f, 0.14f) : new Vector3(0.14f, 0.8f, 1.2f), "Palette", Mat.Wood);
                    else for (int k = 0, nk = r.Int(1, 4); k < nk; k++) Prop(at, y + k * 0.14f, ax ? new Vector3(1.2f, 0.14f, 0.8f) : new Vector3(0.8f, 0.14f, 1.2f), "Palette", Mat.Wood);
                    break;
                case 1:   // Fässer, eines umgekippt
                    Prop(at, y, new Vector3(0.58f, 0.88f, 0.58f), "Fass", Mat.Steel);
                    if (r.Chance(0.5)) { var b2 = at + (ax ? new Vector2(0.9f, 0.1f) : new Vector2(0.1f, 0.9f)); if (Platz(b2)) Prop(b2, G(b2), ax ? new Vector3(0.88f, 0.58f, 0.58f) : new Vector3(0.58f, 0.58f, 0.88f), "Fass", Mat.Steel); }
                    break;
                case 2:   // Bretterstapel
                    for (int k = 0, nk = r.Int(3, 7); k < nk; k++) Prop(at + (ax ? new Vector2(r.Range(-0.1f, 0.1f), 0) : new Vector2(0, r.Range(-0.1f, 0.1f))), y + k * 0.03f, ax ? new Vector3(2.0f, 0.03f, 0.2f) : new Vector3(0.2f, 0.03f, 2.0f), "Brett", Mat.Wood);
                    break;
                case 3:   // Müllcontainer bzw. Tonne
                    Prop(at, y, ax ? new Vector3(1.8f, 1.2f, 1.0f) : new Vector3(1.0f, 1.2f, 1.8f), "Container", Mat.Steel);
                    break;
                default:  // Schutthaufen aus Ziegelbrocken
                    for (int k = 0, nk = r.Int(3, 6); k < nk; k++)
                    {
                        var q = at + new Vector2(r.Range(-0.5f, 0.5f), r.Range(-0.5f, 0.5f));
                        Prop(q, y, new Vector3(r.Range(0.2f, 0.45f), r.Range(0.1f, 0.3f), r.Range(0.2f, 0.45f)), "Brocken", r.Chance(0.6) ? Mat.Brick : Mat.Concrete);
                    }
                    break;
            }
            teile++;
        }

        // Krankenhaus: Liegen und Sauerstoffflaschen im Flur (an der Wand, Mitte frei)
        if (c.B.Kind == BuildingKind.Hospital && p.State != PoiState.Ruine)
            foreach (var (rect, s, raum) in c.Raeume.Where(q => q.raum.Art == "Flur"))
            {
                bool lx = rect.Size.X >= rect.Size.Y;
                int n = (int)(MathF.Max(rect.Size.X, rect.Size.Y) / 8f);
                for (int k = 0; k < n; k++)
                {
                    var at = lx ? new Vector2(rect.Position.X + r.Range(1.5f, rect.Size.X - 1.5f), rect.Position.Y + 0.45f) : new Vector2(rect.Position.X + 0.45f, rect.Position.Y + r.Range(1.5f, rect.Size.Y - 1.5f));
                    if (r.Chance(0.5)) at = lx ? new Vector2(at.X, rect.End.Y - 0.45f) : new Vector2(rect.End.X - 0.45f, at.Y);
                    var cell = ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), s);
                    if (!FloorOk(c, cell.Item1, cell.Item2, s) || c.Frei.Contains(cell)) continue;
                    float y = c.Y(s);
                    if (r.Chance(0.6)) p.Props.Add((new Vector3(at.X, y + 0.35f, at.Y), lx ? new Vector3(1.9f, 0.7f, 0.6f) : new Vector3(0.6f, 0.7f, 1.9f), "Liege", Mat.Steel));
                    else p.Props.Add((new Vector3(at.X, y + 0.6f, at.Y), new Vector3(0.2f, 1.2f, 0.2f), "Sauerstoff", Mat.Steel));
                }
            }

        // S3 Plattenweg zur Straße (gemeinsamer Baustein des POI-Designers), S8 Bewuchs-Anker am Sockel jeder Fassade alle 6–9 m, Efeu an 30 % (zerstört 50 %)
        if (c.W.Cfg.AtLeast("ls-gen-3.1"))
        {
            var u = new LordSurvival.World.Umfeld.Ctx(c.W, c.B, p);
            LordSurvival.World.Umfeld.Path(u);
        }
        int abstand = 0;
        foreach (var (x, z) in c.Aussen[0].OrderBy(k => k))
        {
            if (--abstand > 0 || Aus(x, z, 0) is not { } o || c.Ops.ContainsKey((x, z, 0)) && c.Ops[(x, z, 0)] is not (Op.Fenster or Op.KeinFenster)) continue;
            var at = new Vector2(x + 0.5f + o.Item1 * 0.95f, z + 0.5f + o.Item2 * 0.95f);
            if (!Platz(at)) continue;
            p.Deko.Add((new Vector3(at.X, G(at), at.Y), new Vector2(o.Item1, o.Item2), "busch_sockel"));
            if (r.Chance(p.State == PoiState.Intakt ? 0.3 : 0.5)) p.Deko.Add((new Vector3(at.X - o.Item1 * 0.4f, p.Yg, at.Y - o.Item2 * 0.4f), new Vector2(o.Item1, o.Item2), "efeu_wand"));
            abstand = r.Int(6, 10);
        }
        if (p.State != PoiState.Intakt) p.Deko.Add((new Vector3(c.B.Center.X, c.Y(c.S), c.B.Center.Y), Vector2.Up, "moos_dach"));

        // §7 Haustechnik (nur freigegebene Modelle, Ober-QS 9.12.): Klimageräte in Gruppen auf dem Flachdach, Satellitenschüssel, Zählerkasten neben dem Haupteingang.
        // Rinnen, Fallrohre, Blitzableiter, Solar folgen, sobald der Asset-Verteiler Modelle liefert (BAUANLEITUNG §7: bis dahin nichts nachbauen).
        if (p.State != PoiState.Ruine)
        {
            int sTop = c.S - 1, yR = c.Y(sTop + 1);
            var dach = c.Fp[sTop].Where(k => !c.Aussen[sTop].Contains(k) && p.Cells.TryGetValue((k.x, yR - 1, k.z), out var dc) && dc.Part == PoiBlocks.Part.Decke
                && !p.Cells.ContainsKey((k.x, yR, k.z)) && c.Fp[sTop].Contains((k.x + 1, k.z)) && c.Fp[sTop].Contains((k.x - 1, k.z))
                && c.Fp[sTop].Contains((k.x, k.z + 1)) && c.Fp[sTop].Contains((k.x, k.z - 1))).OrderBy(k => k).ToList();
            int gruppen = dach.Count > 0 ? Math.Max(1, Math.Min(4, dach.Count / 120 + r.Int(0, 2))) : 0;
            var belegt = new HashSet<(int, int)>();
            for (int g2 = 0; g2 < gruppen; g2++)
            {
                var (gx, gz) = dach[r.Int(0, dach.Count)];
                bool ax = r.Chance(0.5); var fr = ax ? new Vector2(0, r.Chance(0.5) ? 1 : -1) : new Vector2(r.Chance(0.5) ? 1 : -1, 0);
                for (int k = 0, nk = r.Int(2, 5); k < nk; k++)
                {
                    var q = ax ? (gx + k, gz) : (gx, gz + k);
                    if (!dach.Contains(q) || belegt.Contains(q)) break;
                    belegt.Add(q);
                    if (p.State == PoiState.Zerstoert && r.Chance(0.3)) continue;   // abgerissen
                    p.Deko.Add((new Vector3(q.Item1 + 0.5f, yR, q.Item2 + 0.5f), fr, "m:" + (p.State == PoiState.Intakt && r.Chance(0.6) ? "klima_wand" : "klima_wand_rost")));
                }
            }
            if (dach.Count > 0 && r.Chance(0.5))
            {
                var q = dach[r.Int(0, dach.Count)];
                if (!belegt.Contains(q)) p.Deko.Add((new Vector3(q.x + 0.5f, yR, q.z + 0.5f), new Vector2(0, 1), "m:sat_schuessel"));
            }
            if (haupt is { } hz2 && Aus(hz2.Item1, hz2.Item2, 0) is { } ozk)
            {
                // Zählerkasten 1,5 m über dem Fußboden an der Außenwand, eine Zelle neben dem Eingang (dort Wand ohne Öffnung)
                var t2 = new Vector2(-ozk.Item2, ozk.Item1);
                foreach (int sgn in new[] { 2, -2, 3, -3 })
                {
                    int wx = hz2.Item1 + (int)t2.X * sgn, wz = hz2.Item2 + (int)t2.Y * sgn;
                    if (!c.Aussen[0].Contains((wx, wz)) || c.Ops.ContainsKey((wx, wz, 0)) || !p.Cells.ContainsKey((wx, p.Yg + 1, wz))) continue;
                    var n2 = new Vector2(ozk.Item1, ozk.Item2);
                    var at = new Vector2(wx + 0.5f, wz + 0.5f) + n2 * (0.125f + 0.115f + 0.005f);
                    p.Deko.Add((new Vector3(at.X, p.Yg + 1.5f, at.Y), n2, "m:zaehlerkasten"));
                    break;
                }
            }
        }

        // S2: Gitterzaun 2 m an Seiten und Rückseite des Lots (nicht vorn), ein Drittel mit Lücken, zerstört/Ruine mehr Lücken
        if (c.Bau.Mauer == null && c.B.Lot.Size != Vector2.Zero && r.Chance(0.7))
        {
            var lot = c.B.Lot;
            int lx0 = (int)MathF.Round(lot.Position.X), lz0 = (int)MathF.Round(lot.Position.Y), lx1 = (int)MathF.Round(lot.End.X) - 1, lz1 = (int)MathF.Round(lot.End.Y) - 1;
            bool luecken = r.Chance(0.34) || p.State != PoiState.Intakt;
            double weg = p.State switch { PoiState.Ruine => 0.35, PoiState.Zerstoert => 0.15, _ => luecken ? 0.06 : 0 };
            int hz = p.State == PoiState.Intakt ? 2 : 1;
            var ring = new List<(int x, int z)>();
            for (int x = lx0; x <= lx1; x++) { ring.Add((x, lz0)); ring.Add((x, lz1)); }
            for (int z = lz0 + 1; z < lz1; z++) { ring.Add((lx0, z)); ring.Add((lx1, z)); }
            int side = c.B.DoorSide;
            bool Vorn(int x, int z) => side switch { 0 => z == lz0, 1 => x == lx1, 2 => z == lz1, _ => x == lx0 };
            var zaun = new HashSet<(int, int)>();
            foreach (var q in ring.Distinct().OrderBy(k => k))
            {
                if (Vorn(q.Item1, q.Item2) || frei.Contains(q) || c.Fp[0].Contains(q)) continue;
                if (p.Cells.ContainsKey((q.Item1, p.Yg - 1, q.Item2)) || p.Cells.ContainsKey((q.Item1, p.Yg, q.Item2))) continue;
                if (weg > 0 && r.Chance(weg)) { if (r.Chance(0.5)) continue; }
                zaun.Add(q);
            }
            bool N(int x, int z) => zaun.Contains((x, z));
            foreach (var (x, z) in zaun.OrderBy(k => k))
            {
                bool alongX = N(x - 1, z) || N(x + 1, z);
                bool ecke = alongX && (N(x, z - 1) || N(x, z + 1)) || (alongX ? !(N(x - 1, z) && N(x + 1, z)) : !(N(x, z - 1) && N(x, z + 1)));   // S-Anschluss: Pfosten an Ecken und an jedem Ende (Lücke, Tor)
                Put(p, x, p.Yg - 1, z, BShape.Block, PoiBlocks.PlinthMat, 0, PoiBlocks.Part.Fundament);
                Column(c, x, p.Yg - 1, z, PoiBlocks.PlinthMat);
                int h = weg > 0 && r.Chance(weg) ? 1 : hz;
                for (int y = p.Yg; y < p.Yg + h; y++) Put(p, x, y, z, ecke ? BShape.Saeule : Key("gi_8_m"), BMat.Stahl, alongX ? 0 : 1, PoiBlocks.Part.Gelaender);
            }
        }
    }

    /// <summary>Schläferplätze je Raum (Roadmap R28, POI-Designer 8.12.): ein Platz je angefangene 12 m² (höchstens 4), auf freien Bodenzellen;
    /// Art je Raum (Krankenhaus: Arzt in OP, Behandlung und Station, sonst Patient; Gefängnis: Wärter in der Verwaltung, Häftling sonst), leer = Gebäudeart.
    /// Ruine: keine Schläfer drinnen (Dach fehlt), zerstört: halb so viele.</summary>
    private static void Schlaefer(Ctx c)
    {
        var p = c.P;
        if (p.State == PoiState.Ruine) return;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 29, 0x51EE9));
        foreach (var (rect, s, raum) in c.Raeume)
        {
            if (raum.Art is "Treppe" or "Turm" or "Schleuse") continue;
            var a = c.L.Zelle(raum.I0, raum.J0); var e = c.L.Zelle(raum.I1, raum.J1);
            int x0 = Math.Min(a.x, e.x), x1 = Math.Max(a.x, e.x), z0 = Math.Min(a.z, e.z), z1 = Math.Max(a.z, e.z);
            int n = Math.Clamp(((x1 - x0 + 1) * (z1 - z0 + 1) + 11) / 12, 1, 4);
            if (p.State == PoiState.Zerstoert) n = (n + 1) / 2;
            string art = raum.Art switch
            {
                "OP" or "Behandlung" or "Station" => "arzt",
                "Wache" or "Buero" or "Waffen" or "Umkleide" when c.Bau.ZombieArt == "haeftling" => "polizist",
                _ => "",
            };
            var cells = new List<(int x, int z)>();
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (FloorOk(c, x, z, s)) cells.Add((x, z));
            for (int k = 0; k < n && cells.Count > 0; k++)
            {
                int idx = r.Int(0, cells.Count);
                var q = cells[idx]; cells.RemoveAt(idx);
                p.Sleepers.Add((new Vector3(q.x + 0.5f, c.Y(s), q.z + 0.5f), art));
            }
        }
    }

    /// <summary>Dichte von Müll und Streugut (Lord 8.12. 14:38, Zielbilder Z36/Z37): später aus WorldGen.DecayMap() (G-Kanal), bis dahin fester Wert je Zustand.</summary>
    public static float StreuDichte(PoiState st) => st switch { PoiState.Ruine => 0.9f, PoiState.Zerstoert => 0.75f, _ => 0.5f };

    /// <summary>Müll und Streugut (Zielbilder Z36/Z37): drinnen Papier, Kartons, Dosen, Flaschen, Laub vor Türen und in Ecken; draußen im Bauplatz um das Gebäude
    /// Müllsäcke, Kartons, Reifen, Flaschen, Laubflecken. Kleinkram ohne Kollision, Wege (Türen, Treppen, Stufen) bleiben frei.</summary>
    private static void Streugut(Ctx c, HashSet<(int, int, int)> used)
    {
        var p = c.P;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 23, 0x57AE0));
        float g = StreuDichte(p.State);
        void Stueck(Vector2 at, float y, bool draussen)
        {
            int k = r.Int(0, draussen ? 7 : 6);
            float yaw = r.Range(0f, 1f);
            Vector3 sz; string name; Mat m; float lift;
            switch (k)
            {
                case 0: sz = new Vector3(0.3f, 0.004f, 0.21f); name = "Papier"; m = Mat.Plaster; lift = 0.003f; break;
                case 1: sz = new Vector3(r.Range(0.3f, 0.5f), r.Range(0.2f, 0.35f), r.Range(0.25f, 0.4f)); name = "Karton"; m = Mat.Wood; lift = sz.Y / 2; break;
                case 2: sz = new Vector3(0.07f, 0.07f, 0.12f); name = "Dose"; m = Mat.Steel; lift = 0.035f; break;
                case 3: sz = new Vector3(0.08f, 0.08f, 0.26f); name = "Flasche"; m = Mat.Glass; lift = 0.04f; break;
                case 4: sz = new Vector3(r.Range(0.5f, 1.1f), 0.02f, r.Range(0.4f, 0.9f)); name = "Laub"; m = Mat.Carpet; lift = 0.01f; break;
                case 5: sz = new Vector3(0.5f, 0.45f, 0.45f); name = "Muellsack"; m = Mat.Roof; lift = 0.22f; break;
                default: sz = new Vector3(0.65f, 0.2f, 0.65f); name = "Reifen"; m = Mat.Roof; lift = 0.1f; break;
            }
            if (yaw > 0.5f) sz = new Vector3(sz.Z, sz.Y, sz.X);
            // Kleinkram ohne Kollision (Plan.Litter, POI-Designer 8.12.), Kartons, Säcke und Reifen als Hindernis
            if (name is "Papier" or "Dose" or "Flasche" or "Laub") p.Litter.Add((new Vector3(at.X, y + lift, at.Y), sz, name, m));
            else p.Props.Add((new Vector3(at.X, y + lift, at.Y), sz, name, m));
        }
        // drinnen: je Raum nach Fläche
        foreach (var (rect, s, raum) in c.Raeume)
        {
            var a = c.L.Zelle(raum.I0, raum.J0); var e = c.L.Zelle(raum.I1, raum.J1);
            int x0 = Math.Min(a.x, e.x), x1 = Math.Max(a.x, e.x), z0 = Math.Min(a.z, e.z), z1 = Math.Max(a.z, e.z);
            int n = (int)MathF.Round((x1 - x0 + 1) * (z1 - z0 + 1) * 0.12f * g);
            for (int k = 0; k < n; k++)
            {
                int x = r.Int(x0, x1 + 1), z = r.Int(z0, z1 + 1);
                if (!FloorOk(c, x, z, s) || used.Contains((x, z, s))) continue;
                Stueck(new Vector2(x + r.Range(0.2f, 0.8f), z + r.Range(0.2f, 0.8f)), c.Y(s), false);
            }
        }
        // draußen: Ring bis 4 m um das Erdgeschoss, nur im Bauplatz, nicht vor Türen/Toren, Stufen und Podest
        var fp = c.Fp[0];
        var ring = new List<(int x, int z)>();
        foreach (var (x, z) in fp)
            for (int dx = -4; dx <= 4; dx++)
                for (int dz = -4; dz <= 4; dz++)
                {
                    var q = (x + dx, z + dz);
                    if (fp.Contains(q) || p.Cells.ContainsKey((q.Item1, p.Yg - 1, q.Item2))) continue;
                    if (c.B.Lot.Size != Vector2.Zero && !c.B.Lot.HasPoint(new Vector2(q.Item1 + 0.5f, q.Item2 + 0.5f))) continue;
                    ring.Add(q);
                }
        ring = ring.Distinct().OrderBy(k => k).ToList();
        var frei = new HashSet<(int, int)>();
        foreach (var ((x, z, s), op) in c.Ops)
            if (s == 0 && op is Op.Tuer or Op.Doppeltuer or Op.Tor or Op.Durchgang)
                for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) frei.Add((x + dx, z + dz));
        int nOut = (int)MathF.Round(ring.Count * 0.06f * g);
        for (int k = 0; k < nOut && ring.Count > 0; k++)
        {
            var (x, z) = ring[r.Int(0, ring.Count)];
            if (frei.Contains((x, z))) continue;
            var at = new Vector2(x + r.Range(0.2f, 0.8f), z + r.Range(0.2f, 0.8f));
            Stueck(at, PoiBlocks.PreviewPlinth is float pp ? p.Yg - pp : c.W.Height(at.X, at.Y), true);
        }
    }

    /// <summary>Fluchtartig verlassen: Papiere, Akten und Kleidung am Boden, umgekippter Stuhl, Tasche.</summary>
    private static void Flucht(Ctx c, Rng r, int x0, int z0, int x1, int z1, int s, HashSet<(int, int, int)> used)
    {
        var p = c.P; float fy = c.Y(s);
        int n = r.Int(2, 6);
        for (int k = 0; k < n; k++)
        {
            int x = r.Int(x0, x1 + 1), z = r.Int(z0, z1 + 1);
            if (!FloorOk(c, x, z, s) || used.Contains((x, z, s))) continue;
            var at = new Vector2(x + r.Range(0.25f, 0.75f), z + r.Range(0.25f, 0.75f));
            switch (r.Int(0, 4))
            {
                case 0: p.Props.Add((new Vector3(at.X, fy + 0.003f, at.Y), r.Chance(0.5) ? new Vector3(0.3f, 0.004f, 0.21f) : new Vector3(0.21f, 0.004f, 0.3f), "Papier", Mat.Plaster)); break;
                case 1: p.Props.Add((new Vector3(at.X, fy + 0.02f, at.Y), new Vector3(0.32f, 0.04f, 0.25f), "Akte", Mat.Carpet)); break;
                case 2: p.Props.Add((new Vector3(at.X, fy + 0.015f, at.Y), new Vector3(r.Range(0.35f, 0.6f), 0.03f, r.Range(0.25f, 0.45f)), "Kleidung", Mat.Carpet)); break;
                default:
                    used.Add((x, z, s));
                    foreach (var (pc, sz, _) in PoiFurniture.FallenChair(new Vector3(at.X, fy, at.Y))) p.Props.Add((pc, sz, "Stuhl", Mat.Wood));
                    break;
            }
        }
    }

    /// <summary>Türblätter (1 × 2 Zellen) in Türöffnungen, Doppeltüren zweiflügelig; gut erhalten stehen sie offen (fluchtartig verlassen), zerstört fehlt die Hälfte, Ruine keine.</summary>
    private static bool Flur(Ctx c, (int x, int z) k, int s)
        => c.Raeume.Any(q => q.s == s && q.raum.Art is "Flur" or "Treppe" or "Halle" && q.rect.HasPoint(new Vector2(k.x + 0.5f, k.z + 0.5f)));

    private static bool FlurSeite(Ctx c, int x, int z, int s)
    {
        foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            if (c.Raeume.Any(q => q.s == s && q.raum.Art is "Flur" or "Treppe" or "Haftflur" or "Galerie" && q.rect.HasPoint(new Vector2(x + dx + 0.5f, z + dz + 0.5f)))) return true;
        return false;
    }

    private static void Tueren(Ctx c)
    {
        var p = c.P;
        if (p.State == PoiState.Ruine) return;
        var r = new Rng(Rng.Mix((ulong)c.B.HouseId + 5, 0xD0025));
        foreach (var ((x, z, s), op) in c.Ops.OrderBy(k => k.Key))
        {
            if (op is not (Op.Tuer or Op.Doppeltuer)) continue;
            int y = c.Y(s);
            // Sturz muss noch stehen, der Boden darunter auch
            if (!p.Cells.ContainsKey((x, y + 2, z)) || !p.Cells.ContainsKey((x, y - 1, z))) continue;
            if (p.State == PoiState.Zerstoert && r.Chance(0.5)) continue;
            bool wallX = p.Cells.ContainsKey((x - 1, y + 2, z)) && p.Cells.ContainsKey((x + 1, y + 2, z)) || c.Aussen[s].Contains((x - 1, z)) || c.Innen[s].Contains((x - 1, z)) || c.Ops.ContainsKey((x - 1, z, s)) || c.Ops.ContainsKey((x + 1, z, s));
            // Blatt schlägt nach innen auf (PoiBlocks.Build: outDir zeigt zur Seite, von der aus man eintritt): Außentür nach außen, Innentür zum Flur
            var n1 = wallX ? (x, z - 1) : (x - 1, z); var n2 = wallX ? (x, z + 1) : (x + 1, z);
            var outDir = wallX ? new Vector2(0, 1) : new Vector2(1, 0);
            bool f1 = c.Fp[s].Contains(n1), f2 = c.Fp[s].Contains(n2);
            if (f1 != f2) outDir = f1 ? -outDir : outDir;
            else if (Flur(c, n1, s) != Flur(c, n2, s)) outDir = Flur(c, n1, s) ? -outDir : outDir;
            p.Leaves.Add((new Vector2(x + 0.5f, z + 0.5f), outDir, y, p.State == PoiState.Intakt || r.Chance(0.3)));
        }
        Rolltore(c, r);
    }

    /// <summary>Rolltore (Ober-QS 8.12.): je Torgruppe (zusammenhängende Torzellen einer Wand) ein Wickelkasten innen unter dem Sturz und ein
    /// Stahlpanzer in der Laibung, je nach Zustand verschieden weit heruntergelassen (fluchtartig verlassen: nie ganz zu, lichte Durchfahrt ≥ 2 m).
    /// Requisiten heißen „Tor…“: Sie bleiben wie die Fassade bis 90 m sichtbar.</summary>
    private static void Rolltore(Ctx c, Rng r)
    {
        var p = c.P;
        var tore = c.Ops.Where(kv => kv.Key.s == 0 && kv.Value == Op.Tor && c.Aussen[0].Contains((kv.Key.x, kv.Key.z))).Select(kv => (kv.Key.x, kv.Key.z)).ToHashSet();
        var seen = new HashSet<(int, int)>();
        foreach (var t0 in tore.OrderBy(k => k))
        {
            if (!seen.Add(t0)) continue;
            var grp = new List<(int x, int z)> { t0 };
            for (int i = 0; i < grp.Count; i++)
                foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (grp[i].x + d.Item1, grp[i].z + d.Item2);
                    if (tore.Contains(n) && seen.Add(n)) grp.Add(n);
                }
            bool alongX = grp.Count > 1 ? grp.Select(g => g.z).Distinct().Count() == 1 : c.Aussen[0].Contains((t0.x - 1, t0.z)) || c.Aussen[0].Contains((t0.x + 1, t0.z));
            int h = c.Ops.TryGetValue((t0.x, t0.z, 1), out var o1) && o1 == Op.TorOben ? 4 : 3;
            float yTop = p.Yg + h;
            // heruntergelassen: Anteil der Torhöhe
            float low = p.State switch { PoiState.Intakt => r.Chance(0.4) ? 0.06f : r.Range(0.15f, 0.45f), PoiState.Zerstoert => r.Chance(0.5) ? 0.06f : r.Range(0.1f, 0.5f), _ => 0f };
            if (p.State == PoiState.Ruine) continue;
            foreach (var (x, z) in grp)
            {
                // innen = Seite mit Grundfläche hinter der Wand
                var inn = alongX ? (c.Fp[0].Contains((x, z + 1)) && !c.Aussen[0].Contains((x, z + 1)) ? new Vector2(0, 1) : new Vector2(0, -1))
                                 : (c.Fp[0].Contains((x + 1, z)) && !c.Aussen[0].Contains((x + 1, z)) ? new Vector2(1, 0) : new Vector2(-1, 0));
                var mid = new Vector2(x + 0.5f, z + 0.5f);
                Vector3 Size(float along, float hgt, float depth) => alongX ? new Vector3(along, hgt, depth) : new Vector3(depth, hgt, along);
                var kasten = mid + inn * 0.42f;
                p.Props.Add((new Vector3(kasten.X, yTop - 0.25f, kasten.Y), Size(1f, 0.5f, 0.45f), "Torkasten", Mat.Steel));
                float hp = low * h;
                var panzer = mid + inn * 0.2f;
                p.Props.Add((new Vector3(panzer.X, yTop - hp / 2f, panzer.Y), Size(1f, hp, 0.05f), "Torpanzer", Mat.Steel));
            }
        }
    }
}

/// <summary>Großbau-Daten im Building (Gegner-KI 8.12.): absolute Fußbodenhöhe je Geschoss, Räume, Verbindungen zwischen Geschossen.</summary>
public sealed class GrossbauDaten
{
    /// <summary>Werte im Laufraster: fest (Wand, Fenster, außerhalb), Boden, Durchgang/Tür in einer Wand, Treppe/Podest/Leiterschacht, kein Boden (Luftraum, Treppenloch).</summary>
    public const byte Fest = 0, Boden = 1, Durchgang = 2, Treppe = 3, KeinBoden = 4;
    public float[] StoreyY;
    /// <summary>Laufraster: Ursprung (Weltzelle X0, Z0), Breite W (x), Tiefe D (z); Walk[s·W·D + (z − Z0)·W + (x − X0)].</summary>
    public int X0, Z0, W, D;
    public byte[] Walk;
    /// <summary>Türen und Tore (Weltzelle x, z, Geschoss s), ohne offene Durchgänge.</summary>
    public readonly List<(int x, int z, int s)> Doors = new();
    public readonly List<SleepRoom> Rooms = new();
    public readonly List<StoreyLink> Links = new();
}

/// <summary>Raum eines Großbaus: begehbares Innenmaß ohne Wände (Weltkoordinaten x, z), Geschoss, Art, Endraum.</summary>
public struct SleepRoom { public Rect2 Rect; public byte Storey; public RoomKind Art; public string Name; public bool Endraum; }

/// <summary>Treppenlauf oder Leiterschacht von Geschoss Lower nach Lower + 1: Antritt unten, Austritt oben, Grundriss des Laufs/Schachts.</summary>
public struct StoreyLink { public Vector2 Foot, Exit; public Rect2 Rect; public byte Lower; public bool Ladder; }
