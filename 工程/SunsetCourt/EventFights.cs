using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;

namespace CrimsonSolitaire.SunsetCourt.Encounters;


public sealed class ArtistBrawlFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<LaughingAudience>()];
}

public sealed class ChainedBloodFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<SarkazWarrior>(),
		SunsetEncounter.M<SarkazCaster>()];
}

public sealed class DuckBanquetFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<PhalanxSoldier>()];
}

public sealed class DuckShowFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LittleSurprise>(),
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<LittleSurprise>()];
}

public sealed class KnightDuelFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<NamelessKnight>(),
		SunsetEncounter.M<NamelessKnight>()];
}

public sealed class RatPunchFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<RatKing>(),
		SunsetEncounter.M<Bombtail>()];
}

public sealed class StatueWakeFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [SunsetEncounter.M<Gravestone>()];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
		foreach ((MonsterModel monster, _) in monsters)
		{
			if (monster is Gravestone stone)
			{
				stone.Weathered = true;
			}
		}

		return monsters;
	}
}

public sealed class UrsusMemoryFight : SunsetEncounter, IEventOnlyEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [SunsetEncounter.M<RatKing>()];
}
