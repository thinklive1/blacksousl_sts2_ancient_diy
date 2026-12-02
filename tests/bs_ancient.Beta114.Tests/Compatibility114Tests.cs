using System.Reflection;
using BlackSouls.Scripts;
using BlackSouls.Scripts.Compatibility;
using HarmonyLib;
using STS2RitsuLib.Patching.Core;
using STS2RitsuLib.Patching.Models;

namespace BsAncient.Tests;

public sealed class Compatibility114Tests
{
    [Fact]
    public void HarmonyAttributePatchesInstallAgainst114()
    {
        var harmony = new Harmony("bs_ancient.tests.114.installation");
        try
        {
            harmony.PatchAll(typeof(BlackSouls.Scripts.Entry).Assembly);
            Assert.NotEmpty(harmony.GetPatchedMethods());
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
        }
    }

    [Fact]
    public void DeclaredPatchTargetsStillResolveOn114()
    {
        var failures = new List<string>();
        foreach (Type patch in typeof(BlackSouls.Scripts.Entry).Assembly.GetTypes()
                     .Where(t => !t.IsAbstract && typeof(IPatchMethod).IsAssignableFrom(t)))
        {
            MethodInfo? targetsMethod = patch.GetMethod("GetTargets", BindingFlags.Public | BindingFlags.Static);
            if (targetsMethod?.Invoke(null, null) is not ModPatchTarget[] targets) continue;
            foreach (var target in targets)
                if (PatchTargetMethodResolver.Resolve(target) == null) failures.Add(patch.FullName!);
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void EventHpBridgeUsesTheNewNonDryRunSignature()
    {
        MethodInfo method = typeof(GameApiCompat).GetMethod("LoseEventHp", BindingFlags.Static | BindingFlags.NonPublic)!;
        var instructions = PatchProcessor.GetOriginalInstructions(method);
        MethodInfo call = Assert.Single(instructions.Select(i => i.operand).OfType<MethodInfo>(),
            m => m.Name == "LoseHpInternal");
        Assert.Equal(typeof(bool), call.GetParameters()[1].ParameterType);
        Assert.Contains(instructions, i => i.LoadsConstant(0));
    }
}
