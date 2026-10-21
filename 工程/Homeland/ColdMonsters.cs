using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class Lurker : SolitaireMonster
{
    public override string SceneName => "lurker";

    public override int MinInitialHp => Tough(34, 32);

    public override int MaxInitialHp => Tough(38, 36);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    private int AmbushDamage => Deadly(10, 9);

    private int DaggerDamage => Deadly(5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState ambush = new("AMBUSH_MOVE", Ambush, new SingleAttackIntent(AmbushDamage));
        MoveState daggers = new("DAGGERS_MOVE", Daggers, new MultiAttackIntent(DaggerDamage, 2));
        MoveState hide = new("HIDE_MOVE", Hide, new BuffIntent(), new DefendIntent());
        ambush.FollowUpState = daggers;
        daggers.FollowUpState = hide;
        hide.FollowUpState = ambush;
        return Chain(ambush, ambush, daggers, hide);
    }

    private async Task Ambush(IReadOnlyList<Creature> targets)
    {
        await Reveal();
        await Strike(AmbushDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
    }

    private async Task Daggers(IReadOnlyList<Creature> targets)
    {
        await Reveal();
        await Strike(DaggerDamage, 2, sfx: "e_imp_sword_n");
    }

    private async Task Hide(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(7);
        await ApplyStrength(1);
        await ApplyPower<StealthPower>(Creature, 1);
    }

    private async Task Reveal()
    {
        StealthPower? stealth = Creature.GetPower<StealthPower>();
        if (stealth != null)
        {
            await PowerCmd.Remove(stealth);
        }
    }
}

public sealed class IceSlug : SolitaireMonster
{
    public override string SceneName => "reunion_ice_slug";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(22, 20);

    public override int MaxInitialHp => Tough(26, 24);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    protected override string DeathClip => "";

    private int GnawDamage => Deadly(6, 6);

    private int BurstDamage => Deadly(6, 6);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IceBurstPower>(Creature, BurstDamage);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState gnaw = new("GNAW_MOVE", _ => Strike(GnawDamage, hitDelay: 0.47f, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(GnawDamage));
        MoveState curl = new("CURL_MOVE", Curl, new DefendIntent());
        gnaw.FollowUpState = curl;
        curl.FollowUpState = gnaw;
        return Chain(gnaw, gnaw, curl);
    }

    private async Task Curl(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(4);
    }
}

public sealed class Icecleaver : SolitaireMonster
{
    public override string SceneName => "reunion_yeti_icecleaver";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(66, 62);

    public override int MaxInitialHp => Tough(70, 66);

    protected override float AttackHitDelay => 0.97f;

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int CleaveDamage => Deadly(10, 9);

    private int SweepDamage => Deadly(5, 4);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IcebreakPower>(Creature, 50);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cleave = new("CLEAVE_MOVE", _ => Strike(CleaveDamage, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit", startEffect: "icebrk_attack_01_start"), new SingleAttackIntent(CleaveDamage));
        MoveState sweep = new("SWEEP_MOVE", _ => Strike(SweepDamage, 2, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit", startEffect: "icebrk_attack_01_start"), new MultiAttackIntent(SweepDamage, 2));
        MoveState focus = new("FOCUS_MOVE", Focus, new BuffIntent());
        cleave.FollowUpState = sweep;
        sweep.FollowUpState = focus;
        focus.FollowUpState = cleave;
        return Chain(cleave, cleave, sweep, focus);
    }

    private async Task Focus(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(Deadly(3, 2));
    }
}

public sealed class YetiCaster : SolitaireMonster
{
    public override string SceneName => "reunion_yeti_caster";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(43, 40);

    public override int MaxInitialHp => Tough(47, 44);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int BoltDamage => Deadly(6, 5);

    private int FrostStrikeDamage => Deadly(7, 6);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bolt = new("ICE_BOLT_MOVE", _ => Strike(BoltDamage, hitDelay: 0.45f, sfx: "e_atk_magic_n", effect: "snmage_attack_01_hit", flightEffect: "snmage_attack_01_trail"), new SingleAttackIntent(BoltDamage));
        MoveState boltAgain = new("ICE_BOLT_MOVE_2", _ => Strike(BoltDamage, hitDelay: 0.45f, sfx: "e_atk_magic_n", effect: "snmage_attack_01_hit", flightEffect: "snmage_attack_01_trail"), new SingleAttackIntent(BoltDamage));
        MoveState frost = new("FROST_STRIKE_MOVE", FrostStrike, new SingleAttackIntent(FrostStrikeDamage), new StatusIntent(1));
        bolt.FollowUpState = frost;
        frost.FollowUpState = boltAgain;
        boltAgain.FollowUpState = bolt;
        return Chain(bolt, bolt, frost, boltAgain);
    }

    private async Task FrostStrike(IReadOnlyList<Creature> targets)
    {
        await Strike(FrostStrikeDamage, hitDelay: 0.45f, sfx: "e_atk_magic_n", effect: "snmage_attack_01_hit", startEffect: "snmage_attack_01_start", flightEffect: "snmage_attack_01_trail");
        List<Creature> living = targets.Where(creature => creature.IsAlive).ToList();
        if (living.Count > 0)
        {
            await CardPileCmd.AddToCombatAndPreview<Frozen>(living, PileType.Hand, 1, null, CardPilePosition.Bottom);
        }
    }
}

public sealed class YetiOperative : SolitaireMonster
{
    public override string SceneName => "reunion_yeti_operative";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(49, 46);

    public override int MaxInitialHp => Tough(53, 50);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    private int SlashDamage => Deadly(9, 8);

    private int TwinSlashDamage => Deadly(5, 4);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IcebreakPower>(Creature, 30);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState twin = new("TWIN_SLASH_MOVE", _ => Strike(TwinSlashDamage, 2, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01"), new MultiAttackIntent(TwinSlashDamage, 2));
        MoveState guard = new("GUARD_MOVE", Guard, new BuffIntent(), new DefendIntent());
        slash.FollowUpState = twin;
        twin.FollowUpState = guard;
        guard.FollowUpState = slash;
        return Chain(slash, slash, twin, guard);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(1);
        await GainBlock(7);
    }
}

public sealed class YetiSniper : SolitaireMonster
{
    public override string SceneName => "reunion_yeti_sniper";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.55f;

    public override int MinInitialHp => Tough(40, 38);

    public override int MaxInitialHp => Tough(44, 42);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    private int ColdShotDamage => Deadly(8, 7);

    private int HeavyBoltDamage => Deadly(11, 10);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IcebreakPower>(Creature, 30);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState coldShot = new("COLD_SHOT_MOVE", _ => Strike(ColdShotDamage, hitDelay: 0.55f, sfx: "e_imp_arrow_n", effect: "common_hit_01", flightEffect: "sotisp_attack_01_trail"), new SingleAttackIntent(ColdShotDamage));
        MoveState heavy = new("HEAVY_BOLT_MOVE", _ => Strike(HeavyBoltDamage, hitDelay: 0.55f, sfx: "e_imp_arrow_n", effect: "common_hit_01", flightEffect: "sotisp_attack_01_trail"), new SingleAttackIntent(HeavyBoltDamage));
        MoveState reload = new("RELOAD_MOVE", Reload, new BuffIntent(), new DefendIntent());
        coldShot.FollowUpState = heavy;
        heavy.FollowUpState = reload;
        reload.FollowUpState = coldShot;
        return Chain(coldShot, coldShot, heavy, reload);
    }

    private async Task Reload(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(1);
        await GainBlock(6);
    }
}

public sealed class Frostfang : SolitaireMonster
{
    public override string SceneName => "reunion_frostfang";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.53f;

    public override int MinInitialHp => Tough(40, 38);

    public override int MaxInitialHp => Tough(44, 42);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    private int BiteDamage => Deadly(9, 8);

    private int PounceDamage => Deadly(5, 4);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IcebreakPower>(Creature, 30);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState pounce = new("POUNCE_MOVE", _ => Strike(PounceDamage, 2, sfx: "e_atk_gopro_1", effect: "common_enemy_hit_01"), new MultiAttackIntent(PounceDamage, 2));
        MoveState lurk = new("LURK_MOVE", Lurk, new BuffIntent(), new DefendIntent());
        bite.FollowUpState = pounce;
        pounce.FollowUpState = lurk;
        lurk.FollowUpState = bite;
        return Chain(bite, bite, pounce, lurk);
    }

    private async Task Lurk(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(1);
        await GainBlock(6);
    }
}
