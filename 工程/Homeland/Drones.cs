using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class ArtsMaster : SolitaireMonster
{
    public override string SceneName => "reunion_arts_master";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.45f;

    public override int MinInitialHp => Tough(42, 40);

    public override int MaxInitialHp => Tough(46, 44);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int BeamDamage => Deadly(4, 3);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState beam = new("ARTS_BEAM_MOVE", _ => Fire(), new MultiAttackIntent(BeamDamage, 3));
        MoveState beamAgain = new("ARTS_BEAM_MOVE_2", _ => Fire(), new MultiAttackIntent(BeamDamage, 3));
        MoveState overcharge = new("OVERCHARGE_MOVE", Overcharge, new BuffIntent());
        beam.FollowUpState = beamAgain;
        beamAgain.FollowUpState = overcharge;
        overcharge.FollowUpState = beam;
        return Chain(beam, beam, beamAgain, overcharge);
    }

    private Task Fire() =>
        Strike(BeamDamage, 3, hitDelay: 0.45f, sfx: "e_atk_magic_n", effect: "lazerd_attack_01_hit", startEffect: "lazerd_attack_01_start", flightEffect: "lazerd_attack_01_trail");

    private async Task Overcharge(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(Deadly(3, 2));
    }
}
