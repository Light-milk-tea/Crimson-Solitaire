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
	internal static readonly Type[] EncounterTypes = new Type[]
	{
		typeof(FistbladeWeak),
		typeof(SurpriseWeak),
		typeof(PrisonerWeak),
		typeof(DublinnHoundsWeak),
		typeof(AudienceSoloNormal),
		typeof(DeathmatchNormal),
		typeof(PhalanxPairNormal),
		typeof(FistSurpriseNormal),
		typeof(MountainGuestsNormal),
		typeof(CellBlockNormal),
		typeof(StrongPrisonerNormal),
		typeof(WizardArcherNormal),
		typeof(DublinnVanguardNormal),
		typeof(DublinnPatrolNormal),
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
		registry.RegisterMonster(typeof(SnowDoe));
		registry.RegisterMonster(typeof(FrostStag));
		registry.RegisterMonster(typeof(WanderingPuppet));
		registry.RegisterMonster(typeof(Abandoned));
		registry.RegisterMonster(typeof(Bully));
		registry.RegisterMonster(typeof(RatKing));
		registry.RegisterMonster(typeof(Bombtail));
		registry.RegisterMonster(typeof(Jesselton));
		registry.RegisterMonster(typeof(DublinnHound));
		registry.RegisterMonster(typeof(BoxerPrisoner));
		registry.RegisterMonster(typeof(StrongPrisoner));
		registry.RegisterMonster(typeof(WizardPrisoner));
		registry.RegisterMonster(typeof(DublinnGuard));
		registry.RegisterMonster(typeof(DublinnEvocator));
		registry.RegisterMonster(typeof(DublinnFlyer));
		registry.RegisterMonster(typeof(TiacauhChampion));
		registry.RegisterMonster(typeof(IcefieldCaster));
		registry.RegisterMonster(typeof(IcefieldBerserker));
		registry.RegisterCard(typeof(StatusCardPool), typeof(Frozen));
		registry.RegisterPower(typeof(ColdPower));
		registry.RegisterPower(typeof(IcebreakPower));
		registry.RegisterPower(typeof(BreakthroughPower));
		registry.RegisterPower(typeof(CrushLinePower));
		registry.RegisterPower(typeof(SolitudePower));
		registry.RegisterPower(typeof(UnblockedMelodyPower));
		registry.RegisterPower(typeof(RampagePower));
		registry.RegisterPower(typeof(UnchainedPower));
		registry.RegisterPower(typeof(RefractionPower));
		registry.RegisterPower(typeof(JetHoverPower));
		registry.RegisterPower(typeof(DuelPower));
		registry.RegisterPower(typeof(IceBurialPower));
	}

	internal static void Install(Harmony harmony)
	{
		ActLikeIt2Bridge.Register<HomelandAct>();
	}
}
