// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Relics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System;

namespace CrimsonSolitaire.SunsetCourt.Events;

public sealed class ChainedGirl : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/chained_girl.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Help, "HELP"),
			Choice(Leave, "LEAVE")];
	}

	private Task Help()
	{
		return Fight<ChainedBloodFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class Connoisseur : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/connoisseur.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		int relics = base.Owner.Relics.Count();
		bool num = HasRelic<KandFlower>();
		EventOption both = ((num && relics >= 2) ? Choice(ShowBoth, "BOTH") : Locked("BOTH_LOCKED"));
		EventOption one = (num ? Choice(ShowOne, "ONE") : Locked("ONE_LOCKED"));
		return [
			both,
			one,
			Choice(Refuse, "REFUSE")];
	}

	private async Task ShowBoth()
	{
		await ObtainNamed<BeautyAndUgliness>();
		await GainMaxHp(6);
		End("BOTH");
	}

	private async Task ShowOne()
	{
		await GainMaxHp(4);
		End("ONE");
	}

	private Task Refuse()
	{
		End("REFUSE");
		return Task.CompletedTask;
	}
}

public sealed class DollChase : SunsetEvent
{
	private int _hits;

	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/doll_chase.png";

	public override bool IsAllowed(IRunState runState)
	{
		return runState.Players.Any((Player player) => player.Relics.Any((RelicModel relic) => relic is BrokenDoll));
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return Chase();
	}

	private IReadOnlyList<EventOption> Chase()
	{
		return [
			HpChoice(4, Guard, "GUARD", "GUARD_LOCKED"),
			Choice(Flee, "FLEE")];
	}

	private async Task Guard()
	{
		await LoseHp(4);
		_hits++;
		if (_hits >= 3)
		{
			await GainGold(50);
			await GainMaxHp(4);
			End("SCISSORS");
		}
		else
		{
			SetEventState(PageDescription("HIT"), Chase());
		}
	}

	private Task Flee()
	{
		End("FLEE");
		return Task.CompletedTask;
	}
}

public sealed class DoorArgument : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/door_argument.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Enter, "ENTER"),
			Choice(Leave, "LEAVE")];
	}

	private async Task Enter()
	{
		await ObtainNamed<Epiphany>();
		End("ENTER");
	}

	private async Task Leave()
	{
		await Heal(6);
		End("LEAVE");
	}
}

public sealed class DuckBanquet : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/duck.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Grab, "GRAB"),
			Choice(Leave, "LEAVE")];
	}

	private Task Grab()
	{
		return Fight<DuckBanquetFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class DuckPremiere : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/duck.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Chase, "CHASE"),
			Choice(Leave, "LEAVE")];
	}

	private Task Chase()
	{
		return Fight<DuckShowFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public static class EventRoster
{
	public static readonly Type[] ActOne = new Type[17]
	{
		typeof(PuppetHeart),
		typeof(IncenseChapel),
		typeof(TinDetective),
		typeof(MaskedBall),
		typeof(ThornCrown),
		typeof(Release),
		typeof(QuietCorner),
		typeof(TerraceStories),
		typeof(AdvanceParty),
		typeof(GaulVeteran),
		typeof(BobFarm),
		typeof(CoffinPlea),
		typeof(SafeCorner),
		typeof(CoinStage),
		typeof(HiredAdventurer),
		typeof(SleepingStatues),
		typeof(DuckPremiere)
	};

	public static readonly Type[] ActTwo = new Type[25]
	{
		typeof(PuppetHeart),
		typeof(IncenseChapel),
		typeof(TinDetective),
		typeof(MaskedBall),
		typeof(ThornCrown),
		typeof(Release),
		typeof(DollChase),
		typeof(DontDisturbThem),
		typeof(HiddenSlate),
		typeof(HiddenBedroom),
		typeof(DurinCellar),
		typeof(ZalakCellar),
		typeof(StoryBoxes),
		typeof(TwoEmperors),
		typeof(StoneSword),
		typeof(HiredAdventurer),
		typeof(RedShoes),
		typeof(WanderingMusician),
		typeof(TableYouth),
		typeof(TroupePast),
		typeof(ChainedGirl),
		typeof(DuckBanquet),
		typeof(MockPuppet),
		typeof(Scapegoat),
		typeof(StallVendor)
	};

	public static readonly Type[] ActThree = new Type[23]
	{
		typeof(PuppetHeart),
		typeof(IncenseChapel),
		typeof(TinDetective),
		typeof(MaskedBall),
		typeof(ThornCrown),
		typeof(RevengePlay),
		typeof(StoneSword),
		typeof(TwoEmperors),
		typeof(FateBox),
		typeof(HistoryGift),
		typeof(RedShoes),
		typeof(WanderingMusician),
		typeof(TableYouth),
		typeof(TroupePast),
		typeof(ShadowKnights),
		typeof(MadArtists),
		typeof(MockPuppet),
		typeof(UrsusWarehouse),
		typeof(Connoisseur),
		typeof(LeithanianInvite),
		typeof(DoorArgument),
		typeof(DollChase),
		typeof(WindowLetter)
	};

	public static IEnumerable<EventModel> Models(IEnumerable<Type> types)
	{
		return types.Select((Type type) => ModelDb.GetById<EventModel>(ModelDb.GetId(type)));
	}
}

public sealed class HiredAdventurer : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/castle_gate.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			GoldChoice(20, Tip, "TIP", "TIP_LOCKED"),
			GoldChoice(50, PayWell, "PAY", "PAY_LOCKED"),
			Choice(Sincere, "SINCERE")];
	}

	private async Task Tip()
	{
		await SpendGold(20);
		await OfferCards(3, CardRarityOddsType.RegularEncounter);
		End("TIP");
	}

	private async Task PayWell()
	{
		await SpendGold(50);
		await OfferCards(3, CardRarityOddsType.Uniform);
		End("PAY");
	}

	private Task Sincere()
	{
		End("SINCERE");
		return Task.CompletedTask;
	}
}

public sealed class LeithanianInvite : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/invitation.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			(base.Owner.Creature.MaxHp > 4) ? Choice(Attend, "ATTEND") : Locked("ATTEND_LOCKED"),
			Choice(Skip, "SKIP")];
	}

	private async Task Attend()
	{
		await LoseMaxHp(4);
		await GainGold(50);
		End("ATTEND");
	}

	private async Task Skip()
	{
		await Heal(8);
		End("SKIP");
	}
}

public sealed class MadArtists : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/incense_chapel.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Open, "OPEN"),
			Choice(Leave, "LEAVE")];
	}

	private Task Open()
	{
		return Fight<ArtistBrawlFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class MockPuppet : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/duck.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Teach, "TEACH"),
			Choice(Leave, "LEAVE")];
	}

	private Task Teach()
	{
		return Fight<RatPunchFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class RedShoes : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/red_shoes.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			GoldChoice(30, Dance, "DANCE", "DANCE_LOCKED"),
			Choice(Leave, "LEAVE")];
	}

	private async Task Dance()
	{
		await SpendGold(30);
		await ObtainRelic();
		End("DANCE");
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class Scapegoat : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/scapegoat.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			HasRelic<FriendshipProof>() ? Choice(Familiar, "FAMILIAR") : Locked("FAMILIAR_LOCKED"),
			HpChoice(8, Guide, "GUIDE", "GUIDE_LOCKED"),
			Choice(Wary, "WARY")];
	}

	private async Task Familiar()
	{
		await GainGold(80);
		End("FAMILIAR");
	}

	private async Task Guide()
	{
		await LoseHp(8);
		await GainMaxHp(6);
		End("GUIDE");
	}

	private async Task Wary()
	{
		await Heal(12);
		End("WARY");
	}
}

public sealed class ShadowKnights : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/incense_chapel.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Accept, "ACCEPT"),
			Choice(Leave, "LEAVE")];
	}

	private Task Accept()
	{
		return Fight<KnightDuelFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class SleepingStatues : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/statues.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Wake, "WAKE"),
			Choice(Leave, "LEAVE")];
	}

	private Task Wake()
	{
		return Fight<StatueWakeFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class StallVendor : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/castle_gate.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		EventOption show = (HasRelic<KandFlower>() ? Choice(ShowOff, "SHOW") : Locked("SHOW_LOCKED"));
		return [
			show,
			GoldChoice(60, Buy, "BUY", "BUY_LOCKED"),
			Choice(Leave, "LEAVE")];
	}

	private async Task ShowOff()
	{
		await GainGold(80);
		End("SHOW");
	}

	private async Task Buy()
	{
		await SpendGold(60);
		await ObtainRelic();
		End("BUY");
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public abstract class SunsetEvent : ModEventTemplate
{
	public override bool IsShared => true;

	protected abstract string PortraitPath { get; }

	public override EventAssetProfile AssetProfile => new EventAssetProfile(null, PortraitPath);

	public override IEnumerable<string> GetAssetPaths(IRunState runState)
	{
		string missing = "res://images/events/" + base.Id.Entry.ToLowerInvariant() + ".png";
		return (from path in base.GetAssetPaths(runState)
			where !string.Equals(path, missing, StringComparison.Ordinal)
			select path).Append(PortraitPath).Distinct<string>(StringComparer.Ordinal);
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return Array.Empty<EventOption>();
	}

	protected EventOption Choice(Func<Task> onChosen, string optionKey, string pageKey = "INITIAL")
	{
		return new EventOption(this, onChosen, $"{base.Id.Entry}.pages.{pageKey}.options.{optionKey}");
	}

	protected EventOption Locked(string optionKey, string pageKey = "INITIAL")
	{
		return new EventOption(this, null, $"{base.Id.Entry}.pages.{pageKey}.options.{optionKey}");
	}

	protected EventOption HpChoice(int hpLoss, Func<Task> onChosen, string optionKey, string lockedKey)
	{
		if (base.Owner.Creature.CurrentHp <= hpLoss)
		{
			return Locked(lockedKey);
		}
		return Choice(onChosen, optionKey).ThatDoesDamage(hpLoss);
	}

	protected void End(string pageKey)
	{
		SetEventFinished(PageDescription(pageKey));
	}

	protected Task Heal(int amount)
	{
		return CreatureCmd.Heal(base.Owner.Creature, amount);
	}

	protected Task LoseHp(int amount)
	{
		return CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), base.Owner.Creature, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
	}

	protected Task GainGold(int amount)
	{
		return PlayerCmd.GainGold(amount, base.Owner);
	}

	protected Task SpendGold(int amount)
	{
		return PlayerCmd.LoseGold(amount, base.Owner, GoldLossType.Spent);
	}

	protected Task GainMaxHp(int amount)
	{
		return CreatureCmd.GainMaxHp(base.Owner.Creature, amount);
	}

	protected Task LoseMaxHp(int amount)
	{
		return CreatureCmd.LoseMaxHp((PlayerChoiceContext)new ThrowingPlayerChoiceContext(), base.Owner.Creature, (decimal)amount, null);
	}

	protected EventOption GoldChoice(int cost, Func<Task> onChosen, string optionKey, string lockedKey)
	{
		if (base.Owner.Gold < cost)
		{
			return Locked(lockedKey);
		}
		return Choice(onChosen, optionKey);
	}

	protected async Task UpgradeOne()
	{
		List<CardModel> cards = (await CardSelectCmd.FromDeckForUpgrade(base.Owner, new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1))).ToList();
		if (cards.Count > 0)
		{
			CardCmd.Upgrade(cards, CardPreviewStyle.EventLayout);
		}
	}

	protected Task ObtainRelic()
	{
		return RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(base.Owner, Rng).ToMutable(), base.Owner);
	}

	protected Task ObtainNamed<TRelic>() where TRelic : RelicModel
	{
		return RelicCmd.Obtain(ModelDb.Relic<TRelic>().ToMutable(), base.Owner);
	}

	protected bool HasRelic<TRelic>() where TRelic : RelicModel
	{
		return base.Owner.Relics.Any((RelicModel relic) => relic is TRelic);
	}

	protected Task OfferCards(int count, CardRarityOddsType odds)
	{
		CardCreationOptions options = new CardCreationOptions([base.Owner.Character.CardPool], CardCreationSource.Other, odds);
		int num = 1;
		List<Reward> list = new List<Reward>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<Reward> span = CollectionsMarshal.AsSpan(list);
		int index = 0;
		span[index] = new CardReward(options, count, base.Owner, (PlayerChoiceSynchronizer)null);
		List<Reward> rewards = list;
		return RewardsCmd.OfferCustom(base.Owner, rewards);
	}

	protected Task Fight<TEncounter>() where TEncounter : EncounterModel
	{
		EnterCombatWithoutExitingEvent<TEncounter>(Array.Empty<Reward>(), shouldResumeAfterCombat: true);
		return Task.CompletedTask;
	}
}

public sealed class TableYouth : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/table_youth.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			(base.Owner.Gold > 0) ? Choice(Trade, "TRADE") : Locked("TRADE_LOCKED"),
			Choice(Leave, "LEAVE")];
	}

	private async Task Trade()
	{
		await SpendGold(base.Owner.Gold);
		await ObtainRelic();
		End("TRADE");
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class TroupePast : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/troupe_past.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			GoldChoice(40, Pay, "PAY", "PAY_LOCKED"),
			Choice(Leave, "LEAVE")];
	}

	private async Task Pay()
	{
		await SpendGold(40);
		string[] keys = new string[4] { "BLADE", "FLOWER", "SHADOW", "ADULT" };
		for (int i = keys.Length - 1; i > 0; i--)
		{
			int swap = base.Rng.NextInt(i + 1);
			ref string reference = ref keys[i];
			ref string reference2 = ref keys[swap];
			string text = keys[swap];
			string text2 = keys[i];
			reference = text;
			reference2 = text2;
		}
		List<EventOption> options = new List<EventOption>();
		foreach (string key in keys.Take(3))
		{
			List<EventOption> list = options;
			list.Add(key switch
			{
				"BLADE" => Choice(Blade, "BLADE", "ASK"), 
				"FLOWER" => Choice(Flower, "FLOWER", "ASK"), 
				"SHADOW" => Choice(Shadow, "SHADOW", "ASK"), 
				_ => Choice(Adult, "ADULT", "ASK"), 
			});
		}
		SetEventState(PageDescription("ASK"), options);
	}

	private async Task Blade()
	{
		await UpgradeOne();
		End("BLADE");
	}

	private async Task Flower()
	{
		await GainMaxHp(4);
		End("FLOWER");
	}

	private async Task Shadow()
	{
		await OfferCards(3, CardRarityOddsType.RegularEncounter);
		End("SHADOW");
	}

	private async Task Adult()
	{
		await GainGold(30);
		End("ADULT");
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class UrsusWarehouse : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/ursus_photo.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			Choice(Rummage, "RUMMAGE"),
			Choice(Leave, "LEAVE")];
	}

	private Task Rummage()
	{
		return Fight<UrsusMemoryFight>();
	}

	public override Task Resume(AbstractRoom exitedRoom)
	{
		End("FOUGHT");
		return Task.CompletedTask;
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class WanderingMusician : SunsetEvent
{
	private int _attempt;

	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/musician.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [
			GoldChoice(30, Compose, "PLAY", "PLAY_LOCKED"),
			Choice(Leave, "LEAVE")];
	}

	private async Task Compose()
	{
		await SpendGold(30);
		int success = _attempt switch
		{
			0 => 20, 
			1 => 40, 
			2 => 60, 
			3 => 80, 
			_ => 100, 
		};
		if (base.Rng.NextInt(100) < success)
		{
			await ObtainRelic();
			End("SONG");
			return;
		}
		int compensate = _attempt switch
		{
			0 => 20, 
			1 => 40, 
			2 => 60, 
			_ => 80, 
		};
		_attempt++;
		if (_attempt >= 4 || base.Rng.NextInt(100) < compensate)
		{
			SetEventState(PageDescription("GIFT"), [Choice(TakeGift, "TAKE", "GIFT")]);
			return;
		}
		SetEventState(PageDescription("AGAIN"), [
			GoldChoice(30, Compose, "PLAY", "PLAY_LOCKED"),
			Choice(Leave, "LEAVE", "AGAIN")]);
	}

	private async Task TakeGift()
	{
		await ObtainRelic();
		End("GIFT");
	}

	private Task Leave()
	{
		End("LEAVE");
		return Task.CompletedTask;
	}
}

public sealed class WindowLetter : SunsetEvent
{
	protected override string PortraitPath => "res://CrimsonSolitaire/images/events/window_letter.png";

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return [Choice(Ask, "ASK")];
	}

	private async Task Ask()
	{
		await RelicCmd.Obtain(ModelDb.Relic<BlankWill>().ToMutable(), base.Owner);
		End("ASK");
	}
}
