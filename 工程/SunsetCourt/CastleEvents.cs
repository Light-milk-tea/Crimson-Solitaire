using CrimsonSolitaire.SunsetCourt.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace CrimsonSolitaire.SunsetCourt.Events;

public sealed class QuietCorner : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/camp_fire.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice(Rest, "REST")];

    private async Task Rest()
    {
        await Heal(12);
        End("REST");
    }
}

public sealed class TerraceStories : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/camp_fire.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice(Listen, "LISTEN")];

    private async Task Listen()
    {
        await OfferCards(3, CardRarityOddsType.RegularEncounter);
        End("LISTEN");
    }
}

public sealed class AdvanceParty : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/camp_fire.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice(TradeNotes, "TRADE")];

    private async Task TradeNotes()
    {
        await UpgradeOne();
        End("TRADE");
    }
}

public sealed class GaulVeteran : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/castle_gate.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice(Listen, "LISTEN")];

    private async Task Listen()
    {
        await UpgradeOne();
        await GainGold(25);
        End("LISTEN");
    }
}

public sealed class BobFarm : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/bob_farm.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GoldChoice(50, Buy, "BUY", "BUY_LOCKED"),
        Choice(Leave, "LEAVE")
    ];

    private async Task Buy()
    {
        await SpendGold(50);
        await GainMaxHp(6);
        End("BUY");
    }

    private Task Leave()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class CoffinPlea : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/coffin.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        HpChoice(9, OpenIt, "OPEN", "OPEN_LOCKED"),
        Choice(TakeJewels, "JEWELS")
    ];

    private async Task OpenIt()
    {
        await LoseHp(9);
        await ObtainNamed<FriendshipProof>();
        End("OPEN");
    }

    private async Task TakeJewels()
    {
        await GainGold(40);
        End("JEWELS");
    }
}

public sealed class SafeCorner : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/camp_fire.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        string[] pool = ["TRAIN", "EPIC", "COUNT"];
        for (int i = pool.Length - 1; i > 0; i--)
        {
            int swap = Rng.NextInt(i + 1);
            (pool[i], pool[swap]) = (pool[swap], pool[i]);
        }

        List<EventOption> options = [Choice(Rest, "REST")];
        foreach (string key in pool.Take(2))
        {
            options.Add(key switch
            {
                "TRAIN" => Choice(Train, "TRAIN"),
                "EPIC" => Choice(Epic, "EPIC"),
                _ => Choice(CountSupplies, "COUNT")
            });
        }

        return options;
    }

    private async Task Rest()
    {
        await Heal(20);
        End("REST");
    }

    private async Task Train()
    {
        await UpgradeOne();
        End("TRAIN");
    }

    private async Task Epic()
    {
        await GainMaxHp(6);
        End("EPIC");
    }

    private async Task CountSupplies()
    {
        await GainGold(40);
        End("COUNT");
    }
}

public sealed class CoinStage : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/coin_stage.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GoldChoice(25, Pay, "PAY", "PAY_LOCKED"),
        Choice(Leave, "LEAVE")
    ];

    private async Task Pay()
    {
        await SpendGold(25);
        int roll = Rng.NextInt(6);
        switch (roll)
        {
            case 0:
                await GainGold(15);
                End("COIN");
                break;
            case 1:
                await GainGold(45);
                End("FLOWERS");
                break;
            case 2:
                await Heal(8);
                End("CLOWN");
                break;
            case 3:
                await ObtainRelic();
                End("KING");
                break;
            case 4:
                End("EMPTY");
                break;
            default:
                await GainGold(75);
                End("BURST");
                break;
        }
    }

    private Task Leave()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class HiddenSlate : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/hidden_slate.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(TakeSlate, "TAKE"),
        Choice(Leave, "LEAVE")
    ];

    private async Task TakeSlate()
    {
        await ObtainNamed<KandFlower>();
        End("TAKE");
    }

    private async Task Leave()
    {
        await GainMaxHp(4);
        End("LEAVE");
    }
}

public sealed class HiddenBedroom : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/bedroom.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(Rest, "REST"),
        Choice(TakeSculpture, "TAKE")
    ];

    private async Task Rest()
    {
        await Heal(12);
        End("REST");
    }

    private async Task TakeSculpture()
    {
        await ObtainRelic();
        End("TAKE");
    }
}

public sealed class DurinCellar : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/durin_cellar.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        HpChoice(8, Sip, "SIP", "SIP_LOCKED"),
        HpChoice(12, Half, "HALF", "HALF_LOCKED"),
        HpChoice(20, Barrel, "BARREL", "BARREL_LOCKED"),
        Choice(Leave, "LEAVE")
    ];

    private async Task Sip()
    {
        await LoseHp(8);
        await GainGold(60);
        End("SIP");
    }

    private async Task Half()
    {
        await LoseHp(12);
        await OfferCards(3, CardRarityOddsType.RegularEncounter);
        End("HALF");
    }

    private async Task Barrel()
    {
        await LoseHp(20);
        await ObtainRelic();
        End("BARREL");
    }

    private Task Leave()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class ZalakCellar : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/zalak_cellar.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        EventOption deep = Owner!.Creature.MaxHp <= 6 ? Locked("DEEP_LOCKED") : Choice(DigDeep, "DEEP");
        EventOption shallow = Owner.Creature.MaxHp <= 3 ? Locked("SHALLOW_LOCKED") : Choice(DigShallow, "SHALLOW");
        return [deep, shallow, Choice(Leave, "LEAVE")];
    }

    private async Task DigDeep()
    {
        await LoseMaxHp(6);
        if (Rng.NextInt(2) == 0)
        {
            await ObtainRelic();
            End("RELIC");
        }
        else
        {
            await GainGold(80);
            End("GOLD");
        }
    }

    private async Task DigShallow()
    {
        await LoseMaxHp(3);
        if (Rng.NextInt(2) == 0)
        {
            await Heal(10);
            End("FOOD");
        }
        else
        {
            await GainGold(25);
            End("COINS");
        }
    }

    private Task Leave()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class StoryBoxes : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/story_boxes.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GoldChoice(50, Listen, "LISTEN", "LISTEN_LOCKED"),
        Choice(Leave, "LEAVE")
    ];

    private async Task Listen()
    {
        await SpendGold(50);
        if (Rng.NextInt(2) == 0)
        {
            await ObtainRelic();
            End("RELIC");
        }
        else
        {
            await Heal(8);
            End("BREAD");
        }
    }

    private Task Leave()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class TwoEmperors : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/two_emperors.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(Scold, "SCOLD"),
        GoldChoice(80, Praise, "PRAISE", "PRAISE_LOCKED")
    ];

    private async Task Scold()
    {
        await OfferCards(3, CardRarityOddsType.RegularEncounter);
        End("SCOLD");
    }

    private async Task Praise()
    {
        await SpendGold(80);
        await OfferCards(3, CardRarityOddsType.Uniform);
        End("PRAISE");
    }
}

public sealed class StoneSword : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/stone_sword.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(BreakSword, "BREAK"),
        Choice(UseStone, "STONE"),
        Choice(Leave, "LEAVE")
    ];

    private async Task BreakSword()
    {
        await LoseMaxHp(6);
        await GainGold(70);
        End("BREAK");
    }

    private async Task UseStone()
    {
        await GainMaxHp(8);
        End("STONE");
    }

    private async Task Leave()
    {
        await Heal(10);
        End("LEAVE");
    }
}

public sealed class FateBox : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/fate_box.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(Accept, "ACCEPT"),
        Choice(Coins, "COINS")
    ];

    private async Task Accept()
    {
        await ObtainRelic();
        End("ACCEPT");
    }

    private async Task Coins()
    {
        await GainGold(80);
        End("COINS");
    }
}

public sealed class HistoryGift : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/history_gift.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice(Take, "TAKE")];

    private async Task Take()
    {
        await ObtainRelic();
        End("TAKE");
    }
}

