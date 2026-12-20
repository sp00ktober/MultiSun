using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// Models draw on layer 0 unless their materials allow layer 3 (ModelLayer): the batches of every instanced model, and the
// cameras that must see layer 3.
[HarmonyPatch]
internal static class ModelLayerPatches
{
    // Every instanced model (factory, vegetation, inserters, labs, blueprints) builds its batches in ObjectRenderer.Init on layer 0.
    [HarmonyPatch(typeof(ObjectRenderer), nameof(ObjectRenderer.Init), typeof(GPUInstancingManager), typeof(int), typeof(PrefabDesc),
        typeof(ComputeBuffer), typeof(int), typeof(Material))]
    [HarmonyPostfix]
    private static void ObjectInit(ObjectRenderer __instance) => ModelLayer.Apply(__instance.lodBatches);

    [HarmonyPatch(typeof(ObjectRenderer), nameof(ObjectRenderer.Init), typeof(BPGPUInstancingManager), typeof(int), typeof(PrefabDesc),
        typeof(ComputeBuffer), typeof(int), typeof(Material))]
    [HarmonyPostfix]
    private static void BlueprintInit(ObjectRenderer __instance) => ModelLayer.Apply(__instance.lodBatches);

    // GameCamera copies the main camera's mask into its presets in Awake (GameCamera.Awake), so layer 3 goes in before. White Mode
    // (blueprint mode) lights with camLight instead of the sun (PlanetEnvironment), whose mask lacks layer 3.
    [HarmonyPatch(typeof(GameCamera), "Awake")]
    [HarmonyPrefix]
    private static void CameraAwake(GameCamera __instance)
    {
        var camera = Camera.main;
        if (camera != null)
            camera.cullingMask = LightPlan.WithExtraLayer(camera.cullingMask);
        if (__instance.camLight != null)
            __instance.camLight.cullingMask = LightPlan.WithExtraLayer(__instance.camLight.cullingMask);
    }
}
