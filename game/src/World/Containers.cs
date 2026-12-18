using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.UI.Kit;
using LordSurvival.UI.Loot;

namespace LordSurvival.World;

/// <summary>Gespeicherter Inhalt einer Kiste: Beutekiste (Loot ≥ 0) oder eigene Lagerkiste (Station ≥ 0).</summary>
public sealed class ContainerRec
{
    public int Loot = -1;
    public int Station = -1;
    public string Name;
    public Dictionary<string, int> Items = new();
    public Dictionary<string, List<float[]>> Durables;
    /// <summary>Spieltag der ersten Füllung (für Beute-Wiederauffüllung, -1 = unbekannt).</summary>
    public float Day = -1f;
}

/// <summary>
/// Kisten und Behälter (Board V9, Master v18 Kapitel 06 Beute, 08 Lagerkisten, 12a Tafel 6c):
/// Beutekisten werden einmal durchsucht (Suchzeit bleibt), danach liegt der gewürfelte Inhalt als eigenes Inventar
/// in der Kiste und wird im Behälterfenster verschoben. Lagerkisten sind herstellbare Stationen mit 30 Plätzen.
/// Alle Bestände gehen in den Spielstand (Qualität und Zustand von Werkzeugen bleiben erhalten).
/// </summary>
public sealed class Containers
{
    public const int StorageSlots = 30;
    public const string StorageKit = "lagerkiste";

    private readonly Dictionary<int, Inventory> _loot = new();     // nach ContainerInfo.Id
    private readonly Dictionary<int, Inventory> _storage = new();  // nach Stationsindex
    private readonly Dictionary<int, string> _names = new();

    private readonly Dictionary<int, float> _day = new();      // Spieltag der Füllung je Beutekiste
    /// <summary>Aktueller Spieltag (Main setzt ihn je Bild); Stempel für die Wiederauffüllung.</summary>
    public float NowDay;
    private readonly Dictionary<int, int> _gen = new();         // Anzahl Wiederauffüllungen (neuer Würfelwurf); nicht gespeichert

    public void Clear() { _loot.Clear(); _storage.Clear(); _names.Clear(); _day.Clear(); _gen.Clear(); }

    /// <summary>Beute-Wiederauffüllung (7DtD LootRespawnDays, UL Beute-Respawn): Kisten, deren Füllung mindestens <paramref name="days"/> Tage zurückliegt, werden geleert
    /// und würfeln beim nächsten Durchsuchen neu. 0 = nie. Gibt die zurückgesetzten Kisten zurück (Main nimmt sie aus „durchsucht“).</summary>
    public List<int> Respawn(int days)
    {
        var res = new List<int>();
        if (days <= 0) return res;
        foreach (var (id, d) in _day) if (NowDay - d >= days) res.Add(id);
        foreach (var id in res) { _loot.Remove(id); _day.Remove(id); _gen[id] = _gen.GetValueOrDefault(id) + 1; }
        return res;
    }

    /// <summary>Wurde die Kiste schon gefüllt (also einmal durchsucht)?</summary>
    public bool HasLoot(int id) => _loot.ContainsKey(id);
    public int LootCount => _loot.Count;

    /// <summary>Fundqualität nach Beutestufe wie Undead Legacy (R-L5, qualBaseTemplate; Tresore +1).</summary>
    public static int LootQuality(BuildingFactory.ContainerInfo info, int lootStage = 1) => Actors.LootData.Quality(info.Seed, info.Table, lootStage);

    /// <summary>Plätze einer Beutekiste: 12 bis 18 je nach Kiste, Bunkerkisten immer 18 (FENSTER.md).</summary>
    public static int LootSlots(BuildingFactory.ContainerInfo info) => info.Table.StartsWith("bunker") ? 18 : 12 + (int)(info.Seed / 11 % 7);

    /// <summary>Bestand einer Beutekiste. Beim ersten Öffnen wird gewürfelt, danach bleibt es derselbe Bestand.</summary>
    /// <param name="lootStage">Beutestufe beim ersten Öffnen (R-X3: Spielerstufe, Biom, Ort-Stufe), wie in UL.</param>
    public Inventory Loot(BuildingFactory.ContainerInfo info, int lootStage = 1)
    {
        if (_loot.TryGetValue(info.Id, out var box)) return box;
        box = new Inventory();
        int q = LootQuality(info, lootStage);
        foreach (var (k, v) in Inventory.RollLoot(info.Seed ^ (ulong)_gen.GetValueOrDefault(info.Id) * 0x9E3779B97F4A7C15UL, info.Table, info.State, lootStage)) box.Add(k, v, q);
        _loot[info.Id] = box; _day[info.Id] = NowDay;
        return box;
    }

    public Inventory Storage(int station)
    {
        if (!_storage.TryGetValue(station, out var box)) _storage[station] = box = new Inventory();
        return box;
    }

    public string StorageName(int station) => _names.TryGetValue(station, out var n) ? n : "Lagerkiste";

    /// <summary>Lagerkiste abgebaut: Bestand fällt weg (Aufheben geht nur leer).</summary>
    public void RemoveStorage(int station) { _storage.Remove(station); _names.Remove(station); }

    /// <summary>Hinweis im Fadenkreuz für eine Beutekiste.</summary>
    public string Prompt(int id, bool searched)
    {
        if (!searched) return "E: Kiste durchsuchen";
        if (_loot.TryGetValue(id, out var b) && b.Items.Count > 0) return $"E: Kiste öffnen ({b.Items.Count} Sorten)";
        return "E: Kiste öffnen (leer)";
    }

    public static string LootTitle(string table) => table switch
    {
        "kueche" => "Küchenkiste", "schlafzimmer" => "Wäschetruhe", "werkstatt" => "Werkzeugkiste", "lager" => "Vorratskiste",
        "scheune" => "Scheunenkiste", "laden" => "Ladenkiste", "keller" => "Kellerkiste",
        "bunker_kranken" or "bunker_labor" => "Sanitätskiste", "bunker_technik" or "bunker_sicherung" => "Technikkiste",
        "bunker_archiv" => "Aktenkiste", "bunker_geheim" => "Panzerkiste",
        _ => table.StartsWith("bunker") ? "Bunkerkiste" : "Kiste",
    };

    /// <summary>Ort für die Infozeile: Bunker, nächste Siedlung oder Wildnis.</summary>
    public static string PlaceName(WorldGen w, Vector3 p, string table = null)
    {
        if (table != null && table.StartsWith("bunker")) return "Bunker";
        var pos = new Vector2(p.X, p.Z);
        var s = w?.Settlements.Where(x => x.Pos.DistanceTo(pos) <= x.Radius * 1.25f).OrderBy(x => x.Pos.DistanceTo(pos)).FirstOrDefault();
        return s?.Name ?? "Wildnis";
    }

    /// <summary>Fensterdaten einer Beutekiste (Tafel 6c, Facts nach Master 01d).</summary>
    public ContainerData LootData(BuildingFactory.ContainerInfo info, WorldGen w, Action changed, int lootStage = 1)
    {
        var box = Loot(info, lootStage);
        return new ContainerData
        {
            Box = box, Title = LootTitle(info.Table), Place = PlaceName(w, info.Pos, info.Table), Slots = LootSlots(info), Own = false,
            Facts = new()
            {
                ("Ort", PlaceName(w, info.Pos, info.Table), null),
                ("Durchsucht", "ja", null),
                ("Schloss", "keins", null),
                ("Neu gefüllt", "nein", UiStyle.Dim),
            },
            Changed = changed,
        };
    }

    /// <summary>Fensterdaten einer eigenen Lagerkiste (Umbenennen, leer aufheben).</summary>
    public ContainerData StorageData(int station, StationState st, WorldGen w, Action changed, Action pickUp)
    {
        var box = Storage(station);
        return new ContainerData
        {
            Box = box, Title = StorageName(station), Place = PlaceName(w, new Vector3(st.X, st.Y, st.Z)), Slots = StorageSlots, Own = true,
            Facts = new()
            {
                ("Ort", PlaceName(w, new Vector3(st.X, st.Y, st.Z)), null),
                ("Plätze", StorageSlots.ToString(), null),
                ("Schloss", "keins (Koop, Kapitel 09)", UiStyle.Dim),
            },
            Changed = changed,
            PickUp = pickUp,
            Rename = n => _names[station] = n,
        };
    }

    public List<ContainerRec> Export()
    {
        var res = new List<ContainerRec>();
        foreach (var (id, b) in _loot) res.Add(new ContainerRec { Loot = id, Items = new(b.Items), Durables = b.ExportDurables(), Day = _day.GetValueOrDefault(id, NowDay) });
        foreach (var (id, b) in _storage)
            if (b.Items.Count > 0 || _names.ContainsKey(id))
                res.Add(new ContainerRec { Station = id, Name = _names.GetValueOrDefault(id), Items = new(b.Items), Durables = b.ExportDurables() });
        return res;
    }

    /// <param name="searched">Durchsuchte Kisten; ohne gespeicherten Inhalt (Spielstand vor V9) gelten sie als leer.</param>
    public void Import(List<ContainerRec> recs, IEnumerable<int> searched = null)
    {
        Clear();
        foreach (var id in searched ?? Array.Empty<int>()) { _loot[id] = new Inventory(); _day[id] = NowDay; }
        if (recs == null) return;
        foreach (var r in recs)
        {
            var b = new Inventory();
            b.AddAll(r.Items.Where(kv => Inventory.Defs.ContainsKey(kv.Key) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value), r.Durables);
            if (r.Loot >= 0) { _loot[r.Loot] = b; _day[r.Loot] = r.Day >= 0f ? r.Day : NowDay; }
            else if (r.Station >= 0) { _storage[r.Station] = b; if (!string.IsNullOrEmpty(r.Name)) _names[r.Station] = r.Name; }
        }
    }

    // ------------------------------------------------------------------ Modell der Lagerkiste

    private static BaseMaterial3D _band, _wood, _seam;

    /// <summary>
    /// Holz und Eisen der Lagerkiste aus Megascans-Fotoscans (assets/materials/kiste/holz = Wooden Planks tiynbcjbw,
    /// eisen = Rusty Metal Sheet tkdicbgew, je 1K, LIZENZEN.md): echte Brettmaserung, Rost und Abrieb an den Beschlägen. Dreiplanar im Objektraum, damit Bretter über alle Seiten laufen.
    /// Fehlt ein Scan, gilt ein schlichtes Ersatzmaterial.
    /// </summary>
    private static BaseMaterial3D ScanMat(string name, Color fallback, float scale, Color tint, float metallic = 0f)
    {
        string dir = $"res://assets/materials/kiste/{name}/";
        if (!ResourceLoader.Exists(dir + "albedo.jpg")) return new StandardMaterial3D { AlbedoColor = fallback, Roughness = 0.85f };
        return new OrmMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>(dir + "albedo.jpg"), AlbedoColor = tint,
            NormalEnabled = true, NormalTexture = GD.Load<Texture2D>(dir + "normal_gl.jpg"), NormalScale = 1f,
            OrmTexture = GD.Load<Texture2D>(dir + "orm.jpg"), AOLightAffect = 0.0f, Metallic = metallic, Roughness = 1f,
            Uv1Triplanar = true, Uv1WorldTriplanar = false, Uv1TriplanarSharpness = 40f, Uv1Scale = new Vector3(scale, scale, scale),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
    }

    /// <summary>Holzscan der Lagerkiste; auch für Beutekisten (Bild-QS 0.41: kein strukturloser Platzhalter).</summary>
    public static BaseMaterial3D CrateWood => WoodMat();
    private static BaseMaterial3D WoodMat() => _wood ??= ScanMat("holz", new Color(0.45f, 0.32f, 0.2f), 1f, Colors.White);
    private static BaseMaterial3D IronMat() => _band ??= ScanMat("eisen", new Color(0.3f, 0.2f, 0.14f), 6f, new Color(0.62f, 0.56f, 0.53f), 1f);   // Rost 3–10 mm, Metallglanz aus der ORM-Karte

    /// <summary>
    /// Holztruhe mit Eisenbeschlag (Bild-QS 17:51): Kasten und abgesetzter Deckel mit dunkler Fuge, zwei Bänder über Kasten
    /// und Deckel, Eckwinkel an allen acht Ecken, zwei Scharniere hinten, Überfalle vorne, U-Griffe an den Seiten.
    /// Kollision = Außenkasten der Truhe (sie ist ein Kasten, die Beschläge stehen höchstens 3 cm vor).
    /// Alle Beschläge in einem Netz, der Deckel in einem zweiten: drei Zeichenaufrufe je Truhe.
    /// </summary>
    public static Interactable BuildStorage(InteractWorld iw, Node parent, Vector3 pos, float yaw, string name = "Lagerkiste")
    {
        var iron = IronMat();
        _seam ??= new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.06f, 0.045f), Roughness = 1f };
        const float W = 1.0f, D = 0.6f, H = 0.62f, BodyH = 0.47f, LidH = 0.13f, Gap = 0.02f;
        var wood = WoodMat();
        var it = iw.Create(parent, IKind.Station, pos, yaw, new Vector3(0, H / 2, 0), new Vector3(W, H, D), wood, name);
        // Kastenmesh von Interactable.Create auf den Unterteil kürzen (Kollision bleibt der ganze Kasten)
        foreach (var c in it.Body.GetChildren())
            if (c is MeshInstance3D mi) { mi.Mesh = new BoxMesh { Size = new Vector3(W, BodyH, D), Material = wood }; mi.Position = new Vector3(0, BodyH / 2 - H / 2, 0); }
        var p = it.Pivot;
        float lidY = BodyH + Gap + LidH / 2;

        var lid = new SurfaceTool(); lid.Begin(Mesh.PrimitiveType.Triangles);
        Box(lid, new Vector3(W + 0.02f, LidH, D + 0.02f), new Vector3(0, lidY, 0));
        var seam = new SurfaceTool(); seam.Begin(Mesh.PrimitiveType.Triangles);
        Box(seam, new Vector3(W - 0.03f, Gap + 0.004f, D - 0.03f), new Vector3(0, BodyH + Gap / 2, 0));

        var m = new SurfaceTool(); m.Begin(Mesh.PrimitiveType.Triangles);
        float t = 0.006f;   // Blechstärke
        // Bänder: Kasten und Deckel getrennt, damit die Fuge sichtbar bleibt
        foreach (float x in new[] { -0.32f, 0.32f })
        {
            Box(m, new Vector3(0.05f, BodyH, D + 2 * t), new Vector3(x, BodyH / 2, 0));
            Box(m, new Vector3(0.05f, LidH + t, D + 0.02f + 2 * t), new Vector3(x, lidY + t / 2, 0));
        }
        // Eckwinkel: je Ecke zwei Bleche (Vorder-/Rückseite und Seite), unten am Kasten und oben am Deckel
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                foreach (var (y, w, d, h) in new[] { (0.06f, W, D, 0.12f), (lidY + 0.005f, W + 0.02f, D + 0.02f, LidH - 0.01f) })
                {
                    Box(m, new Vector3(0.11f, h, t), new Vector3(sx * (w / 2 - 0.055f + t), y, sz * (d / 2 + t / 2)));
                    Box(m, new Vector3(t, h, 0.11f), new Vector3(sx * (w / 2 + t / 2), y, sz * (d / 2 - 0.055f + t)));
                }
        // Nietköpfe: je Band vorne und hinten oben/unten, je Eckwinkelblech einer
        var rivet = new Vector3(0.024f, 0.024f, 0.024f);
        foreach (float x in new[] { -0.32f, 0.32f })
            foreach (float sz in new[] { -1f, 1f })
                foreach (float y in new[] { 0.05f, BodyH - 0.06f, lidY })
                    Box(m, rivet, new Vector3(x, y, sz * (D / 2 + (y > BodyH ? 0.01f : 0f) + t + 0.006f)));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                foreach (float y in new[] { 0.06f, lidY + 0.005f })
                {
                    float w = y > BodyH ? W + 0.02f : W, d = y > BodyH ? D + 0.02f : D;
                    Box(m, rivet, new Vector3(sx * (w / 2 - 0.05f), y, sz * (d / 2 + t + 0.006f)));
                    Box(m, rivet, new Vector3(sx * (w / 2 + t + 0.006f), y, sz * (d / 2 - 0.05f)));
                }
        // Scharniere hinten: Blatt am Deckel, Blatt am Kasten, Rolle in der Fuge
        foreach (float x in new[] { -0.17f, 0.17f })
        {
            Box(m, new Vector3(0.08f, 0.09f, t), new Vector3(x, BodyH + Gap + 0.045f, -(D / 2 + 0.01f + t / 2)));
            Box(m, new Vector3(0.08f, 0.09f, t), new Vector3(x, BodyH - 0.045f, -(D / 2 + t / 2)));
            Box(m, new Vector3(0.09f, 0.022f, 0.022f), new Vector3(x, BodyH + Gap / 2, -(D / 2 + 0.008f)));
        }
        // Überfalle vorne: Lasche am Deckel über die Fuge, Krampe am Kasten
        Box(m, new Vector3(0.06f, 0.13f, t), new Vector3(0, BodyH + Gap + 0.02f - 0.025f, D / 2 + 0.01f + t / 2));
        Box(m, new Vector3(0.025f, 0.035f, 0.02f), new Vector3(0, BodyH - 0.06f, D / 2 + 0.01f));
        // U-Griffe an den Seiten: Grundplatte, zwei Stützen, Griffstange
        foreach (float sx in new[] { -1f, 1f })
        {
            Box(m, new Vector3(t, 0.06f, 0.24f), new Vector3(sx * (W / 2 + t / 2), 0.34f, 0));
            foreach (float z in new[] { -0.09f, 0.09f }) Box(m, new Vector3(0.03f, 0.022f, 0.022f), new Vector3(sx * (W / 2 + 0.018f), 0.34f, z));
            Box(m, new Vector3(0.022f, 0.022f, 0.2f), new Vector3(sx * (W / 2 + 0.03f), 0.34f, 0));
        }
        foreach (var (st, mat) in new[] { (lid, (Material)wood), (seam, _seam), (m, (Material)iron) })
        {
            st.GenerateTangents();
            p.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat, VisibilityRangeEnd = 110f });
        }
        return it;
    }

    private static void Box(SurfaceTool st, Vector3 size, Vector3 at)
    {
        var b = new BoxMesh { Size = size };
        st.AppendFrom(b, 0, new Transform3D(Basis.Identity, at));
    }
}

/// <summary>Lagerkiste für die Spiel-Vorschau-Szene des TA (docs/VORSCHAU.md): <c>--klasse LordSurvival.World.LagerkisteVorschau</c>.</summary>
public partial class LagerkisteVorschau : Node3D
{
    public override void _Ready() => Containers.BuildStorage(new InteractWorld(), this, Vector3.Zero, 0.4f);
}

/// <summary>Zustand einer Beutekiste (fab_kisten v2, Master v18 01d): passt zum Zustand des POI.</summary>
public enum CrateLook : byte { Intakt, Abgenutzt, Offen, Zerstoert, Truemmer }

/// <summary>
/// Beutekisten als echte Modelle (Board V9b, Master v18 01d Zustände, 06 Beute): Bretterkiste des Asset-Threads (fab_kisten v2,
/// Megascans-Holz wie holz_natur) in fünf Zuständen, gebaut im Maß 1,00 × 0,66 × 0,67 m (ein Feld, nicht skaliert).
/// Intakte POIs (fluchtartig verlassen) zeigen geschlossene, saubere oder abgenutzte Kisten, ab und zu eine mit verschobenem Deckel;
/// zerstörte offene oder zerschlagene, völlig zerstörte (Stadtkern) zerschlagene. Trümmer sind leer und nur Deko, nie Beutekiste.
/// Kollision nach Form aus den konvexen Teilen der glb (Körper, Kufen, Wände, Deckel); lose Bretter am Boden haben keine.
/// Deckel und lose Bretter ragen über den Kasten hinaus: Drehung und notfalls ein kleinerer Zustand werden so gewählt,
/// dass alles im Raum bleibt und kein Möbel schneidet.
/// </summary>
public static class CrateModels
{
    public const string Dir = "res://assets/models/kisten/";
    private static readonly string[] File = { "kiste_holz_intakt", "kiste_holz_abgenutzt", "kiste_holz_offen", "kiste_holz_zerstoert", "kiste_holz_truemmer" };
    public static string FileOf(CrateLook l) => File[(int)l];

    private sealed class Model { public Mesh Mesh; public readonly List<(Shape3D shape, Transform3D at)> Shapes = new(); public Aabb Box; }
    private static readonly Dictionary<CrateLook, Model> _cache = new();

    /// <summary>Nur für Bilder (LS_KISTEN_ALLE=1): alle Beute-Zustände gemischt, weil die Welt noch keine zerstörten Häuser mit Innenraum hat.</summary>
    public static bool AllLooks = System.Environment.GetEnvironmentVariable("LS_KISTEN_ALLE") == "1";

    /// <summary>Zustand aus POI-Zustand und Kisten-Seed, reproduzierbar (Master 01d: Zustand aus Seed und Ort).</summary>
    public static CrateLook LookFor(bool ruined, bool heavy, ulong seed)
    {
        double u = (Rng.Mix(seed, 0xC4A7E) >> 11) * (1.0 / (1UL << 53));
        if (AllLooks) return (CrateLook)(int)(u * 4);
        // intakt, fluchtartig verlassen: meist geschlossen, etwa jede siebte Kiste mit verschobenem Deckel (hastig durchwühlt)
        if (!ruined) return u < 0.15 ? CrateLook.Offen : heavy || u >= 0.55 ? CrateLook.Abgenutzt : CrateLook.Intakt;
        if (heavy) return u < 0.8 ? CrateLook.Zerstoert : CrateLook.Offen;
        return u < 0.45 ? CrateLook.Offen : CrateLook.Zerstoert;
    }

    /// <summary>Nächstkleinerer Zustand, wenn Deckel oder Bretter keinen Platz haben.</summary>
    public static CrateLook Smaller(CrateLook l) => l switch
    {
        CrateLook.Truemmer => CrateLook.Zerstoert,
        CrateLook.Zerstoert => CrateLook.Offen,
        _ => CrateLook.Abgenutzt,
    };

    /// <summary>Grundriss (X/Z) relativ zur Stellplatzmitte nach Drehung um yaw.</summary>
    public static Rect2 Footprint(CrateLook l, float yaw)
    {
        var b = new Transform3D(new Basis(Vector3.Up, yaw), Vector3.Zero) * BoxOf(l);
        return new Rect2(b.Position.X, b.Position.Z, b.Size.X, b.Size.Z);
    }

    /// <summary>
    /// Zustand und Drehung für einen Stellplatz: room = begehbare Fläche des Raumes (Größe 0 = keine Prüfung, z. B. Bunker),
    /// blocked = Möbel-Grundrisse. Probiert die vier rechten Winkel (Beginn nach Seed), dann den nächstkleineren Zustand.
    /// Toleranz 3 cm für die Deckelkante an der Wand; zerschlagene Kisten brauchen ihren vollen Platz mit 4 cm Rand.
    /// </summary>
    public static (CrateLook look, float yaw) Place(CrateLook want, Vector2 at, Rect2 room, IEnumerable<Rect2> blocked, ulong seed)
    {
        int start = (int)(Rng.Mix(seed, 0x7A3) % 4);
        // ohne Raumangabe (Bunker, Sonderfälle) nur geschlossene Kisten: Deckel und Bretter könnten sonst in eine Wand ragen
        if (room.Size == Vector2.Zero) return (want == CrateLook.Intakt ? CrateLook.Intakt : CrateLook.Abgenutzt, (start & 1) == 0 ? 0f : MathF.PI);
        for (var l = want; ; l = Smaller(l))
        {
            // zerschlagen/Trümmer (LIESMICH fab_kisten v2): Platzbedarf mit Rand 1,5 × 1,5 m, ohne Toleranz an der Wand
            bool loose = l >= CrateLook.Zerstoert;
            var area = loose ? room : room.Grow(0.03f);
            for (int k = 0; k < 4; k++)
            {
                float yaw = ((start + k) % 4) * MathF.PI / 2;
                var fp = Footprint(l, yaw);
                fp.Position += at;
                if (loose) fp = fp.Grow(0.04f);
                if (!area.Encloses(fp)) continue;
                bool hit = false;
                if (blocked != null) foreach (var r in blocked) if (r.Intersects(fp)) { hit = true; break; }
                if (!hit) return (l, yaw);
            }
            if (l == CrateLook.Abgenutzt || l == CrateLook.Intakt) return (l, (start & 1) == 0 ? 0f : MathF.PI);   // geschlossene Kiste: Stellplatz ist dafür geplant
        }
    }

    private static Model Get(CrateLook l)
    {
        if (_cache.TryGetValue(l, out var m)) return m;
        m = new Model();
        string path = Dir + File[(int)l] + ".glb";
        var scene = ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
        var root = scene?.Instantiate<Node3D>();
        if (root == null)
            GD.PushWarning($"Kistenmodell {path} nicht ladbar (Import veraltet? godot --headless --import) – Ersatzkasten.");
        else
        {
            foreach (var n in root.FindChildren("*", "", true, false))
            {
                if (n is MeshInstance3D mi && m.Mesh == null) { m.Mesh = mi.Mesh; m.Box = Rel(root, mi) * mi.Mesh.GetAabb(); }
                if (n is CollisionShape3D cs && cs.Shape != null) m.Shapes.Add((cs.Shape, Rel(root, cs)));
            }
            root.Free();
        }
        _cache[l] = m;
        return m;
    }

    /// <summary>Lage eines Knotens relativ zur Szenenwurzel (die Szene hängt nicht im Baum).</summary>
    private static Transform3D Rel(Node3D root, Node3D n)
    {
        var t = Transform3D.Identity;
        for (Node c = n; c != null && c != root; c = c.GetParent()) if (c is Node3D c3) t = c3.Transform * t;
        return t;
    }

    public static bool Available(CrateLook l) => Get(l).Mesh != null;
    public static int ShapeCount(CrateLook l) => Get(l).Shapes.Count;
    /// <summary>Hüllquader des Sichtnetzes (Kiste plus Deckel/Bretter), vor der Drehung.</summary>
    public static Aabb BoxOf(CrateLook l) => Get(l).Mesh != null ? Get(l).Box : new Aabb(new Vector3(-0.5f, 0, -0.35f), new Vector3(1.0f, 0.8f, 0.7f));

    /// <summary>
    /// Kiste aufstellen: floor = Bodenpunkt in der Stellplatzmitte. Liefert den Körper (Kollisionsschicht 1|2) ohne Elternknoten;
    /// fehlt das Modell, bleibt es beim Kasten 1,0 × 0,8 × 0,7 m mit Holzscan.
    /// </summary>
    public static Mesh MeshOf(CrateLook l) => Get(l).Mesh;

    public static StaticBody3D Build(Vector3 floor, CrateLook l, float yaw, List<(CrateLook look, Transform3D t)> batch = null)
    {
        var m = Get(l);
        var body = new StaticBody3D { Position = floor, Rotation = new Vector3(0, yaw, 0), CollisionLayer = 1 | 2 };
        if (batch != null && m.Mesh != null && m.Shapes.Count > 0)
        {
            // Bild kommt aus der gemeinsamen MultiMesh je Modell (Instances), hier nur die Kollision
            foreach (var (shape, at) in m.Shapes) body.AddChild(new CollisionShape3D { Shape = shape, Transform = at });
            batch.Add((l, body.Transform));
            return body;
        }
        if (m.Mesh == null || m.Shapes.Count == 0)
        {
            var size = new Vector3(1.0f, 0.8f, 0.7f);
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, 0.4f, 0) });
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = Containers.CrateWood }, Position = new Vector3(0, 0.4f, 0), VisibilityRangeEnd = 160f });
            return body;
        }
        foreach (var (shape, at) in m.Shapes) body.AddChild(new CollisionShape3D { Shape = shape, Transform = at });
        body.AddChild(new MeshInstance3D { Mesh = m.Mesh, VisibilityRangeEnd = 160f });
        return body;
    }
}

/// <summary>Beutekisten eines POIs als Instanzen (Leistungsprüfer 8.12.): je Modell eine MultiMesh; drinnen Sichtweite 40 m ohne Sonnenschatten,
/// draußen wie bisher 160 m.</summary>
public static class KistenInstanzen
{
    public static void Add(Node parent, List<(CrateLook look, Transform3D t)> batch, bool innen)
    {
        foreach (var g in batch.GroupBy(e => e.look))
        {
            var mesh = CrateModels.MeshOf(g.Key);
            if (mesh == null) continue;
            var list = g.ToList();
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i].t);
            parent.AddChild(new MultiMeshInstance3D
            {
                Multimesh = mm, VisibilityRangeEnd = innen ? 40f : 160f, VisibilityRangeEndMargin = innen ? 6f : 0f,
                CastShadow = innen ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
            });
        }
    }
}

/// <summary>Vorschau für die TA-Spielvorschau: alle fünf Zustände nebeneinander, Abstand 2,2 m (von links intakt bis verlassen_c).</summary>
public partial class BeutekistenVorschau : Node3D
{
    public override void _Ready()
    {
        for (int i = 0; i < 5; i++)
            AddChild(CrateModels.Build(new Vector3((i - 2) * 2.2f, 0, 0), (CrateLook)i, 0f));
    }
}

/// <summary>Vorschau einer einzelnen Kiste; Zustand per Umgebungsvariable LS_KISTE (0–4).</summary>
public partial class BeutekisteVorschau : Node3D
{
    public override void _Ready()
    {
        int i = int.TryParse(System.Environment.GetEnvironmentVariable("LS_KISTE"), out var v) ? Math.Clamp(v, 0, 4) : 0;
        AddChild(CrateModels.Build(Vector3.Zero, (CrateLook)i, 0f));
    }
}
