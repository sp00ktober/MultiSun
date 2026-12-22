using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Emit;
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

    internal const int MovesInAutoSave = 4;
    internal const int DeletesInAutoSave = 1;

    // The autosave rotates only the .dsv files. After each of its File.Move and File.Delete calls the same arguments are loaded
    // again for the sidecar; the original calls and their loads stay as they are (Titan Worlds anchors on them).
    [HarmonyPatch(typeof(GameSave), nameof(GameSave.AutoSave))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> MirrorRotation(IEnumerable<CodeInstruction> code)
    {
        var move = AccessTools.Method(typeof(File), nameof(File.Move), new[] { typeof(string), typeof(string) });
        var delete = AccessTools.Method(typeof(File), nameof(File.Delete), new[] { typeof(string) });
        var mirrorMove = AccessTools.Method(typeof(SiloPatches), nameof(MirrorMove));
        var mirrorDelete = AccessTools.Method(typeof(SiloPatches), nameof(MirrorDelete));
        var instructions = new List<CodeInstruction>(code);
        var result = new List<CodeInstruction>(instructions.Count + 20);
        int moves = 0, deletes = 0;
        for (var i = 0; i < instructions.Count; i++)
        {
            result.Add(instructions[i]);
            var isMove = instructions[i].Calls(move);
            if (!isMove && !instructions[i].Calls(delete))
                continue;
            var arguments = isMove ? 2 : 1;
            TranspilerHelpers.RequireFound(i >= arguments, "GameSave.AutoSave arguments of a file call");
            for (var k = i - arguments; k < i; k++)
                TranspilerHelpers.RequireFound(TranspilerHelpers.LoadedLocal(instructions[k]) >= 0, "GameSave.AutoSave local loads before a file call");
            for (var k = i - arguments; k < i; k++)
                result.Add(TranspilerHelpers.WithoutLabels(instructions[k]));
            result.Add(new CodeInstruction(OpCodes.Call, isMove ? mirrorMove : mirrorDelete));
            if (isMove) moves++; else deletes++;
        }
        TranspilerHelpers.RequireCount(moves, MovesInAutoSave, "GameSave.AutoSave File.Move calls");
        TranspilerHelpers.RequireCount(deletes, DeletesInAutoSave, "GameSave.AutoSave File.Delete calls");
        return result;
    }

    internal static void MirrorMove(string source, string destination) => Mirror(() => SiloTargets.MoveSidecar(source, destination));

    internal static void MirrorDelete(string path) => Mirror(() => SiloTargets.DeleteSidecar(path));

    // A sidecar that cannot follow must not fail the autosave.
    private static void Mirror(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Plugin.Log?.LogError($"MultiSun: moving the silo targets with the autosave failed: {exception}");
        }
    }
}
