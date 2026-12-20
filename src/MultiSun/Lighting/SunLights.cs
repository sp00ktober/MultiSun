using System.Collections.Generic;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Lighting;

// One directional light per sun. The game's own light of the local star stays the main one (the game enables it, casts
// its screen-space shadow, sets its bias and feeds the sun shaft); it is turned to sun 0 and gets layer 3. Every other
// sun gets a light of ours with the colour and intensity its star's own light has, scaled by the sun's weight.
internal static class SunLights
{
    private const float TurnDegrees = 0.01f; // the game's own turn of the main light is kept below this

    private static readonly Light[] ExtraLights = new Light[SunRegistry.MaxSuns - 1];
    private static readonly Dictionary<Light, (Color Color, float Intensity)> OriginalSettings = new();
    private static GameObject _lightsParent;
    private static Light _gameSun;
    private static Light _mainLight; // the light we put into RenderSettings.sun
    private static bool _replacedGameSun;
    private static int? _savedPixelLights;

    public static void Update(StarSimulator localStar, IList<ShadedSun> suns, bool whiteMode, bool terrainEdited, bool castShadows)
    {
        var main = localStar.sunLight;
        if (!OriginalSettings.ContainsKey(main))
            OriginalSettings[main] = (main.color, main.intensity);
        main.cullingMask = LightPlan.WithExtraLayer(main.cullingMask);

        var litCount = 0;
        if (!whiteMode)
        {
            TurnMain(main, localStar, suns[0]);
            for (var i = 1; i <= ExtraLights.Length; i++)
            {
                var isLit = i < suns.Count && LightPlan.IsLit(suns[i].Weight);
                if (isLit)
                {
                    SetExtra(i - 1, main, suns[i], terrainEdited, castShadows);
                    litCount++;
                }
                else if (ExtraLights[i - 1] != null)
                    ExtraLights[i - 1].enabled = false;
            }
        }

        // The main light is the one that casts the screen-space shadow and the one the terrain's base pass reads.
        if (litCount > 0)
        {
            if (!_replacedGameSun)
                (_gameSun, _replacedGameSun) = (RenderSettings.sun, true);
            RenderSettings.sun = _mainLight = main;
            _savedPixelLights ??= QualitySettings.pixelLightCount;
            QualitySettings.pixelLightCount = LightPlan.PixelLightCount(_savedPixelLights.Value, 1 + litCount);
        }
        else
            Release();
    }

    // Our lights off and the sun setting back as the game had it.
    public static void Release()
    {
        foreach (var light in ExtraLights)
        {
            if (light != null && light.enabled)
                light.enabled = false;
        }
        if (_savedPixelLights is { } pixelLights)
        {
            QualitySettings.pixelLightCount = pixelLights;
            _savedPixelLights = null;
        }
        if (_replacedGameSun)
        {
            if (RenderSettings.sun == _mainLight) // only if nothing else took the setting since
                RenderSettings.sun = _gameSun;
            _replacedGameSun = false;
        }
    }

    // The settings that hold game objects, emptied when a game ends.
    public static void Forget()
    {
        OriginalSettings.Clear();
        _gameSun = _mainLight = null;
        _replacedGameSun = false;
    }

    // Sun 0's direction and colour onto the game's light of the local star, when they are not already its own.
    private static void TurnMain(Light main, StarSimulator localStar, ShadedSun sun0)
    {
        var rotation = Quaternion.LookRotation(-sun0.Direction, UpNotParallelTo(sun0.Direction));
        if (Quaternion.Angle(main.transform.rotation, rotation) > TurnDegrees)
            main.transform.rotation = rotation;
        var (color, intensity) = sun0.Simulator == localStar
            ? OriginalSettings[main]
            : (sun0.Simulator.sunLight.color, sun0.Simulator.sunLight.intensity);
        if (main.color != color)
            main.color = color;
        if (main.intensity != intensity)
            main.intensity = intensity;
    }

    private static void SetExtra(int index, Light main, ShadedSun sun, bool terrainEdited, bool castShadows)
    {
        var light = ExtraLights[index];
        if (light == null)
        {
            _lightsParent ??= new GameObject("MultiSun lights") { hideFlags = HideFlags.HideAndDontSave };
            light = ExtraLights[index] = new GameObject($"MultiSun sun {index + 1}").AddComponent<Light>();
            light.transform.SetParent(_lightsParent.transform, false);
            light.type = LightType.Directional;
            light.renderMode = LightRenderMode.ForcePixel;
            light.shadowResolution = main.shadowResolution;
        }
        var starLight = sun.Simulator.sunLight;
        light.color = starLight.color;
        light.intensity = LightPlan.ExtraIntensity(starLight.intensity, sun.Weight);
        light.cullingMask = LightPlan.ExtraMask(terrainEdited);
        light.transform.rotation = Quaternion.LookRotation(-sun.Direction, UpNotParallelTo(sun.Direction));
        light.shadowBias = main.shadowBias;
        light.shadowNormalBias = main.shadowNormalBias;
        light.shadowNearPlane = main.shadowNearPlane;
        var cameraPosition = GameCamera.main.transform.localPosition;
        var localPlanet = GameMain.localPlanet;
        var (shadows, strength) = LightPlan.Shadows(castShadows, PostEffectController.shadowMode, localPlanet != null,
            localPlanet?.realRadius ?? 0f, cameraPosition.magnitude, Vector3.Dot(cameraPosition.normalized, sun.Direction));
        light.shadows = shadows;
        light.shadowStrength = strength;
        light.enabled = true;
    }

    // LookRotation's up: not parallel to the light.
    private static Vector3 UpNotParallelTo(Vector3 dir) => Mathf.Abs(dir.y) > 0.99f ? Vector3.forward : Vector3.up;
}
