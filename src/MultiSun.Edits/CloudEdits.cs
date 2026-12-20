using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The sun loop for the game's cloud shaders: the pixel stage reads the sun, the vertex stage does not.
public static class CloudEdits
{
    private const string Nephogram = "VF Cloud/Nephogram Sphere Type 1";
    private const string Particle = "VF Cloud/Cloud Particle Type 1";

    // The sunset tints screen: each sun's, weighted, is screened in as its share up to 1, and the parts above 1 stay
    // apart as their largest. The ambient takes the highest sun's elevation.
    private const string Own = @"
static float3 sScreen, sOver;
float Tint(int i, float x) {
    if (gather) {
        float t = weight * x, c = saturate(t);
        sScreen[i] += c - sScreen[i] * c;
        sOver[i] = max(sOver[i], t - 1);
        return x;
    }
    return sScreen[i] + sOver[i];
}
HIGH(StCloud)
";

    public static EditSet Create() => new EditSet("multisun.cloud", Nephogram, Particle)
        .Loop("_LocalSunDirections", Own, sunset: true)
        .Input("float4", "_LocalSunDirections", SunPrelude.MaxSuns)
        .Edit(p => p.Is(Stage.Pixel), Edit);

    private static void Edit(Program program)
    {
        // The sun's elevation at the point; the sunset tint is the outermost select over the sunset colors.
        var elevation = program.Dots("_LocalSunDirection").One();
        var tints = program.Values(ValueKind.Select)
            .Where(v => v.Leaves.Contains("_Global_SunsetColor0") && v.Uses.All(u => u.User == null || u.User.Kind != ValueKind.Select))
            .Exactly(3).OrderBy(v => v.Order).ToList();

        SunLoop.ReadSunset(program);
        program.ReplaceInput("_LocalSunDirection", "sunDir.xyz");
        for (int i = 0; i < 3; i++)
        {
            tints[i].Replace($"Tint({i}, {{0}})");
        }
        elevation.Result.Replace("StCloud({0})");
        SunLoop.Finish(program, "_LocalSunDirection", "_Global_SunsetColor0", "_Global_SunsetColor1", "_Global_SunsetColor2");
    }
}
