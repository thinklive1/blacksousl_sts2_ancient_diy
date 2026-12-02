using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackSouls.Scripts;

/// <summary>Implements the Beauty And The Beast relic.</summary>
[RegisterRelic(typeof(EventRelicPool))]
public sealed class BeautyAndTheBeastRelic : ModRelicTemplate
{
    private const int GoldCost = 20;
    private const int StrengthAmount = 3;
    private const string RelicIconPath = "res://bs_ancient/assets/images/relics/BeautyAndTheBeastRelic.png";

    public override RelicRarity Rarity => RelicRarity.Event;

    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new GoldVar(GoldCost),
        new PowerVar<StrengthPower>(StrengthAmount)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [
        HoverTipFactory.FromPower<StrengthPower>()
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: RelicIconPath,
        IconOutlinePath: RelicIconPath,
        BigIconPath: RelicIconPath
    );

    public override bool IsAllowed(IRunState runState)
    {
        return false;
    }

    public override async Task BeforeCombatStart()
    {
        Flash();
        if (Owner.Gold >= GoldCost)
        {
            await PlayerCmd.LoseGold(GoldCost, Owner, GoldLossType.Spent);
            await PowerCmd.Apply<StrengthPower>(
                new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(),
                Owner.Creature,
                DynamicVars["StrengthPower"].BaseValue,
                Owner.Creature,
                null,
                false);
            return;
        }

        await PowerCmd.Apply<StrengthPower>(
            new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(),
            Owner.Creature,
            -DynamicVars["StrengthPower"].BaseValue,
            Owner.Creature,
            null,
            false);
    }
}
