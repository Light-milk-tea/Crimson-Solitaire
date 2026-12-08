using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Monsters;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Powers;


public sealed class VanishPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/images/powers/vanish_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldAllowTargeting(Creature target) => target != Owner;
}

public sealed class FlyPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/fly_power.png",
        "res://CrimsonSolitaire/images/powers/fly_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && amount > 0m && cardSource?.Type == CardType.Attack ? 0.5m : 1m;
}




public sealed class SarkazEmpowerPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/sarkaz_empower_power.png",
        "res://CrimsonSolitaire/images/powers/sarkaz_empower_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<FrailPower>()];

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
        {
            return 0m;
        }

        return Amount;
    }

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        await base.AfterApplied(applier, cardSource);
        if (Owner.Monster is SarkazWarrior warrior)
        {
            await warrior.ShowEmpowered();
        }
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Owner)
        {
            return;
        }

        List<Creature> hit = command.Results
            .SelectMany(hits => hits)
            .Select(result => result.Receiver)
            .Distinct()
            .Where(creature => creature.IsAlive)
            .ToList();
        if (hit.Count > 0)
        {
            await PowerCmd.Apply<FrailPower>(choiceContext, hit, 1m, Owner, null, false);
        }

        await PowerCmd.Remove(this);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        (oldOwner.Monster as SarkazWarrior)?.ShowNormal();
        return Task.CompletedTask;
    }
}

public sealed class ColdPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/cold_power.png",
        "res://CrimsonSolitaire/images/powers/cold_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task Inflict(Creature target, Creature source, int amount)
    {
        await PowerCmd.Apply<ColdPower>(new ThrowingPlayerChoiceContext(), target, amount, source, null, false);
        ColdPower? cold = target.GetPower<ColdPower>();
        if (cold == null || cold.Amount < 3)
        {
            return;
        }

        await PowerCmd.Remove(cold);
        if (IcebreakPower.HoldsFrozen(target))
        {
            return;
        }

        await CardPileCmd.AddToCombatAndPreview<Frozen>([target], PileType.Hand, 1, null, CardPilePosition.Bottom);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || amount <= 0m || Amount <= 0 || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return Math.Max(0.55m, 1m - (0.15m * Amount));
    }
}


public sealed class IcebreakPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/icebreak_power.png",
        "res://CrimsonSolitaire/images/powers/icebreak_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<Frozen>()];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || !HoldsFrozen(target))
        {
            return 1m;
        }

        return 1m + (Amount / 100m);
    }

    internal static bool HoldsFrozen(Creature? target)
    {
        Player? player = target?.Player;
        if (player == null)
        {
            return false;
        }

        return PileTypeExtensions.GetPile(PileType.Hand, player).Cards.Any(card => card is Frozen);
    }
}

public sealed class CasterArmorPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/caster_armor_power.png",
        "res://CrimsonSolitaire/images/powers/caster_armor_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DamageDecrease", 40m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || cardSource?.Type != CardType.Attack)
        {
            return 1m;
        }

        return 1m - (DynamicVars["DamageDecrease"].BaseValue / 100m);
    }
}

public sealed class BreakthroughPower : ModPowerTemplate
{
    public const int Threshold = 8;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/breakthrough_power.png",
        "res://CrimsonSolitaire/images/powers/breakthrough_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Threshold", Threshold)];
}



public sealed class HowlingArmorPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/howling_armor_power.png",
        "res://CrimsonSolitaire/images/powers/howling_armor_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DamageDecrease", 50m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || Amount <= 0 || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return 1m - DynamicVars["DamageDecrease"].BaseValue / 100m;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Amount <= 0)
        {
            return;
        }

        await PowerCmd.Decrement(this);
    }
}

public sealed class BloodboilPower : ModPowerTemplate
{
    public const int MaxStacks = 5;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/bloodboil_power.png",
        "res://CrimsonSolitaire/images/powers/bloodboil_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || Owner.IsDead || creature.IsPlayer || creature == Owner || Amount >= MaxStacks)
        {
            return;
        }

        Flash();
        await PowerCmd.ModifyAmount(choiceContext, this, 1, Owner, null, false);
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, null, false);
    }
}

public sealed class SolitudePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/solitude_power.png",
        "res://CrimsonSolitaire/images/powers/solitude_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class UnblockedMelodyPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/unblocked_melody_power.png",
        "res://CrimsonSolitaire/images/powers/unblocked_melody_power.png");

    // 漂泊颂偶身上的旋律多一条规则：半血后的齐奏。
    protected override string SmartDescriptionLocKey =>
        IsMutable && Owner?.Monster is CrimsonSolitaire.Homeland.Monsters.WanderingPuppet ? Id.Entry + ".puppetDescription" : base.SmartDescriptionLocKey;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || Owner.IsDead || Amount <= 0)
        {
            return;
        }

        List<Creature> exposed = participants.Where(creature => creature.IsPlayer && creature.IsAlive && creature.Block <= 0).ToList();
        if (exposed.Count == 0)
        {
            return;
        }

        Flash();
        foreach (Creature player in exposed)
        {
            await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Move, null, null);
        }
    }
}

public sealed class RampagePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/rampage_power.png",
        "res://CrimsonSolitaire/images/powers/rampage_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class NeuralInjuryPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/neural_injury_power.png",
        "res://CrimsonSolitaire/images/powers/neural_injury_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public static async Task Inflict(Creature target, Creature source)
    {
        await PowerCmd.Apply<NeuralInjuryPower>(new ThrowingPlayerChoiceContext(), target, 1, source, null, false);
        NeuralInjuryPower? injury = target.GetPower<NeuralInjuryPower>();
        if (injury == null || injury.Amount < 3)
        {
            return;
        }

        await PowerCmd.Remove(injury);
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, 12, ValueProp.Move, null, null);
    }
}

public sealed class PhantomVeilPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/phantom_veil_power.png",
        "res://CrimsonSolitaire/images/powers/phantom_veil_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m)
        {
            return 1m;
        }

        return 0m;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner)
        {
            await PowerCmd.Decrement(this);
        }
    }

    // 出手就露了身形。不散的话，每回合只有一两下攻击的牌组会永远打不穿。
    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Owner && Owner.IsAlive)
        {
            await PowerCmd.Remove(this);
        }
    }
}

public sealed class DollRetortPower : ModPowerTemplate
{
    private bool _answered;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/doll_retort_power.png",
        "res://CrimsonSolitaire/images/powers/doll_retort_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _answered = false;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_answered || target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || (dealer?.Player ?? dealer?.PetOwner) == null || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        _answered = true;
        Flash();
        int bite = Math.Max(1, Amount);
        foreach (Creature foe in target.CombatState?.PlayerCreatures.Where(creature => creature.IsAlive) ?? [])
        {
            await CreatureCmd.Damage(choiceContext, [foe], bite, ValueProp.Move, Owner);
        }
    }
}

public sealed class CurtainCallPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/curtain_call_power.png",
        "res://CrimsonSolitaire/images/powers/curtain_call_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class SlugBurstPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/slug_burst_power.png",
        "res://CrimsonSolitaire/images/powers/slug_burst_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner || Owner.CombatState == null || Amount <= 0)
        {
            return;
        }

        List<Creature> players = Owner.CombatState.PlayerCreatures.Where(opponent => opponent.IsAlive).ToList();
        foreach (Creature player in players)
        {
            // 来源已经死亡的伤害会被游戏吞掉，所以这里不写来源。
            await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Move, null, null);
        }

        foreach (Creature ally in Owner.CombatState.GetTeammatesOf(Owner))
        {
            if (ally.IsAlive && ally.Monster is RatKing king)
            {
                king.NoteSlugDown();
            }
        }
    }
}

// 带着它的敌人，会因为玩家手里的 D12 爆炸而获得力量。结算在 D12 里。
public sealed class DetonatorPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/detonator_power.png",
        "res://CrimsonSolitaire/images/powers/detonator_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<D12>()];
}
