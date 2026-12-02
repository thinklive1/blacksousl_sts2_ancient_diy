using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Patching.Models;

namespace BlackSouls.Scripts.Patches;

/// <summary>Applies behavior patches for Rapunzel Power Set Amount.</summary>
public sealed class RapunzelPowerSetAmountPatch : IPatchMethod
{
    public static string PatchId => "rapunzel_power_set_amount";
    public static string Description => "Protect powers during Rapunzel protection or Cinderella's positive end-turn preservation.";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
        [
            new(
                typeof(PowerModel),
                nameof(PowerModel.SetAmount),
                [typeof(int), typeof(bool)],
                ignoreIfMissing: true)
        ];

    [HarmonyPrefix]
    public static void Prefix(PowerModel __instance, ref int amount)
    {
        RapunzelFairyTaleRelic.TryPreventDirectPowerAmountLoss(__instance, ref amount);
        CinderellaFavorRelic.TryPreservePositivePower(__instance, ref amount);
    }
}

/// <summary>Applies behavior patches for Rapunzel Power Remove.</summary>
public sealed class RapunzelPowerRemovePatch : IPatchMethod
{
    public static string PatchId => "rapunzel_power_remove";
    public static string Description => "Protect power removal during Rapunzel protection or Cinderella's positive end-turn preservation.";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
        [
            new(
                typeof(PowerCmd),
                nameof(PowerCmd.Remove),
                [typeof(PowerModel)],
                ignoreIfMissing: true)
        ];

    [HarmonyPrefix]
    public static bool Prefix(PowerModel? power, ref Task __result)
    {
        if (!RapunzelFairyTaleRelic.TryPreventDirectPowerRemoval(power)
            && !CinderellaFavorRelic.ShouldPreservePositivePower(power))
        {
            return true;
        }

        __result = Task.CompletedTask;
        return false;
    }
}
