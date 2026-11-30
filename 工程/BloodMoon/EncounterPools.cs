using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace CrimsonSolitaire.BloodMoon.Encounters;

public sealed class ShadePairWeak : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<OminousShade>(), M<OminousShade>()];
}

public sealed class CasterWeak : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazCaster>()];
}

public sealed class WarriorWeak : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazWarrior>()];
}

public sealed class LeaderSoloNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>()];
}

public sealed class SarkazPairNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Jaxfruit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazWarrior>(), M<SarkazCaster>()];
}

public sealed class WarriorPairNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazWarrior>(), M<SarkazWarrior>()];
}

public sealed class AssemblyElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TheaterAssembly>()];
}

public sealed class LeaderGhostElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>(), M<Ghost>()];
}

public sealed class ObservationEvent : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>()];
}
