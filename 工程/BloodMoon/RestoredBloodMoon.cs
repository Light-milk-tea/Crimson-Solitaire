// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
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
	internal static readonly Type[] EncounterTypes = new Type[9]
	{
		typeof(CasterWeak),
		typeof(WarriorWeak),
		typeof(ShadePairWeak),
		typeof(SarkazPairNormal),
		typeof(JesseltonElite),
		typeof(AssemblyElite),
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
		registry.RegisterMonster(typeof(SadLock));
		registry.RegisterMonster(typeof(LaughingAudience));
		registry.RegisterMonster(typeof(CrimsonSinger));
		registry.RegisterMonster(typeof(TheaterAssembly));
		registry.RegisterMonster(typeof(LittleSurprise));
		registry.RegisterMonster(typeof(Mouthpiece));
		registry.RegisterMonster(typeof(Announcer));
		registry.RegisterMonster(typeof(Playwright));
		registry.RegisterPower(typeof(ApplausePower));
		registry.RegisterPower(typeof(AriaPower));
		registry.RegisterPower(typeof(NeuralInjuryPower));
		registry.RegisterPower(typeof(PhantomVeilPower));
		registry.RegisterPower(typeof(DollRetortPower));
		registry.RegisterPower(typeof(HaulPower));
		registry.RegisterPower(typeof(FusePower));
		registry.RegisterPower(typeof(FinalCurtainPower));
		registry.RegisterPower(typeof(CurtainCallPower));
		registry.RegisterPower(typeof(CrimsonEdgePower));
	}

	internal static void Install(Harmony harmony)
	{
		ActLikeIt2Bridge.Register<BloodMoonAct>();
	}
}
