using System.Collections.Generic;
using System.Linq;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// Every edit set of the mod: ShaderLoader.Cli edit runs them, the plugin applies them as the game loads a shader.
public static class EditSets
{
    private static readonly EditSet Surface = PlanetSurfaceEdits.Create();
    private static readonly EditSet GasGiant = GasGiantEdits.Create();

    // The shaders of the planet's surface, reform and the gas giants: the ones the extra suns light on layer 9.
    public static IReadOnlyList<string> Terrain { get; } = Surface.Shaders.Concat(GasGiant.Shaders).ToArray();

    public static IReadOnlyList<EditSet> All { get; } = new[]
    {
        PbrStandardEdits.Standard(),
        PbrStandardEdits.WithoutReflection(),
        PbrStandardEdits.Mecha(),
        PbrStandardEdits.BeltAndIce(),
        LambertBiomoEdits.Create(),
        Surface,
        PlanetAtmosphereEdits.Create(),
        GlassEdits.Glass(),
        GlassEdits.GlassEarlierQueue(),
        GlassEdits.ChemicalGlass(),
        GlassEdits.ChemicalGlassBack(),
        GasGiant,
        CosmicMessageEdits.Create(),
        GasAtmosphereEdits.Create(),
        WaterEdits.Create(),
        CloudEdits.Create(),
    };
}
