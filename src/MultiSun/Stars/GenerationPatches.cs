using System;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Stars;

[HarmonyPatch]
internal static class GenerationPatches
{
    // >0 while the new-game screen builds its starmap: that galaxy gets no suns (its slider and map count the stars).
    private static int _previewDepth;

    [HarmonyPatch(typeof(UIGalaxySelect), nameof(UIGalaxySelect.SetStarmapGalaxy))]
    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static void PreviewBegin() => _previewDepth++;

    [HarmonyPatch(typeof(UIGalaxySelect), nameof(UIGalaxySelect.SetStarmapGalaxy))]
    [HarmonyFinalizer, HarmonyPriority(Priority.First)]
    private static void PreviewEnd() => _previewDepth--;

    [HarmonyPatch(typeof(GalaxyData), nameof(GalaxyData.Free))]
    [HarmonyPrefix]
    private static void BeforeFree(GalaxyData __instance) => SunRegistry.Release(__instance);

    [HarmonyPatch(typeof(UniverseGen), nameof(UniverseGen.CreateGalaxy))]
    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyAfter(Plugin.TitanWorldsGuid)]
    private static void AfterCreateGalaxy(GalaxyData __result)
    {
        if (__result == null || _previewDepth > 0)
            return;
        try
        {
            var systems = StarAppender.Append(__result, StarsFeature.Source, Math.Max(GameMain.gameTick, 0), TitanSunSource.TakeOver);
            Plugin.Log.LogInfo($"MultiSun: {systems.Count} systems with suns, {__result.starCount} stars");
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"MultiSun: appending suns failed, the galaxy stays as TitanWorlds made it: {exception}");
        }
    }
}
