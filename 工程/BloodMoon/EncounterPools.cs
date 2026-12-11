using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace CrimsonSolitaire.BloodMoon.Encounters;

// 两名哨兵各有各的警报，先吃透一个，再碰另一个。
public sealed class SentryPairWeak : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazSentry>(), M<SarkazSentry>()];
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

public sealed class GreatswordSoloNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazGreatsword>()];
}

public sealed class RitualVigilNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazGrudge>(), M<SarkazHexblade>()];
}

public sealed class AvengerPairNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Avenger>(), M<Avenger>()];
}

public sealed class LancerSoloNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Chomper];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazLancer>()];
}

public sealed class CenturionBandNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazCenturion>(), M<Avenger>()];
}


public sealed class AssemblyElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TheaterAssembly>()];
}


public sealed class ObservationEvent : BloodMoonEncounter, CrimsonSolitaire.Acts.IEventOnlyEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>()];
}

public sealed class SmasherElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Smasher>()];
}

// 冬灵血巫大师，原作「再启新篇」里的随从。
public sealed class ShamanPairNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterwispShaman>(), M<WinterwispShaman>()];
}
