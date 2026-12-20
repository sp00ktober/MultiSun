using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The Lambert Biomo shaders: as PbrStandardEdits without reflection, and the normal bends toward the up by the light's own
// elevation while the day factor takes the highest sun's.
public static class LambertBiomoEdits
{
    public static EditSet Create() => new EditSet("multisun.lambert", OpaqueShaders.LambertBiomo)
        .Lit(Base, p => LitShaders.ExtraLight(p));

    // The game's states are the ambient pick and its two weights; in the heightmap variant the day weight is the bend's own
    // product, and the day factor reads it.
    private static void Base(Program program)
    {
        var dots = program.Dots("_WorldSpaceLightPos0");
        var elevation = LitShaders.UpDots(dots);
        var elevationDot = elevation.Where(d => d.Sign > 0).One();
        var bentNormal = dots.Where(d => d.Other.Leaves.Contains("_WorldSpaceLightPos0")).One().Other;
        // The bend scales the elevation by a constant and caps it (abs, min), where its input or the cap also feeds the day
        // factor; of the uses of the shared value, the one that does not reach the bent normal is the day factor's.
        var scaledElevation = elevationDot.Result.Uses.Where(u => u.User != null && u.User.Uses.Any(v => v.User != null && v.User.Kind == ValueKind.Abs)).One().User;
        var cappedElevation = scaledElevation.Chain(throughConstantsOnly: true);
        var dayUse = cappedElevation.Uses.Where(u => !u.Reaches(bentNormal)).One();
        LitShaders.DayOfHighestSun(elevation, "_Global_SunDirs", cappedElevation.Order == scaledElevation.Order ? 2 : 3);
        cappedElevation.Replace(new[] { dayUse }, cappedElevation.Again(elevationDot.Result, "StateUp({1}, _Global_SunDirs)"), elevationDot.Other);
    }
}
