using System;
using BepInEx.Logging;
using HarmonyLib;

namespace MultiSun;

internal static class PatchInstaller
{
    // Applies patch classes one by one: one that a changed game breaks is logged and leaves the others working.
    internal static void Install(Harmony harmony, ManualLogSource log, params Type[] patchClasses)
    {
        foreach (var patchClass in patchClasses)
        {
            try
            {
                harmony.CreateClassProcessor(patchClass).Patch();
            }
            catch (Exception exception)
            {
                log.LogError($"patches of {patchClass.Name} failed: {exception}");
            }
        }
    }
}
