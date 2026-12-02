using System.Runtime.CompilerServices;
using BlackSouls.Scripts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace BsAncient.Tests;

public sealed class WormSmokeTests
{
    [Theory]
    [InlineData(0, 0, 5, false)]
    [InlineData(1, 1, 4, false)]
    [InlineData(2, 3, 3, false)]
    [InlineData(3, 5, 2, false)]
    [InlineData(4, 8, 1, false)]
    [InlineData(5, 8, 0, true)]
    public void FiveUsesFollowTheNewMaxHpCostSchedule(int used, int cost, int remaining, bool exhausted)
    {
        var relic = (WormSmokeRelic)RuntimeHelpers.GetUninitializedObject(typeof(WormSmokeRelic));
        AccessTools.Property(typeof(AbstractModel), "IsMutable").SetValue(relic, true);
        AccessTools.Field(typeof(WormSmokeRelic), "_useCount").SetValue(relic, used);
        Assert.Equal((decimal)cost, relic.CurrentMaxHpCost);
        Assert.Equal(remaining, relic.UsesRemaining);
        Assert.Equal(exhausted, relic.IsUsedUp);
    }
}
