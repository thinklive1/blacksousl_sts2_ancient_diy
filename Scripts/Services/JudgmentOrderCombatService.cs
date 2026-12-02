using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using BlackSouls.Scripts;

namespace BlackSouls.Scripts.Services;

/// <summary>Queues Attack cards deferred by the Queen's Judgment Order.</summary>
internal static class JudgmentOrderCombatService
{
    private static readonly Dictionary<Player, Queue<PendingAttack>> DelayedAttacks = [];
    private static readonly AsyncLocal<HashSet<CardModel>?> ImmediatePlays = new();

    internal static bool ShouldDefer(CardModel card)
    {
        return card.Type == CardType.Attack
            && card.Owner?.GetRelic<QueenOfHeartsJudgmentOrderRelic>() != null
            && card.Owner.Creature.CombatState != null
            && !CombatManager.Instance.IsOverOrEnding
            && !IsImmediatePlay(card);
    }

    internal static async Task DeferAttack(
        CardModel card,
        PlayerChoiceContext choiceContext,
        Creature? target,
        bool isAutoPlay,
        bool skipCardPileVisuals)
    {
        Player owner = card.Owner;
        choiceContext.PushModel(card);
        try
        {
            await CombatManager.Instance.WaitForUnpause();
            if (CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            // Manual plays have already paid their resources. Automatic plays have already
            // entered the play pile through CardCmd.AutoPlay. In both cases, keep the card in
            // discard until its delayed play.
            if (!isAutoPlay)
            {
                await CardPileCmd.AddDuringManualCardPlay(card);
            }
            else if (card.Pile?.Type != PileType.Play)
            {
                await CardPileCmd.Add(card, PileType.Play, skipVisuals: skipCardPileVisuals);
            }

            if (card.Pile?.Type == PileType.Play)
            {
                await CardPileCmd.Add(card, PileType.Discard, CardPilePosition.Bottom, null, skipCardPileVisuals);
            }

            if (card.Pile?.Type != PileType.Discard)
            {
                return;
            }

            lock (DelayedAttacks)
            {
                if (!DelayedAttacks.TryGetValue(owner, out Queue<PendingAttack>? attacks))
                {
                    attacks = new Queue<PendingAttack>();
                    DelayedAttacks[owner] = attacks;
                }

                attacks.Enqueue(new PendingAttack(card, target,
                    card.EnergyCost.CostsX ? card.EnergyCost.CapturedXValue : 0, card.LastStarsSpent));
            }

            owner.GetRelic<QueenOfHeartsJudgmentOrderRelic>()?.Flash();
            if (card.EnergyCost.AfterCardPlayedCleanup())
            {
                card.InvokeEnergyCostChanged();
            }

            await GameApiCompat.CheckForEmptyHand(choiceContext, owner);
        }
        finally
        {
            choiceContext.PopModel(card);
        }
    }

    internal static async Task ResolveDelayedAttacks(PlayerChoiceContext choiceContext, Player player)
    {
        // Keep the queue available while resolving, so attacks triggered by
        // another delayed attack are appended and still play this turn.
        while (!player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
        {
            PendingAttack? pending;
            bool queuedAgain;
            lock (DelayedAttacks)
            {
                if (!DelayedAttacks.TryGetValue(player, out Queue<PendingAttack>? attacks)
                    || !attacks.TryDequeue(out pending))
                {
                    DelayedAttacks.Remove(player);
                    return;
                }
                queuedAgain = attacks.Any(next => ReferenceEquals(next.Card, pending.Card));
            }

            CardModel card = pending.Card;
            if (card.Owner != player
                || card.Pile == null
                || card.Owner.Creature.CombatState == null
                || !card.Owner.Creature.CombatState.ContainsCard(card))
            {
                continue;
            }

            Creature? target = pending.Target is { IsAlive: true } ? pending.Target : null;
            if (NeedsResolutionDupe(card.Pile.Type, queuedAgain))
            {
                // The paid play is still owed, but no longer owns the physical card.
                card = card.CreateDupe(player);
            }
            if (card.EnergyCost.CostsX) card.EnergyCost.CapturedXValue = pending.EnergyX;
            if (card.HasStarCostX) card.LastStarsSpent = pending.Stars;
            using (AllowImmediatePlay(card))
            {
                await CardCmd.AutoPlay(
                    choiceContext,
                    card,
                    target,
                    skipXCapture: true);
            }
        }

        Reset(player);
    }

    internal static IDisposable AllowImmediatePlay(CardModel card)
    {
        HashSet<CardModel> plays = ImmediatePlays.Value ??= [];
        bool added = plays.Add(card);
        return new ImmediatePlayScope(plays, card, added);
    }

    internal static void Reset(Player player)
    {
        lock (DelayedAttacks)
        {
            DelayedAttacks.Remove(player);
        }
    }

    internal static bool NeedsResolutionDupe(PileType pile, bool queuedAgain) =>
        pile != PileType.Discard || queuedAgain;

    private sealed record PendingAttack(CardModel Card, Creature? Target, int EnergyX, int Stars);

    internal static bool IsImmediatePlay(CardModel card)
    {
        return ImmediatePlays.Value?.Contains(card) == true;
    }

    private sealed class ImmediatePlayScope : IDisposable
    {
        private readonly HashSet<CardModel> _plays;
        private readonly CardModel _card;
        private readonly bool _added;
        private bool _disposed;

        internal ImmediatePlayScope(HashSet<CardModel> plays, CardModel card, bool added)
        {
            _plays = plays;
            _card = card;
            _added = added;
        }

        public void Dispose()
        {
            if (_disposed || !_added)
            {
                return;
            }

            _disposed = true;
            _plays.Remove(_card);
            if (_plays.Count == 0)
            {
                ImmediatePlays.Value = null;
            }
        }
    }
}
