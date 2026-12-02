using BlackSouls.Scripts;
using BlackSouls.Scripts.Compatibility;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace BsAncient.Tests;

public sealed class EventCombat114Tests
{
    [Theory]
    [InlineData(1, 300, typeof(BalatroTrainingDummyEncounter))]
    [InlineData(2, 600, typeof(BalatroTrainingDummyMediumEncounter))]
    [InlineData(3, 900, typeof(BalatroTrainingDummyHardEncounter))]
    public void EachChoiceSuppliesACanonicalPrototypeWithIndependentMutableState(int tier, int target, Type type)
    {
        var content = (Dictionary<ModelId, AbstractModel>)AccessTools.Field(typeof(ModelDb), "_contentById").GetValue(null)!;
        ModelId id = ModelDb.GetId(type);
        bool existed = content.TryGetValue(id, out var previous);
        var prototype = (BalatroTrainingDummyEncounter)Activator.CreateInstance(type)!;
        content[id] = prototype;
        try
        {
            var encounter = BalatroTrainingDummyEvent.GetChallengeEncounter(tier, target);
            Assert.Same(prototype, encounter);
            Assert.False(encounter.IsMutable);
            Assert.Equal(target, encounter.ScoreTarget);
            Assert.Equal(tier, encounter.RewardTier);
            var combat = (BalatroTrainingDummyEncounter)encounter.ToMutable();
            Assert.True(combat.IsMutable);
            Assert.Equal(target, combat.ScoreTarget);
            Assert.Equal(tier, combat.RewardTier);
            combat.RanOutOfTime = true;
            combat.PokerDeckInitialized = true;
            Assert.False(encounter.RanOutOfTime);
            Assert.False(encounter.PokerDeckInitialized);
            var restored = (BalatroTrainingDummyEncounter)encounter.ToMutable();
            restored.LoadCustomState(combat.SaveCustomState());
            Assert.Equal(target, restored.ScoreTarget);
            Assert.Equal(tier, restored.RewardTier);
            Assert.True(restored.PokerDeckInitialized);
        }
        finally
        {
            if (existed) content[id] = previous!;
            else content.Remove(id);
        }
    }

    [Fact]
    public void EventBridgeDoesNotPrecloneOn114()
    {
        var canonical = new BalatroTrainingDummyEncounter();
        Assert.Same(canonical, GameApiCompat.PrepareEventEncounter(canonical));
    }
}
