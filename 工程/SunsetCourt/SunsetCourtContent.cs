using CrimsonSolitaire.SunsetCourt.Acts;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.SunsetCourt.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using STS2RitsuLib.Content;

namespace CrimsonSolitaire.SunsetCourt;

internal static class SunsetCourtContent
{
    internal static readonly Type[] EncounterTypes =
    [
        typeof(FallenKnightsNormal),
        typeof(GhostsNormal),
        typeof(PincersWeak),
        typeof(DeathmatchNormal),
        typeof(HeadlineNormal),
        typeof(SquiresNormal),
        typeof(BloodboilLineElite),
        typeof(RingElite),
        typeof(FallenKnightsBoss)
    ];

    private static readonly Type[] EventTypes =
    [
        typeof(PuppetHeart),
        typeof(IncenseChapel),
        typeof(TinDetective),
        typeof(MaskedBall),
        typeof(ThornCrown)
    ];

    private static readonly Type[] MonsterTypes =
    [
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
        typeof(VeteranBruiser)
    ];

    private static readonly Type[] PowerTypes =
    [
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
        typeof(TrainedFistPower)
    ];

    internal static void Register(ModContentRegistry registry)
    {
        registry.RegisterAct<SunsetCourtAct>();
        foreach (Type encounter in EncounterTypes)
        {
            registry.RegisterActEncounter(typeof(SunsetCourtAct), encounter);
        }

        foreach (Type evt in EventTypes)
        {
            registry.RegisterActEvent(typeof(SunsetCourtAct), evt);
        }

        foreach (Type monster in MonsterTypes)
        {
            registry.RegisterMonster(monster);
        }

        foreach (Type power in PowerTypes)
        {
            registry.RegisterPower(power);
        }

        registry.RegisterCard(typeof(StatusCardPool), typeof(C4));
        registry.RegisterRelic<EventRelicPool, RightMigratoryEye>();
        registry.RegisterRelic<EventRelicPool, LeftMigratoryEye>();
    }

    internal static void Install(Harmony harmony)
    {
        Integration.ActLikeIt2Bridge.Register<SunsetCourtAct>();
    }
}
