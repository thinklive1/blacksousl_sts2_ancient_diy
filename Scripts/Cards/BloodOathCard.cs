using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Sts2Diy.Scripts.Cards;

/// <summary>Transforms one combat hand card into a random Curse in exchange for Energy.</summary>
[RegisterCard(typeof(NecrobinderCardPool))]
public sealed class BloodOathCard : ModCardTemplate
{
    public override CardAssetProfile AssetProfile => new(
        PortraitPath: "res://sts2diy/assets/images/cards/BloodOathCard.jpg");

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    public BloodOathCard() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        CardModel? selected = (await CardSelectCmd.FromHand(context, Owner,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
            card => card != this && card.IsTransformable, this)).FirstOrDefault();
        if (selected == null || selected.Owner != Owner || selected.Pile?.Type != PileType.Hand
            || !selected.IsTransformable || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;

        var curses = ModelDb.CardPool<CurseCardPool>()
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(card => card.Type == CardType.Curse && card.CanBeGeneratedInCombat)
            .ToArray();
        if (curses.Length == 0) return;

        // Use combat scope and synchronized RNG; the permanent deck card is never transformed.
        var canonical = Owner.RunState.Rng.CombatCardGeneration.NextItem(curses);
        if (canonical == null) return;
        CardModel curse = CombatState!.CreateCard(canonical, Owner);
        var result = await CardCmd.Transform(selected, curse);
        if (result is { success: true } && Owner.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1m);
}
