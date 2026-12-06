using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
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

    public void Clear() { _loot.Clear(); _storage.Clear(); _names.Clear(); }

    /// <summary>Wurde die Kiste schon gefüllt (also einmal durchsucht)?</summary>
    public bool HasLoot(int id) => _loot.ContainsKey(id);
    public int LootCount => _loot.Count;

    /// <summary>Fundqualität: meist einfach, in Bunkern besser (Kapitel 06). Unverändert aus der alten Sofort-Beute.</summary>
    public static int LootQuality(BuildingFactory.ContainerInfo info) =>
        1 + (int)(info.Seed % 3) + (info.Table.StartsWith("bunker") ? 1 + (int)(info.Seed / 7 % 2) : 0);

    /// <summary>Plätze einer Beutekiste: 12 bis 18 je nach Kiste, Bunkerkisten immer 18 (FENSTER.md).</summary>
    public static int LootSlots(BuildingFactory.ContainerInfo info) => info.Table.StartsWith("bunker") ? 18 : 12 + (int)(info.Seed / 11 % 7);

    /// <summary>Bestand einer Beutekiste. Beim ersten Öffnen wird gewürfelt, danach bleibt es derselbe Bestand.</summary>
    public Inventory Loot(BuildingFactory.ContainerInfo info)
    {
        if (_loot.TryGetValue(info.Id, out var box)) return box;
        box = new Inventory();
        int q = LootQuality(info);
        foreach (var (k, v) in Inventory.RollLoot(info.Seed, info.Table)) box.Add(k, v, q);
        _loot[info.Id] = box;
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
    public ContainerData LootData(BuildingFactory.ContainerInfo info, WorldGen w, Action changed)
    {
        var box = Loot(info);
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
        foreach (var (id, b) in _loot) res.Add(new ContainerRec { Loot = id, Items = new(b.Items), Durables = b.ExportDurables() });
        foreach (var (id, b) in _storage)
            if (b.Items.Count > 0 || _names.ContainsKey(id))
                res.Add(new ContainerRec { Station = id, Name = _names.GetValueOrDefault(id), Items = new(b.Items), Durables = b.ExportDurables() });
        return res;
    }

    /// <param name="searched">Durchsuchte Kisten; ohne gespeicherten Inhalt (Spielstand vor V9) gelten sie als leer.</param>
    public void Import(List<ContainerRec> recs, IEnumerable<int> searched = null)
    {
        Clear();
        foreach (var id in searched ?? Array.Empty<int>()) _loot[id] = new Inventory();
        if (recs == null) return;
        foreach (var r in recs)
        {
            var b = new Inventory();
            b.AddAll(r.Items.Where(kv => Inventory.Defs.ContainsKey(kv.Key) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value), r.Durables);
            if (r.Loot >= 0) _loot[r.Loot] = b;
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
