using System.Runtime.CompilerServices;
using BlackSouls.Scripts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BsAncient.Tests;

public sealed class CinderellaFavorTests
{
    private static CinderellaFavorRelic Relic()
    {
        var relic = (CinderellaFavorRelic)RuntimeHelpers.GetUninitializedObject(typeof(CinderellaFavorRelic));
        AccessTools.Property(typeof(AbstractModel), "IsMutable").SetValue(relic, true);
        return relic;
    }

    [Fact]
    public void ExtensionSkipsTwoDistinctTurnEndsAndThenExpires()
    {
        var relic = Relic();
        Assert.True(relic.TryExtendAtTurnEnd("undead", 1));
        Assert.True(relic.TryExtendAtTurnEnd("undead", 1));
        Assert.True(relic.TryExtendAtTurnEnd("undead", 2));
        Assert.True(relic.TryExtendAtTurnEnd("undead", 2));
        Assert.False(relic.TryExtendAtTurnEnd("undead", 3));
        Assert.False(relic.TryExtendAtTurnEnd("undead", 4));
        Assert.True(relic.TryExtendAtTurnEnd("regen", 4));
    }

    [Fact]
    public void SaveReloadDoesNotRefreshTheExtension()
    {
        var relic = Relic();
        Assert.True(relic.TryExtendAtTurnEnd("undead", 1));
        var loaded = Relic();
        loaded.BlackSouls_BuffExtensions = relic.BlackSouls_BuffExtensions;
        Assert.True(loaded.TryExtendAtTurnEnd("undead", 1));
        Assert.True(loaded.TryExtendAtTurnEnd("undead", 2));
        var reloaded = Relic();
        reloaded.BlackSouls_BuffExtensions = loaded.BlackSouls_BuffExtensions;
        Assert.False(reloaded.TryExtendAtTurnEnd("undead", 3));
    }

    [Fact]
    public async Task EachNewCombatStartsWithAFreshAllowance()
    {
        var relic = Relic();
        relic.TryExtendAtTurnEnd("undead", 1);
        relic.TryExtendAtTurnEnd("undead", 2);
        await relic.AfterCombatEnd(null!);
        await relic.BeforeCombatStart();
        Assert.True(relic.TryExtendAtTurnEnd("undead", 1));
    }

    [Theory]
    [InlineData(typeof(StrengthPower), 3, true)]
    [InlineData(typeof(DexterityPower), 3, true)]
    [InlineData(typeof(RegenPower), 3, true)]
    [InlineData(typeof(WeakPower), 3, false)]
    [InlineData(typeof(StrengthPower), -3, false)]
    [InlineData(typeof(StrengthPower), 0, false)]
    public void OnlyPositiveOwnerPowersAreProtectedAtOwnerTurnEnd(Type type, int amount, bool expected)
    {
        var owner = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
        AccessTools.Field(typeof(Creature), "_currentHp").SetValue(owner, 30);
        var other = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
        var power = (PowerModel)RuntimeHelpers.GetUninitializedObject(type);
        AccessTools.Property(typeof(AbstractModel), "IsMutable").SetValue(power, true);
        AccessTools.Field(typeof(PowerModel), "_owner").SetValue(power, owner);
        AccessTools.Field(typeof(PowerModel), "_amount").SetValue(power, amount);
        Assert.Equal(expected, CinderellaFavorRelic.IsProtectedAtTurnEnd(power, owner, true));
        Assert.False(CinderellaFavorRelic.IsProtectedAtTurnEnd(power, owner, false));
        Assert.False(CinderellaFavorRelic.IsProtectedAtTurnEnd(power, other, true));
        AccessTools.Field(typeof(Creature), "_currentHp").SetValue(owner, 0);
        Assert.False(CinderellaFavorRelic.IsProtectedAtTurnEnd(power, owner, true));
    }

    [Fact]
    public void NullPowerRemovalRemainsUnaffected() =>
        Assert.False(CinderellaFavorRelic.ShouldPreservePositivePower(null));
}
