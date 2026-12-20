using System;
using HarmonyLib;
using UnityEngine;

namespace MultiSun.Lighting;

// The wiki lights its model with its own directional light and white sunset colours, but our shaders read sun 0 from
// the globals the frame wrote for the real planet. Around the wiki's render sun 0 becomes the wiki's light and it is the
// only sun; the globals are put back after, so no other camera sees this.
[HarmonyPatch(typeof(UIIllustrationImage), nameof(UIIllustrationImage.Render))]
internal static class WikiLight
{
    private struct SavedGlobals
    {
        public Vector4[] Dirs;
        public Vector4[][] Sunsets;
        public int Count;
    }

    // Sun 0 of arr as the wiki's light (toward it, weight 1) or white; the other entries stay.
    internal static Vector4[] WithSun0(Vector4[] entries, Vector4 first)
    {
        var copy = (Vector4[])entries.Clone();
        copy[0] = first;
        return copy;
    }

    [HarmonyPrefix]
    private static void Begin(UIIllustrationImage __instance, out SavedGlobals __state)
    {
        __state = default;
        var light = __instance.subject != null ? __instance.subject.GetComponentInChildren<Light>(true) : null;
        var dirs = Shader.GetGlobalVectorArray(SunShaderIds.SunDirections);
        if (light == null || dirs == null || dirs.Length == 0)
            return;
        __state = new SavedGlobals { Dirs = dirs, Sunsets = new Vector4[SunShaderIds.SunsetArrays.Length][], Count = Shader.GetGlobalInteger(SunShaderIds.SunCount) };
        var toLight = -light.transform.forward;
        Shader.SetGlobalVectorArray(SunShaderIds.SunDirections, WithSun0(dirs, new Vector4(toLight.x, toLight.y, toLight.z, 1)));
        for (var i = 0; i < SunShaderIds.SunsetArrays.Length; i++)
        {
            __state.Sunsets[i] = Shader.GetGlobalVectorArray(SunShaderIds.SunsetArrays[i]);
            Shader.SetGlobalVectorArray(SunShaderIds.SunsetArrays[i], WithSun0(__state.Sunsets[i], Vector4.one));
        }
        Shader.SetGlobalInteger(SunShaderIds.SunCount, 1);
    }

    // A finalizer, so the globals come back when the render throws.
    [HarmonyFinalizer]
    private static Exception End(SavedGlobals __state, Exception __exception)
    {
        var saved = __state;
        if (saved.Dirs != null)
        {
            Shader.SetGlobalVectorArray(SunShaderIds.SunDirections, saved.Dirs);
            for (var i = 0; i < SunShaderIds.SunsetArrays.Length; i++)
                Shader.SetGlobalVectorArray(SunShaderIds.SunsetArrays[i], saved.Sunsets[i]);
            Shader.SetGlobalInteger(SunShaderIds.SunCount, saved.Count);
        }
        return __exception;
    }
}
