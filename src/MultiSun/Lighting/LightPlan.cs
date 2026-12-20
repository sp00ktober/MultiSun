using System;
using UnityEngine;

namespace MultiSun.Lighting;

internal enum LightingStep { Skip, Release, Update }

// What each sun's light does, as pure functions of the suns and the game's state.
internal static class LightPlan
{
    public const int ExtraLayer = 3;   // models whose shaders are all edited (ModelLayer moves them here)
    private const int TerrainLayer = 9; // terrain, reform and gas giants
    private const float MinWeight = 0.001f;

    // The main camera's mask, taken before GameCamera copies it into its presets, and the main sun's light's.
    public static int WithExtraLayer(int mask) => mask | 1 << ExtraLayer;

    // An extra sun lights layer 3 and, once every terrain shader is edited, layer 9. Never layer 0.
    public static int ExtraMask(bool terrainEdited) => 1 << ExtraLayer | (terrainEdited ? 1 << TerrainLayer : 0);

    // What the per-frame lighting does on a camera's cull: nothing for other cameras, a release of our lights and of the sun
    // setting when the main camera is drawn without a local star (deep space, leaving a game), else the update.
    public static LightingStep StepFor(bool lightingOff, bool isMainCamera, bool hasLocalSystem)
    {
        if (!isMainCamera)
            return LightingStep.Skip;
        return lightingOff || !hasLocalSystem ? LightingStep.Release : LightingStep.Update;
    }

    public static bool IsLit(float weight) => weight > MinWeight;

    // The star's own light scaled by its flux relative to the brightest sun's.
    public static float ExtraIntensity(float starIntensity, float weight) => starIntensity * weight;

    public static int PixelLightCount(int current, int lights) => Math.Max(current, lights);

    // The shadow of an extra sun's light by the game's own rule for the main one (PostEffectController, shadowMode: 0 on,
    // 1 off, 2 by the sun's elevation at the camera, fading in near the terminator), and the config switch.
    public static (LightShadows Shadows, float Strength) Shadows(bool configured, int shadowMode, bool onPlanet, float planetRadius,
        float cameraDistance, float cameraDotSun)
    {
        if (!configured || shadowMode == 1 || (shadowMode != 0 && !onPlanet))
            return (LightShadows.None, 1);
        if (shadowMode == 0)
            return (LightShadows.Soft, 1);
        var horizon = cameraDistance > planetRadius ? Mathf.Acos(planetRadius / cameraDistance) : 0f;
        var toLight = Mathf.Acos(Mathf.Clamp(-cameraDotSun, -1f, 1f)) - Mathf.PI / 2f;
        var strength = Mathf.Clamp01((horizon + toLight) * 5f - 0.2f);
        return strength > 0 ? (LightShadows.Soft, strength) : (LightShadows.None, 1);
    }
}
