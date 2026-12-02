using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using BlackSouls.Scripts.Services;

namespace BlackSouls.Scripts;

/// <summary>Grants an opening extra turn and delays Attacks until the end of the owner's turn.</summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class QueenOfHeartsJudgmentOrderRelic : ModRelicTemplate
{
    private const string RelicIconPath =
        "res://bs_ancient/assets/images/relics/QueenOfHeartsJudgmentOrderRelic.png";

    private bool _extraTurnPending;

    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: RelicIconPath,
        IconOutlinePath: RelicIconPath,
        BigIconPath: RelicIconPath);

    public override bool IsAllowed(IRunState runState) => false;

    public override Task BeforeCombatStart()
    {
        _extraTurnPending = true;
        JudgmentOrderCombatService.Reset(Owner);
        return Task.CompletedTask;
    }

    public override bool ShouldTakeExtraTurn(Player player)
    {
        return player == Owner && _extraTurnPending;
    }

    public override Task AfterTakingExtraTurn(Player player)
    {
        if (player != Owner)
        {
            return Task.CompletedTask;
        }

        _extraTurnPending = false;
        Flash();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnEndEarly(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        return side == CombatSide.Player && participants.Contains(Owner.Creature)
            ? JudgmentOrderCombatService.ResolveDelayedAttacks(choiceContext, Owner)
            : Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _extraTurnPending = false;
        JudgmentOrderCombatService.Reset(Owner);
        return Task.CompletedTask;
    }
}
