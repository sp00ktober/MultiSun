using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The one place that decides whether a model has only edited shaders and so drawn on layer 3, where the extra suns light it.
internal static class ModelLayer
{
    // Layer 3 when no material is Unfixed and at least one is Edited or Kept; else the game's layer 0.
    public static int Of(IEnumerable<ShaderKind> kinds)
    {
        var lit = false;
        foreach (var kind in kinds)
        {
            if (kind == ShaderKind.Unfixed)
                return 0;
            lit |= kind is ShaderKind.Edited or ShaderKind.Kept;
        }
        return lit ? LightPlan.ExtraLayer : 0;
    }

    // Of, for materials: a null material or shader counts as Unfixed.
    public static int OfMaterials(IEnumerable<Material> materials) =>
        Of(materials.Where(material => material != null).Select(material => ShaderSwap.KindOf(material.shader)));

    // Of for one material, without allocating: it is drawn alone on every call.
    public static int OfMaterial(Material material) => material != null && (ShaderSwap.KindOf(material.shader) is ShaderKind.Edited or ShaderKind.Kept) ? LightPlan.ExtraLayer : 0;

    // Moves a model's batches (all its LODs, decided together) to the layer its materials allow.
    public static void Apply(BatchRenderer[] batches)
    {
        if (batches == null || LayerSetter.Set == null)
            return;
        Move(batches, OfMaterials(batches.Where(batch => batch != null).SelectMany(batch => batch.materials)));
    }

    // Puts a model's batches on the layer.
    public static void Move(BatchRenderer[] batches, int layer)
    {
        if (batches == null || LayerSetter.Set == null)
            return;
        foreach (var batch in batches)
        {
            if (batch != null && batch.layer != layer)
                LayerSetter.Set(batch, layer);
        }
    }

    // BatchRenderer.layer has a private setter; without it (a changed game) every model stays on layer 0. Its own class,
    // so that Of runs without the game or Harmony.
    private static class LayerSetter
    {
        public static readonly Action<BatchRenderer, int> Set = Setter();

        private static Action<BatchRenderer, int> Setter()
        {
            var setter = AccessTools.PropertySetter(typeof(BatchRenderer), nameof(BatchRenderer.layer));
            if (setter != null)
                return AccessTools.MethodDelegate<Action<BatchRenderer, int>>(setter);
            Plugin.Log.LogError("BatchRenderer.layer has no setter; every model stays on layer 0");
            return null;
        }
    }
}
