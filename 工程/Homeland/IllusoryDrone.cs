using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class IllusoryDrone : SolitaireMonster
{
    private bool _armed = true;

    public override string SceneName => "reunion_phantom_drone";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.27f;

    public override int MinInitialHp => Tough(42, 40);

    public override int MaxInitialHp => Tough(46, 44);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int BombDamage => Deadly(10, 10);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bomb = new("ICE_BOMB_MOVE", IceBomb, new SingleAttackIntent(BombDamage), new StatusIntent(1));
        MoveState rearm = new("REARM_MOVE", Rearm, new DefendIntent());
        bomb.FollowUpState = rearm;
        rearm.FollowUpState = bomb;
        return Chain(bomb, bomb, rearm);
    }

    private async Task IceBomb(IReadOnlyList<Creature> targets)
    {
        _armed = false;
        await Strike(BombDamage, hitDelay: 0.27f, sfx: "e_imp_grenade_n", effect: "iced_attack_01_range", flightEffect: "iced_attack_01_trail");
        List<Creature> living = targets.Where(creature => creature.IsAlive).ToList();
        if (living.Count > 0)
        {
            await CardPileCmd.AddToCombatAndPreview<Frozen>(living, PileType.Hand, 1, null, CardPilePosition.Bottom);
        }
    }

    private async Task Rearm(IReadOnlyList<Creature> targets)
    {
        _armed = true;
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Idle", 0f);
        await GainBlock(8);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState armed = new("Idle", true);
        AnimState spent = new("Idle_2", true);
        CreatureAnimator animator = new(armed, controller);
        animator.AddAnyState("Idle", armed, () => _armed);
        animator.AddAnyState("Idle", spent, () => !_armed);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = spent });
        animator.AddAnyState("Dead", new AnimState("Die", false), () => _armed);
        animator.AddAnyState("Dead", new AnimState("Die_2", false), () => !_armed);
        return animator;
    }
}
