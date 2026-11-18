using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Powers;

public sealed class BladeDancePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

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

public sealed class StoneShellPower : ModPowerTemplate
{
    private bool _spent;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png");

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
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

}

public sealed class PhalanxLinkPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || Owner.CombatState == null)
        {
            return 1m;
        }

        int allies = Owner.CombatState.GetTeammatesOf(Owner).Count(creature => creature.IsAlive && creature != Owner && creature.Monster is PhalanxSoldier);
        return 0.75m - (0.1m * Math.Min(2, allies));
    }
}

public sealed class ScriptWardPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/concealed_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || dealer?.Monster is Announcer || Owner.CombatState == null)
        {
            return 1m;
        }

        bool guarded = Owner.CombatState.GetTeammatesOf(Owner).Any(creature => creature.IsAlive && creature.Monster is Announcer);
        return guarded ? 0m : 1m;
    }
}

public sealed class SpotlightPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer == null || !dealer.IsPlayer || amount <= 0m || Owner.IsDead || cardSource?.Type != CardType.Attack)
        {
            return 1m;
        }

        return 0.85m;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || Owner.IsDead)
        {
            return;
        }

        Creature? player = participants.FirstOrDefault(creature => creature.IsPlayer && creature.IsAlive);
        if (player == null)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(choiceContext, [player], 3, ValueProp.Move, Owner);
    }
}

public sealed class WardenCoatPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png",
        "res://CrimsonSolitaire/chernobog/images/powers/reunion_patriot_armor_power.png");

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
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class StoneStunPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (card.Owner.Creature != Owner)
        {
            return true;
        }

        return false;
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
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/riot_gear_power.png");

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
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Amount < 3 || !participants.Contains(Owner))
        {
            return;
        }

        PlayerCombatState? combat = Owner.Player?.PlayerCombatState;
        List<CardModel> hand = combat?.Hand.Cards.ToList() ?? [];
        if (hand.Count > 0)
        {
            int turn = Owner.CombatState?.RoundNumber ?? hand.Count;
            CardModel card = hand[Math.Abs(turn) % hand.Count];
            Flash();
            await CardCmd.Discard(choiceContext, card);
        }

        if (Amount > 0)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -Amount, Owner, null, false);
        }
    }
}
