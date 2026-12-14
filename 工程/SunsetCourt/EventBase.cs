using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Events;

/// <summary>
/// 事件基类。选项统一用 <see cref="Pick"/> 声明：代价写在参数里，由这里检查够不够付、扣除、收尾。
/// 付不起时显示通用的锁定说明；条件不满足时显示该选项自己的 <c>选项名_LOCKED</c> 文本。
/// </summary>
public abstract class SunsetEvent : ModEventTemplate
{
    private const string SharedLock = "CRIMSON_SOLITAIRE_EVENT_LOCKED.";

    // 联机时各选各的，和原版一致。会开打的事件必须全队投票，由它们自己改成 true。
    public override bool IsShared => false;

    protected abstract string Picture { get; }

    private string PicturePath => $"res://CrimsonSolitaire/images/events/{Picture}.png";

    public override EventAssetProfile AssetProfile => new(null, PicturePath);

    public override IEnumerable<string> GetAssetPaths(IRunState runState)
    {
        string missing = "res://images/events/" + Id.Entry.ToLowerInvariant() + ".png";
        return base.GetAssetPaths(runState)
            .Where(path => !string.Equals(path, missing, StringComparison.Ordinal))
            .Append(PicturePath)
            .Distinct(StringComparer.Ordinal);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [];

    /// <param name="end">选完后显示哪一页；默认和选项同名。</param>
    /// <param name="stay">true 表示效果里会自己换页或进战斗，不在这里收尾。</param>
    protected EventOption Pick(
        string key,
        Func<Task>? effect = null,
        int hp = 0,
        int maxHp = 0,
        int gold = 0,
        string page = "INITIAL",
        string? end = null,
        bool stay = false,
        bool allowed = true,
        IEnumerable<IHoverTip>? tips = null)
    {
        Player owner = Owner!;
        string path = $"{Id.Entry}.pages.{page}.options.{key}";
        string? locked = !allowed ? path + "_LOCKED"
            : hp > 0 && owner.Creature.CurrentHp <= hp ? SharedLock + "HP"
            : maxHp > 0 && owner.Creature.MaxHp <= maxHp ? SharedLock + "MAX_HP"
            : gold > 0 && owner.Gold < gold ? SharedLock + "GOLD"
            : null;
        if (locked != null)
        {
            return new EventOption(this, null, locked);
        }

        async Task Chosen()
        {
            if (gold > 0)
            {
                await PlayerCmd.LoseGold(gold, Owner!, GoldLossType.Spent);
            }

            if (hp > 0)
            {
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, hp,
                    ValueProp.Unblockable | ValueProp.Unpowered, null, null);
            }

            if (maxHp > 0)
            {
                await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, maxHp, null);
            }

            if (effect != null)
            {
                await effect();
            }

            if (!stay)
            {
                End(end ?? key);
            }
        }

        EventOption option = new(this, Chosen, path, tips ?? []);
        if (hp > 0)
        {
            option = option.ThatDoesDamage(hp);
        }

        if (maxHp > 0)
        {
            option = option.ThatDecreasesMaxHp(maxHp);
        }

        return option;
    }

    protected void End(string page) => SetEventFinished(PageDescription(page));

    protected void Turn(string page, params EventOption[] options) => SetEventState(PageDescription(page), options);

    protected static IEnumerable<IHoverTip> CardTip<T>() where T : CardModel => HoverTipFactory.FromCardWithCardHoverTips<T>();

    protected static IEnumerable<IHoverTip> RelicTip<T>() where T : RelicModel => HoverTipFactory.FromRelic<T>();

    protected Task Heal(int amount) => CreatureCmd.Heal(Owner!.Creature, amount);

    protected Task GainGold(int amount) => PlayerCmd.GainGold(amount, Owner!);

    protected Task GainMaxHp(int amount) => CreatureCmd.GainMaxHp(Owner!.Creature, amount);

    protected Task Curse<T>() where T : CardModel => CardPileCmd.AddCurseToDeck<T>(Owner!);

    protected async Task Upgrade(int count)
    {
        List<CardModel> cards = (await CardSelectCmd.FromDeckForUpgrade(Owner!,
            new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, count))).ToList();
        if (cards.Count > 0)
        {
            CardCmd.Upgrade(cards, CardPreviewStyle.EventLayout);
        }
    }

    protected async Task RemoveCard()
    {
        List<CardModel> cards = (await CardSelectCmd.FromDeckForRemoval(Owner!,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1))).ToList();
        await CardPileCmd.RemoveFromDeck(cards);
    }

    protected async Task Transform(int count)
    {
        List<CardModel> cards = (await CardSelectCmd.FromDeckForTransformation(Owner!,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, count))).ToList();
        foreach (CardModel card in cards)
        {
            await CardCmd.TransformToRandom(card, Rng, CardPreviewStyle.EventLayout);
        }
    }

    protected Task RandomRelic() =>
        RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(Owner!, Rng).ToMutable(), Owner!);

    protected Task Relic<T>() where T : RelicModel => RelicCmd.Obtain(ModelDb.Relic<T>().ToMutable(), Owner!);

    protected bool Has<T>() where T : RelicModel => Owner!.Relics.Any(relic => relic is T);

    protected async Task Lose<T>() where T : RelicModel
    {
        RelicModel? relic = Owner!.Relics.FirstOrDefault(relic => relic is T);
        if (relic != null)
        {
            await RelicCmd.Remove(relic);
        }
    }

    protected static bool AnyoneHas<T>(IRunState run) where T : RelicModel =>
        run.Players.Any(player => player.Relics.Any(relic => relic is T));

    /// <summary>三选一加一张牌。</summary>
    protected Task OfferCard(CardRarityOddsType odds = CardRarityOddsType.RegularEncounter) =>
        RewardsCmd.OfferCustom(Owner!,
        [
            new CardReward(new CardCreationOptions([Owner!.Character.CardPool], CardCreationSource.Other, odds), 3, Owner)
        ]);

    protected Task Potions(int count) =>
        RewardsCmd.OfferCustom(Owner!, Enumerable.Range(0, count).Select(_ => (Reward)new PotionReward(Owner!)).ToList());

    protected Task Fight<T>(params Reward[] extra) where T : EncounterModel
    {
        EnterCombatWithoutExitingEvent<T>(extra, shouldResumeAfterCombat: true);
        return Task.CompletedTask;
    }

    /// <summary>从 <paramref name="keys"/> 里随机抽几个，顺序也打乱。</summary>
    protected string[] Draw(int count, params string[] keys)
    {
        for (int i = keys.Length - 1; i > 0; i--)
        {
            int swap = Rng.NextInt(i + 1);
            (keys[i], keys[swap]) = (keys[swap], keys[i]);
        }

        return keys.Take(count).ToArray();
    }
}

/// <summary>“要么打一场，要么走开”的事件。奖励写在选项说明里，打完随战利品一起给。</summary>
public abstract class FightEvent<TEncounter> : SunsetEvent where TEncounter : EncounterModel
{
    public override bool IsShared => true;

    protected abstract string FightKey { get; }

    protected virtual Reward[] Spoils() => [];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Pick(FightKey, () => Fight<TEncounter>(Spoils()), stay: true),
        Pick("LEAVE")
    ];

    public override Task Resume(AbstractRoom exitedRoom)
    {
        End("FOUGHT");
        return Task.CompletedTask;
    }
}
