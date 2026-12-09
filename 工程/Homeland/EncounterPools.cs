using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace CrimsonSolitaire.Homeland.Encounters;

public sealed class FistbladeWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>()];
}

public sealed class PrisonerWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is ShackledPrisoner prisoner)
            {
                prisoner.Alone = true;
            }
        }

        return monsters;
    }
}

public sealed class AudienceSoloNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>()];
}

public sealed class PhalanxPairNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<PhalanxSoldier>(), M<PhalanxSoldier>()];
}

public sealed class FistSurpriseNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Fistblade>(), M<LittleSurprise>()];
}

public sealed class SelfBindEvent : HomelandEncounter, CrimsonSolitaire.Acts.IEventOnlyEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<ShackledPrisoner>(), M<ArcherPrisoner>()];
}

public sealed class DublinnHoundsWeak : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<DublinnHound>(), M<DublinnHound>()];
}

public sealed class CellBlockNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<BoxerPrisoner>(), M<ShackledPrisoner>()];
}

public sealed class StrongPrisonerNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<StrongPrisoner>()];
}

public sealed class WizardArcherNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WizardPrisoner>(), M<ArcherPrisoner>()];
}

public sealed class DublinnVanguardNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<DublinnGuard>(), M<DublinnEvocator>()];

    // 错开两边的重招，不让重击和火球落在同一回合。
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is DublinnGuard nguard)
            {
                nguard.OpeningOffset = 2;
            }

            if (monster is DublinnEvocator ocator)
            {
                ocator.OpeningOffset = 0;
            }
        }

        return monsters;
    }
}

public sealed class DublinnPatrolNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Chomper];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<DublinnHound>(), M<DublinnFlyer>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is DublinnFlyer nflyer)
            {
                nflyer.OpeningOffset = 0;
            }
        }

        return monsters;
    }
}

// 原作「死斗」。
public sealed class DeathmatchNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TiacauhChampion>()];
}

// 原作「雪山上的来客」。
public sealed class MountainGuestsNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<IcefieldBerserker>(), M<IcefieldCaster>()];
}
