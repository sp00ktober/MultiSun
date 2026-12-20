using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Stars;

// Presentation of the local system: each sun is drawn as the game draws the local star; the host is not drawn.
[HarmonyPatch]
internal static class SimulatorPatches
{
    private const int LocalStarQueue = 2981; // StarSimulator.LateUpdate's render queue of the local star

    // UpdateUniversalPosition's "is this the local star" test counts a sun of the local system as local. Runs before
    // TitanWorlds' own transpiler of the call, which keeps the call and so keeps working.
    [HarmonyPatch(typeof(StarSimulator), nameof(StarSimulator.UpdateUniversalPosition))]
    [HarmonyTranspiler, HarmonyPriority(Priority.First), HarmonyBefore(Plugin.TitanWorldsGuid)]
    private static IEnumerable<CodeInstruction> LocalAppearance(IEnumerable<CodeInstruction> code)
    {
        var localStarGetter = AccessTools.PropertyGetter(typeof(GameMain), nameof(GameMain.localStar));
        var found = 0;
        foreach (var instruction in code)
        {
            yield return instruction;
            if (instruction.Calls(localStarGetter))
            {
                found++;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SimulatorPatches), nameof(LocalStarOrOwnSun)));
            }
        }
        TranspilerHelpers.RequireCount(found, 1, "UpdateUniversalPosition local star reads");
    }

    private static StarData LocalStarOrOwnSun(StarData localStar, StarSimulator simulator)
    {
        var star = simulator.starData;
        return localStar != null && SunRegistry.IsSun(star) && SunRegistry.HostOf(star) == localStar ? star : localStar;
    }

    [HarmonyPatch(typeof(StarSimulator), nameof(StarSimulator.UpdateUniversalPosition))]
    [HarmonyPostfix]
    private static void HideHost(StarSimulator __instance)
    {
        if (!SunRegistry.IsHost(__instance.starData))
            return;
        __instance.bodyRenderer.enabled = false;
        __instance.haloRenderer.enabled = false;
        __instance.sunFlare.enabled = false;
        __instance.massRenderer.gameObject.SetActive(false);
        __instance.atmosRenderer.gameObject.SetActive(false);
        __instance.effect.gameObject.SetActive(false);
    }

    // The rest of what LateUpdate does for the local star, without touching its lights and shader globals.
    [HarmonyPatch(typeof(StarSimulator), "LateUpdate")]
    [HarmonyPostfix]
    private static void LateUpdate(StarSimulator __instance)
    {
        var star = __instance.starData;
        if (SunRegistry.IsHost(star))
            __instance.blackRenderer.enabled = false;
        else if (SunRegistry.IsSun(star) && GameMain.localStar != null && SunRegistry.HostOf(star) == GameMain.localStar)
        {
            __instance.bodyRenderer.sharedMaterial.renderQueue = LocalStarQueue;
            __instance.haloRenderer.sharedMaterial.renderQueue = LocalStarQueue;
            __instance.blackRenderer.enabled = star.type != EStarType.BlackHole;
        }
    }
}
