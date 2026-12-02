using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Sts2Diy.Scripts.Patches;

/// <summary>Changes only vanilla Doom producers, retaining their native targeting, VFX, and timing.</summary>
internal static class VanillaDoomPatches
{
    internal static readonly Type[] DirectCards =
        [typeof(Scourge), typeof(Deathbringer), typeof(EndOfDays), typeof(NoEscape), typeof(Countdown), typeof(Oblivion)];
    internal static readonly Type[] DelayedPowers =
        [typeof(CountdownPower), typeof(OblivionPower), typeof(ReaperFormPower)];

    [HarmonyPatch]
    private static class DoomProducerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type type in DirectCards.Concat(DelayedPowers))
            {
                bool found = false;
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (typeof(CardModel).IsAssignableFrom(type) && method.Name != "OnPlay") continue;
                    Type? stateMachine = method.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
                    MethodInfo? moveNext = stateMachine?.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (moveNext == null || !PatchProcessor.GetOriginalInstructions(moveNext).Any(IsAffectedApplication)) continue;
                    found = true;
                    yield return moveNext;
                }
                if (!found) throw new InvalidOperationException($"No vanilla Doom producer found on {type.FullName}.");
            }
        }

        private static bool IsAffectedApplication(CodeInstruction instruction) =>
            instruction.operand is MethodInfo method && method.DeclaringType == typeof(PowerCmd)
            && method.Name == nameof(PowerCmd.Apply) && method.IsGenericMethod
            && (method.GetGenericArguments()[0] == typeof(DoomPower)
                || method.GetGenericArguments()[0] == typeof(CountdownPower)
                || method.GetGenericArguments()[0] == typeof(OblivionPower));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            Type? stateMachine = __originalMethod.DeclaringType;
            Type? source = stateMachine?.DeclaringType;
            foreach (CodeInstruction instruction in instructions)
            {
                if (IsAffectedApplication(instruction))
                {
                    MethodInfo original = (MethodInfo)instruction.operand;
                    Type[] parameters = original.GetParameters().Select(p => p.ParameterType).ToArray();
                    Type powerType = original.GetGenericArguments()[0];
                    bool needsSourcePower = powerType == typeof(DoomPower)
                        && (source == typeof(CountdownPower) || source == typeof(OblivionPower));
                    MethodInfo? replacement = powerType != typeof(DoomPower)
                        ? typeof(DoomRework).GetMethod(nameof(DoomRework.ApplyDelayedPower))!.MakeGenericMethod(powerType)
                        : needsSourcePower
                            ? typeof(DoomRework).GetMethod(nameof(DoomRework.ApplyDelayedDoom))
                            : typeof(DoomRework).GetMethod(nameof(DoomRework.ApplySingle), parameters)
                                ?? typeof(DoomRework).GetMethod(nameof(DoomRework.ApplyMultiple), parameters);
                    Type[] expectedParameters = needsSourcePower ? [..parameters, typeof(PowerModel)] : parameters;
                    if (!original.IsStatic || replacement == null || replacement.ReturnType != original.ReturnType
                        || !expectedParameters.SequenceEqual(replacement.GetParameters().Select(p => p.ParameterType)))
                        throw new NotSupportedException($"Unsupported Doom application signature: {original.DeclaringType}.{original}");
                    if (needsSourcePower)
                    {
                        // Delayed Doom has no card source; pass the native power instance.
                        FieldInfo powerField = stateMachine!.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                            .Single(field => field.FieldType == source);
                        var loadPowerOwner = new CodeInstruction(OpCodes.Ldarg_0);
                        loadPowerOwner.labels.AddRange(instruction.labels);
                        loadPowerOwner.blocks.AddRange(instruction.blocks);
                        instruction.labels.Clear();
                        instruction.blocks.Clear();
                        yield return loadPowerOwner;
                        yield return new CodeInstruction(OpCodes.Ldfld, powerField);
                    }
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                }
                yield return instruction;
            }
        }
    }

    [HarmonyPatch]
    private static class AreaBacklashPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            new[] { typeof(Deathbringer), typeof(EndOfDays) }.Select(type => AccessTools.DeclaredMethod(type, "OnPlay"));

        private static void Postfix(CardModel __instance, PlayerChoiceContext choiceContext, ref Task __result) =>
            __result = Complete(__result, __instance, choiceContext);

        private static async Task Complete(Task original, CardModel card, PlayerChoiceContext context)
        {
            await original;
            // Enemy count must not multiply the cost of a single area card.
            await DoomRework.ApplyBacklash(context, card.Owner.Creature, card.DynamicVars.Doom.BaseValue, card);
        }
    }

    [HarmonyPatch(typeof(CardModel), "get_Description")]
    private static class DoomDescriptionPatch
    {
        private static void Postfix(CardModel __instance, LocString __result)
        {
            string? key = __instance switch
            {
                Scourge or Deathbringer or EndOfDays or NegativePulse or Oblivion => "DoomPower",
                Countdown => "CountdownPower",
                NoEscape => "CalculationBase",
                _ => null
            };
            if (key == null) return;
            decimal amount = __instance.DynamicVars[key].BaseValue;
            __result.Add("DiyDoom", DoomRework.Scale(amount));
            __result.Add("DiySelfDoom", DoomRework.BacklashForCard(amount, __instance));
        }
    }
}
