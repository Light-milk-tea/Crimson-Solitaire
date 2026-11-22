using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Encounters;

public abstract class SunsetEncounter : ModEncounterTemplate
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
                solitaire.OpeningOffset = i;
            }
        }

        return monsters.Select(monster => (monster, (string?)null)).ToArray();
    }

    protected static MonsterModel M<T>() where T : MonsterModel => ModelDb.Monster<T>();
}

public sealed class SlugsWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slugs];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<OriginiumSlug>(), M<OriginiumSlug>(), M<OriginiumSlugAlpha>()];
}

public sealed class SoldiersWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Soldier>(), M<Soldier>()];
}

public sealed class MolotovSquadNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Soldier>(), M<CocktailThrower>(), M<Soldier>()];
}

public sealed class ShieldLineNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<MobileShieldSoldier>(), M<GuerrillaFighter>(), M<Soldier>()];
}

public sealed class HeadlineNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Ghost>(), M<CrimsonSinger>()];
}

public sealed class BloodboilLineElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<BloodboilElite>(), M<BloodboilApprentice>()];
}

public sealed class HoundsWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GuerrillaHound>(), M<GuerrillaHound>()];
}

public sealed class MortarNestNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GuerrillaMortar>(), M<Soldier>()];
}

public sealed class AssaulterElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GuerrillaAssaulter>()];
}

public sealed class ShieldGuardElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GuerrillaShieldGuard>(), M<GuerrillaHound>()];
}

public sealed class SarkazRiteElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Jaxfruit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GuerrillaFighter>(), M<SarkazWarrior>(), M<SarkazCaster>()];
}

public sealed class SpecOpsNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SpecOpsCaster>(), M<GuerrillaFighter>()];
}

public sealed class CrownslayerElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Crownslayer>()];
}

public sealed class BigBobBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        "res://CrimsonSolitaire/dark_age/images/run_history/big_bob_boss.png",
        "res://CrimsonSolitaire/dark_age/images/run_history/big_bob_boss_outline.png");

    public override string BossNodePath => "res://CrimsonSolitaire/dark_age/images/map_nodes/big_bob_boss_icon";

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<BigBob>()];
}

public sealed class WBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        "res://CrimsonSolitaire/dark_age/images/run_history/w_boss.png",
        "res://CrimsonSolitaire/dark_age/images/run_history/w_boss_outline.png");

    public override string BossNodePath => "res://CrimsonSolitaire/dark_age/images/map_nodes/w_boss_icon";

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WMercenary>()];
}

public sealed class FallenKnightsNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<NamelessKnight>(), M<TrainingPincerbeast>(), M<BloodboilApprentice>()];
}


public sealed class GhostsNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Ghost>(), M<Ghost>()];
}

public sealed class DeathmatchNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Sicilian>(), M<Bruiser>(), M<VeteranBruiser>()];
}

public sealed class PincersWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TrainingPincerbeast>(), M<TrainingPincerbeast>(), M<TrainingPincerbeast>()];
}

public sealed class SquiresNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<NamelessKnight>(), M<NamelessKnight>(), M<TrainingPincerbeast>()];
}

public sealed class RingElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<VeteranBruiser>(), M<Sicilian>()];
}

public sealed class WinterKennelWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slugs];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterHound>(), M<WinterHound>(), M<WinterHound>()];
}

public sealed class FistDrillWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>(), M<Fistblade>()];
}

public sealed class SaluteNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<MortarGunner>(), M<Ghost>(), M<NamelessKnight>()];
}

public sealed class GhostLeadNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>(), M<Ghost>()];
}

public sealed class BladeCourtNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>(), M<Fistblade>(), M<Sicilian>()];
}

public sealed class PrisonYardNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>(), M<ArcherPrisoner>()];
}

public sealed class LeaderLineNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>(), M<Fistblade>(), M<Ghost>()];
}

public sealed class HoundMortarNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterHound>(), M<WinterHound>(), M<MortarGunner>()];
}

public sealed class BladeGhostNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Jaxfruit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>(), M<Ghost>()];
}

public sealed class InfiltrationElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>(), M<Ghost>(), M<Ghost>()];
}

public sealed class BatteryElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Chomper];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<MortarGunner>(), M<MortarGunner>(), M<Fistblade>()];
}

public sealed class ColossusBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LostColossus>()];
}

public sealed class JetBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<JetMan>()];
}
