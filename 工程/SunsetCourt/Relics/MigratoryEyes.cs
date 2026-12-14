using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Relics;

// 每回合第一张符合条件的牌得到加成。还没用掉时遗物保持亮起。
public abstract class MigratoryEye : ModRelicTemplate
{
    protected const decimal Bonus = 1.25m;

    private bool _spent = true;
    private CardModel? _card;

    protected void Claim(CardModel card)
    {
        AssertMutable();
        _card = card;
        _spent = true;
        Status = RelicStatus.Normal;
        Flash();
    }

    // 已经认定的那张牌一直算数，多段攻击和多次格挡都吃得到；没认定时，手里的牌按“下一张就是它”预览。
    protected bool Covers(CardModel? card) => IsMutable && card != null && card.Owner == Owner && (_card != null ? card == _card : !_spent && card.Pile?.Type != PileType.Play);

    protected bool Ready => !_spent;

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner.Creature))
        {
            AssertMutable();
            _card = null;
            _spent = false;
            Status = RelicStatus.Active;
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card == _card)
        {
            _card = null;
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _card = null;
        _spent = true;
        Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }
}

public sealed class RightMigratoryEye : MigratoryEye
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/right_migratory_eye.png",
        "res://CrimsonSolitaire/images/relics/right_migratory_eye_outline.png",
        "res://CrimsonSolitaire/images/relics/right_migratory_eye.png");

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (Ready && cardPlay.Card.Owner == Owner && cardPlay.Card.Type == CardType.Attack)
        {
            Claim(cardPlay.Card);
        }

        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        props.IsPoweredAttack() && cardSource?.Type == CardType.Attack && Covers(cardSource) ? Bonus : 1m;
}

public sealed class LeftMigratoryEye : MigratoryEye
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/left_migratory_eye.png",
        "res://CrimsonSolitaire/images/relics/left_migratory_eye_outline.png",
        "res://CrimsonSolitaire/images/relics/left_migratory_eye.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (Ready && cardPlay.Card.Owner == Owner && cardPlay.Card.GainsBlock)
        {
            Claim(cardPlay.Card);
        }

        return Task.CompletedTask;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal amount, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) =>
        props.IsCardOrMonsterMove() && cardSource is { GainsBlock: true } && Covers(cardSource) ? Bonus : 1m;
}

public sealed class BrokenDoll : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/broken_doll.png",
        "res://CrimsonSolitaire/images/relics/broken_doll_outline.png",
        "res://CrimsonSolitaire/images/relics/broken_doll.png");

    public override bool HasUponPickupEffect => true;

    public override Task AfterObtained() => CreatureCmd.GainMaxHp(Owner.Creature, 8);
}

public sealed class BlankWill : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/blank_will.png",
        "res://CrimsonSolitaire/images/relics/blank_will_outline.png",
        "res://CrimsonSolitaire/images/relics/blank_will.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (IsMutable && participants.Contains(Owner.Creature) && Owner.PlayerCombatState!.TurnNumber <= 1)
        {
            Flash();
            await PowerCmd.Apply<WeakPower>(choiceContext, combatState.HittableEnemies, 1m, Owner.Creature, null);
        }
    }
}
