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

    private MoveState? _finale;

    private MoveState? _encore;

    private bool _doubled;

    public override string SceneName => "lucien";

    public override int MinInitialHp => Tough(450, 425) + Dread(40);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(25, 20);

    private int SkillDamage => Deadly(16, 12);

    private int FinaleDamage => Deadly(45, 34);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cut = new("CUT_MOVE", _ => Hit(CutDamage, 1), new SingleAttackIntent(CutDamage), new DebuffIntent(false));
        MoveState skill = new("SKILL_MOVE", Whirl, new MultiAttackIntent(SkillDamage, 2), new DebuffIntent(false));
        MoveState summon = new("SLIP_SUMMON_MOVE", SlipSummon, new SummonIntent(), new BuffIntent());
        MoveState slip = new("SLIP_MOVE", Slip, new BuffIntent());
        cut.FollowUpState = skill;
        skill.FollowUpState = summon;
        MoveState finale = new("FINALE_MOVE", _ => Strike(FinaleDamage, animation: "Skill", sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(FinaleDamage));
        summon.FollowUpState = finale;
        slip.FollowUpState = finale;
        finale.FollowUpState = cut;
        // 半血后幻纱变成两层，不再点血钻，三拍一轮；影子已经倒下的话再唤一次。
        MoveState encore = new("SLIP_ENCORE_MOVE", SlipEncore, new SummonIntent(), new BuffIntent());
        encore.FollowUpState = finale;
        _skill = skill;
        _laterSlip = slip;
        _finale = finale;
        _encore = encore;
        return Chain(cut, skill, summon, slip, finale, encore);
    }

    private async Task Whirl(IReadOnlyList<Creature> targets)
    {
        await Hit(SkillDamage, 2, "Skill");
        if (_skill == null || _finale == null || !Wounded || _doubled)
        {
            return;
        }

        _doubled = true;
        _finale.FollowUpState = _skill;
        bool shaded = OtherAllies().Any(creature => creature.Monster is OminousShade);
        _skill.FollowUpState = shaded || !CanSummon ? _laterSlip : _encore;
    }

    private async Task SlipEncore(IReadOnlyList<Creature> targets)
    {
        _calledShade = false;
        await PerformSlip(true);
        if (_skill != null)
        {
            _skill.FollowUpState = _laterSlip;
        }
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
        await CreatureCmd.TriggerAnim(Creature, "Slip", 0.45f);

        int layers = (_doubled ? 2 : 1) - (Creature.GetPower<PhantomVeilPower>()?.Amount ?? 0);
        if (layers > 0)
        {
            await ApplyPower<PhantomVeilPower>(Creature, layers);
        }

        // 下半场节奏已经更快，不再叠力量，也不再替影子补幻纱。
        if (!_doubled)
        {
            await ApplyStrength(2);
        }

        if (summon)
        {
            await CallShade();
        }
        else if (_doubled)
        {
            return;
        }

        foreach (Creature shade in OtherAllies().Where(creature => creature.Monster is OminousShade && creature.GetPower<PhantomVeilPower>() == null))
        {
            await PowerCmd.Apply<PhantomVeilPower>(new ThrowingPlayerChoiceContext(), shade, 1, Creature, null, false);
        }
    }

    private async Task CallShade()
    {
        if (_calledShade || !CanSummon)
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

    private async Task Hit(int damage, int hits, string animation = "Attack")
    {
        await Strike(damage, hits, animation, sfx: "e_imp_sword_n", effect: "common_hit_01");
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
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
        AddClip(animator, idle, "Skill", "Skill_2");
        AnimState appear = new("Skill_1_Appear", false) { NextState = idle };
        AddClip(animator, appear, "Slip", "Skill_1_Disapear");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class OminousShade : SolitaireMonster
{
    public override string SceneName => "ominous_shade";

    public override int MinInitialHp => Tough(70, 64);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(13, 12);

    private int StabDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cut = new("CUT_MOVE", _ => Hit(CutDamage), new SingleAttackIntent(CutDamage), new DebuffIntent(false));
        MoveState shroud = new("SHROUD_MOVE", Shroud, new DefendIntent());
        cut.FollowUpState = shroud;
        MoveState stab = new("STAB_MOVE", _ => Strike(StabDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01"), new MultiAttackIntent(StabDamage, 2));
        shroud.FollowUpState = stab;
        stab.FollowUpState = cut;
        return Chain(cut, shroud, stab);
    }

    private async Task Shroud(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
    }

    private async Task Hit(int damage)
    {
        await Strike(damage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

public sealed class SadLock : SolitaireMonster
{
    private int _curtain = 3;

    public override string SceneName => "sad_lock";

    public override int MinInitialHp => Tough(550, 495) + Dread(40);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(21, 16);

    // 修补时露出锁芯：那回合打够血，落幕的力道就少一半。
    private const int Keyhole = 40;

    private int TollDamage => ChargePower.Scale(this, Deadly(54, 44));

    private int TwinTollDamage => ChargePower.Scale(this, Deadly(30, 26));

    private MoveState? _slam;

    private MoveState? _slamAgain;

    private MoveState? _mend;

    private MoveState? _toll;

    private MoveState? _twinToll;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DollRetortPower>(Creature, 9);
        _curtain = 3;
        await SyncCurtain();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", Slam, new MultiAttackIntent(SlamDamage, 2));
        MoveState slamAgain = new("SLAM_AGAIN_MOVE", Slam, new MultiAttackIntent(SlamDamage, 2));
        MoveState mend = new("MEND_MOVE", Mend, new HealIntent(), new BuffIntent());
        MoveState toll = new("TOLL_MOVE", Toll, new SingleAttackIntent(() => TollDamage));
        slam.FollowUpState = slamAgain;
        slamAgain.FollowUpState = mend;
        mend.FollowUpState = toll;
        toll.FollowUpState = slam;
        // 半血后倒数少一拍，落幕改成左右各砸一下。
        MoveState twinToll = new("TWIN_TOLL_MOVE", TwinToll, new RepeatingAttackIntent(() => TwinTollDamage, () => 2));
        twinToll.FollowUpState = slam;
        _slam = slam;
        _slamAgain = slamAgain;
        _mend = mend;
        _toll = toll;
        _twinToll = twinToll;
        return Chain(slam, slamAgain, mend, toll, twinToll);
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        await TickCurtain();
        if (Wounded && _curtain == 2 && _slam != null)
        {
            _slam.FollowUpState = _mend;
            await TickCurtain();
        }
        else if (_slam != null)
        {
            _slam.FollowUpState = Wounded ? _mend : _slamAgain;
        }

        await Strike(SlamDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task Mend(IReadOnlyList<Creature> targets)
    {
        await TickCurtain();
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Mend", 0.9f);
        bool silenced = CombatState.Players.Any(player => player.Relics.Any(relic => relic is BlankWill));
        if (!silenced)
        {
            await CreatureCmd.Heal(Creature, 20, true);
        }

        await ApplyStrength(Deadly(3, 2));
        await ApplyPower<ChargePower>(Creature, Keyhole);
        if (_mend != null)
        {
            _mend.FollowUpState = Wounded ? _twinToll : _toll;
        }
    }

    private async Task TwinToll(IReadOnlyList<Creature> targets)
    {
        await Strike(TwinTollDamage, 2, animation: "Toll", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ChargePower.Spend(Creature);
        _curtain = 2;
        await SyncCurtain();
    }

    private async Task Toll(IReadOnlyList<Creature> targets)
    {
        await Strike(TollDamage, animation: "Toll", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ChargePower.Spend(Creature);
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

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        AddClip(animator, idle, "Attack", "Attack");
        AddClip(animator, idle, "Toll", "Skill_3");
        // 捂着脸修补自己：抬手、停一会儿、放下。
        AnimState lower = new("Skill_1_End", false) { NextState = idle };
        AnimState hold = new("Skill_1_Loop", false) { NextState = lower };
        AddClip(animator, hold, "Mend", "Skill_1_Start");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
