using System.Collections.Generic;

namespace MultiSun.Lighting;

// Game shaders whose extra-light pass already adds only that light from its own direction: never swapped, but pinned by
// identity, so that a model using them can move to layer 3 and a changed one keeps it on layer 0 (ModelLayer).
internal static class KeptShaders
{
    // Name -> ShaderIdentity.Of the game's shader (build 29659).
    public static readonly IReadOnlyDictionary<string, string> Identities = new Dictionary<string, string>
    {
        ["Standard"] = "b5ccd5d3c4736d7c",
        ["Custom/Cullfront"] = "11dc2a147a856f4d",
        ["Legacy Shaders/Transparent/Cutout/Diffuse"] = "7f579c50b25b7be3",
        ["Test/Test FerroFluid"] = "31a138390f8a6617",
        ["Test/Test Parallax Mapping"] = "a9b6b5c74f000ae9",
        ["Universe/Planet/Surface"] = "d9f018fe261e88bc",
        ["VF Shaders/Batching/Cargo Batch Lighting"] = "2360d07175e81b50",
        ["VF Shaders/Batching/Test Instancing"] = "946dd35561d46534",
        ["VF Shaders/Ore/crystal-ore-multi-mat"] = "5ad78d85ed062f3f",
        ["VF Shaders/PBR/Standard-Inserter"] = "caf0873c644f3874",
        ["VF Shaders/PBR/Standard"] = "612535e178ff9e7a",
        ["VF Shaders/SkinShader"] = "e7b01ea3e0d22d6d",
        ["Vegetation/Tree leaves"] = "d4f73e759f3ec159",
    };

    // Whether a shader of that name is kept and has the identity it was pinned with.
    public static bool Matches(string name, string identity) => Identities.TryGetValue(name, out var pinned) && pinned == identity;

    public static bool Has(string name) => Identities.ContainsKey(name);
}
