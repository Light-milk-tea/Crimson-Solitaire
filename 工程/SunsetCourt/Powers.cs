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

public sealed class RiotGearPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DamageDecrease", 50m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || Amount <= 0)
        {
            return 1m;
        }

        return DynamicVars["DamageDecrease"].BaseValue / 100m;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && !Owner.IsDead && result.UnblockedDamage > 0)
        {
            Flash();
            await PowerCmd.Decrement(this);
        }
    }
}

public sealed class VanishPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldAllowTargeting(Creature target) => target != Owner;
}

public sealed class FlyPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldAllowTargeting(Creature target) => target != Owner;
}

public sealed class TacticalOrderPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/engage_power.png",
        "res://CrimsonSolitaire/images/powers/engage_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target == Owner && amount > 0m && (props & ValueProp.Move) != 0)
        {
            return 0.75m;
        }

        return 1m;
    }
}

public sealed class CoverPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/shield_screen_power.png",
        "res://CrimsonSolitaire/images/powers/shield_screen_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldAllowTargeting(Creature target)
    {
        if (target != Owner && target.Side == Owner.Side)
        {
            return Owner.IsDead;
        }

        return true;
    }
}

public sealed class VengeancePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/vengeance_power.png",
        "res://CrimsonSolitaire/images/powers/vengeance_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || !creature.IsDead || creature == Owner || creature.Side != Owner.Side || Owner.IsDead)
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null, false);
    }
}

public sealed class SecondReloadPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/second_reload_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/second_reload_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!IsMutable || target != Owner || Owner.IsDead || Owner.CurrentHp * 2 >= Owner.MaxHp)
        {
            return;
        }

        Flash();
        SolitaireSfx.Play("e_skill_wcountdown");
        int bombs = Amount;
        await PowerCmd.Remove(this);
        await CardPileCmd.AddToCombatAndPreview<C4>(
            CombatState.PlayerCreatures.Where(creature => creature.IsAlive),
            PileType.Hand,
            bombs,
            null,
            CardPilePosition.Bottom);
    }
}

public sealed class SarkazEmpowerPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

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
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png");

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
        if (target.GetPower<FrozenMarkPower>() != null)
        {
            return;
        }

        await CardPileCmd.AddToCombatAndPreview<Frozen>([target], PileType.Hand, 1, null, CardPilePosition.Bottom);
        await PowerCmd.Apply<FrozenMarkPower>(new ThrowingPlayerChoiceContext(), target, 1, source, null, false);
        if (source.CombatState == null)
        {
            return;
        }

        foreach (Creature ally in source.CombatState.GetTeammatesOf(source).Append(source))
        {
            if (ally.IsAlive && ally.Monster is FrostStag stag)
            {
                await stag.RefreshIntent();
            }
        }
    }

    public static bool IsFrozen(Creature creature) => creature.GetPower<FrozenMarkPower>() != null;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || amount <= 0m || Amount <= 0 || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return Math.Max(0.55m, 1m - (0.15m * Amount));
    }
}

public sealed class IceBurstPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<Frozen>()];

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner || Owner.CombatState == null)
        {
            return;
        }

        bool allyLeft = Owner.CombatState.GetTeammatesOf(Owner).Any(ally => ally != Owner && ally.IsAlive);
        if (!allyLeft)
        {
            return;
        }

        List<Creature> players = Owner.CombatState.GetOpponentsOf(Owner).Where(opponent => opponent.IsAlive).ToList();
        if (players.Count == 0)
        {
            return;
        }

        Flash();
        SolitaireFx.PlayOn(Owner, "snslime_die_01_start");
        await Cmd.Wait(0.95f, false);
        players = players.Where(opponent => opponent.IsAlive).ToList();
        SolitaireSfx.Play("e_skill_bslimeexplo_n");
        foreach (Creature player in players)
        {
            await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Unpowered, null, null);
        }

        List<Creature> living = players.Where(opponent => opponent.IsAlive).ToList();
        if (living.Count > 0)
        {
            await CardPileCmd.AddToCombatAndPreview<Frozen>(living, PileType.Hand, 1, null, CardPilePosition.Bottom);
        }
    }
}

public sealed class IcebreakPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_icebreak_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_icebreak_power.png");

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

public sealed class FrozenMarkPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_icebreak_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_icebreak_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class CasterArmorPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png");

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
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Threshold", Threshold)];
}

public sealed class FrostAuraPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DamageDecrease", 40m)];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || amount <= 0m || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return 1m - (DynamicVars["DamageDecrease"].BaseValue / 100m);
    }
}

public sealed class SlugBurstPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner || Owner.CombatState == null || Amount <= 0)
        {
            return;
        }

        List<Creature> players = Owner.CombatState.GetOpponentsOf(Owner).Where(opponent => opponent.IsAlive).ToList();
        foreach (Creature player in players)
        {
            await CreatureCmd.Damage(choiceContext, [player], Amount, ValueProp.Move, Owner);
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

public sealed class StealthPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldAllowTargeting(Creature target) => target != Owner;
}

public sealed class HowlingArmorPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png");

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
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png");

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
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 2, Owner, null, false);
    }
}

public sealed class SolitudePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_ice_burst_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class UnblockedMelodyPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || Owner.IsDead || Amount <= 0)
        {
            return;
        }

        Creature? player = participants.FirstOrDefault(creature => creature.IsPlayer && creature.IsAlive);
        if (player == null || player.Block > 0)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Move, null, null);
    }
}

public sealed class RampagePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class NeuralInjuryPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/neural_injury_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/neural_injury_power.png");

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
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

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
            await PowerCmd.Remove(this);
        }
    }
}

public sealed class DollRetortPower : ModPowerTemplate
{
    private bool _answered;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png");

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
        if (_answered || target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || dealer?.Player == null || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        _answered = true;
        Flash();
        int bite = Math.Max(1, Amount);
        foreach (Creature foe in target.CombatState?.GetOpponentsOf(Owner).Where(creature => creature.IsAlive) ?? [])
        {
            await CreatureCmd.Damage(choiceContext, [foe], bite, ValueProp.Move, Owner);
        }
    }
}

public sealed class CurtainCallPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class EngagePower : ModPowerTemplate
{
    private sealed class Data
    {
        public int DamageThisTurn;
    }

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/engage_power.png",
        "res://CrimsonSolitaire/images/powers/engage_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override int DisplayAmount => Math.Max(0, Amount - GetInternalData<Data>().DamageThisTurn);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", 0m)];

    protected override object InitInternalData() => new Data();

    private void RefreshRemaining()
    {
        DynamicVars["Remaining"].BaseValue = DisplayAmount;
        InvokeDisplayAmountChanged();
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        RefreshRemaining();
        return base.AfterApplied(applier, cardSource);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power == this)
        {
            RefreshRemaining();
        }

        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Any(creature => creature.Player != null))
        {
            GetInternalData<Data>().DamageThisTurn = 0;
            RefreshRemaining();
        }

        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || dealer?.Player == null || cardSource?.Type != CardType.Attack)
        {
            return Task.CompletedTask;
        }

        if (Owner.Monster is not UrsusCrossbowman crossbow)
        {
            return Task.CompletedTask;
        }

        Data data = GetInternalData<Data>();
        data.DamageThisTurn = Math.Min(Amount, data.DamageThisTurn + result.UnblockedDamage);
        RefreshRemaining();
        if (data.DamageThisTurn >= Amount && crossbow.TryEngage())
        {
            Flash();
        }

        return Task.CompletedTask;
    }
}

public sealed class FinalCurtainPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class CrimsonEdgePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
