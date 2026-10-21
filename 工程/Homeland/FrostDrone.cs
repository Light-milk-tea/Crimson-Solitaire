using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class FrostDrone : SolitaireMonster
{
    public override string SceneName => "reunion_frost_drone";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(54, 46);

    public override int MaxInitialHp => Tough(58, 50);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int ColdShieldBlock => Tough(11, 8);

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState field = new("FROST_FIELD_MOVE", FrostField, new StatusIntent(1));
        MoveState shield = new("COLD_SHIELD_MOVE", ColdShield, new DefendIntent());
        field.FollowUpState = shield;
        shield.FollowUpState = field;
        return Chain(field, field, shield);
    }

    private async Task FrostField(IReadOnlyList<Creature> targets)
    {
        List<Creature> living = targets.Where(creature => creature.IsAlive).ToList();
        foreach (Creature target in living)
        {
            SolitaireFx.PlayOn(target, "frostd_buff_01_range");
        }

        SolitaireSfx.Play("e_aoe_frost");
        await Cmd.Wait(0.3f, false);
        if (living.Count > 0)
        {
            await CardPileCmd.AddToCombatAndPreview<Frozen>(living, PileType.Hand, 1, null, CardPilePosition.Bottom);
        }
    }

    private async Task ColdShield(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GiveBlock(CombatState.GetTeammatesOf(Creature).Where(creature => creature.IsAlive), ColdShieldBlock);
    }
}
