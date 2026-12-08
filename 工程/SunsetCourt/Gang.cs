using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class Sicilian : SolitaireMonster
{
    public bool Crew { get; set; }

    public override string SceneName => "sicilian";

    public override int MinInitialHp => Crew ? Tough(36, 33) : Tough(64, 58);

    public override int MaxInitialHp => MinInitialHp;

    private int ShotDamage => Crew ? Deadly(8, 7) : Deadly(10, 9);

    private int BurstDamage => Crew ? Deadly(5, 4) : Deadly(6, 5);

    // 先打出易伤，再趁易伤连射，这一轮要么先挡要么先解决他。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState shot = new("SHOT_MOVE", Shot, new SingleAttackIntent(ShotDamage), new DebuffIntent(false));
        MoveState burst = new("SHOT_AGAIN_MOVE", _ => Strike(BurstDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01"), new MultiAttackIntent(BurstDamage, 2));
        MoveState fallBack = new("FALL_BACK_MOVE", FallBack, new DefendIntent());
        shot.FollowUpState = burst;
        burst.FollowUpState = fallBack;
        fallBack.FollowUpState = shot;
        return Chain(shot, burst, fallBack);
    }

    private async Task Shot(IReadOnlyList<Creature> targets)
    {
        await Strike(ShotDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        await ApplyPower<VulnerablePower>(targets.Where(creature => creature.IsAlive).ToList(), 1);
    }

    private async Task FallBack(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
    }
}

public sealed class Bruiser : SolitaireMonster
{
    public bool Crew { get; set; }

    public override string SceneName => "bruiser";

    public override int MinInitialHp => Crew ? Tough(38, 35) : Tough(66, 60);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Crew ? Deadly(5, 4) : Deadly(6, 5);

    private int ShoveDamage => Deadly(8, 7);

    private int Windup => Crew ? 1 : 2;

    // 每轮提一次劲，力量不会消退，拖得越久越疼。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState breath = new("BREATH_MOVE", Breath, new BuffIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState brace = new("BRACE_MOVE", Brace, new SingleAttackIntent(ShoveDamage), new DefendIntent());
        breath.FollowUpState = flurry;
        flurry.FollowUpState = brace;
        brace.FollowUpState = breath;
        return Chain(breath, flurry, brace);
    }

    private Task Flurry(IReadOnlyList<Creature> targets) =>
        Strike(PunchDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");

    private async Task Breath(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyStrength(Windup);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        await Strike(ShoveDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await GainBlock(5);
    }
}

public sealed class VeteranBruiser : SolitaireMonster
{
    public override string SceneName => "veteran_bruiser";

    public override int MinInitialHp => Tough(106, 98);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(8, 7);

    private int HaymakerDamage => Deadly(14, 12);

    private MoveState? _haymaker;

    private MoveState? _guard;

    private MoveState? _guardPlain;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<TrainedFistPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent(), new BuffIntent());
        MoveState guardPlain = new("GUARD_PLAIN_MOVE", Guard, new DefendIntent());
        MoveState haymaker = new("HAYMAKER_MOVE", Haymaker, new SingleAttackIntent(HaymakerDamage));
        flurry.FollowUpState = haymaker;
        haymaker.FollowUpState = guard;
        guard.FollowUpState = flurry;
        guardPlain.FollowUpState = flurry;
        _haymaker = haymaker;
        _guard = guard;
        _guardPlain = guardPlain;
        return Chain(flurry, haymaker, guard, guardPlain);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        int strength = Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        if (strength >= 6)
        {
            return;
        }

        await ApplyStrength(Math.Min(2, 6 - strength));
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        if (BlockBelow(targets, TrainedFistPower.Threshold))
        {
            await Pierce(targets, PunchDamage, 2, sfx: "e_imp_blunt_n");
        }
        else
        {
            await Strike(PunchDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        }
    }

    private async Task Haymaker(IReadOnlyList<Creature> targets)
    {
        await Strike(HaymakerDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (_haymaker == null || _guard == null || _guardPlain == null)
        {
            return;
        }

        int strength = Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        _haymaker.FollowUpState = strength >= 6 ? _guardPlain : _guard;
    }
}

public sealed class TrainedFistPower : ModPowerTemplate
{
    public const int Threshold = 8;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/trained_fist_power.png",
        "res://CrimsonSolitaire/images/powers/trained_fist_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
