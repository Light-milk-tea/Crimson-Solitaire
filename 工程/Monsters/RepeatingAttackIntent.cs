using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace CrimsonSolitaire.Monsters;

public sealed class RepeatingAttackIntent : MultiAttackIntent
{
    public RepeatingAttackIntent(Func<decimal> damage, Func<int> repeats)
        : base(0, repeats)
    {
        DamageCalc = damage;
    }
}
