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
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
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
        if (!IsMutable || !participants.Contains(Owner.Creature) || Owner.Creature.IsDead || Owner.PlayerCombatState!.TurnNumber > 3)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner.Creature, 2);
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

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>(), HoverTipFactory.ForEnergy(this)];

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner.Creature) || Owner.PlayerCombatState!.TurnNumber > 1)
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, Owner.Creature, null);
        await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, Owner.Creature, null);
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
