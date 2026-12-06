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

    private static StandardMaterial3D _band, _wood;

    /// <summary>
    /// Bretterholz der Lagerkiste: eigene Bretterstruktur (6 Bretter je Meter, dunkle Fugen, Maserung längs), Dreiplanar im
    /// Objektraum, damit Bretter über Deckel und Seiten durchlaufen. Standard-PBR, nimmt Himmelslicht auf (QS P1 Schattenseite).
    /// </summary>
    private static StandardMaterial3D WoodMat()
    {
        if (_wood != null) return _wood;
        const int W = 256, H = 256;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgb8);
        var rng = new Core.Rng(0x4C4B);
        var tone = new float[6];
        for (int k = 0; k < 6; k++) tone[k] = 0.85f + rng.Range(0, 0.3f);
        for (int x = 0; x < W; x++)
        {
            int plank = x * 6 / W;
            float inPlank = x * 6f / W - plank;
            float seam = inPlank < 0.035f || inPlank > 0.965f ? 0.45f : 1f;
            for (int y = 0; y < H; y++)
            {
                float grain = 0.92f + 0.08f * MathF.Sin((y * 0.11f + plank * 7f) + 2.5f * MathF.Sin(x * 0.09f + plank));
                float v = tone[plank] * grain * seam;
                img.SetPixel(x, y, new Color(0.47f * v, 0.33f * v, 0.21f * v));
            }
        }
        img.GenerateMipmaps();
        _wood = new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(img), Roughness = 0.82f,
            Uv1Triplanar = true, Uv1WorldTriplanar = false, Uv1Scale = new Vector3(1, 1, 1),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        return _wood;
    }

    /// <summary>
    /// Holztruhe aus Brettern mit Deckel und zwei Eisenbändern (eigenes Holzmaterial, kein Gebäudeshader). Kollision = Kastenform der Truhe (sie ist ein Kasten),
    /// Deckelleiste und Bänder liegen innerhalb von 2 cm und brauchen keine eigene.
    /// </summary>
    public static Interactable BuildStorage(InteractWorld iw, Node parent, Vector3 pos, float yaw, string name = "Lagerkiste")
    {
        _band ??= new StandardMaterial3D { AlbedoColor = new Color(0.24f, 0.24f, 0.25f), Metallic = 0.35f, Roughness = 0.55f };
        var size = new Vector3(1.0f, 0.62f, 0.6f);
        var wood = WoodMat();
        var it = iw.Create(parent, IKind.Station, pos, yaw, new Vector3(0, size.Y / 2, 0), size, wood, name);
        var p = it.Pivot;
        // Deckel etwas breiter (ohne frei laufende Querleiste, QS P2)
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.03f, 0.06f, 0.63f), Material = wood }, Position = new Vector3(0, size.Y + 0.01f, 0) });
        foreach (float x in new[] { -0.32f, 0.32f })
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.05f, size.Y + 0.045f, 0.636f), Material = _band }, Position = new Vector3(x, (size.Y + 0.045f) / 2, 0) });   // vom Boden bis knapp über den Deckel (QS P2)
        // Griffe an den Seiten, Überfalle vorne
        foreach (float x in new[] { -0.515f, 0.515f })
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.04f, 0.18f), Material = _band }, Position = new Vector3(x, size.Y * 0.7f, 0) });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.12f, 0.02f), Material = _band }, Position = new Vector3(0, size.Y - 0.05f, size.Z / 2 + 0.012f) });
        return it;
    }
}

/// <summary>Lagerkiste für die Spiel-Vorschau-Szene des TA (docs/VORSCHAU.md): <c>--klasse LordSurvival.World.LagerkisteVorschau</c>.</summary>
public partial class LagerkisteVorschau : Node3D
{
    public override void _Ready() => Containers.BuildStorage(new InteractWorld(), this, Vector3.Zero, 0.4f);
}
