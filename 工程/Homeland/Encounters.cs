using MegaCrit.Sts2.Core.Models.Dread;
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Homeland.Encounters;

public abstract class HomelandEncounter : ModEncounterTemplate
{
    public override bool IsValidForAct(ActModel act) => this is not CrimsonSolitaire.Acts.IEventOnlyEncounter;

    protected abstract IReadOnlyList<MonsterModel> Lineup { get; }

    public override IEnumerable<MonsterModel> AllPossibleMonsters => Lineup;

    public override EncounterAssetProfile AssetProfile => RunHistoryIcons.ForRoom(RoomType);

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        MonsterModel[] monsters = Lineup.Select(monster => monster.ToMutable()).ToArray();
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] is SolitaireMonster solitaire)
            {
                solitaire.OpeningOffset = monsters[i] is LittleSurprise ? 0 : i;
            }
        }

        return monsters.Select(monster => (monster, (string?)null)).ToArray();
    }

    protected static MonsterModel M<T>() where T : MonsterModel => ModelDb.Monster<T>();
}











public sealed class SnowPairBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireSnowPairDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act2_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("snow_pair_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("snow_pair_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("snow_pair_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SnowDoe>(), M<FrostStag>()];
}

public sealed class WanderingPuppetBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireWanderingPuppetDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act2_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("wandering_puppet_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("wandering_puppet_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("wandering_puppet_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WanderingPuppet>()];
}

public sealed class AbandonedBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireAbandonedDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act2_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Abandoned>()];
}


public sealed class BullyElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Bully>()];
}

public sealed class SurpriseWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LittleSurprise>(), M<LittleSurprise>(), M<LittleSurprise>()];
}












public sealed class GravestoneElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Gravestone>()];
}

public sealed class RatKingElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Chomper];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<RatKing>()];

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [M<RatKing>(), M<Bombtail>()];
}

