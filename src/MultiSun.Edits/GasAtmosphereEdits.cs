using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The sun loop for the game's gas giant atmosphere.
public static class GasAtmosphereEdits
{
    private const string Shader = "VF Shaders/Forward/Planet Atmosphere Effect (Gas)";

    private const string Own = @"
static float4 sunColor;
SUM(Lit, sLit) SUM(Dawn, min(sDawn, 1)) SUM(Halo, sHalo) SUM3(HaloColor) LERP(Glow, sunColor) HIGH(StCam)
";

    public static EditSet Create() => new EditSet("multisun.atmosphere-gas", Shader)
        .Loop("_SunDirs", Own, "sunColor = _SunAtmosColors[k];")
        .Input("float4", "_SunDirs", SunPrelude.MaxSuns)
        .Input("float4", "_SunAtmosColors", SunPrelude.MaxSuns)
        .Edit(p => p.Is(Stage.Pixel), Edit);

    private static void Edit(Program program)
    {
        // The dots of the sun with the perpendicular, the ray and the camera's up.
        var perpendicular = SunLoop.DotOf(program, "_SunDir", "TEXCOORD0", "TEXCOORD1");
        var view = SunLoop.DotOf(program, "_SunDir", "TEXCOORD0");
        var camera = SunLoop.DotOf(program, "_SunDir", "TEXCOORD1");

        var (lit, dawnPart, dawn) = SunLoop.LitAndDawn(perpendicular, camera, "_Color6");

        // The glow is the ray's elevation raised by the scatter power; the halo multiplies the sun's color.
        Value glow = program.Factors("_SunRiseScatterPower").Where(v => view.Result.Reaches(v)).One().Chain();
        Value halo = program.Factors("_Color4").One();
        var haloColors = halo.Uses.Where(u => u.User.Leaves.Contains("_Color4")).Exactly(3).OrderBy(u => u.User.Order).ToList();

        // The camera's elevation: lit's factor, dawn, and night, the rest.
        var cameraUses = camera.Result.Uses;
        cameraUses.Where(u => u.Reaches(lit)).One();
        cameraUses.Where(u => u.Reaches(dawnPart)).One();
        var nightUse = cameraUses.Where(u => !u.Reaches(lit) && !u.Reaches(dawnPart)).One();

        SunLoop.ReplaceSunTerms(program, lit, dawn, halo, haloColors);
        glow.Replace("Glow({0})");
        foreach (var (value, use, component) in SunLoop.ColorUses(program, "_Color4", haloColors.Select(u => u.User.Order)))
        {
            value.Replace(new[] { use }, $"GlowColor({component})");
        }
        camera.Result.Replace(new[] { nightUse }, "StCam({0})");
        SunLoop.Finish(program, "_SunDir", "_Color4");
    }
}
