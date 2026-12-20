using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The glass shaders: the lit PBR edit without a shadow variant (the game's glass reads no shadow map). The chemical glass also
// drops its grab and glow from the extra pass; its back face has no extra pass.
public static class GlassEdits
{
    public static EditSet Glass() => new EditSet("multisun.glass",
        "VF Shaders/Forward/PBR Standard Tank Vertex Toggle",
        "VF Shaders/Forward/PBR Standard Spraycoater Water",
        "VF Shaders/Forward/PBR Voxel Glass").Lit(p => Base(p), p => LitShaders.ExtraLight(p), shadow: false);

    // These two draw one queue earlier than the game's, so they keep their order against the glass that ties with them.
    public static EditSet GlassEarlierQueue() => new EditSet("multisun.glass.queue",
        "VF Shaders/Forward/PBR Standard Glass",
        "VF Shaders/Forward/PBR Standard Glass Vertex Toggle")
        .Tag("Queue", "Transparent-1").Lit(p => Base(p), p => LitShaders.ExtraLight(p), shadow: false);

    public static EditSet ChemicalGlass() => new EditSet("multisun.chemicalglass",
        "VF Shaders/Forward/PBR Standard Chemical Glass",
        "VF Shaders/Forward/PBR Standard Chemical Glass MK2").Lit(ChemicalBase, ChemicalExtraLight, shadow: false);

    // The back of the chemical glass sphere is unlit: an extra light would only repeat the grabbed screen, so every program of
    // the pass discards.
    public static EditSet ChemicalGlassBack() => new EditSet("multisun.chemicalglassback", "VF Shaders/Forward/PBR Standard Chemical Glass Back")
        .Edit(p => p.Is(Stage.Pixel, "FORWARDADD"), p => p.Entry("discard;"));

    // The glass normalises its up vector in the pixel stage. States: the ambient pick and its two weights, the reflection's weight
    // where the shader has a probe, and extraStates (the chemical glass's night shell, which does not scale the light's color as
    // the light's own terms do). A shader without the mecha lamp (it reads no _Global_PointLightPos) has no negated dot.
    private static void Base(Program program, int extraStates = 0)
    {
        bool lamp = program.Values(ValueKind.Input).Any(v => v.Leaves.Contains("_Global_PointLightPos"));
        bool probe = program.Values(ValueKind.Texture).Any(v => v.Leaves.Contains("_Global_PGI"));
        LitShaders.DayOfHighestSun(LitShaders.UpDots(program.Dots("_WorldSpaceLightPos0")), "_Global_SunDirs", 3 + (probe ? 1 : 0) + extraStates, lamp,
            ScalesOwnLight);
    }

    // The game's day and night effects of the sphere read the sun's elevation themselves: the highest sun's.
    private static void ChemicalBase(Program program)
    {
        Base(program, 1);
        LitShaders.GateByHighestSun(program);
    }

    // The extra light adds neither the grabbed screen nor the glow (rim, liquid and shell) again. The glow is the sum the sunset
    // tint's gate on the light's color ends in (the tint times the color, plus a half, saturated, times the rim and liquid
    // glow, plus the highlight's share): the start of the lerp the lit color is mixed against. The grab is the value the
    // working liquid tints after the fetch (a sea term stays when the fetch is zero), so it is zeroed where the lerp reads it.
    private static void ChemicalExtraLight(Program program)
    {
        LitShaders.ExtraLight(program);
        var glow = program.Factors("_LightColor0")
            .SelectMany(tint => tint.Uses.Select(u => u.User.Chain()))
            .Where(end => end.Kind == ValueKind.Add && end.Uses.Count == 2 && end.Leaves.Contains("_RimColor"));
        LitShaders.ReplaceAll(LitShaders.Found(glow, 3, program, "the glow"), "0.0");
        var grab = program.Values(ValueKind.Select).Where(v => v.Leaves.Contains("_ScreenTexLate") && !v.Leaves.Contains("_LightColor0") && v.Uses.Count == 2);
        LitShaders.ReplaceAll(LitShaders.Found(grab, 3, program, "the grab"), "0.0");
        program.Zero("_ScreenTexLate");
    }

    // A use of the elevation that scales the light's color as the light's own sunset tint or shadow softening do: it meets the
    // color before any rim or liquid glow does (the chemical glass's night shell scales the glow's own copy of the color).
    private static bool ScalesOwnLight(Use use) =>
        use.Scales("_LightColor0") && !use.Joins("_LightColor0").Any(join => join.Value.Leaves.Contains("_RimColor"));
}
