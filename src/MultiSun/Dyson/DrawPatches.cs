using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MultiSun.Suns;

namespace MultiSun.Dyson;

// Every sphere and swarm of the local system draws and ticks its renderer, not only the local star's.
// The shell shaders read one global sun position; each sun's shells carry their own value instead (ShellSunPatches).
[HarmonyPatch]
internal static class DrawPatches
{
    // The star the game draws spheres of for the current render place (its own switch, e.g. GameLogic.DysonSwarmGameTick).
    private static StarData ViewStar()
    {
        switch (DysonSphere.renderPlace)
        {
            case ERenderPlace.Universe: return GameMain.data?.localStar;
            case ERenderPlace.Starmap: return UIRoot.instance?.uiGame?.starmap?.viewStarSystem;
            case ERenderPlace.Dysonmap: return UIRoot.instance?.uiGame?.dysonEditor?.selection?.viewStar;
            default: return null;
        }
    }

    // The spheres of the suns when the view star is a host (the host has none), else none.
    private static IEnumerable<DysonSphere> SunSpheres()
    {
        var view = ViewStar();
        if (!SunRegistry.TryGetHosted(view, out var system))
            yield break;
        foreach (var sun in system.Suns)
        {
            var sphere = Spheres.Of(sun);
            if (sphere != null)
                yield return sphere;
        }
    }

    // `swarm == viewSwarm`: the swarm is the one drawn, now also any sun's swarm of the view star. The serial tick compares the
    // ticked swarm with the view's, the parallel one the other way round, and the view's is null for a host: either order counts.
    internal static bool IsDrawn(DysonSwarm first, DysonSwarm second)
    {
        if (first == second)
            return true;
        var view = ViewStar();
        return SunRegistry.TryGetHosted(view, out var system) && (Contains(system, first) || Contains(system, second));
    }

    private static bool Contains(SunSystem system, DysonSwarm swarm) => swarm != null && system.IndexOf(swarm.starData) >= 0;

    [HarmonyPatch(typeof(GameLogic), nameof(GameLogic.Draw))]
    [HarmonyPostfix]
    private static void Draw()
    {
        if (DysonSphere.renderPlace != ERenderPlace.Universe)
            return;
        foreach (var sphere in SunSpheres())
            sphere.DrawModel();
    }

    [HarmonyPatch(typeof(GameLogic), nameof(GameLogic.DrawPost))]
    [HarmonyPostfix]
    private static void DrawPost()
    {
        if (DysonSphere.renderPlace != ERenderPlace.Universe)
            return;
        foreach (var sphere in SunSpheres())
            sphere.DrawPost();
    }

    [HarmonyPatch(typeof(GameLogic), nameof(GameLogic.Update))]
    [HarmonyPostfix]
    private static void Update()
    {
        foreach (var sphere in SunSpheres())
            sphere.swarm?.RendererBullet();
    }

    [HarmonyPatch(typeof(UIStarmap), "_OnLateUpdate")]
    [HarmonyPostfix]
    private static void Starmap()
    {
        if (DysonSphere.renderPlace != ERenderPlace.Starmap)
            return;
        foreach (var sphere in SunSpheres())
            sphere.DrawModel();
    }

    // The bullets of a swarm ready for rendering (without it their ends stay at the world origin: the mecha, in space).
    [HarmonyPatch(typeof(GameLogic), "DysonSwarmGameTick")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> SwarmTick(IEnumerable<CodeInstruction> code, MethodBase original) => ReplaceSwarmComparison(code, original);

    [HarmonyPatch(typeof(GameLogic), "_dyson_sphere_bullet_parallel")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> SwarmBullets(IEnumerable<CodeInstruction> code, MethodBase original) => ReplaceSwarmComparison(code, original);

    // Two loads of DysonSwarm locals followed by a comparison (ceq, or beq/bne.un to a label) become IsDrawn.
    internal static IEnumerable<CodeInstruction> ReplaceSwarmComparison(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        var swarmLocals = new HashSet<int>();
        foreach (var variable in original.GetMethodBody().LocalVariables)
            if (variable.LocalType == typeof(DysonSwarm))
                swarmLocals.Add(variable.LocalIndex);
        var isDrawn = AccessTools.Method(typeof(DrawPatches), nameof(IsDrawn));
        var instructions = new List<CodeInstruction>(code);
        var found = 0;
        for (var i = 2; i < instructions.Count; i++)
        {
            if (!swarmLocals.Contains(TranspilerHelpers.LoadedLocal(instructions[i - 2])) || !swarmLocals.Contains(TranspilerHelpers.LoadedLocal(instructions[i - 1])))
                continue;
            var opcode = instructions[i].opcode;
            if (opcode == OpCodes.Ceq)
            {
                instructions[i] = new CodeInstruction(OpCodes.Call, isDrawn).WithLabels(instructions[i].labels);
                found++;
            }
            else if (opcode == OpCodes.Bne_Un || opcode == OpCodes.Bne_Un_S || opcode == OpCodes.Beq || opcode == OpCodes.Beq_S)
            {
                var jumpIfEqual = opcode == OpCodes.Beq || opcode == OpCodes.Beq_S;
                var label = instructions[i].operand;
                instructions[i] = new CodeInstruction(OpCodes.Call, isDrawn).WithLabels(instructions[i].labels);
                instructions.Insert(i + 1, new CodeInstruction(jumpIfEqual ? OpCodes.Brtrue : OpCodes.Brfalse, label));
                found++;
            }
        }
        TranspilerHelpers.RequireCount(found, 1, "swarm comparisons");
        return instructions;
    }
}
