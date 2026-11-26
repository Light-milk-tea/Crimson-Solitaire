using MegaCrit.Sts2.Core.Models;
using CrimsonSolitaire.Monsters;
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

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState drop = new("DROP_MOVE", _ => Strike(BombDamage, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit"), new SingleAttackIntent(BombDamage));
        MoveState pass = new("PASS_MOVE", _ => Strike(PassDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(PassDamage));
        drop.FollowUpState = pass;
        pass.FollowUpState = drop;
        return Chain(drop, pass);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented && CombatState != null)
        {
            foreach (Creature ally in CombatState.GetTeammatesOf(Creature))
            {
                if (ally.IsAlive && ally.Monster is RatKing king)
                {
                    king.NoteSlugDown();
                }
            }
        }

        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
    }
}
