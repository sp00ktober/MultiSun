using HarmonyLib;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Dyson;

// The shell shaders read one global sun position; each sun's shells carry their own value instead.
[HarmonyPatch]
internal static class ShellSunPatches
{
    [HarmonyPatch(typeof(DysonSphereSegmentRenderer), nameof(DysonSphereSegmentRenderer.DrawModels))]
    [HarmonyPostfix]
    private static void ShellSun(DysonSphereSegmentRenderer __instance)
    {
        var sphere = __instance.dysonSphere;
        if (sphere == null || !SunRegistry.IsSun(sphere.starData))
            return;
        // DrawModels has just set this sphere's values as the globals; the shell draws are queued and read the last ones.
        var sun = Shader.GetGlobalVector(SunPositionId);
        var map = Shader.GetGlobalVector(MapSunPositionId);
        var editorMask = Shader.GetGlobalInt(EditorMaskId);
        var gameMask = Shader.GetGlobalInt(GameMaskId);
        for (var layerId = 1; layerId < sphere.layersIdBased.Length; layerId++)
        {
            var layer = sphere.layersIdBased[layerId];
            if (layer == null)
                continue;
            SetSunInputs(layer.paintingOverlayMat, sun, map, editorMask, gameMask);
            for (var shellId = 1; shellId < layer.shellCursor; shellId++)
            {
                var shell = layer.shellPool[shellId];
                if (shell != null && shell.id == shellId)
                    SetSunInputs(shell.material, sun, map, editorMask, gameMask);
            }
        }
    }

    private static readonly int SunPositionId = Shader.PropertyToID("_Global_DS_SunPosition");
    private static readonly int MapSunPositionId = Shader.PropertyToID("_Global_DS_SunPosition_Map");
    private static readonly int EditorMaskId = Shader.PropertyToID("_Global_DS_EditorMaskL");
    private static readonly int GameMaskId = Shader.PropertyToID("_Global_DS_GameMaskL");

    private static void SetSunInputs(Material material, Vector4 sun, Vector4 map, int editorMask, int gameMask)
    {
        if (material == null)
            return;
        material.SetVector(SunPositionId, sun);
        material.SetVector(MapSunPositionId, map);
        material.SetInt(EditorMaskId, editorMask);
        material.SetInt(GameMaskId, gameMask);
    }
}
