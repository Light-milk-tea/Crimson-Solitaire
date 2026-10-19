using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class SpecOpsCaster : SolitaireMonster
{
    public override string SceneName => "reunion_spec_ops_caster";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.7f;

    public override int MinInitialHp => Tough(53, 50);

    public override int MaxInitialHp => Tough(57, 54);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int BlastDamage => Deadly(9, 8);

    private int BarrierBlock => Tough(9, 8);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<PlatingPower>(Creature, 4);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState blast = new("ARTS_BLAST_MOVE", Blast, new SingleAttackIntent(BlastDamage), new DebuffIntent(false));
        MoveState corrosion = new("CORROSION_MOVE", Corrosion, new DebuffIntent(false));
        MoveState barrier = new("ARTS_BARRIER_MOVE", Barrier, new DefendIntent());
        blast.FollowUpState = corrosion;
        corrosion.FollowUpState = barrier;
        barrier.FollowUpState = blast;
        return Chain(blast, blast, corrosion, barrier);
    }

    private async Task Blast(IReadOnlyList<Creature> targets)
    {
        await Strike(BlastDamage, hitDelay: 0.7f, sfx: "e_atk_magic_n", effect: "lunmag_attack_01_hit", startEffect: "lunmag_attack_01_start", flightEffect: "lunmag_attack_01_trail");
        await ApplyPower<WeakPower>(targets.Where(creature => creature.IsAlive), 1);
    }

    private async Task Corrosion(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_atk_magic_n");
        await CreatureCmd.TriggerAnim(Creature, "Attack", 0.7f);
        await ApplyPower<VulnerablePower>(targets.Where(creature => creature.IsAlive), 1);
    }

    private async Task Barrier(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GiveBlock(LivingAllies(), BarrierBlock);
    }

    private IEnumerable<Creature> LivingAllies() =>
        CombatState.GetTeammatesOf(Creature).Where(creature => creature.IsAlive);
}
