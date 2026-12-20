using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The Dark Fog draws that bypass ObjectRenderer: the formations and the
// trucks go to layer 3 as ModelLayer decides for their materials, with the shadow settings the game gives them.
[HarmonyPatch]
internal static class DarkFogGroundPatches
{
    private static readonly AccessTools.FieldRef<EnemyFormationRenderer, Layer> FormationLayer =
        AccessTools.FieldRefAccess<EnemyFormationRenderer, Layer>("layer");
    private static readonly AccessTools.FieldRef<EnemyDFGroundRenderer, Material[]> TruckMaterials =
        AccessTools.FieldRefAccess<EnemyDFGroundRenderer, Material[]>("truckMats");

    // The game shaders of the materials with how ModelLayer sees each, for the log.
    private static string Describe(IEnumerable<Material> materials) => string.Join("; ", materials.Where(material => material != null)
        .Select(material => $"{(ShaderSwap.Original(material.shader) ?? material.shader).name} {ShaderSwap.KindOf(material.shader)}").Distinct());

    // The layer is set from the first LOD's desc; the formation's LODs share the call, so they share the layer.
    [HarmonyPatch(typeof(EnemyFormationRenderer), nameof(EnemyFormationRenderer.Init))]
    [HarmonyPostfix]
    private static void FormationInit(EnemyFormationRenderer __instance, bool onPlanet)
    {
        var materials = (__instance.instMats ?? Array.Empty<Material[]>()).Where(row => row != null).SelectMany(row => row).Where(material => material != null).ToArray();
        var layer = ModelLayer.OfMaterials(materials);
        if (layer != 0)
            FormationLayer(__instance) = (Layer)layer;
        Plugin.Log.LogInfo($"Dark Fog formation renderer (onPlanet {onPlanet}): layer {(int)FormationLayer(__instance)}, shaders {Describe(materials)}");
    }

    // The truck's draw passes the default layer; the constant before the call becomes this renderer's layer.
    [HarmonyPatch(typeof(EnemyDFGroundRenderer), nameof(EnemyDFGroundRenderer.RenderTruck))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> RenderTruck(IEnumerable<CodeInstruction> code)
    {
        var instructions = code.ToList();
        var draws = instructions.FindAll(instruction => instruction.operand is MethodInfo method && method.DeclaringType == typeof(Graphics) && method.Name == nameof(Graphics.DrawMeshInstancedIndirect));
        TranspilerHelpers.RequireCount(draws.Count, 1, "EnemyDFGroundRenderer.RenderTruck draws");
        // The overload's defaults are loaded after receiveShadows: the layer is the one after it.
        var parameters = ((MethodInfo)draws[0].operand).GetParameters();
        var layerParameter = parameters.ToList().FindIndex(parameter => parameter.Name == "layer");
        TranspilerHelpers.RequireFound(layerParameter >= 0, "the draw overload's layer parameter");
        var layerIndex = instructions.IndexOf(draws[0]) - (parameters.Length - layerParameter);
        TranspilerHelpers.RequireFound(instructions[layerIndex].opcode == OpCodes.Ldc_I4_0, "the truck draw's default layer");
        var defaultLayer = instructions[layerIndex];
        instructions[layerIndex] = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(defaultLayer);
        instructions.Insert(layerIndex + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DarkFogGroundPatches), nameof(TruckLayer))));
        return instructions;
    }

    // The materials are set at init, so the layer is decided once per renderer.
    private static readonly ConditionalWeakTable<EnemyDFGroundRenderer, object> TruckLayers = new();

    private static int TruckLayer(EnemyDFGroundRenderer renderer)
    {
        if (TruckLayers.TryGetValue(renderer, out var known))
            return (int)known;
        var materials = TruckMaterials(renderer);
        var layer = ModelLayer.OfMaterials(materials);
        TruckLayers.Add(renderer, layer);
        Plugin.Log.LogInfo($"Dark Fog truck renderer: layer {layer}, shaders {Describe(materials)}");
        return layer;
    }
}
