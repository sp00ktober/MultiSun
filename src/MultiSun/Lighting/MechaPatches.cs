using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The mecha and the space capsule are GameObjects that ObjectRenderer's patch never sees: our shaders go on their materials
// as they are made, and their renderers move to layer 3 by ModelLayer's rule. The mecha editor's model (layer 26) keeps the
// game's.
[HarmonyPatch]
internal static class MechaPatches
{
    // The renderers of the player's prefab instance, the armor model's root. Not `Player.gameObject`: Nebula's remote players
    // have none (RemotePlayerModel instantiates the prefab itself).
    private static Renderer[] PlayerRenderers(MechaArmorModel armor) => armor.transform.root.GetComponentsInChildren<Renderer>(true);

    // The player's parts: each model is the player's prefab instance. The materials are the model's own copies, made here.
    [HarmonyPatch(typeof(MechaArmorModel), "_OnInit")]
    [HarmonyPostfix]
    private static void ArmorInit(MechaArmorModel __instance)
    {
        if (!__instance.isMain)
            return;
        ShaderSwap.Apply(__instance.part_mats_inst);
        RendererPlacement.Log("Mecha parts", RendererPlacement.Place(PlayerRenderers(__instance)));
    }

    // The armor's voxel materials are copies of the builtin ones (MechaMaterial.SetProto) that the editor shares the source of,
    // so they are swapped where the player's own bones take them.
    [HarmonyPatch(typeof(BoneArmorModel), nameof(BoneArmorModel.RefreshMaterials))]
    [HarmonyPrefix]
    private static void BoneMaterials(BoneArmorModel __instance)
    {
        if (!__instance.isMain || !__instance.hasArmorObject)
            return;
        ShaderSwap.Apply(__instance.mechaArmorModel.bone_mats_inst);
    }

    [HarmonyPatch(typeof(BoneArmorModel), nameof(BoneArmorModel.RefreshMaterials))]
    [HarmonyPostfix]
    private static void BoneLayer(BoneArmorModel __instance)
    {
        if (!__instance.isMain || !__instance.hasArmorObject || __instance.meshRenderer == null)
            return;
        RendererPlacement.Log($"Armor of bone {__instance.boneId}", RendererPlacement.Place(PlayerRenderers(__instance.mechaArmorModel)));
    }

    // The capsule that lands the mecha at the start; its renderers share one instance of the capsule material.
    [HarmonyPatch(typeof(SpaceCapsule), nameof(SpaceCapsule.CreateInstance))]
    [HarmonyPostfix]
    private static void CapsuleCreated(SpaceCapsule __result)
    {
        if (__result == null)
            return;
        ShaderSwap.Apply(__result.capsuleRenderers.SelectMany(renderer => renderer.sharedMaterials));
        RendererPlacement.Log("Space capsule", RendererPlacement.Place(__result.GetComponentsInChildren<Renderer>(true)));
    }

    // A doodad (Daedalus, the moons, the echo): its Cosmic Message materials are the prefab's own.
    [HarmonyPatch(typeof(DoodadSimulator), nameof(DoodadSimulator.Init))]
    [HarmonyPostfix]
    private static void DoodadInit(DoodadSimulator __instance)
    {
        var renderers = __instance.gameObject.GetComponentsInChildren<Renderer>(true);
        ShaderSwap.Apply(renderers.SelectMany(renderer => renderer.sharedMaterials));
        RendererPlacement.Log($"Doodad {__instance.gameObject.name}", RendererPlacement.Place(renderers));
    }
}
