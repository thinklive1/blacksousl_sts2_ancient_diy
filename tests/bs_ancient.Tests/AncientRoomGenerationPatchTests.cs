using System.Reflection;
using System.Runtime.CompilerServices;
using BlackSouls.Scripts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Core;

namespace BsAncient.Tests;

public sealed class AncientRoomGenerationPatchTests
{
    [Theory]
    [InlineData(typeof(Hive))]
    [InlineData(typeof(Glory))]
    public void EnabledOnlyModRuleActuallyReplacesAVanillaAncientAndIsIdempotent(Type actType)
    {
        var previous = BsAncientConfig.CaptureCurrent();
        var content = (Dictionary<ModelId, AbstractModel>)AccessTools.Field(typeof(ModelDb), "_contentById").GetValue(null)!;
        Type[] types = [typeof(NodeAncient), typeof(MabelAncient), typeof(LorinaAncient), typeof(PrickettAncient)];
        var originals = types.ToDictionary(ModelDb.GetId, type =>
            content.TryGetValue(ModelDb.GetId(type), out var model) ? model : null);
        try
        {
            foreach (Type type in types) content[ModelDb.GetId(type)] =
                (AbstractModel)RuntimeHelpers.GetUninitializedObject(type);
            BsAncientConfig.OnlyUseModAncients = true;
            BsAncientConfig.DisableModAncients = false;
            BsAncientConfig.EnableNodeAncient = true;
            BsAncientConfig.EnableMabelAncient = true;
            BsAncientConfig.EnableLorinaAncient = true;
            BsAncientConfig.EnablePrickettAncient = true;
            var act = (ActModel)RuntimeHelpers.GetUninitializedObject(actType);
            var rooms = new RoomSet { Ancient = (Neow)RuntimeHelpers.GetUninitializedObject(typeof(Neow)) };
            AccessTools.Field(typeof(ActModel), "_rooms").SetValue(act, rooms);
            var rng = new Rng(42);
            OnlyUseModAncientsPatch.ApplyRules(act, rng, null!, false);
            if (act is Hive) Assert.True(rooms.Ancient is NodeAncient or MabelAncient or LorinaAncient);
            else Assert.True(rooms.Ancient is PrickettAncient or MabelAncient);
            AncientEventModel selected = rooms.Ancient;
            var untouched = new Rng(123);
            var reapplied = new Rng(123);
            OnlyUseModAncientsPatch.ApplyRules(act, reapplied, null!, false);
            Assert.Same(selected, rooms.Ancient);
            Assert.Equal(untouched.NextInt(100000), reapplied.NextInt(100000));
        }
        finally
        {
            foreach (var (id, model) in originals)
            {
                if (model == null) content.Remove(id);
                else content[id] = model;
            }
            typeof(BsAncientConfig).GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [previous]);
        }
    }

    [Fact]
    public void RoomRuleTargetsTheFinalRunGenerationStage()
    {
        var target = Assert.Single(OnlyUseModAncientsPatch.GetTargets());
        Assert.False(target.IgnoreIfMissing);
        MethodBase method = PatchTargetMethodResolver.Resolve(target)!;
        Assert.NotNull(method);
        Assert.Equal(typeof(RunManager), method.DeclaringType);
        Assert.Equal("GenerateRooms", method.Name);
        Assert.Empty(method.GetParameters());
        Assert.Equal(typeof(RunManager), typeof(OnlyUseModAncientsPatch).GetMethod("Postfix")!.GetParameters()[0].ParameterType);
    }

    [Fact]
    public void HarmonyCanAttachTheRoomFilterWithoutStartingARun()
    {
        MethodBase method = PatchTargetMethodResolver.Resolve(Assert.Single(OnlyUseModAncientsPatch.GetTargets()))!;
        Harmony harmony = new("bs_ancient.tests.ancient_room_generation");
        try
        {
            harmony.Patch(method, postfix: new HarmonyMethod(typeof(OnlyUseModAncientsPatch), "Postfix"));
            Assert.Contains(Harmony.GetPatchInfo(method)!.Postfixes, patch => patch.owner == harmony.Id);
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
        }
    }
}
