using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.SunsetCourt.Relics;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.BloodMoon.Monsters;

public sealed class Lucien : SolitaireMonster
{
    private bool _calledShade;

    private MoveState? _skill;

    private MoveState? _laterSlip;

    public override string SceneName => "lucien";

    public override int MinInitialHp => Tough(228, 210);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(13, 12);

    private int SkillDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cut = new("CUT_MOVE", _ => Hit(CutDamage, 1), new SingleAttackIntent(CutDamage), new DebuffIntent(false));
        MoveState skill = new("SKILL_MOVE", _ => Hit(SkillDamage, 2), new MultiAttackIntent(SkillDamage, 2), new DebuffIntent(false));
        MoveState summon = new("SLIP_SUMMON_MOVE", SlipSummon, new SummonIntent(), new BuffIntent());
        MoveState slip = new("SLIP_MOVE", Slip, new BuffIntent());
        cut.FollowUpState = skill;
        skill.FollowUpState = summon;
        summon.FollowUpState = cut;
        slip.FollowUpState = cut;
        _skill = skill;
        _laterSlip = slip;
        return Chain(cut, skill, summon, slip);
    }

    private async Task SlipSummon(IReadOnlyList<Creature> targets)
    {
        await PerformSlip(true);
        if (_skill != null && _laterSlip != null)
        {
            _skill.FollowUpState = _laterSlip;
        }
    }

    private Task Slip(IReadOnlyList<Creature> targets) => PerformSlip(false);

    private async Task PerformSlip(bool summon)
    {
        PlayCast();
        if (summon)
        {
            await CreatureCmd.TriggerAnim(Creature, "Summon", 0.45f);
        }

        await ApplyPower<PhantomVeilPower>(Creature, 1);
        if (summon)
        {
            await CallShade();
        }

        foreach (Creature shade in OtherAllies().Where(creature => creature.Monster is OminousShade))
        {
            await PowerCmd.Apply<PhantomVeilPower>(new ThrowingPlayerChoiceContext(), shade, 1, Creature, null, false);
        }
    }

    private async Task CallShade()
    {
        if (_calledShade || CombatState == null)
        {
            return;
        }

        _calledShade = true;
        MonsterModel monster = ModelDb.Monster<OminousShade>().ToMutable();
        if (monster is OminousShade shade)
        {
            shade.OpeningOffset = 0;
        }

        Creature summoned = CombatState.CreateCreature(monster, CombatSide.Enemy, null);
        await CreatureCmd.Add(summoned);
        summoned.PrepareForNextTurn(CombatState.Players.Select(player => player.Creature), true);
    }

    private async Task Hit(int damage, int hits)
    {
        await Strike(damage, hits, sfx: "e_imp_sword_n", effect: "common_hit_01");
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Summon", new AnimState("Skill_1_Appear", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class OminousShade : SolitaireMonster
{
    public override string SceneName => "ominous_shade";

    public override int MinInitialHp => Tough(70, 64);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cut = new("CUT_MOVE", _ => Hit(CutDamage), new SingleAttackIntent(CutDamage), new DebuffIntent(false));
        MoveState shroud = new("SHROUD_MOVE", Shroud, new DefendIntent());
        cut.FollowUpState = shroud;
        shroud.FollowUpState = cut;
        return Chain(cut, shroud);
    }

    private async Task Shroud(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
    }

    private async Task Hit(int damage)
    {
        await Strike(damage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

public sealed class SadLock : SolitaireMonster
{
    private int _curtain = 3;

    public override string SceneName => "sad_lock";

    public override int MinInitialHp => Tough(230, 210);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(11, 10);

    private int TollDamage => Deadly(24, 20);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DollRetortPower>(Creature, 8);
        _curtain = 3;
        await SyncCurtain();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", Slam, new MultiAttackIntent(SlamDamage, 2));
        MoveState slamAgain = new("SLAM_AGAIN_MOVE", Slam, new MultiAttackIntent(SlamDamage, 2));
        MoveState mend = new("MEND_MOVE", Mend, new HealIntent());
        MoveState toll = new("TOLL_MOVE", Toll, new SingleAttackIntent(TollDamage));
        slam.FollowUpState = slamAgain;
        slamAgain.FollowUpState = mend;
        mend.FollowUpState = toll;
        toll.FollowUpState = slam;
        return Chain(slam, slamAgain, mend, toll);
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        await TickCurtain();
        await Strike(SlamDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task Mend(IReadOnlyList<Creature> targets)
    {
        await TickCurtain();
        PlayCast();
        bool silenced = CombatState.Players.Any(player => player.Relics.Any(relic => relic is BlankWill));
        if (!silenced)
        {
            await CreatureCmd.Heal(Creature, 10, true);
        }
    }

    private async Task Toll(IReadOnlyList<Creature> targets)
    {
        await Strike(TollDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        _curtain = 3;
        await SyncCurtain();
    }

    private async Task TickCurtain()
    {
        if (_curtain > 0)
        {
            _curtain--;
        }

        await SyncCurtain();
    }

    private async Task SyncCurtain()
    {
        CurtainCallPower? shown = Creature.GetPower<CurtainCallPower>();
        if (_curtain <= 0)
        {
            if (shown != null)
            {
                await PowerCmd.Remove(shown);
            }

            return;
        }

        if (shown == null)
        {
            await ApplyPower<CurtainCallPower>(Creature, _curtain);
            return;
        }

        int delta = _curtain - shown.Amount;
        if (delta != 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), shown, delta, Creature, null, false);
        }
    }
}
