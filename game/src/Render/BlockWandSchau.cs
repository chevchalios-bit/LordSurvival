using System;
using System.Linq;
using Godot;

namespace LordSurvival.Render;

/// <summary>Wand aus neuen Blöcken für Kurzbilder (Block-Bauer 18.12.), gleicher Weg wie im Spiel (DekoModelle.PlaceId).
/// LS_WAND_IDS = Komma-Liste (je Zelle per Welt-Hash gewählt), LS_WAND_GROESSE = "6x3".
/// Aufruf: spiel_vorschau.tscn -- --klasse LordSurvival.Render.BlockWandSchau --kamera … --nur-eigene</summary>
public partial class BlockWandSchau : Node3D
{
    public override void _Ready()
    {
        var ids = (System.Environment.GetEnvironmentVariable("LS_WAND_IDS") ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var g = (System.Environment.GetEnvironmentVariable("LS_WAND_GROESSE") ?? "6x3").Split('x');
        int w = int.Parse(g[0]), h = int.Parse(g[1]);
        int ok = 0, fehlt = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var fuss = new Vector3(x - w / 2f + 0.5f, y, 0.5f);
                string id = ids.Length == 0 ? "" : ids[World.WandsetStein.VariantenIndex(fuss + new Vector3(0, 0, 17f), ids.Length)];
                if (World.DekoModelle.PlaceId(this, id, fuss, 0f) != null) ok++;
                else { fehlt++; GD.PrintErr($"WANDSCHAU: {id} fehlt"); }
            }
        }
        GD.Print($"WANDSCHAU: {w}x{h}, {ok} Blöcke, {fehlt} fehlen, IDs {string.Join(",", ids)}");
    }
}
