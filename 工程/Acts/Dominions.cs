using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace CrimsonSolitaire.Acts;

// 恐惧模式：首领的支配会影响整幕的每一场战斗，直到打到首领为止。
// 类名去掉 Dominion 后就是 ascension.json 里的文本键。
public abstract class SolitaireDominion : DominionModel
{
    protected static Task OnPlayers<T>(AbstractRoom room, int amount) where T : PowerModel =>
        room is CombatRoom combat
            ? PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), combat.CombatState.Players.Select(player => player.Creature), amount, null, null)
            : Task.CompletedTask;

    protected static Task OnEnemies<T>(IEnumerable<Creature> creatures, int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), creatures, amount, null, null);

    protected static async Task Shuffle<T>(IReadOnlyList<Player> players, int count) where T : CardModel
    {
        foreach (Player player in players)
        {
            await CardPileCmd.AddToCombatAndPreview<T>(player.Creature, PileType.Draw, count, null, CardPilePosition.Random);
        }
    }

    protected static IEnumerable<IHoverTip> CardTip<T>() where T : CardModel => HoverTipFactory.FromCardWithCardHoverTips<T>();

    protected static IEnumerable<IHoverTip> PowerTip<T>(int amount) where T : PowerModel => HoverTipFactory.FromPowerWithPowerHoverTips<T>(amount);
}

public sealed class CrimsonSolitaireColossusDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<StoneStunPower>(4);

    public override Task AfterRoomEntered(AbstractRoom room) => OnPlayers<StoneStunPower>(room, 4);
}

public sealed class CrimsonSolitaireDejaVuDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => CardTip<D12>();

    protected override Task AfterPlayersEnteredCombat(IReadOnlyList<Player> players) => Shuffle<D12>(players, 1);
}

public sealed class CrimsonSolitaireJetDominion : SolitaireDominion
{
    private const int Loot = 8;

    protected override async Task AfterPlayersEnteredCombat(IReadOnlyList<Player> players)
    {
        foreach (Player player in players.Where(player => player.Gold > 0))
        {
            await PlayerCmd.LoseGold(Math.Min(Loot, player.Gold), player, GoldLossType.Stolen);
        }
    }
}

public sealed class CrimsonSolitaireSnowPairDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => CardTip<Frozen>();

    protected override Task AfterPlayersEnteredCombat(IReadOnlyList<Player> players) => Shuffle<Frozen>(players, 1);
}

public sealed class CrimsonSolitaireWanderingPuppetDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<UnblockedMelodyPower>(2);

    protected override Task AfterEnemiesEnteredCombat(IEnumerable<Creature> creatures) => OnEnemies<UnblockedMelodyPower>(creatures, 2);
}

public sealed class CrimsonSolitaireAbandonedDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<VulnerablePower>(2);

    public override Task AfterRoomEntered(AbstractRoom room) => OnPlayers<VulnerablePower>(room, 2);
}

public sealed class CrimsonSolitaireLucienDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<PhantomVeilPower>(1);

    protected override Task AfterEnemiesEnteredCombat(IEnumerable<Creature> creatures) => OnEnemies<PhantomVeilPower>(creatures, 1);
}

public sealed class CrimsonSolitaireSadLockDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<ThornsPower>(3);

    protected override Task AfterEnemiesEnteredCombat(IEnumerable<Creature> creatures) => OnEnemies<ThornsPower>(creatures, 3);
}

public sealed class CrimsonSolitaireMouthpieceDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => CardTip<Dazed>();

    protected override Task AfterPlayersEnteredCombat(IReadOnlyList<Player> players) => Shuffle<Dazed>(players, 2);
}

public sealed class CrimsonSolitairePlaywrightDominion : SolitaireDominion
{
    public override IEnumerable<IHoverTip> ExtraHoverTips => PowerTip<InkPower>(InkPower.Full);

    public override Task AfterRoomEntered(AbstractRoom room) => OnPlayers<InkPower>(room, InkPower.Full);
}
