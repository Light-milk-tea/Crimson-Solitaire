using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class HeavyDefender : SolitaireMonster
{
    public override string SceneName => "heavy_defender";

    public override int MinInitialHp => Tough(52, 48);

    public override int MaxInitialHp => Tough(56, 52);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int BashDamage => Deadly(10, 9);

    private int HammerDamage => Deadly(12, 11);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BarricadePower>(Creature, 1);
        await GainBlock(12);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState hold = new("HOLD_MOVE", Hold, new DefendIntent());
        MoveState bash = new("SHIELD_BASH_MOVE", _ => Strike(BashDamage, sfx: "e_imp_blunt_n", effect: "common_enemy_hit_01"), new SingleAttackIntent(BashDamage));
        MoveState hammer = new("HAMMER_MOVE", _ => Strike(HammerDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(HammerDamage));
        hold.FollowUpState = bash;
        bash.FollowUpState = hammer;
        hammer.FollowUpState = hold;
        return Chain(hold, hold, bash, hammer);
    }

    private async Task Hold(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(10);
    }
}
