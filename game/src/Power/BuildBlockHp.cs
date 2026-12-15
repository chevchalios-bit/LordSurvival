using System;
using LordSurvival.World;

namespace LordSurvival.Power;

/// <summary>
/// Block-HP von Fallen und Geschützen im Spiel (Lord 15.12. 13:47, Master 10g „Zombies beschädigen Blöcke … nach Material“):
/// Block-Id = Bauteil-Index im <see cref="BaseBuilder"/>. Lesen und Schaden gehen genau über das Bauteil und
/// <see cref="Structure.Damage"/> – derselbe Weg, den Zombie-Schläge (Main, ZombieSim.BuildHits) und Werkzeuge für jeden Block nehmen.
/// Keine eigene Rechnung, keine Faktoren.
/// </summary>
public sealed class BuildBlockHp : IBlockHp
{
    private readonly BaseBuilder _b;
    public BuildBlockHp(BaseBuilder b) { _b = b; }

    /// <summary>Im Spiel gibt es keinen Block ohne Zelle: Geräte werden über <see cref="BaseBuilder.AddDevice"/> gesetzt.</summary>
    public int Register(float maxHp) => throw new InvalidOperationException("Strom: Gerät zuerst mit BaseBuilder.AddDevice als Block setzen");

    public float Get(int rec)
    {
        int p = rec >= 0 && rec < _b.Recs.Count && _b.Recs[rec].Alive ? _b.PieceOfRec(rec) : -1;
        return p >= 0 && _b.St.Pieces[p].Alive ? _b.St.Pieces[p].Hp : 0f;
    }

    public void Damage(int rec, float amount)
    {
        int p = rec >= 0 && rec < _b.Recs.Count && _b.Recs[rec].Alive ? _b.PieceOfRec(rec) : -1;
        if (p >= 0) _b.St.Damage(p, amount);
    }
}
