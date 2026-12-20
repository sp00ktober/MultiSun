using System;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The lit PBR shaders: the base pass takes the highest sun's elevation where the game picks day or night; an extra
// directional light's pass adds only that light's direct term and highlight, with its shadows.
public static class PbrStandardEdits
{
    private const string Belt = "VF Shaders/Batching/Belt Instancing";

    // PBR Standard and the shaders that light as it does: the game has 4 states (the ambient pick and its two weights, the
    // reflection's weight).
    public static EditSet Standard() => Create("multisun.pbr", OpaqueShaders.Standard, 4);

    // No reflection, so 3 states.
    public static EditSet WithoutReflection() => Create("multisun.pbr.noprobe", OpaqueShaders.WithoutReflection, 3);

    // The extra pass does not repeat the invincible glow, the rim or the space probe.
    public static EditSet Mecha() => Create("multisun.pbr.mecha", OpaqueShaders.Mecha, 4,
        new[] { "_RimLight", "_Global_Player_Invicible", "_Capsule_PGI", "_Capsule_UGI" });

    // The belt's night gate of the emission takes the highest sun's elevation; the glow of Biomo Ice stays on the brightest sun.
    public static EditSet BeltAndIce() => Create("multisun.pbr.belt", OpaqueShaders.BeltAndIce, 4);

    private static EditSet Create(string id, string[] shaders, int expectedStates, string[] alsoZero = null) =>
        new EditSet(id, shaders).Lit(
            p =>
            {
                LitShaders.DayOfHighestSun(LitShaders.UpDots(p.Dots("_WorldSpaceLightPos0")), "_Global_SunDirs", expectedStates);
                if (p.Shader == Belt)
                {
                    LitShaders.GateByHighestSun(p);
                }
            },
            p => LitShaders.ExtraLight(p, alsoZero ?? Array.Empty<string>()));
}
