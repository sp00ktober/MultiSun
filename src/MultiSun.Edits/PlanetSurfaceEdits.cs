using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The planet's surface and the terrain reform: as PbrStandardEdits, but the sun is the material's _SunDir and the theme
// screens the colors.
public static class PlanetSurfaceEdits
{
    // The theme's screen on the sunset colors.
    private const string Screen = "#define SUNSET_SCREEN(c) (1 - (1 - (c)) * (1 - _LightColorScreen.rgb))";

    public static EditSet Create() => new EditSet("multisun.planet",
        "VF Shaders/Forward/Planet Surface",
        "VF Shaders/Forward/Planet Surface Specular",
        "VF Shaders/Forward/Planet Surface Specular Color Shift",
        "VF Shaders/Forward/Terrain Reform")
        .Lit(Base, ExtraLight, Screen)
        .Input("float4", "_SunDirs", SunPrelude.MaxSuns)
        .Input("float4", "_WorldSpaceLightPos0");

    // The up vector is computed here: it is the dot's side that depends on the rotation. The game fades the highlight of the
    // sun at its set by the factor that also weighs the reflection; the reflection takes the highest sun's elevation, the
    // highlight (the uses that meet the reflected view ray) keeps the sun's own.
    private static void Base(Program program)
    {
        var elevation = program.Dots("_SunDir").Where(d => d.Other.Leaves.Contains("_Rotation"));
        var rays = program.Dots("_SunDir").Where(d => d.Other.Leaves.Contains("_WorldSpaceCameraPos"));
        LitShaders.DayOfHighestSun(elevation, "_SunDirs");
        var elevationResult = elevation.Where(d => d.Sign > 0).One().Result;
        bool IsHighlight(Use use) => use.User != null && rays.Any(ray => ray.Result.Reaches(use.User));
        foreach (var fade in program.Values(ValueKind.Saturate).Where(v => elevationResult.Reaches(v) && v.Uses.Any(IsHighlight)).Exactly(rays.Count))
        {
            fade.Replace(fade.Uses.Where(IsHighlight), fade.Again(elevationResult, "{1}"), elevationResult);
        }
    }

    // The light's direction, no ambient, lamp or reflection (the probe and the theme's cloud map); its color stays unscreened
    // and the sunset colors come screened. The terrain reform's extra pass does not blend the grabbed screen over again.
    private static void ExtraLight(Program program)
    {
        LightHighlight(program);
        program.ReplaceInput("_SunDir", "_WorldSpaceLightPos0.xyz");
        program.ReplaceInput("_AmbientInc", "-1");
        program.Zero("_Global_PointLightPos", "_LightColorScreen", "_Global_PGI", "_GICloudTex", "_ReformGrab");
        LitShaders.SunsetOfLight(program, "SUNSET_SCREEN({0})");
    }

    // The highlight of the extra pass also takes the light's color and its shadow, the occlusion value (the game's highlight
    // has neither). The shaders that have one read a specular color. Its power term is the chain from the dot of the reflected
    // view ray (the one with the camera in it) and the light; its users are the highlight, per channel.
    private static void LightHighlight(Program program)
    {
        bool specular = program.Values(ValueKind.Input).Any(v => v.Leaves.Contains("_SpeclColor"));
        var rays = program.Dots("_SunDir").Where(d => d.Other.Leaves.Contains("_WorldSpaceCameraPos")).Exactly(specular ? 1 : 0);
        foreach (var ray in rays)
        {
            var channels = ray.Result.Chain().Uses.Exactly(3);
            var occlusion = program.Dots("unity_OcclusionMaskSelector").One().Result;
            for (int channel = 0; channel < 3; channel++)
            {
                channels[channel].User.Replace($"{{0}} * _LightColor0.{"xyz"[channel]} * {{1}}", occlusion);
            }
        }
    }
}
