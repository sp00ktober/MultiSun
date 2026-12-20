using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Stars;

[HarmonyPatch]
internal static class NearestStarPatches
{
    // A sun is never the nearest or local star, it maps to its host.
    [HarmonyPatch(typeof(GameData), nameof(GameData.GetNearestStarPlanet))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> NearestStar(IEnumerable<CodeInstruction> code)
    {
        var hostOf = AccessTools.Method(typeof(SunRegistry), nameof(SunRegistry.HostOf));
        var stars = AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.stars));
        var instructions = new List<CodeInstruction>(code);
        var found = 0;
        for (var i = instructions.Count - 1; i > 2; i--)
        {
            if (instructions[i].opcode == OpCodes.Stind_Ref && instructions[i - 1].opcode == OpCodes.Ldelem_Ref && instructions[i - 3].LoadsField(stars))
            {
                instructions.Insert(i, new CodeInstruction(OpCodes.Call, hostOf));
                found++;
            }
        }
        TranspilerHelpers.RequireCount(found, 1, "GetNearestStarPlanet star assignments from the star array");
        return instructions;
    }
}
