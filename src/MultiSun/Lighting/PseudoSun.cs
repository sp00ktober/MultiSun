using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Lighting;

// The one point sun of the space shaders (_Global_SunLightRPos, SectorModel.CalcGlobalSunLight). In a multi-sun system
// the local star is the empty host: near it the pseudo-sun stands at the sun brightest at the player (SunViews' flux),
// and the far blend leaves the host out. Every other star keeps the game's result.
[HarmonyPatch(typeof(SectorModel), "CalcGlobalSunLight")]
internal static class PseudoSun
{
    private static readonly VectorLF3 OutOfRange = new(1e15, 0, 0); // a lightless host: too far to be nearest or to count

    private static readonly FieldInfo UniversePosition = AccessTools.Field(typeof(StarData), nameof(StarData.uPosition));
    private static readonly MethodInfo LocalStarGetter = AccessTools.PropertyGetter(typeof(GameData), nameof(GameData.localStar));

    private static readonly SunView[] Views = new SunView[SunRegistry.MaxSuns];

    // The star whose position and colour the near case uses: the brightest sun at point for a host, else star itself.
    internal static StarData BrightestAt(StarData star, VectorLF3 point)
    {
        if (TestOverrides.PseudoSunOff || !SunRegistry.IsHost(star))
            return star;
        SunViews.Get(star, point, Views);
        return Views[0].Star;
    }

    // The position the far blend reads: a host's moves out of the blend.
    internal static VectorLF3 BlendPosition(StarData star) => !TestOverrides.PseudoSunOff && SunRegistry.Systems.Count > 0 && SunRegistry.IsHost(star) ? OutOfRange : star.uPosition;

    private static StarData BrightestAtPlayer(StarData star) => star == null ? null : BrightestAt(star, GameMain.data.relativePos);

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> code) => Rewrite(code);

    // Near case: every read of the local star after the 0.25 ly test goes through BrightestAt. Far blend: the two reads of
    // stars[i].uPosition go through BlendPosition.
    internal static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> code)
    {
        var instructions = new List<CodeInstruction>(code);
        var localStarIndex = -1;
        var pastNearTest = false;
        int nearReads = 0, blendReads = 0;
        for (var i = 0; i < instructions.Count; i++)
        {
            var instruction = instructions[i];
            if (localStarIndex < 0 && i > 0 && instructions[i - 1].Calls(LocalStarGetter) && TranspilerHelpers.StoredLocal(instruction) >= 0)
                localStarIndex = TranspilerHelpers.StoredLocal(instruction);
            if (instruction.opcode == OpCodes.Ldc_R8 && instruction.operand is 0.25)
                pastNearTest = true;
            var mapAfter = false;
            if (pastNearTest && localStarIndex >= 0 && TranspilerHelpers.LoadedLocal(instruction) == localStarIndex)
            {
                nearReads++;
                mapAfter = true;
            }
            else if (i > 0 && instructions[i - 1].opcode == OpCodes.Ldelem_Ref && instruction.LoadsField(UniversePosition))
            {
                blendReads++;
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(PseudoSun), nameof(BlendPosition));
            }
            yield return instruction;
            if (mapAfter)
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PseudoSun), nameof(BrightestAtPlayer)));
        }
        TranspilerHelpers.RequireCount(nearReads, 2, "CalcGlobalSunLight local star reads after the near test");
        TranspilerHelpers.RequireCount(blendReads, 2, "CalcGlobalSunLight stars[i].uPosition reads");
    }
}
