using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Relics;
using CrimsonSolitaire.ThirstHall.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace CrimsonSolitaire.SunsetCourt.Events;

/// <summary>每一幕问号房里会出现哪些事件。</summary>
public static class EventRoster
{
    public static readonly Type[] ActOne =
    [
        typeof(PuppetHeart), typeof(IncenseChapel), typeof(TinDetective), typeof(MaskedBall), typeof(ThornCrown),
        typeof(Release), typeof(TerraceStories), typeof(AdvanceParty), typeof(GaulVeteran), typeof(BobFarm),
        typeof(CoffinPlea), typeof(SafeCorner), typeof(CoinStage), typeof(HiredAdventurer), typeof(SleepingStatues),
        typeof(DuckPremiere)
    ];

    public static readonly Type[] ActTwo =
    [
        typeof(PuppetHeart), typeof(IncenseChapel), typeof(TinDetective), typeof(MaskedBall), typeof(ThornCrown),
        typeof(Release), typeof(DollChase), typeof(DontDisturbThem), typeof(HiddenSlate), typeof(HiddenBedroom),
        typeof(DurinCellar), typeof(ZalakCellar), typeof(StoryBoxes), typeof(TwoEmperors), typeof(StoneSword),
        typeof(HiredAdventurer), typeof(RedShoes), typeof(WanderingMusician), typeof(TableYouth), typeof(TroupePast),
        typeof(ChainedGirl), typeof(DuckBanquet), typeof(MockPuppet), typeof(Scapegoat), typeof(StallVendor)
    ];

    public static readonly Type[] ActThree =
    [
        typeof(PuppetHeart), typeof(IncenseChapel), typeof(TinDetective), typeof(MaskedBall), typeof(ThornCrown),
        typeof(RevengePlay), typeof(StoneSword), typeof(TwoEmperors), typeof(FateBox), typeof(HistoryGift),
        typeof(RedShoes), typeof(WanderingMusician), typeof(TableYouth), typeof(TroupePast), typeof(ShadowKnights),
        typeof(MadArtists), typeof(MockPuppet), typeof(UrsusWarehouse), typeof(Connoisseur), typeof(LeithanianInvite),
        typeof(DoorArgument), typeof(DollChase), typeof(WindowLetter)
    ];

    public static IEnumerable<EventModel> Models(IEnumerable<Type> types) =>
        types.Select(type => ModelDb.GetById<EventModel>(ModelDb.GetId(type)));
}

public sealed class PuppetHeart : SunsetEvent
{
    protected override string Picture => "castle_gate";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TAKE", async () =>
        {
            await GainGold(120);
            await Curse<Guilty>();
        }, tips: CardTip<Guilty>()),
        Pick("LEAVE", () => Heal(12))
    ];
}

public sealed class IncenseChapel : SunsetEvent
{
    protected override string Picture => "incense_chapel";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TAKE", RandomRelic, hp: 12),
        Pick("BREATHE", () => Transform(1)),
        Pick("LEAVE")
    ];
}

public sealed class TinDetective : SunsetEvent
{
    protected override string Picture => "tin_detective";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("SHARE", RandomRelic, maxHp: 7),
        Pick("HIRE", RemoveCard, gold: 60),
        Pick("LEAVE")
    ];
}

public sealed class MaskedBall : SunsetEvent
{
    protected override string Picture => "masked_ball";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        .. Draw(3, "DRESS", "PRAISE", "DANCE", "SING", "UNMASK").Select(Offer),
        Pick("SNEAK")
    ];

    private EventOption Offer(string key) => key switch
    {
        "DRESS" => Pick(key, () => Heal(20), gold: 35),
        "PRAISE" => Pick(key, () => GainMaxHp(7), gold: 50),
        "DANCE" => Pick(key, RemoveCard, maxHp: 4),
        "SING" => Pick(key, () => Upgrade(1), hp: 6),
        _ => Pick(key, () => GainGold(70), hp: 9)
    };
}

public sealed class ThornCrown : SunsetEvent
{
    protected override string Picture => "thorn_crown";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("RIGHT", Relic<RightMigratoryEye>, hp: 8, end: "TAKE", tips: RelicTip<RightMigratoryEye>()),
        Pick("LEFT", Relic<LeftMigratoryEye>, hp: 8, end: "TAKE", tips: RelicTip<LeftMigratoryEye>()),
        Pick("LEAVE")
    ];
}

public sealed class Release : SunsetEvent
{
    protected override string Picture => "release";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("LOOK", () =>
        {
            Turn("DOLL", Pick("TAKE", Relic<BrokenDoll>, page: "DOLL", tips: RelicTip<BrokenDoll>()));
            return Task.CompletedTask;
        }, hp: 6, stay: true),
        Pick("LEAVE", () => Heal(12))
    ];
}

public sealed class TerraceStories : SunsetEvent
{
    protected override string Picture => "camp_fire";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("LISTEN", () => OfferCard()),
        Pick("SWAP", () => Potions(2), gold: 25)
    ];
}

public sealed class AdvanceParty : SunsetEvent
{
    protected override string Picture => "camp_fire";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TRADE", () => Upgrade(1)),
        Pick("SUPPLY", async () =>
        {
            await Heal(8);
            await Potions(1);
        })
    ];
}

public sealed class GaulVeteran : SunsetEvent
{
    protected override string Picture => "castle_gate";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("LISTEN", () => Upgrade(1)),
        Pick("CORRECT", RemoveCard, hp: 9)
    ];
}

public sealed class BobFarm : SunsetEvent
{
    protected override string Picture => "bob_farm";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("BUY", () => GainMaxHp(7), gold: 50),
        Pick("SINGLE", () => Potions(1), gold: 15),
        Pick("LEAVE")
    ];
}

public sealed class CoffinPlea : SunsetEvent
{
    protected override string Picture => "coffin";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("OPEN", Relic<FriendshipProof>, hp: 9, tips: RelicTip<FriendshipProof>()),
        Pick("JEWELS", () => GainGold(60))
    ];
}

public sealed class SafeCorner : SunsetEvent
{
    protected override string Picture => "safe_corner";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("REST", () => Heal(20)),
        .. Draw(2, "TRAIN", "EPIC", "COUNT").Select(key => key switch
        {
            "TRAIN" => Pick(key, () => Upgrade(1)),
            "EPIC" => Pick(key, () => GainMaxHp(5)),
            _ => Pick(key, () => GainGold(50))
        })
    ];
}

public sealed class CoinStage : SunsetEvent
{
    protected override string Picture => "coin_stage";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("PAY", Play, gold: 30, stay: true),
        Pick("LEAVE")
    ];

    private async Task Play()
    {
        switch (Rng.NextInt(6))
        {
            case 0:
                await GainGold(15);
                End("COIN");
                break;
            case 1:
                await GainGold(50);
                End("FLOWERS");
                break;
            case 2:
                await Heal(10);
                End("CLOWN");
                break;
            case 3:
                await RandomRelic();
                End("KING");
                break;
            case 4:
                End("EMPTY");
                break;
            default:
                await GainGold(80);
                End("BURST");
                break;
        }
    }
}

public sealed class HiddenSlate : SunsetEvent
{
    protected override string Picture => "hidden_slate";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TAKE", Relic<KandFlower>, hp: 10, tips: RelicTip<KandFlower>()),
        Pick("LEAVE", () => GainMaxHp(4))
    ];
}

public sealed class HiddenBedroom : SunsetEvent
{
    protected override string Picture => "bedroom";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("REST", () => Heal(25)),
        Pick("TAKE", async () =>
        {
            await RandomRelic();
            await Curse<Shame>();
        }, tips: CardTip<Shame>())
    ];
}

public sealed class DurinCellar : SunsetEvent
{
    protected override string Picture => "durin_cellar";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("SIP", () => GainGold(50), hp: 6),
        Pick("HALF", () => Upgrade(2), hp: 12),
        Pick("BARREL", async () =>
        {
            await RandomRelic();
            await Potions(1);
        }, hp: 18),
        Pick("LEAVE")
    ];
}

public sealed class ZalakCellar : SunsetEvent
{
    protected override string Picture => "zalak_cellar";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("DEEP", async () =>
        {
            if (Rng.NextInt(2) == 0)
            {
                await RandomRelic();
                End("RELIC");
            }
            else
            {
                await GainGold(90);
                End("GOLD");
            }
        }, hp: 11, stay: true),
        Pick("SHALLOW", async () =>
        {
            if (Rng.NextInt(2) == 0)
            {
                await Potions(1);
                End("FOOD");
            }
            else
            {
                await GainGold(45);
                End("COINS");
            }
        }, hp: 4, stay: true),
        Pick("LEAVE")
    ];
}

public sealed class StoryBoxes : SunsetEvent
{
    protected override string Picture => "story_boxes";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("LISTEN", async () =>
        {
            if (Rng.NextInt(2) == 0)
            {
                await RandomRelic();
                End("RELIC");
            }
            else
            {
                await Heal(15);
                End("BREAD");
            }
        }, gold: 50, stay: true),
        Pick("STEAL", async () =>
        {
            await RandomRelic();
            await Curse<Regret>();
        }, tips: CardTip<Regret>()),
        Pick("LEAVE")
    ];
}

public sealed class TwoEmperors : SunsetEvent
{
    protected override string Picture => "two_emperors";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("SCOLD", () => OfferCard()),
        Pick("PRAISE", () => OfferCard(CardRarityOddsType.BossEncounter), gold: 90),
        Pick("BOTH", RemoveCard, hp: 8)
    ];
}

public sealed class StoneSword : SunsetEvent
{
    protected override string Picture => "stone_sword";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("BREAK", async () =>
        {
            await GainGold(110);
            await Curse<Clumsy>();
        }, tips: CardTip<Clumsy>()),
        Pick("STONE", () => GainMaxHp(8), hp: 8),
        Pick("LEAVE", () => Heal(12))
    ];
}

public sealed class FateBox : SunsetEvent
{
    protected override string Picture => "fate_box";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("ACCEPT", async () =>
        {
            await RandomRelic();
            if (Rng.NextInt(2) == 0)
            {
                End("COMEDY");
                return;
            }

            await Curse<Doubt>();
            End("TRAGEDY");
        }, stay: true, tips: CardTip<Doubt>()),
        Pick("COINS", () => GainGold(80))
    ];
}

public sealed class HistoryGift : SunsetEvent
{
    protected override string Picture => "history_gift";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TAKE", async () =>
        {
            await RandomRelic();
            await Curse<Regret>();
        }, tips: CardTip<Regret>()),
        Pick("COPY", () => Upgrade(2), hp: 10),
        Pick("BURY", () => GainMaxHp(5))
    ];
}

public sealed class HiredAdventurer : SunsetEvent
{
    protected override string Picture => "castle_gate";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("TIP", () => OfferCard(), gold: 20),
        Pick("PAY", () => OfferCard(CardRarityOddsType.Uniform), gold: 50),
        Pick("SINCERE", async () =>
        {
            if (Rng.NextInt(4) == 0)
            {
                await Potions(2);
                End("CAME");
            }
            else
            {
                End("SINCERE");
            }
        }, stay: true)
    ];
}

public sealed class RedShoes : SunsetEvent
{
    protected override string Picture => "red_shoes";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("DANCE", RandomRelic, gold: 80),
        Pick("DAWN", () => Transform(2), hp: 7),
        Pick("LEAVE")
    ];
}

public sealed class WanderingMusician : SunsetEvent
{
    private static readonly int[] Chance = [30, 50, 70, 100];

    private int _attempt;

    protected override string Picture => "musician";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("PLAY", Compose, gold: 35, stay: true),
        Pick("LEAVE")
    ];

    private async Task Compose()
    {
        int chance = Chance[Math.Min(_attempt++, Chance.Length - 1)];
        if (Rng.NextInt(100) < chance)
        {
            await RandomRelic();
            End("SONG");
            return;
        }

        Turn($"AGAIN{_attempt}",
            Pick("PLAY", Compose, gold: 35, page: $"AGAIN{_attempt}", stay: true),
            Pick("GIFT", () => Potions(1), page: $"AGAIN{_attempt}"));
    }
}

public sealed class TableYouth : SunsetEvent
{
    protected override string Picture => "table_youth";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        // 至少要拿得出 40 金币，免得身无分文时白拿一件遗物。
        Pick("TRADE", RandomRelic, gold: Math.Max(40, Owner!.Gold)),
        Pick("COAX", () => OfferCard(), hp: 5),
        Pick("LEAVE")
    ];
}

public sealed class TroupePast : SunsetEvent
{
    protected override string Picture => "troupe_past";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("PAY", () =>
        {
            Turn("ASK", Draw(3, "BLADE", "FLOWER", "SHADOW", "ADULT").Select(Ask).ToArray());
            return Task.CompletedTask;
        }, gold: 45, stay: true),
        Pick("LEAVE")
    ];

    private EventOption Ask(string key) => key switch
    {
        "BLADE" => Pick(key, () => Upgrade(2), page: "ASK"),
        "FLOWER" => Pick(key, () => GainMaxHp(7), page: "ASK"),
        "SHADOW" => Pick(key, () => OfferCard(CardRarityOddsType.Uniform), page: "ASK"),
        _ => Pick(key, async () =>
        {
            await GainGold(30);
            await Potions(1);
        }, page: "ASK")
    };
}

public sealed class Scapegoat : SunsetEvent
{
    protected override string Picture => "scapegoat";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("FAMILIAR", RandomRelic, allowed: Has<FriendshipProof>()),
        Pick("GUIDE", () => GainGold(75), hp: 8),
        Pick("WARY", () => Heal(12))
    ];
}

public sealed class StallVendor : SunsetEvent
{
    protected override string Picture => "castle_gate";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("SHOW", () => GainGold(120), allowed: Has<KandFlower>()),
        Pick("BUY", RandomRelic, gold: 90),
        Pick("BOTTLES", () => Potions(2), gold: 35),
        Pick("LEAVE")
    ];
}

public sealed class Connoisseur : SunsetEvent
{
    protected override string Picture => "connoisseur";

    public override bool IsAllowed(IRunState runState) => AnyoneHas<KandFlower>(runState);

    // 带着石板的人只在“送”和“给她看”之间选，拒绝没有任何好处。拒绝留给联机时没有石板的队友当出口。
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        bool holds = Has<KandFlower>();
        List<EventOption> options =
        [
            Pick("GIVE", async () =>
            {
                await Lose<KandFlower>();
                await Relic<BeautyAndUgliness>();
            }, allowed: holds, tips: RelicTip<BeautyAndUgliness>()),
            Pick("SHOW", () => GainMaxHp(6), allowed: holds)
        ];
        if (!holds)
        {
            options.Add(Pick("REFUSE"));
        }

        return options;
    }
}

public sealed class LeithanianInvite : SunsetEvent
{
    protected override string Picture => "invitation";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("ATTEND", async () =>
        {
            await GainGold(130);
            await Curse<Doubt>();
        }, tips: CardTip<Doubt>()),
        Pick("SKIP", () => Heal(18))
    ];
}

public sealed class DoorArgument : SunsetEvent
{
    protected override string Picture => "door_argument";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("ENTER", Relic<Epiphany>, hp: 10, tips: RelicTip<Epiphany>()),
        Pick("EAVESDROP", () => Upgrade(1)),
    ];
}

public sealed class DollChase : SunsetEvent
{
    private int _hits;

    protected override string Picture => "doll_chase";

    public override bool IsAllowed(IRunState runState) => AnyoneHas<BrokenDoll>(runState);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => Chase("INITIAL");

    private EventOption[] Chase(string page) =>
    [
        Pick("GUARD", Guard, hp: 4, page: page, stay: true),
        Pick("DROP", async () =>
        {
            await Lose<BrokenDoll>();
            await Heal(10);
        }, page: page)
    ];

    private async Task Guard()
    {
        if (++_hits < 3)
        {
            Turn($"HIT{_hits}", Chase($"HIT{_hits}"));
            return;
        }

        await RandomRelic();
        End("SCISSORS");
    }
}

public sealed class WindowLetter : SunsetEvent
{
    protected override string Picture => "window_letter";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("ASK", Relic<BlankWill>, tips: RelicTip<BlankWill>()),
        Pick("CATCH", RemoveCard)
    ];
}

/// <summary>通往第四幕的第一步：打完后拿到死囚之舞。</summary>
public sealed class DontDisturbThem : SunsetEvent
{
    protected override string Picture => "dont_disturb_them";

    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) => !AnyoneHas<DanceOfTheCondemned>(runState);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("LISTEN", () => Fight<Homeland.Encounters.SelfBindEvent>(), stay: true, tips: RelicTip<DanceOfTheCondemned>()),
        Pick("LEAVE")
    ];

    public override Task Resume(AbstractRoom exitedRoom)
    {
        Turn("AFTER",
            Pick("TAKE", Relic<DanceOfTheCondemned>, page: "AFTER", tips: RelicTip<DanceOfTheCondemned>()),
            Pick("BURN", () => Heal(12), page: "AFTER"));
        return Task.CompletedTask;
    }
}

/// <summary>第二步：拿到初幕，打过第三幕首领后进入渴欲大厅。</summary>
public sealed class RevengePlay : SunsetEvent
{
    protected override string Picture => "revenge_play";

    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) =>
        AnyoneHas<DanceOfTheCondemned>(runState) && !AnyoneHas<FirstPage>(runState);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick("READ", () => Fight<BloodMoon.Encounters.ObservationEvent>(new RelicReward(Owner!)), stay: true, tips: RelicTip<FirstPage>()),
        Pick("LEAVE")
    ];

    public override Task Resume(AbstractRoom exitedRoom)
    {
        Turn("AFTER",
            Pick("TAKE", Relic<FirstPage>, page: "AFTER", tips: RelicTip<FirstPage>()),
            Pick("BURN", () => Heal(20), page: "AFTER"));
        return Task.CompletedTask;
    }
}

public sealed class SleepingStatues : FightEvent<StatueWakeFight>
{
    protected override string Picture => "statues";

    protected override string FightKey => "WAKE";

    protected override Reward[] Spoils() => [new RelicReward(Owner!)];
}

public sealed class DuckPremiere : FightEvent<DuckShowFight>
{
    protected override string Picture => "duck";

    protected override string FightKey => "CHASE";

    protected override Reward[] Spoils() => [new GoldReward(80, Owner!)];
}

public sealed class DuckBanquet : FightEvent<DuckBanquetFight>
{
    protected override string Picture => "duck";

    protected override string FightKey => "GRAB";

    protected override Reward[] Spoils() => [new PotionReward(Owner!), new PotionReward(Owner!)];
}

public sealed class MockPuppet : FightEvent<RatPunchFight>
{
    protected override string Picture => "duck";

    protected override string FightKey => "TEACH";

    protected override Reward[] Spoils() => [new GoldReward(100, Owner!)];
}

public sealed class ChainedGirl : FightEvent<ChainedBloodFight>
{
    protected override string Picture => "chained_girl";

    protected override string FightKey => "HELP";

    protected override Reward[] Spoils() => [new RelicReward(Owner!)];
}

public sealed class UrsusWarehouse : FightEvent<UrsusMemoryFight>
{
    protected override string Picture => "ursus_photo";

    protected override string FightKey => "RUMMAGE";

    protected override Reward[] Spoils() => [new RelicReward(Owner!)];
}

public sealed class MadArtists : FightEvent<ArtistBrawlFight>
{
    protected override string Picture => "incense_chapel";

    protected override string FightKey => "OPEN";

    protected override Reward[] Spoils() => [new RelicReward(Owner!)];
}

public sealed class ShadowKnights : FightEvent<KnightDuelFight>
{
    protected override string Picture => "incense_chapel";

    protected override string FightKey => "ACCEPT";

    protected override Reward[] Spoils() => [new RelicReward(Owner!), new RelicReward(Owner!)];
}
