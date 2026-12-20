using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The cosmic message shaders: the base pass is the game's own fake light; the extra pass takes the extra light's direction,
// color and sunset colors instead and drops the ambient, the probes and the lamp.
public static class CosmicMessageEdits
{
    public static EditSet Create() => new EditSet("multisun.cosmicmessage",
            "VF Shaders/Forward/PBR Standard Cosmic Message", "VF Shaders/Forward/PBR Standard Cosmic Message Pixel")
        .Lit(null, ExtraLight, shadow: false)
        .Input("float4", "_WorldSpaceLightPos0")
        .Input("float4", "_LightColor0");

    // The extra light stands in for the fake one: its direction, its color (the fake light's is the ambient color) and no
    // shadow (the ambient intensity is the shadow weight). The lamp's constant floor, a max over the lamp's value, is the
    // game's way to keep that part lit: it goes with the lamp.
    private static void ExtraLight(Program program)
    {
        var lampFloor = program.Values(ValueKind.Op).Where(v => v.Leaves.Contains("_Global_PointLightPos") && v.Uses.Count == 1)
            .Select(v => v.Chain(true)).Where(value => value.Kind == ValueKind.Op && value.Uses.Count == 3);
        LitShaders.ReplaceAll(LitShaders.Found(lampFloor, 3, program, "the lamp floor"), "0.0");
        program.ReplaceInput("_FakeLightDir", "_WorldSpaceLightPos0");
        program.ReplaceInput("_AmbientColor", "_LightColor0");
        program.ReplaceInput("_AmbientIntensity", "1");
        program.Zero(LitShaders.AmbientColors.Concat(new[] { "_Global_PointLightPos", "_Cosmic_PGI", "_Cosmic_UGI" }).ToArray());
        LitShaders.SunsetOfLight(program);
    }
}
