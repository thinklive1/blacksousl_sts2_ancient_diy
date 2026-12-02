using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackSouls.Scripts;

/// <summary>Implements the Unicorn Royal Crest relic.</summary>
[RegisterRelic(typeof(EventRelicPool))]
public class UnicornRoyalCrestRelic : ModRelicTemplate
{
    internal const ValueProp CounterattackProps = ValueProp.Unpowered;
    private const int DexterityAmount = 2;
    private const string RelicIconPath = "res://bs_ancient/assets/images/relics/UnicornRoyalCrestRelic.png";

    private Dictionary<(Creature Target, Creature Dealer), decimal> _incomingAttacks = [];
    private bool _isCounterattacking;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _incomingAttacks = new(_incomingAttacks);
    }

    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [
        RelicHoverTipHelpers.Details(this),
        HoverTipFactory.FromPower<DexterityPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<DexterityPower>(DexterityAmount)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: RelicIconPath,
        IconOutlinePath: RelicIconPath,
        BigIconPath: RelicIconPath
    );

    public override async Task BeforeCombatStart()
    {
        _incomingAttacks.Clear();
        _isCounterattacking = false;
        Flash();
        await PowerCmd.Apply<DexterityPower>(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            DynamicVars["DexterityPower"].BaseValue,
            Owner.Creature,
            null,
            false);
    }

    public override Task BeforeDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (!_isCounterattacking && IsProtectedTarget(target) && IsEnemyAttack(dealer, props))
        {
            _incomingAttacks[(target, dealer!)] = amount;
        }

        return Task.CompletedTask;
    }

    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        // Newer damage hooks report the receiver as the target, even on redirects.
#if BS_BETA_1140
        target = result.OriginalTarget ?? target;
#endif
        return WasAbsorbedByOsty(Owner, target, result)
            ? Counterattack(choiceContext, target, result, props, dealer)
            : Task.CompletedTask;
    }

    public override Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (result.WasFullyBlocked)
        {
            return Counterattack(choiceContext, target, result, props, dealer);
        }

        // The player's zero-damage result can precede Osty's redirected result.
        if (result.UnblockedDamage > 0 && !_isCounterattacking && IsEnemyAttack(dealer, props))
        {
            _incomingAttacks.Remove((target, dealer!));
        }

        return Task.CompletedTask;
    }

    private async Task Counterattack(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer)
    {
        if (_isCounterattacking || !IsProtectedTarget(target) || !IsEnemyAttack(dealer, props))
        {
            return;
        }

        decimal counterDamage = _incomingAttacks.Remove((target, dealer!), out decimal incomingDamage)
            ? incomingDamage
            : result.TotalDamage;
        if (counterDamage <= 0m || dealer!.IsDead)
        {
            return;
        }

        Flash();
        _isCounterattacking = true;
        try
        {
            await GameApiCompat.Damage(
                choiceContext,
                dealer,
                counterDamage,
                // Reflected damage is not a new card or monster attack.
                CounterattackProps,
                Owner.Creature,
                null);
        }
        finally
        {
            _isCounterattacking = false;
        }
    }

    public override Task AfterCombatEnd(CombatRoom _)
    {
        _incomingAttacks.Clear();
        _isCounterattacking = false;
        return Task.CompletedTask;
    }

    internal static bool WasAbsorbedByOsty(Player owner, Creature target,
        DamageResult result) =>
        target == owner.Creature
        && result.Receiver.Monster is Osty
        && result.Receiver.PetOwner == owner
        && result.UnblockedDamage > 0
        && result.OverkillDamage == 0;

    private bool IsProtectedTarget(Creature target)
    {
        return target == Owner.Creature || target == Owner.Osty;
    }

    private bool IsEnemyAttack(Creature? dealer, ValueProp props)
    {
        return dealer is { IsDead: false }
            && dealer.Side != Owner.Creature.Side
            && props.IsPoweredAttack();
    }
}
