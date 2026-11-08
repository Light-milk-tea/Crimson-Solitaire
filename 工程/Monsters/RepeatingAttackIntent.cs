using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace CrimsonSolitaire.Monsters;

public sealed class RepeatingAttackIntent : MultiAttackIntent
{
    public RepeatingAttackIntent(Func<decimal> damage, Func<int> repeats)
        : base(0, repeats)
    {
        DamageCalc = damage;
    }

    public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner)
    {
        if (Repeats > 1)
        {
            return base.GetIntentLabel(targets, owner);
        }

        LocString label = new("intents", "FORMAT_DAMAGE_SINGLE");
        label.Add("Damage", GetSingleDamage(targets, owner));
        return label;
    }
}
