// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.Integration;
using CrimsonSolitaire.SunsetCourt.Acts;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.SunsetCourt.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using STS2RitsuLib.Content;
using System;

namespace CrimsonSolitaire.SunsetCourt;

internal static class SunsetCourtContent
{
	internal static readonly Type[] EncounterTypes = new Type[18]
	{
		typeof(PincersWeak),
		typeof(HoundPairWeak),
		typeof(KnightWeak),
		typeof(GhostPairWeak),
		typeof(LeaderSoloNormal),
		typeof(GhostLeadNormal),
		typeof(MortarSoloNormal),
		typeof(SicilianSoloNormal),
		typeof(BruiserSoloNormal),
		typeof(KnightPairNormal),
		typeof(MortarHoundNormal),
		typeof(ApprenticeSoloNormal),
		typeof(BloodboilEliteSolo),
		typeof(VeteranElite),
		typeof(GangElite),
		typeof(ColossusBoss),
		typeof(JetBoss),
		typeof(FallenKnightsBoss)
	};

	private static readonly Type[] EventTypes = EventRoster.ActOne;

	private static readonly Type[] MonsterTypes = new Type[37]
	{
		typeof(OriginiumSlug),
		typeof(OriginiumSlugAlpha),
		typeof(Soldier),
		typeof(CocktailThrower),
		typeof(MobileShieldSoldier),
		typeof(GuerrillaFighter),
		typeof(GuerrillaHound),
		typeof(GuerrillaSniper),
		typeof(GuerrillaHerald),
		typeof(GuerrillaMortar),
		typeof(GuerrillaShieldGuard),
		typeof(GuerrillaAssaulter),
		typeof(SarkazWarrior),
		typeof(SarkazCaster),
		typeof(SpecOpsCaster),
		typeof(Crownslayer),
		typeof(NamelessKnight),
		typeof(TrainingPincerbeast),
		typeof(HowlingApprentice),
		typeof(BloodboilApprentice),
		typeof(BloodboilElite),
		typeof(BigBob),
		typeof(WMercenary),
		typeof(Ghost),
		typeof(Sicilian),
		typeof(Bruiser),
		typeof(VeteranBruiser),
		typeof(WinterHound),
		typeof(MortarGunner),
		typeof(GhostLeader),
		typeof(Fistblade),
		typeof(ShackledPrisoner),
		typeof(ArcherPrisoner),
		typeof(PhalanxSoldier),
		typeof(Gravestone),
		typeof(LostColossus),
		typeof(JetMan)
	};

	private static readonly Type[] PowerTypes = new Type[25]
	{
		typeof(RiotGearPower),
		typeof(VanishPower),
		typeof(SecondReloadPower),
		typeof(FlyPower),
		typeof(TacticalOrderPower),
		typeof(CoverPower),
		typeof(VengeancePower),
		typeof(CasterArmorPower),
		typeof(HowlingArmorPower),
		typeof(BloodboilPower),
		typeof(SarkazEmpowerPower),
		typeof(SlipThroughPower),
		typeof(TrainedFistPower),
		typeof(BladeDancePower),
		typeof(StoneShellPower),
		typeof(ShackledPower),
		typeof(PhalanxLinkPower),
		typeof(ScriptWardPower),
		typeof(SpotlightPower),
		typeof(WardenCoatPower),
		typeof(KillerEdgePower),
		typeof(SandBarrierPower),
		typeof(InkPower),
		typeof(StoneStunPower),
		typeof(SlugBurstPower)
	};

	internal static void Register(ModContentRegistry registry)
	{
		registry.RegisterAct<SunsetCourtAct>();
		Type[] encounterTypes = EncounterTypes;
		foreach (Type encounter in encounterTypes)
		{
			registry.RegisterActEncounter(typeof(SunsetCourtAct), encounter);
		}
		registry.RegisterActEncounter(typeof(SunsetCourtAct), typeof(StatueWakeFight));
		registry.RegisterActEncounter(typeof(SunsetCourtAct), typeof(DuckShowFight));
		encounterTypes = EventTypes;
		foreach (Type evt in encounterTypes)
		{
			registry.RegisterActEvent(typeof(SunsetCourtAct), evt);
		}
		encounterTypes = MonsterTypes;
		foreach (Type monster in encounterTypes)
		{
			registry.RegisterMonster(monster);
		}
		encounterTypes = PowerTypes;
		foreach (Type power in encounterTypes)
		{
			registry.RegisterPower(power);
		}
		registry.RegisterCard(typeof(StatusCardPool), typeof(C4));
		registry.RegisterRelic<EventRelicPool, RightMigratoryEye>();
		registry.RegisterRelic<EventRelicPool, LeftMigratoryEye>();
		registry.RegisterRelic<EventRelicPool, KandFlower>();
		registry.RegisterRelic<EventRelicPool, FriendshipProof>();
		registry.RegisterRelic<EventRelicPool, Epiphany>();
		registry.RegisterRelic<EventRelicPool, BeautyAndUgliness>();
	}

	internal static void Install(Harmony harmony)
	{
		ActLikeIt2Bridge.Register<SunsetCourtAct>();
	}
}
