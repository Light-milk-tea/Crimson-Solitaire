using MegaCrit.Sts2.Core.Models.Dread;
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

	protected override IReadOnlyList<MonsterModel> Lineup => [BloodMoonEncounter.M<Jesselton>()];
}



public sealed class MouthpieceBoss : BloodMoonEncounter
{
	public override RoomType RoomType => RoomType.Boss;

	public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireMouthpieceDominion>();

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




