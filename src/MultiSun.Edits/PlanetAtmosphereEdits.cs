using System;
using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The sun loop for the game's planet atmosphere.
public static class PlanetAtmosphereEdits
{
    private const string Shader = "VF Shaders/Forward/Planet Atmosphere Effect";

    // One collector per term (see SunLoop); a slot past the count weighs 0. The sky's two terms take the highest sun
    // themselves: its dot product lowered by the weight, and the largest argument.
    private const string Own = @"
static float4 sunColor, sunSky;
SUM(Lit, sLit) SUM(Dawn, min(sDawn, 1)) SUM(Halo, sHalo) SUM3(HaloColor) SUM(EndLit, sEndLit) SUM(Twilight, sTwilight)
LERP(Glow, sunColor) LERP(Sunrise, sunSky) HIGH(StView) HIGH(StCam) HIGH(StLocal)
static float sSky = -1.1;
float SkyDot(float x) { return gather ? StateDot(x, weight) : 0; }
float SkyArg(float x) { if (gather) { sSky = max(sSky, x); return x; } return sSky; }
";

    public static EditSet Create() => new EditSet("multisun.atmosphere", Shader)
        .Loop("_SunDirs", Own, "sunColor = _SunAtmosColors[k]; sunSky = _SunriseAtmosColors[k];")
        .Input("float4", "_SunDirs", SunPrelude.MaxSuns)
        .Input("float4", "_SunAtmosColors", SunPrelude.MaxSuns)
        .Input("float4", "_SunriseAtmosColors", SunPrelude.MaxSuns)
        .Edit(p => p.Is(Stage.Pixel), Edit);

    private static void Edit(Program program)
    {
        // The five dot products of the sun with the ray, its perpendicular, the camera's up, the local up and the end.
        var perpendicular = SunLoop.DotOf(program, "_SunDir", "TEXCOORD0", "TEXCOORD1");
        var view = SunLoop.DotOf(program, "_SunDir", "TEXCOORD0");
        var camera = SunLoop.DotOf(program, "_SunDir", "TEXCOORD1");
        var local = SunLoop.DotOf(program, "_SunDir", "_LocalPos");
        var endPoint = program.Dots("_SunDir").Where(d => d.Other.Leaves.Contains("_CameraDepthTexture")).One();

        // Terms found by where the game multiplies them.
        Value halo = program.Factors("_Color4").One();
        Value glow = program.Factors("_SunColorUse").One();
        Value sunrise = program.Factors("_SunColorSkyUse").One();

        var (lit, dawnPart, dawn) = SunLoop.LitAndDawn(perpendicular, camera, "_Color5");
        Value endLit = endPoint.Result.Chain().Uses.Exactly(2)[0].User;

        // The camera's elevation: lit's factor, dawn, twilight and night, which the color of the night scales.
        var cameraUses = camera.Result.Uses;
        cameraUses.Where(u => u.Reaches(lit)).One();
        cameraUses.Where(u => u.Reaches(dawnPart)).One();
        var nightUse = cameraUses.Where(u => SunLoop.ScalesOrFalse(u, "_Color7")).One();
        var twilightUse = cameraUses.Where(u => !u.Reaches(lit) && !u.Reaches(dawnPart) && !SunLoop.ScalesOrFalse(u, "_Color7")).One();
        Value twilight = twilightUse.User.Chain().Uses.Exactly(2)[0].User;

        // The sky's argument is where the view and the local elevation meet by a sum.
        Value skyArg = view.Result.Joins(local.Result).Where(j => j.Kind == JoinKind.Mix).One().Value;
        var viewUses = view.Result.Uses;
        var skyView = viewUses.Where(u => u.Reaches(skyArg)).One();
        var tintUse = viewUses.Where(u => !u.Reaches(skyArg) && !u.Reaches(halo) && !u.Reaches(glow) && !u.Reaches(sunrise)).One();
        var localUses = local.Result.Uses;
        var skyLocal = localUses.Where(u => u.Reaches(skyArg)).One();
        var dimUse = localUses.Where(u => !u.Reaches(skyArg) && !u.Reaches(sunrise)).One();

        // The colors: the halo multiplies the sun's color, the glow and the sunrise lerp toward theirs.
        var haloColors = halo.Uses.Where(u => u.User.Leaves.Contains("_Color4")).Exactly(3).OrderBy(u => u.User.Order).ToList();
        var colorUses = SunLoop.ColorUses(program, "_Color4", haloColors.Select(u => u.User.Order));
        var skyColorUses = SunLoop.ColorUses(program, "_Sky4", Array.Empty<int>());

        SunLoop.ReplaceSunTerms(program, lit, dawn, halo, haloColors);
        endLit.Replace("EndLit({0})");
        twilight.Replace("Twilight({0})");
        glow.Replace("Glow({0})");
        sunrise.Replace("Sunrise({0})");
        foreach (var (value, use, component) in colorUses)
        {
            value.Replace(new[] { use }, $"GlowColor({component})");
        }
        foreach (var (value, use, component) in skyColorUses)
        {
            value.Replace(new[] { use }, $"SunriseColor({component})");
        }
        view.Result.Replace(new[] { tintUse }, "StView({0})");
        camera.Result.Replace(new[] { nightUse }, "StCam({0})");
        local.Result.Replace(new[] { dimUse }, "StLocal({0})");
        view.Result.Replace(new[] { skyView }, "SkyDot({0})");
        local.Result.Replace(new[] { skyLocal }, "SkyDot({0})");
        skyArg.Replace("SkyArg({0})");
        SunLoop.Finish(program, "_SunDir", "_Color4", "_Sky4");
    }
}
