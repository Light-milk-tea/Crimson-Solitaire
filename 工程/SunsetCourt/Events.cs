using CrimsonSolitaire.SunsetCourt.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Events;

public abstract class SunsetEvent : ModEventTemplate
{
    public override bool IsShared => false;

    protected abstract string PortraitPath { get; }

    public override EventAssetProfile AssetProfile => new(InitialPortraitPath: PortraitPath);

    public override IEnumerable<string> GetAssetPaths(IRunState runState)
    {
        string missing = "res://images/events/" + Id.Entry.ToLowerInvariant() + ".png";
        return base.GetAssetPaths(runState)
            .Where(path => !string.Equals(path, missing, StringComparison.Ordinal))
            .Append(PortraitPath)
            .Distinct(StringComparer.Ordinal);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [];

    protected EventOption Choice(Func<Task> onChosen, string optionKey, string pageKey = "INITIAL") =>
        new(this, onChosen, $"{Id.Entry}.pages.{pageKey}.options.{optionKey}", []);

    protected EventOption Locked(string optionKey, string pageKey = "INITIAL") =>
        new(this, null, $"{Id.Entry}.pages.{pageKey}.options.{optionKey}", Array.Empty<IHoverTip>());

    protected EventOption HpChoice(int hpLoss, Func<Task> onChosen, string optionKey, string lockedKey)
    {
        if (Owner!.Creature.CurrentHp <= hpLoss)
        {
            return Locked(lockedKey);
        }

        return Choice(onChosen, optionKey).ThatDoesDamage(hpLoss);
    }

    protected void End(string pageKey) => SetEventFinished(PageDescription(pageKey));

    protected Task Heal(int amount) => CreatureCmd.Heal(Owner!.Creature, amount, true);

    protected Task LoseHp(int amount) =>
        CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);

    protected Task GainGold(int amount) => PlayerCmd.GainGold(amount, Owner!, false);

    protected Task SpendGold(int amount) => PlayerCmd.LoseGold(amount, Owner!, GoldLossType.Spent);

    protected Task GainMaxHp(int amount) => CreatureCmd.GainMaxHp(Owner!.Creature, amount);
}

public sealed class PuppetHeart : SunsetEvent
{
    protected override string PortraitPath => "res://images/events/doll_room.png";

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
    protected override string PortraitPath => "res://images/events/luminous_choir.png";

    private const int RelicHpLoss = 11;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        HpChoice(RelicHpLoss, TakeRelics, "TAKE", "TAKE_LOCKED"),
        Choice(WalkAway, "LEAVE")
    ];

    private async Task TakeRelics()
    {
        await LoseHp(RelicHpLoss);
        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner!);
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

    protected override string PortraitPath => "res://images/events/war_historian_repy.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        EventOption share = Owner!.Creature.MaxHp <= CapLoss
            ? Locked("SHARE_LOCKED")
            : Choice(Share, "SHARE");
        return [share, Choice(Decline, "LEAVE")];
    }

    private async Task Share()
    {
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, CapLoss, false);
        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner);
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
    protected override string PortraitPath => "res://images/events/mirror_mask3.png";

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
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, 4, false);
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
    private const int PushHp = 11;
    private const int DropHp = 4;
    private const int LeaveHeal = 6;

    protected override string PortraitPath => "res://images/events/doll_room.png";

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Choice(PickUp, "TAKE"),
        Choice(Leave, "LEAVE")
    ];

    private Task PickUp()
    {
        EventOption push = Owner!.Creature.CurrentHp <= PushHp
            ? Locked("PUSH_LOCKED", "CHASE")
            : Choice(PushThrough, "PUSH", "CHASE");
        SetEventState(PageDescription("CHASE"), [push, Choice(DropIt, "DROP", "CHASE")]);
        return Task.CompletedTask;
    }

    private async Task PushThrough()
    {
        await LoseHp(PushHp);
        await RelicCmd.Obtain(ModelDb.Relic<BrokenDoll>().ToMutable(), Owner!);
        End("KEPT");
    }

    private async Task DropIt()
    {
        await LoseHp(DropHp);
        End("DROPPED");
    }

    private async Task Leave()
    {
        await Heal(LeaveHeal);
        End("LEAVE");
    }
}

public sealed class ThornCrown : SunsetEvent
{
    protected override string PortraitPath => "res://images/events/crystal_sphere.png";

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
