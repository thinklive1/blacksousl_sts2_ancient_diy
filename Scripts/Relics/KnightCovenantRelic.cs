using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackSouls.Scripts;

/// <summary>Shuffles four free cards, one per suit, into the draw pile at combat start.</summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class KnightCovenantRelic : ModRelicTemplate
{
    private const string RelicIconPath =
        "res://bs_ancient/assets/images/relics/KnightCovenantRelic.png";

    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [
        ..HoverTipFactory.FromEnchantment<HeartSuitEnchantment>(),
        ..HoverTipFactory.FromEnchantment<DiamondSuitEnchantment>(),
        ..HoverTipFactory.FromEnchantment<ClubSuitEnchantment>(),
        ..HoverTipFactory.FromEnchantment<SpadeSuitEnchantment>()
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: RelicIconPath,
        IconOutlinePath: RelicIconPath,
        BigIconPath: RelicIconPath);

    public override bool IsAllowed(IRunState runState) => false;

    public override async Task BeforeCombatStart()
    {
        if (Owner.Creature.CombatState is not { } combatState || Owner.Creature.IsDead)
        {
            return;
        }

        CardModel[] candidates = GetCandidates(Owner.Character.CardPool);
        if (candidates.Length == 0)
        {
            candidates = GetCandidates(ModelDb.CardPool<ColorlessCardPool>());
        }

        if (candidates.Length == 0)
        {
            return;
        }

        var rng = Owner.RunState.Rng.CombatCardGeneration;
        List<CardModel> remaining = new(candidates);
        List<CardModel> generated = [];
        foreach (PlayingCardSuit suit in Enum.GetValues<PlayingCardSuit>())
        {
            if (remaining.Count == 0)
            {
                remaining.AddRange(candidates);
            }

            CardModel canonical = rng.NextItem(remaining)!;
            remaining.Remove(canonical);

            CardModel card = combatState.CreateCard(canonical, Owner);
            PlayingCardSuitEnchantment.TryEnchant(card, suit, 1);
            card.SetToFreeThisCombat();
            generated.Add(card);
        }

        Flash();
        var results = await CardPileCmd.AddGeneratedCardsToCombat(
            generated, PileType.Draw, Owner, CardPilePosition.Random);

        // Refresh the draw counter before the opening hand is drawn.
        CardPile drawPile = PileType.Draw.GetPile(Owner);
        drawPile.InvokeContentsChanged();
        foreach (var result in results)
        {
            if (result.success)
            {
                drawPile.InvokeCardAddFinished();
            }
        }
    }

    private CardModel[] GetCandidates(CardPoolModel pool)
    {
        return pool.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(card => !card.EnergyCost.CostsX
                && !card.HasStarCostX
                && !card.Keywords.Contains(CardKeyword.Unplayable)
                && PlayingCardSuitEnchantment.CanEnchantWithAnySuit(card))
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal)
            .ToArray();
    }
}
