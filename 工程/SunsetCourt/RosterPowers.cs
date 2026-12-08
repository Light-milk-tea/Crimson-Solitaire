using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.HoverTips;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Powers;

public sealed class BladeDancePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/blade_dance_power.png",
        "res://CrimsonSolitaire/images/powers/blade_dance_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || cardSource?.Type != CardType.Attack)
        {
            return 1m;
        }

        return 0m;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player)
        {
            return;
        }

        await PowerCmd.Remove(this);
    }
}

// 同仇：同伴倒下时获得力量。先杀谁、要不要一起压血，由玩家选。
public sealed class SwornPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/sworn_power.png",
        "res://CrimsonSolitaire/images/powers/sworn_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature == Owner || creature.Side != Owner.Side || Owner.IsDead)
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null, false);
        if (Owner.Monster is SolitaireMonster monster)
        {
            await monster.RefreshIntent();
        }
    }
}

public sealed class StoneShellPower : ModPowerTemplate
{
    private bool _spent;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/stone_shell_power.png",
        "res://CrimsonSolitaire/images/powers/stone_shell_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldDie(Creature creature) => creature != Owner || _spent;

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) =>
        creature != Owner || _spent;

    public override bool ShouldStopCombatFromEnding() => !_spent;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || _spent || Owner.Monster is not Gravestone stone)
        {
            return;
        }

        await stone.Crack();
        _spent = true;
    }
}

public sealed class ShackledPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/shackled_power.png",
        "res://CrimsonSolitaire/images/powers/shackled_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? 1.25m : 1m;
}

public sealed class PhalanxLinkPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/phalanx_link_power.png",
        "res://CrimsonSolitaire/images/powers/phalanx_link_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || Owner.CombatState == null)
        {
            return 1m;
        }

        int allies = Owner.CombatState.GetTeammatesOf(Owner).Count(creature => creature.IsAlive && creature != Owner && creature.Monster is PhalanxSoldier);
        return allies > 0 ? 0.7m : 0.8m;
    }
}

public sealed class ScriptWardPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/script_ward_power.png",
        "res://CrimsonSolitaire/images/powers/script_ward_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    // 助手倒下时的反噬没有来源，也不吃这份减伤。
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || dealer == null || Owner.CombatState == null)
        {
            return 1m;
        }

        return Owner.CombatState.GetTeammatesOf(Owner).Count(creature => creature.IsAlive && creature.Monster is Announcer) switch
        {
            0 => 1m,
            1 => 0.6m,
            _ => 0.3m
        };
    }
}

public sealed class SpotlightPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/spotlight_power.png",
        "res://CrimsonSolitaire/images/powers/spotlight_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || Owner.IsDead)
        {
            return;
        }

        List<Creature> players = participants.Where(creature => creature.IsPlayer && creature.IsAlive).ToList();
        if (players.Count > 0)
        {
            Flash();
            await CreatureCmd.Damage(choiceContext, players, Amount, ValueProp.Unpowered, Owner);
        }
    }
}

public sealed class WardenCoatPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/warden_coat_power.png",
        "res://CrimsonSolitaire/images/powers/warden_coat_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || cardSource?.Type != CardType.Attack)
        {
            return 1m;
        }

        return 0.55m;
    }
}

public sealed class KillerEdgePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/killer_edge_power.png",
        "res://CrimsonSolitaire/images/powers/killer_edge_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class StoneStunPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/stone_stun_power.png",
        "res://CrimsonSolitaire/images/powers/stone_stun_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (card.Owner.Creature != Owner)
        {
            return true;
        }

        int played = CombatManager.Instance.History.CardPlaysStarted.Count(entry => entry.HappenedThisTurn(CombatState) && entry.CardPlay.Player == Owner.Player);
        return played < Amount;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        await PowerCmd.Remove(this);
    }
}

public sealed class SandBarrierPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/sand_barrier_power.png",
        "res://CrimsonSolitaire/images/powers/sand_barrier_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || Owner.Block <= 0)
        {
            return 1m;
        }

        return 0.7m;
    }
}

public sealed class InkPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/ink_power.png",
        "res://CrimsonSolitaire/images/powers/ink_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    internal const int Full = 3;

    private const int LostCards = 2;

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner.Player && Amount >= Full ? Math.Max(0m, count - LostCards) : count;

    public override async Task AfterModifyingHandDraw()
    {
        Flash();
        await PowerCmd.Remove(this);
    }
}

// 既定台词：每回合打出这么多张牌以后，再打的每一张都是即兴，要挨罚。
public sealed class SetLinesPower : ModPowerTemplate
{
    private const int Fine = 3;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/set_lines_power.png",
        "res://CrimsonSolitaire/images/powers/set_lines_power.png");

    // 首领定下的规矩，不算负面效果，免得被人工制品一层就挡掉。
    public override PowerType Type => PowerType.None;

    public override PowerStackType StackType => PowerStackType.Counter;

    private int Played => CombatManager.Instance.History.CardPlaysStarted.Count(entry => entry.HappenedThisTurn(CombatState) && entry.CardPlay.Player == Owner.Player);

    // 图标上显示本回合还剩几张。
    public override int DisplayAmount => IsMutable && Owner?.CombatState != null ? Math.Max(0, Amount - Played) : Amount;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player)
        {
            return;
        }

        InvokeDisplayAmountChanged();
        if (Played <= Amount || Owner.IsDead)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, Fine, ValueProp.Unpowered, null, null);
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }
}

// 删稿：下回合抽完牌，随机几张手牌变成虚无。这回合不打，就从这场戏里删掉。
public sealed class RedlinePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/redline_power.png",
        "res://CrimsonSolitaire/images/powers/redline_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        List<CardModel> hand = PileType.Hand.GetPile(player).Cards
            .Where(card => card.Type != CardType.Status && card.Type != CardType.Curse && !card.Keywords.Contains(CardKeyword.Ethereal))
            .ToList();
        hand.StableShuffle(player.RunState.Rng.CombatCardSelection);
        Flash();
        foreach (CardModel card in hand.Take(Amount))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
        }

        await PowerCmd.Remove(this);
    }
}

// 蓄力：本回合再打掉它这么多血，下一记重击伤害减半。
public sealed class ChargePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/charge_power.png",
        "res://CrimsonSolitaire/images/powers/charge_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    internal static int Scale(SolitaireMonster monster, int full) =>
        monster.IsMutable && monster.Creature.GetPower<ChargePower>() == null ? full / 2 : full;

    internal static async Task Spend(Creature owner)
    {
        ChargePower? charge = owner.GetPower<ChargePower>();
        if (charge != null)
        {
            await PowerCmd.Remove(charge);
        }
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0 || Amount <= 0)
        {
            return;
        }

        SolitaireMonster? monster = Owner.Monster as SolitaireMonster;
        Flash();
        if (result.UnblockedDamage >= Amount)
        {
            await PowerCmd.Remove(this);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -result.UnblockedDamage, Owner, null, false);
        }

        if (monster != null)
        {
            await monster.RefreshIntent();
        }
    }
}
