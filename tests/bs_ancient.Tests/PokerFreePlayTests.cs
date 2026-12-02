using System.Runtime.CompilerServices;
using BlackSouls.Scripts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace BsAncient.Tests;

public sealed class PokerFreePlayTests
{
    [Fact]
    public void PairMembersAreFreeButUnmatchedCardsAndOtherOwnersAreNot()
    {
        var state = CreateHand();
        var first = Add(state.Player, state.Hand, 7);
        var second = Add(state.Player, state.Hand, 7);
        var other = Add(state.Player, state.Hand, 5);
        Assert.True(first.Enchantment!.TryModifyEnergyCostInCombatLate(first, 3m, out decimal cost));
        Assert.Equal(0m, cost);
        Assert.True(second.Enchantment!.TryModifyStarCost(second, 2m, out cost));
        Assert.Equal(0m, cost);
        Assert.False(other.Enchantment!.TryModifyEnergyCostInCombatLate(other, 2m, out cost));
        Assert.Equal(2m, cost);
        Assert.False(first.Enchantment.TryModifyEnergyCostInCombatLate(other, 2m, out _));
        var separate = CreateHand();
        var alone = Add(separate.Player, separate.Hand, 7);
        Assert.False(PlayingCardSuitEnchantment.IsPokerFreePlayAvailable(alone));
    }

    [Fact]
    public void QueuedMemberKeepsFreePaymentButBreakingTheHandRemovesTheDiscount()
    {
        var state = CreateHand();
        var first = Add(state.Player, state.Hand, 7);
        var second = Add(state.Player, state.Hand, 7);
        Cards(state.Hand).Remove(first);
        Cards(state.Play).Add(first);
        Assert.True(PlayingCardSuitEnchantment.IsPokerFreePlayAvailable(first));
        Assert.False(PlayingCardSuitEnchantment.IsPokerFreePlayAvailable(second));
        Cards(state.Play).Remove(first);
        Cards(state.Discard).Add(first);
        Assert.False(PlayingCardSuitEnchantment.IsPokerFreePlayAvailable(first));
        Assert.False(second.Enchantment!.TryModifyEnergyCostInCombatLate(second, 2m, out decimal cost));
        Assert.Equal(2m, cost);
    }

    [Fact]
    public void XEnergyCostsAreNotChangedAndNoPersistentTriggerIsSpent()
    {
        var state = CreateHand();
        var card = Add(state.Player, state.Hand, 7);
        Add(state.Player, state.Hand, 7);
        AccessTools.Field(typeof(CardModel), "_energyCost").SetValue(card, new CardEnergyCost(card, 0, true));
        var suit = (PlayingCardSuitEnchantment)card.Enchantment!;
        suit.BlackSouls_RemainingTriggers = 3;
        Assert.False(suit.TryModifyEnergyCostInCombatLate(card, 4m, out decimal cost));
        Assert.Equal(4m, cost);
        Assert.Equal(3, suit.BlackSouls_RemainingTriggers);
    }

    private static (Player Player, CardPile Hand, CardPile Play, CardPile Discard) CreateHand()
    {
        var player = (Player)RuntimeHelpers.GetUninitializedObject(typeof(Player));
        var combat = (PlayerCombatState)RuntimeHelpers.GetUninitializedObject(typeof(PlayerCombatState));
        var hand = new CardPile(PileType.Hand);
        var play = new CardPile(PileType.Play);
        var discard = new CardPile(PileType.Discard);
        AccessTools.Property(typeof(Player), "PlayerCombatState").SetValue(player, combat);
        AccessTools.Field(typeof(Player), "_runPiles").SetValue(player, Array.Empty<CardPile>());
        AccessTools.Field(typeof(PlayerCombatState), "<Hand>k__BackingField").SetValue(combat, hand);
        AccessTools.Field(typeof(PlayerCombatState), "_piles").SetValue(combat, new[] { hand, play, discard });
        return (player, hand, play, discard);
    }

    private static CardModel Add(Player player, CardPile hand, int rank)
    {
        var card = ModelStateIsolationTests.CreateMutable<Rattle>();
        var suit = ModelStateIsolationTests.CreateMutable<HeartSuitEnchantment>();
        suit.Amount = rank;
        suit.Card = card;
        AccessTools.Field(typeof(CardModel), "_owner").SetValue(card, player);
        AccessTools.Field(typeof(CardModel), "<Enchantment>k__BackingField").SetValue(card, suit);
        Cards(hand).Add(card);
        return card;
    }

    private static List<CardModel> Cards(CardPile pile) =>
        (List<CardModel>)AccessTools.Field(typeof(CardPile), "_cards").GetValue(pile)!;
}
