using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// The statistics UI reads a star's sphere by the star's index and files kills by star id; a host has no sphere and no
// kills of its own, so both read as its system's.
[HarmonyPatch]
internal static class StatisticsPatches
{
    [HarmonyPatch(typeof(UIStatisticsDysonDetailPanel), nameof(UIStatisticsDysonDetailPanel.RefreshAstroBox))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DetailPanelSphere(IEnumerable<CodeInstruction> code) => ReadStarSpheres(code, 1, "UIStatisticsDysonDetailPanel.RefreshAstroBox");

    [HarmonyPatch(typeof(DysonSphereStatPlan), nameof(DysonSphereStatPlan.sphere), MethodType.Getter)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> StatPlanSphere(IEnumerable<CodeInstruction> code) => ReadStarSpheres(code, 2, "DysonSphereStatPlan.sphere");

    [HarmonyPatch(typeof(UIProductEntry), nameof(UIProductEntry.CalculateDysonNodeAbsorbAbility))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> AbsorbSphere(IEnumerable<CodeInstruction> code) => ReadStarSpheres(code, 1, "UIProductEntry.CalculateDysonNodeAbsorbAbility");

    // The dashboard chart of a photon-mode receiver: the sphere of its planet's star, and the response its receivers get.
    [HarmonyPatch(typeof(SingleProducerStatPlan), nameof(SingleProducerStatPlan.GetPowerInfo))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ReceiverChart(IEnumerable<CodeInstruction> code)
    {
        var getter = AccessTools.PropertyGetter(typeof(DysonSphere), nameof(DysonSphere.energyRespCoef));
        var factory = AccessTools.PropertyGetter(typeof(SingleProducerStatPlan), "factory");
        var response = AccessTools.Method(typeof(ReceiverPatches), nameof(ReceiverPatches.ResponseOf));
        var found = 0;
        foreach (var instruction in ReadStarSpheres(code, 1, "SingleProducerStatPlan.GetPowerInfo"))
        {
            if (!instruction.Calls(getter))
            {
                yield return instruction;
                continue;
            }
            found++;
            yield return new CodeInstruction(OpCodes.Ldarg_0) { labels = instruction.labels };
            yield return new CodeInstruction(OpCodes.Call, factory);
            yield return new CodeInstruction(OpCodes.Call, response);
        }
        TranspilerHelpers.RequireCount(found, 1, "SingleProducerStatPlan.GetPowerInfo DysonSphere.energyRespCoef calls");
    }

    // `gameData.dysonSpheres[<star index>]` becomes Spheres.AtStar: the elements read with an index that comes from a star
    // (its index field, or an astro id divided by 100), not the loops over all spheres.
    private static IEnumerable<CodeInstruction> ReadStarSpheres(IEnumerable<CodeInstruction> code, int expected, string where)
    {
        var spheres = AccessTools.Field(typeof(GameData), nameof(GameData.dysonSpheres));
        var starIndex = AccessTools.Field(typeof(StarData), nameof(StarData.index));
        var instructions = code.ToList();
        var found = 0;
        for (var i = 0; i < instructions.Count; i++)
        {
            if (instructions[i].opcode != OpCodes.Ldelem_Ref || !IndexedByStar(instructions, i, spheres, starIndex))
                continue;
            instructions[i].opcode = OpCodes.Call;
            instructions[i].operand = AccessTools.Method(typeof(Spheres), nameof(Spheres.AtStar));
            found++;
        }
        TranspilerHelpers.RequireCount(found, expected, $"{where} dysonSpheres element reads by star");
        return instructions;
    }

    // Whether the element read at `at` indexes the dysonSpheres array by a star: walking back over its index expression to the
    // array load finds a star's index field or a division.
    private static bool IndexedByStar(List<CodeInstruction> instructions, int at, FieldInfo spheres, FieldInfo starIndex)
    {
        var byStar = false;
        for (var i = at - 1; i >= 0; i--)
        {
            var instruction = instructions[i];
            if (instruction.LoadsField(spheres))
                return byStar;
            if (instruction.opcode == OpCodes.Ldelem_Ref || instruction.opcode == OpCodes.Ret || instruction.IsStloc() || instruction.opcode == OpCodes.Stfld)
                return false;
            byStar |= instruction.LoadsField(starIndex) || instruction.opcode == OpCodes.Div;
        }
        return false;
    }

    // The statistics window's star list of the Dyson tab names stars with factory planets; a wide system is its host there.
    // Its entry is replaced before the window selects the current filter in the list.
    [HarmonyPatch(typeof(UIStatisticsWindow), nameof(UIStatisticsWindow.RefreshAstroBox))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DysonTabList(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceCalls(code, AccessTools.Method(typeof(UIStatisticsWindow), nameof(UIStatisticsWindow.ValueToAstroBox)),
            AccessTools.Method(typeof(StatisticsPatches), nameof(SelectAfterSunList)), 1, "UIStatisticsWindow.RefreshAstroBox");

    private static readonly AccessTools.FieldRef<UIStatisticsWindow, UIComboBox> AstroBox = AccessTools.FieldRefAccess<UIStatisticsWindow, UIComboBox>("astroBox");

    // The game's "planetary system" star-entry suffix key, in Chinese (the game's own translation key).
    private const string PlanetarySystemSuffix = "\u7a7a\u683c\u884c\u661f\u7cfb";

    private static void SelectAfterSunList(UIStatisticsWindow window)
    {
        if (!window.isDysonTab)
            window.astroFilter = StatisticsLists.HostFilter(window.astroFilter);
        else if (AstroBox(window) is { } box)
        {
            var local = GameMain.data?.localStar;
            var filter = window.astroFilter == 0 && local != null ? local.astroId : window.astroFilter;
            var listed = StatisticsLists.ListSuns(box.Items, box.ItemsData, filter, GameMain.data?.dysonSpheres, star => star.displayName + PlanetarySystemSuffix.Translate());
            if (listed != filter)
                window.astroFilter = listed;
        }
        window.ValueToAstroBox();
    }

    // Hive and space-unit kills are filed under the star id of the sun they were at; the kill tab lists the host.
    [HarmonyPatch(typeof(KillStatistics), nameof(KillStatistics.RegisterStarKillStat))]
    [HarmonyPrefix]
    internal static void KillsOfTheSystem(ref int starId) => starId = HostReads.SystemIdOfStarId(SunRegistry.Galaxy, starId);
}
