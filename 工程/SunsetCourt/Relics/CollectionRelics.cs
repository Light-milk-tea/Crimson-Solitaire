using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Relics;

public sealed class KandFlower : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/kand_flower.png",
        "res://CrimsonSolitaire/images/relics/kand_flower_outline.png",
        "res://CrimsonSolitaire/images/relics/kand_flower.png");

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!IsMutable || side != CombatSide.Player || Owner.Creature.IsDead)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner.Creature, 3);
    }
}

public sealed class FriendshipProof : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/friendship_proof.png",
        "res://CrimsonSolitaire/images/relics/friendship_proof_outline.png",
        "res://CrimsonSolitaire/images/relics/friendship_proof.png");

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        if (!IsMutable)
        {
            return;
        }

        Flash();
        await PlayerCmd.GainGold(15, Owner, false);
    }
}

public sealed class Epiphany : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/epiphany.png",
        "res://CrimsonSolitaire/images/relics/epiphany_outline.png",
        "res://CrimsonSolitaire/images/relics/epiphany.png");

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || dealer != Owner.Creature || amount <= 0m || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return 1.05m;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal amount, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || target != Owner.Creature || amount <= 0m)
        {
            return 1m;
        }

        return 1.05m;
    }
}

public sealed class BeautyAndUgliness : ModRelicTemplate
{
    private bool _wasUsed;

    public override RelicRarity Rarity => RelicRarity.Event;

    public override bool IsUsedUp => _wasUsed;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/beauty_and_ugliness.png",
        "res://CrimsonSolitaire/images/relics/beauty_and_ugliness_outline.png",
        "res://CrimsonSolitaire/images/relics/beauty_and_ugliness.png");

    [SavedProperty]
    public bool WasUsed
    {
        get => _wasUsed;
        set
        {
            AssertMutable();
            _wasUsed = value;
            if (IsUsedUp)
            {
                Status = RelicStatus.Disabled;
            }
        }
    }

    public override bool ShouldDieLate(Creature creature) => creature != Owner.Creature || _wasUsed;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner.Creature || _wasUsed)
        {
            return;
        }

        Flash();
        WasUsed = true;
        await CreatureCmd.GainMaxHp(creature, 10);
        decimal heal = Math.Max(1m, creature.MaxHp * 0.3m);
        await CreatureCmd.Heal(creature, heal);
    }
}
