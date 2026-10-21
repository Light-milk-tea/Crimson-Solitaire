using CrimsonSolitaire.Homeland.Acts;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.SunsetCourt.Events;
using CrimsonSolitaire.SunsetCourt.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Content;

namespace CrimsonSolitaire.Homeland;

internal static class HomelandContent
{
    internal static readonly Type[] EncounterTypes =
    [
        typeof(SurpriseWeak),
        typeof(DanceNormal),
        typeof(WatchNormal),
        typeof(BullyElite),
        typeof(CrowdElite),
        typeof(SnowPairBoss),
        typeof(WanderingPuppetBoss),
        typeof(AbandonedBoss)
    ];

    internal static void Register(ModContentRegistry registry)
    {
        registry.RegisterAct<HomelandAct>();
        foreach (Type encounter in EncounterTypes)
        {
            registry.RegisterActEncounter(typeof(HomelandAct), encounter);
        }

        registry.RegisterActEvent(typeof(HomelandAct), typeof(PuppetHeart));
        registry.RegisterActEvent(typeof(HomelandAct), typeof(IncenseChapel));
        registry.RegisterActEvent(typeof(HomelandAct), typeof(TinDetective));
        registry.RegisterActEvent(typeof(HomelandAct), typeof(MaskedBall));
        registry.RegisterActEvent(typeof(HomelandAct), typeof(ThornCrown));
        registry.RegisterActEvent(typeof(HomelandAct), typeof(Release));
        registry.RegisterRelic<MegaCrit.Sts2.Core.Models.RelicPools.EventRelicPool, CrimsonSolitaire.SunsetCourt.Relics.BrokenDoll>();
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
        registry.RegisterCard(typeof(MegaCrit.Sts2.Core.Models.CardPools.StatusCardPool), typeof(CrimsonSolitaire.SunsetCourt.Cards.Frozen));
        registry.RegisterCard(typeof(MegaCrit.Sts2.Core.Models.CardPools.StatusCardPool), typeof(CrimsonSolitaire.SunsetCourt.Cards.OriginiumCrystal));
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
        Integration.ActLikeIt2Bridge.Register<HomelandAct>();
    }
}
