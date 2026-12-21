using HarmonyLib;

namespace MultiSun.Stars;

[HarmonyPatch]
internal static class GenerationPatches
{
    [HarmonyPatch(typeof(GalaxyData), nameof(GalaxyData.Free))]
    [HarmonyPrefix]
    private static void BeforeFree(GalaxyData __instance) => TitanSunProvider.Release(__instance);
}
