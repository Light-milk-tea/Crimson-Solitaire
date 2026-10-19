using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class Ghost : SolitaireMonster
{
    public override string SceneName => "ghost";

    public override int MinInitialHp => Tough(32, 28);

    public override int MaxInitialHp => MinInitialHp;

    private int SlipDamage => Deadly(ByAct(7, 8, 11), ByAct(6, 7, 10));

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slip = new("SLIP_MOVE", _ => Strike(SlipDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlipDamage));
        MoveState fade = new("FADE_MOVE", Fade, new DefendIntent());
        MoveState hush = new("HUSH_MOVE", Fade, new DefendIntent());
        slip.FollowUpState = fade;
        fade.FollowUpState = hush;
        hush.FollowUpState = slip;
        return Chain(slip, fade, hush);
    }

    private async Task Fade(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(6);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Move_End", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Move_End", false));
        return animator;
    }
}

public sealed class SlipThroughPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png",
        "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
