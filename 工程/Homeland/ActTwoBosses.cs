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

    public override int MinInitialHp => Tough(376, 350) + Dread(30);

    public override int MaxInitialHp => MinInitialHp;

    private int StrikeDamage => Deadly(14, 13);

    private int NoteDamage => Deadly(9, 8);

    private int ChordDamage => Deadly(10, 9);

    private int MelodyDamage => Deadly(6, 5);

    private MoveState? _play;

    private MoveState? _note;

    private MoveState? _noteFull;

    private MoveState? _chord;

    private MoveState? _tutti;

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
        // 半血后和弦换成齐奏：伤害就是当前的旋律，完全挡住能把旋律压下去。
        MoveState tutti = new("TUTTI_MOVE", Tutti, new RepeatingAttackIntent(() => Song, () => TuttiHits));
        play.FollowUpState = note;
        tutti.FollowUpState = play;
        note.FollowUpState = chord;
        noteFull.FollowUpState = chord;
        chord.FollowUpState = play;
        _play = play;
        _note = note;
        _noteFull = noteFull;
        _chord = chord;
        _tutti = tutti;
        return Chain(play, note, noteFull, chord, tutti);
    }

    private const int TuttiHits = 3;

    // 被挡住一次，旋律退回这么多，但不会低过开场。
    private const int Hushed = 4;

    private int Song => IsMutable ? Creature.GetPower<UnblockedMelodyPower>()?.Amount ?? MelodyDamage : MelodyDamage;

    private async Task Tutti(IReadOnlyList<Creature> targets)
    {
        int before = targets.Sum(creature => creature.CurrentHp);
        await Strike(Song, TuttiHits, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        UnblockedMelodyPower? song = Creature.GetPower<UnblockedMelodyPower>();
        int drop = Math.Min(Hushed, Song - MelodyDamage);
        if (song != null && drop > 0 && targets.Sum(creature => creature.CurrentHp) >= before)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), song, -drop, Creature, null, false);
        }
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

    private bool FullSong => IsMutable && (Creature.GetPower<UnblockedMelodyPower>()?.Amount ?? 0) >= MelodyCap;

    private async Task Note(IReadOnlyList<Creature> targets)
    {
        await Strike(NoteDamage, animation: "Move", sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        if (_note != null && _noteFull != null)
        {
            _note.FollowUpState = _noteFull.FollowUpState = Wounded ? _tutti : _chord;
        }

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
        // 旋律叠满以后换成衣服发亮的待机。
        AnimState idle = new("Idle_1", true);
        AnimState glowing = new("Idle_2", true);
        AnimState attack = new("Attack", false) { NextState = idle };
        AnimState move = new("Move", false) { NextState = idle };
        attack.AddNextState(glowing, () => FullSong);
        move.AddNextState(glowing, () => FullSong);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", glowing, () => FullSong);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Move", move);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class Abandoned : SolitaireMonster
{
    private const int RampageCap = 6;

    public override string SceneName => "the_abandoned";

    public override int MinInitialHp => Tough(376, 350) + Dread(30);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(15, 14);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RampagePower>(Creature, 0);
    }

    // 三连攻势加一次停手。打出血才会更疯，挡得住就一直是这个节奏。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", targets => Rush(targets, SlashHits(), "Attack"), new RepeatingAttackIntent(() => (decimal)SlashDamage, SlashHits));
        MoveState flurry = new("FLURRY_MOVE", targets => Rush(targets, SlashHits() + 1, "Flurry"), new RepeatingAttackIntent(() => (decimal)SlashDamage, () => SlashHits() + 1));
        MoveState slashAgain = new("SLASH_AGAIN_MOVE", targets => Rush(targets, SlashHits(), "Attack"), new RepeatingAttackIntent(() => (decimal)SlashDamage, SlashHits));
        MoveState rest = new("REST_MOVE", Rest, new DefendIntent());
        slash.FollowUpState = flurry;
        flurry.FollowUpState = slashAgain;
        slashAgain.FollowUpState = rest;
        rest.FollowUpState = slash;
        return Chain(slash, flurry, slashAgain, rest);
    }

    private int RampageStacks => IsMutable ? Creature.GetPower<RampagePower>()?.Amount ?? 0 : 0;

    private int SlashHits() => RampageStacks >= 3 ? 2 : 1;

    private async Task Rush(IReadOnlyList<Creature> targets, int hits, string animation)
    {
        int before = targets.Sum(creature => creature.CurrentHp);
        await Strike(SlashDamage, hits, animation, sfx: "e_imp_sword_h", effect: "common_hit_01");
        if (!Creature.IsAlive || RampageStacks >= RampageCap || targets.Sum(creature => creature.CurrentHp) >= before)
        {
            return;
        }

        await ApplyPower<RampagePower>(Creature, 1);
        await ApplyStrength(1);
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
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack_1", false) { NextState = idle });
        AddClip(animator, idle, "Flurry", "Attack_2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
