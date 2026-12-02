using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Sts2Diy.Scripts;

/// <summary>Scales vanilla Doom without feeding the self-application back into the rework.</summary>
internal static class DoomRework
{
    private static readonly ConditionalWeakTable<PowerModel, DelayedDoomAmounts> DelayedAmounts = new();

    internal static decimal Scale(decimal original) => Math.Floor(Math.Max(0m, original) * 1.5m);
    internal static decimal Backlash(decimal original) => Math.Floor(Math.Max(0m, original) / 3m);

    internal static decimal BacklashForCard(decimal original, CardModel? cardSource) => Backlash(cardSource switch
    {
        NegativePulse or Scourge or Deathbringer or EndOfDays or NoEscape or Countdown or Oblivion =>
            GetBaseDoom(cardSource),
        _ => original
    });

    private static decimal GetBaseDoom(CardModel card) => card switch
    {
        NoEscape => card.CanonicalInstance.DynamicVars.CalculationBase.BaseValue,
        Countdown => card.CanonicalInstance.DynamicVars[nameof(CountdownPower)].BaseValue,
        _ => card.CanonicalInstance.DynamicVars.Doom.BaseValue
    };

    public static async Task<T?> ApplyDelayedPower<T>(PlayerChoiceContext context, Creature target,
        decimal amount, Creature? applier, CardModel? cardSource, bool silent = false) where T : PowerModel
    {
        int before = target.Powers.OfType<T>().FirstOrDefault(power =>
            power is CountdownPower || power.Applier == applier)?.Amount ?? 0;
        T? result = await PowerCmd.Apply<T>(context, target, amount, applier, cardSource, silent);
        if (result != null && result.Amount > before && target.Powers.Contains(result)
            && cardSource is Countdown or Oblivion)
        {
            DelayedAmounts.GetOrCreateValue(result).Record(before, result.Amount, amount - GetBaseDoom(cardSource));
        }
        return result;
    }

    public static async Task<DoomPower?> ApplyDelayedDoom(PlayerChoiceContext context, Creature target,
        decimal amount, Creature? applier, CardModel? cardSource, bool silent, PowerModel power)
    {
        DoomPower? result = await PowerCmd.Apply<DoomPower>(context, target, Scale(amount), applier, cardSource, silent);
        decimal baseAmount = DelayedAmounts.TryGetValue(power, out var amounts) ? amounts.WithoutUpgrade(amount) : amount;
        await ApplyBacklash(context, applier, baseAmount, null, silent);
        return result;
    }

    internal sealed class DelayedDoomAmounts
    {
        // Oblivion snapshots its stack amount before playing a card, so retain the earlier values.
        private readonly Dictionary<decimal, decimal> _upgradeByAmount = new();
        private decimal _latestUpgrade;

        internal void Record(int before, int after, decimal upgrade)
        {
            _upgradeByAmount.TryAdd(before, _latestUpgrade);
            _latestUpgrade = Math.Min(after, _latestUpgrade + Math.Clamp(upgrade, 0m, after - before));
            _upgradeByAmount[after] = _latestUpgrade;
        }

        internal decimal WithoutUpgrade(decimal amount) =>
            Math.Max(0m, amount - _upgradeByAmount.GetValueOrDefault(amount, _latestUpgrade));
    }

    internal static bool DefersBacklash(CardModel? card) => card is Deathbringer or EndOfDays;

    public static async Task<DoomPower?> ApplySingle(PlayerChoiceContext context, Creature target,
        decimal amount, Creature? applier, CardModel? cardSource, bool silent = false)
    {
        DoomPower? result = await PowerCmd.Apply<DoomPower>(context, target, Scale(amount), applier, cardSource, silent);
        if (!DefersBacklash(cardSource))
        {
            await ApplyBacklash(context, applier, amount, cardSource, silent);
        }
        return result;
    }

    public static async Task<IReadOnlyList<DoomPower>> ApplyMultiple(PlayerChoiceContext context,
        IEnumerable<Creature> targets, decimal amount, Creature? applier, CardModel? cardSource, bool silent = false)
    {
        IReadOnlyList<DoomPower> result = await PowerCmd.Apply<DoomPower>(context, targets, Scale(amount), applier, cardSource, silent);
        if (!DefersBacklash(cardSource))
        {
            await ApplyBacklash(context, applier, amount, cardSource, silent);
        }
        return result;
    }

    internal static Task ApplyBacklash(PlayerChoiceContext context, Creature? applier, decimal original,
        CardModel? cardSource, bool silent = false)
    {
        decimal amount = BacklashForCard(original, cardSource);
        return amount > 0m && applier is { IsAlive: true, Player: not null }
            ? PowerCmd.Apply<DoomPower>(context, applier, amount, applier, cardSource, silent)
            : Task.CompletedTask;
    }
}
