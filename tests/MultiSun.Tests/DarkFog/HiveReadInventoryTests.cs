using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class HiveReadInventoryTests
{
    private const string OwnSun = "shell maths, seed, astro frame or orbit around the hive's own sun";
    private const string AllStars = "loops over every star; a sun is a star with its own list";
    private const string Label = "names the hive's own sun";
    private const string Debug = "debug or cutscene code";
    private const string Kills = "kill statistics, mapped by the kill-statistics patch";

    // Game methods that read a hive's star or index dfHives by a star and are left as they are, each with the reason.
    private static readonly Dictionary<string, string> Excluded = new()
    {
        ["DFRelayComponent.RelaySailLogic"] = OwnSun,
        ["DFRelayComponent.CarrierSailLogic"] = OwnSun,
        ["DFSCoreComponent.GetTargetTinderYieldRatio"] = AllStars,
        ["DFSTurretComponent.SearchTarget"] = OwnSun,
        ["DFSTurretComponent.TargetIsInRange"] = OwnSun,
        ["DFSTurretComponent.Shoot_Laser"] = OwnSun,
        ["DFTinderComponent.PrepareDispatchLogic"] = AllStars,
        ["DFTinderComponent.GenerateSortedStarIndices"] = AllStars,
        ["EnemyUnitComponent.ApproachToTargetPoint_SLancer"] = OwnSun,
        ["EnemyUnitComponent.RunBehavior_Engage_SHumpback"] = OwnSun,
        ["EnemyUnitComponent.RunBehavior_Engage_SLancer"] = OwnSun,
        ["EnemyUnitComponent.Attack_SLancer"] = OwnSun,
        ["EnemyUnitComponent.RunBehavior_OrbitTarget_SLancer"] = OwnSun,
        ["EnemyUnitComponent.SeekToHive_Space"] = OwnSun,
        ["EnemyUnitComponent.RunBehavior_SeekTarget_SLancer"] = OwnSun,
        ["EnemyUnitComponent.SeekToTargetPoint_Space"] = OwnSun,
        ["EnemyUnitComponent.SeekToTargetPoint_Space_FollowLeader"] = OwnSun,
        ["EnemyUnitComponent.SensorLogic_Space"] = OwnSun,
        ["CombatStat.HandleZeroHp"] = Kills,
        ["EnemyDFHiveSystem.SetupTRandom"] = OwnSun,
        ["EnemyDFHiveSystem.SetForNewGame"] = OwnSun,
        ["EnemyDFHiveSystem.SetForNewCreate"] = OwnSun,
        ["EnemyDFHiveSystem.Import"] = OwnSun,
        ["EnemyDFHiveSystem.InterLearningExp"] = OwnSun,
        ["EnemyDFHiveSystem.InterLearningFromOtherSystem"] = "learning between stars by index; suns count as stars at distance zero",
        ["EnemyDFHiveSystem.GameTickLogic"] = OwnSun,
        ["EnemyDFHiveSystem.DetermineRealizeCondition"] = OwnSun,
        ["EnemyDFHiveSystem.KeyTickLogic"] = OwnSun,
        ["EnemyDFHiveSystem.ActivateUnit"] = OwnSun,
        ["EnemyDFHiveSystem.SensorLogic"] = OwnSun,
        ["EnemyDFHiveSystem.UpdateHatred"] = OwnSun,
        ["EnemyDFHiveSystem.UnderAttack"] = OwnSun,
        ["EnemyDFHiveSystem.HatredAstroSanityCheck"] = OwnSun,
        ["TurretComponent.Shoot_Plasma"] = OwnSun,
        ["UnitComponent.RunBehavior_Engage_SAttackLaser_Large"] = OwnSun,
        ["UnitComponent.RunBehavior_Engage_SAttackPlasma_Small"] = OwnSun,
        ["UnitComponent.SensorLogic_Space"] = OwnSun,
        ["PlayerAction_Combat.Shoot_Gauss_Space"] = OwnSun,
        ["PlayerAction_Combat.Shoot_Plasma"] = OwnSun,
        ["PlayerControlGizmo.OnOutlineDraw"] = OwnSun,
        ["EnemyBriefInfo.SetBriefInfo"] = OwnSun,
        ["SpaceSector.Free"] = AllStars,
        ["SpaceSector.OnDFAggressivenessChanged"] = AllStars,
        ["SpaceSector.OnDFTruce"] = AllStars,
        ["SpaceSector.AddHivePlanetHatred"] = "the hatred target is the silo's",
        ["SpaceSector.AddHiveThreat"] = AllStars,
        ["SpaceSector.GameTick"] = AllStars,
        ["SpaceSector.BeginSave"] = AllStars,
        ["SpaceSector.EndSave"] = AllStars,
        ["SpaceSector.Export"] = AllStars,
        ["SpaceSector.Import"] = AllStars,
        ["SpaceSector.QueryHiveCountInStar"] = "native count of one star's list; callers are rewritten to SystemHives.CountIn",
        ["SpaceSector.QueryNewHiveOrbit"] = "the orbits taken in the star a new hive goes to, a sun",
        ["SpaceSector.TryCreateNewHive"] = "creates the hive in the star the caller names, a sun",
        ["SpaceSector.RemoveHive"] = "unlinks the hive from its own sun's list",
        ["DysonSphere.get_energyDFHivesDebuffCoef"] = "the sphere of a sun and the hives of that sun",
        ["ADV_DysonSphereEnergy.OnGameTick"] = "the sphere of a sun and the hives of that sun",
        ["CutsceneDirector._OnInit"] = Debug,
        ["CSE_HiveFleetAssemble._OnOpen"] = Debug,
        ["CSE_HiveFleetAssemble._OnClose"] = Debug,
        ["TestCombatDetails.Update"] = Debug,
        ["TestCombatDetails.OtherTest"] = Debug,
        ["TestDFCarrier.CreatGizmos"] = Debug,
        ["TestEnemyStatUI.FixedUpdate"] = Debug,
        ["TestEnemyStatUI.UrgentValue"] = Debug,
        ["TestSkillCasts.Update"] = Debug,
        ["TestSkillCasts.ShootCursorTarget"] = Debug,
        ["TestTurretComp.Update"] = Debug,
        ["UIEnemyBriefInfo._OnUpdate"] = Label,
        ["UIStarmapDFHive._OnInit"] = OwnSun,
        ["UIStarmapDFHive._OnLateUpdate"] = OwnSun,
        ["UIDarkFogMonitorEntry._OnInit"] = Label,
        ["UIDarkFogMonitorEntry.RefreshStarNameText"] = Label,
    };

    private static readonly FieldInfo HivesField = AccessTools.Field(typeof(SpaceSector), nameof(SpaceSector.dfHives));
    private static readonly FieldInfo HiveStarField = AccessTools.Field(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.starData));

    [TestMethod]
    public void EveryReaderOfHiveStarsIsPatchedOrExcluded()
    {
        var patched = SystemHivePatches.Methods.Select(site => site.Resolve())
            .Concat(TranspilerTests.Transpilers().Select(transpiler => transpiler.Target)).Where(method => method != null).ToHashSet();
        var unlisted = Readers().Where(reader => !patched.Contains(reader.Method) && !Excluded.ContainsKey(reader.Name)).Select(reader => $"{reader.Name}: {reader.Kind}");
        Check.AreEqual(0, unlisted.Count(), "neither patched nor excluded:\n" + string.Join("\n", unlisted));
    }

    [TestMethod]
    public void NoExclusionIsStale()
    {
        var readers = Readers().Select(reader => reader.Name).ToHashSet();
        var stale = Excluded.Keys.Where(name => !readers.Contains(name)).ToList();
        Check.AreEqual(0, stale.Count, "excluded but no reader: " + string.Join(", ", stale));
    }

    private static IEnumerable<(MethodBase Method, string Name, string Kind)> Readers()
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var type in LoadableTypes())
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                var kind = method.GetMethodBody() == null ? null : ReadKind(method);
                if (kind != null)
                    yield return (method, $"{type.Name}.{method.Name}", kind);
            }
    }

    // A few game types cannot load outside Unity; they hold no hive reads.
    private static IEnumerable<Type> LoadableTypes()
    {
        try
        {
            return typeof(SpaceSector).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type != null);
        }
    }

    // What the method reads of hive stars: dfHives indexed (by a star), or the star of a hive; null for neither.
    private static string ReadKind(MethodBase method)
    {
        List<CodeInstruction> code;
        try
        {
            code = IlReader.Read(method);
        }
        catch (ArgumentException) when (method.IsGenericMethod || method.DeclaringType.IsGenericType)
        {
            return null; // generic framework helpers of the game, no hive reads
        }
        var kinds = new List<string>();
        if (code.Any(instruction => instruction.LoadsField(HivesField)) && code.Any(instruction => instruction.opcode == OpCodes.Ldelem_Ref))
            kinds.Add("dfHives[i]");
        if (code.Any(instruction => instruction.LoadsField(HiveStarField)))
            kinds.Add("hive.starData");
        return kinds.Count == 0 ? null : string.Join(", ", kinds);
    }
}
