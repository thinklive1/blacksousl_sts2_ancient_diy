using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Sts2Diy.Scripts.Cards;

/// <summary>Transforms one combat hand card into Blood Feud in exchange for Energy.</summary>
[RegisterCard(typeof(NecrobinderCardPool))]
public sealed class BloodOathCard : ModCardTemplate
{
    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://sts2diy/assets/images/cards/BloodOathCard.jpg");

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<BloodFeudCard>()];

    public BloodOathCard() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        CardModel? selected = (await CardSelectCmd.FromHand(context, Owner,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
            card => card != this && card.IsTransformable, this)).FirstOrDefault();
        if (selected == null || selected.Owner != Owner || selected.Pile?.Type != PileType.Hand
            || !selected.IsTransformable || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;

        // Transform only the combat copy, not the permanent deck card.
        CardModel curse = CombatState!.CreateCard<BloodFeudCard>(Owner);
        var result = await CardCmd.Transform(selected, curse);
        if (result is { success: true } && Owner.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1m);
}
