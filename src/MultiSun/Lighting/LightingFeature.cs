using BepInEx.Configuration;
using HarmonyLib;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Lighting;

// Entry point that Plugin calls once at start: registers our edit sets with ShaderLoader, swaps the edited shaders in as the
// game loads its materials, lights the local system with one light per sun and writes each sun's shader inputs every frame
// (LightingUpdate).
internal static class LightingFeature
{
    private static ConfigEntry<bool> _extraShadows;

    // Whether the lights of the suns past the first cast shadows (a shadow map and a pass over the terrain each).
    internal static bool ExtraSunShadows => _extraShadows?.Value ?? true;

    // The lighting's caches hold game objects of the galaxy that goes away.
    private static void ForgetGame()
    {
        SunLights.Release();
        SunLights.Forget();
        LightingUpdate.Forget();
    }

    internal static void Install(Harmony harmony, ConfigFile config)
    {
        _extraShadows = config.Bind("Lighting", "ExtraSunShadows", true, "Let the lights of the suns past the first cast shadows. Costs a shadow map and a pass over the terrain per extra sun.");
        ShaderSwap.Register();
        // The per-frame update works without any of them: shaders that were not swapped ignore its inputs, and models that
        // did not move to layer 3 stay on the game's light.
        PatchInstaller.Install(harmony, Plugin.Log, typeof(MaterialPatches), typeof(ModelLayerPatches), typeof(LogisticsPatches), typeof(MechaPatches),
            typeof(ParticlePatches), typeof(DarkFogGroundPatches), typeof(PseudoSun), typeof(WikiLight));
        SunRegistry.Released += ForgetGame;
        Camera.onPreCull += LightingUpdate.OnPreCull;
    }
}
