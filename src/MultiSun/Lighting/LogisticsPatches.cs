using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace MultiSun.Lighting;

// The logistics draws (belts, path models, cargo, trash, drones, ships, couriers, rockets) call
// Graphics.DrawMeshInstancedIndirect themselves, on layer 0 (rockets: 0, or 20 and 21 in the star and Dyson maps). A draw
// whose material qualifies (ModelLayer's rule) goes to layer 3, where the extra suns light it.
[HarmonyPatch]
internal static class LogisticsPatches
{
    private static readonly HashSet<Material> Logged = new();

    private static readonly MethodInfo DrawIndirect = AccessTools.Method(typeof(Graphics), nameof(Graphics.DrawMeshInstancedIndirect),
        new[] { typeof(Mesh), typeof(int), typeof(Material), typeof(Bounds), typeof(ComputeBuffer), typeof(int), typeof(MaterialPropertyBlock),
            typeof(ShadowCastingMode), typeof(bool), typeof(int), typeof(Camera), typeof(LightProbeUsage) });

    private static readonly MethodInfo DrawOnLayer = AccessTools.Method(typeof(LogisticsPatches), nameof(DrawLayered));

    // The draw loops, and how many draw calls each makes.
    private static readonly (Type Type, string Method, int Calls)[] DrawLoops =
    {
        (typeof(BeltRenderingBatch), "Draw", 1),
        (typeof(PathRenderingBatch), "Draw", 1),
        (typeof(CargoContainer), "Draw", 1),
        (typeof(TrashContainer), "Draw", 2),
        (typeof(LogisticDroneRenderer), "Draw", 1),
        (typeof(LogisticShipRenderer), "Draw", 1),
        (typeof(LogisticCourierRenderer), "Draw", 1),
        (typeof(DysonRocketRenderer), "Draw", 2),
    };

    private static IEnumerable<MethodBase> TargetMethods() => DrawLoops.Select(site => (MethodBase)AccessTools.Method(site.Type, site.Method));

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        var calls = DrawLoops.First(site => site.Method == original.Name && site.Type == original.DeclaringType).Calls;
        return TranspilerHelpers.ReplaceCalls(code, DrawIndirect, DrawOnLayer, calls, $"{original.DeclaringType.Name}.{original.Name}");
    }

    // The game's call with the layer changed: 0 becomes 3 when the material qualifies; the rockets' 20 and 21 stay.
    private static void DrawLayered(Mesh mesh, int submesh, Material material, Bounds bounds, ComputeBuffer args, int argsOffset,
        MaterialPropertyBlock properties, ShadowCastingMode shadows, bool receiveShadows, int layer, Camera camera, LightProbeUsage probes)
    {
        var drawLayer = layer;
        if (layer == 0 && material != null && ModelLayer.OfMaterial(material) == LightPlan.ExtraLayer)
        {
            drawLayer = LightPlan.ExtraLayer;
            if (Logged.Add(material))
                Plugin.Log.LogInfo($"Draw of '{material.name}' ({material.shader.name}) goes to layer {drawLayer}");
        }
        Graphics.DrawMeshInstancedIndirect(mesh, submesh, material, bounds, args, argsOffset, properties, shadows, receiveShadows, drawLayer, camera, probes);
    }
}
