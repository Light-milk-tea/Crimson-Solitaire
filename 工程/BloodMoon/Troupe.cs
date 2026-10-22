using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.Vfx;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Scaffolding.Content;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.BloodMoon.Monsters;

public sealed class LaughingAudience : SolitaireMonster
{
    public override string SceneName => "laughing_audience";

    public override int MinInitialHp => Tough(ByAct(44, 52, 78), ByAct(40, 48, 72));

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(ByAct(8, 9, 12), ByAct(7, 8, 11));

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Hit(SlashDamage, 1, true), new SingleAttackIntent(SlashDamage), new DebuffIntent(false));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent());
        MoveState encore = new("ENCORE_MOVE", Encore, new DefendIntent());
        slash.FollowUpState = brace;
        brace.FollowUpState = encore;
        encore.FollowUpState = slash;
        return Chain(slash, brace, encore);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(8);
    }

    private async Task Encore(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(6);
        await GiveBlock(OtherAllies(), 8);
    }

    private async Task Hit(int damage, int hits, bool injure)
    {
        await Strike(damage, hits, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (!injure)
        {
            return;
        }

        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

public sealed class CrimsonSinger : SolitaireMonster
{
    public override string SceneName => "crimson_singer";

    public override int MinInitialHp => Tough(ByAct(42, 56, 84), ByAct(38, 52, 78));

    public override int MaxInitialHp => MinInitialHp;

    private int SongDamage => Deadly(ByAct(7, 9, 11), ByAct(6, 8, 10));

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ApplausePower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState song = new("SONG_MOVE", _ => Hit(SongDamage), new SingleAttackIntent(() => SongDamage));
        MoveState rest = new("REST_MOVE", Rest, new DefendIntent());
        MoveState refrain = new("REFRAIN_MOVE", Refrain, new DebuffIntent(false), new DefendIntent());
        song.FollowUpState = rest;
        rest.FollowUpState = refrain;
        refrain.FollowUpState = song;
        return Chain(song, rest, refrain);
    }

    private async Task Rest(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(10);
    }

    private async Task Refrain(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(8);
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }

    private Task Hit(int damage) =>
        Strike(damage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
}

public sealed class TheaterAssembly : SolitaireMonster
{
    public override string SceneName => "theater_assembly";

    public override int MinInitialHp => Tough(148, 136);

    public override int MaxInitialHp => MinInitialHp;

    private int HaulDamage => Deadly(14, 12);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState haul = new("HAUL_MOVE", Haul, new SingleAttackIntent(HaulDamage));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent());
        haul.FollowUpState = brace;
        brace.FollowUpState = haul;
        return Chain(haul, brace);
    }

    private Task Haul(IReadOnlyList<Creature> targets) =>
        Strike(HaulDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(12);
    }
}

public sealed class LittleSurprise : SolitaireMonster
{
    private bool _detonated;

    public override string SceneName => "little_surprise";

    public override int MinInitialHp => Tough(ByAct(24, 30, 38), ByAct(22, 26, 34));

    public override int MaxInitialHp => MinInitialHp;

    private int BurstDamage => Deadly(ByAct(8, 10, 13), ByAct(7, 9, 12));

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState drift = new("DRIFT_MOVE", Drift, new BuffIntent());
        MoveState hover = new("HOVER_MOVE", Drift, new BuffIntent());
        MoveState burst = new("BURST_MOVE", Burst, new SingleAttackIntent(BurstDamage), new DebuffIntent(false));
        drift.FollowUpState = hover;
        hover.FollowUpState = burst;
        burst.FollowUpState = drift;
        return Chain(drift, hover, burst);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Move", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented)
        {
            await Detonate();
        }

        await base.AfterDeath(choiceContext, creature, wasRemovalPrevented, deathAnimLength);
    }

    private async Task Drift(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyPower<FusePower>(Creature, 1);
    }

    private async Task Burst(IReadOnlyList<Creature> targets)
    {
        await Detonate();
        if (Creature.IsAlive)
        {
            await CreatureCmd.Kill(Creature);
        }
    }

    private async Task Detonate()
    {
        if (_detonated || CombatState == null)
        {
            return;
        }

        _detonated = true;
        await Strike(BurstDamage, sfx: "e_skill_wc4explo", effect: "mocock_attack_01_hit");
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

public sealed class ApplausePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || Owner.CombatState == null)
        {
            return;
        }

        await PowerCmd.ModifyAmount(choiceContext, this, 1, Owner, null, false);
        if (Amount < 4)
        {
            return;
        }

        await PowerCmd.ModifyAmount(choiceContext, this, -4, Owner, null, false);
        List<Creature> allies = Owner.CombatState.GetTeammatesOf(Owner).Where(creature => creature.IsAlive).ToList();
        if (Owner.IsAlive && !allies.Contains(Owner))
        {
            allies.Add(Owner);
        }

        foreach (Creature ally in allies)
        {
            await PowerCmd.Apply<AriaPower>(choiceContext, ally, 3, Owner, null, false);
        }
    }
}

public sealed class AriaPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
        {
            return 0m;
        }

        return Amount;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Amount <= 0)
        {
            return;
        }

        await PowerCmd.Remove(this);
    }
}

public sealed class HaulPower : ModPowerTemplate
{
    public const int Threshold = 10;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class FusePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}
