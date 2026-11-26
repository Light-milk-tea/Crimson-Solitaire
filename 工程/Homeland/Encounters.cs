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

public sealed class IceSlugsWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slimes];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<IceSlug>(), M<IceSlug>()];
}

public sealed class LurkersNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Soldier>(), M<Lurker>(), M<Lurker>()];
}

public sealed class SnowLineNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<IceSlug>(), M<YetiOperative>(), M<YetiSniper>()];
}

public sealed class FrostfangElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<YetiCaster>(), M<IceSlug>(), M<Frostfang>()];
}

public sealed class UrsusColumnNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<UrsusCrossbowman>(), M<UrsusArmoredCaster>(), M<UrsusCommando>()];
}

public sealed class ArtsMastersNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ArtsMaster>(), M<ArtsMaster>()];
}

public sealed class FrostDroneElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<FrostDrone>(), M<IceSlug>()];
}

public sealed class IllusoryElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<IllusoryDrone>(), M<YetiOperative>()];
}

public sealed class HeavyDefenderElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<HeavyDefender>()];
}

public sealed class IcecleaverBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<YetiCaster>(), M<Icecleaver>()];
}

public sealed class SnowPairBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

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

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act2_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("the_abandoned_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Abandoned>()];
}

public sealed class DanceNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<CrimsonSinger>(), M<LittleSurprise>()];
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

public sealed class WatchNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<CrimsonSinger>()];
}

public sealed class CrowdElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<LaughingAudience>()];
}

public sealed class WinterHoundsWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterHound>(), M<WinterHound>()];
}

public sealed class ShacklesWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>(), M<ShackledPrisoner>()];
}

public sealed class PremiereNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Jaxfruit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>(), M<LaughingAudience>(), M<CrimsonSinger>()];
}

public sealed class ConversionNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>(), M<ArcherPrisoner>(), M<CrimsonSinger>()];
}

public sealed class MasonNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<PhalanxSoldier>(), M<PhalanxSoldier>(), M<WinterHound>()];
}

public sealed class KennelNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slugs];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterHound>(), M<WinterHound>(), M<WinterHound>()];
}

public sealed class AudienceBrawlNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<LaughingAudience>(), M<Fistblade>()];
}

public sealed class GhostChorusNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Ghost>(), M<CrimsonSinger>(), M<WinterHound>()];
}

public sealed class PrisonRiotNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>(), M<ArcherPrisoner>(), M<Fistblade>()];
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

public sealed class PhalanxElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<PhalanxSoldier>(), M<PhalanxSoldier>(), M<PhalanxSoldier>()];
}
