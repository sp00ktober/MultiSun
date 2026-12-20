using System;
using System.IO;
using ShaderLoader.Edits;

namespace MultiSun.Edits;

// The sun functions of Suns.cginc as a prelude, and the inputs they read.
public static class SunPrelude
{
    // How many suns a shader's arrays hold; the plugin's registry reads it from here.
    public const int MaxSuns = 4;

    // Suns.cginc with MAX_SUNS defined; before is HLSL that goes first, e.g. a SUNSET_SCREEN define.
    public static string Hlsl(string before = "") =>
        "#define MAX_SUNS " + MaxSuns + "\n\n" + before + "\n" + Resource("Suns.cginc");

    // The inputs the functions of Suns.cginc read, as inputs of the set.
    public static EditSet Declare(this EditSet set) => set
        .Input("int", "_Global_SunCount")
        .Input("float4", "_Global_SunDirs", MaxSuns)
        .Input("float4", "_Global_SunsetColors0", MaxSuns)
        .Input("float4", "_Global_SunsetColors1", MaxSuns)
        .Input("float4", "_Global_SunsetColors2", MaxSuns);

    private static string Resource(string name)
    {
        var assembly = typeof(SunPrelude).Assembly;
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"no resource {name}"));
        return reader.ReadToEnd();
    }
}
