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

namespace CrimsonSolitaire.BloodMoon.Encounters;

public sealed class BladeGalleryNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Scrolls];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<Fistblade>(),
		BloodMoonEncounter.M<LaughingAudience>(),
		BloodMoonEncounter.M<LittleSurprise>()];
}

public sealed class CrisisNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<GhostLeader>(),
		BloodMoonEncounter.M<Ghost>(),
		BloodMoonEncounter.M<Fistblade>()];
}

public sealed class DressRehearsalBoss : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act3_boss", StageArt.MapNode("dress_rehearsal_boss_icon") + ".png", StageArt.MapNode("dress_rehearsal_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("dress_rehearsal_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<TheaterAssembly>(),
		BloodMoonEncounter.M<LittleSurprise>(),
		BloodMoonEncounter.M<LittleSurprise>()];
}

public sealed class DressRehearsalElite : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<TheaterAssembly>(),
		BloodMoonEncounter.M<LittleSurprise>(),
		BloodMoonEncounter.M<LittleSurprise>()];
}

public sealed class FactoryNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<LittleSurprise>(),
		BloodMoonEncounter.M<LaughingAudience>(),
		BloodMoonEncounter.M<ShackledPrisoner>()];
}

public sealed class GhostPairWeak : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override bool IsWeak => true;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<Ghost>(),
		BloodMoonEncounter.M<Ghost>()];
}

public sealed class JesseltonElite : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Burrower];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<Jesselton>(),
		BloodMoonEncounter.M<ShackledPrisoner>(),
		BloodMoonEncounter.M<ArcherPrisoner>()];
}

public sealed class LeaderHallNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<GhostLeader>(),
		BloodMoonEncounter.M<Ghost>(),
		BloodMoonEncounter.M<Ghost>()];
}

public sealed class MortarGalleryNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<MortarGunner>(),
		BloodMoonEncounter.M<LaughingAudience>(),
		BloodMoonEncounter.M<CrimsonSinger>()];
}

public sealed class MouthpieceBoss : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act3_boss", StageArt.MapNode("mouthpiece_boss_icon") + ".png", StageArt.MapNode("mouthpiece_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("mouthpiece_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<Mouthpiece>(),
		BloodMoonEncounter.M<Announcer>(),
		BloodMoonEncounter.M<Announcer>()];

	public override IEnumerable<MonsterModel> AllPossibleMonsters => [
		BloodMoonEncounter.M<Mouthpiece>(),
		BloodMoonEncounter.M<Announcer>()];
}

public sealed class PlaywrightElite : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Chomper];

	protected override IReadOnlyList<MonsterModel> Lineup => [BloodMoonEncounter.M<Playwright>()];
}

public sealed class RedFogBoss : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	protected override bool UseActCombatBackground => false;

	public override EncounterAssetProfile AssetProfile => StageArt.BossRoom("act3_boss", StageArt.MapNode("red_fog_boss_icon") + ".png", StageArt.MapNode("red_fog_boss_icon") + "_outline.png");

	public override string BossNodePath => StageArt.MapNode("red_fog_boss_icon");

	public override MegaSkeletonDataResource? BossNodeSpineResource => null;

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<CrimsonSinger>(),
		BloodMoonEncounter.M<LaughingAudience>(),
		BloodMoonEncounter.M<Ghost>()];
}

public sealed class RedFogNormal : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<CrimsonSinger>(),
		BloodMoonEncounter.M<LaughingAudience>(),
		BloodMoonEncounter.M<Ghost>()];
}

public sealed class ShackledHallWeak : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Monster;

	public override bool IsWeak => true;

	public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

	protected override IReadOnlyList<MonsterModel> Lineup => [
		BloodMoonEncounter.M<ShackledPrisoner>(),
		BloodMoonEncounter.M<Ghost>()];
}
