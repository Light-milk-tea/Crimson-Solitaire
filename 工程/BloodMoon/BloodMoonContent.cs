using CrimsonSolitaire.BloodMoon.Acts;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Content;

namespace CrimsonSolitaire.BloodMoon;

internal static class BloodMoonContent
{
    internal static readonly Type[] EncounterTypes =
    [
        typeof(TroupeBoxNormal),
        typeof(GalleryElite),
        typeof(TrioNormal),
        typeof(HallNormal),
        typeof(PropHaulElite),
        typeof(EncoreElite),
        typeof(LucienBoss),
        typeof(SadLockBoss)
    ];

    internal static void Register(ModContentRegistry registry)
    {
        registry.RegisterAct<BloodMoonAct>();
        foreach (Type encounter in EncounterTypes)
        {
            registry.RegisterActEncounter(typeof(BloodMoonAct), encounter);
        }

        registry.RegisterActEvent(typeof(BloodMoonAct), typeof(PuppetHeart));
        registry.RegisterActEvent(typeof(BloodMoonAct), typeof(IncenseChapel));
        registry.RegisterActEvent(typeof(BloodMoonAct), typeof(TinDetective));
        registry.RegisterActEvent(typeof(BloodMoonAct), typeof(MaskedBall));
        registry.RegisterActEvent(typeof(BloodMoonAct), typeof(ThornCrown));
        registry.RegisterMonster(typeof(Lucien));
        registry.RegisterMonster(typeof(OminousShade));
        registry.RegisterMonster(typeof(SadLock));
        registry.RegisterMonster(typeof(LaughingAudience));
        registry.RegisterMonster(typeof(CrimsonSinger));
        registry.RegisterMonster(typeof(TheaterAssembly));
        registry.RegisterMonster(typeof(LittleSurprise));
        registry.RegisterPower(typeof(ApplausePower));
        registry.RegisterPower(typeof(AriaPower));
        registry.RegisterPower(typeof(NeuralInjuryPower));
        registry.RegisterPower(typeof(PhantomVeilPower));
        registry.RegisterPower(typeof(DollRetortPower));
        registry.RegisterPower(typeof(HaulPower));
        registry.RegisterPower(typeof(FusePower));
        registry.RegisterPower(typeof(FinalCurtainPower));
        registry.RegisterPower(typeof(CrimsonEdgePower));
    }

    internal static void Install(Harmony harmony)
    {
        Integration.ActLikeIt2Bridge.Register<BloodMoonAct>();
    }
}
