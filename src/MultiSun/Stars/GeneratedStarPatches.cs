using System.Collections.Generic;
using HarmonyLib;

namespace MultiSun.Stars;

// What counts only the generated stars, not the suns appended after them: pools indexed by star id are sized by all stars,
// while the doodad layout, the farthest-star achievement and the HUD pins range over the generated ones.
[HarmonyPatch]
internal static class GeneratedStarPatches
{
    // Pools indexed by star id are sized by all stars, not the requested count.
    [HarmonyPatch(typeof(TrafficStatistics), nameof(TrafficStatistics.Init))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> TrafficPoolSize(IEnumerable<CodeInstruction> code) => ReadPoolSize(code);

    [HarmonyPatch(typeof(KillStatistics), nameof(KillStatistics.Init))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> KillPoolSize(IEnumerable<CodeInstruction> code) => ReadPoolSize(code);

    private static IEnumerable<CodeInstruction> ReadPoolSize(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(GameDesc), nameof(GameDesc.starCount)),
            AccessTools.Method(typeof(GeneratedStars), nameof(GeneratedStars.PoolSize)), 1);

    // The deep-space doodads are laid out around the generated stars only.
    [HarmonyPatch(typeof(DoodadManager), "CreateDoodads")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DoodadLayout(IEnumerable<CodeInstruction> code) => ReadGeneratedStars(code);

    [HarmonyPatch(typeof(DoodadManager), "CreateMessageOrbit")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> DoodadOrbit(IEnumerable<CodeInstruction> code) => ReadGeneratedStars(code);

    private static IEnumerable<CodeInstruction> ReadGeneratedStars(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.stars)),
            AccessTools.Method(typeof(GeneratedStars), nameof(GeneratedStars.Of)), 1);

    // The achievement of travelling to the farthest star: a host, never a sun.
    [HarmonyPatch(typeof(ACH_TravelFarthestStar), "OnInit")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Farthest(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.stars)),
            AccessTools.Method(typeof(GeneratedStars), nameof(GeneratedStars.Of)), 1);

    // The HUD pins cover the generated stars.
    [HarmonyPatch(typeof(UISpaceGuide), "_OnLateUpdate")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> HudPins(IEnumerable<CodeInstruction> code) =>
        TranspilerHelpers.ReplaceFieldLoads(code, AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.starCount)),
            AccessTools.Method(typeof(GeneratedStars), nameof(GeneratedStars.CountOf)), 1);
}
