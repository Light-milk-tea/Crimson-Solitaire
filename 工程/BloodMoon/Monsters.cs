using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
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

    public override int MinInitialHp => Tough(200, 186);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(13, 12);

    private int SkillDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cut = new("CUT_MOVE", _ => Hit(CutDamage, 1), new SingleAttackIntent(CutDamage), new DebuffIntent(false));
        MoveState skill = new("SKILL_MOVE", _ => Hit(SkillDamage, 2), new MultiAttackIntent(SkillDamage, 2), new DebuffIntent(false));
        MoveState summon = new("SLIP_SUMMON_MOVE", SlipSummon, new SummonIntent(), new BuffIntent(), new DefendIntent());
        MoveState slip = new("SLIP_MOVE", Slip, new BuffIntent(), new DefendIntent());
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
        SolitaireSfx.Play("e_skill_buff");
        if (summon)
        {
            await CreatureCmd.TriggerAnim(Creature, "Summon", 0.45f);
        }

        await GainBlock(14);
        await ApplyPower<PhantomVeilPower>(Creature, 1);
        if (summon)
        {
            await CallShade();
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
            shade.OpeningOffset = 1;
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
        MoveState veil = new("VEIL_MOVE", Veil, new BuffIntent());
        MoveState shroud = new("SHROUD_MOVE", Shroud, new DefendIntent());
        cut.FollowUpState = veil;
        veil.FollowUpState = shroud;
        shroud.FollowUpState = cut;
        return Chain(cut, veil, shroud);
    }

    private async Task Veil(IReadOnlyList<Creature> targets)
    {
        await ApplyPower<PhantomVeilPower>(Creature, 1);
    }

    private async Task Shroud(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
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
    private int _turns;

    public override string SceneName => "sad_lock";

    public override int MinInitialHp => Tough(180, 168);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(10, 9);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DollRetortPower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", Slam, new MultiAttackIntent(SlamDamage, 2));
        MoveState mend = new("MEND_MOVE", Mend, new BuffIntent());
        MoveState barrier = new("BARRIER_MOVE", Barrier, new DefendIntent());
        slam.FollowUpState = mend;
        mend.FollowUpState = barrier;
        barrier.FollowUpState = slam;
        return Chain(slam, slam, mend, barrier);
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        _turns++;
        await Strike(SlamDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task Mend(IReadOnlyList<Creature> targets)
    {
        bool warn = _turns >= 6;
        _turns++;
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.Heal(Creature, 8, true);
        if (!warn)
        {
            return;
        }

        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await ApplyPower<FinalCurtainPower>(foe, 1);
        }
    }

    private async Task Barrier(IReadOnlyList<Creature> targets)
    {
        _turns++;
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(12);
        if (_turns < 6)
        {
            return;
        }

        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            FinalCurtainPower? curtain = foe.GetPower<FinalCurtainPower>();
            if (curtain != null)
            {
                await PowerCmd.Remove(curtain);
            }

            int toll = Math.Max(1, foe.MaxHp / 5);
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), foe, toll, ValueProp.Move, null, null);
        }
    }
}
