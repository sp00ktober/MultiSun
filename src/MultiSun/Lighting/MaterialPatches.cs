using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The game's materials load in VFPreload, which keeps each one: our shaders go on them on the way. The planets copy the
// protos and the containers copy the cargo and trash materials, which no theme lists, so those are swapped before the copies.
[HarmonyPatch]
internal static class MaterialPatches
{
    [HarmonyPatch(typeof(VFPreload), "SaveMaterial", typeof(Material))]
    [HarmonyPrefix]
    private static void SaveMaterial(Material mat) => ShaderSwap.Apply(mat);

    [HarmonyPatch(typeof(VFPreload), "SaveMaterials", typeof(Material[]))]
    [HarmonyPrefix]
    private static void SaveMaterials(Material[] mats)
    {
        ShaderSwap.Apply(mats);
    }

    [HarmonyPatch(typeof(VFPreload), "SaveMaterials", typeof(Material[][]))]
    [HarmonyPrefix]
    private static void SaveMaterials(Material[][] mats)
    {
        ShaderSwap.Apply((mats ?? Array.Empty<Material[]>()).Where(row => row != null).SelectMany(row => row));
    }

    [HarmonyPatch(typeof(VFPreload), "InvokeOnLoad")]
    [HarmonyPostfix]
    private static void InvokeOnLoad()
    {
        var builtin = Configs.builtin;
        if (builtin == null)
            return;
        ShaderSwap.Apply(new[]
        {
            builtin.planetSurfaceMatProto, builtin.planetReformMatProto0, builtin.planetReformMatProto1, builtin.cargoMat, builtin.trashMat
        });
    }
}
