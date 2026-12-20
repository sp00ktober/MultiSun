using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The gas giants light by the material's _SunDir and have no sunset colors; the ambient takes the highest sun's elevation of
// the normal.
public static class GasGiantEdits
{
    public static EditSet Create() => new EditSet("multisun.gasgiant", "Universe/GasGiant", "Universe/GasGiant2")
        .Lit(Base, ExtraLight)
        .Input("float4", "_SunDirs", SunPrelude.MaxSuns)
        .Input("float4", "_WorldSpaceLightPos0");

    // The normal's dot with the sun reaches the ambient in three places: which color (day or night) and the two weights that
    // mix them. Those take the highest sun's; the diffuse, the softening, the side light on the ambient and the sink's
    // brightness (another dot) stay on _SunDir. The ambient is the game's own pick between its three colors.
    private static void Base(Program program)
    {
        var ambientPicks = program.Values(ValueKind.Select).Where(v => v.Leaves.Contains("_AmbientColor0")).Exactly(3);
        bool ReachesAmbient(Use use) => ambientPicks.Any(use.Reaches);
        var normalDot = program.Dots("_SunDir").Where(d => d.Result.Uses.Any(ReachesAmbient)).One();
        normalDot.Result.Replace(normalDot.Result.Uses.Where(ReachesAmbient).Exactly(3), "StateUp({1}, _SunDirs)", normalDot.Other);
    }

    // The light's direction and no ambient; the shadow is a variant.
    private static void ExtraLight(Program program)
    {
        program.ReplaceInput("_SunDir", "_WorldSpaceLightPos0.xyz");
        program.Zero("_AmbientColor0", "_AmbientColor1", "_AmbientColor2");
    }
}
