using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class WanderingPuppet : SolitaireMonster
{
    public override string SceneName => "wandering_puppet";

    public override int MinInitialHp => Tough(156, 144);

    public override int MaxInitialHp => MinInitialHp;

    private int StrikeDamage => Deadly(9, 8);

    private int NoteDamage => Deadly(5, 4);

    private int ChordDamage => Deadly(7, 6);

    private int MelodyDamage => Deadly(6, 5);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<UnblockedMelodyPower>(Creature, MelodyDamage);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState play = new("PLAY_MOVE", _ => Strike(StrikeDamage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m"), new SingleAttackIntent(StrikeDamage));
        MoveState note = new("NOTE_MOVE", _ => Strike(NoteDamage, animation: "Move", sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m"), new SingleAttackIntent(NoteDamage));
        MoveState chord = new("CHORD_MOVE", _ => Strike(ChordDamage, 2, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m"), new MultiAttackIntent(ChordDamage, 2));
        play.FollowUpState = note;
        note.FollowUpState = chord;
        chord.FollowUpState = play;
        return Chain(play, note, chord);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle_1", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Move", new AnimState("Move", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class Abandoned : SolitaireMonster
{
    private const int RampageCap = 6;

    public override string SceneName => "the_abandoned";

    public override int MinInitialHp => Tough(168, 156);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RampagePower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new RepeatingAttackIntent(() => SlashDamage, PredictedSlashHits), new BuffIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(SlashDamage, 2), new BuffIntent());
        MoveState slashAgain = new("SLASH_AGAIN_MOVE", Slash, new RepeatingAttackIntent(() => SlashDamage, PredictedSlashHits), new BuffIntent());
        MoveState rest = new("REST_MOVE", Rest, new DefendIntent());
        slash.FollowUpState = flurry;
        flurry.FollowUpState = slashAgain;
        slashAgain.FollowUpState = rest;
        rest.FollowUpState = slash;
        return Chain(slash, flurry, slashAgain, rest);
    }

    private int PredictedSlashHits()
    {
        int stacks = IsMutable ? Creature.GetPower<RampagePower>()?.Amount ?? 0 : 0;
        int next = stacks >= RampageCap ? stacks : stacks + 1;
        return next >= 3 ? 2 : 1;
    }

    private async Task Slash(IReadOnlyList<Creature> targets)
    {
        int hits = await PushRampage() >= 3 ? 2 : 1;
        await Strike(SlashDamage, hits, "Attack", sfx: "e_imp_sword_h", effect: "common_hit_01");
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        await PushRampage();
        await Strike(SlashDamage, 2, "Attack", sfx: "e_imp_sword_h", effect: "common_hit_01");
    }

    private async Task<int> PushRampage()
    {
        RampagePower? rampage = Creature.GetPower<RampagePower>();
        int stacks = rampage?.Amount ?? 0;
        if (stacks >= RampageCap)
        {
            return stacks;
        }

        if (rampage == null)
        {
            await ApplyPower<RampagePower>(Creature, 1);
        }
        else
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), rampage, 1, Creature, null, false);
        }

        await ApplyStrength(1);
        return stacks + 1;
    }

    private async Task Rest(IReadOnlyList<Creature> targets)
    {
        RampagePower? rampage = Creature.GetPower<RampagePower>();
        int stacks = rampage?.Amount ?? 0;
        if (rampage != null && stacks > 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), rampage, -stacks, Creature, null, false);
        }

        StrengthPower? strength = Creature.GetPower<StrengthPower>();
        if (strength != null && stacks > 0)
        {
            int remove = Math.Min(strength.Amount, stacks);
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), strength, -remove, Creature, null, false);
        }

        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(16);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack_1", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
