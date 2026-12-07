using CrimsonSolitaire.SunsetCourt.Relics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Events;


public sealed class PuppetHeart : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/castle_gate.png";

    private const int GemGold = 85;
    private const int QuietHeal = 10;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(TakeHeart, "TAKE"),
        Choice(LeaveIt, "LEAVE")
    ];

    private async Task TakeHeart()
    {
        await GainGold(GemGold);
        End("TAKE");
    }

    private async Task LeaveIt()
    {
        await Heal(QuietHeal);
        End("LEAVE");
    }
}

public sealed class IncenseChapel : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/incense_chapel.png";

    private const int RelicHpLoss = 11;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        HpChoice(RelicHpLoss, TakeRelics, "TAKE", "TAKE_LOCKED"),
        Choice(WalkAway, "LEAVE")
    ];

    private async Task TakeRelics()
    {
        await LoseHp(RelicHpLoss);
        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner!, Rng);
        await RelicCmd.Obtain(relic.ToMutable(), Owner!);
        End("TAKE");
    }

    private Task WalkAway()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class TinDetective : SunsetEvent
{
    private const int CapLoss = 6;

    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/tin_detective.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        EventOption share = Owner!.Creature.MaxHp <= CapLoss
            ? Locked("SHARE_LOCKED")
            : Choice(Share, "SHARE");
        return [share, Choice(Decline, "LEAVE")];
    }

    private async Task Share()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, CapLoss, null);
        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, Rng);
        await RelicCmd.Obtain(relic.ToMutable(), Owner);
        End("SHARE");
    }

    private Task Decline()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class MaskedBall : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/masked_ball.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        string[] pool = ["DRESS", "PRAISE", "DANCE", "SING", "UNMASK"];
        for (int i = pool.Length - 1; i > 0; i--)
        {
            int swap = Rng.NextInt(i + 1);
            (pool[i], pool[swap]) = (pool[swap], pool[i]);
        }

        List<EventOption> options = [];
        foreach (string key in pool.Take(4))
        {
            options.Add(OptionFor(key));
        }

        options.Add(Choice(SneakAway, "SNEAK"));
        return options;
    }

    private EventOption OptionFor(string key) => key switch
    {
        "DRESS" => Owner!.Gold < 10 ? Locked("DRESS_LOCKED") : Choice(Dress, "DRESS"),
        "PRAISE" => Owner!.Gold < 10 ? Locked("PRAISE_LOCKED") : Choice(Praise, "PRAISE"),
        "DANCE" => Owner!.Creature.MaxHp <= 4 ? Locked("DANCE_LOCKED") : Choice(Dance, "DANCE"),
        "SING" => HpChoice(5, Sing, "SING", "SING_LOCKED"),
        "UNMASK" => HpChoice(5, Unmask, "UNMASK", "UNMASK_LOCKED"),
        _ => Choice(SneakAway, "SNEAK")
    };

    private async Task Dress()
    {
        await SpendGold(10);
        await Heal(8);
        End("DRESS");
    }

    private async Task Praise()
    {
        await SpendGold(10);
        await GainMaxHp(6);
        End("PRAISE");
    }

    private async Task Dance()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, 4, null);
        await Heal(10);
        End("DANCE");
    }

    private async Task Sing()
    {
        await LoseHp(5);
        await GainMaxHp(8);
        End("SING");
    }

    private async Task Unmask()
    {
        await LoseHp(5);
        await GainGold(15);
        End("UNMASK");
    }

    private Task SneakAway()
    {
        End("SNEAK");
        return Task.CompletedTask;
    }
}

public sealed class Release : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/release.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        EventOption look = Owner!.Creature.MaxHp <= 4 ? Locked("LOOK_LOCKED") : Choice(Look, "LOOK");
        return [look, Choice(Leave, "LEAVE")];
    }

    private async Task Look()
    {
        await LoseMaxHp(4);
        SetEventState(PageDescription("DOLL"), [Choice(TakeDoll, "TAKE", "DOLL")]);
    }

    private async Task TakeDoll()
    {
        await GainMaxHp(8);
        await RelicCmd.Obtain(ModelDb.Relic<BrokenDoll>().ToMutable(), Owner!);
        End("TAKE");
    }

    private async Task Leave()
    {
        await GainMaxHp(4);
        End("LEAVE");
    }
}

public sealed class ThornCrown : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/thorn_crown.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        HpChoice(1, TakeCrown, "TAKE", "TAKE_LOCKED"),
        Choice(WalkAway, "LEAVE")
    ];

    private async Task TakeCrown()
    {
        await LoseHp(1);
        RelicModel crown = Rng.NextInt(2) == 0
            ? ModelDb.Relic<RightMigratoryEye>()
            : ModelDb.Relic<LeftMigratoryEye>();
        await RelicCmd.Obtain(crown.ToMutable(), Owner!);
        End("TAKE");
    }

    private Task WalkAway()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }
}

public sealed class DontDisturbThem : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/dont_disturb_them.png";

    public override bool IsAllowed(MegaCrit.Sts2.Core.Runs.IRunState runState) =>
        !runState.Players.Any(player => player.Relics.Any(relic => relic is ThirstHall.Relics.DanceOfTheCondemned));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(Listen, "LISTEN"),
        Choice(WalkOff, "LEAVE")
    ];

    private Task Listen()
    {
        EnterCombatWithoutExitingEvent<Homeland.Encounters.SelfBindEvent>(Array.Empty<MegaCrit.Sts2.Core.Rewards.Reward>(), true);
        return Task.CompletedTask;
    }

    private Task WalkOff()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }

    public override Task Resume(MegaCrit.Sts2.Core.Rooms.AbstractRoom exitedRoom)
    {
        SetEventState(PageDescription("AFTER"), [Choice(TakeIt, "TAKE", "AFTER"), Choice(WalkOff, "LEAVE", "AFTER")]);
        return Task.CompletedTask;
    }

    private async Task TakeIt()
    {
        await RelicCmd.Obtain(ModelDb.Relic<ThirstHall.Relics.DanceOfTheCondemned>().ToMutable(), Owner!);
        End("TAKE");
    }
}

public sealed class RevengePlay : SunsetEvent
{
    protected override string PortraitPath => "res://CrimsonSolitaire/images/events/revenge_play.png";

    public override bool IsAllowed(MegaCrit.Sts2.Core.Runs.IRunState runState) =>
        runState.Players.Any(player => player.Relics.Any(relic => relic is ThirstHall.Relics.DanceOfTheCondemned))
        && !runState.Players.Any(player => player.Relics.Any(relic => relic is ThirstHall.Relics.FirstPage));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(Read, "READ"),
        Choice(WalkOff, "LEAVE")
    ];

    private Task Read()
    {
        EnterCombatWithoutExitingEvent<BloodMoon.Encounters.ObservationEvent>(Array.Empty<MegaCrit.Sts2.Core.Rewards.Reward>(), true);
        return Task.CompletedTask;
    }

    private Task WalkOff()
    {
        End("LEAVE");
        return Task.CompletedTask;
    }

    public override Task Resume(MegaCrit.Sts2.Core.Rooms.AbstractRoom exitedRoom)
    {
        SetEventState(PageDescription("AFTER"), [Choice(TakePage, "TAKE", "AFTER"), Choice(WalkOff, "LEAVE", "AFTER")]);
        return Task.CompletedTask;
    }

    private async Task TakePage()
    {
        await RelicCmd.Obtain(ModelDb.Relic<ThirstHall.Relics.FirstPage>().ToMutable(), Owner!);
        End("TAKE");
    }
}
