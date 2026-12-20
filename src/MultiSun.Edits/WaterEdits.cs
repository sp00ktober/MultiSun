using System.Collections.Generic;
using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The sun loop for the game's two ocean shaders.
public static class WaterEdits
{
    private const string Shader = "VF Shaders/Forward/VFF Water";
    private const string ShaderGI = "VF Shaders/Forward/VFF Water GI";

    // The wave strength and the ambient take the highest sun's elevation, which the per-sun terms already depend on, so it is
    // taken from the directions, once.
    private const string Own = @"
SUM3(Light) SUM3(Spec) SUM(Caustics, sCaustics) HIGH(StView)
static float sUp = -2;
float StUp(float3 n) {
    if (sUp < -1) {
        sUp = -1;
        [unroll] for (int k = 0; k < MAX_SUNS; k++)
            sUp = max(sUp, StateDot(dot(n, _Global_SunDirs[k].xyz), _Global_SunDirs[k].w));
    }
    return sUp;
}
";

    public static EditSet Create() => new EditSet("multisun.water", Shader, ShaderGI)
        .Loop("_Global_SunDirs", Own, sunset: true)
        .Edit(p => p.Is(Stage.Pixel), Edit);

    private static void Edit(Program program)
    {
        // The sun's dots with the normal (its elevation) and with the wave normal.
        var dots = program.Dots("_Global_SunDir").Exactly(2);
        var elevation = dots.Where(d => d.Other.IsStageInput).One();
        var waveNormal = dots.Where(d => !d.Other.IsStageInput).One();

        // The light is the wave normal's clamped dot times the sunset tint; the highlight and the caustics gate follow it.
        var lightProducts = waveNormal.Result.Joins("_Global_SunsetColor0").Where(j => j.Kind == JoinKind.Scale).Exactly(3)
            .OrderBy(j => j.Value.Order).Select(j => j.Value).ToList();
        var waveUses = waveNormal.Result.Uses;
        var causticsUse = waveUses.Where(u => SunLoop.ScalesOrFalse(u, "_CausticsColor")).One();
        Value caustics = causticsUse.User.Chain();

        // The elevation: the wave strength (abs), the ambient and the GI take the highest sun's; the sunset tint and the
        // low-sun fade of the highlight stay per sun.
        var elevationUses = elevation.Result.Uses;
        var strength = elevationUses.Where(u => u.User.Kind == ValueKind.Abs).One();
        var lowSunUse = elevationUses.Where(u => u.User.Kind != ValueKind.Abs && SunLoop.ScalesOrFalse(u, "_SpeclColor")).One();
        var highlightProducts = lowSunUse.Joins("_SpeclColor").Where(j => j.Kind == JoinKind.Scale).Exactly(3)
            .OrderBy(j => j.Value.Order).Select(j => j.Value).ToList();
        var perSun = lightProducts.Concat(highlightProducts).ToList();
        var tintUses = elevationUses.Where(u => u != strength && u != lowSunUse && ReachesAny(u, lightProducts)).ToList();
        var stateUses = elevationUses.Where(u => u != lowSunUse && !tintUses.Contains(u)).ToList();
        var ambientUse = waveUses.Where(u => u != causticsUse && !ReachesAny(u, perSun)).One();

        SunLoop.ReadSunset(program);
        program.ReplaceInput("_Global_SunDir", "sunDir");
        for (int i = 0; i < 3; i++)
        {
            lightProducts[i].Replace($"Light({i}, {{0}})");
            highlightProducts[i].Replace($"Spec({i}, {{0}})");
        }
        caustics.Replace("Caustics({0})");
        waveNormal.Result.Replace(new[] { ambientUse }, "StView({0})");
        elevation.Result.Replace(stateUses, "StUp({1})", elevation.Other);
        SunLoop.Finish(program, "_Global_SunDir", "_Global_SunsetColor0", "_Global_SunsetColor1", "_Global_SunsetColor2");
    }

    private static bool ReachesAny(Use use, IEnumerable<Value> values) => values.Any(use.Reaches);
}
