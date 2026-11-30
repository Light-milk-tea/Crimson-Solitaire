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
        MoveState encore = new("ENCORE_MOVE", Encore, new DefendIntent(), new DebuffIntent(false));
        slash.FollowUpState = encore;
        encore.FollowUpState = slash;
        return Chain(slash, encore);
    }

    private async Task Encore(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        await GiveBlock(OtherAllies(), 6);
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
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
    private MoveState? _song;

    private MoveState? _refrain;

    private MoveState? _encore;

    public override string SceneName => "crimson_singer";

    public override int MinInitialHp => Tough(146, 132);

    public override int MaxInitialHp => MinInitialHp;

    private int SongDamage => Deadly(13, 11);

    private int EncoreDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ApplausePower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState song = new("SONG_MOVE", Sing, new SingleAttackIntent(SongDamage));
        MoveState refrain = new("REFRAIN_MOVE", Refrain, new DefendIntent(), new DebuffIntent(false));
        MoveState encore = new("ENCORE_MOVE", Encore, new RepeatingAttackIntent(() => EncoreDamage + 3, () => 2), new DebuffIntent(false));
        song.FollowUpState = refrain;
        refrain.FollowUpState = song;
        encore.FollowUpState = refrain;
        _song = song;
        _refrain = refrain;
        _encore = encore;
        return Chain(song, refrain, encore);
    }

    private async Task Sing(IReadOnlyList<Creature> targets)
    {
        await Strike(SongDamage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        await PushApplause();
    }

    private async Task Refrain(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }

        await PushApplause();
    }

    private async Task Encore(IReadOnlyList<Creature> targets)
    {
        await ApplyPower<AriaPower>(Creature, 3);
        await Strike(EncoreDamage, 2, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        ApplausePower? applause = Creature.GetPower<ApplausePower>();
        if (applause != null && applause.Amount > 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), applause, -applause.Amount, Creature, null, false);
        }

        if (_song != null && _refrain != null)
        {
            _song.FollowUpState = _refrain;
            _refrain.FollowUpState = _song;
        }

        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }

    private async Task PushApplause()
    {
        await ApplyPower<ApplausePower>(Creature, 1);
        if ((Creature.GetPower<ApplausePower>()?.Amount ?? 0) < 3 || _encore == null)
        {
            return;
        }

        if (_song != null)
        {
            _song.FollowUpState = _encore;
        }

        if (_refrain != null)
        {
            _refrain.FollowUpState = _encore;
        }
    }
}

public sealed class TheaterAssembly : SolitaireMonster
{
    public override string SceneName => "theater_assembly";

    public override int MinInitialHp => Tough(148, 136);

    public override int MaxInitialHp => MinInitialHp;

    private int HaulDamage => Deadly(13, 12);

    private int ShownSlam()
    {
        int stacks = IsMutable ? Math.Min(3, Creature.GetPower<HaulPower>()?.Amount ?? 0) : 0;
        return HaulDamage + stacks * 6;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState haul = new("HAUL_MOVE", _ => Carry(false), new SingleAttackIntent(HaulDamage), new BuffIntent());
        MoveState load = new("LOAD_MOVE", _ => Carry(true), new SingleAttackIntent(HaulDamage), new BuffIntent());
        MoveState slam = new("SLAM_MOVE", Slam, new SingleAttackIntent(() => ShownSlam()));
        haul.FollowUpState = load;
        load.FollowUpState = slam;
        slam.FollowUpState = haul;
        return Chain(haul, load, slam);
    }

    private async Task Carry(bool second)
    {
        await Strike(HaulDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        HaulPower? haul = Creature.GetPower<HaulPower>();
        int stacks = haul?.Amount ?? 0;
        if (stacks >= 3)
        {
            return;
        }

        if (haul == null)
        {
            await ApplyPower<HaulPower>(Creature, 1);
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), haul, 1, Creature, null, false);
        if (second)
        {
            PlayCast();
        }
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        await Strike(ShownSlam(), sfx: "e_imp_blunt_n", effect: "common_hit_01");
        HaulPower? haul = Creature.GetPower<HaulPower>();
        if (haul != null && haul.Amount > 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), haul, -haul.Amount, Creature, null, false);
        }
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
        MoveState hover = new("HOVER_MOVE", Hover, new BuffIntent());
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

    private async Task Drift(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<FusePower>(Creature, 1);
    }

    private async Task Hover(IReadOnlyList<Creature> targets)
    {
        PlayCast();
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
        await Strike(BurstDamage, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit");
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

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class FusePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/originium_arts_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}
