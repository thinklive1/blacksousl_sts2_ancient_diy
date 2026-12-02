using System.Text.Json;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackSouls.Scripts;

/// <summary>Implements the Cinderella Favor relic.</summary>
[RegisterRelic(typeof(EventRelicPool))]
public class CinderellaFavorRelic : ModRelicTemplate
{
    private const int StrengthLoss = 3;
    private const int ExtraTurns = 2;
    private Dictionary<string, BuffExtension>? _extensions;

    public sealed class BuffExtension
    {
        public int Remaining { get; set; } = ExtraTurns;
        public int LastProtectedTurn { get; set; } = -1;
    }

    [SavedProperty]
    public string BlackSouls_BuffExtensions
    {
        get => JsonSerializer.Serialize(_extensions ?? []);
        set
        {
            AssertMutable();
            try { _extensions = string.IsNullOrEmpty(value) ? [] : JsonSerializer.Deserialize<Dictionary<string, BuffExtension>>(value) ?? []; }
            catch (JsonException) { _extensions = []; }
        }
    }

    public override Task BeforeCombatStart()
    {
        _extensions = [];
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _extensions = [];
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        // A fresh application gets a new allowance; stacking an existing effect does not refresh it.
        if (power.Owner == Owner.Creature && amount > 0 && power.Amount == amount)
            _extensions?.Remove(power.Id.ToString());
        return Task.CompletedTask;
    }

    internal bool TryExtendAtTurnEnd(string key, int turn)
    {
        _extensions ??= [];
        if (!_extensions.TryGetValue(key, out BuffExtension? extension))
            _extensions[key] = extension = new BuffExtension();
        if (extension.LastProtectedTurn == turn) return true;
        if (extension.Remaining <= 0) return false;
        extension.Remaining--;
        extension.LastProtectedTurn = turn;
        return true;
    }

    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<StrengthPower>(StrengthLoss)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [
        RelicHoverTipHelpers.Details(this),
        HoverTipFactory.FromPower<StrengthPower>()
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: "res://bs_ancient/assets/images/relics/CinderellaFavorRelic.png",
        IconOutlinePath: "res://bs_ancient/assets/images/relics/CinderellaFavorRelic.png",
        BigIconPath: "res://bs_ancient/assets/images/relics/CinderellaFavorRelic.png"
    );

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != Owner.Creature.Side)
        {
            return;
        }

        Flash();
        await ApplyStrengthLoss();
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != Owner.Creature.Side)
        {
            return;
        }

        List<PowerModel> debuffs = Owner.Creature.Powers
            .Where(power => power.TypeForCurrentAmount == PowerType.Debuff)
            .ToList();

        if (debuffs.Count == 0)
        {
            return;
        }

        Flash();
        foreach (PowerModel debuff in debuffs)
        {
            await PowerCmd.Remove(debuff);
        }
    }

    private Task ApplyStrengthLoss()
    {
        return PowerCmd.Apply<StrengthPower>(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), Owner.Creature, -StrengthLoss, Owner.Creature, null, false);
    }

    internal static bool TryPreservePositivePower(PowerModel? power, ref int amount)
    {
        if (power == null || amount >= power.Amount || !ShouldPreservePositivePower(power)) return false;
        amount = power.Amount;
        return true;
    }

    internal static bool ShouldPreservePositivePower(PowerModel? power)
    {
        if (power?.Owner?.Player is not { } player
            || player.GetRelic<CinderellaFavorRelic>() is not { } relic
            || player.PlayerCombatState == null) return false;
        CombatManager combat = CombatManager.Instance;
        return IsProtectedAtTurnEnd(power, player.Creature,
            (combat.EndingPlayerTurnPhaseOne || combat.EndingPlayerTurnPhaseTwo)
            && combat.IsPartOfPlayerTurn(player))
            && relic.TryExtendAtTurnEnd(power.Id.ToString(), player.PlayerCombatState.TurnNumber);
    }

    internal static bool IsProtectedAtTurnEnd(PowerModel power, Creature owner, bool isEndingOwnerTurn) =>
        isEndingOwnerTurn && power.Owner == owner && owner.IsAlive && power.IsVisible
        && power.Amount > 0 && power.TypeForCurrentAmount == PowerType.Buff;
}
