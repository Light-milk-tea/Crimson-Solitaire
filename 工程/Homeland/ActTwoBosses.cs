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

    public override int MinInitialHp => Tough(198, 180);

    public override int MaxInitialHp => MinInitialHp;

    private int StrikeDamage => Deadly(9, 8);

    private int NoteDamage => Deadly(5, 4);

    private int ChordDamage => Deadly(7, 6);

    private int MelodyDamage => Deadly(6, 5);

    private MoveState? _play;

    private MoveState? _note;

    private MoveState? _noteFull;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<UnblockedMelodyPower>(Creature, MelodyDamage);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState play = new("PLAY_MOVE", Play, new SingleAttackIntent(StrikeDamage));
        MoveState note = new("NOTE_MOVE", Note, new SingleAttackIntent(NoteDamage), new BuffIntent());
        MoveState noteFull = new("NOTE_FULL_MOVE", Note, new SingleAttackIntent(NoteDamage));
        MoveState chord = new("CHORD_MOVE", _ => Strike(ChordDamage, 2, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m"), new MultiAttackIntent(ChordDamage, 2));
        play.FollowUpState = note;
        note.FollowUpState = chord;
        noteFull.FollowUpState = chord;
        chord.FollowUpState = play;
        _play = play;
        _note = note;
        _noteFull = noteFull;
        return Chain(play, note, noteFull, chord);
    }

    private async Task Play(IReadOnlyList<Creature> targets)
    {
        await Strike(StrikeDamage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        if (_play == null || _note == null || _noteFull == null)
        {
            return;
        }

        int song = Creature.GetPower<UnblockedMelodyPower>()?.Amount ?? 0;
        _play.FollowUpState = song >= MelodyCap ? _noteFull : _note;
    }

    private const int MelodyCap = 11;

    private async Task Note(IReadOnlyList<Creature> targets)
    {
        await Strike(NoteDamage, animation: "Move", sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        UnblockedMelodyPower? song = Creature.GetPower<UnblockedMelodyPower>();
        if (song == null || song.Amount >= MelodyCap)
        {
            return;
        }

        int gain = Math.Min(2, MelodyCap - song.Amount);
        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), song, gain, Creature, null, false);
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

    public override int MinInitialHp => Tough(208, 190);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    private MoveState? _slash;

    private MoveState? _slashPlain;

    private MoveState? _flurry;

    private MoveState? _flurryPlain;

    private MoveState? _slashAgain;

    private MoveState? _slashAgainPlain;

    private MoveState? _rest;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RampagePower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = Attack("SLASH_MOVE", Slash, true);
        MoveState slashPlain = Attack("SLASH_PLAIN_MOVE", Slash, false);
        MoveState flurry = Attack("FLURRY_MOVE", Flurry, true);
        MoveState flurryPlain = Attack("FLURRY_PLAIN_MOVE", Flurry, false);
        MoveState slashAgain = Attack("SLASH_AGAIN_MOVE", Slash, true);
        MoveState slashAgainPlain = Attack("SLASH_AGAIN_PLAIN_MOVE", Slash, false);
        MoveState rest = new("REST_MOVE", Rest, new DefendIntent());
        slash.FollowUpState = flurry;
        slashPlain.FollowUpState = flurry;
        flurry.FollowUpState = slashAgain;
        flurryPlain.FollowUpState = slashAgain;
        slashAgain.FollowUpState = rest;
        slashAgainPlain.FollowUpState = rest;
        rest.FollowUpState = slash;
        _slash = slash;
        _slashPlain = slashPlain;
        _flurry = flurry;
        _flurryPlain = flurryPlain;
        _slashAgain = slashAgain;
        _slashAgainPlain = slashAgainPlain;
        _rest = rest;
        return Chain(slash, slashPlain, flurry, flurryPlain, slashAgain, slashAgainPlain, rest);
    }

    private MoveState Attack(string id, Func<IReadOnlyList<Creature>, Task> action, bool gaining)
    {
        RepeatingAttackIntent intent = id.Contains("FLURRY", StringComparison.Ordinal)
            ? new RepeatingAttackIntent(ShownSlash, () => 2)
            : new RepeatingAttackIntent(ShownSlash, PredictedSlashHits);
        return gaining
            ? new MoveState(id, action, intent, new BuffIntent())
            : new MoveState(id, action, intent);
    }

    private int RampageStacks => IsMutable ? Creature.GetPower<RampagePower>()?.Amount ?? 0 : 0;

    private decimal ShownSlash() => SlashDamage + (RampageStacks >= RampageCap ? 0 : 1);

    private int PredictedSlashHits()
    {
        int next = RampageStacks >= RampageCap ? RampageStacks : RampageStacks + 1;
        return next >= 3 ? 2 : 1;
    }

    private async Task Slash(IReadOnlyList<Creature> targets)
    {
        int hits = await PushRampage() >= 3 ? 2 : 1;
        await Strike(SlashDamage, hits, "Attack", sfx: "e_imp_sword_h", effect: "common_hit_01");
        PointAfterAttack();
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        await PushRampage();
        await Strike(SlashDamage, 2, "Attack", sfx: "e_imp_sword_h", effect: "common_hit_01");
        PointAfterAttack();
    }

    private void PointAfterAttack()
    {
        bool capped = RampageStacks >= RampageCap;
        if (NextMove.Id is "SLASH_MOVE" or "SLASH_PLAIN_MOVE")
        {
            NextMove.FollowUpState = capped ? _flurryPlain : _flurry;
        }
        else if (NextMove.Id is "FLURRY_MOVE" or "FLURRY_PLAIN_MOVE")
        {
            NextMove.FollowUpState = capped ? _slashAgainPlain : _slashAgain;
        }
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
        const int shed = 2;
        RampagePower? rampage = Creature.GetPower<RampagePower>();
        int stacks = rampage?.Amount ?? 0;
        int lost = Math.Min(shed, stacks);
        if (rampage != null && lost > 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), rampage, -lost, Creature, null, false);
        }

        StrengthPower? strength = Creature.GetPower<StrengthPower>();
        if (strength != null && lost > 0)
        {
            int remove = Math.Min(strength.Amount, lost);
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), strength, -remove, Creature, null, false);
        }

        PlayCast();
        await GainBlock(16);
        if (_rest != null)
        {
            _rest.FollowUpState = RampageStacks >= RampageCap ? _slashPlain : _slash;
        }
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
