using System;
using System.IO;
using HarmonyLib;

namespace MultiSun.Dyson;

// Silos: each shoots at the sun the store names (default slot 0); the store follows the game save.
[HarmonyPatch]
internal static class SiloPatches
{
    [HarmonyPatch(typeof(SiloComponent), nameof(SiloComponent.InternalUpdate))]
    [HarmonyPrefix]
    private static void AimAtTargetSun(ref SiloComponent __instance, ref DysonSphere sphere)
    {
        var system = Spheres.SystemOf(GameMain.galaxy, __instance.planetId);
        if (system == null)
            return;
        var slot = Spheres.SlotOrPrimary(SiloTargets.Get(__instance.planetId, __instance.id), system.Suns.Count);
        sphere = Spheres.At(system, slot) ?? sphere;
    }

    // Silo ids are reused: a new silo starts at the default, a removed one leaves nothing behind.
    [HarmonyPatch(typeof(FactorySystem), nameof(FactorySystem.NewSiloComponent))]
    [HarmonyPostfix]
    private static void ResetNewSilo(FactorySystem __instance, int __result) => SiloTargets.SetSilently(__instance.planet.id, __result, 0);

    [HarmonyPatch(typeof(FactorySystem), nameof(FactorySystem.RemoveSiloComponent))]
    [HarmonyPrefix]
    private static void ResetRemovedSilo(FactorySystem __instance, int id) => SiloTargets.SetSilently(__instance.planet.id, id, 0);

    [HarmonyPatch(typeof(GameData), nameof(GameData.NewGame))]
    [HarmonyPrefix]
    private static void NewGame() => SiloTargets.Reset();

    [HarmonyPatch(typeof(GameSave), nameof(GameSave.LoadCurrentGame))]
    [HarmonyPrefix]
    private static void LoadTargets(string saveName)
    {
        try
        {
            var savePath = GameSave.SavePath(saveName);
            if (!SiloTargets.Load(savePath, out var skipped) && File.Exists(SiloTargets.PathOf(savePath)))
                Plugin.Log.LogWarning($"MultiSun: {SiloTargets.PathOf(savePath)} is unreadable; silos target their first sun");
            else if (skipped > 0)
                Plugin.Log.LogWarning($"MultiSun: {skipped} lines of the silo targets were skipped");
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"MultiSun: reading the silo targets failed: {exception}");
        }
    }

    [HarmonyPatch(typeof(GameSave), nameof(GameSave.SaveCurrentGame))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void SaveTargets(string saveName, bool __result)
    {
        if (!__result)
            return;
        try
        {
            var keptAs = SiloTargets.Save(GameSave.SavePath(saveName));
            if (keptAs != null)
                Plugin.Log.LogWarning($"MultiSun: the unreadable silo targets are kept as {keptAs}");
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"MultiSun: writing the silo targets failed: {exception}");
        }
    }
}
