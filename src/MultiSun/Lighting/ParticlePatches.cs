using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The break effects: VFEffectEmitter instantiates each effect's particle systems once, outside
// ObjectRenderer. Their materials are not among those VFPreload saves, so they are swapped here, and an effect whose renderers
// are all lit by ours (ModelLayer's rule) moves to layer 3, where the extra suns light it.
[HarmonyPatch]
internal static class ParticlePatches
{
    [HarmonyPatch(typeof(VFEffectEmitter), nameof(VFEffectEmitter.Init))]
    [HarmonyPostfix]
    private static void Init()
    {
        var emitters = Traverse.Create<VFEffectEmitter>().Field("emittersById").GetValue<Dictionary<int, ParticleSystem>>();
        foreach (var emitter in emitters?.Values ?? Enumerable.Empty<ParticleSystem>())
        {
            var renderers = emitter.GetComponentsInChildren<ParticleSystemRenderer>(true);
            var materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Distinct().ToArray();
            ShaderSwap.Apply(materials);
            if (ModelLayer.OfMaterials(materials) != LightPlan.ExtraLayer)
                continue;
            foreach (var renderer in renderers)
                renderer.gameObject.layer = LightPlan.ExtraLayer;
        }
    }
}
