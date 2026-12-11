using CrimsonSolitaire.BloodMoon.Acts;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Integration;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Powers;
using HarmonyLib;
using STS2RitsuLib.Content;
using System;

namespace CrimsonSolitaire.BloodMoon;

internal static class BloodMoonContent
{
	internal static readonly Type[] EncounterTypes = new Type[]
	{
		typeof(CasterWeak),
		typeof(WarriorWeak),
		typeof(SentryPairWeak),
		typeof(SarkazPairNormal),
		typeof(GreatswordSoloNormal),
		typeof(RitualVigilNormal),
		typeof(AvengerPairNormal),
		typeof(LancerSoloNormal),
		typeof(CenturionBandNormal),
		typeof(ShamanPairNormal),
		typeof(JesseltonElite),
		typeof(AssemblyElite),
		typeof(SmasherElite),
		typeof(SadLockBoss),
		typeof(MouthpieceBoss),
		typeof(LucienBoss)
	};

	internal static void Register(ModContentRegistry registry)
	{
		registry.RegisterAct<BloodMoonAct>();
		Type[] encounterTypes = EncounterTypes;
		foreach (Type encounter in encounterTypes)
		{
			registry.RegisterActEncounter(typeof(BloodMoonAct), encounter);
		}
		registry.RegisterActEncounter(typeof(BloodMoonAct), typeof(ObservationEvent));
		registry.RegisterActEncounter(typeof(BloodMoonAct), typeof(KnightDuelFight));
		registry.RegisterActEncounter(typeof(BloodMoonAct), typeof(ArtistBrawlFight));
		registry.RegisterActEncounter(typeof(BloodMoonAct), typeof(UrsusMemoryFight));
		encounterTypes = EventRoster.ActThree;
		foreach (Type evt in encounterTypes)
		{
			registry.RegisterActEvent(typeof(BloodMoonAct), evt);
		}
		registry.RegisterMonster(typeof(Lucien));
		registry.RegisterMonster(typeof(OminousShade));
		registry.RegisterMonster(typeof(SarkazSentry));
		registry.RegisterMonster(typeof(SadLock));
		registry.RegisterMonster(typeof(LaughingAudience));
		registry.RegisterMonster(typeof(CrimsonSinger));
		registry.RegisterMonster(typeof(TheaterAssembly));
		registry.RegisterMonster(typeof(LittleSurprise));
		registry.RegisterMonster(typeof(Mouthpiece));
		registry.RegisterMonster(typeof(Announcer));
		registry.RegisterMonster(typeof(Playwright));
		registry.RegisterMonster(typeof(SarkazGreatsword));
		registry.RegisterMonster(typeof(SarkazGrudge));
		registry.RegisterMonster(typeof(SarkazHexblade));
		registry.RegisterMonster(typeof(SarkazLancer));
		registry.RegisterMonster(typeof(Avenger));
		registry.RegisterMonster(typeof(SarkazCenturion));
		registry.RegisterMonster(typeof(Smasher));
		registry.RegisterMonster(typeof(ImperialForerunner));
		registry.RegisterMonster(typeof(RiftbeastMatriarch));
		registry.RegisterMonster(typeof(WinterwispShaman));
		registry.RegisterPower(typeof(ApplausePower));
		registry.RegisterPower(typeof(AriaPower));
		registry.RegisterPower(typeof(NeuralInjuryPower));
		registry.RegisterPower(typeof(PhantomVeilPower));
		registry.RegisterPower(typeof(DollRetortPower));
		registry.RegisterPower(typeof(HaulPower));
		registry.RegisterPower(typeof(FusePower));
		registry.RegisterPower(typeof(CurtainCallPower));
		registry.RegisterPower(typeof(UnyieldingPower));
		registry.RegisterPower(typeof(DormantPower));
		registry.RegisterPower(typeof(MomentumPower));
		registry.RegisterPower(typeof(RevengePower));
		registry.RegisterPower(typeof(HeavyHammerPower));
		registry.RegisterPower(typeof(CalibratePower));
		registry.RegisterPower(typeof(BloodscentPower));
		registry.RegisterPower(typeof(BloodRitePower));
		registry.RegisterPower(typeof(AlarmPower));
	}

	internal static void Install(Harmony harmony)
	{
		ActLikeIt2Bridge.Register<BloodMoonAct>();
	}
}
