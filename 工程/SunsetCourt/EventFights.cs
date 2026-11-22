// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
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

public sealed class ApprenticeDuelBoss : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act1_boss", StageArt.MapNode("apprentice_duel_boss_icon") + ".png", StageArt.MapNode("apprentice_duel_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("apprentice_duel_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<BloodboilApprentice>(),
		SunsetEncounter.M<HowlingApprentice>()];
}

public sealed class ArtistBrawlFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<LaughingAudience>()];
}

public sealed class ChainedBloodFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<SarkazWarrior>(),
		SunsetEncounter.M<SarkazCaster>()];
}

public sealed class DuckBanquetFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<PhalanxSoldier>()];
}

public sealed class DuckShowFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<LaughingAudience>(),
		SunsetEncounter.M<LittleSurprise>()];
}

public sealed class FallenKnightsBoss : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act1_boss", StageArt.MapNode("fallen_knights_boss_icon") + ".png", StageArt.MapNode("fallen_knights_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("fallen_knights_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<HowlingApprentice>(),
		SunsetEncounter.M<NamelessKnight>(),
		SunsetEncounter.M<TrainingPincerbeast>()];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		IReadOnlyList<(MonsterModel, string)> monsters = base.GenerateMonsters();
		foreach (var item in monsters)
		{
			MonsterModel monster = item.Item1;
			if (!(monster is NamelessKnight knight))
			{
				if (monster is TrainingPincerbeast beast)
				{
					beast.FallenBand = true;
				}
			}
			else
			{
				knight.FallenBand = true;
			}
		}
		return monsters;
	}
}

public sealed class HiredEndBoss : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act1_boss", StageArt.MapNode("hired_end_boss_icon") + ".png", StageArt.MapNode("hired_end_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("hired_end_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<Sicilian>(),
		SunsetEncounter.M<Bruiser>(),
		SunsetEncounter.M<Ghost>()];
}

public sealed class KnightDuelFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<NamelessKnight>(),
		SunsetEncounter.M<NamelessKnight>()];
}

public sealed class RatPunchFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<RatKing>(),
		SunsetEncounter.M<Bombtail>()];
}

public sealed class StatueWakeFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		SunsetEncounter.M<Soldier>(),
		SunsetEncounter.M<GuerrillaHound>(),
		SunsetEncounter.M<GuerrillaMortar>()];
}

public sealed class UrsusMemoryFight : SunsetEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [SunsetEncounter.M<RatKing>()];
}
