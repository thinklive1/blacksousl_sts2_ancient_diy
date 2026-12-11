using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Sts2Diy.Scripts.Patches;

/// <summary>Lets a player's Osty share Vigor without changing the native attack lifecycle.</summary>
[HarmonyPatch]
internal static class OstyVigorPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(VigorPower), nameof(VigorPower.BeforeAttack));
        yield return AccessTools.DeclaredMethod(typeof(VigorPower), nameof(VigorPower.ModifyDamageAdditive));
    }

    internal static bool IsOwnerOrOsty(Creature? owner, Creature? attacker) =>
        ReferenceEquals(owner, attacker) ||
        (attacker != null && ReferenceEquals(owner?.Player?.Osty, attacker));

    private static bool IsAttackerOwnerOrOsty(Creature? attacker, Creature? owner) =>
        IsOwnerOrOsty(owner, attacker);

    private static IEnumerable<CodeInstruction> Transpiler(
        IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var ownerGetter = AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Owner));
        // Both hooks start with the native Owner/attacker comparison. Leave later comparisons intact.
        int owner = code.FindIndex(instruction => instruction.Calls(ownerGetter));
        bool beforeAttack = __originalMethod.Name == nameof(VigorPower.BeforeAttack);
        int compare = owner + (beforeAttack ? 1 : 2);
        if (owner < 0 || compare >= code.Count)
            throw new NotSupportedException($"Missing Vigor ownership check in {__originalMethod.Name}.");

        var check = code[compare];
        var matcher = AccessTools.DeclaredMethod(typeof(OstyVigorPatch),
            beforeAttack ? nameof(IsAttackerOwnerOrOsty) : nameof(IsOwnerOrOsty));
        if (check.opcode == OpCodes.Ceq)
        {
            check.opcode = OpCodes.Call;
            check.operand = matcher;
            return code;
        }

        var branch = check.opcode;
        if (branch == OpCodes.Beq || branch == OpCodes.Beq_S)
            branch = OpCodes.Brtrue;
        else if (branch == OpCodes.Bne_Un || branch == OpCodes.Bne_Un_S)
            branch = OpCodes.Brfalse;
        else
            throw new NotSupportedException($"Unexpected Vigor ownership check in {__originalMethod.Name}: {check.opcode}.");

        code.Insert(compare + 1, new CodeInstruction(branch, check.operand));
        check.opcode = OpCodes.Call;
        check.operand = matcher;
        return code;
    }
}
