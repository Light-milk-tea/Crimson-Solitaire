using MegaCrit.Sts2.Core.Models;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class Bombtail : SolitaireMonster
{
    public override string SceneName => "bombtail";

    public override int MinInitialHp => Tough(36, 32);

    public override int MaxInitialHp => MinInitialHp;

    private int BombDamage => Deadly(11, 9);

    private int PassDamage => Deadly(6, 5);

    // 倒下就炸，格挡挡得住：什么时候打掉它要挑时机。
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<SlugBurstPower>(Creature, Deadly(8, 6));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState drop = new("DROP_MOVE", _ => Strike(BombDamage, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit"), new SingleAttackIntent(BombDamage));
        MoveState pass = new("PASS_MOVE", _ => Strike(PassDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(PassDamage));
        drop.FollowUpState = pass;
        pass.FollowUpState = drop;
        return Chain(drop, pass);
    }
}
