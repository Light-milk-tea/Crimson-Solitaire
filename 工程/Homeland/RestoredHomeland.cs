// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.Homeland.Acts;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.Integration;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.SunsetCourt.Relics;
using CrimsonSolitaire.ThirstHall.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using STS2RitsuLib.Content;
using System;

namespace CrimsonSolitaire.Homeland;

internal static class HomelandContent
{
	internal static readonly Type[] EncounterTypes = new Type[13]
	{
		typeof(FistbladeWeak),
		typeof(SurpriseWeak),
		typeof(AudienceSoloNormal),
		typeof(PhalanxSoloNormal),
		typeof(PhalanxPairNormal),
		typeof(FistSurpriseNormal),
		typeof(ArcherSoloNormal),
		typeof(BullyElite),
		typeof(GravestoneElite),
		typeof(RatKingElite),
		typeof(SnowPairBoss),
		typeof(WanderingPuppetBoss),
		typeof(AbandonedBoss)
	};

	internal static void Register(ModContentRegistry registry)
	{
		registry.RegisterAct<HomelandAct>();
		Type[] encounterTypes = EncounterTypes;
		foreach (Type encounter in encounterTypes)
		{
			registry.RegisterActEncounter(typeof(HomelandAct), encounter);
		}
		registry.RegisterActEncounter(typeof(HomelandAct), typeof(SelfBindEvent));
		registry.RegisterActEncounter(typeof(HomelandAct), typeof(ChainedBloodFight));
		registry.RegisterActEncounter(typeof(HomelandAct), typeof(DuckBanquetFight));
		registry.RegisterActEncounter(typeof(HomelandAct), typeof(RatPunchFight));
		encounterTypes = EventRoster.ActTwo;
		foreach (Type evt in encounterTypes)
		{
			registry.RegisterActEvent(typeof(HomelandAct), evt);
		}
		registry.RegisterRelic<EventRelicPool, BrokenDoll>();
		registry.RegisterRelic<EventRelicPool, BlankWill>();
		registry.RegisterRelic<EventRelicPool, DanceOfTheCondemned>();
		registry.RegisterRelic<EventRelicPool, FirstPage>();
		registry.RegisterMonster(typeof(Lurker));
		registry.RegisterMonster(typeof(IceSlug));
		registry.RegisterMonster(typeof(Icecleaver));
		registry.RegisterMonster(typeof(YetiCaster));
		registry.RegisterMonster(typeof(YetiOperative));
		registry.RegisterMonster(typeof(YetiSniper));
		registry.RegisterMonster(typeof(Frostfang));
		registry.RegisterMonster(typeof(UrsusCrossbowman));
		registry.RegisterMonster(typeof(UrsusArmoredCaster));
		registry.RegisterMonster(typeof(UrsusCommando));
		registry.RegisterMonster(typeof(ArtsMaster));
		registry.RegisterMonster(typeof(HeavyDefender));
		registry.RegisterMonster(typeof(IllusoryDrone));
		registry.RegisterMonster(typeof(FrostDrone));
		registry.RegisterMonster(typeof(SnowDoe));
		registry.RegisterMonster(typeof(FrostStag));
		registry.RegisterMonster(typeof(WanderingPuppet));
		registry.RegisterMonster(typeof(Abandoned));
		registry.RegisterMonster(typeof(Bully));
		registry.RegisterMonster(typeof(RatKing));
		registry.RegisterMonster(typeof(Bombtail));
		registry.RegisterMonster(typeof(Jesselton));
		registry.RegisterCard(typeof(StatusCardPool), typeof(Frozen));
		registry.RegisterCard(typeof(StatusCardPool), typeof(OriginiumCrystal));
		registry.RegisterPower(typeof(ColdPower));
		registry.RegisterPower(typeof(IceBurstPower));
		registry.RegisterPower(typeof(IcebreakPower));
		registry.RegisterPower(typeof(EngagePower));
		registry.RegisterPower(typeof(FrostAuraPower));
		registry.RegisterPower(typeof(FrozenMarkPower));
		registry.RegisterPower(typeof(BreakthroughPower));
		registry.RegisterPower(typeof(CrushLinePower));
		registry.RegisterPower(typeof(StealthPower));
		registry.RegisterPower(typeof(SolitudePower));
		registry.RegisterPower(typeof(UnblockedMelodyPower));
		registry.RegisterPower(typeof(RampagePower));
	}

	internal static void Install(Harmony harmony)
	{
		ActLikeIt2Bridge.Register<HomelandAct>();
	}
}
