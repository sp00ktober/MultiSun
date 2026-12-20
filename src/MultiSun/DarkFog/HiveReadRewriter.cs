using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.DarkFog;

// What to rewrite in one game method, and how many of each the method holds (a mismatch means the game changed).
// 0 planets, planet counts, ids or hive stars means left alone, not checked; FirstOf, Next and HiveCount are always checked.
internal sealed class HiveReads
{
    public int FirstOf, Next, Planets, PlanetCount, SystemId, HiveStar, HiveCount;
    public int[] FirstOfReads; // the dfHives[...] reads to rewrite, by order in the method; null = all (the rest walk every star)
}

// Rewrites the "hive's star" reads of a game method into SystemHives calls.
internal static class HiveReadRewriter
{
    private static readonly FieldInfo IdField = AccessTools.Field(typeof(StarData), nameof(StarData.id));
    private static readonly FieldInfo PlanetsField = AccessTools.Field(typeof(StarData), nameof(StarData.planets));
    private static readonly FieldInfo PlanetCountField = AccessTools.Field(typeof(StarData), nameof(StarData.planetCount));
    private static readonly FieldInfo HiveStarField = AccessTools.Field(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.starData));
    private static readonly FieldInfo HivesField = AccessTools.Field(typeof(SpaceSector), nameof(SpaceSector.dfHives));
    private static readonly FieldInfo NextField = AccessTools.Field(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.nextSibling));
    private static readonly MethodInfo FirstGetter = AccessTools.PropertyGetter(typeof(EnemyDFHiveSystem), nameof(EnemyDFHiveSystem.firstSibling));
    private static readonly MethodInfo CountInStar = AccessTools.Method(typeof(SpaceSector), nameof(SpaceSector.QueryHiveCountInStar));

    private static MethodInfo Helper(string name) => AccessTools.Method(typeof(SystemHives), name);

    internal static List<CodeInstruction> Apply(IEnumerable<CodeInstruction> code, MethodBase original, HiveReads reads)
    {
        var instructions = code.ToList();
        var walkers = RewriteFirstReads(instructions, reads, original);
        FollowCopies(instructions, walkers);
        RewriteNextReads(instructions, walkers, reads, original);

        var where = $"{original.DeclaringType.Name}.{original.Name}";
        instructions = Replace(instructions, PlanetsField, typeof(HostReads), nameof(HostReads.PlanetsOf), reads.Planets, where);
        instructions = Replace(instructions, PlanetCountField, typeof(HostReads), nameof(HostReads.PlanetCountOf), reads.PlanetCount, where);
        instructions = Replace(instructions, IdField, typeof(HostReads), nameof(HostReads.SystemIdOf), reads.SystemId, where);
        instructions = Replace(instructions, HiveStarField, typeof(SystemHives), nameof(SystemHives.StarOf), reads.HiveStar, where);
        return TranspilerHelpers.ReplaceCalls(instructions, CountInStar, Helper(nameof(SystemHives.CountIn)), reads.HiveCount, where).ToList();
    }

    // dfHives[i] and firstSibling become FirstOf; returns the locals that then hold a list's first hive (the walkers).
    private static HashSet<int> RewriteFirstReads(List<CodeInstruction> instructions, HiveReads reads, MethodBase original)
    {
        var arrays = HiveArrayLocals(instructions);
        var walkers = new HashSet<int>();
        var firstReads = 0;
        var arrayReadIndex = -1;
        for (var i = 1; i < instructions.Count; i++)
        {
            var viaIndex = instructions[i].opcode == OpCodes.Ldelem_Ref && HoldsHives(instructions, i - 2, arrays);
            var viaGetter = instructions[i].Calls(FirstGetter);
            if (viaIndex)
                arrayReadIndex++;
            if (viaIndex && reads.FirstOfReads != null && !reads.FirstOfReads.Contains(arrayReadIndex))
                viaIndex = false;
            if (!viaIndex && !viaGetter)
                continue;
            if (viaIndex)
            {
                instructions[i] = new CodeInstruction(OpCodes.Call, Helper(nameof(SystemHives.FirstOf))) { labels = instructions[i].labels };
                firstReads++;
            }
            var storeIndex = Enumerable.Range(i + 1, Math.Min(3, instructions.Count - i - 1)).FirstOrDefault(index => TranspilerHelpers.StoredLocal(instructions[index]) >= 0);
            if (storeIndex != 0)
                walkers.Add(TranspilerHelpers.StoredLocal(instructions[storeIndex]));
        }
        RequireReads(nameof(HiveReads.FirstOf), firstReads, reads.FirstOf, original);
        return walkers;
    }

    // A walker copied to another local is a walker too.
    private static void FollowCopies(List<CodeInstruction> instructions, HashSet<int> walkers)
    {
        for (var changed = true; changed;)
        {
            changed = false;
            for (var i = 0; i + 1 < instructions.Count; i++)
            {
                var source = TranspilerHelpers.LoadedLocal(instructions[i]);
                var target = TranspilerHelpers.StoredLocal(instructions[i + 1]);
                if (source >= 0 && target >= 0 && walkers.Contains(source) && walkers.Add(target))
                    changed = true;
            }
        }
    }

    // walker.nextSibling becomes Next(walker).
    private static void RewriteNextReads(List<CodeInstruction> instructions, HashSet<int> walkers, HiveReads reads, MethodBase original)
    {
        var nextReads = 0;
        for (var i = 1; i < instructions.Count; i++)
        {
            if (instructions[i].LoadsField(NextField) && walkers.Contains(TranspilerHelpers.LoadedLocal(instructions[i - 1])))
            {
                instructions[i] = new CodeInstruction(OpCodes.Call, Helper(nameof(SystemHives.Next))) { labels = instructions[i].labels };
                nextReads++;
            }
        }
        RequireReads(nameof(HiveReads.Next), nextReads, reads.Next, original);
    }

    // 0 expected means left alone, not checked.
    private static List<CodeInstruction> Replace(List<CodeInstruction> instructions, FieldInfo field, Type owner, string helper, int expected, string where) =>
        expected == 0 ? instructions : TranspilerHelpers.ReplaceFieldLoads(instructions, field, AccessTools.Method(owner, helper), expected, where).ToList();

    private static void RequireReads(string what, int found, int expected, MethodBase original) =>
        TranspilerHelpers.RequireCount(found, expected, $"{original.DeclaringType.Name}.{original.Name} {what}");

    // The locals that hold sector.dfHives (a local array of hives may also be dfHivesByAstro).
    private static HashSet<int> HiveArrayLocals(List<CodeInstruction> instructions)
    {
        var result = new HashSet<int>();
        for (var i = 1; i < instructions.Count; i++)
        {
            var local = TranspilerHelpers.StoredLocal(instructions[i]);
            if (local >= 0 && instructions[i - 1].LoadsField(HivesField))
                result.Add(local);
        }
        return result;
    }

    // True when the array operand ending at index end is dfHives (a field read, or a local holding it).
    private static bool HoldsHives(List<CodeInstruction> instructions, int last, HashSet<int> arrays)
    {
        for (var index = last; index >= 0 && index > last - 8; index--)
        {
            if (instructions[index].LoadsField(HivesField))
                return true;
            var local = TranspilerHelpers.LoadedLocal(instructions[index]);
            if (local >= 0 && arrays.Contains(local))
                return true;
        }
        return false;
    }
}
