using System;
using HarmonyLib;

namespace MultiSun.Stars;

[HarmonyPatch]
internal static class MotionPatches
{
    private static bool _failed;

    // The logic frame's galaxy tick, where TitanWorlds also updates its member poses.
    [HarmonyPatch(typeof(GalaxyData), nameof(GalaxyData.GameTick))]
    [HarmonyPostfix]
    private static void Tick(GalaxyData __instance, long gameTick)
    {
        try
        {
            SunMotion.Update(StarsFeature.Source, __instance, gameTick);
        }
        catch (Exception exception)
        {
            if (_failed)
                return;
            _failed = true; // once: the same error would repeat every tick
            Plugin.Log.LogError($"MultiSun: moving the suns failed: {exception}");
        }
    }
}
