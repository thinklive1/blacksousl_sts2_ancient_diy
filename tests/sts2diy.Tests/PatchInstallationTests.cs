using HarmonyLib;
using Sts2Diy.Scripts.Patches;
using Xunit;

namespace Sts2Diy.Tests;

public sealed class PatchInstallationTests
{
    [Fact]
    public void AllProductionPatchesInstallAgainstTheCurrentGameApi()
    {
        var harmony = new Harmony("sts2diy.tests.installation");
        try
        {
            harmony.PatchAll(typeof(VanillaCardPatches).Assembly);
            Assert.True(harmony.GetPatchedMethods().Count() >= 10);
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
        }
    }
}
