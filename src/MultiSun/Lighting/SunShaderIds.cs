using UnityEngine;

namespace MultiSun.Lighting;

// The shader property ids of the suns' inputs, looked up once. Its own class: SunInputs.Pack and WikiLight.WithSun0 run in
// tests without the engine, and PropertyToID needs it.
internal static class SunShaderIds
{
    public static readonly int SunCount = Shader.PropertyToID("_Global_SunCount");
    public static readonly int SunDirections = Shader.PropertyToID("_Global_SunDirs");
    public static readonly int[] SunsetArrays =
    {
        Shader.PropertyToID("_Global_SunsetColors0"), Shader.PropertyToID("_Global_SunsetColors1"), Shader.PropertyToID("_Global_SunsetColors2")
    };
    public static readonly int SunDirection = Shader.PropertyToID("_Global_SunDir");
    public static readonly int[] SunsetColors =
    {
        Shader.PropertyToID("_Global_SunsetColor0"), Shader.PropertyToID("_Global_SunsetColor1"), Shader.PropertyToID("_Global_SunsetColor2")
    };

    public static readonly int PlanetDirections = Shader.PropertyToID("_SunDirs");
    public static readonly int PlanetDirection = Shader.PropertyToID("_SunDir");
    public static readonly int AtmosphereColors = Shader.PropertyToID("_SunAtmosColors");
    public static readonly int SunriseColors = Shader.PropertyToID("_SunriseAtmosColors");
    public static readonly int AtmosphereColor = Shader.PropertyToID("_Color4");
    public static readonly int SunriseColor = Shader.PropertyToID("_Sky4");
    public static readonly int CloudDirections = Shader.PropertyToID("_LocalSunDirections");
    public static readonly int CloudDirection = Shader.PropertyToID("_LocalSunDirection");
}
