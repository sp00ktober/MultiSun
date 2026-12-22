using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace MultiSun.DarkFog;

// Initial hives are seeded for the first 100 stars only; suns come after the generated stars, so a sun counts by its host's index.
[HarmonyPatch]
internal static class SeedPatches
{
    internal const int SeededStars = 100;

    [HarmonyPatch(typeof(SpaceSector), nameof(SpaceSector.SetForNewGame))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> HostIndexForSeeding(IEnumerable<CodeInstruction> code)
    {
        var instructions = new List<CodeInstruction>(code);
        var hostIndex = AccessTools.Method(typeof(SystemHives), nameof(SystemHives.HostIndex));
        var found = 0;
        for (var i = instructions.Count - 1; i > 0; i--)
        {
            if (!instructions[i].LoadsConstant(SeededStars) || TranspilerHelpers.LoadedLocal(instructions[i - 1]) < 0)
                continue;
            instructions.Insert(i, new CodeInstruction(OpCodes.Call, hostIndex));
            found++;
        }
        TranspilerHelpers.RequireCount(found, 1, "SpaceSector.SetForNewGame star index tests");
        return instructions;
    }
}
