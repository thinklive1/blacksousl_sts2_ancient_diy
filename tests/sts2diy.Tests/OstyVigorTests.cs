using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Sts2Diy.Scripts.Patches;
using Xunit;

namespace Sts2Diy.Tests;

public sealed class OstyVigorTests : IDisposable
{
    private readonly Harmony _harmony = new("sts2diy.tests.osty_vigor");
    private static Creature _osty = null!;
    private static Player _player = null!;

    public OstyVigorTests()
    {
        _player = Create<Player>();
        _osty = Create<Creature>();
        var patch = typeof(VanillaCardPatches).Assembly.GetType("Sts2Diy.Scripts.Patches.OstyVigorPatch", throwOnError: true)!;
        _harmony.CreateClassProcessor(patch).Patch();
        _harmony.Patch(AccessTools.PropertyGetter(typeof(Player), nameof(Player.Osty)),
            prefix: new HarmonyMethod(typeof(OstyVigorTests), nameof(ResolveOsty)));
        _harmony.Patch(AccessTools.DeclaredMethod(typeof(PowerCmd), nameof(PowerCmd.ModifyAmount),
            [typeof(PlayerChoiceContext), typeof(PowerModel), typeof(decimal), typeof(Creature), typeof(CardModel), typeof(bool)]),
            prefix: new HarmonyMethod(typeof(OstyVigorTests), nameof(SpendVigor)));
    }

    public void Dispose() => _harmony.UnpatchAll(_harmony.Id);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OwnerAndOstyUseTheSameVigorOncePerPoweredAttack(bool useOsty)
    {
        var (power, owner) = CreatePower();
        Creature attacker = useOsty ? _osty : owner;
        Creature other = useOsty ? owner : _osty;
        var command = CreateAttack(attacker, ValueProp.Move);
        Assert.Equal(4m, power.ModifyDamageAdditive(null, 5m, ValueProp.Move, attacker, null, null));
        Assert.Equal(0m, power.ModifyDamageAdditive(null, 5m, ValueProp.Move, Create<Creature>(), null, null));

        await power.BeforeAttack(command);
        Assert.Equal(4m, power.ModifyDamageAdditive(null, 5m, ValueProp.Move, attacker, null, null));
        Assert.Equal(4m, power.ModifyDamageAdditive(null, 5m, ValueProp.Move, attacker, null, null));
        Assert.Equal(0m, power.ModifyDamageAdditive(null, 5m, ValueProp.Move, other, null, null));
        Assert.Equal(4, power.Amount);
        await power.AfterAttack(new ThrowingPlayerChoiceContext(), command);
        Assert.Equal(0, power.Amount);
    }

    [Fact]
    public async Task UnpoweredAndUnrelatedAttacksDoNotSpendVigor()
    {
        var (power, _) = CreatePower();
        foreach (var (attacker, props) in new[]
        {
            (_osty, ValueProp.Move | ValueProp.Unpowered),
            (Create<Creature>(), ValueProp.Move)
        })
        {
            var command = CreateAttack(attacker, props);
            await power.BeforeAttack(command);
            Assert.Equal(0m, power.ModifyDamageAdditive(null, 5m, props, attacker, null, null));
            await power.AfterAttack(new ThrowingPlayerChoiceContext(), command);
            Assert.Equal(4, power.Amount);
        }
    }

    private static (VigorPower Power, Creature Owner) CreatePower()
    {
        var creature = Create<Creature>();
        AccessTools.Field(typeof(Creature), "<Player>k__BackingField").SetValue(creature, _player);
        var power = Create<VigorPower>();
        AccessTools.Property(typeof(AbstractModel), "IsMutable").SetValue(power, true);
        AccessTools.Field(typeof(PowerModel), "_owner").SetValue(power, creature);
        AccessTools.Field(typeof(PowerModel), "_amount").SetValue(power, 4);
        var data = AccessTools.DeclaredMethod(typeof(VigorPower), "InitInternalData").Invoke(power, null);
        AccessTools.Field(typeof(PowerModel), "_internalData").SetValue(power, data);
        return (power, creature);
    }

    private static AttackCommand CreateAttack(Creature attacker, ValueProp props)
    {
        var attack = Create<AttackCommand>();
        AccessTools.Property(typeof(AttackCommand), nameof(AttackCommand.Attacker)).SetValue(attack, attacker);
        AccessTools.Property(typeof(AttackCommand), nameof(AttackCommand.DamageProps)).SetValue(attack, props);
        return attack;
    }

    private static T Create<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static bool ResolveOsty(Player __instance, ref Creature? __result)
    {
        __result = ReferenceEquals(__instance, _player) ? _osty : null;
        return false;
    }

    private static bool SpendVigor(PowerModel power, decimal offset, ref Task<int> __result)
    {
        int remaining = power.Amount + (int)offset;
        AccessTools.Field(typeof(PowerModel), "_amount").SetValue(power, remaining);
        __result = Task.FromResult(remaining);
        return false;
    }
}
